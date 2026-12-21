@echo off
rem Sets the 4 GB "Large Address Aware" flag on bin\x86\mars.exe. See README.txt.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0SOS 4GB Patch.ps1" %*
set rc=%errorlevel%
echo.
pause
exit /b %rc%
