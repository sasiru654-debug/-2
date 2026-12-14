#requires -Version 5.1
# ==============================================================================
# MegaHelper.ps1 - MEGA共有リンク取得・非同期プロセス実行＆リアルタイム処理ログポップアップ (UTF-8 BOM / CRLF)
# ==============================================================================

function Get-MegaCfgString {
    param(
        [hashtable]$Config = @{},
        [string[]]$Keys = @(),
        [string]$DefaultVal = ""
    )
    if ($null -eq $Config) { return $DefaultVal }
    foreach ($k in $Keys) {
        if ($Config.ContainsKey($k)) {
            $v = [string]$Config[$k]
            if (-not [string]::IsNullOrWhiteSpace($v)) { return $v.Trim() }
        }
        foreach ($sec in @("Mega", "Paths")) {
            if ($Config.ContainsKey($sec) -and ($Config[$sec] -is [System.Collections.IDictionary]) -and $Config[$sec].ContainsKey($k)) {
                $v2 = [string]$Config[$sec][$k]
                if (-not [string]::IsNullOrWhiteSpace($v2)) { return $v2.Trim() }
            }
        }
    }
    return $DefaultVal
}

function Write-MegaDiagLog {
    param([string]$Message, [hashtable]$Config = @{}, [string]$Level = "INFO")
    if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
        Write-PhotoLog -Message $Message -ModuleName "MegaHelper" -Level $Level | Out-Null
    }
    $lp = Get-MegaCfgString -Config $Config -Keys @("MegaLogPath") -DefaultVal ""
    if (-not [string]::IsNullOrWhiteSpace($lp)) {
        try {
            $dir = Split-Path -Parent $lp
            if (-not [string]::IsNullOrWhiteSpace($dir) -and -not (Test-Path -LiteralPath $dir)) {
                New-Item -ItemType Directory -Path $dir -Force | Out-Null
            }
            $ts = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
            $enc = New-Object System.Text.UTF8Encoding($false)
            [System.IO.File]::AppendAllText($lp, "[$ts] [$Level] $Message`r`n", $enc)
        } catch {}
    }
}

