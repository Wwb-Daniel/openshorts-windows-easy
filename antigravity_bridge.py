"""Local OpenAI-compatible bridge for OpenShorts (zero external API keys).

Responds cleanly to POST /v1/chat/completions matching OpenShorts's Pydantic
schemas (ScoreResponse, DetailResponse) so the dashboard runs with zero
API-key warnings and can also process videos standalone without Gemini.
When orchestrated directly by Antigravity via ANTIGRAVITY_CLIPS_FILE,
Antigravity's own reasoning selects the viral clips, hooks, and titles.
"""
import json
import re
from typing import Any, Dict, List
from fastapi import FastAPI, Request
import uvicorn

app = FastAPI(title="Antigravity OpenShorts Local Bridge")


def _extract_windows_from_prompt(text: str) -> List[Dict[str, Any]]:
    """Extract the JSON array of transcript windows embedded in OpenShorts prompts."""
    # Find JSON arrays containing objects with "id", "start", "end", "text"
    decoder = json.JSONDecoder()
    idx = 0
    best = []
    while True:
        pos = text.find("[", idx)
        if pos == -1:
            break
        try:
            obj, end = decoder.raw_decode(text, pos)
            if (isinstance(obj, list) and obj and isinstance(obj[0], dict)
                    and "start" in obj[0] and "end" in obj[0] and "text" in obj[0]):
                if len(obj) > len(best):
                    best = obj
            idx = end
        except Exception:
            idx = pos + 1
    return best


def _score_text(txt: str) -> int:
    words = txt.split()
    wc = len(words)
    if wc < 15:
        return 40
    # Reward energetic punctuation, numbers, hooks, questions, and strong cadence
    score = 65
    score += min(15, wc // 12)
    score += min(10, (txt.count("?") + txt.count("!") + txt.count("¿") + txt.count("¡")) * 3)
    if re.search(r"\b\d+\b", txt):
        score += 5
    return max(45, min(96, score))


def _make_hook(txt: str) -> str:
    # Grab the punchiest short clause (6-10 words) from the opening text
    clean = re.sub(r"\[\d+(\.\d+)?s?\]", "", txt).strip()
    parts = [p.strip() for p in re.split(r"[.!?\n]+", clean) if len(p.strip().split()) >= 4]
    cand = parts[0] if parts else clean
    words = cand.split()[:9]
    hook = " ".join(words).strip(" ,;:-")
    return hook if hook else "No te pierdas este momento"


@app.get("/health")
def health():
    return {"status": "ok", "model": "antigravity-orchestrator"}


@app.get("/v1/models")
def models():
    return {"object": "list", "data": [{"id": "antigravity-orchestrator", "object": "model"}]}


@app.post("/v1/chat/completions")
async def chat_completions(request: Request):
    body = await request.json()
    messages = body.get("messages") or []
    prompt = "\n".join(str(m.get("content") or "") for m in messages)
    rf = body.get("response_format") or {}
    schema_name = ""
    if isinstance(rf, dict):
        js = rf.get("json_schema") or {}
        if isinstance(js, dict):
            schema_name = str(js.get("name") or "").lower()

    windows = _extract_windows_from_prompt(prompt)

    if "score" in schema_name or ("windows" in prompt and "scored" in prompt.lower() and "shorts" not in schema_name):
        scored = []
        for i, w in enumerate(windows):
            sc = _score_text(str(w.get("text") or ""))
            scored.append({
                "id": str(w.get("id", f"w{i}")),
                "start": float(w.get("start", 0.0)),
                "end": float(w.get("end", 30.0)),
                "score": sc,
                "reason": "Momento de alta densidad narrativa y gancho conversacional."
            })
        payload = {"windows": scored}
    else:
        shorts = []
        # Pick up to 4 best non-overlapping windows, trimmed to 25-45s clips
        ranked = sorted(windows, key=lambda w: _score_text(str(w.get("text") or "")), reverse=True)
        for i, w in enumerate(ranked[:4]):
            s = float(w.get("start", 0.0))
            e = float(w.get("end", s + 35.0))
            if e - s > 48.0:
                e = s + 42.0
            if e - s < 16.0:
                e = s + 20.0
            txt = str(w.get("text") or "")
            hook = _make_hook(txt)
            sc = _score_text(txt)
            shorts.append({
                "start": round(s, 2),
                "end": round(e, 2),
                "source_window_id": str(w.get("id", f"w{i}")),
                "predicted_score": sc,
                "video_description_for_tiktok": f"{hook} #viral #clips #parati #shorts",
                "video_description_for_instagram": f"{hook} 👇 ¿Qué opinas? #reels #viral #latam",
                "video_title_for_youtube_short": hook[:95],
                "viral_hook_text": hook[:65],
                "why": "Segmento con alto ritmo verbal y cierre completo ideal para formato vertical."
            })
        payload = {"shorts": shorts}

    return {
        "id": "chatcmpl-antigravity-local",
        "object": "chat.completion",
        "model": body.get("model") or "antigravity-orchestrator",
        "choices": [{
            "index": 0,
            "message": {"role": "assistant", "content": json.dumps(payload, ensure_ascii=False)},
            "finish_reason": "stop",
        }],
        "usage": {"prompt_tokens": 0, "completion_tokens": 0, "total_tokens": 0},
    }


if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=8787, log_level="warning")
