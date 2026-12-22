# 🎬 OpenShorts Easy (Edición Windows Sin Docker)

Convierte cualquier enlace de **YouTube** (podcasts, entrevistas, streams o videos largos) en **clips verticales 9:16 listos para TikTok, Instagram Reels y YouTube Shorts**, con seguimiento facial automático, subtítulos sincronizados palabra por palabra y editor integrado.

> **Sin Docker, sin suscripciones y sin marcas de agua.** Solo descargas, haces doble clic para instalar y pegas tu clave gratuita de Gemini.

---

## 📹 Ejemplos reales generados con esta herramienta

En la carpeta [`demo-clips/`](./demo-clips) tienes **4 clips reales** generados automáticamente a partir de una entrevista de *Luisito Comunica en The Wild Project* (`1080×1920`, subtítulos quemados y seguimiento facial):

| # | Clip | Duración | Score Viral | Archivo |
| :-: | :--- | :-: | :-: | :--- |
| 1 | **Luisito Comunica confiesa su deuda MILLONARIA con Hacienda 😱** | `00:57` | `96/99` | [`01_luisito_deuda_millonaria_hacienda.mp4`](./demo-clips/01_luisito_deuda_millonaria_hacienda.mp4) |
| 2 | **Pago casi la MITAD en impuestos, pero NO me voy de México 🇲🇽** | `00:52` | `95/99` | [`02_luisito_mitad_en_impuestos_mexico.mp4`](./demo-clips/02_luisito_mitad_en_impuestos_mexico.mp4) |
| 3 | **Luisito y Jordi Wild destruyen a los vendehúmos de Dubái 😂🔥** | `00:34` | `94/99` | [`03_luisito_jordiwild_vendehumos_dubai.mp4`](./demo-clips/03_luisito_jordiwild_vendehumos_dubai.mp4) |
| 4 | **Por qué Luisito Comunica empezó a crear empresas 💼🔥** | `01:00` | `93/99` | [`04_luisito_como_nacieron_sus_empresas.mp4`](./demo-clips/04_luisito_como_nacieron_sus_empresas.mp4) |

---

## 🚀 Instalación en 3 pasos (Windows 10 / 11 — Sin Docker)

### Paso 1: Descargar este proyecto
Haz clic en el botón verde **`Code` → `Download ZIP`**, descomprímelo en una carpeta (por ejemplo `C:\openshorts`), o clónalo con Git.

### Paso 2: Instalar con doble clic
Haz doble clic en **`INSTALAR.bat`**.  
El instalador se encarga de todo automáticamente:
- Instala `uv`, `FFmpeg` y `Node.js` (si no los tienes).
- Crea el entorno de Python 3.11 e instala PyTorch CPU, Whisper, MediaPipe y YOLOv8 con versiones 100% compatibles con Windows.
- Instala el panel web de React/Vite y crea tu archivo `.env`.

> *Nota: si es la primera vez que instalas Node.js o FFmpeg en tu PC, puede pedirte cerrar y volver a abrir `INSTALAR.bat` una sola vez para recargar el PATH.*

### Paso 3: Iniciar y pegar tu API Key gratuita
1. Haz doble clic en **`INICIAR.bat`**. Se abrirá automáticamente tu navegador en `http://127.0.0.1:5175/#app`.
2. Entra en **`Settings`** (menú izquierdo) y pega tu **Google Gemini API Key** (puedes crear una gratis en [Google AI Studio](https://aistudio.google.com/app/apikey)).
3. Entra en **`Clip Generator` → `Video URL`**, pega cualquier enlace de YouTube, elige formato **`9:16`** y pulsa **`Generate Clips`**.

> La primera vez que proceses un video descargará automáticamente el modelo `faster-whisper` (~145 MB). En CPU un video de 7 minutos tarda unos 5–8 minutos en renderizar todos sus clips.

---

## ✨ Qué mejoras incluye esta edición para Windows

- **Instalación nativa sin Docker** (`INSTALAR.bat` + `INICIAR.bat` + `requirements-windows.txt`).
- **Compatibilidad nativa con Windows:** shim de bloqueo de archivos (`fcntl.py`), corrección del bug offline de HuggingFace en `transcribe_backends.py`, guarda de `resource` en `main.py`, y soporte `mediapipe==0.10.21` + `numpy<2`.
- **Enlace directo a proyectos:** soporta `#app?job=<id>` para abrir resultados guardados al instante.
- **Modo 100% local opcional:** compatible con **Ollama** o **LM Studio** (solo edita `LLM_BASE_URL` en `.env`).

---

## 📄 Licencia y créditos

Basado en el proyecto open source **[mutonby/openshorts](https://github.com/mutonby/openshorts)** bajo licencia **MIT** (ver [`LICENSE`](./LICENSE) y [`NOTICE`](./NOTICE)).
