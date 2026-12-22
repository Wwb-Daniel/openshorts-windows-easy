# 🎬 OpenShorts Windows (Edición `.exe` — Sin Docker ni Node.js)

Convierte cualquier enlace de **YouTube** (podcasts, entrevistas, streams o videos largos) en **clips verticales 9:16 listos para TikTok, Instagram Reels y YouTube Shorts**, con seguimiento facial automático, subtítulos sincronizados palabra por palabra y editor integrado.

> **Sin Docker, sin Node.js, sin suscripciones y sin marcas de agua.** Descargas un solo `.exe`, haces clic en **Instalar e Iniciar**, pegas tu clave gratuita de Gemini y listo.

---

## ⬇️ Descarga directa (Recomendado — 1 solo archivo)

👉 **[Descargar `OpenShorts.exe` desde Releases (última versión)](https://github.com/Wwb-Daniel/openshorts-windows-easy/releases/latest)**

### Cómo usarlo en 3 pasos:
1. Descarga **`OpenShorts.exe`** desde el enlace de arriba y haz doble clic. *(Si Windows SmartScreen pregunta, pulsa "Más información" → "Ejecutar de todas formas", es un ejecutable open source compilado desde [`launcher/OpenShortsLauncher.cs`](./launcher/OpenShortsLauncher.cs)).*
2. Elige tu modelo favorito de **NVIDIA NIM** (incluye **6 modelos** con rotación/fallback automático: `nemotron-3.5-super-vl-120b-a12b`, `qwen/qwen4-35b-a3b`, `nemotron-3.5-lightning-30b-a3b`, `kimi-k3.1-pro`, `minimax-m3.1-flash` y `glm-5.3-flash`), pega tu clave gratuita `nvapi-...` ([créala gratis en NVIDIA Build](https://build.nvidia.com/settings/api-keys)) y pulsa **`Instalar e Iniciar OpenShorts`**.
3. Se abrirá automáticamente `http://127.0.0.1:8000/#app`: entra en **`Clip Generator` → `Video URL`**, pega cualquier enlace de YouTube y pulsa **`Generate Clips`**. *(También funciona con Gemini API Key en `Settings` si prefieres).*

> La primera vez que proceses un video descargará automáticamente el modelo `faster-whisper` (~145 MB). En CPU un video de 7 minutos tarda unos 5–8 minutos en renderizar todos sus clips.

---

## 📹 Ejemplos reales generados con esta herramienta

En la carpeta [`demo-clips/`](./demo-clips) (y también adjuntos en el [Release v1.0.0](https://github.com/Wwb-Daniel/openshorts-windows-easy/releases/latest)) tienes **4 clips reales** generados automáticamente a partir de una entrevista de *Luisito Comunica en The Wild Project* (`1080×1920`, subtítulos quemados y seguimiento facial):

| # | Clip | Duración | Score Viral | Archivo |
| :-: | :--- | :-: | :-: | :--- |
| 1 | **Luisito Comunica confiesa su deuda MILLONARIA con Hacienda 😱** | `00:57` | `96/99` | [`01_luisito_deuda_millonaria_hacienda.mp4`](./demo-clips/01_luisito_deuda_millonaria_hacienda.mp4) |
| 2 | **Pago casi la MITAD en impuestos, pero NO me voy de México 🇲🇽** | `00:52` | `95/99` | [`02_luisito_mitad_en_impuestos_mexico.mp4`](./demo-clips/02_luisito_mitad_en_impuestos_mexico.mp4) |
| 3 | **Luisito y Jordi Wild destruyen a los vendehúmos de Dubái 😂🔥** | `00:34` | `94/99` | [`03_luisito_jordiwild_vendehumos_dubai.mp4`](./demo-clips/03_luisito_jordiwild_vendehumos_dubai.mp4) |
| 4 | **Por qué Luisito Comunica empezó a crear empresas 💼🔥** | `01:00` | `93/99` | [`04_luisito_como_nacieron_sus_empresas.mp4`](./demo-clips/04_luisito_como_nacieron_sus_empresas.mp4) |

---

## 🛠️ Opción alternativa (sin `.exe`, con scripts `.bat`)

Si prefieres descargar el código en ZIP (`Code` → `Download ZIP`):
1. Haz doble clic en **`INSTALAR.bat`**.
2. Haz doble clic en **`INICIAR.bat`**.

---

## ✨ Qué mejoras incluye esta edición para Windows

- **Ejecutable nativo `OpenShorts.exe`** (`.NET Framework 4.8` incluido en Windows 10/11, cero runtimes adicionales) con instalador visual, progreso en tiempo real y cierre limpio del servidor.
- **Un solo puerto (`:8000`) sin Node.js:** el dashboard de React viene precompilado (`dashboard/dist/`) y servido directo por FastAPI.
- **Compatibilidad nativa con Windows:** shim `fcntl.py`, corrección del bug offline de HuggingFace en `transcribe_backends.py`, guarda de `resource` en `main.py`, y dependencias validadas (`mediapipe==0.10.21` + `numpy<2`).
- **Modo 100% local opcional:** compatible con **Ollama** o **LM Studio** (solo edita `LLM_BASE_URL` en `.env`).

---

## 📄 Licencia y créditos

Basado en el proyecto open source **[mutonby/openshorts](https://github.com/mutonby/openshorts)** bajo licencia **MIT** (ver [`LICENSE`](./LICENSE) y [`NOTICE`](./NOTICE)).
