#requires -Version 5.1
# ==============================================================================
# WorkflowStep4Helper.ps1 - Step4: フォルダ別ファイル比較・統合リスト ＆ 現像済み取込ファイル選択削除 (UTF-8 BOM / CRLF)
# ==============================================================================

if (-not ([System.Management.Automation.PSTypeName]'PhotoToolsStep4TreeNative').Type) {
    try {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class PhotoToolsStep4TreeNative
{
    private const int TVIF_STATE = 0x8;
    private const int TVIS_STATEIMAGEMASK = 0xF000;
    private const int TVM_SETITEMW = 0x113F;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct TVITEM
    {
        public int mask;
        public IntPtr hItem;
        public int state;
        public int stateMask;
        public IntPtr pszText;
        public int cchTextMax;
        public int iImage;
        public int iSelectedImage;
        public int cChildren;
        public IntPtr lParam;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref TVITEM lParam);

    public static void HideCheckBox(IntPtr treeHandle, IntPtr nodeHandle)
    {
        if (treeHandle == IntPtr.Zero || nodeHandle == IntPtr.Zero) return;
        TVITEM tvi = new TVITEM();
        tvi.mask = TVIF_STATE;
        tvi.hItem = nodeHandle;
        tvi.stateMask = TVIS_STATEIMAGEMASK;
        tvi.state = 0;
        SendMessage(treeHandle, TVM_SETITEMW, IntPtr.Zero, ref tvi);
    }
}
'@ -ErrorAction SilentlyContinue | Out-Null
    } catch {}
}

