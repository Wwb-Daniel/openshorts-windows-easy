# Launch OpenShorts natively on Windows (no Docker, no external API keys required)
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$NodeDir = "C:\Users\Lider SK\.lmstudio\.internal\utils"
if (Test-Path "$NodeDir\node.exe") {
    $env:PATH = "$NodeDir;$env:PATH"
}

Write-Host "Starting Antigravity Local LLM Bridge on http://127.0.0.1:8787 ..." -ForegroundColor Magenta
$bridge = Start-Process -FilePath "$Root\.venv\Scripts\python.exe" `
    -ArgumentList "antigravity_bridge.py" `
    -WorkingDirectory $Root -PassThru

Write-Host "Starting OpenShorts Backend on http://127.0.0.1:8000 ..." -ForegroundColor Cyan
$backend = Start-Process -FilePath "$Root\.venv\Scripts\python.exe" `
    -ArgumentList "-m", "uvicorn", "app:app", "--host", "127.0.0.1", "--port", "8000" `
    -WorkingDirectory $Root -PassThru

Write-Host "Starting OpenShorts Dashboard on http://localhost:5175 ..." -ForegroundColor Green
$env:VITE_PROXY_TARGET = "http://127.0.0.1:8000"
Set-Location "$Root\dashboard"
try {
    npx vite --port 5175 --host 127.0.0.1
} finally {
    if ($backend -and -not $backend.HasExited) {
        Stop-Process -Id $backend.Id -Force -ErrorAction SilentlyContinue
    }
    if ($bridge -and -not $bridge.HasExited) {
        Stop-Process -Id $bridge.Id -Force -ErrorAction SilentlyContinue
    }
}
