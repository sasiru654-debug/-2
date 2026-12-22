Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Models

Namespace Infrastructure

    ''' <summary>
    ''' 常駐プロセス内で定期実行されるバックグラウンド処理の共通インターフェース。
    ''' 今後の機能拡張（固定現像出力先の常時監視、SDカード取込検知、DB自動バックアップ、未送付リマインド等）
    ''' は本インターフェースを実装して ResidentBackgroundHost へ登録するだけで統合できます。
    ''' </summary>
    Public Interface IResidentBackgroundTask
        ReadOnly Property TaskId As String
        ReadOnly Property DisplayName As String
        ReadOnly Property IntervalSeconds As Integer
        Function IsEnabled(cfg As AppConfig) As Boolean
        Function ExecuteTickAsync(cfg As AppConfig, ct As CancellationToken) As Task
    End Interface

    ''' <summary>
    ''' 組み込みの軽量バックグラウンド保守タスク（常駐中のログ保持期限自動整理）
    ''' </summary>
    Public NotInheritable Class DailyLogMaintenanceBackgroundTask
        Implements IResidentBackgroundTask

        Public ReadOnly Property TaskId As String Implements IResidentBackgroundTask.TaskId
            Get
                Return "daily-log-maintenance"
            End Get
        End Property

        Public ReadOnly Property DisplayName As String Implements IResidentBackgroundTask.DisplayName
            Get
                Return "ログ保持期限の自動整理"
            End Get
        End Property

        Public ReadOnly Property IntervalSeconds As Integer Implements IResidentBackgroundTask.IntervalSeconds
            Get
                Return 21600 ' 6時間ごと
            End Get
        End Property

        Public Function IsEnabled(cfg As AppConfig) As Boolean Implements IResidentBackgroundTask.IsEnabled
            Return cfg IsNot Nothing AndAlso cfg.LogRetentionDays > 0
        End Function

        Public Function ExecuteTickAsync(cfg As AppConfig, ct As CancellationToken) As Task Implements IResidentBackgroundTask.ExecuteTickAsync
            If ct.IsCancellationRequested OrElse cfg Is Nothing Then Return Task.CompletedTask
            AppLogger.Configure(cfg.LogDir, cfg.LogRetentionDays)
            Return Task.CompletedTask
        End Function
    End Class

    ''' <summary>
    ''' PhotoTools 常駐モードのバックグラウンドスケジューラ基盤。
    ''' サービス化不要で軽量に待機し、将来の常駐機能を安全にホスティングします。
    ''' </summary>
    Public NotInheritable Class ResidentBackgroundHost
        Implements IDisposable

        Private ReadOnly _syncLock As New Object()
        Private ReadOnly _tasks As New List(Of IResidentBackgroundTask)()
        Private ReadOnly _lastRunUtc As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        Private _cfg As AppConfig = New AppConfig()
        Private _cts As CancellationTokenSource = Nothing
        Private _loopTask As Task = Nothing
        Private _isRunning As Boolean = False
        Private _disposed As Boolean = False

        Public Sub New(Optional initialConfig As AppConfig = Nothing)
            If initialConfig IsNot Nothing Then
                _cfg = initialConfig
            End If
        End Sub

        Public ReadOnly Property IsRunning As Boolean
            Get
                SyncLock _syncLock
                    Return _isRunning
                End SyncLock
            End Get
        End Property

        Public ReadOnly Property RegisteredTasks As IReadOnlyList(Of IResidentBackgroundTask)
            Get
                SyncLock _syncLock
                    Return _tasks.ToList().AsReadOnly()
                End SyncLock
            End Get
        End Property

        Public Sub RegisterTask(taskItem As IResidentBackgroundTask)
            If taskItem Is Nothing Then Throw New ArgumentNullException(NameOf(taskItem))
            SyncLock _syncLock
                If _tasks.Any(Function(t) String.Equals(t.TaskId, taskItem.TaskId, StringComparison.OrdinalIgnoreCase)) Then
                    Return
                End If
                _tasks.Add(taskItem)
            End SyncLock
        End Sub

        Public Sub RegisterDefaultTasks()
            RegisterTask(New DailyLogMaintenanceBackgroundTask())
        End Sub

        Public Sub ReloadConfig(cfg As AppConfig)
            If cfg Is Nothing Then Return
            SyncLock _syncLock
                _cfg = cfg
            End SyncLock
        End Sub

        Public Sub Start(Optional cfg As AppConfig = Nothing)
            SyncLock _syncLock
                If _disposed Then Return
                If cfg IsNot Nothing Then _cfg = cfg
                If _isRunning Then Return

                _cts = New CancellationTokenSource()
                _isRunning = True
                Dim token As CancellationToken = _cts.Token
                _loopTask = Task.Run(Function() RunLoopAsync(token), token)
            End SyncLock
            AppLogger.Write("ResidentBackgroundHost", String.Format("常駐バックグラウンドホストを開始しました（登録タスク: {0}件）", RegisteredTasks.Count), "INFO")
        End Sub

        Public Sub StopHost()
            Dim ctsToCancel As CancellationTokenSource = Nothing
            Dim runningTask As Task = Nothing
            SyncLock _syncLock
                If Not _isRunning Then Return
                _isRunning = False
                ctsToCancel = _cts
                _cts = Nothing
                runningTask = _loopTask
                _loopTask = Nothing
            End SyncLock

            If ctsToCancel IsNot Nothing Then
                Try
                    ctsToCancel.Cancel()
                Catch
                End Try
            End If

            If runningTask IsNot Nothing Then
                Try
                    runningTask.Wait(1500)
                Catch
                End Try
            End If

            If ctsToCancel IsNot Nothing Then
                Try
                    ctsToCancel.Dispose()
                Catch
                End Try
            End If
            AppLogger.Write("ResidentBackgroundHost", "常駐バックグラウンドホストを停止しました。", "INFO")
        End Sub

        ''' <summary>
        ''' 登録済みの有効なタスクを1回分即時実行する（手動テスト・起動直後チェック用）
        ''' </summary>
        Public Async Function TriggerAllEnabledNowAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer)
            Dim snapshotTasks As List(Of IResidentBackgroundTask)
            Dim snapshotCfg As AppConfig
            SyncLock _syncLock
                snapshotTasks = _tasks.ToList()
                snapshotCfg = _cfg
            End SyncLock

            Dim executed As Integer = 0
            For Each t In snapshotTasks
                If ct.IsCancellationRequested Then Exit For
                Try
                    If Not t.IsEnabled(snapshotCfg) Then Continue For
                    Await t.ExecuteTickAsync(snapshotCfg, ct).ConfigureAwait(False)
                    SyncLock _syncLock
                        _lastRunUtc(t.TaskId) = DateTime.UtcNow
                    End SyncLock
                    executed += 1
                Catch ex As OperationCanceledException
                    Exit For
                Catch ex As Exception
                    AppLogger.WriteError("ResidentBackgroundHost", ex, "Task:" & t.TaskId)
                End Try
            Next
            Return executed
        End Function

        Private Async Function RunLoopAsync(ct As CancellationToken) As Task
            Using timer As New PeriodicTimer(TimeSpan.FromSeconds(5))
                Try
                    While Await timer.WaitForNextTickAsync(ct).ConfigureAwait(False)
                        Await RunDueTasksAsync(ct).ConfigureAwait(False)
                    End While
                Catch ex As OperationCanceledException
                    ' 正常停止
                Catch ex As Exception
                    AppLogger.WriteError("ResidentBackgroundHost", ex, "RunLoopAsync")
                End Try
            End Using
        End Function

        Private Async Function RunDueTasksAsync(ct As CancellationToken) As Task
            Dim snapshotTasks As List(Of IResidentBackgroundTask)
            Dim snapshotCfg As AppConfig
            SyncLock _syncLock
                snapshotTasks = _tasks.ToList()
                snapshotCfg = _cfg
            End SyncLock

            Dim nowUtc As DateTime = DateTime.UtcNow
            For Each t In snapshotTasks
                If ct.IsCancellationRequested Then Exit For
                Dim shouldRun As Boolean = False
                Dim intervalSec As Integer = Math.Max(1, t.IntervalSeconds)
                SyncLock _syncLock
                    Dim prev As DateTime
                    If Not _lastRunUtc.TryGetValue(t.TaskId, prev) Then
                        shouldRun = True
                    ElseIf (nowUtc - prev).TotalSeconds >= intervalSec Then
                        shouldRun = True
                    End If
                End SyncLock

                If Not shouldRun Then Continue For

                Try
                    If t.IsEnabled(snapshotCfg) Then
                        Await t.ExecuteTickAsync(snapshotCfg, ct).ConfigureAwait(False)
                    End If
                Catch ex As OperationCanceledException
                    Exit For
                Catch ex As Exception
                    AppLogger.WriteError("ResidentBackgroundHost", ex, "Task:" & t.TaskId)
                Finally
                    SyncLock _syncLock
                        _lastRunUtc(t.TaskId) = DateTime.UtcNow
                    End SyncLock
                End Try
            Next
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            SyncLock _syncLock
                If _disposed Then Return
                _disposed = True
            End SyncLock
            StopHost()
        End Sub
    End Class

End Namespace
