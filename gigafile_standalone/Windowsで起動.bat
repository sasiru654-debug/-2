@echo off
cd /d "%~dp0"

where pyw >nul 2>nul
if %ERRORLEVEL%==0 (
  py -3 -c "import tkinter" >nul 2>nul
  if %ERRORLEVEL%==0 (
    start "" pyw -3 "%~dp0gigafile_uploader.py" %*
    exit /b 0
  )
)

where pythonw >nul 2>nul
if %ERRORLEVEL%==0 (
  python -c "import tkinter" >nul 2>nul
  if %ERRORLEVEL%==0 (
    start "" pythonw "%~dp0gigafile_uploader.py" %*
    exit /b 0
  )
)

where python >nul 2>nul
if %ERRORLEVEL%==0 (
  python -c "import tkinter" >nul 2>nul
  if %ERRORLEVEL%==0 (
    python "%~dp0gigafile_uploader.py" %*
    exit /b %ERRORLEVEL%
  )
)

echo ============================================================
echo  ギガファイル便 かんたん送信ツール（Windows 初回セットアップ）
echo ============================================================
echo.
echo このツールを動かすための Python 3 がまだ入っていません。
set /p ANS="今すぐ自動インストールを実行しますか？ [Y/n]: "
if /i "%ANS%"=="n" exit /b 1

call "%~dp0install\Windows_自動セットアップ.bat"
if %ERRORLEVEL% NEQ 0 exit /b 1

echo.
echo セットアップが完了しました。もう一度「Windowsで起動.bat」を開いてください。
pause
exit /b 0
