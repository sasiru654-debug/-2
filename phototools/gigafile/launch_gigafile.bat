@echo off
chcp 932 >nul
setlocal
set "SCRIPT_DIR=%~dp0"
set "PS_SCRIPT=%SCRIPT_DIR%send_to_gigafile.ps1"
set "LAUNCH_VBS=%SCRIPT_DIR%..\common\LaunchHidden.vbs"
if not exist "%PS_SCRIPT%" (
    echo [ERROR] send_to_gigafile.ps1 not found: "%PS_SCRIPT%"
    pause
    exit /b 1
)
if exist "%LAUNCH_VBS%" (
    start "" wscript.exe //nologo "%LAUNCH_VBS%" "%PS_SCRIPT%" -CallbackResultFile "" %*
) else (
    start "" /b powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -WindowStyle Hidden -File "%PS_SCRIPT%" -CallbackResultFile "" %*
)
endlocal
exit /b 0
