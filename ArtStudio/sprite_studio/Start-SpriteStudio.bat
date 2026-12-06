@echo off
title DARKLIGHT SPRITE STUDIO 2.0
cd /d "%~dp0"
echo Iniciando DARKLIGHT SPRITE STUDIO 2.0 em http://127.0.0.1:8765 ...
start "" cmd /c "timeout /t 1 /nobreak >nul && start http://127.0.0.1:8765"
python "%~dp0server.py"
pause
