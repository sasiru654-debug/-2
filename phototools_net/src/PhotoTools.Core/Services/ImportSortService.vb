Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ImportSortService.vb
'   取込直後の JPEG/RAW ペアを連写グループ・時系列で解析し、被写体別サブフォルダへの安全な仕分け移動と Undo 復元を担うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 取込後ファイル仕分け支援のコアサービス（全階層スキャン・JPG+RAWペア集約・仮想フォルダ管理・一括移動・Undo復元）
    ''' </summary>
    Public NotInheritable Class ImportSortService

        Private Shared ReadOnly SidecarExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".xmp", ".ctg", ".aae", ".thm", ".dop", ".on1", ".cos"
        }

        Private Shared ReadOnly BucketPalette As Color() = New Color() {
            Color.FromArgb(37, 99, 235),   ' 1: Blue
            Color.FromArgb(5, 150, 105),   ' 2: Emerald
            Color.FromArgb(217, 119, 6),   ' 3: Amber
            Color.FromArgb(124, 58, 237),  ' 4: Violet
            Color.FromArgb(219, 39, 119),  ' 5: Pink
            Color.FromArgb(8, 145, 178),   ' 6: Cyan
            Color.FromArgb(101, 163, 13),  ' 7: Lime
            Color.FromArgb(220, 38, 38),   ' 8: Red
            Color.FromArgb(79, 70, 229)    ' 9: Indigo
        }

        Private Shared ReadOnly JsonOptions As New JsonSerializerOptions() With {
            .WriteIndented = True
        }

        ''' <summary>
        ''' 静的ユーティリティクラス ImportSortService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Rel・パスについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeRelPath(relPath As String) As String
            If String.IsNullOrWhiteSpace(relPath) Then Return ""
            Dim trimmed As String = relPath.Trim()
            If String.Equals(trimmed, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then
                Return ImportSortShot.TrashRelPath
            End If
            Dim cleaned As String = trimmed.Replace("/"c, "\"c)
            While cleaned.Contains("\\")
                cleaned = cleaned.Replace("\\", "\")
            End While
            Return cleaned.Trim("\"c)
        End Function

        ''' <summary>
        ''' 親・Rel・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetParentRelPath(relPath As String) As String
            Dim norm As String = NormalizeRelPath(relPath)
            If String.IsNullOrWhiteSpace(norm) Then Return ""
            Dim idx As Integer = norm.LastIndexOf("\"c)
            If idx <= 0 Then Return ""
            Return norm.Substring(0, idx)
        End Function

        ''' <summary>
        ''' 末端・名称について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetLeafName(relPath As String) As String
            Dim norm As String = NormalizeRelPath(relPath)
            If String.IsNullOrWhiteSpace(norm) Then Return ""
            Dim idx As Integer = norm.LastIndexOf("\"c)
            If idx < 0 Then Return norm
            Return norm.Substring(idx + 1)
        End Function

        ''' <summary>
        ''' Combine・Rel・パスに関する処理を実行する。
        ''' </summary>
        Public Shared Function CombineRelPath(parentRel As String, childName As String) As String
            Dim p As String = NormalizeRelPath(parentRel)
            Dim c As String = NormalizeRelPath(childName)
            If String.IsNullOrWhiteSpace(p) Then Return c
            If String.IsNullOrWhiteSpace(c) Then Return p
            Return p & "\" & c
        End Function

        ''' <summary>
        ''' 元に戻す（Undo）履歴・履歴・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetUndoHistoryPath(cfg As AppConfig) As String
            Dim dataDir As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.DataDir), cfg.DataDir, Path.Combine(ConfigService.GetPersistentAppDataDir(), "data"))
            Return Path.Combine(dataDir, "sort_undo_history.json")
        End Function

        ''' <summary>
        ''' パス・Under・ルートが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsPathUnderRoot(fullPath As String, rootPath As String) As Boolean
            If String.IsNullOrWhiteSpace(fullPath) OrElse String.IsNullOrWhiteSpace(rootPath) Then Return False
            Dim normRoot As String = rootPath.Trim().TrimEnd("\"c, "/"c)
            Dim normFile As String = fullPath.Trim()
            If String.Equals(normFile, normRoot, StringComparison.OrdinalIgnoreCase) Then Return True
            Return normFile.StartsWith(normRoot & "\", StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' Paired・RAW・ルートについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolvePairedRawRoot(normImportRoot As String, explicitRawRoot As String, cfg As AppConfig) As String
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If cfg IsNot Nothing AndAlso Not cfg.EnableRawWorkflow Then Return ""
            Dim cand As String = ConfigService.NormalizeDirPath(explicitRawRoot)
            If String.IsNullOrWhiteSpace(cand) AndAlso Not String.IsNullOrWhiteSpace(normImportRoot) Then
                Try
                    Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(normImportRoot, If(cfg, New AppConfig()))
                    If pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(pair.RawFolder) Then
                        cand = ConfigService.NormalizeDirPath(pair.RawFolder)
                    End If
                Catch
                End Try
            End If
            If String.IsNullOrWhiteSpace(cand) Then Return ""
            If String.Equals(cand, normImportRoot, StringComparison.OrdinalIgnoreCase) Then Return ""
            If Not Directory.Exists(cand) Then Return ""
            Return cand
        End Function

        ''' <summary>
        ''' 取込元日付フォルダ（および連動RAW日付フォルダ）とその全サブフォルダをスキャンし、
        ''' 末尾 _1 等の揺れを含む同名JPG+RAWを1ショット単位に集約する（JPG+RAW両方ある場合はJPEGのみ表示）。
        ''' </summary>
        Public Shared Function ScanWorkspace(rootFolder As String,
                                             cfg As AppConfig,
                                             Optional rawRootFolder As String = "") As ImportSortWorkspace
            Dim ws As New ImportSortWorkspace()
            Dim normRoot As String = ConfigService.NormalizeDirPath(rootFolder)
            Dim effCfg As AppConfig = If(cfg, New AppConfig())
            Dim normRawRoot As String = ResolvePairedRawRoot(normRoot, rawRootFolder, effCfg)

            ws.RootFolder = normRoot
            ws.RawRootFolder = normRawRoot
            ws.RootDisplayName = If(Not String.IsNullOrWhiteSpace(normRoot), Path.GetFileName(normRoot), "")
            If String.IsNullOrWhiteSpace(ws.RootDisplayName) Then ws.RootDisplayName = normRoot

            Dim hasImportRoot As Boolean = Not String.IsNullOrWhiteSpace(normRoot) AndAlso Directory.Exists(normRoot)
            Dim hasRawRoot As Boolean = ws.HasRawRoot
            If Not hasImportRoot AndAlso Not hasRawRoot Then
                Return ws
            End If

            ' ルートノードを追加
            ws.Folders.Add(New ImportSortFolderNode() With {
                .RelPath = "",
                .Name = ws.RootDisplayName,
                .ExistsOnDisk = hasImportRoot OrElse hasRawRoot,
                .ShortcutIndex = 0,
                .AccentColorArgb = Color.FromArgb(71, 85, 105).ToArgb()
            })

            ' 取込元・RAWの両ルートから全ディレクトリを再帰収集（隠し・システム除外）
            Dim relDirSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            relDirSet.Add("")
            If hasImportRoot Then
                CollectRelativeDirectories(normRoot, relDirSet)
            End If
            If hasRawRoot Then
                CollectRelativeDirectories(normRawRoot, relDirSet)
            End If

            Dim allRelDirs As List(Of String) = relDirSet.ToList()
            allRelDirs.Sort(AddressOf NaturalCompareStrings)

            For Each rel In allRelDirs
                If String.IsNullOrWhiteSpace(rel) Then Continue For
                ws.Folders.Add(New ImportSortFolderNode() With {
                    .RelPath = rel,
                    .Name = GetLeafName(rel),
                    .ExistsOnDisk = True
                })
            Next

            ' 各ディレクトリ内のファイルをコア名（CanonNameNormalizer）でJPG+RAWペア集約
            For Each relDir In allRelDirs
                ScanDirectoryShots(normRoot, normRawRoot, relDir, effCfg, ws.Shots)
            Next

            ' 取込元(JPG)とRAWフォルダで別階層に置かれている同一コア名RAWをJPGショットへ統合し、
            ' JPGとRAWの重複表示を防ぐ（両方ある場合はJPEG側のみ表示して連動移動・削除する）
            MergeCrossFolderRawIntoImageShots(ws.Shots)

            ' 削除予定（ごみ箱）専用ノードを追加
            ws.Folders.Add(New ImportSortFolderNode() With {
                .RelPath = ImportSortShot.TrashRelPath,
                .Name = "削除予定（ごみ箱へ）",
                .ExistsOnDisk = False,
                .ShortcutIndex = 0,
                .AccentColorArgb = Color.FromArgb(220, 38, 38).ToArgb()
            })

            RefreshFolderShortcutsAndColors(ws)
            Return ws
        End Function

        ''' <summary>
        ''' 相対・Directoriesについて対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectRelativeDirectories(baseRoot As String, targetSet As HashSet(Of String))
            If String.IsNullOrWhiteSpace(baseRoot) OrElse Not Directory.Exists(baseRoot) Then Return
            Dim dirQueue As New Queue(Of String)()
            dirQueue.Enqueue(baseRoot)

            While dirQueue.Count > 0
                Dim curDir As String = dirQueue.Dequeue()
                Dim subDirs As New List(Of String)()
                Try
                    For Each subDir In Directory.EnumerateDirectories(curDir)
                        Try
                            Dim di As New DirectoryInfo(subDir)
                            If (di.Attributes And FileAttributes.Hidden) = FileAttributes.Hidden Then Continue For
                            If (di.Attributes And FileAttributes.System) = FileAttributes.System Then Continue For
                            subDirs.Add(subDir)
                        Catch
                        End Try
                    Next
                Catch
                End Try

                subDirs.Sort(AddressOf NaturalComparePaths)
                For Each subDir In subDirs
                    Dim rel As String = NormalizeRelPath(subDir.Substring(baseRoot.Length))
                    If Not String.IsNullOrWhiteSpace(rel) Then
                        targetSet.Add(rel)
                    End If
                    dirQueue.Enqueue(subDir)
                Next
            End While
        End Sub

        ''' <summary>
        ''' ショット・コア・キーについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetShotCoreKey(fileNameOrPath As String) As String
            Dim core As String = CanonNameNormalizer.GetCoreImageName(fileNameOrPath)
            If Not String.IsNullOrWhiteSpace(core) Then Return core
            Dim stem As String = Path.GetFileNameWithoutExtension(If(fileNameOrPath, "")).Trim()
            Return stem.ToUpperInvariant()
        End Function

        ''' <summary>
        ''' ディレクトリ・ショット群についてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Private Shared Sub ScanDirectoryShots(importRoot As String,
                                              rawRoot As String,
                                              relDir As String,
                                              cfg As AppConfig,
                                              targetList As List(Of ImportSortShot))
            Dim dirsToScan As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(importRoot) Then
                Dim impDir As String = If(String.IsNullOrWhiteSpace(relDir), importRoot, Path.Combine(importRoot, relDir))
                If Directory.Exists(impDir) Then dirsToScan.Add(impDir)
            End If
            If Not String.IsNullOrWhiteSpace(rawRoot) AndAlso Not String.Equals(rawRoot, importRoot, StringComparison.OrdinalIgnoreCase) Then
                Dim rDir As String = If(String.IsNullOrWhiteSpace(relDir), rawRoot, Path.Combine(rawRoot, relDir))
                If Directory.Exists(rDir) Then dirsToScan.Add(rDir)
            End If
            If dirsToScan.Count = 0 Then Return

            Dim mediaGroups As New Dictionary(Of String, List(Of String))(StringComparer.OrdinalIgnoreCase)
            Dim sidecarFiles As New List(Of String)()
            Dim fileSizeMap As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
            Dim fileTimeMap As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)

            For Each fullDir In dirsToScan
                Dim dirInfo As DirectoryInfo
                Try
                    dirInfo = New DirectoryInfo(fullDir)
                    If Not dirInfo.Exists Then Continue For
                Catch
                    Continue For
                End Try

                Try
                    For Each fi In dirInfo.EnumerateFiles()
                        Dim fn As String = fi.Name
                        If String.IsNullOrWhiteSpace(fn) Then Continue For
                        Dim ext As String = fi.Extension
                        If String.IsNullOrWhiteSpace(ext) Then Continue For

                        Dim fp As String = fi.FullName
                        Dim isTargetMedia As Boolean = cfg.IsImageExtension(ext) OrElse (cfg.EnableRawWorkflow AndAlso cfg.IsRawExtension(ext))
                        If isTargetMedia Then
                            Dim coreKey As String = GetShotCoreKey(fn)
                            If String.IsNullOrWhiteSpace(coreKey) Then Continue For
                            Dim grp As List(Of String) = Nothing
                            If Not mediaGroups.TryGetValue(coreKey, grp) Then
                                grp = New List(Of String)()
                                mediaGroups(coreKey) = grp
                            End If
                            grp.Add(fp)
                            Try
                                fileSizeMap(fp) = fi.Length
                                fileTimeMap(fp) = fi.LastWriteTime
                            Catch
                            End Try
                        ElseIf SidecarExtensions.Contains(ext) Then
                            sidecarFiles.Add(fp)
                            Try
                                fileSizeMap(fp) = fi.Length
                                fileTimeMap(fp) = fi.LastWriteTime
                            Catch
                            End Try
                        End If
                    Next
                Catch
                    Continue For
                End Try
            Next

            ' 同名サイドカーファイルを該当ショットへ自動紐付け（例: IMG_0001.xmp / IMG_0001_1.xmp / IMG_0001.CR3.xmp）
            For Each sc In sidecarFiles
                Dim scBase As String = Path.GetFileNameWithoutExtension(sc)
                Dim grp As List(Of String) = Nothing
                Dim key1 As String = GetShotCoreKey(sc)
                If Not String.IsNullOrWhiteSpace(key1) AndAlso mediaGroups.TryGetValue(key1, grp) Then
                    grp.Add(sc)
                Else
                    Dim doubleBase As String = Path.GetFileNameWithoutExtension(scBase)
                    Dim key2 As String = GetShotCoreKey(doubleBase)
                    If Not String.IsNullOrWhiteSpace(key2) AndAlso mediaGroups.TryGetValue(key2, grp) Then
                        grp.Add(sc)
                    End If
                End If
            Next

            Dim coreKeys As List(Of String) = mediaGroups.Keys.ToList()
            coreKeys.Sort(AddressOf NaturalCompareStrings)

            For Each coreKey In coreKeys
                Dim files As List(Of String) = mediaGroups(coreKey)
                Dim bestPreview As String = ""
                Dim fallbackPreview As String = ""
                Dim hasImg As Boolean = False
                Dim hasRaw As Boolean = False
                Dim rawExtLabel As String = ""
                Dim displayBaseName As String = ""
                Dim totalBytes As Long = 0
                Dim minTime As DateTime = DateTime.MaxValue
                Dim pairedSizes As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)

                For Each fp In files
                    Dim ext As String = Path.GetExtension(fp)
                    Dim stem As String = Path.GetFileNameWithoutExtension(fp)
                    Dim isImg As Boolean = cfg.IsImageExtension(ext)
                    Dim isRaw As Boolean = cfg.IsRawExtension(ext)

                    If String.Equals(stem, coreKey, StringComparison.OrdinalIgnoreCase) AndAlso String.IsNullOrWhiteSpace(displayBaseName) Then
                        displayBaseName = stem
                    End If

                    If isImg Then
                        hasImg = True
                        If IsBetterPreviewCandidate(fp, bestPreview) Then
                            bestPreview = fp
                        End If
                    ElseIf isRaw Then
                        hasRaw = True
                        If String.IsNullOrWhiteSpace(rawExtLabel) Then
                            rawExtLabel = ext.TrimStart("."c).ToUpperInvariant()
                        End If
                        If String.IsNullOrWhiteSpace(fallbackPreview) Then
                            fallbackPreview = fp
                        End If
                    End If

                    Dim fLen As Long = 0
                    If fileSizeMap.TryGetValue(fp, fLen) Then
                        totalBytes += fLen
                        pairedSizes(fp) = fLen
                    End If
                    Dim wt As DateTime
                    If fileTimeMap.TryGetValue(fp, wt) Then
                        If wt < minTime Then minTime = wt
                    End If
                Next

                If minTime = DateTime.MaxValue Then minTime = DateTime.MinValue
                If String.IsNullOrWhiteSpace(displayBaseName) Then
                    displayBaseName = coreKey
                End If

                targetList.Add(New ImportSortShot() With {
                    .ShotId = (relDir & "|" & coreKey).ToUpperInvariant(),
                    .CoreKey = coreKey,
                    .BaseName = displayBaseName,
                    .OriginalFolderRel = relDir,
                    .CurrentFolderRel = relDir,
                    .PreviewImagePath = If(Not String.IsNullOrWhiteSpace(bestPreview), bestPreview, fallbackPreview),
                    .PairedFilePaths = files,
                    .PairedFileSizes = pairedSizes,
                    .HasImage = hasImg,
                    .HasRaw = hasRaw,
                    .RawExtensionLabel = rawExtLabel,
                    .TotalBytes = totalBytes,
                    .CaptureTime = minTime
                })
            Next
        End Sub

        ''' <summary>
        ''' Better・プレビュー・候補が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsBetterPreviewCandidate(candidatePath As String, currentBest As String) As Boolean
            If String.IsNullOrWhiteSpace(candidatePath) Then Return False
            If String.IsNullOrWhiteSpace(currentBest) Then Return True

            Dim candExt As String = Path.GetExtension(candidatePath)
            Dim curExt As String = Path.GetExtension(currentBest)
            Dim candIsJpg As Boolean = String.Equals(candExt, ".jpg", StringComparison.OrdinalIgnoreCase) OrElse
                                       String.Equals(candExt, ".jpeg", StringComparison.OrdinalIgnoreCase)
            Dim curIsJpg As Boolean = String.Equals(curExt, ".jpg", StringComparison.OrdinalIgnoreCase) OrElse
                                      String.Equals(curExt, ".jpeg", StringComparison.OrdinalIgnoreCase)
            If candIsJpg AndAlso Not curIsJpg Then Return True
            If Not candIsJpg AndAlso curIsJpg Then Return False

            ' JPG同士（例: IMG_2650.JPG vs IMG_2650_1.JPG）は短いベース名（元ファイル）を優先表示
            Dim candStem As String = Path.GetFileNameWithoutExtension(candidatePath)
            Dim curStem As String = Path.GetFileNameWithoutExtension(currentBest)
            If candStem.Length <> curStem.Length Then
                Return candStem.Length < curStem.Length
            End If
            Return NaturalCompareStrings(candStem, curStem) < 0
        End Function

        ''' <summary>
        ''' Cross・フォルダ・RAW・Into・画像について複数データを統合・マージする。
        ''' </summary>
        Private Shared Sub MergeCrossFolderRawIntoImageShots(shots As List(Of ImportSortShot))
            If shots Is Nothing OrElse shots.Count <= 1 Then Return

            Dim imageShotsByCore As New Dictionary(Of String, List(Of ImportSortShot))(StringComparer.OrdinalIgnoreCase)
            For Each s In shots
                If s Is Nothing OrElse Not s.HasImage OrElse String.IsNullOrWhiteSpace(s.CoreKey) Then Continue For
                Dim list As List(Of ImportSortShot) = Nothing
                If Not imageShotsByCore.TryGetValue(s.CoreKey, list) Then
                    list = New List(Of ImportSortShot)()
                    imageShotsByCore(s.CoreKey) = list
                End If
                list.Add(s)
            Next

            If imageShotsByCore.Count = 0 Then Return

            Dim toRemove As New HashSet(Of ImportSortShot)()
            For Each rawOnlyShot In shots
                If rawOnlyShot Is Nothing OrElse rawOnlyShot.HasImage OrElse Not rawOnlyShot.HasRaw Then Continue For
                If String.IsNullOrWhiteSpace(rawOnlyShot.CoreKey) Then Continue For

                Dim matchedImages As List(Of ImportSortShot) = Nothing
                If Not imageShotsByCore.TryGetValue(rawOnlyShot.CoreKey, matchedImages) OrElse matchedImages.Count <> 1 Then
                    Continue For
                End If

                Dim targetImgShot As ImportSortShot = matchedImages(0)
                Dim existingSet As New HashSet(Of String)(targetImgShot.PairedFilePaths, StringComparer.OrdinalIgnoreCase)
                For Each fp In rawOnlyShot.PairedFilePaths
                    If existingSet.Add(fp) Then
                        targetImgShot.PairedFilePaths.Add(fp)
                        Dim sz As Long = 0
                        If rawOnlyShot.PairedFileSizes IsNot Nothing AndAlso rawOnlyShot.PairedFileSizes.TryGetValue(fp, sz) Then
                            targetImgShot.PairedFileSizes(fp) = sz
                        End If
                    End If
                Next
                targetImgShot.HasRaw = True
                If String.IsNullOrWhiteSpace(targetImgShot.RawExtensionLabel) Then
                    targetImgShot.RawExtensionLabel = rawOnlyShot.RawExtensionLabel
                End If
                targetImgShot.TotalBytes += rawOnlyShot.TotalBytes
                If rawOnlyShot.CaptureTime > DateTime.MinValue AndAlso
                   (targetImgShot.CaptureTime = DateTime.MinValue OrElse rawOnlyShot.CaptureTime < targetImgShot.CaptureTime) Then
                    targetImgShot.CaptureTime = rawOnlyShot.CaptureTime
                End If
                toRemove.Add(rawOnlyShot)
            Next

            If toRemove.Count > 0 Then
                shots.RemoveAll(Function(s) toRemove.Contains(s))
            End If
        End Sub

        ''' <summary>
        ''' フォルダ一覧を自然順で整列し、直下フォルダ上位9件にショートカット番号 (1〜9) と識別色を割り当てる。
        ''' </summary>
        Public Shared Sub RefreshFolderShortcutsAndColors(ws As ImportSortWorkspace)
            If ws Is Nothing OrElse ws.Folders Is Nothing Then Return

            Dim rootNode As ImportSortFolderNode = ws.Folders.FirstOrDefault(Function(f) f.IsRoot)
            Dim trashNode As ImportSortFolderNode = ws.Folders.FirstOrDefault(Function(f) f.IsTrash)
            Dim nonRoots As List(Of ImportSortFolderNode) = ws.Folders.Where(Function(f) Not f.IsRoot AndAlso Not f.IsTrash).ToList()
            nonRoots.Sort(Function(a, b) NaturalCompareStrings(a.RelPath, b.RelPath))

            ws.Folders.Clear()
            If rootNode IsNot Nothing Then
                rootNode.ShortcutIndex = 0
                rootNode.AccentColorArgb = Color.FromArgb(71, 85, 105).ToArgb()
                ws.Folders.Add(rootNode)
            End If

            Dim shortcutNo As Integer = 1
            Dim colorIdx As Integer = 0
            For Each f In nonRoots
                Dim isTopLevel As Boolean = (Not f.RelPath.Contains("\"))
                If isTopLevel AndAlso shortcutNo <= 9 Then
                    f.ShortcutIndex = shortcutNo
                    f.AccentColorArgb = BucketPalette((shortcutNo - 1) Mod BucketPalette.Length).ToArgb()
                    shortcutNo += 1
                Else
                    f.ShortcutIndex = 0
                    f.AccentColorArgb = BucketPalette(colorIdx Mod BucketPalette.Length).ToArgb()
                End If
                colorIdx += 1
                ws.Folders.Add(f)
            Next

            If trashNode Is Nothing Then
                trashNode = New ImportSortFolderNode() With {
                    .RelPath = ImportSortShot.TrashRelPath,
                    .Name = "削除予定（ごみ箱へ）",
                    .ExistsOnDisk = False
                }
            End If
            trashNode.ShortcutIndex = 0
            trashNode.AccentColorArgb = Color.FromArgb(220, 38, 38).ToArgb()
            ws.Folders.Add(trashNode)
        End Sub

        ''' <summary>
        ''' フォルダ・ツリーノードが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindFolderNode(ws As ImportSortWorkspace, relPath As String) As ImportSortFolderNode
            If ws Is Nothing Then Return Nothing
            Dim norm As String = NormalizeRelPath(relPath)
            Return ws.Folders.FirstOrDefault(Function(f) String.Equals(f.RelPath, norm, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' フォルダ・ショートカットが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindFolderByShortcut(ws As ImportSortWorkspace, shortcutNo As Integer) As ImportSortFolderNode
            If ws Is Nothing OrElse shortcutNo < 1 OrElse shortcutNo > 9 Then Return Nothing
            Return ws.Folders.FirstOrDefault(Function(f) f.ShortcutIndex = shortcutNo)
        End Function

        ''' <summary>
        ''' 指定親フォルダ配下で次に採番すべき2桁連番名 (01, 02, ...) を返す。
        ''' </summary>
        Public Shared Function SuggestNextSequentialName(ws As ImportSortWorkspace, parentRel As String) As String
            Dim normParent As String = NormalizeRelPath(parentRel)
            Dim maxNum As Integer = 0
            If ws IsNot Nothing Then
                For Each f In ws.Folders
                    If f.IsRoot Then Continue For
                    If String.Equals(GetParentRelPath(f.RelPath), normParent, StringComparison.OrdinalIgnoreCase) Then
                        Dim parsed As Integer = 0
                        If Integer.TryParse(f.Name, parsed) AndAlso parsed > maxNum Then
                            maxNum = parsed
                        End If
                    End If
                Next
            End If
            Return (maxNum + 1).ToString("00")
        End Function

        ''' <summary>
        ''' 仮想フォルダ（親階層を含む）をワークスペースへ追加する。
        ''' </summary>
        Public Shared Function EnsureVirtualFolderPath(ws As ImportSortWorkspace, relPath As String) As ImportSortFolderNode
            If ws Is Nothing Then Return Nothing
            Dim norm As String = NormalizeRelPath(relPath)
            Dim existing As ImportSortFolderNode = FindFolderNode(ws, norm)
            If existing IsNot Nothing Then Return existing
            If String.Equals(norm, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then Return Nothing

            Dim parts As String() = norm.Split("\"c)
            Dim curRel As String = ""
            Dim lastNode As ImportSortFolderNode = Nothing
            For Each part In parts
                If String.IsNullOrWhiteSpace(part) Then Continue For
                curRel = CombineRelPath(curRel, part)
                Dim found As ImportSortFolderNode = FindFolderNode(ws, curRel)
                If found Is Nothing Then
                    Dim diskPath As String = Path.Combine(ws.RootFolder, curRel)
                    Dim existsInRaw As Boolean = ws.HasRawRoot AndAlso Directory.Exists(Path.Combine(ws.RawRootFolder, curRel))
                    found = New ImportSortFolderNode() With {
                        .RelPath = curRel,
                        .Name = part,
                        .ExistsOnDisk = Directory.Exists(diskPath) OrElse existsInRaw
                    }
                    ws.Folders.Add(found)
                End If
                lastNode = found
            Next

            RefreshFolderShortcutsAndColors(ws)
            Return lastNode
        End Function

        ''' <summary>
        ''' フォルダ名を変更する（仮想フォルダはメモリ上で更新、既存ディスクフォルダは実フォルダも安全にリネーム同期）。
        ''' </summary>
        Public Shared Function RenameFolder(ws As ImportSortWorkspace, oldRel As String, newLeafName As String, ByRef errorMessage As String) As String
            errorMessage = ""
            If ws Is Nothing Then
                errorMessage = "ワークスペースが初期化されていません。"
                Return ""
            End If

            Dim normOld As String = NormalizeRelPath(oldRel)
            If String.IsNullOrWhiteSpace(normOld) OrElse String.Equals(normOld, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then
                errorMessage = "このノード名は変更できません。"
                Return ""
            End If

            Dim cleanNew As String = If(newLeafName, "").Trim()
            If String.IsNullOrWhiteSpace(cleanNew) Then
                errorMessage = "フォルダ名を入力してください。"
                Return ""
            End If
            If cleanNew.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse cleanNew.Contains("\") OrElse cleanNew.Contains("/") Then
                errorMessage = "フォルダ名に使用できない文字が含まれています。"
                Return ""
            End If

            Dim targetNode As ImportSortFolderNode = FindFolderNode(ws, normOld)
            If targetNode Is Nothing Then
                errorMessage = "対象フォルダが見つかりません。"
                Return ""
            End If

            Dim parentRel As String = GetParentRelPath(normOld)
            Dim newRel As String = CombineRelPath(parentRel, cleanNew)
            If String.Equals(normOld, newRel, StringComparison.OrdinalIgnoreCase) Then
                Return normOld
            End If

            If FindFolderNode(ws, newRel) IsNot Nothing Then
                errorMessage = String.Format("同名のフォルダ「{0}」が既に存在します。", cleanNew)
                Return ""
            End If

            Dim oldFull As String = Path.Combine(ws.RootFolder, normOld)
            Dim newFull As String = Path.Combine(ws.RootFolder, newRel)
            Dim oldRawFull As String = If(ws.HasRawRoot, Path.Combine(ws.RawRootFolder, normOld), "")
            Dim newRawFull As String = If(ws.HasRawRoot, Path.Combine(ws.RawRootFolder, newRel), "")

            Dim shouldMoveImp As Boolean = targetNode.ExistsOnDisk AndAlso Directory.Exists(oldFull)
            Dim shouldMoveRaw As Boolean = targetNode.ExistsOnDisk AndAlso ws.HasRawRoot AndAlso Not String.IsNullOrWhiteSpace(oldRawFull) AndAlso Directory.Exists(oldRawFull)

            If shouldMoveImp AndAlso Directory.Exists(newFull) Then
                errorMessage = String.Format("ディスク上に同名フォルダ「{0}」が既に存在します。", cleanNew)
                Return ""
            End If
            If shouldMoveRaw AndAlso Directory.Exists(newRawFull) Then
                errorMessage = String.Format("RAWフォルダ上に同名フォルダ「{0}」が既に存在します。", cleanNew)
                Return ""
            End If

            Dim movedImp As Boolean = False
            If shouldMoveImp Then
                Try
                    Directory.Move(oldFull, newFull)
                    movedImp = True
                Catch ex As Exception
                    errorMessage = "フォルダ名の変更に失敗しました: " & ex.Message
                    Return ""
                End Try
            End If
            If shouldMoveRaw Then
                Try
                    Directory.Move(oldRawFull, newRawFull)
                Catch ex As Exception
                    If movedImp Then
                        Try
                            Directory.Move(newFull, oldFull)
                        Catch
                        End Try
                    End If
                    errorMessage = "RAWフォルダ名の変更に失敗しました: " & ex.Message
                    Return ""
                End Try
            End If

            Dim oldPrefix As String = normOld & "\"
            For Each f In ws.Folders
                If String.Equals(f.RelPath, normOld, StringComparison.OrdinalIgnoreCase) Then
                    f.RelPath = newRel
                    f.Name = cleanNew
                ElseIf f.RelPath.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase) Then
                    f.RelPath = newRel & f.RelPath.Substring(normOld.Length)
                End If
            Next

            Dim oldFullPrefix As String = oldFull.TrimEnd("\"c) & "\"
            Dim newFullPrefix As String = newFull.TrimEnd("\"c) & "\"
            Dim oldRawPrefix As String = If(Not String.IsNullOrWhiteSpace(oldRawFull), oldRawFull.TrimEnd("\"c) & "\", "")
            Dim newRawPrefix As String = If(Not String.IsNullOrWhiteSpace(newRawFull), newRawFull.TrimEnd("\"c) & "\", "")
            For Each s In ws.Shots
                If String.Equals(s.CurrentFolderRel, normOld, StringComparison.OrdinalIgnoreCase) Then
                    s.CurrentFolderRel = newRel
                ElseIf s.CurrentFolderRel.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase) Then
                    s.CurrentFolderRel = newRel & s.CurrentFolderRel.Substring(normOld.Length)
                End If

                If targetNode.ExistsOnDisk Then
                    If String.Equals(s.OriginalFolderRel, normOld, StringComparison.OrdinalIgnoreCase) Then
                        s.OriginalFolderRel = newRel
                    ElseIf s.OriginalFolderRel.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase) Then
                        s.OriginalFolderRel = newRel & s.OriginalFolderRel.Substring(normOld.Length)
                    End If

                    If shouldMoveImp AndAlso s.PreviewImagePath.StartsWith(oldFullPrefix, StringComparison.OrdinalIgnoreCase) Then
                        s.PreviewImagePath = newFullPrefix & s.PreviewImagePath.Substring(oldFullPrefix.Length)
                    ElseIf shouldMoveRaw AndAlso Not String.IsNullOrWhiteSpace(oldRawPrefix) AndAlso s.PreviewImagePath.StartsWith(oldRawPrefix, StringComparison.OrdinalIgnoreCase) Then
                        s.PreviewImagePath = newRawPrefix & s.PreviewImagePath.Substring(oldRawPrefix.Length)
                    End If
                    For i As Integer = 0 To s.PairedFilePaths.Count - 1
                        If shouldMoveImp AndAlso s.PairedFilePaths(i).StartsWith(oldFullPrefix, StringComparison.OrdinalIgnoreCase) Then
                            s.PairedFilePaths(i) = newFullPrefix & s.PairedFilePaths(i).Substring(oldFullPrefix.Length)
                        ElseIf shouldMoveRaw AndAlso Not String.IsNullOrWhiteSpace(oldRawPrefix) AndAlso s.PairedFilePaths(i).StartsWith(oldRawPrefix, StringComparison.OrdinalIgnoreCase) Then
                            s.PairedFilePaths(i) = newRawPrefix & s.PairedFilePaths(i).Substring(oldRawPrefix.Length)
                        End If
                    Next
                End If
            Next

            RefreshFolderShortcutsAndColors(ws)
            Return newRel
        End Function

        ''' <summary>
        ''' 仮想フォルダ（未作成かつ割当ショット・子フォルダが空）を削除する。
        ''' </summary>
        Public Shared Function DeleteEmptyVirtualFolder(ws As ImportSortWorkspace, relPath As String, ByRef errorMessage As String) As Boolean
            errorMessage = ""
            If ws Is Nothing Then Return False
            Dim norm As String = NormalizeRelPath(relPath)
            If String.IsNullOrWhiteSpace(norm) OrElse String.Equals(norm, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then
                errorMessage = "このノードは削除できません。"
                Return False
            End If

            Dim node As ImportSortFolderNode = FindFolderNode(ws, norm)
            If node Is Nothing Then Return False
            If node.ExistsOnDisk Then
                errorMessage = "ディスク上に実在するフォルダは「ごみ箱へ削除」から削除してください。"
                Return False
            End If

            Dim childPrefix As String = norm & "\"
            Dim hasChildren As Boolean = ws.Folders.Any(Function(f) f.RelPath.StartsWith(childPrefix, StringComparison.OrdinalIgnoreCase))
            If hasChildren Then
                errorMessage = "先に配下の子フォルダを削除してください。"
                Return False
            End If

            Dim hasShots As Boolean = ws.Shots.Any(Function(s) String.Equals(s.CurrentFolderRel, norm, StringComparison.OrdinalIgnoreCase))
            If hasShots Then
                errorMessage = "移動予定のショットが割り当てられているため削除できません。"
                Return False
            End If

            ws.Folders.Remove(node)
            RefreshFolderShortcutsAndColors(ws)
            Return True
        End Function

        ''' <summary>
        ''' ディスク上に存在するサブフォルダを Windows ごみ箱へ安全に削除する（日付ルート・削除予定ノードは保護）。
        ''' </summary>
        Public Shared Function DeleteDiskFolderToRecycleBin(ws As ImportSortWorkspace, relPath As String, ByRef errorMessage As String) As Boolean
            errorMessage = ""
            If ws Is Nothing OrElse String.IsNullOrWhiteSpace(ws.RootFolder) Then Return False
            Dim norm As String = NormalizeRelPath(relPath)
            If String.IsNullOrWhiteSpace(norm) OrElse String.Equals(norm, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then
                errorMessage = "日付ルートフォルダや専用ノードは削除できません。"
                Return False
            End If

            Dim fullPath As String = Path.Combine(ws.RootFolder, norm)
            Dim rawFullPath As String = If(ws.HasRawRoot, Path.Combine(ws.RawRootFolder, norm), "")
            Dim hasImpDir As Boolean = Directory.Exists(fullPath)
            Dim hasRawDir As Boolean = Not String.IsNullOrWhiteSpace(rawFullPath) AndAlso Directory.Exists(rawFullPath)
            If Not hasImpDir AndAlso Not hasRawDir Then
                errorMessage = "対象フォルダがディスク上に見つかりません。"
                Return False
            End If

            Try
                If hasImpDir Then
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(
                        fullPath,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin)
                    AppLogger.Write("ImportSortService", "フォルダをごみ箱へ削除: " & fullPath, "INFO")
                End If
                If hasRawDir Then
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(
                        rawFullPath,
                        Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin)
                    AppLogger.Write("ImportSortService", "連動RAWフォルダをごみ箱へ削除: " & rawFullPath, "INFO")
                End If
                Return True
            Catch ex As Exception
                errorMessage = "フォルダのごみ箱移動に失敗しました: " & ex.Message
                AppLogger.WriteError("ImportSortService", ex, "DeleteDiskFolderToRecycleBin")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' 選択されたショット（JPG+RAW+サイドカー一式）を即座に Windows ごみ箱へ送る。
        ''' </summary>
        Public Shared Function DeleteShotsImmediatelyToRecycleBin(shots As IList(Of ImportSortShot),
                                                                  Optional progress As IProgress(Of ImportSortMoveProgress) = Nothing,
                                                                  Optional ct As CancellationToken = Nothing) As ImportSortExecutionResult
            Dim res As New ImportSortExecutionResult()
            If shots Is Nothing OrElse shots.Count = 0 Then Return res

            Dim totalShots As Integer = shots.Count
            Dim totalFiles As Integer = shots.Sum(Function(s) s.FileCount)
            Dim completedShots As Integer = 0
            Dim completedFiles As Integer = 0
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim lastReportMs As Long = -1000

            Dim reportDelProgress As Action(Of String, String, Boolean) =
                Sub(phaseText As String, label As String, force As Boolean)
                    If progress Is Nothing Then Return
                    Dim nowMs As Long = sw.ElapsedMilliseconds
                    If Not force AndAlso (nowMs - lastReportMs) < 50 Then Return
                    lastReportMs = nowMs
                    progress.Report(New ImportSortMoveProgress() With {
                        .CompletedShots = completedShots,
                        .TotalShots = totalShots,
                        .CompletedFiles = completedFiles,
                        .TotalFiles = totalFiles,
                        .MovedShots = 0,
                        .DeletedShots = res.DeletedShotCount,
                        .PhaseText = phaseText,
                        .CurrentLabel = label
                    })
                End Sub

            reportDelProgress("ごみ箱へ移動中", "削除準備中...", True)

            For Each shot In shots
                If ct.IsCancellationRequested Then Exit For
                If shot Is Nothing Then Continue For

                reportDelProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0}", shot.BaseName), completedShots = 0)

                Dim deletedInShot As Integer = 0
                Dim hadFailure As Boolean = False
                For Each srcPath In shot.PairedFilePaths
                    If String.IsNullOrWhiteSpace(srcPath) OrElse Not File.Exists(srcPath) Then Continue For
                    Try
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                            srcPath,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin)
                        deletedInShot += 1
                        completedFiles += 1
                        reportDelProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0} ({1})", shot.BaseName, Path.GetFileName(srcPath)), False)
                    Catch ex As Exception
                        hadFailure = True
                        res.FailedCount += 1
                        res.Errors.Add(String.Format("{0} ({1}): ごみ箱移動失敗 ({2})", shot.BaseName, Path.GetFileName(srcPath), ex.Message))
                    End Try
                Next

                If deletedInShot > 0 AndAlso Not hadFailure Then
                    res.DeletedShotCount += 1
                    res.DeletedFileCount += deletedInShot
                ElseIf deletedInShot > 0 Then
                    res.DeletedFileCount += deletedInShot
                ElseIf Not hadFailure Then
                    res.SkippedCount += 1
                End If

                completedShots += 1
                reportDelProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0}", shot.BaseName), False)
            Next

            reportDelProgress("完了", "ごみ箱への移動が完了しました", True)

            If res.DeletedFileCount > 0 Then
                AppLogger.Write("ImportSortService", String.Format("選択ショット即時ごみ箱削除: Shots={0}, Files={1}", res.DeletedShotCount, res.DeletedFileCount), "INFO")
            End If
            Return res
        End Function

        ''' <summary>
        ''' 確定前の確認ダイアログ向けに、移動先ごとのショット数・ファイル数サマリーを生成する。
        ''' </summary>
        Public Shared Function BuildMoveSummaryLines(ws As ImportSortWorkspace) As List(Of String)
            Dim lines As New List(Of String)()
            If ws Is Nothing Then Return lines

            Dim pendingMoves As List(Of ImportSortShot) = ws.Shots.Where(Function(s) s.IsPendingMove).ToList()
            Dim grouped = pendingMoves.
                GroupBy(Function(s) s.CurrentFolderRel, StringComparer.OrdinalIgnoreCase).
                OrderBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase)

            For Each grp In grouped
                Dim destRel As String = grp.Key
                Dim label As String = If(String.IsNullOrWhiteSpace(destRel), "(日付ルート直下)", destRel)
                Dim shotCnt As Integer = grp.Count()
                Dim fileCnt As Integer = grp.Sum(Function(s) s.FileCount)
                Dim node As ImportSortFolderNode = FindFolderNode(ws, destRel)
                Dim newTag As String = If(node IsNot Nothing AndAlso Not node.ExistsOnDisk, " [新規作成]", "")
                lines.Add(String.Format("・移動 → {0}{1}: {2}ショット ({3}ファイル)", label, newTag, shotCnt, fileCnt))
            Next

            Dim pendingDeletes As List(Of ImportSortShot) = ws.Shots.Where(Function(s) s.IsMarkedForDelete).ToList()
            If pendingDeletes.Count > 0 Then
                Dim delFiles As Integer = pendingDeletes.Sum(Function(s) s.FileCount)
                lines.Add(String.Format("・[削除 → Windowsごみ箱]: {0}ショット ({1}ファイル)", pendingDeletes.Count, delFiles))
            End If

            Return lines
        End Function

        ''' <summary>
        ''' ステージングされた全ショットを同名ペア単位で安全に一括移動し、Undoトランザクションを保存する。
        ''' </summary>
        Public Shared Function ExecuteStagedMoves(ws As ImportSortWorkspace,
                                                  cfg As AppConfig,
                                                  Optional progress As IProgress(Of ImportSortMoveProgress) = Nothing,
                                                  Optional ct As CancellationToken = Nothing) As ImportSortExecutionResult
            Dim res As New ImportSortExecutionResult()
            If ws Is Nothing OrElse String.IsNullOrWhiteSpace(ws.RootFolder) Then Return res

            Dim pendingMoves As List(Of ImportSortShot) = ws.Shots.Where(Function(s) s.IsPendingMove).ToList()
            Dim pendingDeletes As List(Of ImportSortShot) = ws.Shots.Where(Function(s) s.IsMarkedForDelete).ToList()
            If pendingMoves.Count = 0 AndAlso pendingDeletes.Count = 0 Then Return res

            Dim totalShots As Integer = pendingMoves.Count + pendingDeletes.Count
            Dim totalFiles As Integer = pendingMoves.Sum(Function(s) s.FileCount) + pendingDeletes.Sum(Function(s) s.FileCount)
            Dim completedShots As Integer = 0
            Dim completedFiles As Integer = 0

            Dim batch As New ImportSortUndoBatch() With {
                .BatchId = Guid.NewGuid().ToString("N"),
                .RootFolder = ws.RootFolder,
                .ExecutedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                .ShotCount = 0
            }
            Dim createdDirSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim lastReportMs As Long = -1000

            Dim reportMoveProgress As Action(Of String, String, Boolean) =
                Sub(phaseText As String, label As String, force As Boolean)
                    If progress Is Nothing Then Return
                    Dim nowMs As Long = sw.ElapsedMilliseconds
                    If Not force AndAlso (nowMs - lastReportMs) < 50 Then Return
                    lastReportMs = nowMs
                    progress.Report(New ImportSortMoveProgress() With {
                        .CompletedShots = completedShots,
                        .TotalShots = totalShots,
                        .CompletedFiles = completedFiles,
                        .TotalFiles = totalFiles,
                        .MovedShots = res.MovedShotCount,
                        .DeletedShots = res.DeletedShotCount,
                        .PhaseText = phaseText,
                        .CurrentLabel = label
                    })
                End Sub

            reportMoveProgress("開始中", "移動・削除処理を開始しています...", True)

            For Each shot In pendingMoves
                If ct.IsCancellationRequested Then Exit For

                Dim destLabel As String = String.Format("{0} → {1}", shot.BaseName, If(String.IsNullOrWhiteSpace(shot.CurrentFolderRel), "(ルート)", shot.CurrentFolderRel))
                reportMoveProgress("フォルダ移動中", destLabel, completedShots = 0)

                ' ショット内の全ファイルについて移動先ルート（取込元 or 連動RAW）を判定し事前チェック（JPGとRAWが分離しないよう原子性確保）
                Dim validPairs As New List(Of Tuple(Of String, String, String, String))()
                Dim shotError As String = ""
                For Each srcPath In shot.PairedFilePaths
                    If String.IsNullOrWhiteSpace(srcPath) OrElse Not File.Exists(srcPath) Then
                        shotError = String.Format("移動元ファイルが見つかりません: {0}", Path.GetFileName(srcPath))
                        Exit For
                    End If
                    Dim fileRoot As String = If(ws.HasRawRoot AndAlso IsPathUnderRoot(srcPath, ws.RawRootFolder), ws.RawRootFolder, ws.RootFolder)
                    Dim fileDestDir As String = If(String.IsNullOrWhiteSpace(shot.CurrentFolderRel), fileRoot, Path.Combine(fileRoot, shot.CurrentFolderRel))
                    Dim dstPath As String = Path.Combine(fileDestDir, Path.GetFileName(srcPath))
                    If String.Equals(srcPath, dstPath, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    If File.Exists(dstPath) Then
                        shotError = String.Format("移動先に同名ファイルが既に存在します: {0}", Path.GetFileName(dstPath))
                        Exit For
                    End If
                    validPairs.Add(Tuple.Create(srcPath, dstPath, fileRoot, fileDestDir))
                Next

                If Not String.IsNullOrWhiteSpace(shotError) Then
                    res.SkippedCount += 1
                    res.Errors.Add(String.Format("{0}: {1}", shot.BaseName, shotError))
                    completedShots += 1
                    reportMoveProgress("フォルダ移動中", destLabel, False)
                    Continue For
                End If

                If validPairs.Count = 0 Then
                    completedShots += 1
                    reportMoveProgress("フォルダ移動中", destLabel, False)
                    Continue For
                End If

                ' 必要ディレクトリ階層を新規作成し、新規作成分（取込元・RAW双方）をすべてUndo対象に記録
                Try
                    For Each vp In validPairs
                        EnsureDirectoryChainRecorded(vp.Item3, vp.Item4, batch.CreatedDirectories, createdDirSet, res.CreatedFolderCount)
                    Next
                Catch ex As Exception
                    res.FailedCount += 1
                    res.Errors.Add(String.Format("{0}: フォルダ作成エラー ({1})", shot.BaseName, ex.Message))
                    completedShots += 1
                    reportMoveProgress("フォルダ移動中", destLabel, False)
                    Continue For
                End Try

                ' ショット内のペアファイルを移動（途中失敗時は同一ショット分を即時ロールバック）
                Dim movedInShot As New List(Of Tuple(Of String, String))()
                Dim moveFailed As Boolean = False
                For Each pair In validPairs
                    Try
                        File.Move(pair.Item1, pair.Item2)
                        movedInShot.Add(Tuple.Create(pair.Item1, pair.Item2))
                    Catch ex As Exception
                        moveFailed = True
                        res.FailedCount += 1
                        res.Errors.Add(String.Format("{0} ({1}): {2}", shot.BaseName, Path.GetFileName(pair.Item1), ex.Message))
                        Exit For
                    End Try
                Next

                If moveFailed Then
                    For i As Integer = movedInShot.Count - 1 To 0 Step -1
                        Try
                            File.Move(movedInShot(i).Item2, movedInShot(i).Item1)
                        Catch
                        End Try
                    Next
                Else
                    res.MovedShotCount += 1
                    res.MovedFileCount += movedInShot.Count
                    batch.ShotCount += 1
                    For Each mv In movedInShot
                        batch.MovedEntries.Add(New ImportSortUndoEntry() With {
                            .SourcePath = mv.Item1,
                            .DestinationPath = mv.Item2
                        })
                    Next
                    completedFiles += movedInShot.Count
                End If

                completedShots += 1
                reportMoveProgress("フォルダ移動中", destLabel, False)
            Next

            ' 削除予定ショットを Windows ごみ箱へ安全に送信（JPG+RAW+サイドカー一式）
            Dim isFirstDelete As Boolean = True
            For Each delShot In pendingDeletes
                If ct.IsCancellationRequested Then Exit For

                reportMoveProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0}", delShot.BaseName), isFirstDelete)
                isFirstDelete = False

                Dim deletedInShot As Integer = 0
                Dim hadDelFail As Boolean = False
                For Each srcPath In delShot.PairedFilePaths
                    If String.IsNullOrWhiteSpace(srcPath) OrElse Not File.Exists(srcPath) Then Continue For
                    Try
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(
                            srcPath,
                            Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                            Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin)
                        deletedInShot += 1
                        completedFiles += 1
                        reportMoveProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0} ({1})", delShot.BaseName, Path.GetFileName(srcPath)), False)
                    Catch ex As Exception
                        hadDelFail = True
                        res.FailedCount += 1
                        res.Errors.Add(String.Format("{0} ({1}): ごみ箱移動エラー ({2})", delShot.BaseName, Path.GetFileName(srcPath), ex.Message))
                    End Try
                Next

                If deletedInShot > 0 AndAlso Not hadDelFail Then
                    res.DeletedShotCount += 1
                    res.DeletedFileCount += deletedInShot
                ElseIf deletedInShot > 0 Then
                    res.DeletedFileCount += deletedInShot
                ElseIf Not hadDelFail Then
                    res.SkippedCount += 1
                End If

                completedShots += 1
                reportMoveProgress("ごみ箱へ移動中", String.Format("ごみ箱へ移動: {0}", delShot.BaseName), False)
            Next

            If batch.MovedEntries.Count > 0 Then
                reportMoveProgress("Undo履歴を保存中", "復元用の移動履歴を保存しています...", True)
                res.UndoBatch = batch
                SaveUndoBatch(cfg, batch)
            End If

            reportMoveProgress("完了", "処理が完了しました", True)

            If res.MovedFileCount > 0 OrElse res.DeletedFileCount > 0 Then
                AppLogger.Write("ImportSortService", String.Format("仕分け一括実行完了: Root={0}, MovedShots={1}({2}files), DeletedShots={3}({4}files), CreatedDirs={5}",
                                                                   ws.RootFolder, res.MovedShotCount, res.MovedFileCount, res.DeletedShotCount, res.DeletedFileCount, res.CreatedFolderCount), "INFO")
            End If

            Return res
        End Function

        ''' <summary>
        ''' ディレクトリ・Chain・Recordedについて必要に応じて生成・確保する。
        ''' </summary>
        Private Shared Sub EnsureDirectoryChainRecorded(rootFolder As String,
                                                        targetDir As String,
                                                        createdList As List(Of String),
                                                        createdSet As HashSet(Of String),
                                                        ByRef createdCount As Integer)
            If Directory.Exists(targetDir) Then Return

            Dim missingChain As New List(Of String)()
            Dim probe As String = targetDir.TrimEnd("\"c)
            Dim normRoot As String = rootFolder.TrimEnd("\"c)

            While Not String.IsNullOrWhiteSpace(probe) AndAlso Not Directory.Exists(probe)
                missingChain.Add(probe)
                If String.Equals(probe, normRoot, StringComparison.OrdinalIgnoreCase) Then Exit While
                probe = Path.GetDirectoryName(probe)
            End While

            missingChain.Reverse()
            For Each dirToCreate In missingChain
                Directory.CreateDirectory(dirToCreate)
                If createdSet.Add(dirToCreate) Then
                    createdList.Add(dirToCreate)
                    createdCount += 1
                End If
            Next
        End Sub

        ''' <summary>
        ''' Latest・元に戻す（Undo）履歴・バッチ処理・ルートについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetLatestUndoBatchForRoot(rootFolder As String, cfg As AppConfig) As ImportSortUndoBatch
            Dim normRoot As String = ConfigService.NormalizeDirPath(rootFolder)
            If String.IsNullOrWhiteSpace(normRoot) Then Return Nothing

            Dim store As ImportSortUndoHistoryStore = LoadUndoHistoryStore(cfg)
            For i As Integer = store.Batches.Count - 1 To 0 Step -1
                Dim b As ImportSortUndoBatch = store.Batches(i)
                If b IsNot Nothing AndAlso String.Equals(ConfigService.NormalizeDirPath(b.RootFolder), normRoot, StringComparison.OrdinalIgnoreCase) AndAlso
                   b.MovedEntries IsNot Nothing AndAlso b.MovedEntries.Count > 0 Then
                    Return b
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' 指定ルートの直近移動バッチを安全に元のパスへ戻し、そのバッチで新規作成した空フォルダを整理する。
        ''' </summary>
        Public Shared Function ExecuteUndoLatestBatch(rootFolder As String,
                                                      cfg As AppConfig,
                                                      Optional progress As IProgress(Of ImportSortMoveProgress) = Nothing) As ImportSortUndoResult
            Dim res As New ImportSortUndoResult()
            Dim normRoot As String = ConfigService.NormalizeDirPath(rootFolder)
            Dim store As ImportSortUndoHistoryStore = LoadUndoHistoryStore(cfg)

            Dim targetIdx As Integer = -1
            For i As Integer = store.Batches.Count - 1 To 0 Step -1
                Dim b As ImportSortUndoBatch = store.Batches(i)
                If b IsNot Nothing AndAlso String.Equals(ConfigService.NormalizeDirPath(b.RootFolder), normRoot, StringComparison.OrdinalIgnoreCase) AndAlso
                   b.MovedEntries IsNot Nothing AndAlso b.MovedEntries.Count > 0 Then
                    targetIdx = i
                    Exit For
                End If
            Next

            If targetIdx < 0 Then
                res.Errors.Add("このフォルダに対する元に戻せる移動履歴がありません。")
                Return res
            End If

            Dim batch As ImportSortUndoBatch = store.Batches(targetIdx)
            Dim totalFiles As Integer = batch.MovedEntries.Count
            Dim processed As Integer = 0
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim lastReportMs As Long = -1000

            For i As Integer = batch.MovedEntries.Count - 1 To 0 Step -1
                Dim entry As ImportSortUndoEntry = batch.MovedEntries(i)
                processed += 1
                If progress IsNot Nothing Then
                    Dim nowMs As Long = sw.ElapsedMilliseconds
                    If processed = 1 OrElse processed = totalFiles OrElse (nowMs - lastReportMs) >= 50 Then
                        lastReportMs = nowMs
                        progress.Report(New ImportSortMoveProgress() With {
                            .CompletedFiles = processed,
                            .TotalFiles = totalFiles,
                            .PhaseText = "元に戻しています",
                            .CurrentLabel = Path.GetFileName(entry.DestinationPath)
                        })
                    End If
                End If

                If String.IsNullOrWhiteSpace(entry.DestinationPath) OrElse String.IsNullOrWhiteSpace(entry.SourcePath) Then
                    res.SkippedCount += 1
                    Continue For
                End If

                If Not File.Exists(entry.DestinationPath) Then
                    res.SkippedCount += 1
                    res.Errors.Add(String.Format("移動先ファイルが見つからないためスキップ: {0}", Path.GetFileName(entry.DestinationPath)))
                    Continue For
                End If

                If File.Exists(entry.SourcePath) Then
                    res.SkippedCount += 1
                    res.Errors.Add(String.Format("戻し先に同名ファイルが存在するためスキップ: {0}", Path.GetFileName(entry.SourcePath)))
                    Continue For
                End If

                Try
                    Dim srcDir As String = Path.GetDirectoryName(entry.SourcePath)
                    If Not String.IsNullOrWhiteSpace(srcDir) AndAlso Not Directory.Exists(srcDir) Then
                        Directory.CreateDirectory(srcDir)
                    End If
                    File.Move(entry.DestinationPath, entry.SourcePath)
                    res.RestoredFileCount += 1
                Catch ex As Exception
                    res.FailedCount += 1
                    res.Errors.Add(String.Format("{0}: 復元失敗 ({1})", Path.GetFileName(entry.DestinationPath), ex.Message))
                End Try
            Next

            ' 新規作成したフォルダのうち空のものだけ深い順に削除
            If batch.CreatedDirectories IsNot Nothing Then
                Dim sortedDirs As List(Of String) = batch.CreatedDirectories.
                    Where(Function(d) Not String.IsNullOrWhiteSpace(d)).
                    OrderByDescending(Function(d) d.Length).
                    ToList()
                For Each d In sortedDirs
                    Try
                        If Directory.Exists(d) AndAlso Not Directory.EnumerateFileSystemEntries(d).Any() Then
                            Directory.Delete(d, False)
                            res.RemovedEmptyFolderCount += 1
                        End If
                    Catch
                    End Try
                Next
            End If

            ' バッチを履歴から除去して保存
            store.Batches.RemoveAt(targetIdx)
            SaveUndoHistoryStore(cfg, store)

            AppLogger.Write("ImportSortService", String.Format("仕分けUndo完了: Root={0}, Restored={1}, Skipped={2}, Failed={3}, RemovedEmptyDirs={4}",
                                                               normRoot, res.RestoredFileCount, res.SkippedCount, res.FailedCount, res.RemovedEmptyFolderCount), "INFO")
            Return res
        End Function

        ''' <summary>
        ''' 元に戻す（Undo）履歴・履歴・ストアについて読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Private Shared Function LoadUndoHistoryStore(cfg As AppConfig) As ImportSortUndoHistoryStore
            Dim pathStr As String = GetUndoHistoryPath(cfg)
            If Not File.Exists(pathStr) Then Return New ImportSortUndoHistoryStore()
            Try
                Dim json As String = File.ReadAllText(pathStr, Encoding.UTF8)
                Dim loaded As ImportSortUndoHistoryStore = JsonSerializer.Deserialize(Of ImportSortUndoHistoryStore)(json)
                If loaded IsNot Nothing AndAlso loaded.Batches IsNot Nothing Then
                    Return loaded
                End If
            Catch ex As Exception
                AppLogger.WriteError("ImportSortService", ex, "LoadUndoHistoryStore")
            End Try
            Return New ImportSortUndoHistoryStore()
        End Function

        ''' <summary>
        ''' 元に戻す（Undo）履歴・バッチ処理について現在の内容を保存する。
        ''' </summary>
        Private Shared Sub SaveUndoBatch(cfg As AppConfig, batch As ImportSortUndoBatch)
            Dim store As ImportSortUndoHistoryStore = LoadUndoHistoryStore(cfg)
            store.Batches.Add(batch)
            Const MaxBatches As Integer = 20
            If store.Batches.Count > MaxBatches Then
                store.Batches.RemoveRange(0, store.Batches.Count - MaxBatches)
            End If
            SaveUndoHistoryStore(cfg, store)
        End Sub

        ''' <summary>
        ''' 元に戻す（Undo）履歴・履歴・ストアについて現在の内容を保存する（エラー時はログ記録）。
        ''' </summary>
        Private Shared Sub SaveUndoHistoryStore(cfg As AppConfig, store As ImportSortUndoHistoryStore)
            Try
                Dim pathStr As String = GetUndoHistoryPath(cfg)
                Dim dir As String = Path.GetDirectoryName(pathStr)
                If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                    Directory.CreateDirectory(dir)
                End If
                Dim json As String = JsonSerializer.Serialize(store, JsonOptions)
                File.WriteAllText(pathStr, json, New UTF8Encoding(False))
            Catch ex As Exception
                AppLogger.WriteError("ImportSortService", ex, "SaveUndoHistoryStore")
            End Try
        End Sub

        ''' <summary>
        ''' Natural・Compare・Pathsに関する処理を実行する。
        ''' </summary>
        Private Shared Function NaturalComparePaths(a As String, b As String) As Integer
            Return NaturalCompareStrings(Path.GetFileName(a), Path.GetFileName(b))
        End Function

        ''' <summary>
        ''' Natural・Compare・Stringsに関する処理を実行する。
        ''' </summary>
        Public Shared Function NaturalCompareStrings(a As String, b As String) As Integer
            Dim sa As String = If(a, "")
            Dim sb As String = If(b, "")
            Dim lenA As Integer = sa.Length
            Dim lenB As Integer = sb.Length
            Dim ia As Integer = 0
            Dim ib As Integer = 0

            While ia < lenA AndAlso ib < lenB
                Dim ca As Char = sa(ia)
                Dim cb As Char = sb(ib)
                Dim digA As Boolean = (ca >= "0"c AndAlso ca <= "9"c)
                Dim digB As Boolean = (cb >= "0"c AndAlso cb <= "9"c)

                If digA AndAlso digB Then
                    Dim startA As Integer = ia
                    While ia < lenA AndAlso sa(ia) >= "0"c AndAlso sa(ia) <= "9"c
                        ia += 1
                    End While
                    Dim startB As Integer = ib
                    While ib < lenB AndAlso sb(ib) >= "0"c AndAlso sb(ib) <= "9"c
                        ib += 1
                    End While

                    Dim nzA As Integer = startA
                    While nzA < ia AndAlso sa(nzA) = "0"c
                        nzA += 1
                    End While
                    Dim nzB As Integer = startB
                    While nzB < ib AndAlso sb(nzB) = "0"c
                        nzB += 1
                    End While

                    Dim sigLenA As Integer = ia - nzA
                    Dim sigLenB As Integer = ib - nzB
                    If sigLenA <> sigLenB Then
                        Return sigLenA.CompareTo(sigLenB)
                    End If
                    For k As Integer = 0 To sigLenA - 1
                        Dim dA As Char = sa(nzA + k)
                        Dim dB As Char = sb(nzB + k)
                        If dA <> dB Then
                            Return AscW(dA).CompareTo(AscW(dB))
                        End If
                    Next
                Else
                    Dim ua As Char = Char.ToUpperInvariant(ca)
                    Dim ub As Char = Char.ToUpperInvariant(cb)
                    If ua <> ub Then
                        Return AscW(ua).CompareTo(AscW(ub))
                    End If
                    ia += 1
                    ib += 1
                End If
            End While

            If ia < lenA Then Return 1
            If ib < lenB Then Return -1
            Return String.Compare(sa, sb, StringComparison.OrdinalIgnoreCase)
        End Function

    End Class

End Namespace
