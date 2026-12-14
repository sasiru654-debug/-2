@echo off
setlocal EnableExtensions

echo ============================================================
echo  ギガファイル便 かんたん送信ツール - ショートカット解除 (Windows)
echo ============================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$desktop = [Environment]::GetFolderPath('DesktopDirectory'); " ^
  "$programs = [Environment]::GetFolderPath('Programs'); " ^
  "$sendto = [Environment]::GetFolderPath('SendTo'); " ^
  "$targets = @( " ^
  "  (Join-Path $desktop 'ギガファイル便 かんたん送信ツール.lnk'), " ^
  "  (Join-Path $programs 'ギガファイル便 かんたん送信ツール.lnk'), " ^
  "  (Join-Path $sendto 'ギガファイル便で送る.lnk') " ^
  "); " ^
  "foreach ($lnk in $targets) { " ^
  "  if (Test-Path -LiteralPath $lnk) { Remove-Item -LiteralPath $lnk -Force; Write-Host ('削除: ' + $lnk) } " ^
  "}"

echo.
echo ショートカットと「送る (SendTo)」の登録解除が完了しました。
echo アプリ本体を削除する場合は、このフォルダごと削除してください。
pause
exit /b 0
