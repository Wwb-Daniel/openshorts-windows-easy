"""Text-only LLM backend for the moment picker: any OpenAI-compatible server.

Ollama, LM Studio, vLLM, llama.cpp's server, LocalAI and OpenRouter all speak
``POST {base}/chat/completions``. When ``LLM_BASE_URL`` is set (or
``LLM_PROVIDER=openai``), the transcript scoring and detail passes in
``main.get_viral_clips`` go here instead of Gemini, so a self-hosted install
can run the whole pipeline without a Google key.

What stays on Gemini, because it needs a model that can look at frames or a
video file: the layout picker (``layout_picker.py``), the on-screen content
detector (``screencast_layout.py``) and the silent-video path
(``main.get_visual_clips``). Without a Gemini key those degrade the way they
already did: the first two return "none", the third fails the job with a clear
message. Nothing in this module is imported by them.

Structured output: the prompts already spell out the exact JSON shape, so a
plain ``json_object`` mode is enough for most models. The request first asks
for ``json_schema`` (Ollama, vLLM, llama.cpp and LM Studio enforce it); a
server that rejects that field gets the same request again with
``json_object``, then with no ``response_format`` at all. Whatever comes back
is validated with the same pydantic model Gemini's ``response_schema`` uses,
so ``main.py`` sees one shape regardless of provider.
"""
from __future__ import annotations

import json
import os
from typing import Optional, Tuple, Type

import httpx
from pydantic import BaseModel

DEFAULT_MODEL = "llama3.1:8b"
DEFAULT_TIMEOUT = 600.0  # local models on CPU are slow; a scoring batch can take minutes


def provider() -> str:
    """``"openai"`` when a compatible endpoint is configured, else ``"gemini"``."""
    explicit = (os.environ.get("LLM_PROVIDER") or "").strip().lower()
    if explicit in ("openai", "ollama", "local", "openai-compatible"):
        return "openai"
    if explicit == "gemini":
        return "gemini"
    return "openai" if base_url() else "gemini"


def base_url() -> str:
    return (os.environ.get("LLM_BASE_URL") or "").strip().rstrip("/")


def model_name() -> str:
    return (os.environ.get("LLM_MODEL") or "").strip() or DEFAULT_MODEL


def active() -> bool:
    """True when the moment picker should call the OpenAI-compatible server."""
    return provider() == "openai" and bool(base_url())


def describe() -> Optional[dict]:
    """What ``/api/config`` tells the dashboard, or ``None`` when inactive."""
    if not active():
        return None
    return {"provider": "openai", "model": model_name(), "baseUrl": base_url()}


def _timeout() -> float:
    try:
        return float(os.environ.get("LLM_TIMEOUT") or DEFAULT_TIMEOUT)
    except ValueError:
        return DEFAULT_TIMEOUT


def _api_keys() -> list:
    """Ordered list of API keys from LLM_API_KEYS and LLM_API_KEY."""
    keys = []
    for raw in ((os.environ.get("LLM_API_KEYS") or ""), (os.environ.get("LLM_API_KEY") or "")):
        for item in raw.split(","):
            k = item.strip()
            if k and k not in keys:
                keys.append(k)
    return keys or ["ollama"]


def _headers(api_key: Optional[str] = None) -> dict:
    # Ollama ignores the key but the OpenAI client convention (and vLLM with
    # --api-key) wants the header present; "ollama" is the documented placeholder.
    key = (api_key or _api_keys()[0]).strip()
    return {"Authorization": f"Bearer {key}", "Content-Type": "application/json"}


def _client(**kwargs) -> httpx.Client:
    """Factory so tests can swap in ``httpx.MockTransport``."""
    return httpx.Client(timeout=_timeout(), **kwargs)


def _response_formats(schema: Type[BaseModel]):
    name = getattr(schema, "__name__", "response").lower()
    yield {"type": "json_schema",
           "json_schema": {"name": name, "schema": schema.model_json_schema()}}
    yield {"type": "json_object"}
    yield None


def _is_format_rejection(resp: httpx.Response) -> bool:
    if resp.status_code not in (400, 422):
        return False
    body = resp.text.lower()
    return "response_format" in body or "json_schema" in body or "json_object" in body \
        or "format" in body


