@echo off
rem Removes the 4 GB flag from bin\x86\mars.exe again. See README.txt.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0SOS 4GB Patch.ps1" -Undo %*
set rc=%errorlevel%
echo.
pause
exit /b %rc%
