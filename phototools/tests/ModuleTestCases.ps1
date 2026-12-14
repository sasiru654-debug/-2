#requires -Version 5.1
# ==============================================================================
# ModuleTestCases.ps1 - PhotoTools Sandbox Tests (01 ～ 12) (UTF-8 BOM / CRLF)
# ==============================================================================

function Get-Tag {
    param([int[]]$Codes)
    $sb = New-Object System.Text.StringBuilder
    foreach ($c in $Codes) { [void]$sb.Append([char]$c) }
    return $sb.ToString()
}

function Get-PhotoModuleTestDefinitions {
    return @(
        [PSCustomObject]@{ Id = "LogHelper";             ModuleId = "LogHelper";             Name = "01. LogHelper";             Description = "INFO/ERROR log output and path resolution" },
        [PSCustomObject]@{ Id = "ConfigHelper";          ModuleId = "ConfigHelper";          Name = "02. ConfigHelper";          Description = "settings.ini load, compat keys, period calculation" },
        [PSCustomObject]@{ Id = "PhotoInfoHelper";       ModuleId = "PhotoInfoHelper";       Name = "03. PhotoInfoHelper";       Description = "PhotoInfo.txt read/write, X/X_URL migration, DL password & expiry" },
        [PSCustomObject]@{ Id = "SceneHelper";           ModuleId = "SceneHelper";           Name = "04. SceneHelper";           Description = "Scene history, candidates, same-model search" },
        [PSCustomObject]@{ Id = "XHelper";               ModuleId = "XHelper";               Name = "05. XHelper";               Description = "X account normalization and dates JSON history" },
        [PSCustomObject]@{ Id = "ExcelHelper";           ModuleId = "ExcelHelper";           Name = "06. ExcelHelper";           Description = "OpenXML Excel generation and path update" },
        [PSCustomObject]@{ Id = "WorkflowHelpers";       ModuleId = "WorkflowHelpers";       Name = "07. WorkflowHelpers";       Description = "DailyWorkflow and Step1-5 sandbox verification" },
        [PSCustomObject]@{ Id = "PhotoInfoEditor";       ModuleId = "PhotoInfoEditor";       Name = "08. PhotoInfoEditor";       Description = "Folder pairing, sync, costume auto-completion" },
        [PSCustomObject]@{ Id = "GigaFileHelper";        ModuleId = "GigaFileHelper";        Name = "09. GigaFileHelper";        Description = "GigaFile upload and protocol verification" },
        [PSCustomObject]@{ Id = "PhotoToolsMaster";      ModuleId = "PhotoToolsMaster";      Name = "10. PhotoToolsMaster";      Description = "PhotoTools Master console, SettingsEditor & Updater integrity" },
        [PSCustomObject]@{ Id = "MessageTemplateHelper"; ModuleId = "MessageTemplateHelper"; Name = "11. MessageTemplateHelper"; Description = "Delivery message templates, multi-folder links & MEGA comment presets" },
        [PSCustomObject]@{ Id = "GeminiCharacterHelper"; ModuleId = "GeminiCharacterHelper"; Name = "12. GeminiCharacterHelper"; Description = "DPAPI key protection, EXIF strip, resize/mask & character format" },
        [PSCustomObject]@{ Id = "SampleImageHelper";     ModuleId = "SampleImageHelper";     Name = "13. SampleImageHelper";     Description = "Dual-source (Dev/Import) resolution, letterboxed thumbnail & gallery syntax" },
        [PSCustomObject]@{ Id = "FolderRenameHelper";    ModuleId = "FolderRenameHelper";    Name = "14. FolderRenameHelper";    Description = "Child/grandchild rename by model/character, date-root guard, 3-root & Excel sync" }
    )
}

function Get-ModuleTestCases {
    return (Get-PhotoModuleTestDefinitions)
}

function Test-PsSyntax {
    param([string]$FilePath)
    if (-not (Test-Path -LiteralPath $FilePath)) {
        throw "Target file not found: $FilePath"
    }
    $tokens = $null
    $errors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($FilePath, [ref]$tokens, [ref]$errors)
    if ($errors -and $errors.Count -gt 0) {
        $detail = ($errors | ForEach-Object { "Line $($_.Extent.StartLineNumber): $($_.Message)" }) -join "; "
        throw "Syntax error ($FilePath): $detail"
    }
}

function Assert-TestTrue {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "Assertion failed: $Message"
    }
}

