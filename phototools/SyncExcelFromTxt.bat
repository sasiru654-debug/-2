@echo off
chcp 932 >nul
cd /d "%~dp0"
start "" wscript.exe //nologo "%~dp0common\LaunchHidden.vbs" "%~dp0workflow\SyncExcelFromTxt.ps1" %*
exit /b 0