def fallback_models(primary: str) -> list:
    """Ordered unique list of models to try: primary first, then LLM_FALLBACK_MODELS."""
    raw = (os.environ.get("LLM_FALLBACK_MODELS") or "").strip()
    seen = [primary]
    for item in raw.split(","):
        m = item.strip()
        if m and m not in seen:
            seen.append(m)
    return seen


def _generate_json_single(prompt: str, schema: Type[BaseModel], model: str,
                          api_key: Optional[str] = None,
                          ) -> Tuple[dict, Optional[dict]]:
    """Run one chat completion against a specific model and validate JSON."""
    import gemini_worker  # local import: keeps this module free of the google SDK

    url = f"{base_url()}/chat/completions"
    is_nvidia = "integrate.api.nvidia.com" in url.lower()
    messages = [
        {"role": "system", "content": "You answer with a single JSON object and nothing else."},
        {"role": "user", "content": prompt},
    ]
    last_rejection: Optional[str] = None
    with _client() as client:
        for fmt in _response_formats(schema):
            body = {
                "model": model,
                "messages": messages,
                "temperature": 0.2,
                "max_tokens": 4096,
                "stream": False,
            }
            if fmt is not None:
                body["response_format"] = fmt
            if is_nvidia and ("nemotron" in model.lower() or "qwen" in model.lower()):
                # Disable chain-of-thought reasoning tokens so content is never null
                body["chat_template_kwargs"] = {"enable_thinking": False}
            resp = client.post(url, json=body, headers=_headers(api_key))
            if resp.status_code in (400, 422) and "chat_template_kwargs" in body:
                body.pop("chat_template_kwargs", None)
                resp = client.post(url, json=body, headers=_headers(api_key))
            if fmt is not None and _is_format_rejection(resp):
                # The server does not know this response_format flavour; the
                # next loop iteration asks for a looser one.
                last_rejection = resp.text[:200]
                continue
            if resp.status_code >= 400:
                raise RuntimeError(
                    f"LLM server {resp.status_code} from {url} ({model}): {resp.text[:300]}")
            data = resp.json()
            break
        else:
            raise RuntimeError(
                f"LLM server rejected every response_format variant ({model}): {last_rejection}")

    choices = data.get("choices") or []
    text = ""
    if choices:
        msg = choices[0].get("message") or {}
        text = msg.get("content") or ""
        if isinstance(text, list):  # some servers return content parts
            text = "".join(p.get("text", "") for p in text if isinstance(p, dict))
    parsed = gemini_worker._parse_json_response_text(text)
    validated = schema.model_validate(parsed).model_dump()

    usage = data.get("usage") or {}
    billed = None
    if usage.get("cost_in_usd_ticks") is not None:
        billed = float(usage["cost_in_usd_ticks"]) * 1e-10
    elif isinstance(usage.get("cost"), (int, float)):
        billed = float(usage["cost"])
    cost = {
        "input_tokens": int(usage.get("prompt_tokens") or 0),
        "cached_tokens": int((usage.get("prompt_tokens_details") or {}).get("cached_tokens") or 0),
        "output_tokens": int(usage.get("completion_tokens") or 0),
        "thinking_tokens": 0,
        "input_cost": 0.0,
        "output_cost": 0.0,
        "total_cost": billed or 0.0,
        "model": model,
        "provider": "openai",
        "price_estimated": False,
        "local": billed is None,
    }
    return validated, cost


def generate_json(prompt: str, schema: Type[BaseModel], model: Optional[str] = None,
                  ) -> Tuple[dict, Optional[dict]]:
    """One chat completion that must come back as JSON matching ``schema``.

    Automatically rotates through ``LLM_FALLBACK_MODELS`` and ``LLM_API_KEYS``
    if the primary model/key rate-limits, times out, or fails schema validation.
    """
    primary = model or model_name()
    candidates = fallback_models(primary)
    keys = _api_keys()
    last_err: Optional[Exception] = None
    for idx, candidate in enumerate(candidates):
        for k_idx, api_key in enumerate(keys):
            try:
                return _generate_json_single(prompt, schema, candidate, api_key=api_key)
            except Exception as exc:
                last_err = exc
                if k_idx + 1 < len(keys):
                    print(f"⚠️ LLM key #{k_idx + 1} failed on '{candidate}' ({exc}); trying backup key...")
                    continue
                if idx + 1 < len(candidates):
                    print(f"⚠️ LLM model '{candidate}' failed ({exc}); falling back to '{candidates[idx + 1]}'...")
    raise last_err if last_err is not None else RuntimeError("No LLM model available")
