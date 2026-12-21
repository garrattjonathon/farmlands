@echo off
rem Starts the Farmlands app: builds it, starts Kestrel and opens the browser.
rem Any options are passed to scripts\run.ps1, for example: run.bat -Port 5050 -NoBrowser
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run.ps1" %*
set "exitcode=%ERRORLEVEL%"

rem When started by double-clicking, keep the window open so a failure message can be read.
if not "%exitcode%"=="0" (
    echo %cmdcmdline% | find /i "%~nx0" >nul && pause
)
exit /b %exitcode%