function Show-WorkflowStep4Dialog {
    param(
        [Parameter(Mandatory=$true)][string]$ImportDateFolder,
        [Parameter(Mandatory=$true)][hashtable]$Config,
        [string]$DevelopedDateFolder = ""
    )
    if ([string]::IsNullOrWhiteSpace($ImportDateFolder) -or -not (Test-Path -LiteralPath $ImportDateFolder)) {
        $msg = "取り込み元フォルダが存在しないため（データ削減済み等）、重複ファイル削除をスキップしました。"
        if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
            Write-PhotoLog -Message $msg -ModuleName "WorkflowStep4" -Level "INFO" | Out-Null
        }
        return @{ DeletedCount = 0; Skipped = $true; Message = $msg }
    }

    $devRoot = if ($Config.ContainsKey("Paths") -and $Config.Paths -is [System.Collections.IDictionary] -and -not [string]::IsNullOrWhiteSpace([string]$Config.Paths["DevelopedRoot"])) {
        [string]$Config.Paths["DevelopedRoot"]
    } elseif ($Config.ContainsKey("DevelopedRoot")) {
        [string]$Config["DevelopedRoot"]
    } else {
        "G:\写真\現像後"
    }

    $dateName = [System.IO.Path]::GetFileName($ImportDateFolder)
    $devDir = if (-not [string]::IsNullOrWhiteSpace($DevelopedDateFolder) -and (Test-Path -LiteralPath $DevelopedDateFolder)) {
        $DevelopedDateFolder
    } else {
        Join-Path $devRoot $dateName
    }

    $imgExts = if (Get-Command ConvertTo-PhotoExtensionArray -ErrorAction SilentlyContinue) {
        @(ConvertTo-PhotoExtensionArray $Config.Extensions.ImageExtensions)
    } else {
        @($Config.Extensions.ImageExtensions | ForEach-Object { ([string]$_).Trim().ToUpper() })
    }

    function Get-Step4CoreImageName {
        param([string]$FileName)
        if ([string]::IsNullOrWhiteSpace($FileName)) { return "" }
        $base = [System.IO.Path]::GetFileNameWithoutExtension($FileName).Trim()
        if ($base.Length -ge 8) {
            $base = $base.Substring(0, 8)
        }
        $core = $base -replace '_\d+$', '' -replace '\s+\d+$', ''
        return $core.ToUpper()
    }

    $hasNativeHide = ($null -ne ([System.Management.Automation.PSTypeName]'PhotoToolsStep4TreeNative').Type)

    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = "Step 4: フォルダ別ファイル比較・統合リスト (現像側 vs 取込元) ＆ 現像済み取込ファイルの削除"
    $dlg.Size = New-Object System.Drawing.Size(960, 660)
    $dlg.MinimumSize = New-Object System.Drawing.Size(780, 500)
    $dlg.StartPosition = "CenterParent"
    $dlg.FormBorderStyle = "Sizable"
    $dlg.MaximizeBox = $true
    $dlg.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5)
    $dlg.BackColor = [System.Drawing.Color]::FromArgb(246, 248, 250)

    $folderBoldFont = New-Object System.Drawing.Font("Yu Gothic UI", 9.5, [System.Drawing.FontStyle]::Bold)

    # 上部パネル
    $pnlTop = New-Object System.Windows.Forms.Panel
    $pnlTop.Dock = "Top"
    $pnlTop.Height = 102
    $pnlTop.BackColor = [System.Drawing.Color]::FromArgb(246, 248, 250)
    $dlg.Controls.Add($pnlTop)

    $lblHeader = New-Object System.Windows.Forms.Label
    $lblHeader.Location = New-Object System.Drawing.Point(14, 10)
    $lblHeader.Size = New-Object System.Drawing.Size(670, 24)
    $lblHeader.Anchor = "Top, Left, Right"
    $lblHeader.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $lblHeader.ForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $pnlTop.Controls.Add($lblHeader)

    $lblImpPath = New-Object System.Windows.Forms.Label
    $lblImpPath.Text = "取込元フォルダ： $ImportDateFolder"
    $lblImpPath.Location = New-Object System.Drawing.Point(14, 41)
    $lblImpPath.Size = New-Object System.Drawing.Size(670, 20)
    $lblImpPath.Anchor = "Top, Left, Right"
    $lblImpPath.AutoEllipsis = $true
    $lblImpPath.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $pnlTop.Controls.Add($lblImpPath)

    $lblDevPath = New-Object System.Windows.Forms.Label
    $lblDevPath.Text = "現像側フォルダ： $devDir"
    $lblDevPath.Location = New-Object System.Drawing.Point(14, 69)
    $lblDevPath.Size = New-Object System.Drawing.Size(670, 20)
    $lblDevPath.Anchor = "Top, Left, Right"
    $lblDevPath.AutoEllipsis = $true
    $lblDevPath.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $pnlTop.Controls.Add($lblDevPath)

    $btnOpenImp = New-Object System.Windows.Forms.Button
    $btnOpenImp.Text = "取込元を開く"
    $btnOpenImp.Location = New-Object System.Drawing.Point(694, 36)
    $btnOpenImp.Size = New-Object System.Drawing.Size(118, 26)
    $btnOpenImp.Anchor = "Top, Right"
    $btnOpenImp.FlatStyle = "Flat"
    $btnOpenImp.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $pnlTop.Controls.Add($btnOpenImp)

    $btnOpenDev = New-Object System.Windows.Forms.Button
    $btnOpenDev.Text = "現像側を開く"
    $btnOpenDev.Location = New-Object System.Drawing.Point(694, 66)
    $btnOpenDev.Size = New-Object System.Drawing.Size(118, 26)
    $btnOpenDev.Anchor = "Top, Right"
    $btnOpenDev.FlatStyle = "Flat"
    $btnOpenDev.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $pnlTop.Controls.Add($btnOpenDev)

    $btnOpenBoth = New-Object System.Windows.Forms.Button
    $btnOpenBoth.Text = "両フォルダを開く"
    $btnOpenBoth.Location = New-Object System.Drawing.Point(818, 36)
    $btnOpenBoth.Size = New-Object System.Drawing.Size(124, 56)
    $btnOpenBoth.Anchor = "Top, Right"
    $btnOpenBoth.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $btnOpenBoth.ForeColor = [System.Drawing.Color]::White
    $btnOpenBoth.FlatStyle = "Flat"
    $btnOpenBoth.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5, [System.Drawing.FontStyle]::Bold)
    $pnlTop.Controls.Add($btnOpenBoth)

    $btnRescan = New-Object System.Windows.Forms.Button
    $btnRescan.Text = "再比較"
    $btnRescan.Location = New-Object System.Drawing.Point(818, 6)
    $btnRescan.Size = New-Object System.Drawing.Size(124, 24)
    $btnRescan.Anchor = "Top, Right"
    $btnRescan.FlatStyle = "Flat"
    $btnRescan.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $pnlTop.Controls.Add($btnRescan)

    # 下部パネル
    $pnlBottom = New-Object System.Windows.Forms.Panel
    $pnlBottom.Dock = "Bottom"
    $pnlBottom.Height = 56
    $pnlBottom.BackColor = [System.Drawing.Color]::FromArgb(246, 248, 250)
    $dlg.Controls.Add($pnlBottom)

    $btnSelectAll = New-Object System.Windows.Forms.Button
    $btnSelectAll.Text = "全選択"
    $btnSelectAll.Location = New-Object System.Drawing.Point(14, 11)
    $btnSelectAll.Size = New-Object System.Drawing.Size(96, 34)
    $pnlBottom.Controls.Add($btnSelectAll)

    $btnUnselectAll = New-Object System.Windows.Forms.Button
    $btnUnselectAll.Text = "全解除"
    $btnUnselectAll.Location = New-Object System.Drawing.Point(118, 11)
    $btnUnselectAll.Size = New-Object System.Drawing.Size(96, 34)
    $pnlBottom.Controls.Add($btnUnselectAll)

    $btnDel = New-Object System.Windows.Forms.Button
    $btnDel.Text = "チェックした重複取込ファイル (0 件) を削除"
    $btnDel.Location = New-Object System.Drawing.Point(524, 9)
    $btnDel.Size = New-Object System.Drawing.Size(308, 38)
    $btnDel.Anchor = "Top, Right"
    $btnDel.BackColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
    $btnDel.ForeColor = [System.Drawing.Color]::White
    $btnDel.FlatStyle = "Flat"
    $btnDel.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $pnlBottom.Controls.Add($btnDel)

    $btnClose = New-Object System.Windows.Forms.Button
    $btnClose.Text = "閉じる"
    $btnClose.Location = New-Object System.Drawing.Point(842, 9)
    $btnClose.Size = New-Object System.Drawing.Size(100, 38)
    $btnClose.Anchor = "Top, Right"
    $pnlBottom.Controls.Add($btnClose)

    # 中央ツリービュー
    $tree = New-Object System.Windows.Forms.TreeView
    $tree.Dock = "Fill"
    $tree.CheckBoxes = $true
    $tree.FullRowSelect = $true
    $tree.HideSelection = $false
    $tree.ShowLines = $true
    $tree.ShowPlusMinus = $true
    $tree.ShowRootLines = $true
    $tree.BackColor = [System.Drawing.Color]::White
    $dlg.Controls.Add($tree)
    $tree.BringToFront()

    $script:step4SuppressCheck = $false
    $script:step4TotalDeleted = 0
    $script:step4HasAnyFiles = $false

    $hideNodeCheckBox = {
        param($Node)
        if (-not $hasNativeHide -or $null -eq $Node) { return }
        if (-not $tree.IsHandleCreated) { $tree.CreateControl() }
        if ($Node.Handle -ne [IntPtr]::Zero) {
            [PhotoToolsStep4TreeNative]::HideCheckBox($tree.Handle, $Node.Handle)
        }
    }

    $hideNonCheckableNodes = {
        if (-not $hasNativeHide) { return }
        if (-not $tree.IsHandleCreated) { $tree.CreateControl() }
        foreach ($fNode in $tree.Nodes) {
            if ($null -eq $fNode.Tag -or -not $fNode.Tag.CanCheck) {
                & $hideNodeCheckBox $fNode
            }
            foreach ($cNode in $fNode.Nodes) {
                if ($null -eq $cNode.Tag -or -not $cNode.Tag.CanCheck) {
                    & $hideNodeCheckBox $cNode
                }
            }
        }
    }

    $collectCheckedPaths = {
        $paths = New-Object System.Collections.Generic.List[string]
        $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($fNode in $tree.Nodes) {
            foreach ($cNode in $fNode.Nodes) {
                $t = $cNode.Tag
                if ($null -ne $t -and (-not $t.IsFolder) -and $t.CanCheck -and $cNode.Checked) {
                    $p = [string]$t.ImportFullPath
                    if (-not [string]::IsNullOrWhiteSpace($p) -and $seen.Add($p)) {
                        [void]$paths.Add($p)
                    }
                }
            }
        }
        return ,$paths
    }

    $updateButtons = {
        $checkedList = & $collectCheckedPaths
        $checkedCount = $checkedList.Count
        $totalDup = 0
        foreach ($fNode in $tree.Nodes) {
            foreach ($cNode in $fNode.Nodes) {
                if ($null -ne $cNode.Tag -and (-not $cNode.Tag.IsFolder) -and $cNode.Tag.CanCheck) {
                    $totalDup++
                }
            }
        }

        $btnSelectAll.Enabled = ($totalDup -gt 0)
        $btnUnselectAll.Enabled = ($totalDup -gt 0)
        $btnDel.Text = "チェックした重複取込ファイル ($checkedCount 件) を削除"
        if ($checkedCount -gt 0) {
            $btnDel.Enabled = $true
            $btnDel.BackColor = [System.Drawing.Color]::FromArgb(185, 28, 28)
        } else {
            $btnDel.Enabled = $false
            $btnDel.BackColor = [System.Drawing.Color]::FromArgb(156, 163, 175)
        }
    }

    $refreshTree = {
        $script:step4SuppressCheck = $true
        $script:step4HasAnyFiles = $false
        $globalDevCount = 0
        $globalImpCount = 0
        $globalDupCount = 0

        $tree.BeginUpdate()
        try {
            $tree.Nodes.Clear()

            $relPaths = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
            [void]$relPaths.Add("")
            if (Test-Path -LiteralPath $ImportDateFolder -PathType Container) {
                foreach ($d in @(Get-ChildItem -LiteralPath $ImportDateFolder -Directory -Recurse -ErrorAction SilentlyContinue)) {
                    $rel = $d.FullName.Substring($ImportDateFolder.Length).TrimStart("\")
                    [void]$relPaths.Add($rel)
                }
            }
            if (-not [string]::IsNullOrWhiteSpace($devDir) -and (Test-Path -LiteralPath $devDir -PathType Container)) {
                foreach ($d in @(Get-ChildItem -LiteralPath $devDir -Directory -Recurse -ErrorAction SilentlyContinue)) {
                    $rel = $d.FullName.Substring($devDir.Length).TrimStart("\")
                    [void]$relPaths.Add($rel)
                }
            }

            $sortedRels = New-Object System.Collections.Generic.List[string]
            foreach ($r in $relPaths) { [void]$sortedRels.Add($r) }
            $sortedRels.Sort([System.StringComparer]::OrdinalIgnoreCase)

            foreach ($rel in $sortedRels) {
                $impSubDir = if ([string]::IsNullOrWhiteSpace($rel)) { $ImportDateFolder } else { Join-Path $ImportDateFolder $rel }
                $devSubDir = if ([string]::IsNullOrWhiteSpace($rel)) { $devDir } else { Join-Path $devDir $rel }

                $impFiles = New-Object System.Collections.Generic.List[object]
                if (-not [string]::IsNullOrWhiteSpace($impSubDir) -and (Test-Path -LiteralPath $impSubDir -PathType Container)) {
                    foreach ($f in @(Get-ChildItem -LiteralPath $impSubDir -File -ErrorAction SilentlyContinue | Sort-Object Name)) {
                        if ($imgExts -contains $f.Extension.ToUpper()) { [void]$impFiles.Add($f) }
                    }
                }

                $devFiles = New-Object System.Collections.Generic.List[object]
                if (-not [string]::IsNullOrWhiteSpace($devSubDir) -and (Test-Path -LiteralPath $devSubDir -PathType Container)) {
                    foreach ($f in @(Get-ChildItem -LiteralPath $devSubDir -File -ErrorAction SilentlyContinue | Sort-Object Name)) {
                        if ($imgExts -contains $f.Extension.ToUpper()) { [void]$devFiles.Add($f) }
                    }
                }

                if ($impFiles.Count -eq 0 -and $devFiles.Count -eq 0) { continue }

                $script:step4HasAnyFiles = $true
                $folderLabel = if ([string]::IsNullOrWhiteSpace($rel)) { "(日付ルート直下)" } else { $rel }

                $folderDevCount = $devFiles.Count
                $folderImpCount = $impFiles.Count
                $folderDupCount = 0

                $globalDevCount += $folderDevCount
                $globalImpCount += $folderImpCount

                $devCoreMap = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
                foreach ($df in $devFiles) {
                    $c = Get-Step4CoreImageName $df.Name
                    if (-not $devCoreMap.ContainsKey($c)) {
                        $devCoreMap[$c] = New-Object System.Collections.Generic.List[object]
                    }
                    [void]$devCoreMap[$c].Add($df)
                }

                $impCoreMap = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
                foreach ($ifile in $impFiles) {
                    $c = Get-Step4CoreImageName $ifile.Name
                    if (-not $impCoreMap.ContainsKey($c)) {
                        $impCoreMap[$c] = New-Object System.Collections.Generic.List[object]
                    }
                    [void]$impCoreMap[$c].Add($ifile)
                }

                $allCoresSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
                foreach ($k in $devCoreMap.Keys) { [void]$allCoresSet.Add($k) }
                foreach ($k in $impCoreMap.Keys) { [void]$allCoresSet.Add($k) }
                $allCores = New-Object System.Collections.Generic.List[string]
                foreach ($k in $allCoresSet) { [void]$allCores.Add($k) }
                $allCores.Sort([System.StringComparer]::OrdinalIgnoreCase)

                $folderNode = New-Object System.Windows.Forms.TreeNode("📁 フォルダ: $folderLabel")
                $folderNode.ForeColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
                $folderNode.NodeFont = $folderBoldFont

                foreach ($core in $allCores) {
                    $devList = if ($devCoreMap.ContainsKey($core)) { $devCoreMap[$core] } else { $null }
                    $impList = if ($impCoreMap.ContainsKey($core)) { $impCoreMap[$core] } else { $null }

                    $devCount = if ($null -ne $devList) { $devList.Count } else { 0 }
                    $impCount = if ($null -ne $impList) { $impList.Count } else { 0 }
                    $maxLen = [Math]::Max($devCount, $impCount)

                    for ($i = 0; $i -lt $maxLen; $i++) {
                        $df = if ($i -lt $devCount) { $devList[$i] } else { $null }
                        $ifile = if ($i -lt $impCount) { $impList[$i] } else { $null }
                        if ($null -eq $df -and $devCount -gt 0 -and $null -ne $ifile) {
                            $df = $devList[0]
                        }

                        $devText = if ($null -ne $df) { $df.Name } else { "なし" }
                        $impText = if ($null -ne $ifile) { $ifile.Name } else { "なし" }

                        $isDuplicate = ($null -ne $df) -and ($null -ne $ifile)
                        if ($isDuplicate) {
                            $folderDupCount++
                            $globalDupCount++
                            $nodeText = "現像側：$devText ➔ 取込元：$impText (重複・削除対象)"
                            $fNode = New-Object System.Windows.Forms.TreeNode("⚠️ $nodeText")
                            $fNode.ForeColor = [System.Drawing.Color]::FromArgb(180, 83, 9)
                            $fNode.Checked = $true
                            $fNode.Tag = [PSCustomObject]@{
                                IsFolder       = $false
                                CanCheck       = $true
                                ImportDir      = $impSubDir
                                DevDir         = $devSubDir
                                ImportFullPath = $ifile.FullName
                            }
                        } elseif ($null -ne $df) {
                            $nodeText = "現像側：$devText ➔ 取込元：なし (現像済み)"
                            $fNode = New-Object System.Windows.Forms.TreeNode("✓ $nodeText")
                            $fNode.ForeColor = [System.Drawing.Color]::FromArgb(4, 120, 87)
                            $fNode.Checked = $false
                            $fNode.Tag = [PSCustomObject]@{
                                IsFolder       = $false
                                CanCheck       = $false
                                ImportDir      = $impSubDir
                                DevDir         = $devSubDir
                                ImportFullPath = ""
                            }
                        } else {
                            $nodeText = "現像側：なし ➔ 取込元：$impText [取込のみ]"
                            $fNode = New-Object System.Windows.Forms.TreeNode("📦 $nodeText")
                            $fNode.ForeColor = [System.Drawing.Color]::FromArgb(3, 105, 161)
                            $fNode.Checked = $false
                            $fNode.Tag = [PSCustomObject]@{
                                IsFolder       = $false
                                CanCheck       = $false
                                ImportDir      = $impSubDir
                                DevDir         = $devSubDir
                                ImportFullPath = ""
                            }
                        }
                        [void]$folderNode.Nodes.Add($fNode)
                    }
                }

                $canCheckFolder = ($folderDupCount -gt 0)
                $folderNode.Text = "📁 フォルダ: $folderLabel (現像側: ${folderDevCount}件 / 取込元: ${folderImpCount}件 / 重複: ${folderDupCount}件)"
                $folderNode.Checked = $canCheckFolder
                $folderNode.Tag = [PSCustomObject]@{
                    IsFolder       = $true
                    CanCheck       = $canCheckFolder
                    ImportDir      = $impSubDir
                    DevDir         = $devSubDir
                    ImportFullPath = ""
                }
                [void]$tree.Nodes.Add($folderNode)
            }

            $tree.ExpandAll()
            if ($tree.Nodes.Count -gt 0) {
                $tree.Nodes[0].EnsureVisible()
            }
        } finally {
            $tree.EndUpdate()
            $script:step4SuppressCheck = $false
        }

        & $hideNonCheckableNodes
        $lblHeader.Text = "全体集計 ➔ 現像側: ${globalDevCount}件 / 取込元: ${globalImpCount}件 / 重複(削除対象): ${globalDupCount}件"
        & $updateButtons
    }

    $resolveTargetFolders = {
        $targetImp = $ImportDateFolder
        $targetDev = $devDir
        $sel = $tree.SelectedNode
        if ($null -ne $sel -and $null -ne $sel.Tag) {
            $tImp = [string]$sel.Tag.ImportDir
            $tDev = [string]$sel.Tag.DevDir
            if (-not [string]::IsNullOrWhiteSpace($tImp) -and (Test-Path -LiteralPath $tImp -PathType Container)) {
                $targetImp = $tImp
            }
            if (-not [string]::IsNullOrWhiteSpace($tDev) -and (Test-Path -LiteralPath $tDev -PathType Container)) {
                $targetDev = $tDev
            }
        }
        return [PSCustomObject]@{ ImportDir = $targetImp; DevDir = $targetDev }
    }

    $btnOpenImp.Add_Click({
        $dirs = & $resolveTargetFolders
        if (-not [string]::IsNullOrWhiteSpace($dirs.ImportDir) -and (Test-Path -LiteralPath $dirs.ImportDir -PathType Container)) {
            Start-Process explorer.exe -ArgumentList ('"' + $dirs.ImportDir + '"')
        } else {
            [System.Windows.Forms.MessageBox]::Show($dlg, "取込元フォルダが存在しません:`r`n$($dirs.ImportDir)", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        }
    })

    $btnOpenDev.Add_Click({
        $dirs = & $resolveTargetFolders
        if (-not [string]::IsNullOrWhiteSpace($dirs.DevDir)) {
            if (-not (Test-Path -LiteralPath $dirs.DevDir -PathType Container)) {
                try { New-Item -ItemType Directory -Path $dirs.DevDir -Force | Out-Null } catch {}
            }
            if (Test-Path -LiteralPath $dirs.DevDir -PathType Container) {
                Start-Process explorer.exe -ArgumentList ('"' + $dirs.DevDir + '"')
                return
            }
        }
        [System.Windows.Forms.MessageBox]::Show($dlg, "現像側フォルダが存在しません:`r`n$($dirs.DevDir)", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
    })

    $btnOpenBoth.Add_Click({
        $dirs = & $resolveTargetFolders
        $opened = 0
        $missing = New-Object System.Collections.Generic.List[string]

        if (-not [string]::IsNullOrWhiteSpace($dirs.ImportDir) -and (Test-Path -LiteralPath $dirs.ImportDir -PathType Container)) {
            Start-Process explorer.exe -ArgumentList ('"' + $dirs.ImportDir + '"')
            $opened++
        } else {
            [void]$missing.Add("取込元フォルダが見つかりません: $($dirs.ImportDir)")
        }

        if (-not [string]::IsNullOrWhiteSpace($dirs.DevDir) -and (Test-Path -LiteralPath $dirs.DevDir -PathType Container)) {
            Start-Process explorer.exe -ArgumentList ('"' + $dirs.DevDir + '"')
            $opened++
        } else {
            [void]$missing.Add("現像側フォルダが見つかりません: $($dirs.DevDir)")
        }

        if ($missing.Count -gt 0) {
            $icon = if ($opened -eq 0) { [System.Windows.Forms.MessageBoxIcon]::Warning } else { [System.Windows.Forms.MessageBoxIcon]::Information }
            [System.Windows.Forms.MessageBox]::Show($dlg, ($missing -join "`r`n"), "フォルダ確認", [System.Windows.Forms.MessageBoxButtons]::OK, $icon) | Out-Null
        }
    })

    $btnRescan.Add_Click({
        & $refreshTree
    })

    $tree.Add_BeforeCheck({
        param($s, $e)
        if ($script:step4SuppressCheck) { return }
        if ($null -eq $e.Node -or $null -eq $e.Node.Tag -or (-not $e.Node.Tag.CanCheck)) {
            $e.Cancel = $true
            & $hideNodeCheckBox $e.Node
        }
    })

    $tree.Add_AfterCheck({
        param($s, $e)
        if ($script:step4SuppressCheck) { return }
        if ($null -eq $e.Node -or $null -eq $e.Node.Tag -or (-not $e.Node.Tag.CanCheck)) { return }

        $script:step4SuppressCheck = $true
        try {
            if ($e.Node.Tag.IsFolder) {
                foreach ($child in $e.Node.Nodes) {
                    if ($null -ne $child.Tag -and $child.Tag.CanCheck) {
                        $child.Checked = $e.Node.Checked
                    } else {
                        $child.Checked = $false
                        & $hideNodeCheckBox $child
                    }
                }
            } elseif ($null -ne $e.Node.Parent -and $null -ne $e.Node.Parent.Tag -and $e.Node.Parent.Tag.CanCheck) {
                $anyChecked = $false
                foreach ($sib in $e.Node.Parent.Nodes) {
                    if ($null -ne $sib.Tag -and $sib.Tag.CanCheck -and $sib.Checked) {
                        $anyChecked = $true
                        break
                    }
                }
                $e.Node.Parent.Checked = $anyChecked
            }
        } finally {
            $script:step4SuppressCheck = $false
        }
        & $updateButtons
    })

    $tree.Add_AfterExpand({
        & $hideNonCheckableNodes
    })

    $setAllDupChecked = {
        param([bool]$IsChecked)
        $script:step4SuppressCheck = $true
        $tree.BeginUpdate()
        try {
            foreach ($fNode in $tree.Nodes) {
                if ($null -ne $fNode.Tag -and $fNode.Tag.CanCheck) {
                    $fNode.Checked = $IsChecked
                }
                foreach ($cNode in $fNode.Nodes) {
                    if ($null -ne $cNode.Tag -and $cNode.Tag.CanCheck) {
                        $cNode.Checked = $IsChecked
                    }
                }
            }
        } finally {
            $tree.EndUpdate()
            $script:step4SuppressCheck = $false
        }
        & $hideNonCheckableNodes
        & $updateButtons
    }

    $btnSelectAll.Add_Click({ & $setAllDupChecked $true })
    $btnUnselectAll.Add_Click({ & $setAllDupChecked $false })

    $btnDel.Add_Click({
        $targets = & $collectCheckedPaths
        if ($targets.Count -eq 0) {
            [System.Windows.Forms.MessageBox]::Show($dlg, "削除する重複項目にチェックを入れてください。", "確認", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
            return
        }

        $ans = [System.Windows.Forms.MessageBox]::Show($dlg, "チェックした現像済みの重複取込ファイル $($targets.Count) 件を削除しますか？`r`n（取込元側ファイルのみが削除されます。読み取り専用属性も解除して削除します）", "削除確認", [System.Windows.Forms.MessageBoxButtons]::YesNo, [System.Windows.Forms.MessageBoxIcon]::Warning)
        if ($ans -ne [System.Windows.Forms.DialogResult]::Yes) { return }

        $batchDeleted = 0
        $batchFailed = 0
        $batchErrors = New-Object System.Collections.Generic.List[string]

        foreach ($path in $targets) {
            if ([string]::IsNullOrWhiteSpace($path) -or -not (Test-Path -LiteralPath $path -PathType Leaf)) { continue }
            try {
                $attrs = [System.IO.File]::GetAttributes($path)
                if (($attrs -band ([System.IO.FileAttributes]::ReadOnly -bor [System.IO.FileAttributes]::Hidden -bor [System.IO.FileAttributes]::System)) -ne 0) {
                    [System.IO.File]::SetAttributes($path, [System.IO.FileAttributes]::Normal)
                }
                [System.IO.File]::Delete($path)
                $batchDeleted++
                $script:step4TotalDeleted++
            } catch {
                $batchFailed++
                if ($batchErrors.Count -lt 10) {
                    [void]$batchErrors.Add("$([System.IO.Path]::GetFileName($path)) : $($_.Exception.Message)")
                }
            }
        }

        if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
            Write-PhotoLog -Message "Step4実行: 重複取込ファイル削除(成功:${batchDeleted}件 / 失敗:${batchFailed}件) [$ImportDateFolder]" -ModuleName "WorkflowStep4" -Level $(if ($batchFailed -gt 0) { "WARN" } else { "INFO" }) | Out-Null
        }

        & $refreshTree

        if ($batchFailed -gt 0) {
            $errMsg = "$batchDeleted 件の重複ファイルを削除しましたが、$batchFailed 件の削除に失敗しました。`r`n`r`n" + ($batchErrors -join "`r`n")
            [System.Windows.Forms.MessageBox]::Show($dlg, $errMsg, "削除完了（一部失敗）", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
        } else {
            [System.Windows.Forms.MessageBox]::Show($dlg, "$batchDeleted 件の現像済み重複取込ファイルを削除しました。", "完了", [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Information) | Out-Null
        }
    })

    $btnClose.Add_Click({ $dlg.Close() })

    & $refreshTree

    if (-not $script:step4HasAnyFiles) {
        $msg = "比較対象の画像ファイルが取り込み元および現像後フォルダに見つかりませんでした。"
        if (Get-Command Write-PhotoLog -ErrorAction SilentlyContinue) {
            Write-PhotoLog -Message "$msg [$ImportDateFolder]" -ModuleName "WorkflowStep4" -Level "INFO" | Out-Null
        }
        $dlg.Dispose()
        $folderBoldFont.Dispose()
        return @{ DeletedCount = 0; Skipped = $true; Message = $msg }
    }

    $dlg.Add_Shown({
        & $hideNonCheckableNodes
    })

    [void]$dlg.ShowDialog()
    $dlg.Dispose()
    $folderBoldFont.Dispose()

    return @{ DeletedCount = $script:step4TotalDeleted; Skipped = $false; Message = "重複取込ファイル削除($($script:step4TotalDeleted)件)" }
}
