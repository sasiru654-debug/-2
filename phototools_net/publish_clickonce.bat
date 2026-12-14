@echo off
chcp 932 >nul
setlocal EnableExtensions

echo ============================================================
echo  PhotoTools VB.NET ClickOnce インストーラー一括出力
echo  [1] PhotoTools 本体（ギガファイル便同時導入対応）
echo  [2] ギガファイル便アップローダー 単体配布用
echo  (軽量フレームワーク依存 / .NET 11未導入時は自動ダウンロード / 過去バージョン自動整理)
echo ============================================================
echo.

cd /d "%~dp0"

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "MSBUILD="
if exist "%VSWHERE%" (
    for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do (
        set "MSBUILD=%%i"
    )
)

if not defined MSBUILD (
    echo [エラー] Visual Studio の MSBuild.exe が見つかりませんでした。
    echo ClickOnce の setup.exe 生成には Visual Studio 2026 / 2022 が必要です。
    echo.
    echo [手動で発行する手順]
    echo  1. PhotoTools.sln を Visual Studio で開く
    echo  2. PhotoTools.App を右クリック -^> [発行] -^> ClickOnceProfile -^> [発行]
    echo     出力先: publish\ClickOnce\setup.exe
    echo  3. PhotoTools.GigaFile を右クリック -^> [発行] -^> ClickOnceProfile -^> [発行]
    echo     出力先: publish\ClickOnce_GigaFile\setup.exe
    echo.
    pause
    exit /b 1
)

set "APP_PROJ=%~dp0src\PhotoTools.App\PhotoTools.App.vbproj"
set "APP_PROFILE=%~dp0src\PhotoTools.App\My Project\PublishProfiles\ClickOnceProfile.pubxml"
set "OUT_APP=%~dp0publish\ClickOnce"
set "APP_STAGE=%~dp0src\PhotoTools.App\bin\Release\net11.0-windows\win-x64\app.publish"

set "GIGA_PROJ=%~dp0src\PhotoTools.GigaFile\PhotoTools.GigaFile.vbproj"
set "GIGA_PROFILE=%~dp0src\PhotoTools.GigaFile\My Project\PublishProfiles\ClickOnceProfile.pubxml"
set "OUT_GIGA=%~dp0publish\ClickOnce_GigaFile"
set "GIGA_STAGE=%~dp0src\PhotoTools.GigaFile\bin\Release\net11.0-windows\win-x64\app.publish"

if not exist "%APP_PROFILE%" (
    echo [エラー] 発行プロファイルが見つかりません: "%APP_PROFILE%"
    pause
    exit /b 1
)
if not exist "%GIGA_PROFILE%" (
    echo [エラー] 発行プロファイルが見つかりません: "%GIGA_PROFILE%"
    pause
    exit /b 1
)

echo [1/3] パッケージ復元 (dotnet restore / nuget.org)...
dotnet restore PhotoTools.sln -r win-x64 --source https://api.nuget.org/v3/index.json
if errorlevel 1 (
    echo [エラー] dotnet restore に失敗しました。インターネット接続または NuGet ソース設定を確認してください。
    pause
    exit /b 1
)

REM --- Visual Studio 側の .NET 11 Desktop Runtime Bootstrapper パッケージ有無を自動検出 ---
set "DOTNET11_BOOT="
if exist "%~dp0updater\ResolveDotNet11Bootstrapper.ps1" (
    for /f "usebackq tokens=*" %%b in (`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0updater\ResolveDotNet11Bootstrapper.ps1" 2^>nul`) do (
        if not defined DOTNET11_BOOT set "DOTNET11_BOOT=%%b"
    )
)
if defined DOTNET11_BOOT (
    echo [前提条件] .NET 11 Bootstrapper 検出: %DOTNET11_BOOT% ^(未導入PCでは setup.exe が自動ダウンロード^)
    set "BOOT_PROP=/p:DotNet11BootstrapperCode=%DOTNET11_BOOT%"
) else (
    echo [前提条件] 軽量フレームワーク依存モードで発行します ^(未導入PCでは起動時に .NET 11 ダウンロード案内を表示^)
    set "BOOT_PROP="
)