function Invoke-SingleModuleTest {
    param(
        [Parameter(Mandatory = $true)]
        [Alias("Id")]
        [string]$ModuleId,
        [string]$RootDir
    )

    if ([string]::IsNullOrWhiteSpace($RootDir)) {
        $RootDir = Split-Path -Parent $PSScriptRoot
    }

    $sandboxDir = Join-Path $PSScriptRoot ("_sandbox_" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
    New-Item -ItemType Directory -Path $sandboxDir -Force | Out-Null

    try {
        switch ($ModuleId) {
            "LogHelper" {
                $target = Join-Path $RootDir "common\LogHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                $logDir = Initialize-PhotoLogger -RootDir $sandboxDir
                Assert-TestTrue (Test-Path -LiteralPath $logDir) "Log folder was not created"
                [void](Write-PhotoLog -Message "Info test" -ModuleName "Test" -Level "INFO")
                [void](Write-PhotoError -Message "Err test" -ModuleName "Test")
                $today = Get-Date -Format "yyyyMMdd"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $logDir "process_$today.log")) "Process log not generated"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $logDir "error_$today.log")) "Error log not generated"
                Initialize-PhotoLogger -RootDir $RootDir | Out-Null
                return "LogHelper test passed successfully."
            }
            "ConfigHelper" {
                $target = Join-Path $RootDir "common\ConfigHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                $iniPath = Join-Path $sandboxDir "settings.ini"
                $iniBody = "[Paths]`r`nImportRoot=$sandboxDir\import`r`nDevelopedRoot=$sandboxDir\dev`r`nLedgerFileName=TestLedger.xlsx`r`n[Extensions]`r`nRawExtensions=.ARW,.CR3`r`n"
                [System.IO.File]::WriteAllText($iniPath, $iniBody, (New-Object System.Text.UTF8Encoding($true)))
                $cfg = Get-PhotoToolsConfig -IniPath $iniPath
                Assert-TestTrue ($cfg.Paths.ImportRoot -eq "$sandboxDir\import") "ImportRoot mismatch"
                Assert-TestTrue ($cfg.DevRootDir -eq "$sandboxDir\dev") "DevRootDir compat key resolution failed"
                Assert-TestTrue ($cfg.ExcelPath -eq "$sandboxDir\dev\TestLedger.xlsx") "ExcelPath resolution failed"
                $period = Get-ArchivePeriodSubPath -DateFolderName "2026_11_15" -Config $cfg
                Assert-TestTrue (-not [string]::IsNullOrEmpty($period.RelativePeriodPath)) "Archive period path resolution failed"
                $savedIni = Join-Path $sandboxDir "saved_settings.ini"
                [void](Save-PhotoToolsSettingsIni -IniPath $savedIni -Settings @{
                    Paths = @{ ImportRoot1 = "$sandboxDir\imp2"; DevelopedRoot = "$sandboxDir\dev2"; LedgerFileName = "Saved.xlsx" }
                    ArchivePeriod = @{ Q1_Months = "1,2,3"; Q2_Months = "4,5,6"; Q3_Months = "7,8,9"; Q4_Months = "10,11,12" }
                    Extensions = @{ RawExtensions = ".ARW,.CR3"; ImageExtensions = ".JPG,.PNG" }
                    Mega = @{ MegaCmdPath = ""; MegaRemoteRoot = "/CustomRoot"; MegaLogPath = "$sandboxDir\mega.log" }
                })
                $cfg2 = Get-PhotoToolsConfig -IniPath $savedIni
                Assert-TestTrue ($cfg2.ImportRoot1 -eq "$sandboxDir\imp2") "Saved ImportRoot1 round-trip failed"
                Assert-TestTrue ($cfg2.MegaRemoteRoot -eq "/CustomRoot") "Saved MegaRemoteRoot round-trip failed"
                return "ConfigHelper test passed successfully."
            }
            "PhotoInfoHelper" {
                $target = Join-Path $RootDir "common\PhotoInfoHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                $folder = Join-Path $sandboxDir "2026_11_15\01"
                New-Item -ItemType Directory -Path $folder -Force | Out-Null
                $info = New-EmptyPhotoInfo -FolderPath $folder
                $info.EventName = "TestEvent"
                $info.DlPassword = "1234"
                $info.GigaFileExpiry = "2026/12/25まで"
                $info.Notes = "HeaderMemo"
                $info.Persons[0] = @{ Name = "Model1"; CostumeOrChar = "Costume1"; XAccount = "@model_1"; Comment = "Note1" }
                $info.Persons.Add(@{ Name = "Model2"; CostumeOrChar = "Costume2"; XAccount = "@model_2"; Comment = "Note2" })
                [void](Write-PhotoInfoTxt -FolderPath $folder -Info $info)
                $writtenRaw = [System.IO.File]::ReadAllText((Join-Path $folder "写真情報.txt"), [System.Text.Encoding]::UTF8)
                $tX = Get-Tag @(0x3010, 0x0058, 0x3011)
                $tXUrl = Get-Tag @(0x3010, 0x0058, 0x005F, 0x0055, 0x0052, 0x004C, 0x3011)
                Assert-TestTrue ($writtenRaw.Contains("【撮影区分】")) "Expected clean 【撮影区分】 tag"
                Assert-TestTrue ($writtenRaw.Contains("【撮影日】2026_11_15")) "Expected clean 【撮影日】 tag"
                Assert-TestTrue ($writtenRaw.Contains("【メモ】HeaderMemo")) "Expected clean 【メモ】 tag"
                Assert-TestTrue ($writtenRaw.Contains("$tX`@model_1")) "Expected account name in X tag"
                Assert-TestTrue ($writtenRaw.Contains("$tXUrl`https://x.com/model_1")) "Expected URL in X_URL tag"
                $readBack = Read-PhotoInfoTxt -FolderPath $folder
                Assert-TestTrue ($readBack.Persons.Count -eq 2) "Multi-person block count mismatch"
                Assert-TestTrue ($readBack.Persons[1].CostumeOrChar -eq "Costume2") "Second person costume mismatch"
                Assert-TestTrue ($readBack.Persons[0].XAccount -eq "@model_1") "XAccount readback mismatch"
                Assert-TestTrue ($readBack.Persons[0].XUrl -eq "https://x.com/model_1") "XUrl readback mismatch"
                Assert-TestTrue ($readBack.DlPassword -eq "1234") "DlPassword readback mismatch"
                Assert-TestTrue ($readBack.GigaFileExpiry -eq "2026/12/25まで") "GigaFileExpiry readback mismatch"
                Assert-TestTrue ($readBack.Notes -eq "HeaderMemo") "Notes readback mismatch"
                Assert-TestTrue ($readBack.DateStr -eq "2026_11_15") "Date extraction mismatch"

                # Legacy auto-migration test: 【X】https://x.com/legacy_user -> 【X】@legacy_user + 【X_URL】https://x.com/legacy_user on read
                $legacyFolder = Join-Path $sandboxDir "2026_11_16\01"
                New-Item -ItemType Directory -Path $legacyFolder -Force | Out-Null
                $tNm = Get-Tag @(0x3010, 0x540D, 0x524D, 0x3011)
                $tCs = Get-Tag @(0x3010, 0x8863, 0x88C5, 0x30FB, 0x30AD, 0x30E3, 0x30E9, 0x3011)
                $tUp = Get-Tag @(0x3010, 0x6700, 0x7D42, 0x66F4, 0x65B0, 0x65E5, 0x6642, 0x3011)
                $legacyBody = "$tUp`2026/11/16 12:00:00`r`n----------------------------------------`r`n$tNm`LegacyModel`r`n$tCs`LegacyCos`r`n$tX`https://x.com/legacy_user`r`n----------------------------------------`r`n"
                [System.IO.File]::WriteAllText((Join-Path $legacyFolder "写真情報.txt"), $legacyBody, (New-Object System.Text.UTF8Encoding($true)))
                $migrated = Read-PhotoInfoTxt -FolderPath $legacyFolder
                Assert-TestTrue ($migrated.Persons[0].XAccount -eq "@legacy_user") "Legacy XAccount parse failed"
                Assert-TestTrue ($migrated.Persons[0].XUrl -eq "https://x.com/legacy_user") "Legacy XUrl parse failed"
                $migratedRaw = [System.IO.File]::ReadAllText((Join-Path $legacyFolder "写真情報.txt"), [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($migratedRaw.Contains("$tX`@legacy_user")) "Legacy file was not migrated to account name in X tag"
                Assert-TestTrue ($migratedRaw.Contains("$tXUrl`https://x.com/legacy_user")) "Legacy file was not migrated to add X_URL tag"
                Assert-TestTrue ($migratedRaw.Contains("$tUp`2026/11/16 12:00:00")) "Legacy migration did not preserve original UpdatedAt"
                return "PhotoInfoHelper test passed successfully."
            }
            "SceneHelper" {
                $target = Join-Path $RootDir "common\SceneHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                $histFile = Join-Path $sandboxDir "scene_history.json"
                Update-SceneHistoryData -HistoryPath $histFile -Category "Event" -SceneName "Scene1" -CostumeName "CostumeA" -ModelNames @("ModelA") -DateStr "2026_11_15"
                $cand = Get-SceneHistoryData -HistoryPath $histFile
                Assert-TestTrue ($cand.Scenes -contains "Scene1") "Scene history not found"
                Assert-TestTrue ($cand.Costumes -contains "CostumeA") "Costume history not found"
                $f1 = Join-Path $sandboxDir "2026_11_15\01"
                $f2 = Join-Path $sandboxDir "2026_11_15\02"
                New-Item -ItemType Directory -Path $f1 -Force | Out-Null
                New-Item -ItemType Directory -Path $f2 -Force | Out-Null
                $tNm = Get-Tag @(0x3010, 0x540D, 0x524D, 0x3011)
                $tCs = Get-Tag @(0x3010, 0x8863, 0x88C5, 0x30FB, 0x30AD, 0x30E3, 0x30E9, 0x3011)
                [System.IO.File]::WriteAllText((Join-Path $f1 "写真情報.txt"), "$tNm`ModelA`r`n$tCs`CostumeA`r`n", (New-Object System.Text.UTF8Encoding($true)))
                [System.IO.File]::WriteAllText((Join-Path $f2 "写真情報.txt"), "$tNm`ModelA`r`n$tCs`CostumeB`r`n", (New-Object System.Text.UTF8Encoding($true)))
                $same = @(Find-SameModelFoldersOnDate -CurrentFolder $f1 -DateStr "2026_11_15" -ModelName "ModelA")
                Assert-TestTrue ($same.Count -eq 2) "Same model folder search count mismatch: $($same.Count)"

                # scene.txt UTF-8 BOM + 【撮影区分】/【催事・場所名】 round-trip & parse test
                $bomSceneDir = Join-Path $sandboxDir "2026_11_15_scene"
                New-Item -ItemType Directory -Path $bomSceneDir -Force | Out-Null
                $bomScenePath = Join-Path $bomSceneDir "scene.txt"
                [System.IO.File]::WriteAllText($bomScenePath, "【撮影区分】イベント`r`n【催事・場所名】アコスタところざわ`r`n", (New-Object System.Text.UTF8Encoding($true)))
                $scParsed = Read-SceneFileRaw -DirPath $bomSceneDir
                Assert-TestTrue ($null -ne $scParsed -and $scParsed.Category -eq "イベント") "scene.txt Category parse failed: $(if ($null -ne $scParsed) { $scParsed.Category } else { '<null>' })"
                Assert-TestTrue ($scParsed.SceneName -eq "アコスタところざわ") "scene.txt SceneName parse failed: $($scParsed.SceneName)"

                $saveSceneDir = Join-Path $sandboxDir "2026_11_15_save"
                New-Item -ItemType Directory -Path $saveSceneDir -Force | Out-Null
                [void](Save-SceneFile -TargetDir $saveSceneDir -Category "スタジオ" -SceneName "テストスタジオ")
                $savedSceneRaw = [System.IO.File]::ReadAllText((Join-Path $saveSceneDir "scene.txt"), [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($savedSceneRaw.Contains("【撮影区分】スタジオ")) "Saved scene.txt missing 【撮影区分】"
                Assert-TestTrue ($savedSceneRaw.Contains("【催事・場所名】テストスタジオ")) "Saved scene.txt missing 【催事・場所名】"
                $scSavedParsed = Read-SceneFileRaw -DirPath $saveSceneDir
                Assert-TestTrue ($null -ne $scSavedParsed -and $scSavedParsed.Category -eq "スタジオ" -and $scSavedParsed.SceneName -eq "テストスタジオ") "Saved scene.txt round-trip failed"
                return "SceneHelper test passed successfully."
            }
            "XHelper" {
                $target = Join-Path $RootDir "common\XHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                Assert-TestTrue ((Normalize-XAccount "https://x.com/sample_user?s=20") -eq "@sample_user") "X account normalization failed"
                Assert-TestTrue ((Clean-XDisplayName "ModelName@Event sample / X") -eq "ModelName") "Display name cleaning failed"
                $xh = Join-Path $sandboxDir "x_history.json"
                $sampleJson = '[{"account":"@user_a","name":"DisplayA","dates":["2026_11_15"],"updatedAt":"2026-11-21 10:00:00"}]'
                [System.IO.File]::WriteAllText($xh, $sampleJson, (New-Object System.Text.UTF8Encoding($true)))
                $cfg = @{ XHistoryPath = $xh }
                $list1 = @(Read-XHistoryList -HistoryPath $xh)
                Assert-TestTrue ($list1.Count -eq 1 -and ($list1[0].dates -contains "2026_11_15")) "Dates array read failed"
                Save-XHistory -Account "@user_a" -Name "DisplayA_Updated" -Config $cfg -DateStr "2026_11_20"
                $list2 = @(Read-XHistoryList -HistoryPath $xh)
                Assert-TestTrue (($list2[0].dates -contains "2026_11_15") -and ($list2[0].dates -contains "2026_11_20")) "Dates array merge save failed"
                return "XHelper test passed successfully."
            }
            "ExcelHelper" {
                $target = Join-Path $RootDir "common\ExcelHelper.ps1"
                Test-PsSyntax -FilePath $target
                . $target
                $xlsxPath = Join-Path $sandboxDir "PhotoLedger.xlsx"
                $cfg = @{ ExcelPath = $xlsxPath }

                # 22列ヘッダー検証
                $hdrExpected = @(Get-PhotoLedgerHeaders)
                Assert-TestTrue ($hdrExpected.Count -eq 22) "PhotoLedger header count mismatch: $($hdrExpected.Count)"
                Assert-TestTrue ($hdrExpected[14] -eq "取込フォルダ" -and $hdrExpected[15] -eq "現像後フォルダ" -and $hdrExpected[16] -eq "RAWフォルダ") "Folder base columns mismatch"
                Assert-TestTrue ($hdrExpected[19] -eq "取込リンク" -and $hdrExpected[20] -eq "現像後リンク" -and $hdrExpected[21] -eq "RAWリンク") "Hyperlink columns mismatch"

                # フルパス入力から自動でベースフォルダ(O/P/Q)と結合リンク(T/U/V)へ分離保存されること
                $rec1 = @(
                    @{ DateStr = "2026_11_15"; Category = "Event"; EventName = "Test"; CostumeOrChar = "Cos1"; Name = "Model1"; XAccount = "@m1"; MultiFolder = "Multi (2)"; RelPath = "2026_11_15\01"; FolderName = "01"; ImportFolder = "G:\eos\2026_11_15\01"; DevFolder = "G:\dev\2026_11_15\01"; RawFolder = "G:\raw\2026_11_15\01"; PersonIndex = "1" },
                    @{ DateStr = "2026_11_16"; Category = "Event"; EventName = "Test2"; CostumeOrChar = "Cos2"; Name = "Model2"; XAccount = "@m2"; MultiFolder = ""; RelPath = "2026_11_16\02"; FolderName = "02"; ImportFolder = "G:\eos\2026_11_16\02"; DevFolder = "G:\dev\2026_11_16\02"; RawFolder = "L:\raw\2026_11_16\02"; PersonIndex = "1" }
                )
                Update-PhotoExcelLedger -Records $rec1 -Config $cfg
                Assert-TestTrue (Test-Path -LiteralPath $xlsxPath) "xlsx file not generated"
                $rows = @(Read-XlsxRows -XlsxPath $xlsxPath)
                Assert-TestTrue ($rows.Count -eq 3) "xlsx row count mismatch: $($rows.Count)"
                Assert-TestTrue ($rows[0].Count -eq 22) "xlsx header col count mismatch: $($rows[0].Count)"
                $h0 = $rows[0]
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "取込フォルダ")]   -eq "G:\eos") "Initial ImportFolder should be base path only: $($rows[1][[Array]::IndexOf($h0, '取込フォルダ')])"
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "現像後フォルダ")] -eq "G:\dev") "Initial DevFolder should be base path only: $($rows[1][[Array]::IndexOf($h0, '現像後フォルダ')])"
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "RAWフォルダ")]    -eq "G:\raw") "Initial RawFolder should be base path only: $($rows[1][[Array]::IndexOf($h0, 'RAWフォルダ')])"
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "取込リンク")]     -eq "G:\eos\2026_11_15\01") "Initial ImportLink mismatch"
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "現像後リンク")]   -eq "G:\dev\2026_11_15\01") "Initial DevLink mismatch"
                Assert-TestTrue ($rows[1][[Array]::IndexOf($h0, "RAWリンク")]      -eq "G:\raw\2026_11_15\01") "Initial RawLink mismatch"

                # 単体移動 & バッチ移動（Import / Developed / RAW アーカイブ年\期 含む）
                $moved = Update-PhotoLedgerPathsAfterMove -OldBasePath "G:\dev\2026_11_15" -NewBasePath "J:\archive\2026_11_15" -ColumnType "Developed" -Config $cfg
                Assert-TestTrue ($moved -eq 1) "Archive path update count mismatch: $moved"

                $batchMoved = Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @(
                    @{ OldBasePath = "G:\eos\2026_11_15"; NewBasePath = "J:\eos_arch\2026_11_15"; ColumnType = "Import" },
                    @{ OldBasePath = "G:\dev\2026_11_16"; NewBasePath = "J:\archive\2026_11_16";  ColumnType = "Developed" },
                    @{ OldBasePath = "L:\raw\2026_11_16"; NewBasePath = "L:\2026年\4期\2026_11_16"; ColumnType = "RAW" }
                ) -Config $cfg
                Assert-TestTrue ($batchMoved -eq 2) "Batch move update row count mismatch: $batchMoved"

                $batchRen = Update-PhotoLedgerAfterSubFolderRenameBatch -RenameItems @(
                    @{
                        DateName      = "2026_11_15"
                        OldRelSubPath = "01"
                        NewRelSubPath = "01_Model1"
                        OldImportPath = "J:\eos_arch\2026_11_15\01"
                        NewImportPath = "J:\eos_arch\2026_11_15\01_Model1"
                        OldDevPath    = "J:\archive\2026_11_15\01"
                        NewDevPath    = "J:\archive\2026_11_15\01_Model1"
                        OldRawPath    = "G:\raw\2026_11_15\01"
                        NewRawPath    = "G:\raw\2026_11_15\01_Model1"
                    }
                ) -Config $cfg
                Assert-TestTrue ($batchRen -eq 1) "Batch rename update count mismatch: $batchRen"

                $rowsAfter = @(Read-XlsxRows -XlsxPath $xlsxPath)
                Assert-TestTrue ($rowsAfter.Count -eq 3) "xlsx post-batch row count mismatch: $($rowsAfter.Count)"
                $h = $rowsAfter[0]
                $iRel  = [Array]::IndexOf($h, "相対パス")
                $iFn   = [Array]::IndexOf($h, "フォルダ名")
                $iImp  = [Array]::IndexOf($h, "取込フォルダ")
                $iDev  = [Array]::IndexOf($h, "現像後フォルダ")
                $iRaw  = [Array]::IndexOf($h, "RAWフォルダ")
                $iImpL = [Array]::IndexOf($h, "取込リンク")
                $iDevL = [Array]::IndexOf($h, "現像後リンク")
                $iRawL = [Array]::IndexOf($h, "RAWリンク")
                Assert-TestTrue ($rowsAfter[1][$iRel]  -eq "2026_11_15\01_Model1") "Batch rename RelPath mismatch: $($rowsAfter[1][$iRel])"
                Assert-TestTrue ($rowsAfter[1][$iFn]   -eq "01_Model1") "Batch rename FolderName mismatch: $($rowsAfter[1][$iFn])"
                Assert-TestTrue ($rowsAfter[1][$iImp]  -eq "J:\eos_arch") "Row1 ImportFolder base mismatch: $($rowsAfter[1][$iImp])"
                Assert-TestTrue ($rowsAfter[1][$iDev]  -eq "J:\archive") "Row1 DevFolder base mismatch: $($rowsAfter[1][$iDev])"
                Assert-TestTrue ($rowsAfter[1][$iRaw]  -eq "G:\raw") "Row1 RawFolder base mismatch: $($rowsAfter[1][$iRaw])"
                Assert-TestTrue ($rowsAfter[1][$iImpL] -eq "J:\eos_arch\2026_11_15\01_Model1") "Row1 ImportLink mismatch: $($rowsAfter[1][$iImpL])"
                Assert-TestTrue ($rowsAfter[1][$iDevL] -eq "J:\archive\2026_11_15\01_Model1") "Row1 DevLink mismatch: $($rowsAfter[1][$iDevL])"
                Assert-TestTrue ($rowsAfter[1][$iRawL] -eq "G:\raw\2026_11_15\01_Model1") "Row1 RawLink mismatch: $($rowsAfter[1][$iRawL])"
                Assert-TestTrue ($rowsAfter[2][$iDev]  -eq "J:\archive") "Row2 DevFolder base mismatch: $($rowsAfter[2][$iDev])"
                Assert-TestTrue ($rowsAfter[2][$iRaw]  -eq "L:\2026年\4期") "Row2 RawFolder archive base mismatch: $($rowsAfter[2][$iRaw])"
                Assert-TestTrue ($rowsAfter[2][$iDevL] -eq "J:\archive\2026_11_16\02") "Row2 DevLink mismatch: $($rowsAfter[2][$iDevL])"
                Assert-TestTrue ($rowsAfter[2][$iRawL] -eq "L:\2026年\4期\2026_11_16\02") "Row2 RawLink mismatch: $($rowsAfter[2][$iRawL])"

                # OpenXML sheet1.xml に HYPERLINK 数式とハイパーリンクスタイル(s="3")が出力されていること
                Add-Type -AssemblyName System.IO.Compression.FileSystem -ErrorAction SilentlyContinue
                $zipCheck = [System.IO.Compression.ZipFile]::OpenRead($xlsxPath)
                try {
                    $sheetEntry = $zipCheck.GetEntry("xl/worksheets/sheet1.xml")
                    Assert-TestTrue ($null -ne $sheetEntry) "sheet1.xml missing in xlsx"
                    $srXml = New-Object System.IO.StreamReader($sheetEntry.Open(), [System.Text.Encoding]::UTF8)
                    $sheetXmlText = $srXml.ReadToEnd()
                    $srXml.Dispose()
                } finally {
                    $zipCheck.Dispose()
                }
                Assert-TestTrue ($sheetXmlText.Contains("HYPERLINK(") -and $sheetXmlText.Contains('s="3"')) "HYPERLINK formula or link style s=3 missing in sheet1.xml"

                # 不正サロゲートペア（孤立上位/下位サロゲート）と正常絵文字・制御文字の混在データに対する耐性検証
                $validEmoji = [string][char]0xD83D + [string][char]0xDCF7
                $brokenName = "BrokenHigh" + [string][char]0xD83D + "_Valid" + $validEmoji + "_BrokenLow" + [string][char]0xDE00 + [string][char]0x07
                Update-PhotoExcelLedger -Records @(
                    @{ DateStr = "2026_11_17"; Category = "Event"; EventName = "SurrogateTest"; CostumeOrChar = "Cos3"; Name = $brokenName; XAccount = "@m3"; Comment = ("EndHigh" + [string][char]0xD83D); RelPath = "2026_11_17\03"; FolderName = "03"; ImportFolder = "G:\eos\2026_11_17\03"; DevFolder = "G:\dev\2026_11_17\03"; RawFolder = "G:\raw\2026_11_17\03"; PersonIndex = "1" }
                ) -Config $cfg
                $rowsSur = @(Read-XlsxRows -XlsxPath $xlsxPath)
                Assert-TestTrue ($rowsSur.Count -eq 4) "Surrogate test row count mismatch: $($rowsSur.Count)"
                $iName = [Array]::IndexOf($rowsSur[0], "モデル名")
                $iCom  = [Array]::IndexOf($rowsSur[0], "コメント")
                Assert-TestTrue ($rowsSur[3][$iName] -eq ("BrokenHigh_Valid" + $validEmoji + "_BrokenLow")) "Surrogate sanitization mismatch: $($rowsSur[3][$iName])"
                Assert-TestTrue ($rowsSur[3][$iCom]  -eq "EndHigh") "Trailing lone high surrogate not stripped: $($rowsSur[3][$iCom])"

                # 旧18列フルパス形式の台帳から新22列ベースパス＋リンク形式への自動移行検証
                $legacyXlsx = Join-Path $sandboxDir "Legacy18.xlsx"
                $legacyRows = @(
                    @("撮影日","撮影区分","催事・場所名","衣装・キャラ名","モデル名","Xアカウント","X_URL","複数フォルダ","データ送付状況","コメント","MEGAリンク","ギガファイル便リンク","相対パス","フォルダ名","取込フォルダ","現像後フォルダ","人物連番","最終更新日時"),
                    @("2026_10_10","イベント","OldEv","OldCos","OldModel","@old","https://x.com/old","","未送付","","","","2026_10_10\01","01","J:\写真2\eos\2026年\4期\2026_10_10\01","J:\写真2\現像後\2026年\4期\2026_10_10\01","1","2026/10/10 12:00:00")
                )
                Write-XlsxRows -XlsxPath $legacyXlsx -Rows $legacyRows
                Update-PhotoExcelLedger -Records @(
                    @{ DateStr = "2026_10_11"; Category = "Event"; EventName = "NewEv"; CostumeOrChar = "NewCos"; Name = "NewModel"; XAccount = "@new"; RelPath = "2026_10_11\01"; FolderName = "01"; ImportFolder = "G:\eos\2026_10_11\01"; DevFolder = "G:\dev\2026_10_11\01"; RawFolder = "G:\raw\2026_10_11\01"; PersonIndex = "1" }
                ) -Config @{ ExcelPath = $legacyXlsx }
                $migRows = @(Read-XlsxRows -XlsxPath $legacyXlsx)
                Assert-TestTrue ($migRows.Count -eq 3 -and $migRows[0].Count -eq 22) "Legacy 18->22 migration shape mismatch"
                $mh = $migRows[0]
                Assert-TestTrue ($migRows[1][[Array]::IndexOf($mh, "取込フォルダ")]   -eq "J:\写真2\eos\2026年\4期") "Legacy row ImportFolder not migrated to base path: $($migRows[1][[Array]::IndexOf($mh, '取込フォルダ')])"
                Assert-TestTrue ($migRows[1][[Array]::IndexOf($mh, "現像後フォルダ")] -eq "J:\写真2\現像後\2026年\4期") "Legacy row DevFolder not migrated to base path: $($migRows[1][[Array]::IndexOf($mh, '現像後フォルダ')])"
                Assert-TestTrue ($migRows[1][[Array]::IndexOf($mh, "取込リンク")]     -eq "J:\写真2\eos\2026年\4期\2026_10_10\01") "Legacy row ImportLink mismatch"
                Assert-TestTrue ($migRows[1][[Array]::IndexOf($mh, "現像後リンク")]   -eq "J:\写真2\現像後\2026年\4期\2026_10_10\01") "Legacy row DevLink mismatch"

                # REV-67: readOnlyRecommended フラグ & 閲覧用コピー自動出力 & 閲覧用ロック耐性検証
                $zipWb = [System.IO.Compression.ZipFile]::OpenRead($xlsxPath)
                try {
                    $wbEntry = $zipWb.GetEntry("xl/workbook.xml")
                    Assert-TestTrue ($null -ne $wbEntry) "workbook.xml missing in xlsx"
                    $srWb = New-Object System.IO.StreamReader($wbEntry.Open(), [System.Text.Encoding]::UTF8)
                    $wbXmlText = $srWb.ReadToEnd()
                    $srWb.Dispose()
                } finally {
                    $zipWb.Dispose()
                }
                Assert-TestTrue ($wbXmlText.Contains('readOnlyRecommended="1"') -and ($wbXmlText.IndexOf('fileSharing') -lt $wbXmlText.IndexOf('<sheets>'))) "workbook.xml missing readOnlyRecommended or invalid element order"

                $viewerCopy = Get-PhotoLedgerViewerCopyPath -XlsxPath $xlsxPath
                Assert-TestTrue ((Test-Path -LiteralPath $viewerCopy) -and $viewerCopy.EndsWith("_閲覧用.xlsx")) "Viewer copy was not auto-generated: $viewerCopy"

                # 閲覧用コピーが Excel でロック中でも本体書込が正常終了すること
                $lockFs = [System.IO.File]::Open($viewerCopy, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
                try {
                    Update-PhotoExcelLedger -Records @(
                        @{ DateStr = "2026_11_18"; Category = "Event"; EventName = "ViewerLockTest"; CostumeOrChar = "Cos4"; Name = "Model4"; XAccount = "@m4"; RelPath = "2026_11_18\01"; FolderName = "01"; ImportFolder = "G:\eos"; DevFolder = "G:\dev"; RawFolder = "G:\raw"; PersonIndex = "1" }
                    ) -Config $cfg
                } finally {
                    $lockFs.Dispose()
                }
                $rowsAfterLock = @(Read-XlsxRows -XlsxPath $xlsxPath)
                Assert-TestTrue ($rowsAfterLock.Count -eq 5) "Primary ledger write failed while viewer copy was locked"

                # REV-67: 全8ルート横断自動補完（未現像の取込/RAWのみ含む）＆既存行空欄補完・リンク切れ修復・未接続保全検証
                $healRoot = Join-Path $sandboxDir "heal_test"
                $hImp2 = Join-Path $healRoot "h_eos"
                $hImp1 = Join-Path $healRoot "g_eos"
                $hImpA = Join-Path $healRoot "j_eos"
                $hDev1 = Join-Path $healRoot "g_dev"
                $hDevA = Join-Path $healRoot "j_dev"
                $hRaw2 = Join-Path $healRoot "h_raw"
                $hRaw1 = Join-Path $healRoot "g_raw"
                $hRawA = Join-Path $healRoot "l_raw"
                $healXlsx = Join-Path $healRoot "HealLedger.xlsx"

                # 1) 未現像（取込作業用＋RAW作業用のみ存在）
                New-Item -ItemType Directory -Path (Join-Path $hImp2 "2026_11_25\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $hRaw2 "2026_11_25\01") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $hImp2 "2026_11_25\01\IMG_0001.JPG"), "jpg", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $hRaw2 "2026_11_25\01\IMG_0001.CR3"), "cr3", [System.Text.Encoding]::UTF8)

                # 2) 現像後は完了後(G:)、取込はアーカイブ3期(J:\2026年\3期)、RAWはアーカイブ4期(L:\2026年\4期)に散在
                New-Item -ItemType Directory -Path (Join-Path $hDev1 "2026_10_05\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $hImpA "2026年\3期\2026_10_05\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $hRawA "2026年\4期\2026_10_05\01") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $hDev1 "2026_10_05\01\DEV_0001.JPG"), "dev", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $hImpA "2026年\3期\2026_10_05\01\IMP_0001.JPG"), "imp", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $hRawA "2026年\4期\2026_10_05\01\RAW_0001.CR3"), "raw", [System.Text.Encoding]::UTF8)

                # 3) アーカイブ直下の無関係フォルダ（誤登録されてはいけない）
                New-Item -ItemType Directory -Path (Join-Path $hRawA "OtherBackup\misc") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $hRawA "OtherBackup\misc\note.txt"), "ignore", [System.Text.Encoding]::UTF8)

                $healCfg = @{
                    ExcelPath            = $healXlsx
                    ImportRoot2          = $hImp2
                    ImportRoot1          = $hImp1
                    ImportArchiveRoot    = $hImpA
                    DevelopedRoot        = $hDev1
                    DevelopedArchiveRoot = $hDevA
                    RawSaveRoot2         = $hRaw2
                    RawSaveRoot          = $hRaw1
                    RawArchiveRoot       = $hRawA
                }

                # 既存台帳に (a) 2026_10_05\01（取込リンク切れ＋RAW空欄）と (b) 2025_01_01\01（オフラインドライブZ:の既存行）を事前投入
                Update-PhotoExcelLedger -Records @(
                    @{ DateStr = "2026_10_05"; Category = "イベント"; EventName = "HealEv"; Name = "ModelHeal"; RelPath = "2026_10_05\01"; FolderName = "01"; ImportFolder = "Z:\broken_old_imp"; DevFolder = $hDev1; RawFolder = ""; PersonIndex = "1" },
                    @{ DateStr = "2025_01_01"; Category = "イベント"; EventName = "OfflineEv"; Name = "ModelOff"; RelPath = "2025_01_01\01"; FolderName = "01"; ImportFolder = "Z:\offline_imp"; DevFolder = "Z:\offline_dev"; RawFolder = "Z:\offline_raw"; PersonIndex = "1" }
                ) -Config $healCfg

                $healRes = Invoke-PhotoLedgerFullBackfillAndHeal -Config $healCfg
                Assert-TestTrue ($healRes.NewRowsAdded -eq 1) "Expected 1 new undeveloped row added, got: $($healRes.NewRowsAdded)"
                Assert-TestTrue ($healRes.RawFilled -ge 1 -and $healRes.BrokenRepaired -ge 1) "Expected RawFilled>=1 and BrokenRepaired>=1, got Raw=$($healRes.RawFilled) Broken=$($healRes.BrokenRepaired)"
                Assert-TestTrue ($healRes.UnresolvedPaths -ge 3) "Expected offline row unresolved paths >= 3, got: $($healRes.UnresolvedPaths)"

                $healRows = @(Read-XlsxRows -XlsxPath $healXlsx)
                Assert-TestTrue ($healRows.Count -eq 4) "Heal ledger total row count mismatch (header+3): $($healRows.Count)"
                $hh = $healRows[0]
                $hiRel  = [Array]::IndexOf($hh, "相対パス")
                $hiImp  = [Array]::IndexOf($hh, "取込フォルダ")
                $hiDev  = [Array]::IndexOf($hh, "現像後フォルダ")
                $hiRaw  = [Array]::IndexOf($hh, "RAWフォルダ")
                $hiImpL = [Array]::IndexOf($hh, "取込リンク")
                $hiRawL = [Array]::IndexOf($hh, "RAWリンク")

                $r1005 = $healRows | Where-Object { $_[$hiRel] -eq "2026_10_05\01" } | Select-Object -First 1
                $r1125 = $healRows | Where-Object { $_[$hiRel] -eq "2026_11_25\01" } | Select-Object -First 1
                $r0101 = $healRows | Where-Object { $_[$hiRel] -eq "2025_01_01\01" } | Select-Object -First 1
                Assert-TestTrue ($null -ne $r1005 -and $r1005[$hiImp] -eq (Join-Path $hImpA "2026年\3期") -and $r1005[$hiRaw] -eq (Join-Path $hRawA "2026年\4期")) "Broken Import or missing RAW not healed across archive periods"
                Assert-TestTrue ($r1005[$hiImpL] -eq (Join-Path $hImpA "2026年\3期\2026_10_05\01") -and $r1005[$hiRawL] -eq (Join-Path $hRawA "2026年\4期\2026_10_05\01")) "Healed links mismatch"
                Assert-TestTrue ($null -ne $r1125 -and $r1125[$hiImp] -eq $hImp2 -and $r1125[$hiRaw] -eq $hRaw2 -and [string]::IsNullOrWhiteSpace($r1125[$hiDev])) "Undeveloped Imp+RAW-only folder backfill mismatch"
                Assert-TestTrue ($null -ne $r0101 -and $r0101[$hiDev] -eq "Z:\offline_dev" -and $r0101[$hiRaw] -eq "Z:\offline_raw") "Offline existing paths should be preserved, not erased"

                return "ExcelHelper test passed successfully."
            }
            "WorkflowHelpers" {
                $wfFiles = @(
                    "workflow\DailyWorkflow.ps1",
                    "workflow\SyncExcelFromTxt.ps1",
                    "workflow\WorkflowStep1Helper.ps1",
                    "workflow\WorkflowStep2Helper.ps1",
                    "workflow\WorkflowStep3Helper.ps1",
                    "workflow\WorkflowStep4Helper.ps1",
                    "workflow\WorkflowStep5Helper.ps1"
                )
                foreach ($rel in $wfFiles) {
                    Test-PsSyntax -FilePath (Join-Path $RootDir $rel)
                }
                . (Join-Path $RootDir "common\LogHelper.ps1")
                . (Join-Path $RootDir "common\ConfigHelper.ps1")
                . (Join-Path $RootDir "common\ExcelHelper.ps1")
                . (Join-Path $RootDir "workflow\WorkflowStep1Helper.ps1")
                . (Join-Path $RootDir "workflow\WorkflowStep2Helper.ps1")
                . (Join-Path $RootDir "workflow\WorkflowStep3Helper.ps1")
                . (Join-Path $RootDir "workflow\WorkflowStep5Helper.ps1")
                Initialize-PhotoLogger -RootDir $sandboxDir | Out-Null

                $dwContent = [System.IO.File]::ReadAllText((Join-Path $RootDir "workflow\DailyWorkflow.ps1"), [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($dwContent.Contains('$ScriptDir = $WorkflowDir')) "DailyWorkflow.ps1 missing `$ScriptDir definition"
                Assert-TestTrue ($dwContent.Contains('-EncodedCommand $encodedCmd')) "DailyWorkflow.ps1 Step2/Step5 should use -EncodedCommand"
                Assert-TestTrue ($dwContent.Contains('WorkflowStep2Helper.ps1') -and $dwContent.Contains('WorkflowStep5Helper.ps1')) "DailyWorkflow.ps1 missing Step2/Step5 helper references"
                Assert-TestTrue ($dwContent.Contains('$set = @{}') -and $dwContent.Contains('Find-DateFolderInArchiveRoot') -and $dwContent.Contains('Get-CurrentWorkflowStage')) "DailyWorkflow.ps1 missing Hashtable stem-set fix or Archive/Stage helpers"

                $impDate = Join-Path $sandboxDir "import\2026_11_15"
                New-Item -ItemType Directory -Path $impDate -Force | Out-Null
                $s1 = Invoke-WorkflowStep1 -DateFolder $impDate -Count 2
                Assert-TestTrue ($s1.CreatedCount -eq 2) "Step1 created count mismatch"
                [System.IO.File]::WriteAllText((Join-Path $impDate "01\IMG_0001.ARW"), "RAWDATA")
                [System.IO.File]::WriteAllText((Join-Path $impDate "IMG_ROOT.CR3"), "RAWROOT")

                $cfg = @{
                    Paths = @{
                        ImportRoot    = (Join-Path $sandboxDir "import")
                        RawSaveRoot   = (Join-Path $sandboxDir "raw")
                        DevelopedRoot = (Join-Path $sandboxDir "dev")
                    }
                    Extensions = @{
                        RawExtensions   = @(".ARW", ".CR3")
                        ImageExtensions = @(".JPG")
                    }
                }
                $s2 = Invoke-WorkflowStep2 -ImportDateFolder $impDate -Config $cfg
                Assert-TestTrue ($s2.MovedRawCount -eq 2) "Step2 RAW move count mismatch: $($s2.MovedRawCount)"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $cfg.Paths.RawSaveRoot "2026_11_15\IMG_ROOT.CR3")) "Step2 root-level RAW missing"
                [System.IO.File]::WriteAllText((Join-Path $cfg.Paths.DevelopedRoot "2026_11_15\IMG_0001.jpg"), "JPGDATA")
                $s3 = Invoke-WorkflowStep3 -DateFolderName "2026_11_15" -Config $cfg
                Assert-TestTrue ($s3.SortedCount -eq 1) "Step3 sort count mismatch"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $cfg.Paths.DevelopedRoot "2026_11_15\01\IMG_0001.jpg")) "Step3 sorted file missing"

                # Step5 2-stage move test: Work(H:) -> Completed(G:) -> Archive(J:,L:) + Archive block
                $s5Root = Join-Path $sandboxDir "step5_stages"
                $s5HImp = Join-Path $s5Root "H_imp"
                $s5HRaw = Join-Path $s5Root "H_raw"
                $s5GImp = Join-Path $s5Root "G_imp"
                $s5GRaw = Join-Path $s5Root "G_raw"
                $s5GDev = Join-Path $s5Root "G_dev"
                $s5JImp = Join-Path $s5Root "J_imp"
                $s5LRaw = Join-Path $s5Root "L_raw"
                $s5JDev = Join-Path $s5Root "J_dev"
                foreach ($d in @($s5HImp, $s5HRaw, $s5GImp, $s5GRaw, $s5GDev, $s5JImp, $s5LRaw, $s5JDev)) {
                    New-Item -ItemType Directory -Path $d -Force | Out-Null
                }
                $s5Date = "2026_11_21"
                New-Item -ItemType Directory -Path (Join-Path $s5HImp "$s5Date\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $s5HRaw "$s5Date\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $s5GDev "$s5Date\01") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $s5HImp "$s5Date\01\A.JPG"), "imp", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $s5HRaw "$s5Date\01\A.CR3"), "raw", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $s5GDev "$s5Date\01\A.JPG"), "dev", [System.Text.Encoding]::UTF8)

                $s5Cfg = @{
                    ExcelPath = (Join-Path $s5GDev "写真管理一覧.xlsx")
                    Paths = @{
                        ImportRoot2          = $s5HImp
                        RawSaveRoot2         = $s5HRaw
                        ImportRoot1          = $s5GImp
                        RawSaveRoot          = $s5GRaw
                        DevelopedRoot        = $s5GDev
                        ImportArchiveRoot    = $s5JImp
                        RawArchiveRoot       = $s5LRaw
                        DevelopedArchiveRoot = $s5JDev
                    }
                    ArchivePeriod = @{ Q1_Months = @(1, 2, 3); Q2_Months = @(4, 5, 6); Q3_Months = @(7, 8, 9); Q4_Months = @(10, 11, 12) }
                }

                $s5Res1 = Invoke-WorkflowStep5 -DateFolderName $s5Date -Config $s5Cfg `
                    -ImportDateFolder (Join-Path $s5HImp $s5Date) `
                    -RawDateFolder (Join-Path $s5HRaw $s5Date) `
                    -DevelopedDateFolder (Join-Path $s5GDev $s5Date)
                Assert-TestTrue ($s5Res1.SourceStage -eq "Work" -and $s5Res1.TargetStage -eq "Completed") "Step5 stage1 Work->Completed mismatch: $($s5Res1.SourceStage)->$($s5Res1.TargetStage)"
                Assert-TestTrue ($s5Res1.MovedImport -and $s5Res1.MovedRaw -and (-not $s5Res1.MovedDeveloped)) "Step5 stage1 move flags mismatch"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $s5GImp "$s5Date\01\A.JPG")) -and (Test-Path -LiteralPath (Join-Path $s5GRaw "$s5Date\01\A.CR3")) -and (Test-Path -LiteralPath (Join-Path $s5GDev "$s5Date\01\A.JPG"))) "Step5 stage1 Completed files missing"

                $s5Res2 = Invoke-WorkflowStep5 -DateFolderName $s5Date -Config $s5Cfg `
                    -ImportDateFolder (Join-Path $s5GImp $s5Date) `
                    -RawDateFolder (Join-Path $s5GRaw $s5Date) `
                    -DevelopedDateFolder (Join-Path $s5GDev $s5Date)
                Assert-TestTrue ($s5Res2.SourceStage -eq "Completed" -and $s5Res2.TargetStage -eq "Archive") "Step5 stage2 Completed->Archive mismatch: $($s5Res2.SourceStage)->$($s5Res2.TargetStage)"
                Assert-TestTrue ($s5Res2.MovedImport -and $s5Res2.MovedRaw -and $s5Res2.MovedDeveloped) "Step5 stage2 move flags mismatch"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $s5JImp "2026年\4期\$s5Date\01\A.JPG")) -and (Test-Path -LiteralPath (Join-Path $s5LRaw "2026年\4期\$s5Date\01\A.CR3")) -and (Test-Path -LiteralPath (Join-Path $s5JDev "2026年\4期\$s5Date\01\A.JPG"))) "Step5 stage2 Archive files missing"

                $s5ArchBlocked = $false
                try {
                    [void](Invoke-WorkflowStep5 -DateFolderName $s5Date -Config $s5Cfg `
                        -ImportDateFolder (Join-Path $s5JImp "2026年\4期\$s5Date") `
                        -RawDateFolder (Join-Path $s5LRaw "2026年\4期\$s5Date") `
                        -DevelopedDateFolder (Join-Path $s5JDev "2026年\4期\$s5Date"))
                } catch {
                    $s5ArchBlocked = $true
                }
                Assert-TestTrue ($s5ArchBlocked) "Step5 must block move when already in Archive stage"

                return "WorkflowHelpers test passed successfully."
            }
            "PhotoInfoEditor" {
                $editorFile = Join-Path $RootDir "editor\PhotoInfoEditor.ps1"
                $msgDlgFile = Join-Path $RootDir "editor\MessageComposerDialog.ps1"
                $logicFile  = Join-Path $RootDir "common\PhotoEditorLogic.ps1"
                Test-PsSyntax -FilePath $editorFile
                Test-PsSyntax -FilePath $msgDlgFile
                Test-PsSyntax -FilePath $logicFile
                $edRaw = [System.IO.File]::ReadAllText($editorFile, [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($edRaw.Contains("日次ワークフローで変更")) "PhotoInfoEditor.ps1 should use unified label '日次ワークフローで変更'"
                Assert-TestTrue ($edRaw.Contains('$btnOpenMega')) "PhotoInfoEditor.ps1 should define MEGA link open button (`$btnOpenMega)"
                $mcRaw = [System.IO.File]::ReadAllText($msgDlgFile, [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($mcRaw.Contains('$btnOpenSelectedMega')) "MessageComposerDialog.ps1 should define MEGA link open button (`$btnOpenSelectedMega)"
                . $logicFile
                $impRoot = Join-Path $sandboxDir "import"
                $devRoot = Join-Path $sandboxDir "dev"
                $impSub1 = Join-Path $impRoot "2026_11_15\01"
                $devSub1 = Join-Path $devRoot "2026_11_15\01"
                $devSub2 = Join-Path $devRoot "2026_11_15\02"
                New-Item -ItemType Directory -Path $impSub1 -Force | Out-Null
                New-Item -ItemType Directory -Path $devSub1 -Force | Out-Null
                New-Item -ItemType Directory -Path $devSub2 -Force | Out-Null
                $eff = Initialize-PhotoEditorEnvironment -ScriptDir (Join-Path $RootDir "editor") -ExternalConfig @{
                    ImportRoot1      = $impRoot
                    DevRoot          = $devRoot
                    ExcelPath        = (Join-Path $sandboxDir "Ledger.xlsx")
                    XHistoryPath     = (Join-Path $sandboxDir "x_hist.json")
                    SceneHistoryPath = (Join-Path $sandboxDir "s_hist.json")
                }
                $paired1 = Resolve-PairedPhotoFolders -Folder $impSub1 -EffectiveConfig $eff
                Assert-TestTrue ($paired1.DevFolder -eq $devSub1) "Folder pairing resolution failed"
                $pList = New-Object System.Collections.Generic.List[hashtable]
                $pList.Add(@{ Name = "ModelX"; CostumeOrChar = "CostumeX"; XAccount = "https://x.com/mx"; Comment = "Note" })
                [void](Save-AllPhotoInfoAndLedger -FormData @{ Category = "Event"; DateStr = "2026_11_15"; EventName = "TestEvent"; MegaLink = ""; GigaFileLink = "" } -PersonsList $pList -PairedObj $paired1 -EffectiveConfig $eff)
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $devSub1 "写真情報.txt")) "PhotoInfo.txt not saved to developed folder"

                # Date-root (1 person per day) PhotoInfo pairing & save test
                $impDateRoot = Join-Path $impRoot "2026_11_16"
                $devDateRoot = Join-Path $devRoot "2026_11_16"
                New-Item -ItemType Directory -Path $impDateRoot -Force | Out-Null
                New-Item -ItemType Directory -Path $devDateRoot -Force | Out-Null
                $pairedRoot = Resolve-PairedPhotoFolders -Folder $impDateRoot -EffectiveConfig $eff
                Assert-TestTrue ($pairedRoot.DevFolder -eq $devDateRoot) "Date-root folder pairing failed"
                Assert-TestTrue ($pairedRoot.DateStr -eq "2026_11_16") "Date-root DateStr extraction failed"
                $pRootList = New-Object System.Collections.Generic.List[hashtable]
                $pRootList.Add(@{ Name = "SoloModel"; CostumeOrChar = "SoloCostume"; XAccount = "@solo_model"; Comment = "1-day-1-person" })
                [void](Save-AllPhotoInfoAndLedger -FormData @{ Category = "Event"; DateStr = "2026_11_16"; EventName = "SoloShoot"; MegaLink = ""; GigaFileLink = "" } -PersonsList $pRootList -PairedObj $pairedRoot -EffectiveConfig $eff)
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $impDateRoot "写真情報.txt")) "Date-root PhotoInfo.txt not saved to import folder"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $devDateRoot "写真情報.txt")) "Date-root PhotoInfo.txt not saved to developed folder"

                # MegaHelper: syntax check & remote-first candidate resolution (avoid local drive path wasting time)
                $megaFile = Join-Path $RootDir "common\MegaHelper.ps1"
                Test-PsSyntax -FilePath $megaFile
                . $megaFile
                $megaCands = @(Resolve-MegaRemoteTargetCandidates -FolderPath "G:\写真\現像後\2026_11_23\01" -Config @{
                    DevRoot        = "G:\写真\現像後"
                    MegaRemoteRoot = "/写真1/現像後"
                })
                Assert-TestTrue ($megaCands.Count -eq 1 -and $megaCands[0] -eq "/写真1/現像後/2026_11_23/01") "MegaHelper should prioritize remote path and omit local path: $($megaCands -join ', ')"
                $megaFallback = @(Resolve-MegaRemoteTargetCandidates -FolderPath "D:\Other\2026_11_23" -Config @{
                    DevRoot        = "G:\写真\現像後"
                    MegaRemoteRoot = "/写真1/現像後"
                })
                Assert-TestTrue ($megaFallback.Count -eq 1 -and $megaFallback[0] -eq "D:\Other\2026_11_23") "MegaHelper fallback mismatch when folder outside DevRoot"
                $extractedUrl = Extract-MegaShareUrl -Text "/写真1/現像後/2026_11_23 (folder, shared as exported permanent folder link: https://mega.nz/folder/5DQnlazL#OerWFK_H3GjaOQqghUiljA)"
                Assert-TestTrue ($extractedUrl -eq "https://mega.nz/folder/5DQnlazL#OerWFK_H3GjaOQqghUiljA") "Extract-MegaShareUrl must exclude trailing ')' from MEGAcmd output: $extractedUrl"
                return "PhotoInfoEditor test passed successfully."
            }
            "GigaFileHelper" {
                $bridge = Join-Path $RootDir "common\GigaFileHelper.ps1"
                $core   = Join-Path $RootDir "gigafile\send_to_gigafile.ps1"
                $proto  = Join-Path $RootDir "common\OpenFromProtocol.ps1"
                Test-PsSyntax -FilePath $bridge
                Test-PsSyntax -FilePath $core
                Test-PsSyntax -FilePath $proto
                . $bridge
                Assert-TestTrue ($null -ne (Get-Command Invoke-GigaFileUploadForFolder -ErrorAction SilentlyContinue)) "Invoke-GigaFileUploadForFolder not defined"
                Assert-TestTrue ($null -ne (Get-Command Invoke-GigaFileUploadWithCallback -ErrorAction SilentlyContinue)) "Invoke-GigaFileUploadWithCallback not defined"
                return "GigaFileHelper test passed successfully."
            }
            "PhotoToolsMaster" {
                $masterScript   = Join-Path $RootDir "PhotoToolsMaster.ps1"
                $masterHelper   = Join-Path $RootDir "common\MasterStageHelper.ps1"
                $masterBatch    = Join-Path $RootDir "StartPhotoToolsMaster.bat"
                $settingsScript = Join-Path $RootDir "editor\SettingsEditor.ps1"
                $updaterScript  = Join-Path $RootDir "updater\PhotoToolsUpdater.ps1"
                Test-PsSyntax -FilePath $masterScript
                Test-PsSyntax -FilePath $masterHelper
                Test-PsSyntax -FilePath $settingsScript
                Test-PsSyntax -FilePath $updaterScript
                Assert-TestTrue (Test-Path -LiteralPath $masterScript) "PhotoToolsMaster.ps1 not found"
                Assert-TestTrue (Test-Path -LiteralPath $masterHelper) "common\MasterStageHelper.ps1 not found"
                Assert-TestTrue (Test-Path -LiteralPath $masterBatch) "StartPhotoToolsMaster.bat not found"
                Assert-TestTrue (Test-Path -LiteralPath $updaterScript) "PhotoToolsUpdater.ps1 not found"

                # PhotoToolsUpdater: PhotoTools*.zip (* empty or any suffix) latest selection test
                . $updaterScript
                $dlDir = Join-Path $sandboxDir "updater_dl"
                New-Item -ItemType Directory -Path $dlDir -Force | Out-Null
                $emptyMatches = @(Find-MatchingZipFiles -DownloadDir $dlDir -BaseFileName "PhotoTools*.zip")
                Assert-TestTrue ($emptyMatches.Count -eq 0) "Empty directory should return 0 matches, got: $($emptyMatches.Count)"

                $baseUtc = [DateTime]::UtcNow
                $zOld  = Join-Path $dlDir "PhotoTools.zip"
                $zMid  = Join-Path $dlDir "PhotoTools (1).zip"
                $zNew  = Join-Path $dlDir "PhotoTools_20261127_190000.zip"
                $zUnrel = Join-Path $dlDir "OtherPackage.zip"
                foreach ($zp in @($zOld, $zMid, $zNew, $zUnrel)) {
                    [System.IO.File]::WriteAllBytes($zp, [byte[]]@(0x50, 0x4B, 0x05, 0x06, 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0))
                }
                [System.IO.File]::SetCreationTimeUtc($zOld, $baseUtc.AddMinutes(-30))
                [System.IO.File]::SetLastWriteTimeUtc($zOld, $baseUtc.AddMinutes(-30))
                [System.IO.File]::SetCreationTimeUtc($zMid, $baseUtc.AddMinutes(-15))
                [System.IO.File]::SetLastWriteTimeUtc($zMid, $baseUtc.AddMinutes(-15))
                [System.IO.File]::SetCreationTimeUtc($zNew, $baseUtc.AddMinutes(-2))
                [System.IO.File]::SetLastWriteTimeUtc($zNew, $baseUtc.AddMinutes(-2))
                [System.IO.File]::SetCreationTimeUtc($zUnrel, $baseUtc)
                [System.IO.File]::SetLastWriteTimeUtc($zUnrel, $baseUtc)

                $matchedWild = @(Find-MatchingZipFiles -DownloadDir $dlDir -BaseFileName "PhotoTools*.zip")
                Assert-TestTrue ($matchedWild.Count -eq 3) "PhotoTools*.zip match count mismatch: $($matchedWild.Count)"
                Assert-TestTrue ($matchedWild[0].Name -eq "PhotoTools_20261127_190000.zip") "PhotoTools*.zip did not pick newest file first: $($matchedWild[0].Name)"
                Assert-TestTrue ($matchedWild[2].Name -eq "PhotoTools.zip") "PhotoTools*.zip did not include empty-* PhotoTools.zip"

                $matchedLegacy = @(Find-MatchingZipFiles -DownloadDir $dlDir -BaseFileName "PhotoTools.zip")
                Assert-TestTrue ($matchedLegacy.Count -eq 3 -and $matchedLegacy[0].Name -eq "PhotoTools_20261127_190000.zip") "Legacy BaseFileName PhotoTools.zip did not auto-expand to PhotoTools*.zip"

                # MasterStageHelper: 3-stage scan, archive year/period recursion, mismatch auto-sync, staged moves & restore
                . (Join-Path $RootDir "common\ConfigHelper.ps1")
                . (Join-Path $RootDir "common\ExcelHelper.ps1")
                . $masterHelper

                $stRoot = Join-Path $sandboxDir "master_stages"
                $hImp = Join-Path $stRoot "H_imp"
                $hRaw = Join-Path $stRoot "H_raw"
                $gImp = Join-Path $stRoot "G_imp"
                $gRaw = Join-Path $stRoot "G_raw"
                $gDev = Join-Path $stRoot "G_dev"
                $jImp = Join-Path $stRoot "J_imp"
                $lRaw = Join-Path $stRoot "L_raw"
                $jDev = Join-Path $stRoot "J_dev"
                foreach ($d in @($hImp, $hRaw, $gImp, $gRaw, $gDev, $jImp, $lRaw, $jDev)) {
                    New-Item -ItemType Directory -Path $d -Force | Out-Null
                }

                $mCfg = @{
                    ImportRoot2          = $hImp
                    RawSaveRoot2         = $hRaw
                    ImportRoot1          = $gImp
                    RawSaveRoot          = $gRaw
                    DevelopedRoot        = $gDev
                    ImportArchiveRoot    = $jImp
                    RawArchiveRoot       = $lRaw
                    DevelopedArchiveRoot = $jDev
                    ExcelPath            = (Join-Path $gDev "写真管理一覧.xlsx")
                    Q1_Months            = "1,2,3"
                    Q2_Months            = "4,5,6"
                    Q3_Months            = "7,8,9"
                    Q4_Months            = "10,11,12"
                }

                # 1) Work(H:) date with linked G: dev + intentional subfolder name mismatch (01 vs 01_ModelA)
                $dWork = "2026_11_20"
                New-Item -ItemType Directory -Path (Join-Path $hImp "$dWork\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $hRaw "$dWork\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $gDev "$dWork\01_ModelA") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $hImp "$dWork\01\IMG_0001.JPG"), "imp-jpg", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $hRaw "$dWork\01\IMG_0001.CR3"), "raw-cr3", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $gDev "$dWork\01_ModelA\IMG_0001.JPG"), "dev-jpg", [System.Text.Encoding]::UTF8)

                # 2) Archive(J:, L:) nested YYYY年\N期\YYYY_MM_DD date (incl. 0-file & 1-file non-numbered subfolders for StrictMode Count regression)
                $dArch = "2026_11_15"
                $archRel = "2026年\4期\$dArch"
                New-Item -ItemType Directory -Path (Join-Path $jImp "$archRel\EmptySubA") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $jImp "$archRel\SingleSubOld") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $lRaw $archRel) -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $jDev "$archRel\EmptySubB") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $jDev "$archRel\SingleSubNew") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $jImp "$archRel\SingleSubOld\photoA.JPG"), "imp1", [System.Text.Encoding]::UTF8)
                [System.IO.File]::WriteAllText((Join-Path $jDev "$archRel\SingleSubNew\photoA.JPG"), "dev1", [System.Text.Encoding]::UTF8)

                # Verify Get-MasterDirFileStemSet never unrolls (0 files & 1 file both return Hashtable with .Count)
                $stem0 = Get-MasterDirFileStemSet -DirPath (Join-Path $jImp "$archRel\EmptySubA")
                Assert-TestTrue (($stem0 -is [hashtable]) -and ($stem0.Count -eq 0)) "Get-MasterDirFileStemSet (0 files) must return empty Hashtable"
                $stem1 = Get-MasterDirFileStemSet -DirPath (Join-Path $jImp "$archRel\SingleSubOld")
                Assert-TestTrue (($stem1 -is [hashtable]) -and ($stem1.Count -eq 1) -and $stem1.ContainsKey("photoA")) "Get-MasterDirFileStemSet (1 file) must return 1-key Hashtable"

                # Verify Work(H:) scan links G: dev and detects 2 subfolder mismatches
                $workRows = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Work")
                Assert-TestTrue ($workRows.Count -eq 1) "Work stage expected 1 date, got: $($workRows.Count)"
                Assert-TestTrue ($workRows[0].DateKey -eq "2026-11-20") "Work DateKey mismatch: $($workRows[0].DateKey)"
                Assert-TestTrue ($workRows[0].DevIsSharedFromG -eq $true -and -not [string]::IsNullOrWhiteSpace($workRows[0].DevPath)) "Work stage did not link G: DevelopedRoot"
                Assert-TestTrue ($workRows[0].MismatchCount -eq 2) "Expected 2 subfolder mismatches (Imp & Raw), got: $($workRows[0].MismatchCount)"

                # Verify Archive(J:, L:) recursive YYYY年\N期 scan + 1-file stem mismatch detection without StrictMode Count error
                $archRows = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Archive")
                Assert-TestTrue ($archRows.Count -eq 1) "Archive stage expected 1 nested date, got: $($archRows.Count)"
                Assert-TestTrue ($archRows[0].DateKey -eq "2026-11-15") "Archive DateKey mismatch: $($archRows[0].DateKey)"
                Assert-TestTrue ($archRows[0].PeriodLabel -eq "2026年\4期") "Archive PeriodLabel mismatch: $($archRows[0].PeriodLabel)"
                Assert-TestTrue (-not [string]::IsNullOrWhiteSpace($archRows[0].ImportPath) -and -not [string]::IsNullOrWhiteSpace($archRows[0].RawPath) -and -not [string]::IsNullOrWhiteSpace($archRows[0].DevPath)) "Archive 3 paths should all resolve"
                Assert-TestTrue ($archRows[0].MismatchCount -eq 1 -and $archRows[0].MismatchPlans[0].OldName -eq "SingleSubOld" -and $archRows[0].MismatchPlans[0].NewName -eq "SingleSubNew") "Archive 1-file stem mismatch detection failed"

                # Verify Work(H:) date is hidden from Completed(G:) view even though G: DevelopedRoot exists
                $compRowsWhileWork = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Completed")
                Assert-TestTrue ($compRowsWhileWork.Count -eq 0) "Completed stage must exclude dates that exist in Work(H:), got: $($compRowsWhileWork.Count)"

                # Verify unconditional Developed(現像後) priority: Dev=01 (bare) vs Imp/Raw=01_ModelB -> Dev(01) must win!
                $dPrio = "2026_11_18"
                New-Item -ItemType Directory -Path (Join-Path $gDev "$dPrio\01") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $gImp "$dPrio\01_ModelB") -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $gRaw "$dPrio\01_ModelB") -Force | Out-Null
                $compPrioRows = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Completed")
                Assert-TestTrue ($compPrioRows.Count -eq 1 -and $compPrioRows[0].DateKey -eq "2026-11-18") "Completed stage should show only non-Work date 2026-11-18"
                Assert-TestTrue ($compPrioRows[0].MismatchCount -eq 2) "Expected 2 mismatches (Imp & Raw -> Dev 01), got: $($compPrioRows[0].MismatchCount)"
                foreach ($mpPrio in @($compPrioRows[0].MismatchPlans)) {
                    Assert-TestTrue ($mpPrio.NewName -eq "01") "Developed folder (01) must always win over Imp/Raw detailed name, got: $($mpPrio.NewName)"
                }
                # Clean up prio test date before move cycle checks
                foreach ($rmP in @((Join-Path $gDev $dPrio), (Join-Path $gImp $dPrio), (Join-Path $gRaw $dPrio))) {
                    Remove-Item -LiteralPath $rmP -Recurse -Force -ErrorAction SilentlyContinue
                }

                # Verify existing archive year/period mismatch detection & bulk normalization (flat + wrong quarter + conflict skip + empty cleanup)
                $dFlat = "2026_02_10"
                New-Item -ItemType Directory -Path (Join-Path $jImp $dFlat) -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $lRaw $dFlat) -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $jDev $dFlat) -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $jDev "$dFlat\IMG_0010.JPG"), "flat-dev", [System.Text.Encoding]::UTF8)

                $dWrongQ = "2026_05_05"
                New-Item -ItemType Directory -Path (Join-Path $jDev "2026年\3期\$dWrongQ") -Force | Out-Null
                [System.IO.File]::WriteAllText((Join-Path $jDev "2026年\3期\$dWrongQ\IMG_0055.JPG"), "wrong-q", [System.Text.Encoding]::UTF8)

                $dConf = "2026_01_03"
                New-Item -ItemType Directory -Path (Join-Path $jImp $dConf) -Force | Out-Null
                New-Item -ItemType Directory -Path (Join-Path $jImp "2026年\1期\$dConf") -Force | Out-Null

                $archPeriodPlans = @(Find-ArchivePeriodMismatches -Config $mCfg)
                Assert-TestTrue ($archPeriodPlans.Count -eq 5) "Expected 5 archive period mismatch plans (3 flat + 1 wrongQ + 1 conflict), got: $($archPeriodPlans.Count)"
                $confPlan = @($archPeriodPlans | Where-Object { $_.DateKey -eq "2026-01-03" })[0]
                Assert-TestTrue ($null -ne $confPlan -and $confPlan.HasConflict -eq $true) "Conflict archive period plan not flagged"

                $normRes = Invoke-ArchivePeriodNormalization -Plans $archPeriodPlans -Config $mCfg
                Assert-TestTrue ($normRes.MovedCount -eq 4 -and $normRes.SkippedConflictCount -eq 1 -and @($normRes.Errors).Count -eq 0) "Archive period normalization result mismatch: moved=$($normRes.MovedCount) skipped=$($normRes.SkippedConflictCount)"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $jImp "2026年\1期\$dFlat")) -and (Test-Path -LiteralPath (Join-Path $lRaw "2026年\1期\$dFlat")) -and (Test-Path -LiteralPath (Join-Path $jDev "2026年\1期\$dFlat"))) "Flat archive folders not moved to 2026年\1期"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $jDev "2026年\2期\$dWrongQ\IMG_0055.JPG")) "Wrong-quarter folder not moved to 2026年\2期"
                Assert-TestTrue (-not (Test-Path -LiteralPath (Join-Path $jDev "2026年\3期"))) "Empty old quarter folder 2026年\3期 was not cleaned up"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $jImp $dConf)) "Conflicting archive source should be preserved safely"

                # Clean up archive period test folders so subsequent counts remain deterministic
                foreach ($rmA in @((Join-Path $jImp "2026年\1期"), (Join-Path $lRaw "2026年\1期"), (Join-Path $jDev "2026年\1期"), (Join-Path $jDev "2026年\2期"), (Join-Path $jImp $dConf))) {
                    if (Test-Path -LiteralPath $rmA) { Remove-Item -LiteralPath $rmA -Recurse -Force -ErrorAction SilentlyContinue }
                }

                # Execute 3-root subfolder name auto-sync
                $syncRes = Invoke-SubFolderNameAutoSync -SyncPlans $workRows[0].MismatchPlans -Config $mCfg
                Assert-TestTrue ($syncRes.RenamedCount -eq 2 -and @($syncRes.Errors).Count -eq 0) "Auto-sync expected 2 renames with 0 errors, got: $($syncRes.RenamedCount)"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $hImp "$dWork\01_ModelA")) "Import subfolder was not renamed to 01_ModelA"
                Assert-TestTrue (Test-Path -LiteralPath (Join-Path $hRaw "$dWork\01_ModelA")) "Raw subfolder was not renamed to 01_ModelA"

                # Stage move cycle: Work(H:) -> Completed(G:) -> Archive(J:,L:) -> Completed(G:) -> Work(H:)
                $workRows2 = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Work")
                Assert-TestTrue ($workRows2[0].MismatchCount -eq 0) "MismatchCount should be 0 after auto-sync"

                $planW2C = Get-StageMovePlan -DateRecord $workRows2[0] -TargetStage "Completed" -Config $mCfg
                Assert-TestTrue (@($planW2C.Items).Count -eq 2 -and @($planW2C.KeptItems).Count -ge 1 -and @($planW2C.Conflicts).Count -eq 0) "Work->Completed move plan invalid"
                $resW2C = Invoke-StageMoveExecution -MovePlan $planW2C -Config $mCfg
                Assert-TestTrue ($resW2C.MovedCount -eq 2) "Work->Completed moved count mismatch: $($resW2C.MovedCount)"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $gImp "$dWork\01_ModelA")) -and (Test-Path -LiteralPath (Join-Path $gRaw "$dWork\01_ModelA")) -and (Test-Path -LiteralPath (Join-Path $gDev "$dWork\01_ModelA"))) "Work->Completed destination folders missing"
                Assert-TestTrue (-not (Test-Path -LiteralPath (Join-Path $hImp $dWork)) -and -not (Test-Path -LiteralPath (Join-Path $hRaw $dWork))) "Work->Completed source folders should be removed"

                $compRows = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Completed")
                Assert-TestTrue ($compRows.Count -eq 1 -and $compRows[0].DateKey -eq "2026-11-20") "Completed scan after W->C failed"

                $planC2A = Get-StageMovePlan -DateRecord $compRows[0] -TargetStage "Archive" -Config $mCfg
                Assert-TestTrue (@($planC2A.Items).Count -eq 3 -and $planC2A.PeriodPath -eq "2026年\4期") "Completed->Archive move plan invalid"
                $resC2A = Invoke-StageMoveExecution -MovePlan $planC2A -Config $mCfg
                Assert-TestTrue ($resC2A.MovedCount -eq 3) "Completed->Archive moved count mismatch: $($resC2A.MovedCount)"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $jImp "2026年\4期\$dWork\01_ModelA")) -and (Test-Path -LiteralPath (Join-Path $lRaw "2026年\4期\$dWork\01_ModelA")) -and (Test-Path -LiteralPath (Join-Path $jDev "2026年\4期\$dWork\01_ModelA"))) "Completed->Archive destination folders missing"

                $archRows2 = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Archive")
                $recArchWork = @($archRows2 | Where-Object { $_.DateKey -eq "2026-11-20" })[0]
                Assert-TestTrue ($null -ne $recArchWork) "Archived 2026_11_20 not found in Archive scan"

                $planA2C = Get-StageMovePlan -DateRecord $recArchWork -TargetStage "Completed" -Config $mCfg
                $resA2C = Invoke-StageMoveExecution -MovePlan $planA2C -Config $mCfg
                Assert-TestTrue ($resA2C.MovedCount -eq 3) "Archive->Completed restore count mismatch: $($resA2C.MovedCount)"

                $compRows2 = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Completed")
                $planC2W = Get-StageMovePlan -DateRecord $compRows2[0] -TargetStage "Work" -Config $mCfg
                $resC2W = Invoke-StageMoveExecution -MovePlan $planC2W -Config $mCfg
                Assert-TestTrue ($resC2W.MovedCount -eq 2 -and (Test-Path -LiteralPath (Join-Path $hImp $dWork)) -and (Test-Path -LiteralPath (Join-Path $gDev $dWork))) "Completed->Work restore failed"

                # Collision guard & cross-stage diagnostics
                New-Item -ItemType Directory -Path (Join-Path $gImp $dWork) -Force | Out-Null
                $workRows3 = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Work")
                $planConflict = Get-StageMovePlan -DateRecord $workRows3[0] -TargetStage "Completed" -Config $mCfg
                Assert-TestTrue (@($planConflict.Conflicts).Count -gt 0) "Destination collision should be detected in Get-StageMovePlan"
                $conflictBlocked = $false
                try {
                    [void](Invoke-StageMoveExecution -MovePlan $planConflict -Config $mCfg)
                } catch {
                    $conflictBlocked = $true
                }
                Assert-TestTrue ($conflictBlocked -and (Test-Path -LiteralPath (Join-Path $hImp $dWork))) "Collision guard failed to block move or protect source"

                $progLogs = New-Object System.Collections.ArrayList
                $onProgCb = { param([string]$m) [void]$progLogs.Add($m) }
                $workProgCheck = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Work" -OnProgress $onProgCb)
                Assert-TestTrue ($workProgCheck.Count -eq 1 -and $workProgCheck[0].DateKey -eq "2026-11-20") "OnProgress polluted Find-MasterStageDateFolders return value"
                Assert-TestTrue ($progLogs.Count -ge 3) "Find-MasterStageDateFolders did not emit progress messages"

                $progLogs.Clear()
                $diagRes = Invoke-MasterCrossStageDiagnostics -Config $mCfg -OnProgress $onProgCb
                Assert-TestTrue ($null -ne $diagRes -and $diagRes.WorkCount -eq 1 -and $diagRes.CompletedCount -eq 0 -and $diagRes.ArchiveCount -eq 1 -and $diagRes.OverlapCount -ge 1 -and $diagRes.ArchivePeriodMismatchCount -eq 0) "Cross-stage diagnostics counts mismatch"
                Assert-TestTrue ($progLogs.Count -ge 5) "Invoke-MasterCrossStageDiagnostics did not emit expected progress messages"

                # Resolve-PhotoStageForPaths & multi-select batch move (Invoke-StageMoveBatchExecution)
                Assert-TestTrue ((Resolve-PhotoStageForPaths -Config $mCfg -ImportPath (Join-Path $hImp "2026_11_20")) -eq "Work") "Resolve-PhotoStageForPaths Work mismatch"
                Assert-TestTrue ((Resolve-PhotoStageForPaths -Config $mCfg -ImportPath (Join-Path $gImp "2026_11_20") -DevPath (Join-Path $gDev "2026_11_20")) -eq "Completed") "Resolve-PhotoStageForPaths Completed mismatch"
                Assert-TestTrue ((Resolve-PhotoStageForPaths -Config $mCfg -DevPath (Join-Path $jDev "2026年\4期\2026_11_15")) -eq "Archive") "Resolve-PhotoStageForPaths Archive mismatch"

                $bDate1 = "2026_11_22"
                $bDate2 = "2026_11_23"
                foreach ($bd in @($bDate1, $bDate2)) {
                    New-Item -ItemType Directory -Path (Join-Path $hImp "$bd\01") -Force | Out-Null
                    New-Item -ItemType Directory -Path (Join-Path $hRaw "$bd\01") -Force | Out-Null
                    New-Item -ItemType Directory -Path (Join-Path $gDev "$bd\01") -Force | Out-Null
                    [System.IO.File]::WriteAllText((Join-Path $hImp "$bd\01\B.JPG"), "b-imp", [System.Text.Encoding]::UTF8)
                    [System.IO.File]::WriteAllText((Join-Path $hRaw "$bd\01\B.CR3"), "b-raw", [System.Text.Encoding]::UTF8)
                }
                $batchWorkRows = @(Find-MasterStageDateFolders -Config $mCfg -Stage "Work" | Where-Object { $_.FolderName -in @($bDate1, $bDate2) })
                Assert-TestTrue ($batchWorkRows.Count -eq 2) "Batch move setup expected 2 work rows, got: $($batchWorkRows.Count)"
                $batchPlans = @($batchWorkRows | ForEach-Object { Get-StageMovePlan -DateRecord $_ -TargetStage "Completed" -Config $mCfg })
                $batchRes = Invoke-StageMoveBatchExecution -MovePlans $batchPlans -Config $mCfg -OnProgress $onProgCb
                Assert-TestTrue ($batchRes.MovedDateCount -eq 2 -and $batchRes.MovedRootCount -eq 4 -and @($batchRes.Errors).Count -eq 0) "Batch move result mismatch: dates=$($batchRes.MovedDateCount) roots=$($batchRes.MovedRootCount) err=$(@($batchRes.Errors).Count)"
                Assert-TestTrue ((Test-Path -LiteralPath (Join-Path $gImp "$bDate1\01\B.JPG")) -and (Test-Path -LiteralPath (Join-Path $gRaw "$bDate2\01\B.CR3"))) "Batch move destination files missing"

                $masterRaw = [System.IO.File]::ReadAllText($masterScript, [System.Text.Encoding]::UTF8)
                Assert-TestTrue ($masterRaw.Contains('$cmbArchiveYear') -and $masterRaw.Contains('Invoke-StageMoveBatchExecution') -and $masterRaw.Contains('日次ワークフローを開く') -and $masterRaw.Contains('$pnlActionBar.Dock = "Bottom"') -and $masterRaw.Contains('Invoke-PhotoLedgerFullBackfillAndHeal') -and $masterRaw.Contains('$btnOpenViewerExcel')) "PhotoToolsMaster.ps1 missing Dock layout / Archive year filter / batch archive move / DailyWorkflow / full backfill / viewer Excel button"

                return "PhotoToolsMaster test passed successfully."
            }
            "MessageTemplateHelper" {
                $helperFile   = Join-Path $RootDir "common\MessageTemplateHelper.ps1"
                $composerFile = Join-Path $RootDir "editor\MessageComposerDialog.ps1"
                $settingsFile = Join-Path $RootDir "editor\SettingsEditor.ps1"
                Test-PsSyntax -FilePath $helperFile
                Test-PsSyntax -FilePath $composerFile
                Test-PsSyntax -FilePath $settingsFile
                . $helperFile

                $storePath = Join-Path $sandboxDir "message_templates.json"
                $store = Get-MessageTemplateStore -FilePath $storePath
                Assert-TestTrue (@($store.Templates).Count -eq 6) "Initial Templates list should have 6 default category templates (got: $(@($store.Templates).Count))"
                $selInitStudio = Select-DefaultTemplateForCategory -Store $store -Category "スタジオ"
                Assert-TestTrue ($null -ne $selInitStudio -and [string]$selInitStudio["Category"] -eq "スタジオ") "Initial default template for スタジオ not found"
                Assert-TestTrue (@($store.MegaCommentPresets).Count -eq 5) "Initial MegaCommentPresets should have 5 presets"

                # Add template & verify save/reload + category default selection
                $store.Templates = @(
                    [ordered]@{ Id = "tpl_ev"; Name = "イベント用"; Category = "イベント"; IsDefault = $true; Body = "{名前}様`r`n{データリンク}" },
                    [ordered]@{ Id = "tpl_cm"; Name = "共通"; Category = "共通"; IsDefault = $true; Body = "{名前}さん`r`n{データリンク}`r`n{MEGAコメント}" }
                )
                [void](Save-MessageTemplateStore -FilePath $storePath -Store $store)
                $reloaded = Get-MessageTemplateStore -FilePath $storePath
                Assert-TestTrue (@($reloaded.Templates).Count -eq 2) "Saved templates reload count mismatch"
                $selEv = Select-DefaultTemplateForCategory -Store $reloaded -Category "イベント"
                Assert-TestTrue ($null -ne $selEv -and $selEv["Id"] -eq "tpl_ev") "Category default template selection failed"

                # Solo GigaFile render: omit DL password when empty, format expiry as yyyy/MM/ddまで
                $soloEntry = @{
                    DateStr        = "2026_11_25"
                    Category       = "個撮"
                    EventName      = "スタジオ"
                    GigaFileLink   = "https://10.gigafile.nu/1225-solo"
                    MegaLink       = "https://mega.nz/folder/solo"
                    DlPassword     = ""
                    GigaFileExpiry = "2026/12/25"
                    Persons        = @(@{ Name = "モデルA"; CostumeOrChar = "キャラA"; XAccount = "@model_a" })
                }
                $msgGiga = Render-DeliveryMessage `
                    -TemplateBody "{名前}様`r`n{データリンク}`r`n{MEGAコメント}" `
                    -LinkType "GigaFile" `
                    -FolderEntries @($soloEntry) `
                    -RecipientName "モデルA" `
                    -RecipientXAccount "@model_a" `
                    -RecipientXUrl "https://x.com/model_a" `
                    -MegaCommentText "MEGA案内文"
                Assert-TestTrue ($msgGiga.Contains("https://10.gigafile.nu/1225-solo")) "Solo GigaFile URL missing"
                Assert-TestTrue (-not $msgGiga.Contains("DLパスワード")) "Empty DL password should be omitted"
                Assert-TestTrue ($msgGiga.Contains("保持期間：2026/12/25まで")) "Expiry format mismatch"
                Assert-TestTrue (-not $msgGiga.Contains("MEGA案内文")) "MEGA comment should not appear when GigaFile is selected"
                Assert-TestTrue (-not $msgGiga.Contains("個撮リンク")) "Single solo link should not include header"

                # Multi-folder combined render: solo + 2-person + 3-person with companions joined by 、
                $multi2 = @{
                    DateStr        = "2026_11_25"
                    Category       = "併せ"
                    EventName      = "併せ撮影"
                    GigaFileLink   = "https://10.gigafile.nu/1225-pair"
                    MegaLink       = "https://mega.nz/folder/pair"
                    DlPassword     = "7777"
                    GigaFileExpiry = "2026/12/25まで"
                    Persons        = @(
                        @{ Name = "モデルA"; CostumeOrChar = "キャラA"; XAccount = "@model_a" },
                        @{ Name = "モデルB"; CostumeOrChar = "キャラB"; XAccount = "@model_b" }
                    )
                }
                $multi3 = @{
                    DateStr        = "2026_11_25"
                    Category       = "併せ"
                    EventName      = "併せ撮影"
                    GigaFileLink   = "https://10.gigafile.nu/1225-trio"
                    MegaLink       = "https://mega.nz/folder/trio"
                    DlPassword     = ""
                    GigaFileExpiry = ""
                    Persons        = @(
                        @{ Name = "モデルA"; CostumeOrChar = "キャラA"; XAccount = "@model_a" },
                        @{ Name = "モデルB"; CostumeOrChar = "キャラB"; XAccount = "@model_b" },
                        @{ Name = "モデルC"; CostumeOrChar = "キャラC"; XAccount = "@model_c" }
                    )
                }
                $msgCombined = Render-DeliveryMessage `
                    -TemplateBody "{名前}様`r`n{データリンク}" `
                    -LinkType "GigaFile" `
                    -FolderEntries @($soloEntry, $multi2, $multi3) `
                    -RecipientName "モデルA" `
                    -RecipientXAccount "@model_a" `
                    -RecipientXUrl "https://x.com/model_a" `
                    -MegaCommentText "MEGA案内文"
                Assert-TestTrue ($msgCombined.Contains("個撮リンク１")) "Solo folder header mismatch in combined mode"
                Assert-TestTrue ($msgCombined.Contains("複数リンク１`r`nモデルB（キャラB）")) "2-person companion line mismatch"
                Assert-TestTrue ($msgCombined.Contains("複数リンク２`r`nモデルB（キャラB）、モデルC（キャラC）")) "3-person companion join mismatch"
                Assert-TestTrue ($msgCombined.Contains("DLパスワード：7777")) "Non-empty DL password missing"

                # MEGA render without explicit {MEGAコメント} token -> auto-appended after {データリンク}
                $msgMegaAuto = Render-DeliveryMessage `
                    -TemplateBody "{名前}様`r`n{データリンク}" `
                    -LinkType "MEGA" `
                    -FolderEntries @($soloEntry) `
                    -RecipientName "モデルA" `
                    -RecipientXAccount "@model_a" `
                    -RecipientXUrl "https://x.com/model_a" `
                    -MegaCommentText "MEGA保存案内テスト"
                Assert-TestTrue ($msgMegaAuto.Contains("https://mega.nz/folder/solo")) "MEGA URL missing"
                Assert-TestTrue ($msgMegaAuto.Contains("MEGA保存案内テスト")) "MEGA comment auto-append failed"

                return "MessageTemplateHelper test passed successfully."
            }
            "GeminiCharacterHelper" {
                $aiHelper = Join-Path $RootDir "common\GeminiCharacterHelper.ps1"
                $aiDialog = Join-Path $RootDir "editor\CharacterLookupDialog.ps1"
                $settings = Join-Path $RootDir "editor\SettingsEditor.ps1"
                $editor   = Join-Path $RootDir "editor\PhotoInfoEditor.ps1"
                Test-PsSyntax -FilePath $aiHelper
                Test-PsSyntax -FilePath $aiDialog
                Test-PsSyntax -FilePath $settings
                Test-PsSyntax -FilePath $editor
                . $aiHelper

                # Settings default & round-trip
                $sPath = Join-Path $sandboxDir "ai_character_settings.json"
                $def = Get-GeminiCharacterSettings -SettingsPath $sPath
                Assert-TestTrue ($def.ModelName -eq "gemini-4-hydrogen") "Default model mismatch: $($def.ModelName)"
                Assert-TestTrue ($def.PaidTierConfirmed -eq $false) "Default PaidTierConfirmed must be false"
                Assert-TestTrue ($def.DefaultOutputFormat -eq "CharWithSeries") "Default output format mismatch"
                $def.PaidTierConfirmed = $true
                $def.MaxImageEdgePx = 768
                $def.ModelName = "models/gemini-4-hydrogen (Gemini 4 Hydrogen)"
                [void](Save-GeminiCharacterSettings -Settings $def -SettingsPath $sPath)
                $reloaded = Get-GeminiCharacterSettings -SettingsPath $sPath
                Assert-TestTrue ($reloaded.PaidTierConfirmed -eq $true -and $reloaded.MaxImageEdgePx -eq 768 -and $reloaded.ModelName -eq "gemini-4-hydrogen") "Settings save/reload/normalize mismatch"

                # Model normalization, MethodInvocationException -> WebException unwrap & dynamic model priority selection
                Assert-TestTrue ((Normalize-GeminiModelName -ModelName "models/gemini-3.1-flash-lite") -eq "gemini-3.1-flash-lite") "Normalize-GeminiModelName models/ prefix strip failed"
                $innerWebEx = New-Object System.Net.WebException("The remote server returned an error: (404) Not Found.")
                $wrappedMie = New-Object System.Management.Automation.MethodInvocationException("Exception calling GetResponse", $innerWebEx)
                $unwrappedWebEx = Resolve-WebExceptionFromError -ErrorOrException $wrappedMie
                Assert-TestTrue ($null -ne $unwrappedWebEx -and $unwrappedWebEx -is [System.Net.WebException]) "Resolve-WebExceptionFromError failed to unwrap MethodInvocationException"
                $errInfoChk = Get-GeminiWebErrorInfo -ErrorOrException $wrappedMie -ModelName "gemini-2.5-flash"
                Assert-TestTrue ([bool]$errInfoChk.IsWebException -and -not ([string]$errInfoChk.FriendlyMessage).Contains("GetResponse")) "Get-GeminiWebErrorInfo leaked MethodInvocationException wrapper"

                $mockApiModels = @(
                    [PSCustomObject]@{ name = "models/gemini-embedding-2"; displayName = "Embedding 2"; supportedGenerationMethods = @("embedContent") },
                    [PSCustomObject]@{ name = "models/gemini-2.0-flash"; displayName = "Deprecated 2.0"; supportedGenerationMethods = @("generateContent") },
                    [PSCustomObject]@{ name = "models/gemini-3.8-flash-tts"; displayName = "Flash TTS"; supportedGenerationMethods = @("generateContent") },
                    [PSCustomObject]@{ name = "models/gemini-3.1-flash-lite"; displayName = "Gemini 3.1 Flash Lite"; supportedGenerationMethods = @("generateContent") },
                    [PSCustomObject]@{ name = "models/gemini-4-hydrogen"; displayName = "Gemini 4 Hydrogen"; supportedGenerationMethods = @("generateContent") }
                )
                $rankedModels = @(Select-PreferredGeminiModelFromList -ModelEntries $mockApiModels)
                Assert-TestTrue ($rankedModels.Count -eq 2 -and $rankedModels[0].ModelName -eq "gemini-4-hydrogen" -and $rankedModels[1].ModelName -eq "gemini-3.1-flash-lite") "Select-PreferredGeminiModelFromList priority/filter mismatch"

                # DPAPI key protection round-trip (must not store plaintext)
                $kPath = Join-Path $sandboxDir "gemini_api_key.dat"
                $sampleKey = "AIzaSyTestSandboxKeyValue123456"
                [void](Save-GeminiApiKeyProtected -PlainApiKey $sampleKey -KeyPath $kPath)
                Assert-TestTrue (Test-GeminiApiKeyStored -KeyPath $kPath) "Encrypted key file not created"
                $rawKeyText = [System.Text.Encoding]::UTF8.GetString([System.IO.File]::ReadAllBytes($kPath))
                Assert-TestTrue (-not $rawKeyText.Contains($sampleKey)) "Plaintext API key leaked into dat file"
                $decrypted = Get-GeminiApiKeyDecrypted -KeyPath $kPath
                Assert-TestTrue ($decrypted -eq $sampleKey) "DPAPI decrypt round-trip mismatch"
                Assert-TestTrue (Remove-GeminiApiKeyProtected -KeyPath $kPath) "Key removal failed"
                Assert-TestTrue (-not (Test-GeminiApiKeyStored -KeyPath $kPath)) "Key still exists after removal"

                # Output format verification
                Assert-TestTrue ((Format-CharacterResultText -CharacterName "フリーレン" -SeriesName "葬送のフリーレン" -FormatType "CharWithSeries") -eq "フリーレン（葬送のフリーレン）") "CharWithSeries format mismatch"
                Assert-TestTrue ((Format-CharacterResultText -CharacterName "フリーレン" -SeriesName "葬送のフリーレン" -FormatType "CharOnly") -eq "フリーレン") "CharOnly format mismatch"
                Assert-TestTrue ((Format-CharacterResultText -CharacterName "フリーレン" -SeriesName "葬送のフリーレン" -FormatType "SeriesSlashChar") -eq "葬送のフリーレン / フリーレン") "SeriesSlashChar format mismatch"

                # Sanitized in-memory payload verification (resize + EXIF strip + Black/Mosaic mask)
                $imgPath = Join-Path $sandboxDir "sample_photo.jpg"
                $srcBmp = New-Object System.Drawing.Bitmap(1200, 800)
                $g = [System.Drawing.Graphics]::FromImage($srcBmp)
                try {
                    $g.Clear([System.Drawing.Color]::FromArgb(240, 240, 240))
                } finally {
                    $g.Dispose()
                }
                $srcBmp.Save($imgPath, [System.Drawing.Imaging.ImageFormat]::Jpeg)
                $srcBmp.Dispose()

                $maskRects = @([PSCustomObject]@{ X = 0.25; Y = 0.25; W = 0.5; H = 0.5 })
                $payloadBlack = New-SanitizedImagePayload -ImagePath $imgPath -MaskRectsNormalized $maskRects -MaskStyle "Black" -MaxEdgePx 640 -JpegQuality 75
                Assert-TestTrue ($payloadBlack.Width -eq 640 -and $payloadBlack.Height -eq 427) "Resized dimensions mismatch: $($payloadBlack.Width)x$($payloadBlack.Height)"
                Assert-TestTrue ($payloadBlack.MaskCount -eq 1) "Mask count mismatch"

                # Verify output JPEG has 0 EXIF metadata tags (excluding GDI+ JPEG quantization tables 0x5090/0x5091) and masked center pixel is darkened
                $msChk = New-Object System.IO.MemoryStream(,$payloadBlack.PreviewBytes)
                $chkImg = [System.Drawing.Image]::FromStream($msChk)
                try {
                    $exifIds = @($chkImg.PropertyIdList | Where-Object { $_ -ne 0x5090 -and $_ -ne 0x5091 })
                    Assert-TestTrue ($exifIds.Count -eq 0) "Sanitized JPEG should have 0 EXIF metadata items (found IDs: $($exifIds -join ','))"
                    $asciiPreview = [System.Text.Encoding]::ASCII.GetString($payloadBlack.PreviewBytes)
                    Assert-TestTrue (-not $asciiPreview.Contains("Exif`0")) "Sanitized JPEG must not contain an Exif APP1 header"
                    $chkBmp = New-Object System.Drawing.Bitmap($chkImg)
                    try {
                        $centerPx = $chkBmp.GetPixel(320, 213)
                        Assert-TestTrue ($centerPx.R -lt 50 -and $centerPx.G -lt 50 -and $centerPx.B -lt 50) "Black mask did not darken masked region"
                    } finally {
                        $chkBmp.Dispose()
                    }
                } finally {
                    $chkImg.Dispose()
                    $msChk.Dispose()
                }

                $payloadMosaic = New-SanitizedImagePayload -ImagePath $imgPath -MaskRectsNormalized $maskRects -MaskStyle "Mosaic" -MaxEdgePx 640 -JpegQuality 75
                Assert-TestTrue ($payloadMosaic.MaskCount -eq 1 -and -not [string]::IsNullOrWhiteSpace($payloadMosaic.Base64)) "Mosaic mask payload generation failed"

                return "GeminiCharacterHelper test passed successfully."
            }
            "SampleImageHelper" {
                $sampleFile = Join-Path $RootDir "common\SampleImageHelper.ps1"
                $editorFile = Join-Path $RootDir "editor\PhotoInfoEditor.ps1"
                $wfFile     = Join-Path $RootDir "workflow\DailyWorkflow.ps1"
                Test-PsSyntax -FilePath $sampleFile
                Test-PsSyntax -FilePath $editorFile
                Test-PsSyntax -FilePath $wfFile
                . $sampleFile

                $devDir = Join-Path $sandboxDir "dev"
                $impDir = Join-Path $sandboxDir "imp"
                $emptyDevDir = Join-Path $sandboxDir "dev_empty"
                New-Item -ItemType Directory -Path $devDir -Force | Out-Null
                New-Item -ItemType Directory -Path $impDir -Force | Out-Null
                New-Item -ItemType Directory -Path $emptyDevDir -Force | Out-Null

                $devImg1 = Join-Path $devDir "IMG_0001.png"
                $devImg2 = Join-Path $devDir "IMG_0010.png"
                $impImg1 = Join-Path $impDir "RAW_PREV_1.png"
                $tmpBmp = New-Object System.Drawing.Bitmap(320, 200)
                try {
                    $tmpBmp.Save($devImg1, [System.Drawing.Imaging.ImageFormat]::Png)
                    $tmpBmp.Save($devImg2, [System.Drawing.Imaging.ImageFormat]::Png)
                    $tmpBmp.Save($impImg1, [System.Drawing.Imaging.ImageFormat]::Png)
                } finally {
                    $tmpBmp.Dispose()
                }

                $pairBoth = [PSCustomObject]@{ Target = $devDir; DevFolder = $devDir; ImportFolder = $impDir }
                $dual = Resolve-SampleImageDualSources -PairedObj $pairBoth
                Assert-TestTrue ($dual.DevExists -and $dual.ImportExists) "Dual source existence flags mismatch"
                Assert-TestTrue ($dual.DefaultSourceKey -eq "Dev") "DefaultSourceKey should prefer Dev when images exist"
                Assert-TestTrue (@($dual.DevCollection.ImagePaths).Count -eq 2) "Dev image count mismatch"
                Assert-TestTrue (@($dual.ImportCollection.ImagePaths).Count -eq 1) "Import image count mismatch"
                $impCol = Get-SampleDualCollectionByKey -DualSources $dual -SourceKey "Import"
                Assert-TestTrue ($impCol.SourceLabel -eq "取込元" -and @($impCol.ImagePaths).Count -eq 1) "Import switch lookup failed"

                $pairFallback = [PSCustomObject]@{ Target = $emptyDevDir; DevFolder = $emptyDevDir; ImportFolder = $impDir }
                $dualFb = Resolve-SampleImageDualSources -PairedObj $pairFallback
                Assert-TestTrue ($dualFb.DefaultSourceKey -eq "Import") "Empty Dev folder should fallback to Import"

                $thumbRes = New-SampleLetterboxedThumbnail -FilePath $devImg1 -ThumbWidth 176 -ThumbHeight 132
                try {
                    Assert-TestTrue ($null -ne $thumbRes -and $null -ne $thumbRes.Bitmap) "Letterboxed thumbnail generation failed"
                    Assert-TestTrue ($thumbRes.Bitmap.Width -eq 176 -and $thumbRes.Bitmap.Height -eq 132) "Thumbnail size mismatch"
                    Assert-TestTrue ($thumbRes.OriginalWidth -eq 320 -and $thumbRes.OriginalHeight -eq 200 -and $thumbRes.FileSizeBytes -gt 0) "Original metadata mismatch"
                } finally {
                    if ($null -ne $thumbRes -and $null -ne $thumbRes.Bitmap) { $thumbRes.Bitmap.Dispose() }
                }

                Remove-Item -LiteralPath $devImg1 -Force
                Assert-TestTrue (-not (Test-Path -LiteralPath $devImg1)) "Source file remained locked after thumbnail generation"

                $phBmp = New-SamplePlaceholderThumbnail -ThumbWidth 128 -ThumbHeight 96 -LabelText "読込中..."
                try {
                    Assert-TestTrue ($null -ne $phBmp -and $phBmp.Width -eq 128 -and $phBmp.Height -eq 96) "Placeholder thumbnail dimensions mismatch"
                } finally {
                    if ($null -ne $phBmp) { $phBmp.Dispose() }
                }

                return "SampleImageHelper test passed successfully."
            }
            "FolderRenameHelper" {
                $frFile     = Join-Path $RootDir "common\FolderRenameHelper.ps1"
                $cfgFile    = Join-Path $RootDir "common\ConfigHelper.ps1"
                $piFile     = Join-Path $RootDir "common\PhotoInfoHelper.ps1"
                $exFile     = Join-Path $RootDir "common\ExcelHelper.ps1"
                $editorFile = Join-Path $RootDir "editor\PhotoInfoEditor.ps1"
                $wfFile     = Join-Path $RootDir "workflow\DailyWorkflow.ps1"
                $masterFile = Join-Path $RootDir "PhotoToolsMaster.ps1"
                $viewerFile = Join-Path $RootDir "LedgerViewer.ps1"
                $gfFile     = Join-Path $RootDir "common\GigaFileHelper.ps1"
                foreach ($fChk in @($frFile, $cfgFile, $piFile, $exFile, $editorFile, $wfFile, $masterFile, $viewerFile, $gfFile)) {
                    Test-PsSyntax -FilePath $fChk
                }
                . $cfgFile
                . $piFile
                . $exFile
                . $frFile

                $dateKey = "2026_09_01"

                # 1) 日付フォルダ除外ガード
                Assert-TestTrue (-not (Test-IsRenameableSubFolder -PairedObj @{ IsDateRootMode = $true; DateFolderName = $dateKey; RelativePath = $dateKey; SubFolderRelative = "" })) "Date root must not be renameable"
                Assert-TestTrue (Test-IsRenameableSubFolder -PairedObj @{ IsDateRootMode = $false; DateFolderName = $dateKey; RelativePath = "$dateKey\01"; SubFolderRelative = "01" }) "Child folder should be renameable"
                Assert-TestTrue (Test-IsRenameableSubFolder -PairedObj @{ IsDateRootMode = $false; DateFolderName = $dateKey; RelativePath = "$dateKey\01\subA"; SubFolderRelative = "01\subA" }) "Grandchild folder should be renameable"

                # 2) 命名パターン・フォールバック・複数人・連番維持
                $persons = @(
                    [PSCustomObject]@{ Name = "山田花子"; CostumeOrChar = "フリーレン" },
                    [PSCustomObject]@{ Name = "佐藤太郎"; CostumeOrChar = "フェルン" }
                )
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "NameOnly") -eq "山田花子") "NameOnly mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "CharacterOnly") -eq "フリーレン") "CharacterOnly mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "NameAndCharacter") -eq "山田花子_フリーレン") "NameAndCharacter mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "CharacterAndName") -eq "フリーレン_山田花子") "CharacterAndName mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "NameAndCharacter" -KeepNumberPrefix $true) -eq "01_山田花子_フリーレン") "KeepNumberPrefix mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "NameAndCharacter" -MultiPersonMode "AllJoined") -eq "山田花子_フリーレン_佐藤太郎_フェルン") "AllJoined mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons $persons -CurrentLeafName "01" -Pattern "NameAndCharacter" -MultiPersonMode "SpecificIndex" -SpecificPersonIndex 1) -eq "佐藤太郎_フェルン") "SpecificIndex mismatch"
                Assert-TestTrue ((Get-CandidateFolderNameFromPersons -Persons @([PSCustomObject]@{ Name = "単独モデル"; CostumeOrChar = "" }) -CurrentLeafName "01" -Pattern "CharacterOnly") -eq "単独モデル") "Character fallback mismatch"

                # 3) 禁止文字サニタイズ・予約名・文字数制限 (80 / 100 / 230)
                Assert-TestTrue ((ConvertTo-SafeFolderNameSegment -RawText 'A/B:C*?"<>|') -eq "A_B_C") "Sanitize invalid chars mismatch"
                Assert-TestTrue ((ConvertTo-SafeFolderNameSegment -RawText "CON") -eq "CON_folder") "Reserved device name avoidance mismatch"
                $longStr = "あ" * 120
                Assert-TestTrue ((ConvertTo-SafeFolderNameSegment -RawText $longStr).Length -eq 80) "Auto-generated name should cap at 80 chars"
                Assert-TestTrue (-not (Test-ValidLeafFolderName -LeafName "bad:name").IsValid) "Manual invalid char should be rejected"
                Assert-TestTrue (-not (Test-ValidLeafFolderName -LeafName "NUL").IsValid) "Manual reserved name should be rejected"
                Assert-TestTrue (-not (Test-ValidLeafFolderName -LeafName ("x" * 101)).IsValid) "Manual 101-char name should be rejected"

                # 4) 3ルート＋台帳サンドボックス準備
                $impRoot = Join-Path $sandboxDir "imp"
                $devRoot = Join-Path $sandboxDir "dev"
                $rawRoot = Join-Path $sandboxDir "raw"
                $impDate = Join-Path $impRoot $dateKey
                $devDate = Join-Path $devRoot $dateKey
                $rawDate = Join-Path $rawRoot $dateKey
                foreach ($bDir in @($impDate, $devDate, $rawDate)) {
                    New-Item -ItemType Directory -Path (Join-Path $bDir "01\subA") -Force | Out-Null
                    New-Item -ItemType Directory -Path (Join-Path $bDir "02") -Force | Out-Null
                }
                # 現像後ルートにのみ衝突先を作成
                New-Item -ItemType Directory -Path (Join-Path $devDate "衝突モデル") -Force | Out-Null

                $xlsxPath = Join-Path $devRoot "写真管理一覧.xlsx"
                $cfg = @{
                    ImportRoot1   = $impRoot
                    DevelopedRoot = $devRoot
                    RawSaveRoot   = $rawRoot
                    ExcelPath     = $xlsxPath
                }

                # 写真情報.txt を各フォルダへ書込
                [void](Write-PhotoInfoTxt -FolderPath (Join-Path $devDate "01") -Data @{
                    ShootDate = $dateKey
                    Persons   = @(@{ Name = "山田花子"; CostumeOrChar = "フリーレン"; XAccount = ""; Comment = "" })
                })
                [void](Write-PhotoInfoTxt -FolderPath (Join-Path $devDate "01\subA") -Data @{
                    ShootDate = $dateKey
                    Persons   = @(@{ Name = "佐藤太郎"; CostumeOrChar = "フェルン"; XAccount = ""; Comment = "" })
                })
                [void](Write-PhotoInfoTxt -FolderPath (Join-Path $devDate "02") -Data @{
                    ShootDate = $dateKey
                    Persons   = @(@{ Name = "衝突モデル"; CostumeOrChar = ""; XAccount = ""; Comment = "" })
                })

                # フルパス230文字超過ガード検証
                $longBaseRoot = Join-Path $sandboxDir ("p" * 150)
                New-Item -ItemType Directory -Path $longBaseRoot -Force | Out-Null
                $deepPlan = @(@{
                    IsSelected         = $true
                    RelativeSubPath    = "01"
                    ParentRelativePath = ""
                    Depth              = 1
                    CurrentLeafName    = "01"
                    ProposedLeafName   = ("z" * 95)
                    IsManuallyEdited   = $true
                    Persons            = @()
                    Status             = ""
                    StatusMessage      = ""
                })
                Update-FolderRenamePlansValidation -Plans $deepPlan -ImportDateDir "" -RawDateDir "" -DevDateDir $longBaseRoot
                Assert-TestTrue ($deepPlan[0].Status -eq "InvalidName" -and $deepPlan[0].StatusMessage.Contains("230")) "Full path >230 chars should be rejected"

                # Excel台帳初期行作成
                Update-PhotoExcelLedger -Records @(
                    @{ DateStr = $dateKey; Category = "Event"; EventName = "Test"; CostumeOrChar = "フリーレン"; Name = "山田花子"; XAccount = ""; Comment = ""; RelPath = "$dateKey\01"; FolderName = "01"; ImportFolder = (Join-Path $impDate "01"); DevFolder = (Join-Path $devDate "01"); RawFolder = (Join-Path $rawDate "01"); PersonIndex = "1" },
                    @{ DateStr = $dateKey; Category = "Event"; EventName = "Test"; CostumeOrChar = "フェルン";   Name = "佐藤太郎"; XAccount = ""; Comment = ""; RelPath = "$dateKey\01\subA"; FolderName = "subA"; ImportFolder = (Join-Path $impDate "01\subA"); DevFolder = (Join-Path $devDate "01\subA"); RawFolder = (Join-Path $rawDate "01\subA"); PersonIndex = "1" }
                ) -Config $cfg

                # 一括計画生成＆孫→子一括実行
                $plans = @(Get-SubFolderRenamePlansForDate -ImportDateDir $impDate -RawDateDir $rawDate -DevDateDir $devDate -Config $cfg -Options @{ Pattern = "NameAndCharacter"; MultiPersonMode = "FirstPerson"; KeepNumberPrefix = $false })
                Assert-TestTrue ($plans.Count -eq 3) "Expected 3 subfolder plans (date root excluded), got $($plans.Count)"
                $conflictPlan = $plans | Where-Object { $_.RelativeSubPath -ieq "02" } | Select-Object -First 1
                Assert-TestTrue ($null -ne $conflictPlan -and $conflictPlan.Status -eq "Conflict") "02 should be marked Conflict"

                $batchRes = Invoke-BatchSubFolderRenameThreeRoots -DateName $dateKey -Plans $plans -ImportDateDir $impDate -RawDateDir $rawDate -DevDateDir $devDate -Config $cfg
                Assert-TestTrue ($batchRes.Errors.Count -eq 0) "Batch rename errors: $($batchRes.Errors -join '; ')"
                Assert-TestTrue ($batchRes.RenamedItems.Count -eq 2) "Expected 2 renamed items, got $($batchRes.RenamedItems.Count)"

                foreach ($bDir in @($impDate, $devDate, $rawDate)) {
                    Assert-TestTrue (Test-Path -LiteralPath $bDir -PathType Container) "Date folder must remain intact"
                    Assert-TestTrue (Test-Path -LiteralPath (Join-Path $bDir "山田花子_フリーレン\佐藤太郎_フェルン") -PathType Container) "Grandchild+child rename missing under $bDir"
                    Assert-TestTrue (-not (Test-Path -LiteralPath (Join-Path $bDir "01") -PathType Container)) "Old 01 should not remain under $bDir"
                    Assert-TestTrue (Test-Path -LiteralPath (Join-Path $bDir "02") -PathType Container) "Conflicting 02 should remain intact under $bDir"
                }

                # Excel台帳更新確認
                $rowsAfter = @(Read-XlsxRows -XlsxPath $xlsxPath)
                $hdr = $rowsAfter[0]
                $iRel = [Array]::IndexOf($hdr, "相対パス")
                $iFn  = [Array]::IndexOf($hdr, "フォルダ名")
                $hasChild = $false
                $hasGrand = $false
                for ($r = 1; $r -lt $rowsAfter.Count; $r++) {
                    if ($rowsAfter[$r][$iRel] -eq "$dateKey\山田花子_フリーレン" -and $rowsAfter[$r][$iFn] -eq "山田花子_フリーレン") { $hasChild = $true }
                    if ($rowsAfter[$r][$iRel] -eq "$dateKey\山田花子_フリーレン\佐藤太郎_フェルン" -and $rowsAfter[$r][$iFn] -eq "佐藤太郎_フェルン") { $hasGrand = $true }
                }
                Assert-TestTrue ($hasChild -and $hasGrand) "Excel ledger rows not updated after batch rename"

                return "FolderRenameHelper test passed successfully."
            }
            default {
                throw "Unknown test module ID: $ModuleId"
            }
        }
    } finally {
        if (Test-Path -LiteralPath $sandboxDir) {
            Remove-Item -LiteralPath $sandboxDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}
