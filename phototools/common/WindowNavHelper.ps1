#requires -Version 5.1
# ==============================================================================
# WindowNavHelper.ps1 - PS版 Master / DailyWorkflow / PhotoInfoEditor 間の
# ウィンドウ台帳・二重起動防止・前面復帰・軽量コマンド連携ヘルパー (UTF-8 BOM / CRLF)
# ==============================================================================

if (-not ("PhotoToolsNavWin32" -as [type])) {
    $win32Src = @"
using System;
using System.Runtime.InteropServices;

public static class PhotoToolsNavWin32
{
    public const int SW_RESTORE = 9;

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool BringWindowToTop(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern bool AllowSetForegroundWindow(int dwProcessId);
}
"@
    Add-Type -TypeDefinition $win32Src -ErrorAction SilentlyContinue
}

function Get-PhotoToolsNavDir {
    param([string]$RootDir = "D:\PhotoTools")
    $base = if ([string]::IsNullOrWhiteSpace($RootDir)) { "D:\PhotoTools" } else { $RootDir.TrimEnd('\') }
    $navDir = Join-Path (Join-Path $base "data") "window_nav"
    if (-not (Test-Path -LiteralPath $navDir)) {
        try { New-Item -ItemType Directory -Path $navDir -Force | Out-Null } catch {}
    }
    return $navDir
}

function Get-PhotoToolsNormalizedDateKey {
    param([string]$InputText)
    if ([string]::IsNullOrWhiteSpace($InputText)) { return "" }
    $s = $InputText.Trim().Trim('"').TrimEnd('\', '/')
    if ($s -match '(?<!\d)(\d{4})[-._/年](\d{1,2})[-._/月](\d{1,2})(?!\d)') {
        return ("{0:0000}-{1:00}-{2:00}" -f [int]$Matches[1], [int]$Matches[2], [int]$Matches[3])
    }
    if ($s -match '(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)') {
        $y = [int]$Matches[1]; $m = [int]$Matches[2]; $d = [int]$Matches[3]
        if ($y -ge 1990 -and $y -le 2100 -and $m -ge 1 -and $m -le 12 -and $d -ge 1 -and $d -le 31) {
            return ("{0:0000}-{1:00}-{2:00}" -f $y, $m, $d)
        }
    }
    $leaf = [System.IO.Path]::GetFileName($s)
    if (-not [string]::IsNullOrWhiteSpace($leaf) -and $leaf -ne $s) {
        return (Get-PhotoToolsNormalizedDateKey -InputText $leaf)
    }
    return $s
}

function Test-PhotoToolsNavEntryAlive {
    param($Entry)
    if ($null -eq $Entry) { return $false }
    try {
        $pidVal = if ($null -ne $Entry.PSObject.Properties["Pid"]) { [int]$Entry.Pid } else { 0 }
        $hwndVal = if ($null -ne $Entry.PSObject.Properties["Hwnd"]) { [long]$Entry.Hwnd } else { 0L }
        if ($pidVal -le 0 -or $hwndVal -eq 0L) { return $false }
        $proc = [System.Diagnostics.Process]::GetProcessById($pidVal)
        if ($null -eq $proc -or $proc.HasExited) { return $false }
        return [PhotoToolsNavWin32]::IsWindow([IntPtr]::new($hwndVal))
    } catch {
        return $false
    }
}

function Get-PhotoToolsNavEntries {
    param([string]$RootDir = "D:\PhotoTools")
    $filePath = Join-Path (Get-PhotoToolsNavDir -RootDir $RootDir) "ps_instances.json"
    if (-not (Test-Path -LiteralPath $filePath)) { return @() }
    try {
        $raw = ([System.IO.File]::ReadAllText($filePath, [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
        if ([string]::IsNullOrWhiteSpace($raw)) { return @() }
        $parsed = $raw | ConvertFrom-Json
        if ($null -eq $parsed) { return @() }
        return @($parsed)
    } catch {
        return @()
    }
}

function Save-PhotoToolsNavEntries {
    param(
        [string]$RootDir = "D:\PhotoTools",
        [object[]]$Entries = @()
    )
    try {
        $filePath = Join-Path (Get-PhotoToolsNavDir -RootDir $RootDir) "ps_instances.json"
        $arr = @($Entries | Where-Object { $null -ne $_ })
        $json = if ($arr.Count -eq 0) {
            "[]"
        } elseif ($arr.Count -eq 1) {
            "[" + ($arr[0] | ConvertTo-Json -Depth 4) + "]"
        } else {
            $arr | ConvertTo-Json -Depth 4
        }
        $utf8Bom = New-Object System.Text.UTF8Encoding($true)
        [System.IO.File]::WriteAllText($filePath, $json, $utf8Bom)
    } catch {}
}

function Invoke-PhotoToolsWindowForeground {
    param(
        [long]$Hwnd,
        [int]$TargetPid = 0
    )
    if ($Hwnd -eq 0L) { return }
    try {
        $ptr = [IntPtr]::new($Hwnd)
        if ($TargetPid -gt 0) {
            [void][PhotoToolsNavWin32]::AllowSetForegroundWindow($TargetPid)
        }
        if ([PhotoToolsNavWin32]::IsIconic($ptr)) {
            [void][PhotoToolsNavWin32]::ShowWindow($ptr, [PhotoToolsNavWin32]::SW_RESTORE)
        }
        [void][PhotoToolsNavWin32]::BringWindowToTop($ptr)
        [void][PhotoToolsNavWin32]::SetForegroundWindow($ptr)
    } catch {}
}

function Register-PhotoToolsWindow {
    param(
        [string]$RootDir = "D:\PhotoTools",
        [Parameter(Mandatory = $true)][string]$Key,
        [Parameter(Mandatory = $true)][System.Windows.Forms.Form]$Form,
        [string]$TargetPath = ""
    )
    if ([string]::IsNullOrWhiteSpace($Key) -or $null -eq $Form -or $Form.IsDisposed) { return }
    try {
        $hwndVal = $Form.Handle.ToInt64()
        if ($hwndVal -eq 0L) { return }
        $existing = @(Get-PhotoToolsNavEntries -RootDir $RootDir | Where-Object {
            (Test-PhotoToolsNavEntryAlive -Entry $_) -and ([string]$_.Key -ine $Key)
        })
        $entry = [PSCustomObject]@{
            Key        = $Key
            Pid        = [int]$PID
            Hwnd       = $hwndVal
            TargetPath = $TargetPath
            UpdatedAt  = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
        }
        Save-PhotoToolsNavEntries -RootDir $RootDir -Entries (@($existing) + @($entry))
    } catch {}
}

function Unregister-PhotoToolsWindow {
    param(
        [string]$RootDir = "D:\PhotoTools",
        [Parameter(Mandatory = $true)][string]$Key
    )
    if ([string]::IsNullOrWhiteSpace($Key)) { return }
    try {
        $kept = @(Get-PhotoToolsNavEntries -RootDir $RootDir | Where-Object {
            if (-not (Test-PhotoToolsNavEntryAlive -Entry $_)) { return $false }
            if (([string]$_.Key -ieq $Key) -and ([int]$_.Pid -eq [int]$PID)) { return $false }
            return $true
        })
        Save-PhotoToolsNavEntries -RootDir $RootDir -Entries $kept
    } catch {}
}

function Try-ActivatePhotoToolsWindow {
    param(
        [string]$RootDir = "D:\PhotoTools",
        [Parameter(Mandatory = $true)][string]$Key,
        [hashtable]$Command = $null
    )
    if ([string]::IsNullOrWhiteSpace($Key)) { return $false }
    try {
        $all = @(Get-PhotoToolsNavEntries -RootDir $RootDir)
        $alive = New-Object System.Collections.ArrayList
        $matched = $null
        foreach ($ent in $all) {
            if (Test-PhotoToolsNavEntryAlive -Entry $ent) {
                [void]$alive.Add($ent)
                if (([int]$ent.Pid -ne [int]$PID) -and ([string]$ent.Key -ieq $Key)) {
                    $matched = $ent
                }
            }
        }
        if ($alive.Count -ne $all.Count) {
            Save-PhotoToolsNavEntries -RootDir $RootDir -Entries @($alive.ToArray())
        }
        if ($null -eq $matched) { return $false }

        if ($null -ne $Command) {
            $cmdFile = Join-Path (Get-PhotoToolsNavDir -RootDir $RootDir) ("ps_cmd_{0}.json" -f [int]$matched.Pid)
            $json = ($Command | ConvertTo-Json -Depth 4)
            $utf8Bom = New-Object System.Text.UTF8Encoding($true)
            [System.IO.File]::WriteAllText($cmdFile, $json, $utf8Bom)
        }

        Invoke-PhotoToolsWindowForeground -Hwnd ([long]$matched.Hwnd) -TargetPid ([int]$matched.Pid)
        return $true
    } catch {
        return $false
    }
}

function Send-PhotoToolsWindowCommand {
    param(
        [string]$RootDir = "D:\PhotoTools",
        [Parameter(Mandatory = $true)][string]$Key,
        [Parameter(Mandatory = $true)][hashtable]$Command
    )
    if ([string]::IsNullOrWhiteSpace($Key)) { return $false }
    try {
        $all = @(Get-PhotoToolsNavEntries -RootDir $RootDir)
        foreach ($ent in $all) {
            if (([int]$ent.Pid -ne [int]$PID) -and ([string]$ent.Key -ieq $Key) -and (Test-PhotoToolsNavEntryAlive -Entry $ent)) {
                $cmdFile = Join-Path (Get-PhotoToolsNavDir -RootDir $RootDir) ("ps_cmd_{0}.json" -f [int]$ent.Pid)
                $json = ($Command | ConvertTo-Json -Depth 4)
                $utf8Bom = New-Object System.Text.UTF8Encoding($true)
                [System.IO.File]::WriteAllText($cmdFile, $json, $utf8Bom)
                return $true
            }
        }
    } catch {}
    return $false
}

function Read-PhotoToolsWindowCommand {
    param([string]$RootDir = "D:\PhotoTools")
    $cmdFile = Join-Path (Get-PhotoToolsNavDir -RootDir $RootDir) ("ps_cmd_{0}.json" -f [int]$PID)
    if (-not (Test-Path -LiteralPath $cmdFile)) { return $null }
    try {
        $raw = ([System.IO.File]::ReadAllText($cmdFile, [System.Text.Encoding]::UTF8)).TrimStart([char]0xFEFF)
        Remove-Item -LiteralPath $cmdFile -Force -ErrorAction SilentlyContinue
        if ([string]::IsNullOrWhiteSpace($raw)) { return $null }
        return ($raw | ConvertFrom-Json)
    } catch {
        try { Remove-Item -LiteralPath $cmdFile -Force -ErrorAction SilentlyContinue } catch {}
        return $null
    }
}

function Set-PhotoToolsWindowIcon {
    param(
        [Parameter(Mandatory = $true)][System.Windows.Forms.Form]$Form,
        [string]$RootDir = "D:\PhotoTools",
        [string]$IconFileName = "phototools.ico"
    )
    if ($null -eq $Form -or $Form.IsDisposed) { return }
    try {
        $base = if ([string]::IsNullOrWhiteSpace($RootDir)) { "D:\PhotoTools" } else { $RootDir.TrimEnd('\') }
        $iconPath = Join-Path (Join-Path $base "icons") $IconFileName
        if (-not (Test-Path -LiteralPath $iconPath)) { return }
        $Form.Icon = New-Object System.Drawing.Icon($iconPath)
    } catch {}
}

