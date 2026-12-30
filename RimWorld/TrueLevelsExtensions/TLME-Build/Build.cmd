@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -File "%~dp0Build.ps1"
pause
