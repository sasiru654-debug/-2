@echo off
cd /d "%~dp0"
echo ============================================================
echo  PhotoTools.Net ビルド・キャッシュ初期化・SDK診断ツール
echo ============================================================
echo.
echo [1] インストール済み .NET SDK 一覧:
dotnet --list-sdks
echo.
echo [2] キャッシュ初期化 (.vs / bin / obj):
if exist ".vs" rd /s /q ".vs" 2>nul
for /d /r %%d in (bin obj) do @if exist "%%d" rd /s /q "%%d" 2>nul
echo 完了
echo.
echo [3] 事前復元 (dotnet restore --force):
dotnet restore PhotoTools.sln --force
if %ERRORLEVEL% NEQ 0 goto :FAIL
echo.
echo [4] ソリューションのビルド検証 (PhotoTools.sln):
dotnet build PhotoTools.sln --no-restore -v minimal
if %ERRORLEVEL% NEQ 0 goto :FAIL
echo.
echo [5] 自動テスト実行 (PhotoTools.Tests):
dotnet run --project tests\PhotoTools.Tests\PhotoTools.Tests.vbproj --no-build
if %ERRORLEVEL% NEQ 0 goto :FAIL
echo ============================================================
echo [成功] 全4プロジェクトのビルドとテストが完了しました。
echo Visual Studio 2026 で PhotoTools.sln を開いてください。
echo ============================================================
pause
exit /b 0
:FAIL
echo.
echo ============================================================
echo [失敗] エラーが発生しました。上のメッセージをそのまま共有してください。
echo ============================================================
pause
exit /b 1
