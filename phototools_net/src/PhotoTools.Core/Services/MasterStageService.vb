Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    Public Class StageChangePreviewItem
        Public Property DateKey As String = ""
        Public Property RootLabel As String = ""
        Public Property BeforeText As String = ""
        Public Property AfterText As String = ""
        Public Property SourcePath As String = ""
        Public Property TargetPath As String = ""
        Public Property Note As String = "実行可能"
        Public Property CanExecute As Boolean = True
    End Class

    Public NotInheritable Class MasterStageService
        Private Sub New()
        End Sub

        Public Shared Function ScanStage(stage As PhotoStage, cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As List(Of StageDateRecord)
            Dim result As New List(Of StageDateRecord)()
            If cfg Is Nothing Then Return result

            Dim map As New Dictionary(Of String, StageDateRecord)(StringComparer.OrdinalIgnoreCase)

            ' Working の日付セットを控えて Completed で重複除外する（PS版仕様準拠）
            Dim workingDates As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If stage = PhotoStage.Completed Then
                CollectDateKeys(cfg.ImportRoot2, False, workingDates)
                CollectDateKeys(cfg.RawSaveRoot2, False, workingDates)
            End If

            Select Case stage
                Case PhotoStage.Working
                    ScanRootIntoStage(cfg.ImportRoot2, False, "Import", stage, map, workingDates)
                    ScanRootIntoStage(cfg.RawSaveRoot2, False, "Raw", stage, map, workingDates)
                    ' 現像後は G: を参照（作業中日付が存在する行にのみ紐付け）
                    For Each kv In map
                        Dim devCand As String = Path.Combine(cfg.DevelopedRoot, kv.Key)
                        If Directory.Exists(devCand) Then kv.Value.DevPath = devCand
                    Next

                Case PhotoStage.Completed
                    ScanRootIntoStage(cfg.DevelopedRoot, False, "Dev", stage, map, workingDates)
                    ScanRootIntoStage(cfg.ImportRoot1, False, "Import", stage, map, workingDates)
                    ScanRootIntoStage(cfg.RawSaveRoot, False, "Raw", stage, map, workingDates)

                Case PhotoStage.Archive
                    ScanRootIntoStage(cfg.DevelopedArchiveRoot, True, "Dev", stage, map, workingDates)
                    ScanRootIntoStage(cfg.ImportArchiveRoot, True, "Import", stage, map, workingDates)
                    ScanRootIntoStage(cfg.RawArchiveRoot, True, "Raw", stage, map, workingDates)
            End Select

            For Each rec In map.Values.OrderByDescending(Function(x) x.DateKey, StringComparer.OrdinalIgnoreCase)
                EvaluateSubfolderStatus(rec)
                result.Add(rec)
            Next

            If progressLog IsNot Nothing Then
                progressLog(String.Format("[{0}] スキャン完了: {1} 日付フォルダ", stage, result.Count))
            End If
            Return result
        End Function

        Public Shared Function MoveDateRecord(rec As StageDateRecord, targetStage As PhotoStage, cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As Integer
            If rec Is Nothing OrElse cfg Is Nothing Then Return 0
            Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(rec.DateKey)
            Dim periodSub As String = If(dt.HasValue, ConfigService.GetArchiveSubPathForDate(dt.Value, cfg), DateTime.Now.Year.ToString() & "年\1期")

            Dim dstImpBase As String = ""
            Dim dstRawBase As String = ""
            Dim dstDevBase As String = ""

            Select Case targetStage
                Case PhotoStage.Working
                    dstImpBase = cfg.ImportRoot2
                    dstRawBase = cfg.RawSaveRoot2
                    dstDevBase = cfg.DevelopedRoot
                Case PhotoStage.Completed
                    dstImpBase = cfg.ImportRoot1
                    dstRawBase = cfg.RawSaveRoot
                    dstDevBase = cfg.DevelopedRoot
                Case PhotoStage.Archive
                    dstImpBase = Path.Combine(cfg.ImportArchiveRoot, periodSub)
                    dstRawBase = Path.Combine(cfg.RawArchiveRoot, periodSub)
                    dstDevBase = Path.Combine(cfg.DevelopedArchiveRoot, periodSub)
            End Select

            Dim movedRoots As Integer = 0
            If Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath) AndAlso Not String.IsNullOrWhiteSpace(dstImpBase) Then
                Dim dst As String = Path.Combine(dstImpBase, rec.DateKey)
                If MoveDirectorySafe(rec.ImportPath, dst) Then
                    movedRoots += 1
                    If progressLog IsNot Nothing Then progressLog("取込元移動: " & rec.ImportPath & " -> " & dst)
                End If
            End If
            If Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath) AndAlso Not String.IsNullOrWhiteSpace(dstRawBase) Then
                Dim dst As String = Path.Combine(dstRawBase, rec.DateKey)
                If MoveDirectorySafe(rec.RawPath, dst) Then
                    movedRoots += 1
                    If progressLog IsNot Nothing Then progressLog("RAW移動: " & rec.RawPath & " -> " & dst)
                End If
            End If
            If Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath) AndAlso Not String.IsNullOrWhiteSpace(dstDevBase) Then
                Dim dst As String = Path.Combine(dstDevBase, rec.DateKey)
                If Not String.Equals(rec.DevPath, dst, StringComparison.OrdinalIgnoreCase) AndAlso MoveDirectorySafe(rec.DevPath, dst) Then
                    movedRoots += 1
                    If progressLog IsNot Nothing Then progressLog("現像後移動: " & rec.DevPath & " -> " & dst)
                End If
            End If

            If movedRoots > 0 Then
                ExcelLedgerService.UpdatePathsAfterMove(
                    rec.DateKey,
                    If(Not String.IsNullOrWhiteSpace(rec.ImportPath), dstImpBase, ""),
                    If(Not String.IsNullOrWhiteSpace(rec.DevPath), dstDevBase, ""),
                    If(Not String.IsNullOrWhiteSpace(rec.RawPath), dstRawBase, ""),
                    cfg)
            End If

            Return movedRoots
        End Function

        ''' <summary>
        ''' 指定日付のフォルダ名ズレ同期プレビュー一覧を作成（ディスク変更なし）
        ''' </summary>
        Public Shared Function PreviewSubfolderNameSync(rec As StageDateRecord) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            If rec Is Nothing OrElse String.IsNullOrWhiteSpace(rec.DevPath) OrElse Not Directory.Exists(rec.DevPath) Then Return plan

            Dim devSubs As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each d In SafeGetDirs(rec.DevPath)
                Dim name As String = Path.GetFileName(d)
                Dim prefix As String = ExtractNumericPrefix(name)
                If Not String.IsNullOrWhiteSpace(prefix) AndAlso Not devSubs.ContainsKey(prefix) Then
                    devSubs(prefix) = name
                End If
            Next

            Dim rootTargets As Tuple(Of String, String)() = {
                Tuple.Create("取込元", rec.ImportPath),
                Tuple.Create("RAW", rec.RawPath)
            }
            For Each rt In rootTargets
                Dim rootLabel As String = rt.Item1
                Dim rootPath As String = rt.Item2
                If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Continue For
                For Each d In SafeGetDirs(rootPath)
                    Dim curName As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(curName)
                    Dim expectedName As String = Nothing
                    If Not String.IsNullOrWhiteSpace(prefix) AndAlso devSubs.TryGetValue(prefix, expectedName) Then
                        If Not String.Equals(curName, expectedName, StringComparison.OrdinalIgnoreCase) Then
                            Dim dst As String = Path.Combine(rootPath, expectedName)
                            Dim collision As Boolean = Directory.Exists(dst)
                            plan.Add(New StageChangePreviewItem() With {
                                .DateKey = rec.DateKey,
                                .RootLabel = rootLabel,
                                .BeforeText = curName,
                                .AfterText = expectedName,
                                .SourcePath = d,
                                .TargetPath = dst,
                                .CanExecute = Not collision,
                                .Note = If(collision, "スキップ（同名フォルダあり）", "リネーム予定")
                            })
                        End If
                    End If
                Next
            Next

            Return plan
        End Function

        ''' <summary>
        ''' 全3段階のフォルダ名ズレ一括同期プレビュー一覧を作成（ディスク変更なし）
        ''' </summary>
        Public Shared Function PreviewAllSubfolderNameSync(cfg As AppConfig) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            If cfg Is Nothing Then Return plan
            For Each st In New PhotoStage() {PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive}
                For Each rec In ScanStage(st, cfg)
                    If rec.MismatchCount > 0 Then
                        plan.AddRange(PreviewSubfolderNameSync(rec))
                    End If
                Next
            Next
            Return plan
        End Function

        ''' <summary>
        ''' 現像後フォルダ名を正として、取込元・RAWの番号プレフィックス一致子フォルダ名を自動同期
        ''' </summary>
        Public Shared Function SyncSubfolderNamesForDate(rec As StageDateRecord, Optional progressLog As Action(Of String) = Nothing) As Integer
            If rec Is Nothing OrElse String.IsNullOrWhiteSpace(rec.DevPath) OrElse Not Directory.Exists(rec.DevPath) Then Return 0
            Dim devSubs As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each d In SafeGetDirs(rec.DevPath)
                Dim name As String = Path.GetFileName(d)
                Dim prefix As String = ExtractNumericPrefix(name)
                If Not String.IsNullOrWhiteSpace(prefix) AndAlso Not devSubs.ContainsKey(prefix) Then
                    devSubs(prefix) = name
                End If
            Next

            Dim renamed As Integer = 0
            For Each rootPath In New String() {rec.ImportPath, rec.RawPath}
                If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Continue For
                For Each d In SafeGetDirs(rootPath)
                    Dim curName As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(curName)
                    Dim expectedName As String = Nothing
                    If Not String.IsNullOrWhiteSpace(prefix) AndAlso devSubs.TryGetValue(prefix, expectedName) Then
                        If Not String.Equals(curName, expectedName, StringComparison.OrdinalIgnoreCase) Then
                            Dim dst As String = Path.Combine(rootPath, expectedName)
                            If Not Directory.Exists(dst) Then
                                Directory.Move(d, dst)
                                renamed += 1
                                If progressLog IsNot Nothing Then progressLog(String.Format("名ズレ同期: {0} -> {1}", curName, expectedName))
                            End If
                        End If
                    End If
                Next
            Next

            Return renamed
        End Function

        Public Shared Function RunDiagnostics(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As List(Of DiagnosticIssue)
            Dim issues As New List(Of DiagnosticIssue)()
            If cfg Is Nothing Then Return issues

            Dim working As List(Of StageDateRecord) = ScanStage(PhotoStage.Working, cfg, progressLog)
            Dim completed As List(Of StageDateRecord) = ScanStage(PhotoStage.Completed, cfg, progressLog)
            Dim archive As List(Of StageDateRecord) = ScanStage(PhotoStage.Archive, cfg, progressLog)

            Dim workSet As New HashSet(Of String)(working.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)
            Dim compSet As New HashSet(Of String)(completed.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)
            Dim archSet As New HashSet(Of String)(archive.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)

            For Each d In workSet.Intersect(archSet, StringComparer.OrdinalIgnoreCase)
                issues.Add(New DiagnosticIssue() With {.Category = "ステージ重複", .DateKey = d, .Description = "作業用(H:)と長期アーカイブの双方に存在します。"})
            Next
            For Each d In compSet.Intersect(archSet, StringComparer.OrdinalIgnoreCase)
                issues.Add(New DiagnosticIssue() With {.Category = "ステージ重複", .DateKey = d, .Description = "作業完了後(G:)と長期アーカイブの双方に存在します。"})
            Next

            For Each rec In working.Concat(completed).Concat(archive)
                If rec.MismatchCount > 0 Then
                    issues.Add(New DiagnosticIssue() With {
                        .Category = "フォルダ名ズレ",
                        .DateKey = rec.DateKey,
                        .Description = rec.MismatchDetail,
                        .TargetPath = rec.DevPath,
                        .CanAutoFix = True
                    })
                End If
            Next

            ' アーカイブ年\期仕分けズレ診断
            For Each archRoot In New String() {cfg.DevelopedArchiveRoot, cfg.ImportArchiveRoot, cfg.RawArchiveRoot}
                If String.IsNullOrWhiteSpace(archRoot) OrElse Not Directory.Exists(archRoot) Then Continue For
                For Each topDir In SafeGetDirs(archRoot)
                    Dim leaf As String = Path.GetFileName(topDir)
                    If ConfigService.IsDateFolderName(leaf) Then
                        Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                        Dim expectedSub As String = If(dt.HasValue, ConfigService.GetArchiveSubPathForDate(dt.Value, cfg), "")
                        issues.Add(New DiagnosticIssue() With {
                            .Category = "アーカイブ年\期ズレ",
                            .DateKey = leaf,
                            .Description = String.Format("直下配置です。正: {0}\{1}", expectedSub, leaf),
                            .TargetPath = topDir,
                            .CanAutoFix = True
                        })
                    End If
                Next
            Next

            Return issues
        End Function

        ''' <summary>
        ''' アーカイブ年\期仕分け整理の事前プレビュー一覧を作成（ディスク変更なし）
        ''' </summary>
        Public Shared Function PreviewArchivePeriodFix(cfg As AppConfig) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            If cfg Is Nothing Then Return plan
            Dim archTargets As Tuple(Of String, String)() = {
                Tuple.Create("アーカイブ(現像後)", cfg.DevelopedArchiveRoot),
                Tuple.Create("アーカイブ(取込元)", cfg.ImportArchiveRoot),
                Tuple.Create("アーカイブ(RAW)", cfg.RawArchiveRoot)
            }
            For Each at In archTargets
                Dim rootLabel As String = at.Item1
                Dim archRoot As String = at.Item2
                If String.IsNullOrWhiteSpace(archRoot) OrElse Not Directory.Exists(archRoot) Then Continue For
                For Each topDir In SafeGetDirs(archRoot)
                    Dim leaf As String = Path.GetFileName(topDir)
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                    If Not dt.HasValue Then Continue For
                    Dim expectedSub As String = ConfigService.GetArchiveSubPathForDate(dt.Value, cfg)
                    Dim dst As String = Path.Combine(archRoot, expectedSub, leaf)
                    Dim same As Boolean = String.Equals(topDir.TrimEnd("\"c), dst.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase)
                    If same Then Continue For
                    Dim existsDst As Boolean = Directory.Exists(dst)
                    plan.Add(New StageChangePreviewItem() With {
                        .DateKey = leaf,
                        .RootLabel = rootLabel,
                        .BeforeText = leaf,
                        .AfterText = Path.Combine(expectedSub, leaf),
                        .SourcePath = topDir,
                        .TargetPath = dst,
                        .CanExecute = True,
                        .Note = If(existsDst, "統合移動予定（移動先既存あり）", "移動予定")
                    })
                Next
            Next
            Return plan
        End Function

        Public Shared Function FixArchivePeriods(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As Integer
            If cfg Is Nothing Then Return 0
            Dim fixedCount As Integer = 0
            For Each archRoot In New String() {cfg.DevelopedArchiveRoot, cfg.ImportArchiveRoot, cfg.RawArchiveRoot}
                If String.IsNullOrWhiteSpace(archRoot) OrElse Not Directory.Exists(archRoot) Then Continue For
                For Each topDir In SafeGetDirs(archRoot)
                    Dim leaf As String = Path.GetFileName(topDir)
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                    If Not dt.HasValue Then Continue For
                    Dim expectedSub As String = ConfigService.GetArchiveSubPathForDate(dt.Value, cfg)
                    Dim dst As String = Path.Combine(archRoot, expectedSub, leaf)
                    If MoveDirectorySafe(topDir, dst) Then
                        fixedCount += 1
                        If progressLog IsNot Nothing Then progressLog("アーカイブ整理: " & topDir & " -> " & dst)
                    End If
                Next
            Next
            Return fixedCount
        End Function

        Public Shared Function MoveDirectorySafe(srcDir As String, dstDir As String) As Boolean
            If String.IsNullOrWhiteSpace(srcDir) OrElse String.IsNullOrWhiteSpace(dstDir) Then Return False
            If Not Directory.Exists(srcDir) Then Return False
            If String.Equals(srcDir.TrimEnd("\"c), dstDir.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then Return False

            Dim dstParent As String = Path.GetDirectoryName(dstDir)
            If Not String.IsNullOrWhiteSpace(dstParent) AndAlso Not Directory.Exists(dstParent) Then
                Directory.CreateDirectory(dstParent)
            End If

            Dim sameRoot As Boolean = String.Equals(Path.GetPathRoot(srcDir), Path.GetPathRoot(dstDir), StringComparison.OrdinalIgnoreCase)
            If sameRoot AndAlso Not Directory.Exists(dstDir) Then
                Directory.Move(srcDir, dstDir)
                Return True
            End If

            CopyDirectoryRecursive(srcDir, dstDir)
            FolderInfoTipService.ClearAttributesRecursive(srcDir)
            Directory.Delete(srcDir, True)
            Return True
        End Function

        Public Shared Sub CopyDirectoryRecursive(srcDir As String, dstDir As String)
            If Not Directory.Exists(dstDir) Then Directory.CreateDirectory(dstDir)
            Dim copiedDesktopIni As Boolean = False
            For Each filePath In Directory.GetFiles(srcDir)
                Dim fileName As String = Path.GetFileName(filePath)
                Dim dstFile As String = Path.Combine(dstDir, fileName)
                If File.Exists(dstFile) Then
                    Try
                        File.SetAttributes(dstFile, FileAttributes.Normal)
                    Catch
                    End Try
                End If
                File.Copy(filePath, dstFile, True)
                If String.Equals(fileName, FolderInfoTipService.DesktopIniFileName, StringComparison.OrdinalIgnoreCase) Then
                    copiedDesktopIni = True
                    Try
                        File.SetAttributes(dstFile, FileAttributes.Hidden Or FileAttributes.System)
                    Catch
                    End Try
                End If
            Next
            If copiedDesktopIni Then
                Try
                    Dim dirAttr As FileAttributes = File.GetAttributes(dstDir)
                    If (dirAttr And FileAttributes.ReadOnly) = 0 Then
                        File.SetAttributes(dstDir, dirAttr Or FileAttributes.ReadOnly)
                    End If
                Catch
                End Try
            End If
            For Each subDir In Directory.GetDirectories(srcDir)
                CopyDirectoryRecursive(subDir, Path.Combine(dstDir, Path.GetFileName(subDir)))
            Next
        End Sub

        Private Shared Sub CollectDateKeys(rootPath As String, isArchive As Boolean, target As HashSet(Of String))
            If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Return
            For Each d In SafeGetDirs(rootPath)
                Dim n As String = Path.GetFileName(d)
                If ConfigService.IsDateFolderName(n) Then target.Add(n)
            Next
        End Sub

        Private Shared Sub ScanRootIntoStage(rootPath As String, isArchive As Boolean, kind As String, stage As PhotoStage, map As Dictionary(Of String, StageDateRecord), excludeDates As HashSet(Of String))
            If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Return

            Dim basePairs As New List(Of Tuple(Of String, String, String))()
            If isArchive Then
                For Each yearDir In SafeGetDirs(rootPath)
                    Dim yn As String = Path.GetFileName(yearDir)
                    If Regex.IsMatch(yn, "^\d{4}年$") Then
                        For Each pDir In SafeGetDirs(yearDir)
                            Dim pn As String = Path.GetFileName(pDir)
                            If Regex.IsMatch(pn, "^\d+期$") Then
                                basePairs.Add(Tuple.Create(pDir, yn, pn))
                            End If
                        Next
                    ElseIf ConfigService.IsDateFolderName(yn) Then
                        basePairs.Add(Tuple.Create(rootPath, "", ""))
                        Exit For
                    End If
                Next
            Else
                basePairs.Add(Tuple.Create(rootPath, "", ""))
            End If

            For Each bp In basePairs
                For Each dateDir In SafeGetDirs(bp.Item1)
                    Dim dateKey As String = Path.GetFileName(dateDir)
                    If Not ConfigService.IsDateFolderName(dateKey) Then Continue For
                    If stage = PhotoStage.Completed AndAlso excludeDates.Contains(dateKey) Then Continue For

                    Dim rec As StageDateRecord = Nothing
                    If Not map.TryGetValue(dateKey, rec) Then
                        Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(dateKey)
                        rec = New StageDateRecord() With {
                            .DateKey = dateKey,
                            .YearText = If(Not String.IsNullOrWhiteSpace(bp.Item2), bp.Item2, If(dt.HasValue, dt.Value.Year.ToString() & "年", "")),
                            .PeriodText = bp.Item3,
                            .Stage = stage
                        }
                        map(dateKey) = rec
                    End If

                    Select Case kind
                        Case "Import" : If String.IsNullOrWhiteSpace(rec.ImportPath) Then rec.ImportPath = dateDir
                        Case "Raw" : If String.IsNullOrWhiteSpace(rec.RawPath) Then rec.RawPath = dateDir
                        Case "Dev" : If String.IsNullOrWhiteSpace(rec.DevPath) Then rec.DevPath = dateDir
                    End Select
                Next
            Next
        End Sub

        Private Shared Sub EvaluateSubfolderStatus(rec As StageDateRecord)
            Dim devSubs As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath) Then
                Dim dirs As String() = SafeGetDirs(rec.DevPath)
                rec.SubFolderCount = dirs.Length
                For Each d In dirs
                    Dim n As String = Path.GetFileName(d)
                    Dim p As String = ExtractNumericPrefix(n)
                    If Not String.IsNullOrWhiteSpace(p) AndAlso Not devSubs.ContainsKey(p) Then devSubs(p) = n
                Next
            End If

            Dim mismatches As New List(Of String)()
            For Each otherRoot In New String() {rec.ImportPath, rec.RawPath}
                If String.IsNullOrWhiteSpace(otherRoot) OrElse Not Directory.Exists(otherRoot) Then Continue For
                Dim dirs As String() = SafeGetDirs(otherRoot)
                If rec.SubFolderCount = 0 Then rec.SubFolderCount = dirs.Length
                For Each d In dirs
                    Dim n As String = Path.GetFileName(d)
                    Dim p As String = ExtractNumericPrefix(n)
                    Dim expected As String = Nothing
                    If Not String.IsNullOrWhiteSpace(p) AndAlso devSubs.TryGetValue(p, expected) AndAlso Not String.Equals(n, expected, StringComparison.OrdinalIgnoreCase) Then
                        mismatches.Add(n & " ≠ " & expected)
                    End If
                Next
            Next

            rec.MismatchCount = mismatches.Count
            rec.MismatchDetail = String.Join(", ", mismatches)
            Dim flags As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(rec.ImportPath) Then flags.Add("取込")
            If Not String.IsNullOrWhiteSpace(rec.RawPath) Then flags.Add("RAW")
            If Not String.IsNullOrWhiteSpace(rec.DevPath) Then flags.Add("現像後")
            rec.StatusSummary = String.Join(" / ", flags)

            Dim events As List(Of String) = CollectEventNamesForDate(rec.DevPath, rec.ImportPath)
            rec.EventNames = events
            rec.EventSummary = String.Join(" / ", events)
        End Sub

        Private Shared ReadOnly EventTagPrefixes As String() = {
            "【催事・場所名】",
            "【イベント名】",
            "【イベント・場所名】",
            "【イベント・場所】",
            "【催事名】",
            "【スタジオ名】",
            "【併せ名】",
            "【場所名】",
            "【撮影場所】",
            "【場所】",
            "【イベント】",
            "【催事・場扅名】",
            "【場扅】"
        }

        ''' <summary>
        ''' 撮影日フォルダ（現像後優先・取込元補完）の直下および子フォルダからイベント・場所名を重複なく収集
        ''' </summary>
        Public Shared Function CollectEventNamesForDate(devPath As String, importPath As String) As List(Of String)
            Dim names As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim addName As Action(Of String) =
                Sub(rawVal As String)
                    Dim v As String = If(rawVal, "").Trim()
                    If String.IsNullOrWhiteSpace(v) Then Return
                    If v = "-" OrElse v = "—" OrElse v = "未設定" OrElse v = "（未設定）" OrElse v = "なし" Then Return
                    If seen.Add(v) Then names.Add(v)
                End Sub

            Dim roots As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(devPath) AndAlso Directory.Exists(devPath) Then roots.Add(devPath)
            If Not String.IsNullOrWhiteSpace(importPath) AndAlso Directory.Exists(importPath) AndAlso
               Not roots.Contains(importPath, StringComparer.OrdinalIgnoreCase) Then
                roots.Add(importPath)
            End If

            ' 1. scene.txt / event.txt を優先スキャン（日付直下 → 1階層目の子フォルダ昇順）
            For Each rootDir In roots
                addName(TryReadEventNameFromFile(Path.Combine(rootDir, SceneService.SceneFileName), True))
                addName(TryReadEventNameFromFile(Path.Combine(rootDir, "event.txt"), True))

                Dim subDirs As String() = SafeGetDirs(rootDir)
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase)
                For Each subDir In subDirs
                    addName(TryReadEventNameFromFile(Path.Combine(subDir, SceneService.SceneFileName), True))
                    addName(TryReadEventNameFromFile(Path.Combine(subDir, "event.txt"), True))
                Next
            Next

            ' 2. 写真情報.txt から補完スキャン（scene.txt 未作成や子フォルダ個別イベントを拾う）
            For Each rootDir In roots
                addName(TryReadEventNameFromFile(Path.Combine(rootDir, PhotoInfoService.PhotoInfoFileName), False))

                Dim subDirs As String() = SafeGetDirs(rootDir)
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase)
                For Each subDir In subDirs
                    addName(TryReadEventNameFromFile(Path.Combine(subDir, PhotoInfoService.PhotoInfoFileName), False))
                Next
            Next

            Return names
        End Function

        Private Shared Function TryReadEventNameFromFile(filePath As String, allowPlainLineFallback As Boolean) As String
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return ""
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(filePath)
                If String.IsNullOrWhiteSpace(raw) Then Return ""
                Dim firstPlainLine As String = ""
                Dim hasAnyTag As Boolean = False

                For Each line In raw.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                    Dim t As String = line.Trim().TrimStart(ChrW(&HFEFF))
                    If String.IsNullOrWhiteSpace(t) Then Continue For

                    If t.StartsWith("【") Then
                        hasAnyTag = True
                        For Each prefix In EventTagPrefixes
                            If t.StartsWith(prefix, StringComparison.Ordinal) Then
                                Dim val As String = t.Substring(prefix.Length).Trim()
                                If Not String.IsNullOrWhiteSpace(val) Then Return val
                            End If
                        Next
                    ElseIf allowPlainLineFallback AndAlso String.IsNullOrWhiteSpace(firstPlainLine) Then
                        If Not t.StartsWith("#") AndAlso Not t.StartsWith("=") Then
                            firstPlainLine = t
                        End If
                    End If
                Next

                If allowPlainLineFallback AndAlso Not hasAnyTag AndAlso Not String.IsNullOrWhiteSpace(firstPlainLine) Then
                    Return firstPlainLine
                End If
            Catch
            End Try
            Return ""
        End Function

        Private Shared Function ExtractNumericPrefix(folderName As String) As String
            Dim m As Match = Regex.Match(If(folderName, ""), "^(\d{2,3})(?:[_\-\s]|$)")
            Return If(m.Success, m.Groups(1).Value, String.Empty)
        End Function

        Private Shared Function SafeGetDirs(dirPath As String) As String()
            Try
                Return Directory.GetDirectories(dirPath)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function
    End Class

End Namespace
