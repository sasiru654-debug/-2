@echo off
setlocal EnableExtensions

echo ============================================================
echo  ギガファイル便 かんたん送信ツール - Windows用 自動セットアップ
echo ============================================================
echo.

set "APP_DIR=%~dp0.."
for %%I in ("%APP_DIR%") do set "APP_DIR=%%~fI"
set "LAUNCH_BAT=%APP_DIR%\Windowsで起動.bat"

echo [1/2] Python 3 の導入状態を確認しています...
where python >nul 2>&1
if errorlevel 1 (
    where py >nul 2>&1
    if errorlevel 1 (
        echo Python 3 が見つかりませんでした。winget で公式 Python 3.12 を導入します。
        where winget >nul 2>&1
        if errorlevel 1 (
            echo [案内] winget が利用できない環境です。
            echo Microsoft Store または https://www.python.org/downloads/windows/ から
            echo Python 3 をインストールしてください（「Add python.exe to PATH」にチェック）。
            pause
            exit /b 1
        )
        winget install --id Python.Python.3.12 -e --source winget --accept-package-agreements --accept-source-agreements
        if errorlevel 1 (
            echo [エラー] Python 3 の自動インストールに失敗しました。
            echo https://www.python.org/downloads/windows/ から手動で導入してください。
            pause
            exit /b 1
        )
        echo Python 3 のインストールが完了しました。
    ) else (
        echo 既存の Python (py ランチャー) を検出しました。
    )
) else (
    echo 既存の Python を検出しました。
)

echo.
echo [2/2] デスクトップ・スタートメニュー・「送る (SendTo)」にショートカットを作成できます。
set "CREATE_SC=Y"
set /p "CREATE_SC=ショートカットと「送る」を登録しますか？ [Y/n] (既定: Y): "
if /i "%CREATE_SC%"=="N" goto :done

if not exist "%LAUNCH_BAT%" (
    echo [警告] 起動スクリプトが見つかりません: %LAUNCH_BAT%
    goto :done
)

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ws = New-Object -ComObject WScript.Shell; " ^
  "$bat = $env:LAUNCH_BAT; $dir = $env:APP_DIR; " ^
  "$desktop = [Environment]::GetFolderPath('DesktopDirectory'); " ^
  "$programs = [Environment]::GetFolderPath('Programs'); " ^
  "$sendto = [Environment]::GetFolderPath('SendTo'); " ^
  "$targets = @( " ^
  "  (Join-Path $desktop 'ギガファイル便 かんたん送信ツール.lnk'), " ^
  "  (Join-Path $programs 'ギガファイル便 かんたん送信ツール.lnk'), " ^
  "  (Join-Path $sendto 'ギガファイル便で送る.lnk') " ^
  "); " ^
  "foreach ($lnk in $targets) { " ^
  "  $s = $ws.CreateShortcut($lnk); " ^
  "  $s.TargetPath = $bat; " ^
  "  $s.WorkingDirectory = $dir; " ^
  "  $s.Description = 'ギガファイル便 かんたん送信ツール'; " ^
  "  $s.Save(); " ^
  "}"

if errorlevel 1 (
    echo [警告] ショートカット作成中に一部エラーが発生しました。
) else (
    echo ・デスクトップショートカットを作成しました。
    echo ・スタートメニューショートカットを作成しました。
    echo ・右クリック「送る (SendTo)」へ登録しました。
    echo ※フォルダを移動した場合は、もう一度このセットアップを実行すると最新化できます。
)

:done
echo.
echo ============================================================
echo  セットアップが完了しました！
echo  デスクトップのアイコン、または「Windowsで起動.bat」から起動できます。
echo  ※ショートカットを削除したい場合は「install\Windows_ショートカット解除.bat」を実行してください。
echo ============================================================
pause
exit /b 0
