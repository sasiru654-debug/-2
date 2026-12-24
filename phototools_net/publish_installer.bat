@echo off
setlocal EnableExtensions

echo ====================================================================
echo  PhotoTools 単一ファイルインストーラー (.exe) 一括生成
echo ====================================================================
echo.
echo  [仕様] 外部ツール不要 (.NET SDK のみで生成)
echo  [仕様] 未導入PCは新規インストール、既導入PCは自動アップデートとして動作
echo  [出力] publish\Installer\
echo         - PhotoTools_Setup.exe        (通常版 本体・ギガファイル便統合)
echo         - PhotoTools_Public_Setup.exe (配布版 配布モード専用: 引数 PublicApp / All)
echo         - GigaFileUploader_Setup.exe  (ギガファイル便単体)
echo.

set "ROOT_DIR=%~dp0"
if "%ROOT_DIR:~-1%"=="\" set "ROOT_DIR=%ROOT_DIR:~0,-1%"

set "BUILD_TARGET=%~1"
if "%BUILD_TARGET%"=="" set "BUILD_TARGET=Both"

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT_DIR%\updater\BuildSingleFileInstaller.ps1" -TargetDir "%ROOT_DIR%" -Target "%BUILD_TARGET%"
set "RC=%ERRORLEVEL%"
echo.

if not "%RC%"=="0" (
    echo [ERROR] 単一ファイルインストーラーの生成に失敗しました [ExitCode=%RC%]
    echo 上記のログをご確認ください。
    pause
    exit /b %RC%
)

echo [OK] 単一ファイルインストーラーの生成が完了しました。
echo 出力フォルダ: %ROOT_DIR%\publish\Installer
echo.
pause
exit /b 0
