@echo off
title SecondLife-Setup.exe bauen
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Installer bauen.ps1"
echo.
pause
