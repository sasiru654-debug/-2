@echo off
chcp 932 >nul
cd /d "%~dp0"
if exist "%~dp0updater\StartPhotoToolsNetUpdater.vbs" (
    start "" wscript.exe "%~dp0updater\StartPhotoToolsNetUpdater.vbs"
) else (
    echo [ƒGƒ‰[] updater\StartPhotoToolsNetUpdater.vbs ‚ªŒ©‚Â‚©‚è‚Ü‚¹‚ñB
    pause
)
