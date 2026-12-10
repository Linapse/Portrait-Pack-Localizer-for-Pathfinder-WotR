@echo off
setlocal DisableDelayedExpansion
echo Script folder: "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0wotr_build.ps1"
echo.
pause