REM --- PhotoTools 本体の次回 ClickOnce リビジョンを自動決定（前回発行済みの .application より必ず +1 以上にする） ---
set "APP_REV=1"
for /f "usebackq tokens=*" %%r in (`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0updater\NextClickOnceRevision.ps1" -PubxmlPath "%APP_PROFILE%" -PublishedDir "%OUT_APP%"`) do set "APP_REV=%%r"

echo.
echo [2/3] PhotoTools 本体 ClickOnce 発行 (軽量フレームワーク依存 / Revision=%APP_REV%)...
echo 使用 MSBuild: "%MSBUILD%"
echo 使用 Profile: "%APP_PROFILE%"
if exist "%OUT_APP%" rmdir /s /q "%OUT_APP%"
if exist "%APP_STAGE%" rmdir /s /q "%APP_STAGE%"
mkdir "%OUT_APP%" >nul 2>&1

"%MSBUILD%" "%APP_PROJ%" ^
  /t:Publish ^
  /p:Configuration=Release ^
  /p:PublishProtocol=ClickOnce ^
  /p:PublishProfile="%APP_PROFILE%" ^
  /p:PublishProfileFullPath="%APP_PROFILE%" ^
  /p:ApplicationRevision=%APP_REV% ^
  /p:SelfContained=False ^
  /p:BootstrapperEnabled=True ^
  /p:GenerateBootstrapper=True ^
  /p:BootstrapperComponentsLocation=HomeSite ^
  /p:IsWebBootstrapper=True ^
  %BOOT_PROP% ^
  /m /fl /flp:logfile=publish_app.log;verbosity=minimal
if errorlevel 1 (
    echo.
    echo [エラー] PhotoTools 本体の ClickOnce 発行に失敗しました。
    if exist publish_app.log type publish_app.log
    pause
    exit /b 1
)

set "APP_SRC="
if exist "%APP_STAGE%\setup.exe" (
    set "APP_SRC=%APP_STAGE%"
) else (
    for /f "delims=" %%f in ('dir /b /s "%~dp0src\PhotoTools.App\bin\Release\setup.exe" 2^>nul') do (
        set "APP_SRC=%%~dpf"
    )
)
if defined APP_SRC if "%APP_SRC:~-1%"=="\" set "APP_SRC=%APP_SRC:~0,-1%"

if defined APP_SRC (
    echo [整理] 最新バージョンの ClickOnce 配布ファイルのみを publish\ClickOnce へ配置します...
    copy /y "%APP_SRC%\setup.exe" "%OUT_APP%\" >nul
    copy /y "%APP_SRC%\*.application" "%OUT_APP%\" >nul
    if exist "%APP_SRC%\Application Files" (
        xcopy /e /i /y /q "%APP_SRC%\Application Files" "%OUT_APP%\Application Files" >nul
    )
)
if exist "%~dp0updater\CleanOldClickOnceVersions.ps1" (
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0updater\CleanOldClickOnceVersions.ps1" -PublishedDir "%OUT_APP%" >nul 2>&1
)

if not exist "%OUT_APP%\setup.exe" (
    echo.
    echo [エラー] MSBuild は完了しましたが "%OUT_APP%\setup.exe" が生成されませんでした。
    echo Visual Studio Installer で [.NET デスクトップ開発] 内の
    echo [ClickOnce 発行ツール] コンポーネントが導入されているか確認してください。
    echo.
    echo ※ClickOnce を使わずに単体インストーラーを作る場合は publish_installer.bat も利用できます。
    if exist publish_app.log (
        echo --- publish_app.log ---
        type publish_app.log
    )
    pause
    exit /b 1
)

REM --- ギガファイル便単体の次回 ClickOnce リビジョンを自動決定 ---
set "GIGA_REV=1"
for /f "usebackq tokens=*" %%r in (`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0updater\NextClickOnceRevision.ps1" -PubxmlPath "%GIGA_PROFILE%" -PublishedDir "%OUT_GIGA%"`) do set "GIGA_REV=%%r"