function Resolve-MegaRemoteTargetCandidates {
    param(
        [Parameter(Mandatory = $true)][string]$FolderPath,
        [hashtable]$Config = @{}
    )
    $normFolder = $FolderPath.Trim().TrimEnd('\')
    $remoteRootRaw = Get-MegaCfgString -Config $Config -Keys @("MegaRemoteRoot") -DefaultVal "/写真1/現像後"
    $remoteRoot = ($remoteRootRaw -replace '\\', '/').Trim().TrimEnd('/')
    if (-not [string]::IsNullOrWhiteSpace($remoteRoot) -and -not $remoteRoot.StartsWith('/')) {
        $remoteRoot = "/" + $remoteRoot
    }

    $syncRoot = (Get-MegaCfgString -Config $Config -Keys @("MegaSyncRootPath") -DefaultVal "").TrimEnd('\')
    $devRoot  = (Get-MegaCfgString -Config $Config -Keys @("DevRoot", "DevelopedRoot", "DevRootDir") -DefaultVal "").TrimEnd('\')

    $list = New-Object System.Collections.Generic.List[string]
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)

    $tryAddFromBase = {
        param([string]$BaseRoot)
        if ([string]::IsNullOrWhiteSpace($BaseRoot) -or [string]::IsNullOrWhiteSpace($remoteRoot)) { return }
        if ($normFolder -ieq $BaseRoot) {
            if ($seen.Add($remoteRoot)) { [void]$list.Add($remoteRoot) }
            return
        }
        $prefix = $BaseRoot + '\'
        if ($normFolder.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
            $rel = $normFolder.Substring($prefix.Length).TrimStart('\') -replace '\\', '/'
            $cand = if ([string]::IsNullOrWhiteSpace($rel)) { $remoteRoot } else { $remoteRoot + "/" + $rel }
            if ($seen.Add($cand)) { [void]$list.Add($cand) }
        }
    }

    # リモートパス候補（MEGAクラウド上のパス）を最優先で生成
    & $tryAddFromBase $syncRoot
    & $tryAddFromBase $devRoot

    # リモートパスが1件も解決できなかった場合のみローカルパスをフォールバック候補として追加
    if ($list.Count -eq 0 -and -not [string]::IsNullOrWhiteSpace($normFolder)) {
        if ($seen.Add($normFolder)) { [void]$list.Add($normFolder) }
    }

    return @($list.ToArray())
}

function Extract-MegaShareUrl {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return "" }
    if ($Text -match '(https?://mega\.nz/[^\s\r\n"''<>)\]\},;]+)') {
        return ([string]$Matches[1]).TrimEnd(')', ']', '}', '>', '"', "'", ',', ';', '.')
    }
    return ""
}

function Start-MegaExportProcess {
    param(
        [Parameter(Mandatory = $true)][string]$MegaCmdPath,
        [Parameter(Mandatory = $true)][string]$TargetArg,
        [bool]$AddFlag = $true
    )
    $safeCmd = $MegaCmdPath.Trim()
    $safeTgt = $TargetArg.Replace('"', '')
    $ext = [System.IO.Path]::GetExtension($safeCmd)

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    if ($ext -ieq ".bat" -or $ext -ieq ".cmd") {
        $psi.FileName = if (-not [string]::IsNullOrWhiteSpace($env:ComSpec)) { $env:ComSpec } else { "cmd.exe" }
        $innerCmd = if ($AddFlag) {
            '"{0}" -a "{1}"' -f $safeCmd, $safeTgt
        } else {
            '"{0}" "{1}"' -f $safeCmd, $safeTgt
        }
        $psi.Arguments = '/d /s /c "' + $innerCmd + '"'
    } else {
        $psi.FileName = $safeCmd
        $psi.Arguments = if ($AddFlag) { '-a "{0}"' -f $safeTgt } else { '"{0}"' -f $safeTgt }
    }

    $utf8Safe = New-Object System.Text.UTF8Encoding($false, $false)
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.RedirectStandardInput = $true
    $psi.StandardOutputEncoding = $utf8Safe
    $psi.StandardErrorEncoding = $utf8Safe

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    [void]$proc.Start()
    try { $proc.StandardInput.Close() } catch {}

    return @{
        Process  = $proc
        OutTask  = $proc.StandardOutput.ReadLineAsync()
        ErrTask  = $proc.StandardError.ReadLineAsync()
        OutLines = (New-Object System.Collections.ArrayList)
        ErrLines = (New-Object System.Collections.ArrayList)
        Started  = (Get-Date)
        ExitedAt = $null
    }
}

function Stop-MegaProcessSafe {
    param($ProcObj)
    if ($null -eq $ProcObj) { return }
    try {
        if (-not $ProcObj.HasExited) {
            $ProcObj.Kill()
        }
    } catch {}
    try { $ProcObj.Dispose() } catch {}
}

function Get-MegaFolderLinkAsync {
    param(
        [Parameter(Position = 0)][string]$FolderPath,
        [Parameter(Position = 1)][hashtable]$Config = @{}
    )
    Write-MegaDiagLog -Message "MEGA共有リンク非同期取得開始: $FolderPath" -Config $Config
    if ([string]::IsNullOrWhiteSpace($FolderPath) -or -not (Test-Path -LiteralPath $FolderPath)) {
        $errMsg = "対象フォルダが存在しません: $FolderPath"
        Write-MegaDiagLog -Message $errMsg -Config $Config -Level "ERROR"
        return @{ Success = $false; Url = ""; Message = $errMsg }
    }

    $resObj = [ordered]@{
        Success = $false
        Url     = ""
        Message = ""
    }

    # MEGAcmd 実行ファイル解決
    $megaCmd = Get-MegaCfgString -Config $Config -Keys @("MegaCmdPath") -DefaultVal ""
    if ([string]::IsNullOrWhiteSpace($megaCmd)) {
        $megaCmd = Join-Path $env:LOCALAPPDATA "MEGAcmd\mega-export.bat"
    }
    if (-not (Test-Path -LiteralPath $megaCmd)) {
        $cmdFound = Get-Command "mega-export" -ErrorAction SilentlyContinue
        if ($cmdFound) { $megaCmd = $cmdFound.Source }
    }

    $targets = @(Resolve-MegaRemoteTargetCandidates -FolderPath $FolderPath -Config $Config)

    # リアルタイム進捗＆処理ログポップアップ
    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = "MEGA共有リンク取得・診断 (非同期・リアルタイムログ)"
    $dlg.Size = New-Object System.Drawing.Size(600, 410)
    $dlg.StartPosition = "CenterScreen"
    $dlg.FormBorderStyle = "FixedDialog"
    $dlg.MaximizeBox = $false
    $dlg.MinimizeBox = $false
    $dlg.TopMost = $true
    $dlg.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5)
    $dlg.BackColor = [System.Drawing.Color]::FromArgb(248, 250, 252)

    $lblInfo = New-Object System.Windows.Forms.Label
    $lblInfo.Text = "MEGAサーバーとの非同期通信を準備しています..."
    $lblInfo.Location = New-Object System.Drawing.Point(18, 14)
    $lblInfo.Size = New-Object System.Drawing.Size(550, 38)
    $lblInfo.AutoEllipsis = $true
    $dlg.Controls.Add($lblInfo)

    $progressBar = New-Object System.Windows.Forms.ProgressBar
    $progressBar.Location = New-Object System.Drawing.Point(18, 56)
    $progressBar.Size = New-Object System.Drawing.Size(550, 20)
    $progressBar.Style = [System.Windows.Forms.ProgressBarStyle]::Marquee
    $progressBar.MarqueeAnimationSpeed = 25
    $dlg.Controls.Add($progressBar)

    $lblLogHeader = New-Object System.Windows.Forms.Label
    $lblLogHeader.Text = "実行処理ログ (UTF-8):"
    $lblLogHeader.Location = New-Object System.Drawing.Point(18, 84)
    $lblLogHeader.AutoSize = $true
    $lblLogHeader.ForeColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $dlg.Controls.Add($lblLogHeader)

    $txtLiveLog = New-Object System.Windows.Forms.TextBox
    $txtLiveLog.Location = New-Object System.Drawing.Point(18, 106)
    $txtLiveLog.Size = New-Object System.Drawing.Size(550, 208)
    $txtLiveLog.Multiline = $true
    $txtLiveLog.ReadOnly = $true
    $txtLiveLog.ScrollBars = "Vertical"
    $txtLiveLog.WordWrap = $true
    $txtLiveLog.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $txtLiveLog.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
    $txtLiveLog.Font = New-Object System.Drawing.Font("Consolas", 9)
    $dlg.Controls.Add($txtLiveLog)

    $btnCancel = New-Object System.Windows.Forms.Button
    $btnCancel.Text = "キャンセル"
    $btnCancel.Location = New-Object System.Drawing.Point(468, 324)
    $btnCancel.Size = New-Object System.Drawing.Size(100, 32)
    $dlg.Controls.Add($btnCancel)

    $appendUiLog = {
        param([string]$Text, [string]$Level = "INFO")
        $line = "[{0}] {1}" -f (Get-Date).ToString("HH:mm:ss"), $Text
        $txtLiveLog.AppendText($line + "`r`n")
        $txtLiveLog.SelectionStart = $txtLiveLog.TextLength
        $txtLiveLog.ScrollToCaret()
        Write-MegaDiagLog -Message $Text -Config $Config -Level $Level
    }

    $state = @{
        Cancelled     = $false
        Finished      = $false
        TargetIdx     = 0
        Phase         = "Init" # Init | ExportAdd | ExportQuery | Done
        CurrentProc   = $null
        LastOutput    = ""
        CommandLabel  = ""
        TimeoutSec    = 60
    }

    $closeDelayTimer = New-Object System.Windows.Forms.Timer
    $closeDelayTimer.Interval = 550
    $closeDelayTimer.Add_Tick({
        $closeDelayTimer.Stop()
        $dlg.DialogResult = [System.Windows.Forms.DialogResult]::OK
        $dlg.Close()
    })

    $finishWithResult = {
        param([bool]$Ok, [string]$UrlVal, [string]$MsgVal)
        if ($state.Finished) { return }
        $state.Finished = $true
        $state.Phase = "Done"
        if ($null -ne $state.CurrentProc) {
            Stop-MegaProcessSafe -ProcObj $state.CurrentProc.Process
            $state.CurrentProc = $null
        }
        $resObj.Success = $Ok
        $resObj.Url     = $UrlVal
        $resObj.Message = $MsgVal
        $progressBar.Style = [System.Windows.Forms.ProgressBarStyle]::Continuous
        if ($Ok) {
            $progressBar.Value = 100
            $lblInfo.Text = "完了: MEGA共有リンクを取得しました。`r`n$UrlVal"
            $btnCancel.Text = "完了"
            $closeDelayTimer.Start()
        } else {
            $progressBar.Value = 0
            $lblInfo.Text = "MEGA共有リンクを取得できませんでした。下の実行処理ログを確認してください。"
            $btnCancel.Text = "閉じる"
        }
    }

    $launchCurrentStep = {
        if ($state.TargetIdx -ge $targets.Count) {
            $failMsg = if (-not [string]::IsNullOrWhiteSpace($state.LastOutput)) {
                "MEGAリンクを取得できませんでした: $($state.LastOutput)"
            } else {
                "MEGAリンクを取得できませんでした（同期未完了・パス不一致または未ログインの可能性があります）。"
            }
            & $appendUiLog "[失敗] $failMsg" "ERROR"
            & $finishWithResult $false "" $failMsg
            return
        }

        $tgt = [string]$targets[$state.TargetIdx]
        $num = $state.TargetIdx + 1
        $tot = $targets.Count
        $isAdd = ($state.Phase -eq "ExportAdd")

        if ($isAdd) {
            $state.CommandLabel = "mega-export -a `"$tgt`""
            & $appendUiLog "[$num/$tot] 共有リンク発行を実行中: $($state.CommandLabel)"
        } else {
            $state.CommandLabel = "mega-export `"$tgt`""
            & $appendUiLog "[$num/$tot] 既存共有リンクを照会中: $($state.CommandLabel)"
        }
        $lblInfo.Text = "処理中 (0秒経過): $($state.CommandLabel)`r`n対象: $FolderPath"

        try {
            $state.CurrentProc = Start-MegaExportProcess -MegaCmdPath $megaCmd -TargetArg $tgt -AddFlag $isAdd
        } catch {
            $em = "MEGAcmd の起動に失敗しました: $($_.Exception.Message)"
            & $appendUiLog "[エラー] $em" "ERROR"
            & $finishWithResult $false "" $em
        }
    }

    $btnCancel.Add_Click({
        if ($state.Finished) {
            $closeDelayTimer.Stop()
            $dlg.DialogResult = if ($resObj.Success) { [System.Windows.Forms.DialogResult]::OK } else { [System.Windows.Forms.DialogResult]::Cancel }
            $dlg.Close()
        } else {
            $state.Cancelled = $true
            $dlg.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
            $dlg.Close()
        }
    })

    $dlg.Add_FormClosing({
        param($sender, $e)
        if (-not $state.Finished -and -not $state.Cancelled) {
            $ans = [System.Windows.Forms.MessageBox]::Show(
                $dlg,
                "MEGAサーバーとの通信処理を実行中です。`n処理を強制終了して閉じますか？",
                "処理中クローズ確認",
                [System.Windows.Forms.MessageBoxButtons]::YesNo,
                [System.Windows.Forms.MessageBoxIcon]::Warning
            )
            if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) {
                $e.Cancel = $true
                return
            }
            $state.Cancelled = $true
        }
    })

    $timer = New-Object System.Windows.Forms.Timer
    $timer.Interval = 100
    $timer.Add_Tick({
        if ($state.Finished) {
            $timer.Stop()
            return
        }

        if ($state.Cancelled) {
            $timer.Stop()
            if ($null -ne $state.CurrentProc) {
                Stop-MegaProcessSafe -ProcObj $state.CurrentProc.Process
                $state.CurrentProc = $null
            }
            $state.Finished = $true
            $resObj.Message = "ユーザーによってキャンセルされました。"
            if ($dlg.Visible) {
                $dlg.DialogResult = [System.Windows.Forms.DialogResult]::Cancel
                $dlg.Close()
            }
            return
        }

        # 初回起動シーケンス
        if ($state.Phase -eq "Init") {
            & $appendUiLog "MEGA共有リンク取得を開始しました。"
            & $appendUiLog "対象ローカルフォルダ: $FolderPath"
            & $appendUiLog "MEGAcmd (mega-export) 実行ファイルを確認中..."

            if (-not (Test-Path -LiteralPath $megaCmd)) {
                $timer.Stop()
                $msg = "MEGAcmd (mega-export) が見つかりません。settings.ini の MegaCmdPath を確認してください。 (探索パス: $megaCmd)"
                & $appendUiLog "[エラー] $msg" "ERROR"
                & $finishWithResult $false "" $msg
                return
            }
            & $appendUiLog "MEGAcmd 検出OK: $megaCmd"

            foreach ($tCand in $targets) {
                if ($tCand.StartsWith('/')) {
                    & $appendUiLog "MEGAリモートパス候補 (優先): $tCand"
                } else {
                    & $appendUiLog "ローカルパス候補 (フォールバック): $tCand"
                    & $appendUiLog "  ※ DevelopedRoot / MegaSyncRootPath と一致しなかったため、settings.ini の MegaRemoteRoot 設定を確認してください。"
                }
            }

            $state.TargetIdx = 0
            $state.Phase = "ExportAdd"
            & $launchCurrentStep
            return
        }

        $ctx = $state.CurrentProc
        if ($null -eq $ctx) { return }

        # 標準出力・標準エラーを非同期ライン単位でリアルタイム回収（UTF-8）
        while ($null -ne $ctx.OutTask -and $ctx.OutTask.IsCompleted) {
            $ln = $null
            if (-not $ctx.OutTask.IsFaulted -and -not $ctx.OutTask.IsCanceled) {
                try { $ln = $ctx.OutTask.Result } catch { $ln = $null }
            }
            if ($null -eq $ln) {
                $ctx.OutTask = $null
                break
            }
            [void]$ctx.OutLines.Add($ln)
            if (-not [string]::IsNullOrWhiteSpace($ln)) {
                & $appendUiLog ("  -> " + $ln.Trim())
            }
            try { $ctx.OutTask = $ctx.Process.StandardOutput.ReadLineAsync() } catch { $ctx.OutTask = $null; break }
        }

        while ($null -ne $ctx.ErrTask -and $ctx.ErrTask.IsCompleted) {
            $eln = $null
            if (-not $ctx.ErrTask.IsFaulted -and -not $ctx.ErrTask.IsCanceled) {
                try { $eln = $ctx.ErrTask.Result } catch { $eln = $null }
            }
            if ($null -eq $eln) {
                $ctx.ErrTask = $null
                break
            }
            [void]$ctx.ErrLines.Add($eln)
            if (-not [string]::IsNullOrWhiteSpace($eln)) {
                & $appendUiLog ("  -> " + $eln.Trim())
            }
            try { $ctx.ErrTask = $ctx.Process.StandardError.ReadLineAsync() } catch { $ctx.ErrTask = $null; break }
        }

        $elapsedSec = [int][Math]::Floor(((Get-Date) - $ctx.Started).TotalSeconds)
        $lblInfo.Text = "処理中 (${elapsedSec}秒経過): $($state.CommandLabel)`r`n対象: $FolderPath"

        # タイムアウト監視
        if (-not $ctx.Process.HasExited -and $elapsedSec -ge $state.TimeoutSec) {
            Stop-MegaProcessSafe -ProcObj $ctx.Process
            $state.CurrentProc = $null
            $toMsg = "MEGAcmd の応答がタイムアウトしました (${elapsedSec}秒): $($state.CommandLabel)"
            $state.LastOutput = $toMsg
            & $appendUiLog "[タイムアウト] $toMsg" "ERROR"
            $state.TargetIdx++
            $state.Phase = "ExportAdd"
            & $launchCurrentStep
            return
        }

        # プロセス終了判定（MEGAcmdServer へのハンドル継承によるハング防止のため終了後450msで確定）
        if ($ctx.Process.HasExited) {
            if ($null -eq $ctx.ExitedAt) {
                $ctx.ExitedAt = Get-Date
            }
            $msSinceExit = ((Get-Date) - $ctx.ExitedAt).TotalMilliseconds
            $pipesDone = ($null -eq $ctx.OutTask -and $null -eq $ctx.ErrTask)
            if (-not $pipesDone -and $msSinceExit -lt 450) {
                return
            }

            $allLines = New-Object System.Collections.ArrayList
            foreach ($x in $ctx.OutLines) { [void]$allLines.Add([string]$x) }
            foreach ($x in $ctx.ErrLines) { [void]$allLines.Add([string]$x) }
            $combined = (($allLines.ToArray()) -join "`r`n").Trim()

            Stop-MegaProcessSafe -ProcObj $ctx.Process
            $state.CurrentProc = $null

            if ([string]::IsNullOrWhiteSpace($combined)) {
                & $appendUiLog "  -> 応答なし (空出力)"
            } else {
                $state.LastOutput = $combined
            }

            $foundUrl = Extract-MegaShareUrl -Text $combined
            if (-not [string]::IsNullOrWhiteSpace($foundUrl)) {
                $timer.Stop()
                & $appendUiLog "[成功] MEGA共有リンクを取得しました: $foundUrl"
                & $finishWithResult $true $foundUrl "MEGAリンク取得成功"
                return
            }

            # 未ログインエラーは即座に分かりやすく案内して終了
            if ($combined -match 'Not logged in|Please login') {
                $timer.Stop()
                $loginMsg = "MEGAcmd にログインされていません。MEGAcmdShell 等でログインしてから再度お試しください。"
                & $appendUiLog "[エラー] $loginMsg" "ERROR"
                & $finishWithResult $false "" $loginMsg
                return
            }

            $curTgt = [string]$targets[$state.TargetIdx]
            # Nodes not found の場合は同一パスへの無駄な照会をスキップ
            if ($combined -match 'Nodes not found|Couldn''t find') {
                & $appendUiLog "  ※ MEGAクラウド上に該当フォルダが見つかりませんでした: $curTgt"
                & $appendUiLog "  ※ MEGAへの同期が完了しているか、および settings.ini の MegaRemoteRoot 設定を確認してください。"
                $state.TargetIdx++
                $state.Phase = "ExportAdd"
                & $launchCurrentStep
                return
            }

            # -a で URL が出なかった場合のみ既存共有リンク照会を実行
            if ($state.Phase -eq "ExportAdd") {
                $state.Phase = "ExportQuery"
                & $launchCurrentStep
                return
            } else {
                $state.TargetIdx++
                $state.Phase = "ExportAdd"
                & $launchCurrentStep
                return
            }
        }
    })

    $dlg.Add_Shown({
        $dlg.Activate()
        $timer.Start()
    })

    try {
        [void]$dlg.ShowDialog()
    } finally {
        $timer.Stop()
        $timer.Dispose()
        $closeDelayTimer.Stop()
        $closeDelayTimer.Dispose()
        if ($null -ne $state.CurrentProc) {
            Stop-MegaProcessSafe -ProcObj $state.CurrentProc.Process
            $state.CurrentProc = $null
        }
        $dlg.Dispose()
    }

    if ($resObj.Success) {
        Write-MegaDiagLog -Message "MEGAリンク取得成功: $($resObj.Url)" -Config $Config
    } else {
        Write-MegaDiagLog -Message $resObj.Message -Config $Config -Level "ERROR"
    }
    return $resObj
}

function Get-MegaFolderLink {
    param(
        [Parameter(Position = 0)][string]$FolderPath,
        [Parameter(Position = 1)][hashtable]$Config = @{}
    )
    return Get-MegaFolderLinkAsync -FolderPath $FolderPath -Config $Config
}

function Get-MegaShareLink {
    param(
        [string]$FolderPath,
        [hashtable]$Config = @{}
    )
    $res = Get-MegaFolderLinkAsync -FolderPath $FolderPath -Config $Config
    if ($res.Success) { return $res.Url }
    throw $res.Message
}
