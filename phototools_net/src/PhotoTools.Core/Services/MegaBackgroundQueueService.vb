Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    Public Class MegaQueueStatusSnapshot
        Public Property IsRunning As Boolean
        Public Property IsPausedByBusy As Boolean
        Public Property PendingCount As Integer
        Public Property RetryWaitingCount As Integer
        Public Property CompletedCount As Integer
        Public Property FailedCount As Integer
        Public Property CurrentFolderName As String = ""
        Public Property LastMessage As String = ""

        Public ReadOnly Property SummaryText As String
            Get
                If IsPausedByBusy AndAlso (PendingCount > 0 OrElse RetryWaitingCount > 0) Then
                    Return String.Format("MEGA自動取得: メイン処理中のため待機 (残{0}件)", PendingCount + RetryWaitingCount)
                End If
                If IsRunning AndAlso Not String.IsNullOrWhiteSpace(CurrentFolderName) Then
                    Dim rest As Integer = PendingCount + RetryWaitingCount
                    If rest > 0 Then
                        Return String.Format("MEGA自動取得(余裕時): {0} 取得中... (残{1}件)", CurrentFolderName, rest)
                    End If
                    Return String.Format("MEGA自動取得(余裕時): {0} 取得中...", CurrentFolderName)
                End If
                If RetryWaitingCount > 0 Then
                    Return String.Format("MEGA自動取得: MEGA同期待ちリトライ待機 ({0}件)", RetryWaitingCount)
                End If
                If PendingCount > 0 Then
                    Return String.Format("MEGA自動取得: アイドル待機中 ({0}件)", PendingCount)
                End If
                If CompletedCount > 0 AndAlso FailedCount > 0 Then
                    Return String.Format("MEGA自動取得: 完了 {0}件 / 未取得 {1}件", CompletedCount, FailedCount)
                End If
                If CompletedCount > 0 Then
                    Return String.Format("MEGA自動取得: 完了 ({0}件取得済)", CompletedCount)
                End If
                If FailedCount > 0 Then
                    Return String.Format("MEGA自動取得: 一部未取得 ({0}件)", FailedCount)
                End If
                Return ""
            End Get
        End Property
    End Class

    ''' <summary>
    ''' SQLite DB に準拠して MEGA リンク未取得の現像後フォルダ（実ファイル存在・原則子／孫があれば孫）を、
    ''' 処理に余裕がありユーザー操作が落ち着いたアイドル時のみバックグラウンド（低優先度）で1件ずつ静かに取得・保存するサービス。
    ''' </summary>
    Public NotInheritable Class MegaBackgroundQueueService
        Private Sub New()
        End Sub

        <StructLayout(LayoutKind.Sequential)>
        Private Structure LASTINPUTINFO
            Public cbSize As UInteger
            Public dwTime As UInteger
        End Structure

        <DllImport("user32.dll")>
        Private Shared Function GetLastInputInfo(ByRef plii As LASTINPUTINFO) As Boolean
        End Function

        Private Class QueueWorkItem
            Public Property DevFolderPath As String = ""
            Public Property AttemptCount As Integer = 0
            Public Property NotBeforeUtc As DateTime = DateTime.MinValue
        End Class

        Private NotInheritable Class BusyScopeHandle
            Implements IDisposable
            Private _disposed As Integer = 0
            Public Sub Dispose() Implements IDisposable.Dispose
                If Interlocked.Exchange(_disposed, 1) = 0 Then
                    LeaveBusyScope()
                End If
            End Sub
        End Class

        Private Shared ReadOnly _syncLock As New Object()
        Private Shared ReadOnly _saveLock As New Object()
        Private Shared ReadOnly _selfWriteLock As New Object()
        Private Shared ReadOnly _queue As New List(Of QueueWorkItem)()
        Private Shared ReadOnly _queuedKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _exhaustedKeys As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _knownHasMegaKeys As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _selfWrittenFiles As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _retryDelaysSeconds As Integer() = {60, 180}

        Private Const UserIdleThresholdMs As Long = 6000
        Private Const DbIdleScanIntervalSeconds As Double = 300.0
        Private Const InterItemQuietDelayMs As Integer = 8000
        Private Const ExhaustedCooldownMinutes As Double = 60.0
        Private Const KnownHasMegaTtlMinutes As Double = 10.0
        Private Const CircuitBreakerFailureThreshold As Integer = 3
        Private Const CircuitBreakerPauseSeconds As Double = 300.0

        Private Shared _cfg As AppConfig
        Private Shared _busyDepth As Integer = 0
        Private Shared _workerStarted As Boolean = False
        Private Shared _workerCts As CancellationTokenSource
        Private Shared _activeItemCts As CancellationTokenSource
        Private Shared _signal As New SemaphoreSlim(0, Integer.MaxValue)
        Private Shared _isRunningItem As Boolean = False
        Private Shared _currentFolderName As String = ""
        Private Shared _completedCount As Integer = 0
        Private Shared _failedCount As Integer = 0
        Private Shared _lastMessage As String = ""
        Private Shared _lastRaisedSummary As String = Nothing
        Private Shared _lastDbIdleScanUtc As DateTime = DateTime.MinValue
        Private Shared _dbScanRequested As Boolean = False
        Private Shared _pendingExcelFlushAfterBatch As Boolean = False
        Private Shared _consecutiveFailures As Integer = 0
        Private Shared _circuitPauseUntilUtc As DateTime = DateTime.MinValue

        Public Shared Event StatusChanged(snapshot As MegaQueueStatusSnapshot)
        Public Shared Event FolderMegaLinkAcquired(devFolderPath As String, megaUrl As String)

        Public Shared ReadOnly Property IsMainBusy As Boolean
            Get
                Return Volatile.Read(_busyDepth) > 0
            End Get
        End Property

        Public Shared Sub RegisterSelfWrittenFile(filePath As String)
            If String.IsNullOrWhiteSpace(filePath) Then Return
            Dim norm As String = ConfigService.NormalizeDirPath(filePath)
            Dim nowUtc As DateTime = DateTime.UtcNow
            SyncLock _selfWriteLock
                _selfWrittenFiles(norm) = nowUtc.AddSeconds(12)
                If _selfWrittenFiles.Count > 64 Then
                    Dim expired As List(Of String) = _selfWrittenFiles.Where(Function(kv) kv.Value < nowUtc).Select(Function(kv) kv.Key).ToList()
                    For Each k In expired
                        _selfWrittenFiles.Remove(k)
                    Next
                End If
            End SyncLock
        End Sub

        Public Shared Function IsRecentlyWrittenBySelf(filePath As String) As Boolean
            If String.IsNullOrWhiteSpace(filePath) Then Return False
            Dim norm As String = ConfigService.NormalizeDirPath(filePath)
            Dim nowUtc As DateTime = DateTime.UtcNow
            SyncLock _selfWriteLock
                Dim untilUtc As DateTime = DateTime.MinValue
                If _selfWrittenFiles.TryGetValue(norm, untilUtc) Then
                    If nowUtc <= untilUtc Then
                        Return True
                    End If
                    _selfWrittenFiles.Remove(norm)
                End If
            End SyncLock
            Return False
        End Function

        Private Shared Function GetUserIdleMilliseconds() As Long
            Try
                Dim info As New LASTINPUTINFO()
                info.cbSize = CUInt(Marshal.SizeOf(Of LASTINPUTINFO)())
                If GetLastInputInfo(info) Then
                    Dim nowTick As UInteger = CUInt(Environment.TickCount And &H7FFFFFFF)
                    Dim lastTick As UInteger = info.dwTime And &H7FFFFFFFUI
                    If nowTick >= lastTick Then
                        Return CLng(nowTick - lastTick)
                    End If
                End If
            Catch
            End Try
            ' API 取得不可時はブロックせず通過させる
            Return UserIdleThresholdMs
        End Function

        Public Shared Function BeginBusyScope() As IDisposable
            EnterBusyScope()
            Return New BusyScopeHandle()
        End Function

        Public Shared Sub EnterBusyScope()
            Dim nextVal As Integer = Interlocked.Increment(_busyDepth)
            If nextVal = 1 Then
                ' 実行中のバックグラウンド MEGA 取得があれば即座に譲り、フォアグラウンド操作を最優先する
                CancelActiveBackgroundItem()
                RaiseStatusSnapshotIfChanged()
            End If
        End Sub

        Public Shared Sub LeaveBusyScope()
            Dim nextVal As Integer = Interlocked.Decrement(_busyDepth)
            If nextVal < 0 Then
                Interlocked.Exchange(_busyDepth, 0)
                nextVal = 0
            End If
            If nextVal = 0 Then
                SignalWorker()
                RaiseStatusSnapshotIfChanged()
            End If
        End Sub

        Private Shared Sub CancelActiveBackgroundItem()
            Dim ctsToCancel As CancellationTokenSource = Nothing
            SyncLock _syncLock
                ctsToCancel = _activeItemCts
            End SyncLock
            If ctsToCancel IsNot Nothing Then
                Try
                    ctsToCancel.Cancel()
                Catch
                End Try
            End If
        End Sub

        Public Shared Sub ConfigureAndStart(cfg As AppConfig)
            If cfg Is Nothing Then Return
            SyncLock _syncLock
                _cfg = cfg
                If Not _workerStarted Then
                    _workerStarted = True
                    _workerCts = New CancellationTokenSource()
                    Dim ct As CancellationToken = _workerCts.Token
                    Task.Run(Async Function()
                                 Await WorkerLoopAsync(ct).ConfigureAwait(False)
                             End Function)
                End If
            End SyncLock
            TriggerDbIdleScan(cfg)
        End Sub

        Public Shared Sub UpdateConfig(cfg As AppConfig)
            If cfg Is Nothing Then Return
            SyncLock _syncLock
                _cfg = cfg
                _knownHasMegaKeys.Clear()
                _circuitPauseUntilUtc = DateTime.MinValue
                _consecutiveFailures = 0
            End SyncLock
        End Sub

        Public Shared Sub Shutdown()
            Dim itemCts As CancellationTokenSource = Nothing
            SyncLock _syncLock
                itemCts = _activeItemCts
                If _workerCts IsNot Nothing Then
                    Try
                        _workerCts.Cancel()
                    Catch
                    End Try
                End If
                _queue.Clear()
                _queuedKeys.Clear()
            End SyncLock
            If itemCts IsNot Nothing Then
                Try
                    itemCts.Cancel()
                Catch
                End Try
            End If
            SignalWorker()
        End Sub

        ''' <summary>
        ''' SQLite DB の未取得フォルダ抽出をアイドル時に実行するよう要求します。
        ''' </summary>
        Public Shared Sub TriggerDbIdleScan(Optional cfg As AppConfig = Nothing)
            SyncLock _syncLock
                If cfg IsNot Nothing Then _cfg = cfg
                _dbScanRequested = True
            End SyncLock
            SignalWorker()
        End Sub

        ''' <summary>
        ''' 指定された現像後フォルダをバックグラウンド MEGA リンク取得キューへ投入します。
        ''' まずメモリ上の高速チェックで重複・取得済みを即除外し、不要なディスクI/Oを抑止します。
        ''' </summary>
        Public Shared Function EnqueueFolder(devFolderPath As String, Optional cfg As AppConfig = Nothing, Optional priorityHigh As Boolean = False) As Boolean
            Dim added As Boolean = EnqueueFolderInternal(devFolderPath, cfg, priorityHigh, raiseEvents:=True)
            Return added
        End Function

        Private Shared Function EnqueueFolderInternal(devFolderPath As String, cfg As AppConfig, priorityHigh As Boolean, raiseEvents As Boolean) As Boolean
            Dim norm As String = ConfigService.NormalizeDirPath(devFolderPath)
            If String.IsNullOrWhiteSpace(norm) Then Return False

            Dim activeCfg As AppConfig = cfg
            Dim nowUtc As DateTime = DateTime.UtcNow

            ' 1) 高速インメモリ判定（ディスクI/O前に重複・取得済み・クールダウン中をO(1)で弾く）
            SyncLock _syncLock
                If activeCfg IsNot Nothing Then
                    _cfg = activeCfg
                Else
                    activeCfg = _cfg
                End If
                If activeCfg Is Nothing Then Return False
                If _queuedKeys.Contains(norm) Then Return False

                Dim knownUntil As DateTime = DateTime.MinValue
                If Not priorityHigh AndAlso _knownHasMegaKeys.TryGetValue(norm, knownUntil) Then
                    If nowUtc < knownUntil Then Return False
                    _knownHasMegaKeys.Remove(norm)
                End If

                Dim exhaustedAt As DateTime = DateTime.MinValue
                If Not priorityHigh AndAlso _exhaustedKeys.TryGetValue(norm, exhaustedAt) Then
                    If (nowUtc - exhaustedAt).TotalMinutes < ExhaustedCooldownMinutes Then
                        Return False
                    End If
                    _exhaustedKeys.Remove(norm)
                ElseIf priorityHigh Then
                    _exhaustedKeys.Remove(norm)
                    _knownHasMegaKeys.Remove(norm)
                End If
            End SyncLock

            If Not MegaService.IsUnderMegaManagedDevRoot(norm, activeCfg) Then Return False
            If Not Directory.Exists(norm) Then Return False

            ' 孫フォルダがある親フォルダは原則対象外（リーフ優先）
            If HasNonIgnoredSubDirectories(norm) Then Return False

            ' 実ファイル（写真等）が1件以上存在する状態になってから取得する
            If Not MegaService.HasRealDataFiles(norm) Then Return False

            ' 既に写真情報.txt に MEGA リンクが保存済みならキャッシュして終了
            Try
                Dim existingDoc As PhotoInfoDocument = PhotoInfoService.Read(norm)
                If existingDoc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(existingDoc.MegaLink) Then
                    SyncLock _syncLock
                        _knownHasMegaKeys(norm) = DateTime.UtcNow.AddMinutes(KnownHasMegaTtlMinutes)
                    End SyncLock
                    Return False
                End If
            Catch
            End Try

            Dim added As Boolean = False
            SyncLock _syncLock
                If Not _workerStarted Then
                    _workerStarted = True
                    _workerCts = New CancellationTokenSource()
                    Dim ct As CancellationToken = _workerCts.Token
                    Task.Run(Async Function()
                                 Await WorkerLoopAsync(ct).ConfigureAwait(False)
                             End Function)
                End If

                If _queuedKeys.Add(norm) Then
                    Dim item As New QueueWorkItem() With {
                        .DevFolderPath = norm,
                        .AttemptCount = 0,
                        .NotBeforeUtc = DateTime.MinValue
                    }
                    If priorityHigh Then
                        _queue.Insert(0, item)
                    Else
                        _queue.Add(item)
                    End If
                    added = True
                End If
            End SyncLock

            If added AndAlso raiseEvents Then
                SignalWorker()
                RaiseStatusSnapshotIfChanged()
            End If
            Return added
        End Function

        ''' <summary>
        ''' 指定された現像後日付フォルダ配下の対象リーフフォルダ（原則子・孫があれば孫）のうち
        ''' 実ファイルがあるフォルダをキューへ投入します（イベント通知は最後に1回のみ）。
        ''' </summary>
        Public Shared Sub EnqueueDateFolderLeafChildren(devDateFolder As String, Optional cfg As AppConfig = Nothing)
            If String.IsNullOrWhiteSpace(devDateFolder) OrElse Not Directory.Exists(devDateFolder) Then Return
            Dim addedAny As Boolean = False
            Try
                Dim children As String() = Directory.GetDirectories(devDateFolder)
                Dim hasAnyChild As Boolean = False
                For Each childDir In children
                    Dim childName As String = Path.GetFileName(childDir)
                    If IsIgnoredDirName(childName) Then Continue For
                    hasAnyChild = True

                    Dim grands As String() = Array.Empty(Of String)()
                    Try
                        grands = Directory.GetDirectories(childDir)
                    Catch
                    End Try

                    Dim hasAnyGrand As Boolean = False
                    For Each grandDir In grands
                        Dim grandName As String = Path.GetFileName(grandDir)
                        If IsIgnoredDirName(grandName) Then Continue For
                        hasAnyGrand = True
                        If EnqueueFolderInternal(grandDir, cfg, priorityHigh:=False, raiseEvents:=False) Then
                            addedAny = True
                        End If
                    Next

                    If Not hasAnyGrand Then
                        If EnqueueFolderInternal(childDir, cfg, priorityHigh:=False, raiseEvents:=False) Then
                            addedAny = True
                        End If
                    End If
                Next

                If Not hasAnyChild Then
                    If EnqueueFolderInternal(devDateFolder, cfg, priorityHigh:=False, raiseEvents:=False) Then
                        addedAny = True
                    End If
                End If
            Catch
            End Try

            If addedAny Then
                SignalWorker()
                RaiseStatusSnapshotIfChanged()
            End If
        End Sub

        Public Shared Function GetCurrentStatus() As MegaQueueStatusSnapshot
            SyncLock _syncLock
                Dim nowUtc As DateTime = DateTime.UtcNow
                Dim pendingReady As Integer = 0
                Dim retryWait As Integer = 0
                For Each it In _queue
                    If it.NotBeforeUtc > nowUtc Then
                        retryWait += 1
                    Else
                        pendingReady += 1
                    End If
                Next
                Return New MegaQueueStatusSnapshot() With {
                    .IsRunning = _isRunningItem,
                    .IsPausedByBusy = IsMainBusy,
                    .PendingCount = pendingReady,
                    .RetryWaitingCount = retryWait,
                    .CompletedCount = _completedCount,
                    .FailedCount = _failedCount,
                    .CurrentFolderName = _currentFolderName,
                    .LastMessage = _lastMessage
                }
            End SyncLock
        End Function

        Private Shared Sub SignalWorker()
            Try
                If _signal.CurrentCount = 0 Then
                    _signal.Release()
                End If
            Catch
            End Try
        End Sub

        Private Shared Sub RaiseStatusSnapshotIfChanged(Optional force As Boolean = False)
            Dim snap As MegaQueueStatusSnapshot = GetCurrentStatus()
            Dim nextSummary As String = If(snap.SummaryText, "")
            SyncLock _syncLock
                If Not force AndAlso String.Equals(_lastRaisedSummary, nextSummary, StringComparison.Ordinal) Then
                    Return
                End If
                _lastRaisedSummary = nextSummary
            End SyncLock
            Try
                RaiseEvent StatusChanged(snap)
            Catch
            End Try
        End Sub

        Private Shared Async Function WorkerLoopAsync(ct As CancellationToken) As Task
            ' 起動直後の初期スキャン・UI立ち上げが完全に落ち着くまで待機
            Try
                Await Task.Delay(10000, ct).ConfigureAwait(False)
            Catch ex As OperationCanceledException
                Return
            End Try

            While Not ct.IsCancellationRequested
                Dim hadLoopError As Boolean = False
                Try
                    ' メイン処理実行中は一切動かず静かに待機
                    If IsMainBusy Then
                        RaiseStatusSnapshotIfChanged()
                        Await Task.Delay(2000, ct).ConfigureAwait(False)
                        Continue While
                    End If

                    ' 連続失敗によるサーキットブレーカー待機中（MEGAcmd未起動・未ログイン・オフライン時の空転防止）
                    Dim circuitWaitMs As Integer = 0
                    SyncLock _syncLock
                        If _circuitPauseUntilUtc > DateTime.UtcNow Then
                            circuitWaitMs = CInt(Math.Min(15000, Math.Max(2000, (_circuitPauseUntilUtc - DateTime.UtcNow).TotalMilliseconds)))
                        End If
                    End SyncLock
                    If circuitWaitMs > 0 Then
                        Await _signal.WaitAsync(circuitWaitMs, ct).ConfigureAwait(False)
                        Continue While
                    End If

                    ' アイドル時の定期 DB スキャン（未取得フォルダを SQLite DB に準拠して補充）
                    Dim shouldScanDb As Boolean = False
                    Dim cfgSnap As AppConfig = Nothing
                    SyncLock _syncLock
                        cfgSnap = _cfg
                        If cfgSnap IsNot Nothing Then
                            If _dbScanRequested OrElse (_queue.Count = 0 AndAlso (DateTime.UtcNow - _lastDbIdleScanUtc).TotalSeconds >= DbIdleScanIntervalSeconds) Then
                                shouldScanDb = True
                                _dbScanRequested = False
                                _lastDbIdleScanUtc = DateTime.UtcNow
                            End If
                        End If
                    End SyncLock

                    If shouldScanDb AndAlso cfgSnap IsNot Nothing AndAlso Not IsMainBusy Then
                        ' ユーザーが活発に操作している最中はDBスキャン自体も軽く先送り
                        If GetUserIdleMilliseconds() < 3000 Then
                            SyncLock _syncLock
                                _dbScanRequested = True
                            End SyncLock
                            Await Task.Delay(3000, ct).ConfigureAwait(False)
                            Continue While
                        End If

                        Dim dbMissing As List(Of String) = SqliteDbService.QueryMissingMegaDevFolders(cfgSnap)
                        Dim batchAdded As Boolean = False
                        For Each folderPath In dbMissing
                            If ct.IsCancellationRequested OrElse IsMainBusy Then Exit For
                            If EnqueueFolderInternal(folderPath, cfgSnap, priorityHigh:=False, raiseEvents:=False) Then
                                batchAdded = True
                            End If
                        Next
                        If batchAdded Then
                            RaiseStatusSnapshotIfChanged()
                        End If
                    End If

                    ' 実行可能な先頭アイテムを取得
                    Dim nextItem As QueueWorkItem = Nothing
                    Dim minWaitMs As Integer = 15000
                    Dim shouldFlushExcelNow As Boolean = False
                    SyncLock _syncLock
                        cfgSnap = _cfg
                        Dim nowUtc As DateTime = DateTime.UtcNow
                        For i As Integer = 0 To _queue.Count - 1
                            Dim cand As QueueWorkItem = _queue(i)
                            If cand.NotBeforeUtc <= nowUtc Then
                                nextItem = cand
                                _queue.RemoveAt(i)
                                Exit For
                            Else
                                Dim remainMs As Integer = CInt(Math.Max(1000, Math.Min(15000, (cand.NotBeforeUtc - nowUtc).TotalMilliseconds)))
                                If remainMs < minWaitMs Then minWaitMs = remainMs
                            End If
                        Next
                        If nextItem Is Nothing AndAlso _pendingExcelFlushAfterBatch Then
                            shouldFlushExcelNow = True
                            _pendingExcelFlushAfterBatch = False
                        End If
                    End SyncLock

                    ' バッチ取得が完了してキューが空になったタイミングで、保留中の Excel 同期をバックグラウンド予約
                    If shouldFlushExcelNow AndAlso cfgSnap IsNot Nothing AndAlso Not IsMainBusy Then
                        Try
                            HybridSyncService.ScheduleBackgroundExcelSync(cfgSnap, delayMs:=2000)
                        Catch
                        End Try
                    End If

                    If nextItem Is Nothing Then
                        RaiseStatusSnapshotIfChanged()
                        Await _signal.WaitAsync(minWaitMs, ct).ConfigureAwait(False)
                        Continue While
                    End If

                    ' ユーザーがキーボード・マウス操作中なら落ち着くまで実行を譲る（操作の引っかかりゼロ）
                    If IsMainBusy OrElse GetUserIdleMilliseconds() < UserIdleThresholdMs Then
                        SyncLock _syncLock
                            _queue.Insert(0, nextItem)
                        End SyncLock
                        RaiseStatusSnapshotIfChanged()
                        Await Task.Delay(2500, ct).ConfigureAwait(False)
                        Continue While
                    End If

                    Dim targetFolder As String = nextItem.DevFolderPath
                    Dim skipItem As Boolean = (cfgSnap Is Nothing) OrElse
                                              (Not Directory.Exists(targetFolder)) OrElse
                                              (Not MegaService.IsUnderMegaManagedDevRoot(targetFolder, cfgSnap)) OrElse
                                              HasNonIgnoredSubDirectories(targetFolder) OrElse
                                              (Not MegaService.HasRealDataFiles(targetFolder))

                    If Not skipItem Then
                        Try
                            Dim curDoc As PhotoInfoDocument = PhotoInfoService.Read(targetFolder)
                            If curDoc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(curDoc.MegaLink) Then
                                skipItem = True
                                SyncLock _syncLock
                                    _knownHasMegaKeys(targetFolder) = DateTime.UtcNow.AddMinutes(KnownHasMegaTtlMinutes)
                                End SyncLock
                            End If
                        Catch
                        End Try
                    End If

                    If skipItem Then
                        SyncLock _syncLock
                            _queuedKeys.Remove(targetFolder)
                        End SyncLock
                        RaiseStatusSnapshotIfChanged()
                        Continue While
                    End If

                    Dim leafName As String = Path.GetFileName(targetFolder.TrimEnd("\"c, "/"c))
                    Dim itemCts As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct)
                    SyncLock _syncLock
                        _activeItemCts = itemCts
                        _isRunningItem = True
                        _currentFolderName = leafName
                        _lastMessage = leafName & " のMEGAリンクをバックグラウンド取得中..."
                    End SyncLock
                    RaiseStatusSnapshotIfChanged()

                    Dim res As MegaExportResult = Nothing
                    Dim preemptedByBusy As Boolean = False
                    Try
                        res = Await MegaService.GetOrCreateShareLinkAsync(targetFolder, cfgSnap, Nothing, itemCts.Token, lowPriority:=True).ConfigureAwait(False)
                    Catch ex As OperationCanceledException
                        If ct.IsCancellationRequested Then Throw
                        preemptedByBusy = True
                    Catch ex As Exception
                        res = New MegaExportResult() With {.Success = False, .Diagnostics = ex.Message}
                    Finally
                        SyncLock _syncLock
                            If Object.ReferenceEquals(_activeItemCts, itemCts) Then
                                _activeItemCts = Nothing
                            End If
                        End SyncLock
                        Try
                            itemCts.Dispose()
                        Catch
                        End Try
                    End Try

                    ' フォアグラウンド操作によるプリエンプション時は失敗扱いせず先頭へ戻して即譲る
                    If preemptedByBusy OrElse (res IsNot Nothing AndAlso res.Cancelled AndAlso Not ct.IsCancellationRequested) Then
                        SyncLock _syncLock
                            _isRunningItem = False
                            _currentFolderName = ""
                            _queue.Insert(0, nextItem)
                        End SyncLock
                        RaiseStatusSnapshotIfChanged()
                        Await Task.Delay(2000, ct).ConfigureAwait(False)
                        Continue While
                    End If

                    Dim acquiredUrl As String = ""
                    If res IsNot Nothing AndAlso res.Success AndAlso Not String.IsNullOrWhiteSpace(res.ShareUrl) Then
                        acquiredUrl = res.ShareUrl.Trim()
                        Try
                            SyncLock _saveLock
                                Dim doc As PhotoInfoDocument = PhotoInfoService.Read(targetFolder)
                                If String.IsNullOrWhiteSpace(doc.MegaLink) Then
                                    doc.MegaLink = acquiredUrl
                                    Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(targetFolder, cfgSnap)
                                    ' 1件ごとの重い Excel 全行再書込を回避し、写真情報.txt と SQLite のみ即時保存
                                    FolderPairService.SaveMegaLinkQuietly(doc, pair, cfgSnap)
                                End If
                            End SyncLock
                            AppLogger.Write("MegaBackgroundQueue", String.Format("バックグラウンドMEGAリンク取得＆保存完了: {0} -> {1}", leafName, acquiredUrl), "INFO")
                        Catch exSave As Exception
                            AppLogger.Write("MegaBackgroundQueue", String.Format("MEGAリンク保存失敗 ({0}): {1}", leafName, exSave.Message), "WARN")
                        End Try

                        SyncLock _syncLock
                            _isRunningItem = False
                            _currentFolderName = ""
                            _queuedKeys.Remove(targetFolder)
                            _exhaustedKeys.Remove(targetFolder)
                            _knownHasMegaKeys(targetFolder) = DateTime.UtcNow.AddMinutes(KnownHasMegaTtlMinutes)
                            _completedCount += 1
                            _consecutiveFailures = 0
                            _pendingExcelFlushAfterBatch = True
                            _lastMessage = leafName & " のMEGAリンクを取得しました。"
                        End SyncLock
                        RaiseStatusSnapshotIfChanged()

                        Try
                            RaiseEvent FolderMegaLinkAcquired(targetFolder, acquiredUrl)
                        Catch
                        End Try
                    Else
                        ' MEGA同期反映待ちの可能性があるため緩やかなリトライ＋連続失敗時はサーキットブレーカーで休止
                        Dim nextAttempt As Integer = nextItem.AttemptCount + 1
                        SyncLock _syncLock
                            _isRunningItem = False
                            _currentFolderName = ""
                            _consecutiveFailures += 1
                            If nextAttempt <= _retryDelaysSeconds.Length Then
                                Dim delaySec As Integer = _retryDelaysSeconds(nextAttempt - 1)
                                nextItem.AttemptCount = nextAttempt
                                nextItem.NotBeforeUtc = DateTime.UtcNow.AddSeconds(delaySec)
                                _queue.Add(nextItem)
                                _lastMessage = String.Format("{0}: MEGA同期待ちのため {1}秒後に再試行", leafName, delaySec)
                            Else
                                _queuedKeys.Remove(targetFolder)
                                _exhaustedKeys(targetFolder) = DateTime.UtcNow
                                _failedCount += 1
                                _lastMessage = leafName & " のMEGAリンク取得を保留しました。"
                            End If

                            If _consecutiveFailures >= CircuitBreakerFailureThreshold Then
                                _consecutiveFailures = 0
                                _circuitPauseUntilUtc = DateTime.UtcNow.AddSeconds(CircuitBreakerPauseSeconds)
                                AppLogger.Write("MegaBackgroundQueue", "MEGAリンク取得が連続失敗したため負荷軽減のため5分間休止します。", "INFO")
                            End If
                        End SyncLock
                        RaiseStatusSnapshotIfChanged()
                    End If

                    ' 処理負荷分散のため1件ごとに十分な休止インターバルを挟む
                    Await Task.Delay(InterItemQuietDelayMs, ct).ConfigureAwait(False)
                Catch ex As OperationCanceledException
                    Exit While
                Catch ex As Exception
                    SyncLock _syncLock
                        _isRunningItem = False
                        _currentFolderName = ""
                    End SyncLock
                    AppLogger.Write("MegaBackgroundQueue", "バックグラウンドループ例外: " & ex.Message, "WARN")
                    hadLoopError = True
                End Try

                If hadLoopError Then
                    Try
                        Await Task.Delay(8000, ct).ConfigureAwait(False)
                    Catch
                        Exit While
                    End Try
                End If
            End While
        End Function

        Private Shared Function HasNonIgnoredSubDirectories(dirPath As String) As Boolean
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return False
            Try
                For Each sd In Directory.GetDirectories(dirPath)
                    Dim nm As String = Path.GetFileName(sd)
                    If Not IsIgnoredDirName(nm) Then Return True
                Next
            Catch
            End Try
            Return False
        End Function

        Private Shared Function IsIgnoredDirName(name As String) As Boolean
            If String.IsNullOrWhiteSpace(name) Then Return True
            If name.StartsWith(".") Then Return True
            If String.Equals(name, "backup", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "_backup", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "System Volume Information", StringComparison.OrdinalIgnoreCase) Then Return True
            Return False
        End Function
    End Class

End Namespace
