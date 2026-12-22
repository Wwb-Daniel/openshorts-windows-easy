@echo off
chcp 65001 >nul
title OpenShorts Windows - Instalador Automatico (Sin Docker)
cd /d "%~dp0"

echo ============================================================
echo   OPENSHORTS - INSTALADOR AUTOMATICO PARA WINDOWS (SIN DOCKER)
echo ============================================================
echo.

echo [1/5] Verificando herramientas base (uv, FFmpeg, Node.js)...
where uv >nul 2>&1
if errorlevel 1 (
    echo Instalando uv via winget...
    winget install --id astral-sh.uv -e --accept-source-agreements --accept-package-agreements
)

where ffmpeg >nul 2>&1
if errorlevel 1 (
    echo Instalando FFmpeg via winget...
    winget install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements
)

where node >nul 2>&1
if errorlevel 1 (
    echo Instalando Node.js LTS via winget...
    winget install --id OpenJS.NodeJS.LTS -e --accept-source-agreements --accept-package-agreements
)

REM Refrescar PATH para la sesion actual por si se instalaron herramientas nuevas
for /f "tokens=2*" %%A in ('reg query "HKCU\Environment" /v Path 2^>nul') do set "USER_PATH=%%B"
for /f "tokens=2*" %%A in ('reg query "HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Environment" /v Path 2^>nul') do set "SYS_PATH=%%B"
set "PATH=%USER_PATH%;%SYS_PATH%;%LOCALAPPDATA%\Microsoft\WinGet\Links;%ProgramFiles%\nodejs;%PATH%"

echo.
echo [2/5] Creando entorno virtual Python 3.11 con uv...
uv python install 3.11
if errorlevel 1 goto :error
uv venv --python 3.11 .venv
if errorlevel 1 goto :error

echo.
echo [3/5] Instalando PyTorch CPU y dependencias de IA (puede tardar 2-5 min)...
uv pip install --python .venv\Scripts\python.exe --index-url https://download.pytorch.org/whl/cpu torch==2.11.0 torchvision==0.26.0
if errorlevel 1 goto :error
uv pip install --python .venv\Scripts\python.exe --extra-index-url https://download.pytorch.org/whl/cpu --index-strategy unsafe-best-match -r requirements-windows.txt
if errorlevel 1 goto :error

echo.
echo [4/5] Instalando interfaz web (dashboard)...
pushd dashboard
call npm install --no-audit --no-fund
if errorlevel 1 (
    popd
    goto :error
)
if exist "node_modules\esbuild\install.js" node node_modules\esbuild\install.js
popd

echo.
echo [5/5] Configurando .env y descargando modelo ligero de seguimiento facial...
if not exist ".env" copy /y ".env.windows.example" ".env" >nul
.venv\Scripts\python.exe -c "from ultralytics import YOLO; YOLO('yolov8n.pt')"

echo.
echo ============================================================
echo   INSTALACION COMPLETADA CON EXITO
echo ============================================================
echo.
echo Siguiente paso:
echo   1. Haz doble clic en INICIAR.bat
echo   2. En la web que se abre, ve a Settings y pega tu Gemini API Key
echo      (gratis en https://aistudio.google.com/app/apikey)
echo   3. Ve a Clip Generator, pega cualquier URL de YouTube y listo!
echo.
pause
exit /b 0

:error
echo.
echo [ERROR] Algo fallo durante la instalacion.
echo Si acabas de instalar uv, FFmpeg o Node.js por primera vez,
echo cierra esta ventana y vuelve a ejecutar INSTALAR.bat para recargar el PATH.
pause
exit /b 1
