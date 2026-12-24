@echo off
setlocal EnableExtensions

echo ====================================================================
echo  PhotoTools (配布版 / 配布モード専用) インストーラー生成
echo ====================================================================
echo.
echo  [出力] publish\Installer\PhotoTools_Public_Setup.exe
echo  [仕様] MEGA・LuminarおよびOFF機能のUIを非表示にした配布版パッケージを生成
echo.

set "ROOT_DIR=%~dp0"
if "%ROOT_DIR:~-1%"=="\" set "ROOT_DIR=%ROOT_DIR:~0,-1%"

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%\updater\BuildSingleFileInstaller.ps1" -TargetDir "%ROOT_DIR%" -Target "PublicApp"
set "RC=%ERRORLEVEL%"
echo.

if not "%RC%"=="0" (
    echo [ERROR] 配布版インストーラーの生成に失敗しました [ExitCode=%RC%]
    echo 上記のログをご確認ください。
    pause
    exit /b %RC%
)

echo [OK] 配布版インストーラー (PhotoTools_Public_Setup.exe) の生成が完了しました。
echo 出力フォルダ: %ROOT_DIR%\publish\Installer
echo.
pause
exit /b 0