echo.
echo [3/3] ギガファイル便アップローダー 単体 ClickOnce 発行 (軽量フレームワーク依存 / Revision=%GIGA_REV%)...
echo 使用 Profile: "%GIGA_PROFILE%"
if exist "%OUT_GIGA%" rmdir /s /q "%OUT_GIGA%"
if exist "%GIGA_STAGE%" rmdir /s /q "%GIGA_STAGE%"
mkdir "%OUT_GIGA%" >nul 2>&1

"%MSBUILD%" "%GIGA_PROJ%" ^
  /t:Publish ^
  /p:Configuration=Release ^
  /p:PublishProtocol=ClickOnce ^
  /p:PublishProfile="%GIGA_PROFILE%" ^
  /p:PublishProfileFullPath="%GIGA_PROFILE%" ^
  /p:ApplicationRevision=%GIGA_REV% ^
  /p:SelfContained=False ^
  /p:BootstrapperEnabled=True ^
  /p:GenerateBootstrapper=True ^
  /p:BootstrapperComponentsLocation=HomeSite ^
  /p:IsWebBootstrapper=True ^
  %BOOT_PROP% ^
  /m /fl /flp:logfile=publish_gigafile.log;verbosity=minimal
if errorlevel 1 (
    echo.
    echo [エラー] ギガファイル便単体の ClickOnce 発行に失敗しました。
    if exist publish_gigafile.log type publish_gigafile.log
    pause
    exit /b 1
)

set "GIGA_SRC="
if exist "%GIGA_STAGE%\setup.exe" (
    set "GIGA_SRC=%GIGA_STAGE%"
) else (
    for /f "delims=" %%f in ('dir /b /s "%~dp0src\PhotoTools.GigaFile\bin\Release\setup.exe" 2^>nul') do (
        set "GIGA_SRC=%%~dpf"
    )
)
if defined GIGA_SRC if "%GIGA_SRC:~-1%"=="\" set "GIGA_SRC=%GIGA_SRC:~0,-1%"

if defined GIGA_SRC (
    echo [整理] 最新バージョンの ClickOnce 配布ファイルのみを publish\ClickOnce_GigaFile へ配置します...
    copy /y "%GIGA_SRC%\setup.exe" "%OUT_GIGA%\" >nul
    copy /y "%GIGA_SRC%\*.application" "%OUT_GIGA%\" >nul
    if exist "%GIGA_SRC%\Application Files" (
        xcopy /e /i /y /q "%GIGA_SRC%\Application Files" "%OUT_GIGA%\Application Files" >nul
    )
)
if exist "%~dp0updater\CleanOldClickOnceVersions.ps1" (
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0updater\CleanOldClickOnceVersions.ps1" -PublishedDir "%OUT_GIGA%" >nul 2>&1
)

if not exist "%OUT_GIGA%\setup.exe" (
    echo.
    echo [エラー] MSBuild は完了しましたが "%OUT_GIGA%\setup.exe" が生成されませんでした。
    echo Visual Studio Installer で [ClickOnce 発行ツール] が導入されているか確認してください。
    if exist publish_gigafile.log (
        echo --- publish_gigafile.log ---
        type publish_gigafile.log
    )
    pause
    exit /b 1
)

if exist publish_app.log del /q publish_app.log
if exist publish_gigafile.log del /q publish_gigafile.log

echo.
echo ============================================================
echo  2種類の軽量 ClickOnce インストーラー出力が完了しました！
echo ------------------------------------------------------------
echo  [PhotoTools 本体（ギガファイル便同時導入）]
echo    %OUT_APP%\setup.exe  (Revision=%APP_REV%)
echo.
echo  [ギガファイル便アップローダー 単体配布用]
echo    %OUT_GIGA%\setup.exe  (Revision=%GIGA_REV%)
echo ============================================================
echo  ※.NET 11 Desktop Runtime は非同梱（軽量）です。
echo  ※Application Files 配下は常に最新バージョンのみ保持されます。
echo ============================================================
pause
exit /b 0
