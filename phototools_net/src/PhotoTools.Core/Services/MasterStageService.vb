Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 MasterStageService.vb
'   作業用・完了後・長期アーカイブの各段階スキャン、段階間の一括移動、アーカイブ年/期振り分け、および3ルート間のフォルダ名ズレ・移動ズレ一括同期を担うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 管理段階移動（作業用→完了後→アーカイブ等）の事前プレビュー1件分。
    ''' </summary>
    Public Class StageChangePreviewItem
        Public Property DateKey As String = ""
        Public Property RootLabel As String = ""
        Public Property BeforeText As String = ""
        Public Property AfterText As String = ""
        Public Property SourcePath As String = ""
        Public Property TargetPath As String = ""
        Public Property Note As String = "実行可能"
        Public Property CanExecute As Boolean = True
        Public Property IsFileMove As Boolean = False
    End Class

    ''' <summary>
    ''' 長期アーカイブ・Move・進捗・写真情報（ArchiveMoveProgressInfo）を表すクラス。
    ''' </summary>
    Public Class ArchiveMoveProgressInfo
        Public Property Phase As String = ""
        Public Property DateIndex As Integer = 0
        Public Property TotalDates As Integer = 0
        Public Property CurrentDateKey As String = ""
        Public Property CurrentRootLabel As String = ""
        Public Property SourcePath As String = ""
        Public Property TargetPath As String = ""
        Public Property CurrentSubFolder As String = ""
        Public Property CurrentFileName As String = ""
        Public Property CurrentFileBytes As Long = 0
        Public Property CompletedFiles As Integer = 0
        Public Property TotalFiles As Integer = 0
        Public Property CompletedBytes As Long = 0
        Public Property TotalBytes As Long = 0
        Public Property TransferMode As String = ""
        Public Property StatusDetail As String = ""

        Public ReadOnly Property RemainingFiles As Integer
            Get
                Return Math.Max(0, TotalFiles - CompletedFiles)
            End Get
        End Property

        Public ReadOnly Property RemainingBytes As Long
            Get
                Return Math.Max(0L, TotalBytes - CompletedBytes)
            End Get
        End Property

        Public ReadOnly Property Percent As Double
            Get
                If String.Equals(Phase, "完了", StringComparison.Ordinal) Then Return 100.0
                If TotalBytes > 0L Then
                    Return Math.Min(100.0, Math.Max(0.0, (CDbl(CompletedBytes) * 100.0) / CDbl(TotalBytes)))
                End If
                If TotalFiles > 0 Then
                    Return Math.Min(100.0, Math.Max(0.0, (CDbl(CompletedFiles) * 100.0) / CDbl(TotalFiles)))
                End If
                Return 0.0
            End Get
        End Property
    End Class

    ''' <summary>
    ''' 作業用・完了後・長期アーカイブの各段階スキャン、段階間の一括移動、アーカイブ年/期振り分け、および3ルート間のフォルダ名ズレ・移動ズレ一括同期を担うサービス。
    ''' </summary>
    Public NotInheritable Class MasterStageService
        Private Shared ReadOnly SyncSidecarExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".xmp", ".ctg", ".aae", ".thm", ".dop", ".on1", ".cos"
        }

        ''' <summary>
        ''' Indexed・Sync・ファイル（IndexedSyncFile）を表すクラス。
        ''' </summary>
        Private Class IndexedSyncFile
            Public Property FullPath As String = ""
            Public Property FileName As String = ""
            Public Property CoreKey As String = ""
            Public Property ActualRelDir As String = ""
            Public Property VirtualRelDir As String = ""
            Public Property IsSidecar As Boolean = False
        End Class

        ''' <summary>
        ''' 静的ユーティリティクラス MasterStageService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Planned・ルート・Move（PlannedRootMove）を表すクラス。
        ''' </summary>
        Private Class PlannedRootMove
            Public Property DateIndex As Integer
            Public Property DateKey As String = ""
            Public Property RootLabel As String = ""
            Public Property SourceDir As String = ""
            Public Property DestDir As String = ""
            Public Property FileCount As Integer = 0
            Public Property TotalBytes As Long = 0
        End Class

        ''' <summary>
        ''' 長期アーカイブ・Move・進捗・Tracker（ArchiveMoveProgressTracker）を表すクラス。
        ''' </summary>
        Private Class ArchiveMoveProgressTracker
            Private ReadOnly _callback As Action(Of ArchiveMoveProgressInfo)
            Private _lastEmitTick As Long = 0

            Public Property Phase As String = ""
            Public Property DateIndex As Integer = 0
            Public Property TotalDates As Integer = 0
            Public Property CurrentDateKey As String = ""
            Public Property CurrentRootLabel As String = ""
            Public Property SourcePath As String = ""
            Public Property TargetPath As String = ""
            Public Property CurrentSubFolder As String = ""
            Public Property CurrentFileName As String = ""
            Public Property CurrentFileBytes As Long = 0
            Public Property CompletedFiles As Integer = 0
            Public Property TotalFiles As Integer = 0
            Public Property CompletedBytes As Long = 0
            Public Property TotalBytes As Long = 0
            Public Property TransferMode As String = ""
            Public Property StatusDetail As String = ""

            ''' <summary>
            ''' ArchiveMoveProgressTracker のインスタンスを初期化する（引数: callback）。
            ''' </summary>
            Public Sub New(callback As Action(Of ArchiveMoveProgressInfo))
                _callback = callback
            End Sub

            ''' <summary>
            ''' Emitに関する処理を実行する。
            ''' </summary>
            Public Sub Emit(Optional force As Boolean = False)
                If _callback Is Nothing Then Return
                Dim nowTick As Long = Environment.TickCount64
                If Not force AndAlso (nowTick - _lastEmitTick) < 90L Then Return
                _lastEmitTick = nowTick
                _callback(New ArchiveMoveProgressInfo() With {
                    .Phase = Phase,
                    .DateIndex = DateIndex,
                    .TotalDates = TotalDates,
                    .CurrentDateKey = CurrentDateKey,
                    .CurrentRootLabel = CurrentRootLabel,
                    .SourcePath = SourcePath,
                    .TargetPath = TargetPath,
                    .CurrentSubFolder = CurrentSubFolder,
                    .CurrentFileName = CurrentFileName,
                    .CurrentFileBytes = CurrentFileBytes,
                    .CompletedFiles = CompletedFiles,
                    .TotalFiles = TotalFiles,
                    .CompletedBytes = CompletedBytes,
                    .TotalBytes = TotalBytes,
                    .TransferMode = TransferMode,
                    .StatusDetail = StatusDetail
                })
            End Sub
        End Class

        ''' <summary>
        ''' 管理段階についてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Public Shared Function ScanStage(stage As PhotoStage, cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As List(Of StageDateRecord)
            Dim result As New List(Of StageDateRecord)()
            If cfg Is Nothing Then Return result
            If stage = PhotoStage.Working AndAlso Not cfg.IsWorkingStageEnabled Then Return result
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If stage = PhotoStage.Archive AndAlso Not cfg.EnableArchiveWorkflow Then Return result

            Dim map As New Dictionary(Of String, StageDateRecord)(StringComparer.OrdinalIgnoreCase)

            ' Working の日付セットを控えて Completed で重複除外する（配布モードでは作業用段階なしのため除外しない）
            Dim workingDates As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If stage = PhotoStage.Completed AndAlso cfg.IsWorkingStageEnabled Then
                CollectDateKeys(cfg.ImportRoot2, False, workingDates)
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableRawWorkflow Then
                    CollectDateKeys(cfg.RawSaveRoot2, False, workingDates)
                End If
            End If

            Select Case stage
                Case PhotoStage.Working
                    ScanRootIntoStage(cfg.ImportRoot2, False, "Import", stage, map, workingDates)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If cfg.EnableRawWorkflow Then
                        ScanRootIntoStage(cfg.RawSaveRoot2, False, "Raw", stage, map, workingDates)
                    End If
                    ' 現像後は DevelopedRoot を参照（作業中日付が存在する行にのみ紐付け）
                    If cfg.EnableDevelopWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then
                        For Each kv In map
                            Dim devCand As String = Path.Combine(cfg.DevelopedRoot, kv.Key)
                            If Directory.Exists(devCand) Then kv.Value.DevPath = devCand
                        Next
                    End If

                Case PhotoStage.Completed
                    ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                    If cfg.EnableDevelopWorkflow Then
                        ScanRootIntoStage(cfg.DevelopedRoot, False, "Dev", stage, map, workingDates)
                    End If
                    ScanRootIntoStage(cfg.ImportRoot1, False, "Import", stage, map, workingDates)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If cfg.EnableRawWorkflow Then
                        ScanRootIntoStage(cfg.RawSaveRoot, False, "Raw", stage, map, workingDates)
                    End If

                Case PhotoStage.Archive
                    ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                    If cfg.EnableDevelopWorkflow Then
                        ScanRootIntoStage(cfg.DevelopedArchiveRoot, True, "Dev", stage, map, workingDates)
                    End If
                    ScanRootIntoStage(cfg.ImportArchiveRoot, True, "Import", stage, map, workingDates)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If cfg.EnableRawWorkflow Then
                        ScanRootIntoStage(cfg.RawArchiveRoot, True, "Raw", stage, map, workingDates)
                    End If
            End Select

            For Each rec In map.Values.OrderByDescending(Function(x) x.DateKey, StringComparer.OrdinalIgnoreCase)
                EvaluateSubfolderStatus(rec, cfg)
                result.Add(rec)
            Next

            If progressLog IsNot Nothing Then
                progressLog(String.Format("[{0}] スキャン完了: {1} 日付フォルダ", stage, result.Count))
            End If
            Return result
        End Function

        ''' <summary>
        ''' 撮影日・レコードについてファイルまたはフォルダを移動する。
        ''' </summary>
        Public Shared Function MoveDateRecord(rec As StageDateRecord,
                                              targetStage As PhotoStage,
                                              cfg As AppConfig,
                                              Optional progressLog As Action(Of String) = Nothing,
                                              Optional progressCallback As Action(Of ArchiveMoveProgressInfo) = Nothing,
                                              Optional cancelCheck As Func(Of Boolean) = Nothing) As Integer
            If rec Is Nothing OrElse cfg Is Nothing Then Return 0
            Dim list As New List(Of StageDateRecord)() From {rec}
            Return MoveDateRecordsWithProgress(list, targetStage, cfg, progressLog, progressCallback, cancelCheck)
        End Function

        ''' <summary>
        ''' 撮影日・Records・進捗についてファイルまたはフォルダを移動する。
        ''' </summary>
        Public Shared Function MoveDateRecordsWithProgress(records As IList(Of StageDateRecord),
                                                           targetStage As PhotoStage,
                                                           cfg As AppConfig,
                                                           Optional progressLog As Action(Of String) = Nothing,
                                                           Optional progressCallback As Action(Of ArchiveMoveProgressInfo) = Nothing,
                                                           Optional cancelCheck As Func(Of Boolean) = Nothing) As Integer
            If records Is Nothing OrElse records.Count = 0 OrElse cfg Is Nothing Then Return 0
            If targetStage = PhotoStage.Working AndAlso Not cfg.IsWorkingStageEnabled Then Return 0
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If targetStage = PhotoStage.Archive AndAlso Not cfg.EnableArchiveWorkflow Then Return 0

            Dim validRecords As List(Of StageDateRecord) = records.Where(Function(r) r IsNot Nothing).ToList()
            If validRecords.Count = 0 Then Return 0

            Dim tracker As New ArchiveMoveProgressTracker(progressCallback) With {
                .Phase = "事前スキャン中",
                .TotalDates = validRecords.Count,
                .StatusDetail = "移動対象のファイル数と容量を集計しています..."
            }
            tracker.Emit(force:=True)

            ' 1) 全対象日付・全ルートの移動計画とファイル数・容量を事前集計
            Dim perDatePlans As New List(Of Tuple(Of StageDateRecord, String, String, String, List(Of PlannedRootMove)))()
            For i As Integer = 0 To validRecords.Count - 1
                ThrowIfCancelled(cancelCheck)
                Dim rec As StageDateRecord = validRecords(i)
                Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(rec.DateKey)
                Dim periodSub As String = If(dt.HasValue, ConfigService.GetArchiveSubPathForDate(dt.Value, cfg), DateTime.Now.Year.ToString() & "年\1期")

                Dim dstImpBase As String = ""
                Dim dstRawBase As String = ""
                Dim dstDevBase As String = ""
                Select Case targetStage
                    Case PhotoStage.Working
                        dstImpBase = cfg.ImportRoot2
                        dstRawBase = If(cfg.EnableRawWorkflow, cfg.RawSaveRoot2, "")
                        dstDevBase = If(cfg.EnableDevelopWorkflow, cfg.DevelopedRoot, "")
                    Case PhotoStage.Completed
                        dstImpBase = cfg.ImportRoot1
                        dstRawBase = If(cfg.EnableRawWorkflow, cfg.RawSaveRoot, "")
                        dstDevBase = If(cfg.EnableDevelopWorkflow, cfg.DevelopedRoot, "")
                    Case PhotoStage.Archive
                        dstImpBase = If(Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot), Path.Combine(cfg.ImportArchiveRoot, periodSub), "")
                        dstRawBase = If(cfg.EnableRawWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.RawArchiveRoot), Path.Combine(cfg.RawArchiveRoot, periodSub), "")
                        dstDevBase = If(cfg.EnableDevelopWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.DevelopedArchiveRoot), Path.Combine(cfg.DevelopedArchiveRoot, periodSub), "")
                End Select

                Dim rootMoves As New List(Of PlannedRootMove)()
                AddPlannedMoveIfNeeded(rootMoves, i + 1, rec.DateKey, "取込元", rec.ImportPath, dstImpBase)
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableRawWorkflow Then
                    AddPlannedMoveIfNeeded(rootMoves, i + 1, rec.DateKey, "RAW", rec.RawPath, dstRawBase)
                End If
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If cfg.EnableDevelopWorkflow Then
                    AddPlannedMoveIfNeeded(rootMoves, i + 1, rec.DateKey, "現像後", rec.DevPath, dstDevBase)
                End If

                For Each pm In rootMoves
                    ThrowIfCancelled(cancelCheck)
                    tracker.DateIndex = pm.DateIndex
                    tracker.CurrentDateKey = pm.DateKey
                    tracker.CurrentRootLabel = pm.RootLabel
                    tracker.SourcePath = pm.SourceDir
                    tracker.TargetPath = pm.DestDir
                    tracker.StatusDetail = String.Format("[{0}] {1} のファイル数を集計中...", pm.DateKey, pm.RootLabel)
                    tracker.Emit(force:=False)

                    Dim fCnt As Integer = 0
                    Dim fBytes As Long = 0
                    ScanDirectoryStats(pm.SourceDir, fCnt, fBytes, cancelCheck)
                    pm.FileCount = fCnt
                    pm.TotalBytes = fBytes
                    tracker.TotalFiles += fCnt
                    tracker.TotalBytes += fBytes
                Next

                perDatePlans.Add(Tuple.Create(rec, dstImpBase, dstRawBase, dstDevBase, rootMoves))
            Next

            tracker.Phase = "移動開始"
            tracker.CurrentSubFolder = ""
            tracker.CurrentFileName = ""
            tracker.StatusDetail = String.Format("対象: {0} 日付 / 計 {1:#,0} ファイル ({2})", validRecords.Count, tracker.TotalFiles, FormatByteSize(tracker.TotalBytes))
            tracker.Emit(force:=True)
            If progressLog IsNot Nothing Then
                progressLog(String.Format("アーカイブ移動開始: {0} 日付 / 計 {1:#,0} ファイル ({2})", validRecords.Count, tracker.TotalFiles, FormatByteSize(tracker.TotalBytes)))
            End If

            ' 2) 日付・ルート単位で移動を実行
            Dim totalMovedRoots As Integer = 0
            For Each entry In perDatePlans
                ThrowIfCancelled(cancelCheck)
                Dim rec As StageDateRecord = entry.Item1
                Dim dstImpBase As String = entry.Item2
                Dim dstRawBase As String = entry.Item3
                Dim dstDevBase As String = entry.Item4
                Dim rootMoves As List(Of PlannedRootMove) = entry.Item5

                Dim movedRootsForDate As Integer = 0
                For Each pm In rootMoves
                    ThrowIfCancelled(cancelCheck)
                    tracker.Phase = "移動中"
                    tracker.DateIndex = pm.DateIndex
                    tracker.CurrentDateKey = pm.DateKey
                    tracker.CurrentRootLabel = pm.RootLabel
                    tracker.SourcePath = pm.SourceDir
                    tracker.TargetPath = pm.DestDir
                    tracker.CurrentSubFolder = ""
                    tracker.CurrentFileName = ""
                    tracker.CurrentFileBytes = 0
                    tracker.StatusDetail = String.Format("[{0}] {1} を移動しています...", pm.DateKey, pm.RootLabel)
                    tracker.Emit(force:=True)

                    If MoveDirectoryWithTracker(pm.SourceDir, pm.DestDir, pm.FileCount, pm.TotalBytes, tracker, cancelCheck) Then
                        movedRootsForDate += 1
                        totalMovedRoots += 1
                        If progressLog IsNot Nothing Then
                            progressLog(String.Format("{0}移動完了: {1} -> {2} ({3:#,0} ファイル)", pm.RootLabel, pm.SourceDir, pm.DestDir, pm.FileCount))
                        End If
                    End If
                Next

                If movedRootsForDate > 0 Then
                    tracker.Phase = "DB・台帳を更新中"
                    tracker.CurrentDateKey = rec.DateKey
                    tracker.CurrentRootLabel = "SQLite DB / Excel台帳"
                    tracker.CurrentSubFolder = ""
                    tracker.CurrentFileName = ""
                    tracker.TransferMode = "パス同期"
                    tracker.StatusDetail = String.Format("[{0}] SQLite DB と Excel台帳のパスを更新中...", rec.DateKey)
                    tracker.Emit(force:=True)

                    Dim movedImpBase As String = If(Not String.IsNullOrWhiteSpace(rec.ImportPath), dstImpBase, "")
                    Dim movedDevBase As String = If(Not String.IsNullOrWhiteSpace(rec.DevPath), dstDevBase, "")
                    Dim movedRawBase As String = If(Not String.IsNullOrWhiteSpace(rec.RawPath), dstRawBase, "")
                    SqliteDbService.UpdateStageAndPathsAfterMove(rec.DateKey, targetStage, movedImpBase, movedDevBase, movedRawBase, cfg)
                    HybridSyncService.MarkExcelSyncPending(cfg, True)
                    HybridSyncService.ScheduleBackgroundExcelSync(cfg, delayMs:=3000)
                End If
            Next

            tracker.Phase = "完了"
            tracker.CurrentSubFolder = ""
            tracker.CurrentFileName = ""
            tracker.CompletedFiles = tracker.TotalFiles
            tracker.CompletedBytes = tracker.TotalBytes
            tracker.StatusDetail = String.Format("すべての移動が完了しました（{0} 日付 / {1} ルート / {2:#,0} ファイル）", validRecords.Count, totalMovedRoots, tracker.TotalFiles)
            tracker.Emit(force:=True)

            Return totalMovedRoots
        End Function

        ''' <summary>
        ''' Planned・Move・Neededについて項目を追加する。
        ''' </summary>
        Private Shared Sub AddPlannedMoveIfNeeded(list As List(Of PlannedRootMove), dateIndex As Integer, dateKey As String, rootLabel As String, srcDir As String, dstBase As String)
            If String.IsNullOrWhiteSpace(srcDir) OrElse String.IsNullOrWhiteSpace(dstBase) Then Return
            If Not Directory.Exists(srcDir) Then Return
            Dim dstDir As String = Path.Combine(dstBase, dateKey)
            If String.Equals(srcDir.TrimEnd("\"c), dstDir.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then Return
            list.Add(New PlannedRootMove() With {
                .DateIndex = dateIndex,
                .DateKey = dateKey,
                .RootLabel = rootLabel,
                .SourceDir = srcDir,
                .DestDir = dstDir
            })
        End Sub

        ''' <summary>
        ''' 指定日付のフォルダ名ズレ＆ファイル移動同期プレビュー一覧を作成（ディスク変更なし）
        ''' 現像後がある場合は現像後に準拠し、現像後がない場合は RAW に準拠する。
        ''' </summary>
        Public Shared Function PreviewSubfolderNameSync(rec As StageDateRecord,
                                                        Optional cfg As AppConfig = Nothing) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            If rec Is Nothing Then Return plan
            Dim effCfg As AppConfig = If(cfg, New AppConfig())

            Dim impRenameMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim rawRenameMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            AppendSubfolderRenamePlan(rec, plan, impRenameMap, rawRenameMap)
            AppendFileMoveSyncPlan(rec, effCfg, plan, impRenameMap, rawRenameMap)

            Return plan
        End Function

        ''' <summary>
        ''' 全3段階のフォルダ名ズレ＆ファイル移動一括同期プレビュー一覧を作成（ディスク変更なし）
        ''' </summary>
        Public Shared Function PreviewAllSubfolderNameSync(cfg As AppConfig) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            If cfg Is Nothing OrElse Not cfg.CanSyncAcrossRoots Then Return plan
            Dim stages As New List(Of PhotoStage)()
            If cfg.IsWorkingStageEnabled Then stages.Add(PhotoStage.Working)
            stages.Add(PhotoStage.Completed)
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableArchiveWorkflow Then stages.Add(PhotoStage.Archive)
            For Each st In stages
                For Each rec In ScanStage(st, cfg)
                    plan.AddRange(PreviewSubfolderNameSync(rec, cfg))
                Next
            Next
            Return plan
        End Function

        ''' <summary>
        ''' 現像後優先（現像後がない場合はRAW優先）で、取込元・RAWのフォルダ名ズレとファイル移動を自動同期
        ''' </summary>
        Public Shared Function SyncSubfolderNamesForDate(rec As StageDateRecord,
                                                         Optional progressLog As Action(Of String) = Nothing,
                                                         Optional cfg As AppConfig = Nothing) As Integer
            If rec Is Nothing Then Return 0
            Dim effCfg As AppConfig = If(cfg, New AppConfig())

            ' 1) フォルダ名ズレ同期を先に実行（現像後優先・現像後なし時はRAW優先）
            Dim folderPlan As New List(Of StageChangePreviewItem)()
            Dim dummyImpMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            Dim dummyRawMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            AppendSubfolderRenamePlan(rec, folderPlan, dummyImpMap, dummyRawMap)

            Dim changedCount As Integer = 0
            For Each it In folderPlan
                If Not it.CanExecute Then Continue For
                If Directory.Exists(it.SourcePath) AndAlso Not Directory.Exists(it.TargetPath) Then
                    Directory.Move(it.SourcePath, it.TargetPath)
                    changedCount += 1
                    If progressLog IsNot Nothing Then
                        progressLog(String.Format("名ズレ同期 ({0}): {1} -> {2}", it.RootLabel, it.BeforeText, it.AfterText))
                    End If
                End If
            Next

            ' 2) フォルダ名同期後の最新ディレクトリ構成でファイル移動同期を実行
            Dim filePlan As New List(Of StageChangePreviewItem)()
            AppendFileMoveSyncPlan(rec, effCfg, filePlan, Nothing, Nothing)

            For Each it In filePlan
                If Not it.CanExecute Then Continue For
                If Not File.Exists(it.SourcePath) OrElse File.Exists(it.TargetPath) Then Continue For
                Dim dstDir As String = Path.GetDirectoryName(it.TargetPath)
                If Not String.IsNullOrWhiteSpace(dstDir) AndAlso Not Directory.Exists(dstDir) Then
                    Directory.CreateDirectory(dstDir)
                End If
                File.Move(it.SourcePath, it.TargetPath)
                changedCount += 1
                If progressLog IsNot Nothing Then
                    progressLog(String.Format("ファイル移動同期 ({0}): {1} -> {2}", it.RootLabel, it.BeforeText, it.AfterText))
                End If
            Next

            Return changedCount
        End Function

        ''' <summary>
        ''' マスター管理・サブフォルダ・名称・Mapsについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Sub BuildMasterSubfolderNameMaps(rec As StageDateRecord,
                                                        ByRef devSubs As Dictionary(Of String, String),
                                                        ByRef rawSubs As Dictionary(Of String, String))
            devSubs = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            rawSubs = New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

            If Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath) Then
                For Each d In SafeGetDirs(rec.DevPath)
                    Dim name As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(name)
                    If Not String.IsNullOrWhiteSpace(prefix) AndAlso Not devSubs.ContainsKey(prefix) Then
                        devSubs(prefix) = name
                    End If
                Next
            End If

            If Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath) Then
                For Each d In SafeGetDirs(rec.RawPath)
                    Dim name As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(name)
                    If Not String.IsNullOrWhiteSpace(prefix) AndAlso Not rawSubs.ContainsKey(prefix) Then
                        rawSubs(prefix) = name
                    End If
                Next
            End If
        End Sub

        ''' <summary>
        ''' サブフォルダ・リネーム・変更計画について末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendSubfolderRenamePlan(rec As StageDateRecord,
                                                     plan As List(Of StageChangePreviewItem),
                                                     impRenameMap As Dictionary(Of String, String),
                                                     rawRenameMap As Dictionary(Of String, String))
            Dim devSubs As Dictionary(Of String, String) = Nothing
            Dim rawSubs As Dictionary(Of String, String) = Nothing
            BuildMasterSubfolderNameMaps(rec, devSubs, rawSubs)

            ' RAW は現像後が存在する場合のみ現像後に準拠してリネーム
            If devSubs.Count > 0 AndAlso Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath) Then
                For Each d In SafeGetDirs(rec.RawPath)
                    Dim curName As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(curName)
                    Dim expectedName As String = Nothing
                    If Not String.IsNullOrWhiteSpace(prefix) AndAlso devSubs.TryGetValue(prefix, expectedName) Then
                        If Not String.Equals(curName, expectedName, StringComparison.OrdinalIgnoreCase) Then
                            Dim dst As String = Path.Combine(rec.RawPath, expectedName)
                            Dim collision As Boolean = Directory.Exists(dst)
                            plan.Add(New StageChangePreviewItem() With {
                                .DateKey = rec.DateKey,
                                .RootLabel = "RAW (フォルダ名)",
                                .BeforeText = curName,
                                .AfterText = expectedName,
                                .SourcePath = d,
                                .TargetPath = dst,
                                .CanExecute = Not collision,
                                .IsFileMove = False,
                                .Note = If(collision, "スキップ（同名フォルダあり）", "リネーム予定（現像後に準拠）")
                            })
                            If Not collision AndAlso rawRenameMap IsNot Nothing Then
                                rawRenameMap(curName) = expectedName
                            End If
                        End If
                    End If
                Next
            End If

            ' 取込元は現像後がある場合は現像後に準拠、ない場合は RAW に準拠してリネーム
            If (devSubs.Count > 0 OrElse rawSubs.Count > 0) AndAlso Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath) Then
                For Each d In SafeGetDirs(rec.ImportPath)
                    Dim curName As String = Path.GetFileName(d)
                    Dim prefix As String = ExtractNumericPrefix(curName)
                    If String.IsNullOrWhiteSpace(prefix) Then Continue For

                    Dim expectedName As String = Nothing
                    Dim masterLabel As String = ""
                    If devSubs.TryGetValue(prefix, expectedName) Then
                        masterLabel = "現像後"
                    ElseIf rawSubs.TryGetValue(prefix, expectedName) Then
                        masterLabel = "RAW"
                    Else
                        Continue For
                    End If

                    If Not String.Equals(curName, expectedName, StringComparison.OrdinalIgnoreCase) Then
                        Dim dst As String = Path.Combine(rec.ImportPath, expectedName)
                        Dim collision As Boolean = Directory.Exists(dst)
                        plan.Add(New StageChangePreviewItem() With {
                            .DateKey = rec.DateKey,
                            .RootLabel = "取込元 (フォルダ名)",
                            .BeforeText = curName,
                            .AfterText = expectedName,
                            .SourcePath = d,
                            .TargetPath = dst,
                            .CanExecute = Not collision,
                            .IsFileMove = False,
                            .Note = If(collision, "スキップ（同名フォルダあり）", String.Format("リネーム予定（{0}に準拠）", masterLabel))
                        })
                        If Not collision AndAlso impRenameMap IsNot Nothing Then
                            impRenameMap(curName) = expectedName
                        End If
                    End If
                Next
            End If
        End Sub

        ''' <summary>
        ''' ファイル・Move・Sync・変更計画について末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendFileMoveSyncPlan(rec As StageDateRecord,
                                                  cfg As AppConfig,
                                                  plan As List(Of StageChangePreviewItem),
                                                  impRenameMap As Dictionary(Of String, String),
                                                  rawRenameMap As Dictionary(Of String, String))
            Dim hasDev As Boolean = Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath)
            Dim hasRaw As Boolean = Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath)
            Dim hasImp As Boolean = Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath)

            If Not hasDev AndAlso Not hasRaw Then Return
            If Not hasRaw AndAlso Not hasImp Then Return

            Dim devFiles As List(Of IndexedSyncFile) = If(hasDev, IndexRootSyncFiles(rec.DevPath, cfg, Nothing, includeRaw:=False, includeImage:=True), New List(Of IndexedSyncFile)())
            Dim rawFiles As List(Of IndexedSyncFile) = If(hasRaw, IndexRootSyncFiles(rec.RawPath, cfg, rawRenameMap, includeRaw:=True, includeImage:=True), New List(Of IndexedSyncFile)())
            Dim impFiles As List(Of IndexedSyncFile) = If(hasImp, IndexRootSyncFiles(rec.ImportPath, cfg, impRenameMap, includeRaw:=True, includeImage:=True), New List(Of IndexedSyncFile)())

            Dim devCoreToRels As Dictionary(Of String, HashSet(Of String)) = BuildCoreToSubfolderMap(devFiles)
            Dim rawCoreToRels As Dictionary(Of String, HashSet(Of String)) = BuildCoreToSubfolderMap(rawFiles)

            ' RAW 内のファイルを現像後に準拠して移動同期
            If hasDev AndAlso hasRaw AndAlso devCoreToRels.Count > 0 AndAlso rawFiles.Count > 0 Then
                PlanRootFileMoves(rec.DateKey, "RAW (ファイル移動)", rec.RawPath, rawFiles, devCoreToRels, Nothing, plan)
            End If

            ' 取込元内のファイルを現像後優先・現像後なし時は RAW に準拠して移動同期
            If hasImp AndAlso impFiles.Count > 0 AndAlso (devCoreToRels.Count > 0 OrElse rawCoreToRels.Count > 0) Then
                PlanRootFileMoves(rec.DateKey, "取込元 (ファイル移動)", rec.ImportPath, impFiles, devCoreToRels, rawCoreToRels, plan)
            End If
        End Sub

        ''' <summary>
        ''' インデックス・ルート・Sync・ファイル群に関する処理を実行する。
        ''' </summary>
        Private Shared Function IndexRootSyncFiles(rootPath As String,
                                                   cfg As AppConfig,
                                                   topRenameMap As Dictionary(Of String, String),
                                                   includeRaw As Boolean,
                                                   includeImage As Boolean) As List(Of IndexedSyncFile)
            Dim list As New List(Of IndexedSyncFile)()
            If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Return list

            Dim normRoot As String = rootPath.TrimEnd("\"c, "/"c)
            Dim queue As New Queue(Of String)()
            queue.Enqueue(normRoot)

            While queue.Count > 0
                Dim curDir As String = queue.Dequeue()
                Dim actualRel As String = If(curDir.Length > normRoot.Length, curDir.Substring(normRoot.Length).TrimStart("\"c, "/"c), "")
                Dim virtualRel As String = RemapRelativeDir(actualRel, topRenameMap)

                Try
                    For Each fp In Directory.GetFiles(curDir)
                        Dim fn As String = Path.GetFileName(fp)
                        If String.IsNullOrWhiteSpace(fn) Then Continue For
                        Dim ext As String = Path.GetExtension(fn)
                        If String.IsNullOrWhiteSpace(ext) Then Continue For

                        Dim isMedia As Boolean = (includeImage AndAlso cfg.IsImageExtension(ext)) OrElse
                                                 (includeRaw AndAlso cfg.IsRawExtension(ext))
                        Dim isSidecar As Boolean = Not isMedia AndAlso SyncSidecarExtensions.Contains(ext)
                        If Not isMedia AndAlso Not isSidecar Then Continue For

                        Dim coreKey As String = ResolveSyncCoreKey(fn, isSidecar)
                        If String.IsNullOrWhiteSpace(coreKey) Then Continue For

                        list.Add(New IndexedSyncFile() With {
                            .FullPath = fp,
                            .FileName = fn,
                            .CoreKey = coreKey,
                            .ActualRelDir = actualRel,
                            .VirtualRelDir = virtualRel,
                            .IsSidecar = isSidecar
                        })
                    Next
                Catch
                End Try

                For Each subDir In SafeGetDirs(curDir)
                    queue.Enqueue(subDir)
                Next
            End While

            Return list
        End Function

        ''' <summary>
        ''' Sync・コア・キーについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveSyncCoreKey(fileName As String, isSidecar As Boolean) As String
            If String.IsNullOrWhiteSpace(fileName) Then Return ""
            If isSidecar Then
                Dim stem As String = Path.GetFileNameWithoutExtension(fileName)
                Dim innerExt As String = Path.GetExtension(stem)
                If Not String.IsNullOrWhiteSpace(innerExt) Then
                    Return CanonNameNormalizer.GetCoreImageName(stem)
                End If
            End If
            Return CanonNameNormalizer.GetCoreImageName(fileName)
        End Function

        ''' <summary>
        ''' Remap・相対・ディレクトリに関する処理を実行する。
        ''' </summary>
        Private Shared Function RemapRelativeDir(relDir As String, topRenameMap As Dictionary(Of String, String)) As String
            If String.IsNullOrWhiteSpace(relDir) OrElse topRenameMap Is Nothing OrElse topRenameMap.Count = 0 Then
                Return If(relDir, "")
            End If
            Dim slashIdx As Integer = relDir.IndexOf("\"c)
            Dim firstSeg As String = If(slashIdx >= 0, relDir.Substring(0, slashIdx), relDir)
            Dim mapped As String = Nothing
            If topRenameMap.TryGetValue(firstSeg, mapped) AndAlso Not String.IsNullOrWhiteSpace(mapped) Then
                Return If(slashIdx >= 0, mapped & relDir.Substring(slashIdx), mapped)
            End If
            Return relDir
        End Function

        ''' <summary>
        ''' コア・サブフォルダ・マップについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildCoreToSubfolderMap(files As List(Of IndexedSyncFile)) As Dictionary(Of String, HashSet(Of String))
            Dim map As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)
            If files Is Nothing Then Return map
            For Each f In files
                If f.IsSidecar Then Continue For
                ' ルート直下（未仕分け・未振分）は誤った引き戻し防止のため基準配置から除外
                If String.IsNullOrWhiteSpace(f.VirtualRelDir) Then Continue For
                Dim relSet As HashSet(Of String) = Nothing
                If Not map.TryGetValue(f.CoreKey, relSet) Then
                    relSet = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    map(f.CoreKey) = relSet
                End If
                relSet.Add(f.VirtualRelDir)
            Next
            Return map
        End Function

        ''' <summary>
        ''' 変更計画・ルート・ファイル・Movesに関する処理を実行する。
        ''' </summary>
        Private Shared Sub PlanRootFileMoves(dateKey As String,
                                             rootLabel As String,
                                             rootPath As String,
                                             rootFiles As List(Of IndexedSyncFile),
                                             devCoreToRels As Dictionary(Of String, HashSet(Of String)),
                                             rawFallbackCoreToRels As Dictionary(Of String, HashSet(Of String)),
                                             plan As List(Of StageChangePreviewItem))
            Dim existingVirtualFiles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim mediaPresenceByDirAndCore As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each f In rootFiles
                existingVirtualFiles.Add(f.VirtualRelDir & "\" & f.FileName)
                If Not f.IsSidecar Then
                    mediaPresenceByDirAndCore.Add(f.ActualRelDir & "|" & f.CoreKey)
                End If
            Next

            Dim plannedDestKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each f In rootFiles
                If f.IsSidecar AndAlso Not mediaPresenceByDirAndCore.Contains(f.ActualRelDir & "|" & f.CoreKey) Then
                    Continue For
                End If

                Dim targetRel As String = ""
                Dim masterLabel As String = ""
                Dim resolved As Boolean = False

                Dim devSet As HashSet(Of String) = Nothing
                If devCoreToRels IsNot Nothing AndAlso devCoreToRels.TryGetValue(f.CoreKey, devSet) Then
                    If devSet.Count = 1 Then
                        targetRel = devSet.First()
                        masterLabel = "現像後"
                        resolved = True
                    Else
                        ' 現像後側で複数フォルダに重複配置されている場合は誤移動を避けるためスキップ
                        Continue For
                    End If
                ElseIf rawFallbackCoreToRels IsNot Nothing Then
                    Dim rawSet As HashSet(Of String) = Nothing
                    If rawFallbackCoreToRels.TryGetValue(f.CoreKey, rawSet) AndAlso rawSet.Count = 1 Then
                        targetRel = rawSet.First()
                        masterLabel = "RAW"
                        resolved = True
                    End If
                End If

                If Not resolved OrElse String.IsNullOrWhiteSpace(targetRel) Then Continue For
                If String.Equals(f.VirtualRelDir, targetRel, StringComparison.OrdinalIgnoreCase) Then Continue For

                Dim destKey As String = targetRel & "\" & f.FileName
                Dim collision As Boolean = existingVirtualFiles.Contains(destKey) OrElse Not plannedDestKeys.Add(destKey)
                Dim dstFullPath As String = Path.Combine(rootPath, targetRel, f.FileName)

                plan.Add(New StageChangePreviewItem() With {
                    .DateKey = dateKey,
                    .RootLabel = rootLabel,
                    .BeforeText = If(String.IsNullOrWhiteSpace(f.VirtualRelDir), "(直下)\" & f.FileName, f.VirtualRelDir & "\" & f.FileName),
                    .AfterText = targetRel & "\" & f.FileName,
                    .SourcePath = f.FullPath,
                    .TargetPath = dstFullPath,
                    .CanExecute = Not collision,
                    .IsFileMove = True,
                    .Note = If(collision, "スキップ（移動先に同名ファイルあり）", String.Format("移動予定（{0}に準拠）", masterLabel))
                })
            Next
        End Sub

        ''' <summary>
        ''' Diagnosticsについて処理を実行する。
        ''' </summary>
        Public Shared Function RunDiagnostics(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As List(Of DiagnosticIssue)
            Dim issues As New List(Of DiagnosticIssue)()
            If cfg Is Nothing Then Return issues

            Dim working As List(Of StageDateRecord) = If(cfg.IsWorkingStageEnabled, ScanStage(PhotoStage.Working, cfg, progressLog), New List(Of StageDateRecord)())
            Dim completed As List(Of StageDateRecord) = ScanStage(PhotoStage.Completed, cfg, progressLog)
            Dim archive As List(Of StageDateRecord) = If(cfg.EnableArchiveWorkflow, ScanStage(PhotoStage.Archive, cfg, progressLog), New List(Of StageDateRecord)())

            Dim workSet As New HashSet(Of String)(working.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)
            Dim compSet As New HashSet(Of String)(completed.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)
            Dim archSet As New HashSet(Of String)(archive.Select(Function(x) x.DateKey), StringComparer.OrdinalIgnoreCase)

            Dim workLabel As String = cfg.GetStageDisplayLabel(PhotoStage.Working)
            Dim compLabel As String = cfg.GetStageDisplayLabel(PhotoStage.Completed)
            Dim archLabel As String = cfg.GetStageDisplayLabel(PhotoStage.Archive)

            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableArchiveWorkflow Then
                For Each d In workSet.Intersect(archSet, StringComparer.OrdinalIgnoreCase)
                    issues.Add(New DiagnosticIssue() With {.Category = "ステージ重複", .DateKey = d, .Description = String.Format("{0}と{1}の双方に存在します。", workLabel, archLabel)})
                Next
                For Each d In compSet.Intersect(archSet, StringComparer.OrdinalIgnoreCase)
                    issues.Add(New DiagnosticIssue() With {.Category = "ステージ重複", .DateKey = d, .Description = String.Format("{0}と{1}の双方に存在します。", compLabel, archLabel)})
                Next
            End If

            If cfg.CanSyncAcrossRoots Then
                For Each rec In working.Concat(completed).Concat(archive)
                    If rec.MismatchCount > 0 Then
                        issues.Add(New DiagnosticIssue() With {
                            .Category = "フォルダ名・配置ズレ",
                            .DateKey = rec.DateKey,
                            .Description = rec.MismatchDetail,
                            .TargetPath = If(Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath), rec.DevPath, If(Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath), rec.RawPath, rec.ImportPath)),
                            .CanAutoFix = True
                        })
                    End If
                Next
            End If

            ' アーカイブ年\期仕分けズレ診断
            If cfg.EnableArchiveWorkflow Then
                Dim archRoots As New List(Of String)()
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If cfg.EnableDevelopWorkflow Then archRoots.Add(cfg.DevelopedArchiveRoot)
                archRoots.Add(cfg.ImportArchiveRoot)
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableRawWorkflow Then archRoots.Add(cfg.RawArchiveRoot)
                For Each archRoot In archRoots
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
            End If

            Return issues
        End Function

        ''' <summary>
        ''' アーカイブ年\期仕分け整理の事前プレビュー一覧を作成（ディスク変更なし）
        ''' </summary>
        Public Shared Function PreviewArchivePeriodFix(cfg As AppConfig) As List(Of StageChangePreviewItem)
            Dim plan As New List(Of StageChangePreviewItem)()
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg Is Nothing OrElse Not cfg.EnableArchiveWorkflow Then Return plan
            Dim archTargets As New List(Of Tuple(Of String, String))()
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If cfg.EnableDevelopWorkflow Then archTargets.Add(Tuple.Create("アーカイブ(現像後)", cfg.DevelopedArchiveRoot))
            archTargets.Add(Tuple.Create("アーカイブ(取込元)", cfg.ImportArchiveRoot))
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableRawWorkflow Then archTargets.Add(Tuple.Create("アーカイブ(RAW)", cfg.RawArchiveRoot))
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

        ''' <summary>
        ''' 長期アーカイブ・Periodsについて不整合や配置ズレを自動修正する。
        ''' </summary>
        Public Shared Function FixArchivePeriods(cfg As AppConfig,
                                                 Optional progressLog As Action(Of String) = Nothing,
                                                 Optional progressCallback As Action(Of ArchiveMoveProgressInfo) = Nothing,
                                                 Optional cancelCheck As Func(Of Boolean) = Nothing) As Integer
            If cfg Is Nothing Then Return 0

            Dim plan As List(Of StageChangePreviewItem) = PreviewArchivePeriodFix(cfg)
            If plan.Count = 0 Then Return 0

            Dim tracker As New ArchiveMoveProgressTracker(progressCallback) With {
                .Phase = "事前スキャン中",
                .TotalDates = plan.Count,
                .StatusDetail = "アーカイブ整理対象のファイル数と容量を集計しています..."
            }
            tracker.Emit(force:=True)

            Dim plannedMoves As New List(Of PlannedRootMove)()
            For i As Integer = 0 To plan.Count - 1
                ThrowIfCancelled(cancelCheck)
                Dim it As StageChangePreviewItem = plan(i)
                If Not it.CanExecute OrElse Not Directory.Exists(it.SourcePath) Then Continue For

                Dim pm As New PlannedRootMove() With {
                    .DateIndex = i + 1,
                    .DateKey = it.DateKey,
                    .RootLabel = it.RootLabel,
                    .SourceDir = it.SourcePath,
                    .DestDir = it.TargetPath
                }
                tracker.DateIndex = pm.DateIndex
                tracker.CurrentDateKey = pm.DateKey
                tracker.CurrentRootLabel = pm.RootLabel
                tracker.SourcePath = pm.SourceDir
                tracker.TargetPath = pm.DestDir
                tracker.StatusDetail = String.Format("[{0}] {1} のファイル数を集計中...", pm.DateKey, pm.RootLabel)
                tracker.Emit(force:=False)

                Dim fCnt As Integer = 0
                Dim fBytes As Long = 0
                ScanDirectoryStats(pm.SourceDir, fCnt, fBytes, cancelCheck)
                pm.FileCount = fCnt
                pm.TotalBytes = fBytes
                tracker.TotalFiles += fCnt
                tracker.TotalBytes += fBytes
                plannedMoves.Add(pm)
            Next

            tracker.Phase = "整理開始"
            tracker.StatusDetail = String.Format("対象: {0} フォルダ / 計 {1:#,0} ファイル ({2})", plannedMoves.Count, tracker.TotalFiles, FormatByteSize(tracker.TotalBytes))
            tracker.Emit(force:=True)

            Dim fixedCount As Integer = 0
            For Each pm In plannedMoves
                ThrowIfCancelled(cancelCheck)
                tracker.Phase = "移動中"
                tracker.DateIndex = pm.DateIndex
                tracker.CurrentDateKey = pm.DateKey
                tracker.CurrentRootLabel = pm.RootLabel
                tracker.SourcePath = pm.SourceDir
                tracker.TargetPath = pm.DestDir
                tracker.CurrentSubFolder = ""
                tracker.CurrentFileName = ""
                tracker.StatusDetail = String.Format("[{0}] {1} を年\期配下へ整理しています...", pm.DateKey, pm.RootLabel)
                tracker.Emit(force:=True)

                If MoveDirectoryWithTracker(pm.SourceDir, pm.DestDir, pm.FileCount, pm.TotalBytes, tracker, cancelCheck) Then
                    fixedCount += 1
                    If progressLog IsNot Nothing Then
                        progressLog(String.Format("アーカイブ整理完了: {0} -> {1} ({2:#,0} ファイル)", pm.SourceDir, pm.DestDir, pm.FileCount))
                    End If
                End If
            Next

            tracker.Phase = "完了"
            tracker.CurrentSubFolder = ""
            tracker.CurrentFileName = ""
            tracker.CompletedFiles = tracker.TotalFiles
            tracker.CompletedBytes = tracker.TotalBytes
            tracker.StatusDetail = String.Format("アーカイブ年\期整理が完了しました（{0} フォルダ / {1:#,0} ファイル）", fixedCount, tracker.TotalFiles)
            tracker.Emit(force:=True)

            Return fixedCount
        End Function

        ''' <summary>
        ''' ディレクトリ・安全についてファイルまたはフォルダを移動する。
        ''' </summary>
        Public Shared Function MoveDirectorySafe(srcDir As String, dstDir As String) As Boolean
            Return MoveDirectoryWithTracker(srcDir, dstDir, 0, 0, Nothing, Nothing)
        End Function

        ''' <summary>
        ''' ディレクトリ・Trackerについてファイルまたはフォルダを移動する。
        ''' </summary>
        Private Shared Function MoveDirectoryWithTracker(srcDir As String,
                                                         dstDir As String,
                                                         expectedFileCount As Integer,
                                                         expectedBytes As Long,
                                                         tracker As ArchiveMoveProgressTracker,
                                                         cancelCheck As Func(Of Boolean)) As Boolean
            If String.IsNullOrWhiteSpace(srcDir) OrElse String.IsNullOrWhiteSpace(dstDir) Then Return False
            If Not Directory.Exists(srcDir) Then Return False
            If String.Equals(srcDir.TrimEnd("\"c), dstDir.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then Return False

            ThrowIfCancelled(cancelCheck)

            Dim dstParent As String = Path.GetDirectoryName(dstDir)
            If Not String.IsNullOrWhiteSpace(dstParent) AndAlso Not Directory.Exists(dstParent) Then
                Directory.CreateDirectory(dstParent)
            End If

            Dim sameRoot As Boolean = String.Equals(Path.GetPathRoot(srcDir), Path.GetPathRoot(dstDir), StringComparison.OrdinalIgnoreCase)
            If sameRoot AndAlso Not Directory.Exists(dstDir) Then
                If tracker IsNot Nothing Then
                    tracker.TransferMode = "同一ドライブ高速移動"
                    tracker.CurrentSubFolder = "(フォルダ一括移動)"
                    tracker.CurrentFileName = Path.GetFileName(srcDir.TrimEnd("\"c))
                    tracker.CurrentFileBytes = expectedBytes
                    tracker.StatusDetail = String.Format("同一ドライブ内でフォルダを一括移動中: {0}", Path.GetFileName(srcDir.TrimEnd("\"c)))
                    tracker.Emit(force:=True)
                End If
                Directory.Move(srcDir, dstDir)
                If tracker IsNot Nothing Then
                    tracker.CompletedFiles += expectedFileCount
                    tracker.CompletedBytes += expectedBytes
                    tracker.Emit(force:=True)
                End If
                Return True
            End If

            If tracker IsNot Nothing Then
                tracker.TransferMode = If(sameRoot, "既存フォルダへ統合移動", "ドライブ間コピー＆移動")
                tracker.Emit(force:=True)
            End If

            CopyDirectoryRecursiveWithTracker(srcDir, dstDir, "", tracker, cancelCheck)

            ' キャンセル要求があれば移動元フォルダは削除せず安全に中断
            ThrowIfCancelled(cancelCheck)

            If tracker IsNot Nothing Then
                tracker.Phase = "移動元クリーンアップ中"
                tracker.CurrentSubFolder = ""
                tracker.CurrentFileName = Path.GetFileName(srcDir.TrimEnd("\"c))
                tracker.StatusDetail = String.Format("コピー完了。移動元フォルダを整理中: {0}", srcDir)
                tracker.Emit(force:=True)
            End If
            FolderInfoTipService.ClearAttributesRecursive(srcDir)
            Directory.Delete(srcDir, True)
            Return True
        End Function

        ''' <summary>
        ''' ディレクトリ・Recursiveについてデータまたはファイルをコピーする。
        ''' </summary>
        Public Shared Sub CopyDirectoryRecursive(srcDir As String, dstDir As String)
            CopyDirectoryRecursiveWithTracker(srcDir, dstDir, "", Nothing, Nothing)
        End Sub

        ''' <summary>
        ''' ディレクトリ・Recursive・Trackerについてデータまたはファイルをコピーする。
        ''' </summary>
        Private Shared Sub CopyDirectoryRecursiveWithTracker(srcDir As String,
                                                             dstDir As String,
                                                             relSubPath As String,
                                                             tracker As ArchiveMoveProgressTracker,
                                                             cancelCheck As Func(Of Boolean))
            ThrowIfCancelled(cancelCheck)
            If Not Directory.Exists(dstDir) Then Directory.CreateDirectory(dstDir)
            Dim copiedDesktopIni As Boolean = False
            Dim displaySub As String = If(String.IsNullOrWhiteSpace(relSubPath), "(直下)", relSubPath)

            For Each filePath In Directory.GetFiles(srcDir)
                ThrowIfCancelled(cancelCheck)
                Dim fileName As String = Path.GetFileName(filePath)
                Dim dstFile As String = Path.Combine(dstDir, fileName)
                Dim fileLen As Long = 0
                Try
                    fileLen = New FileInfo(filePath).Length
                Catch
                End Try

                If tracker IsNot Nothing Then
                    tracker.CurrentSubFolder = displaySub
                    tracker.CurrentFileName = fileName
                    tracker.CurrentFileBytes = fileLen
                    tracker.StatusDetail = String.Format("コピー中: {0}\{1}", displaySub, fileName)
                    tracker.Emit(force:=False)
                End If

                If File.Exists(dstFile) Then
                    Try
                        File.SetAttributes(dstFile, FileAttributes.Normal)
                    Catch
                    End Try
                End If

                CopyFileWithProgress(filePath, dstFile, fileLen, tracker, cancelCheck)

                If String.Equals(fileName, FolderInfoTipService.DesktopIniFileName, StringComparison.OrdinalIgnoreCase) Then
                    copiedDesktopIni = True
                    Try
                        File.SetAttributes(dstFile, FileAttributes.Hidden Or FileAttributes.System)
                    Catch
                    End Try
                End If

                If tracker IsNot Nothing Then
                    tracker.CompletedFiles += 1
                    tracker.Emit(force:=False)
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
                ThrowIfCancelled(cancelCheck)
                Dim childName As String = Path.GetFileName(subDir)
                Dim childRel As String = If(String.IsNullOrWhiteSpace(relSubPath), childName, relSubPath & "\" & childName)
                CopyDirectoryRecursiveWithTracker(subDir, Path.Combine(dstDir, childName), childRel, tracker, cancelCheck)
            Next
        End Sub

        ''' <summary>
        ''' ファイル・進捗についてデータまたはファイルをコピーする。
        ''' </summary>
        Private Shared Sub CopyFileWithProgress(srcFile As String,
                                                dstFile As String,
                                                fileLen As Long,
                                                tracker As ArchiveMoveProgressTracker,
                                                cancelCheck As Func(Of Boolean))
            If tracker Is Nothing AndAlso cancelCheck Is Nothing Then
                File.Copy(srcFile, dstFile, True)
                Return
            End If

            Const BufferSize As Integer = 1024 * 1024 ' 1 MB チャンク
            Dim buffer(BufferSize - 1) As Byte
            Dim srcWriteTimeUtc As DateTime = DateTime.MinValue
            Try
                srcWriteTimeUtc = File.GetLastWriteTimeUtc(srcFile)
            Catch
            End Try

            Dim completedSuccessfully As Boolean = False
            Try
                Using srcStream As New FileStream(srcFile, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.SequentialScan)
                    Using dstStream As New FileStream(dstFile, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize)
                        While True
                            ThrowIfCancelled(cancelCheck)
                            Dim readBytes As Integer = srcStream.Read(buffer, 0, buffer.Length)
                            If readBytes <= 0 Then Exit While
                            dstStream.Write(buffer, 0, readBytes)
                            If tracker IsNot Nothing Then
                                tracker.CompletedBytes += readBytes
                                tracker.Emit(force:=False)
                            End If
                        End While
                    End Using
                End Using
                completedSuccessfully = True
            Finally
                If Not completedSuccessfully Then
                    ' 中断・失敗時は途中コピーの不完全な宛先ファイルを削除（移動元は完全保持）
                    Try
                        If File.Exists(dstFile) Then File.Delete(dstFile)
                    Catch
                    End Try
                End If
            End Try

            If srcWriteTimeUtc <> DateTime.MinValue Then
                Try
                    File.SetLastWriteTimeUtc(dstFile, srcWriteTimeUtc)
                Catch
                End Try
            End If
        End Sub

        ''' <summary>
        ''' ディレクトリ・統計情報についてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Private Shared Sub ScanDirectoryStats(dirPath As String, ByRef fileCount As Integer, ByRef totalBytes As Long, cancelCheck As Func(Of Boolean))
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return
            ThrowIfCancelled(cancelCheck)
            Try
                For Each f In Directory.GetFiles(dirPath)
                    fileCount += 1
                    Try
                        totalBytes += New FileInfo(f).Length
                    Catch
                    End Try
                Next
            Catch
            End Try
            For Each subDir In SafeGetDirs(dirPath)
                ScanDirectoryStats(subDir, fileCount, totalBytes, cancelCheck)
            Next
        End Sub

        ''' <summary>
        ''' Throw・Cancelledに関する処理を実行する。
        ''' </summary>
        Private Shared Sub ThrowIfCancelled(cancelCheck As Func(Of Boolean))
            If cancelCheck IsNot Nothing AndAlso cancelCheck() Then
                Throw New OperationCanceledException("ユーザーによりアーカイブ移動が中止されました。")
            End If
        End Sub

        ''' <summary>
        ''' バイト・サイズについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatByteSize(bytes As Long) As String
            If bytes < 0L Then bytes = 0L
            Const KB As Double = 1024.0
            Const MB As Double = KB * 1024.0
            Const GB As Double = MB * 1024.0
            If bytes >= GB Then
                Return String.Format("{0:0.00} GB", CDbl(bytes) / GB)
            ElseIf bytes >= MB Then
                Return String.Format("{0:0.0} MB", CDbl(bytes) / MB)
            ElseIf bytes >= KB Then
                Return String.Format("{0:0.0} KB", CDbl(bytes) / KB)
            Else
                Return String.Format("{0:#,0} B", bytes)
            End If
        End Function

        ''' <summary>
        ''' 撮影日・Keysについて対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectDateKeys(rootPath As String, isArchive As Boolean, target As HashSet(Of String))
            If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then Return
            For Each d In SafeGetDirs(rootPath)
                Dim n As String = Path.GetFileName(d)
                If ConfigService.IsDateFolderName(n) Then target.Add(n)
            Next
        End Sub

        ''' <summary>
        ''' ルート・Into・管理段階についてフォルダやデータを走査・スキャンする。
        ''' </summary>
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

        ''' <summary>
        ''' サブフォルダ・ステータスが条件やスコアを評価する。
        ''' </summary>
        Private Shared Sub EvaluateSubfolderStatus(rec As StageDateRecord, Optional cfg As AppConfig = Nothing)
            Dim devSubs As Dictionary(Of String, String) = Nothing
            Dim rawSubs As Dictionary(Of String, String) = Nothing
            BuildMasterSubfolderNameMaps(rec, devSubs, rawSubs)

            If Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath) Then
                rec.SubFolderCount = SafeGetDirs(rec.DevPath).Length
            End If
            If rec.SubFolderCount = 0 AndAlso Not String.IsNullOrWhiteSpace(rec.RawPath) AndAlso Directory.Exists(rec.RawPath) Then
                rec.SubFolderCount = SafeGetDirs(rec.RawPath).Length
            End If
            If rec.SubFolderCount = 0 AndAlso Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath) Then
                rec.SubFolderCount = SafeGetDirs(rec.ImportPath).Length
            End If

            Dim mismatches As New List(Of String)()
            Dim folderPlan As New List(Of StageChangePreviewItem)()
            Dim fileMoveCount As Integer = 0

            Dim canSync As Boolean = (cfg Is Nothing OrElse cfg.CanSyncAcrossRoots)
            If canSync Then
                Dim impRenameMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                Dim rawRenameMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                AppendSubfolderRenamePlan(rec, folderPlan, impRenameMap, rawRenameMap)

                For Each it In folderPlan
                    mismatches.Add(it.BeforeText & " ≠ " & it.AfterText)
                Next

                If rec.Stage <> PhotoStage.Archive Then
                    Dim filePlan As New List(Of StageChangePreviewItem)()
                    AppendFileMoveSyncPlan(rec, If(cfg, New AppConfig()), filePlan, impRenameMap, rawRenameMap)
                    fileMoveCount = filePlan.Where(Function(x) x.CanExecute).Count()
                    If fileMoveCount > 0 Then
                        mismatches.Add(String.Format("ファイル移動ズレ {0}件", fileMoveCount))
                    End If
                End If
            End If

            rec.MismatchCount = folderPlan.Count + fileMoveCount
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

        ''' <summary>
        ''' Read・イベント/場所・名称・ファイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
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

        ''' <summary>
        ''' Numeric・Prefixについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractNumericPrefix(folderName As String) As String
            Dim m As Match = Regex.Match(If(folderName, ""), "^(\d{2,3})(?:[_\-\s]|$)")
            Return If(m.Success, m.Groups(1).Value, String.Empty)
        End Function

        ''' <summary>
        ''' 安全・Get・Dirsに関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetDirs(dirPath As String) As String()
            Try
                Return Directory.GetDirectories(dirPath)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function
    End Class

End Namespace
