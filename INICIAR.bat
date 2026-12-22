@echo off
chcp 65001 >nul
title OpenShorts - Ejecutandose en http://127.0.0.1:8000/#app
cd /d "%~dp0"

if not exist ".venv\Scripts\python.exe" (
    echo No se encontro el entorno virtual. Ejecuta primero INSTALAR.bat
    pause
    exit /b 1
)

if not exist ".env" copy /y ".env.windows.example" ".env" >nul

echo ============================================================
echo   OpenShorts corriendo en http://127.0.0.1:8000/#app
echo   (Cierra esta ventana cuando termines de usarlo)
echo ============================================================
echo.
start "" "http://127.0.0.1:8000/#app"
.venv\Scripts\python.exe -m uvicorn app:app --host 127.0.0.1 --port 8000
