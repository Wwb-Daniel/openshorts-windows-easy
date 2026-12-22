@echo off
chcp 65001 >nul
title OpenShorts - Iniciando...
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
    echo No se encontro el entorno virtual. Ejecuta primero INSTALAR.bat
    pause
    exit /b 1
)

if not exist ".env" copy /y ".env.windows.example" ".env" >nul

echo ============================================================
echo   Iniciando OpenShorts (Modo Nativo Windows - Sin Docker)
echo ============================================================
echo.
echo [1/2] Arrancando Backend en http://127.0.0.1:8000 ...
start "OpenShorts Backend" /min cmd /c "cd /d "%~dp0" && .venv\Scripts\python.exe -m uvicorn app:app --host 127.0.0.1 --port 8000"

timeout /t 3 /nobreak >nul

echo [2/2] Arrancando Dashboard en http://127.0.0.1:5175/#app ...
start "" "http://127.0.0.1:5175/#app"

set "VITE_PROXY_TARGET=http://127.0.0.1:8000"
cd /d "%~dp0dashboard"
call npx vite --port 5175 --host 127.0.0.1
