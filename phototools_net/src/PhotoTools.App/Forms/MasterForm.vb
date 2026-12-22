Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class MasterForm

        Private _cfg As AppConfig = New AppConfig()
        Private _currentStage As PhotoStage = PhotoStage.Working
        Private _stageRecords As List(Of StageDateRecord) = New List(Of StageDateRecord)()
        Private _isBusy As Boolean = False
        Private _isInitialized As Boolean = False
        Private _suppressYearEvent As Boolean = False
        Private _suppressStageRadioEvent As Boolean = False
        Private _pendingFocusDate As String = ""
        Private _pendingStageHint As String = ""
        Private _lastDoubleClickLaunchUtc As DateTime = DateTime.MinValue
        Private ReadOnly _countRefreshedStages As New HashSet(Of PhotoStage)()
        Private _workingHasLiveScanned As Boolean = False
        Private _workingDirtyWhileInactive As Boolean = False
        Private _pendingWorkingAutoRefresh As Boolean = False
        Private ReadOnly _workingWatchers As New List(Of FileSystemWatcher)()
        Private ReadOnly _watcherIsDevOnlyMap As New Dictionary(Of FileSystemWatcher, Boolean)()
        Private _workingWatchDebounceTimer As System.Windows.Forms.Timer = Nothing
        Private _workingCooldownUiTimer As System.Windows.Forms.Timer = Nothing
        Private _workingAutoRefreshCooldownUntilUtc As DateTime = DateTime.MinValue
        Private _workingChangePendingDuringCooldown As Boolean = False
        Private _megaBusyScope As IDisposable = Nothing
        Private _lastMegaQueueSummary As String = ""
        Private ReadOnly _megaEnqueueDebounceLock As New Object()
        Private ReadOnly _megaEnqueueDebounceMap As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _workingDateKeysLock As New Object()
        Private _workingDateKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        Public Sub New()
            If LicenseManager.UsageMode <> LicenseUsageMode.Designtime Then
                _cfg = ConfigService.Load()
            End If
            InitializeComponent()
        End Sub

        Public Sub New(cfg As AppConfig)
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
        End Sub

        Public Sub New(cfg As AppConfig, initialFocusDate As String, Optional initialStageHint As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _pendingFocusDate = If(initialFocusDate, "").Trim()
            _pendingStageHint = If(initialStageHint, "").Trim()
            InitializeComponent()
        End Sub

        Private Async Sub MasterForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Dim asmVer As Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version
            If asmVer IsNot Nothing Then
                Me.Text = String.Format("PhotoTools Master — 総合管理 v{0}", GitHubUpdateService.FormatVersionShort(asmVer))
            End If
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicMaster)
            _suppressYearEvent = True
            Try
                cmbArchiveYear.Items.Clear()
                cmbArchiveYear.Items.Add("すべて")
                cmbArchiveYear.SelectedIndex = 0
                cmbProgressFilter.Items.Clear()
                cmbProgressFilter.Items.AddRange(New Object() {"すべて", "未送付あり", "現像待ち (RAWあり/現像0)", "フォルダ名ズレあり"})
                cmbProgressFilter.SelectedIndex = 0
            Finally
                _suppressYearEvent = False
            End Try
            If Not String.IsNullOrWhiteSpace(_pendingStageHint) Then
                Dim hinted As PhotoStage? = ParseStageHint(_pendingStageHint)
                If hinted.HasValue Then
                    SetStageRadioSilently(hinted.Value)
                End If
            End If
            _isInitialized = True
            EnsureWorkingWatchDebounceTimer()
            EnsureWorkingCooldownUiTimer()
            AddHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
            UpdateLogButtonBadge()
            AppLogger.Write("MasterForm", "マスター画面を開きました (Stage=" & _currentStage.ToString() & ")", "INFO")
            Dim initialLiveScan As Boolean = (_currentStage = PhotoStage.Working)
            Await RefreshCurrentStageAsync(forceLiveScan:=initialLiveScan, refreshCountsFromDisk:=True)
            StartWorkingWatchers()
            MegaBackgroundQueueService.ConfigureAndStart(_cfg)
            UpdateStageRootsBanner()
            If Not String.IsNullOrWhiteSpace(_pendingFocusDate) Then
                Dim fd As String = _pendingFocusDate
                Dim sh As String = _pendingStageHint
                _pendingFocusDate = ""
                _pendingStageHint = ""
                Await FocusDateAsync(fd, sh)
            End If
        End Sub

        Private Sub MasterForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            RemoveHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
            If _megaBusyScope IsNot Nothing Then
                Try
                    _megaBusyScope.Dispose()
                Catch
                Finally
                    _megaBusyScope = Nothing
                End Try
            End If
            StopWorkingWatchers()
            If _workingWatchDebounceTimer IsNot Nothing Then
                Try
                    _workingWatchDebounceTimer.Stop()
                    RemoveHandler _workingWatchDebounceTimer.Tick, AddressOf WorkingWatchDebounceTimer_Tick
                    _workingWatchDebounceTimer.Dispose()
                Catch
                Finally
                    _workingWatchDebounceTimer = Nothing
                End Try
            End If
            If _workingCooldownUiTimer IsNot Nothing Then
                Try
                    _workingCooldownUiTimer.Stop()
                    RemoveHandler _workingCooldownUiTimer.Tick, AddressOf WorkingCooldownUiTimer_Tick
                    _workingCooldownUiTimer.Dispose()
                Catch
                Finally
                    _workingCooldownUiTimer = Nothing
                End Try
            End If
        End Sub

        Private Async Sub MasterForm_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
            Try
                ' 1. まず専用ファイル (github_update.json) の GitHub リポジトリで最新リリースを確認
                Dim ghRes As GitHubUpdateCheckResult = Await GitHubUpdateService.CheckLatestReleaseAsync()
                If ghRes IsNot Nothing AndAlso ghRes.Success AndAlso ghRes.HasUpdate AndAlso Not IsDisposed Then
                    Dim latestStr As String = GitHubUpdateService.FormatVersionShort(ghRes.LatestVersion)
                    Dim curStr As String = GitHubUpdateService.FormatVersionShort(ghRes.CurrentVersion)
                    AppendLiveLog(String.Format("GitHubで新しいバージョンを検出しました: v{0} (現在 v{1})", latestStr, curStr))
                    Dim promptMsg As String = String.Format(
                        "GitHub に新しいバージョンの PhotoTools (v{0}) が公開されています（現在: v{1}）。{2}今すぐ GitHub から更新しますか？",
                        latestStr, curStr, Environment.NewLine)
                    Dim ans As DialogResult = MessageBox.Show(Me, promptMsg, "GitHubアップデート確認", MessageBoxButtons.YesNo, MessageBoxIcon.Information)
                    If ans = DialogResult.Yes AndAlso Not IsDisposed Then
                        AppWindowManager.OpenAboutDialog(Me, ghRes, startDownloadOnShown:=True)
                    End If
                    Return
                End If

                ' 2. ClickOnce 環境で GitHub 更新がない場合のみ従来のローカル発行チェックを補助実行
                Dim upd As ClickOnceUpdateCheckResult = Await Task.Run(Function() ClickOnceUpdateService.CheckForLocalPublishUpdate("PhotoTools.App.application", "D:\PhotoTools_Net\publish\ClickOnce"))
                If upd IsNot Nothing AndAlso upd.HasUpdate AndAlso Not IsDisposed Then
                    AppendLiveLog(String.Format("新しいバージョンを検出しました: v{0} (現在 v{1})", upd.LatestVersion, upd.CurrentVersion))
                    Dim ans As DialogResult = MessageBox.Show(Me,
                        String.Format("新しいバージョンの PhotoTools (v{0}) が公開されています（現在: v{1}）。{2}今すぐ更新をインストールしますか？",
                            upd.LatestVersion, upd.CurrentVersion, Environment.NewLine),
                        "アップデート確認", MessageBoxButtons.YesNo, MessageBoxIcon.Information)
                    If ans = DialogResult.Yes Then
                        If ClickOnceUpdateService.LaunchInstaller(upd.InstallerPath) Then
                            Application.Exit()
                        Else
                            MessageBox.Show(Me, "更新インストーラーを起動できませんでした:" & Environment.NewLine & upd.InstallerPath,
                                "更新エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        End If
                    End If
                End If
            Catch
            End Try
        End Sub

        Private Sub AppendLiveLog(msg As String)
            If Not String.IsNullOrWhiteSpace(msg) Then
                AppLogger.Write("MasterForm", msg, "INFO")
            End If
            If IsDisposed OrElse Disposing OrElse txtLiveLog Is Nothing OrElse lblStatusBar Is Nothing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of String)(AddressOf AppendLiveLog), msg)
                Return
            End If
            Dim line As String = String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, msg, ControlChars.CrLf)
            txtLiveLog.AppendText(line)
            lblStatusBar.Text = msg
        End Sub

        Private Sub UpdateLogButtonBadge()
            If IsDisposed OrElse Disposing OrElse btnOpenLogs Is Nothing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(AddressOf UpdateLogButtonBadge))
                Return
            End If
            Dim errCnt As Integer = AppLogger.GetTodayErrorCount()
            If errCnt > 0 Then
                btnOpenLogs.Text = String.Format("ログ確認 (異常{0})", errCnt)
                btnOpenLogs.BackColor = Color.FromArgb(185, 28, 28)
            Else
                btnOpenLogs.Text = "ログ確認"
                btnOpenLogs.BackColor = Color.FromArgb(15, 118, 110)
            End If
        End Sub

        Private Sub SetBusy(busy As Boolean, statusText As String)
            _isBusy = busy
            If busy Then
                If _megaBusyScope Is Nothing Then
                    _megaBusyScope = MegaBackgroundQueueService.BeginBusyScope()
                End If
            Else
                If _megaBusyScope IsNot Nothing Then
                    Try
                        _megaBusyScope.Dispose()
                    Catch
                    Finally
                        _megaBusyScope = Nothing
                    End Try
                End If
            End If
            progressBar.Style = If(busy, ProgressBarStyle.Marquee, ProgressBarStyle.Blocks)
            btnRefreshView.Enabled = Not busy
            btnRunCheck.Enabled = Not busy
            btnSyncAllMismatches.Enabled = Not busy
            btnFixArchivePeriods.Enabled = Not busy
            btnSyncLedger.Enabled = Not busy
            lblStatusBar.Text = If(busy, statusText, ComposeIdleStatusBarText(statusText))
            UpdateSelectionUi()
        End Sub

        Private Function ComposeIdleStatusBarText(baseText As String) As String
            Dim parts As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(baseText) Then parts.Add(baseText)
            Dim remainSec As Integer = GetRemainingCooldownSeconds()
            If _currentStage = PhotoStage.Working AndAlso remainSec > 0 Then
                If _workingChangePendingDuringCooldown Then
                    parts.Add(String.Format("自動更新インターバル中(変更保留・残り{0}秒)", remainSec))
                Else
                    parts.Add(String.Format("自動更新インターバル中(残り{0}秒)", remainSec))
                End If
            End If
            If Not String.IsNullOrWhiteSpace(_lastMegaQueueSummary) Then
                parts.Add(_lastMegaQueueSummary)
            End If
            Return String.Join("  |  ", parts)
        End Function

        Private Sub OnMegaQueueStatusChanged(snapshot As MegaQueueStatusSnapshot)
            If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            Dim summary As String = If(snapshot IsNot Nothing, snapshot.SummaryText, "")
            Try
                BeginInvoke(New Action(Sub()
                                           _lastMegaQueueSummary = summary
                                           If Not _isBusy AndAlso lblStatusBar IsNot Nothing Then
                                               lblStatusBar.Text = ComposeIdleStatusBarText(String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
                                           End If
                                       End Sub))
            Catch
            End Try
        End Sub

        Private Async Function RefreshCurrentStageAsync(Optional forceLiveScan As Boolean = False,
                                                        Optional refreshCountsFromDisk As Boolean = False,
                                                        Optional isAutoRefresh As Boolean = False) As Task
            If Not _isInitialized OrElse _isBusy Then Return
            Dim stage As PhotoStage = _currentStage
            Dim shouldRefreshCounts As Boolean = forceLiveScan OrElse refreshCountsFromDisk OrElse Not _countRefreshedStages.Contains(stage)
            Dim busyStatus As String = If(isAutoRefresh,
                                          "作業用フォルダの変化を反映中...",
                                          If(forceLiveScan, "実フォルダを再スキャン・写真枚数を集計中...", If(shouldRefreshCounts, "一覧読込＆写真枚数を更新中...", "SQLiteキャッシュ／一覧を読み込み中...")))
            SetBusy(True, busyStatus)
            UpdateStageRootsBanner()
            Try
                Dim cfgRef As AppConfig = _cfg
                Dim usedCache As Boolean = False
                Dim scanLogCallback As Action(Of String) = If(isAutoRefresh, CType(Nothing, Action(Of String)), AddressOf AppendLiveLog)
                Dim list As List(Of StageDateRecord) = Await Task.Run(Function()
                                                                          If Not forceLiveScan Then
                                                                              Try
                                                                                  DbMigrationService.EnsureInitializedAndMigrated(cfgRef)
                                                                                  Dim cached As List(Of StageDateRecord) = SqliteDbService.QueryStageDateRecordsFromCache(stage, cfgRef)
                                                                                  If cached IsNot Nothing AndAlso cached.Count > 0 Then
                                                                                      usedCache = True
                                                                                      If shouldRefreshCounts Then
                                                                                          FolderCountCacheService.RefreshStageRecordCountsFromDisk(cached, cfgRef)
                                                                                      End If
                                                                                      Return cached
                                                                                  End If
                                                                              Catch dbEx As Exception
                                                                                  AppLogger.WriteError("MasterForm", dbEx, "QueryStageDateRecordsFromCache")
                                                                              End Try
                                                                          End If
                                                                          Dim scanned As List(Of StageDateRecord) = MasterStageService.ScanStage(stage, cfgRef, scanLogCallback)
                                                                          Try
                                                                              DbMigrationService.SyncScannedStageToDb(stage, scanned, cfgRef, scanLogCallback)
                                                                              FolderCountCacheService.EnrichStageRecordsWithDbStats(scanned, cfgRef)
                                                                              If stage = PhotoStage.Working OrElse stage = PhotoStage.Completed Then
                                                                                  MegaBackgroundQueueService.TriggerDbIdleScan(cfgRef)
                                                                              End If
                                                                          Catch syncEx As Exception
                                                                              AppLogger.WriteError("MasterForm", syncEx, "SyncScannedStageToDb")
                                                                              Try
                                                                                  FolderCountCacheService.EnrichStageRecordsWithDbStats(scanned, cfgRef)
                                                                                  If shouldRefreshCounts Then
                                                                                      FolderCountCacheService.RefreshStageRecordCountsFromDisk(scanned, cfgRef)
                                                                                  End If
                                                                              Catch
                                                                              End Try
                                                                          End Try
                                                                          Return scanned
                                                                      End Function)
                _stageRecords = If(list, New List(Of StageDateRecord)())
                If shouldRefreshCounts Then
                    _countRefreshedStages.Add(stage)
                End If
                If stage = PhotoStage.Working Then
                    UpdateWorkingDateKeySnapshot(_stageRecords)
                    If forceLiveScan OrElse Not usedCache Then
                        _workingHasLiveScanned = True
                        _workingDirtyWhileInactive = False
                    End If
                End If

                If stage = PhotoStage.Archive Then
                    _suppressYearEvent = True
                    Try
                        Dim prevYear As String = If(cmbArchiveYear.SelectedItem IsNot Nothing, cmbArchiveYear.SelectedItem.ToString(), "すべて")
                        cmbArchiveYear.Items.Clear()
                        cmbArchiveYear.Items.Add("すべて")
                        For Each y In _stageRecords.Select(Function(x) x.YearText).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct().OrderByDescending(Function(s) s)
                            cmbArchiveYear.Items.Add(y)
                        Next
                        Dim idx As Integer = cmbArchiveYear.Items.IndexOf(prevYear)
                        cmbArchiveYear.SelectedIndex = If(idx >= 0, idx, 0)
                        cmbArchiveYear.Enabled = True
                    Finally
                        _suppressYearEvent = False
                    End Try
                Else
                    cmbArchiveYear.Enabled = False
                End If

                RenderStageList()
                If isAutoRefresh Then
                    AppendLiveLog(String.Format("作業用フォルダの変化を検知し一覧を自動更新しました（{0}件）", _stageRecords.Count))
                ElseIf usedCache Then
                    AppendLiveLog(String.Format("SQLiteキャッシュから {0} を表示しました（{1}件{2}）。実フォルダ構成の最新化は「再スキャン (最新化)」を実行してください。",
                                                GetStageLabel(stage),
                                                _stageRecords.Count,
                                                If(shouldRefreshCounts, "／写真枚数更新済", "")))
                End If
            Catch ex As Exception
                If isAutoRefresh Then
                    AppLogger.WriteError("MasterForm", ex, "RefreshCurrentStageAsync.AutoRefresh")
                    AppendLiveLog("作業用フォルダ自動更新エラー: " & ex.Message)
                    UpdateLogButtonBadge()
                Else
                    AppendLiveLog("スキャンエラー: " & ex.Message)
                    ErrorReportDialog.ShowError(Me, "スキャンエラー", "MasterForm", ex, "RefreshCurrentStageAsync")
                    UpdateLogButtonBadge()
                End If
            Finally
                If isAutoRefresh AndAlso _currentStage = PhotoStage.Working Then
                    StartWorkingAutoRefreshCooldown()
                End If
                SetBusy(False, String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
                UpdateStageRootsBanner()
                If _pendingWorkingAutoRefresh AndAlso Not IsDisposed AndAlso Not Disposing Then
                    _pendingWorkingAutoRefresh = False
                    If _currentStage = PhotoStage.Working AndAlso Not AppWindowManager.HasActiveArchiveMoves Then
                        BeginInvoke(New Action(AddressOf ScheduleWorkingDebounceOnUi))
                    End If
                End If
            End Try
        End Function

        Private Sub EnsureWorkingWatchDebounceTimer()
            If _workingWatchDebounceTimer IsNot Nothing Then Return
            _workingWatchDebounceTimer = New System.Windows.Forms.Timer() With {
                .Interval = 900
            }
            AddHandler _workingWatchDebounceTimer.Tick, AddressOf WorkingWatchDebounceTimer_Tick
        End Sub

        Private Sub EnsureWorkingCooldownUiTimer()
            If _workingCooldownUiTimer IsNot Nothing Then Return
            _workingCooldownUiTimer = New System.Windows.Forms.Timer() With {
                .Interval = 1000
            }
            AddHandler _workingCooldownUiTimer.Tick, AddressOf WorkingCooldownUiTimer_Tick
        End Sub

        Private Function GetRemainingCooldownSeconds() As Integer
            If _workingAutoRefreshCooldownUntilUtc <= DateTime.UtcNow Then Return 0
            Return Math.Max(1, CInt(Math.Ceiling((_workingAutoRefreshCooldownUntilUtc - DateTime.UtcNow).TotalSeconds)))
        End Function

        Private Sub StartWorkingAutoRefreshCooldown()
            Dim cooldownSec As Integer = If(_cfg IsNot Nothing, Math.Max(5, Math.Min(300, _cfg.WorkingAutoRefreshCooldownSeconds)), 30)
            _workingAutoRefreshCooldownUntilUtc = DateTime.UtcNow.AddSeconds(cooldownSec)
            _workingChangePendingDuringCooldown = False
            EnsureWorkingCooldownUiTimer()
            If _workingCooldownUiTimer IsNot Nothing AndAlso Not _workingCooldownUiTimer.Enabled Then
                _workingCooldownUiTimer.Start()
            End If
            UpdateStageRootsBanner()
        End Sub

        Private Sub ClearWorkingAutoRefreshCooldown()
            _workingAutoRefreshCooldownUntilUtc = DateTime.MinValue
            _workingChangePendingDuringCooldown = False
            If _workingCooldownUiTimer IsNot Nothing AndAlso _workingCooldownUiTimer.Enabled Then
                _workingCooldownUiTimer.Stop()
            End If
            UpdateStageRootsBanner()
        End Sub

        Private Sub WorkingCooldownUiTimer_Tick(sender As Object, e As EventArgs)
            If IsDisposed OrElse Disposing Then
                If _workingCooldownUiTimer IsNot Nothing Then _workingCooldownUiTimer.Stop()
                Return
            End If
            Dim remainSec As Integer = GetRemainingCooldownSeconds()
            If remainSec <= 0 Then
                If _workingCooldownUiTimer IsNot Nothing Then _workingCooldownUiTimer.Stop()
                Dim hadPending As Boolean = _workingChangePendingDuringCooldown
                _workingChangePendingDuringCooldown = False
                _workingAutoRefreshCooldownUntilUtc = DateTime.MinValue
                UpdateStageRootsBanner()
                If Not _isBusy AndAlso lblStatusBar IsNot Nothing Then
                    lblStatusBar.Text = ComposeIdleStatusBarText(String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
                End If
                If hadPending AndAlso _currentStage = PhotoStage.Working AndAlso Not AppWindowManager.HasActiveArchiveMoves Then
                    ScheduleWorkingDebounceOnUi()
                End If
                Return
            End If

            UpdateStageRootsBanner()
            If Not _isBusy AndAlso lblStatusBar IsNot Nothing Then
                lblStatusBar.Text = ComposeIdleStatusBarText(String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
            End If
        End Sub

        Private Sub UpdateWorkingDateKeySnapshot(records As IEnumerable(Of StageDateRecord))
            Dim nextKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If records IsNot Nothing Then
                For Each rec In records
                    If rec IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.DateKey) Then
                        nextKeys.Add(rec.DateKey.Trim())
                    End If
                Next
            End If
            SyncLock _workingDateKeysLock
                _workingDateKeys = nextKeys
            End SyncLock
        End Sub

        Private Sub StartWorkingWatchers()
            StopWorkingWatchers()
            If _cfg Is Nothing OrElse IsDisposed OrElse Disposing Then Return

            Dim targets As New List(Of Tuple(Of String, Boolean))()
            Dim seenRoots As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim addRoot As Action(Of String, Boolean) =
                Sub(rawPath As String, isDevOnly As Boolean)
                    If String.IsNullOrWhiteSpace(rawPath) Then Return
                    Dim normPath As String = rawPath.Trim().TrimEnd("\"c, "/"c)
                    If normPath.Length = 2 AndAlso normPath(1) = ":"c Then
                        normPath &= "\"
                    End If
                    If String.IsNullOrWhiteSpace(normPath) OrElse Not Directory.Exists(normPath) Then Return
                    If seenRoots.Add(normPath) Then
                        targets.Add(Tuple.Create(normPath, isDevOnly))
                    End If
                End Sub

            addRoot(_cfg.ImportRoot2, False)
            addRoot(_cfg.RawSaveRoot2, False)
            addRoot(_cfg.DevelopedRoot, True)

            For Each t In targets
                Dim rootPath As String = t.Item1
                Dim isDevOnly As Boolean = t.Item2
                Try
                    Dim fsw As New FileSystemWatcher(rootPath) With {
                        .IncludeSubdirectories = True,
                        .InternalBufferSize = 32768,
                        .NotifyFilter = NotifyFilters.DirectoryName Or NotifyFilters.FileName Or NotifyFilters.LastWrite
                    }
                    AddHandler fsw.Created, AddressOf OnWorkingFsEvent
                    AddHandler fsw.Deleted, AddressOf OnWorkingFsEvent
                    AddHandler fsw.Changed, AddressOf OnWorkingFsEvent
                    AddHandler fsw.Renamed, AddressOf OnWorkingFsRenamed
                    AddHandler fsw.Error, AddressOf OnWorkingWatcherError
                    SyncLock _workingDateKeysLock
                        _watcherIsDevOnlyMap(fsw) = isDevOnly
                    End SyncLock
                    fsw.EnableRaisingEvents = True
                    _workingWatchers.Add(fsw)
                Catch ex As Exception
                    AppLogger.Write("MasterForm", String.Format("作業用フォルダ監視の開始をスキップ ({0}): {1}", rootPath, ex.Message), "WARN")
                End Try
            Next

            If _workingWatchers.Count > 0 Then
                AppLogger.Write("MasterForm", String.Format("作業用フォルダの自動監視を開始しました（対象: {0}ルート）", _workingWatchers.Count), "INFO")
            End If
        End Sub

        Private Sub StopWorkingWatchers()
            If _workingWatchDebounceTimer IsNot Nothing Then
                Try
                    _workingWatchDebounceTimer.Stop()
                Catch
                End Try
            End If
            For Each fsw In _workingWatchers
                Try
                    fsw.EnableRaisingEvents = False
                    RemoveHandler fsw.Created, AddressOf OnWorkingFsEvent
                    RemoveHandler fsw.Deleted, AddressOf OnWorkingFsEvent
                    RemoveHandler fsw.Changed, AddressOf OnWorkingFsEvent
                    RemoveHandler fsw.Renamed, AddressOf OnWorkingFsRenamed
                    RemoveHandler fsw.Error, AddressOf OnWorkingWatcherError
                    fsw.Dispose()
                Catch
                End Try
            Next
            _workingWatchers.Clear()
            SyncLock _workingDateKeysLock
                _watcherIsDevOnlyMap.Clear()
            End SyncLock
        End Sub

        Private Sub RestartWorkingWatchers()
            StartWorkingWatchers()
            UpdateStageRootsBanner()
        End Sub

        Private Sub OnWorkingFsEvent(sender As Object, e As FileSystemEventArgs)
            If e Is Nothing Then Return
            TryEnqueueDevelopedFolderForMega(sender, e.FullPath, e.ChangeType)
            If Not IsRelevantWorkingWatcherEvent(sender, e.FullPath, e.ChangeType) Then Return
            NotifyWorkingFolderChanged()
        End Sub

        Private Sub OnWorkingFsRenamed(sender As Object, e As RenamedEventArgs)
            If e Is Nothing Then Return
            TryEnqueueDevelopedFolderForMega(sender, e.FullPath, WatcherChangeTypes.Renamed)
            Dim relevant As Boolean = IsRelevantWorkingWatcherEvent(sender, e.FullPath, WatcherChangeTypes.Renamed) OrElse
                                      IsRelevantWorkingWatcherEvent(sender, e.OldFullPath, WatcherChangeTypes.Renamed)
            If Not relevant Then Return
            NotifyWorkingFolderChanged()
        End Sub

        Private Sub TryEnqueueDevelopedFolderForMega(sender As Object, fullPath As String, changeType As WatcherChangeTypes)
            If changeType <> WatcherChangeTypes.Created AndAlso changeType <> WatcherChangeTypes.Renamed Then Return
            If String.IsNullOrWhiteSpace(fullPath) OrElse _cfg Is Nothing Then Return
            Dim fsw As FileSystemWatcher = TryCast(sender, FileSystemWatcher)
            If fsw Is Nothing Then Return
            Dim isDevOnly As Boolean = False
            SyncLock _workingDateKeysLock
                If Not _watcherIsDevOnlyMap.TryGetValue(fsw, isDevOnly) OrElse Not isDevOnly Then Return
            End SyncLock
            Try
                ' 管理ファイル・一時ファイルの作成ではキュー投入チェック自体をスキップ
                Dim fileName As String = Path.GetFileName(fullPath)
                If String.IsNullOrWhiteSpace(fileName) OrElse fileName.StartsWith("~$", StringComparison.OrdinalIgnoreCase) Then Return
                Dim ext As String = Path.GetExtension(fileName)
                If String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".ini", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".part", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".crdownload", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".db", StringComparison.OrdinalIgnoreCase) Then
                    Return
                End If

                Dim parentDir As String = Path.GetDirectoryName(fullPath)
                If String.IsNullOrWhiteSpace(parentDir) Then Return

                ' 大量画像書き出し時に数百回連続でディスクI/Oが走らないようフォルダ単位で15秒デバウンス
                Dim normParent As String = ConfigService.NormalizeDirPath(parentDir)
                Dim nowUtc As DateTime = DateTime.UtcNow
                SyncLock _megaEnqueueDebounceLock
                    Dim nextAllowed As DateTime = DateTime.MinValue
                    If _megaEnqueueDebounceMap.TryGetValue(normParent, nextAllowed) AndAlso nowUtc < nextAllowed Then
                        Return
                    End If
                    _megaEnqueueDebounceMap(normParent) = nowUtc.AddSeconds(15)
                    If _megaEnqueueDebounceMap.Count > 128 Then
                        Dim stale As List(Of String) = _megaEnqueueDebounceMap.Where(Function(kv) kv.Value < nowUtc).Select(Function(kv) kv.Key).ToList()
                        For Each k In stale
                            _megaEnqueueDebounceMap.Remove(k)
                        Next
                    End If
                End SyncLock

                If File.Exists(fullPath) AndAlso Directory.Exists(normParent) Then
                    MegaBackgroundQueueService.EnqueueFolder(normParent, _cfg, priorityHigh:=False)
                End If
            Catch
            End Try
        End Sub

        Private Sub OnWorkingWatcherError(sender As Object, e As ErrorEventArgs)
            Dim exMsg As String = If(e IsNot Nothing AndAlso e.GetException() IsNot Nothing, e.GetException().Message, "unknown")
            AppLogger.Write("MasterForm", "作業用フォルダ監視で通知エラーが発生したため再同期します: " & exMsg, "WARN")
            NotifyWorkingFolderChanged()
        End Sub

        Private Function IsRelevantWorkingWatcherEvent(sender As Object, fullPath As String, changeType As WatcherChangeTypes) As Boolean
            If String.IsNullOrWhiteSpace(fullPath) Then Return False
            ' バックグラウンド MEGA リンク保存による自己書込では画面の再スキャンを起こさない
            If MegaBackgroundQueueService.IsRecentlyWrittenBySelf(fullPath) Then Return False

            Dim fileName As String = Path.GetFileName(fullPath)
            If Not String.IsNullOrWhiteSpace(fileName) Then
                If String.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(fileName, "thumbs.db", StringComparison.OrdinalIgnoreCase) OrElse
                   fileName.StartsWith("~$", StringComparison.OrdinalIgnoreCase) Then
                    Return False
                End If
                Dim ext As String = Path.GetExtension(fileName)
                If String.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".part", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ext, ".crdownload", StringComparison.OrdinalIgnoreCase) Then
                    Return False
                End If

                If changeType = WatcherChangeTypes.Changed Then
                    Dim isDir As Boolean = False
                    Try
                        isDir = Directory.Exists(fullPath)
                    Catch
                    End Try
                    If Not isDir Then
                        Dim isMetaFile As Boolean = String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase) OrElse
                                                    String.Equals(ext, ".json", StringComparison.OrdinalIgnoreCase)
                        If Not isMetaFile Then Return False
                    End If
                End If
            End If

            Dim fsw As FileSystemWatcher = TryCast(sender, FileSystemWatcher)
            Dim isDevOnly As Boolean = False
            Dim hasMapEntry As Boolean = False
            If fsw IsNot Nothing Then
                SyncLock _workingDateKeysLock
                    hasMapEntry = _watcherIsDevOnlyMap.TryGetValue(fsw, isDevOnly)
                End SyncLock
            End If
            If hasMapEntry AndAlso isDevOnly Then
                Dim rootPath As String = If(fsw.Path, "").TrimEnd("\"c, "/"c)
                Dim rel As String = fullPath
                If Not String.IsNullOrWhiteSpace(rootPath) AndAlso fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase) Then
                    rel = fullPath.Substring(rootPath.Length).TrimStart("\"c, "/"c)
                End If
                If String.IsNullOrWhiteSpace(rel) Then Return False
                Dim slashIdx As Integer = rel.IndexOfAny(New Char() {"\"c, "/"c})
                Dim topSegment As String = If(slashIdx >= 0, rel.Substring(0, slashIdx), rel).Trim()
                If String.IsNullOrWhiteSpace(topSegment) Then Return False
                SyncLock _workingDateKeysLock
                    If _workingDateKeys.Count = 0 Then Return False
                    Return _workingDateKeys.Contains(topSegment)
                End SyncLock
            End If

            Return True
        End Function

        Private Sub NotifyWorkingFolderChanged()
            If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            Try
                BeginInvoke(New Action(AddressOf ScheduleWorkingDebounceOnUi))
            Catch
            End Try
        End Sub

        Private Sub ScheduleWorkingDebounceOnUi()
            If IsDisposed OrElse Disposing OrElse Not _isInitialized Then Return
            If _currentStage <> PhotoStage.Working Then
                _workingDirtyWhileInactive = True
                Return
            End If
            If AppWindowManager.HasActiveArchiveMoves Then
                _workingDirtyWhileInactive = True
                Return
            End If
            If _isBusy Then
                _pendingWorkingAutoRefresh = True
                Return
            End If
            ' 自動更新後のインターバル中は即座に再更新せず保留し、終了後にまとめて1回更新する
            If GetRemainingCooldownSeconds() > 0 Then
                _workingChangePendingDuringCooldown = True
                UpdateStageRootsBanner()
                If lblStatusBar IsNot Nothing Then
                    lblStatusBar.Text = ComposeIdleStatusBarText(String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
                End If
                Return
            End If
            If _workingWatchDebounceTimer IsNot Nothing Then
                _workingWatchDebounceTimer.Stop()
                _workingWatchDebounceTimer.Start()
            End If
        End Sub

        Private Async Sub WorkingWatchDebounceTimer_Tick(sender As Object, e As EventArgs)
            If _workingWatchDebounceTimer IsNot Nothing Then
                _workingWatchDebounceTimer.Stop()
            End If
            If IsDisposed OrElse Disposing OrElse Not _isInitialized Then Return
            If _currentStage <> PhotoStage.Working Then
                _workingDirtyWhileInactive = True
                Return
            End If
            If AppWindowManager.HasActiveArchiveMoves Then
                _workingDirtyWhileInactive = True
                Return
            End If
            If _isBusy Then
                _pendingWorkingAutoRefresh = True
                Return
            End If
            If GetRemainingCooldownSeconds() > 0 Then
                _workingChangePendingDuringCooldown = True
                UpdateStageRootsBanner()
                Return
            End If
            Try
                Await RefreshCurrentStageAsync(forceLiveScan:=True, refreshCountsFromDisk:=True, isAutoRefresh:=True)
            Catch ex As Exception
                AppLogger.WriteError("MasterForm", ex, "WorkingWatchDebounceTimer_Tick")
            End Try
        End Sub

        Private Sub UpdateStageRootsBanner()
            If _cfg Is Nothing OrElse lblStageRootsInfo Is Nothing Then Return
            Select Case _currentStage
                Case PhotoStage.Working
                    Dim watchBadge As String = ""
                    If _workingWatchers.Count > 0 Then
                        Dim remainSec As Integer = GetRemainingCooldownSeconds()
                        If remainSec > 0 Then
                            If _workingChangePendingDuringCooldown Then
                                watchBadge = String.Format("  [自動監視中 / 変更保留中・次回更新まで {0}秒]", remainSec)
                            Else
                                watchBadge = String.Format("  [自動監視中 / 更新インターバル中: 残り {0}秒]", remainSec)
                            End If
                        Else
                            watchBadge = "  [自動監視中]"
                        End If
                    End If
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2}{3}", _cfg.ImportRoot2, _cfg.RawSaveRoot2, _cfg.DevelopedRoot, watchBadge)
                Case PhotoStage.Completed
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2} (※作業中日付は自動除外)", _cfg.ImportRoot1, _cfg.RawSaveRoot, _cfg.DevelopedRoot)
                Case PhotoStage.Archive
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2}", _cfg.ImportArchiveRoot, _cfg.RawArchiveRoot, _cfg.DevelopedArchiveRoot)
            End Select
        End Sub

        Private Sub RenderStageList()
            Dim prevSelectedKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each selItem As ListViewItem In lvDates.SelectedItems
                Dim selRec As StageDateRecord = TryCast(selItem.Tag, StageDateRecord)
                Dim selKey As String = If(selRec IsNot Nothing, selRec.DateKey, selItem.Text)
                If Not String.IsNullOrWhiteSpace(selKey) Then prevSelectedKeys.Add(selKey)
            Next
            Dim prevFocusedKey As String = ""
            If lvDates.FocusedItem IsNot Nothing Then
                Dim focRec As StageDateRecord = TryCast(lvDates.FocusedItem.Tag, StageDateRecord)
                prevFocusedKey = If(focRec IsNot Nothing, focRec.DateKey, lvDates.FocusedItem.Text)
            End If

            lvDates.BeginUpdate()
            lvDates.Items.Clear()
            Dim yearFilter As String = If(_currentStage = PhotoStage.Archive AndAlso cmbArchiveYear.SelectedItem IsNot Nothing, cmbArchiveYear.SelectedItem.ToString(), "すべて")
            Dim progFilter As String = If(cmbProgressFilter IsNot Nothing AndAlso cmbProgressFilter.SelectedItem IsNot Nothing, cmbProgressFilter.SelectedItem.ToString(), "すべて")

            Dim shownCount As Integer = 0
            Dim mismatchDates As Integer = 0
            Dim unsentDates As Integer = 0
            Dim isCacheMode As Boolean = (_stageRecords.Count > 0 AndAlso _stageRecords.All(Function(x) x.LoadedFromDbCache))

            For Each rec In _stageRecords
                If yearFilter <> "すべて" AndAlso Not String.Equals(rec.YearText, yearFilter, StringComparison.OrdinalIgnoreCase) Then Continue For

                Select Case progFilter
                    Case "未送付あり"
                        If rec.UnsentFolderCount <= 0 Then Continue For
                    Case "現像待ち (RAWあり/現像0)"
                        If Not (rec.RawPhotoCount > 0 AndAlso rec.DevPhotoCount = 0) Then Continue For
                    Case "フォルダ名ズレあり"
                        If rec.MismatchCount <= 0 Then Continue For
                End Select

                Dim isMoving As Boolean = AppWindowManager.IsDateMoving(rec.DateKey)
                Dim lvi As New ListViewItem(rec.DateKey) With {.Tag = rec}
                lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.EventSummary), "—", rec.EventSummary))
                lvi.SubItems.Add((rec.YearText & " " & rec.PeriodText).Trim())
                lvi.SubItems.Add(If(isMoving, "[移動中] " & rec.StatusSummary, rec.StatusSummary))
                lvi.SubItems.Add(rec.SubFolderCount.ToString())
                lvi.SubItems.Add(If(rec.ImportPhotoCount > 0 OrElse rec.RawPhotoCount > 0 OrElse rec.DevPhotoCount > 0, String.Format("取:{0} / R:{1} / 現:{2}", rec.ImportPhotoCount, rec.RawPhotoCount, rec.DevPhotoCount), "—"))
                lvi.SubItems.Add(If(rec.UnsentFolderCount > 0, rec.UnsentFolderCount.ToString() & "件", "済/—"))
                lvi.SubItems.Add(If(isMoving, "アーカイブ移動中...", If(rec.MismatchCount > 0, String.Format("ズレ {0}件 ({1})", rec.MismatchCount, rec.MismatchDetail), If(rec.LoadedFromDbCache, "(キャッシュ)", "OK"))))
                If isMoving Then
                    lvi.BackColor = Color.FromArgb(240, 249, 255)
                    lvi.ForeColor = Color.FromArgb(3, 105, 161)
                End If
                If rec.EventNames IsNot Nothing AndAlso rec.EventNames.Count > 0 Then
                    lvi.ToolTipText = "イベント・場所名: " & String.Join(" / ", rec.EventNames)
                End If
                If prevSelectedKeys.Contains(rec.DateKey) Then
                    lvi.Selected = True
                End If
                If Not String.IsNullOrWhiteSpace(prevFocusedKey) AndAlso String.Equals(rec.DateKey, prevFocusedKey, StringComparison.OrdinalIgnoreCase) Then
                    lvi.Focused = True
                End If
                lvDates.Items.Add(lvi)
                shownCount += 1
                If rec.MismatchCount > 0 Then mismatchDates += 1
                If rec.UnsentFolderCount > 0 Then unsentDates += 1
            Next
            lvDates.EndUpdate()
            Dim modeTag As String = If(isCacheMode, " [SQLite高速表示]", " [実スキャン]")
            lblDateListInfo.Text = String.Format("日付フォルダ一覧 [{0}]{1} : {2}件 / 未送付あり: {3}日 / フォルダ名ズレ: {4}日 （ダブルクリックで日次ワークフロー起動）",
                                                 GetStageLabel(_currentStage), modeTag, shownCount, unsentDates, mismatchDates)
            UpdateSelectionUi()
        End Sub

        Private Shared Function ParseStageHint(stageHint As String) As PhotoStage?
            If String.IsNullOrWhiteSpace(stageHint) Then Return Nothing
            Select Case stageHint.Trim().ToLowerInvariant()
                Case "work", "working"
                    Return PhotoStage.Working
                Case "completed"
                    Return PhotoStage.Completed
                Case "archive"
                    Return PhotoStage.Archive
                Case Else
                    Return Nothing
            End Select
        End Function

        Private Sub SetStageRadioSilently(stage As PhotoStage)
            _suppressStageRadioEvent = True
            Try
                _currentStage = stage
                If rdoStageWorking IsNot Nothing Then rdoStageWorking.Checked = (stage = PhotoStage.Working)
                If rdoStageCompleted IsNot Nothing Then rdoStageCompleted.Checked = (stage = PhotoStage.Completed)
                If rdoStageArchive IsNot Nothing Then rdoStageArchive.Checked = (stage = PhotoStage.Archive)
            Finally
                _suppressStageRadioEvent = False
            End Try
        End Sub

        Private Function TrySelectDateInCurrentListView(normKey As String, rawDate As String) As Boolean
            If lvDates Is Nothing OrElse lvDates.IsDisposed Then Return False
            Dim matchedItem As ListViewItem = Nothing
            For Each item As ListViewItem In lvDates.Items
                Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
                Dim recKey As String = If(rec IsNot Nothing, rec.DateKey, item.Text)
                Dim recNorm As String = AppWindowManager.NormalizeDateKeyFromInput(recKey)
                If (Not String.IsNullOrWhiteSpace(normKey) AndAlso String.Equals(recNorm, normKey, StringComparison.OrdinalIgnoreCase)) OrElse
                   (Not String.IsNullOrWhiteSpace(rawDate) AndAlso String.Equals(recKey, rawDate, StringComparison.OrdinalIgnoreCase)) Then
                    matchedItem = item
                    Exit For
                End If
            Next
            If matchedItem Is Nothing Then Return False

            lvDates.SelectedItems.Clear()
            matchedItem.Selected = True
            matchedItem.Focused = True
            matchedItem.EnsureVisible()
            lvDates.Focus()
            UpdateSelectionUi()
            Return True
        End Function

        Public Sub RequestFocusDate(dateKeyOrName As String, Optional stageHint As String = "")
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of String, String)(AddressOf RequestFocusDate), dateKeyOrName, stageHint)
                Return
            End If
            Dim _fire As Task = FocusDateAsync(dateKeyOrName, stageHint)
        End Sub

        Public Sub RequestStageRefresh(Optional forceLiveScan As Boolean = False)
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of Boolean)(AddressOf RequestStageRefresh), forceLiveScan)
                Return
            End If
            Dim _fire As Task = RefreshCurrentStageAsync(forceLiveScan)
        End Sub

        Private Sub UpdateBackgroundMoveStatus(info As ArchiveMoveProgressInfo)
            If info Is Nothing OrElse IsDisposed OrElse Disposing OrElse lblStatusBar Is Nothing Then Return
            If _isBusy Then Return
            If String.Equals(info.Phase, "事前スキャン中", StringComparison.Ordinal) Then
                lblStatusBar.Text = String.Format("[バックグラウンド移動] 集計中... ({0:#,0}ファイル) — 他画面も操作可能", info.TotalFiles)
            ElseIf String.Equals(info.Phase, "完了", StringComparison.Ordinal) Then
                lblStatusBar.Text = String.Format("アーカイブ移動完了（計 {0:#,0}ファイル）", info.TotalFiles)
            Else
                lblStatusBar.Text = String.Format("[バックグラウンド移動 {0:0.0}%] {1} — 残り {2:#,0}ファイル（他画面も操作可能）",
                                                  info.Percent,
                                                  If(String.IsNullOrWhiteSpace(info.CurrentDateKey), info.CurrentRootLabel, info.CurrentDateKey),
                                                  info.RemainingFiles)
            End If
        End Sub

        Public Async Function FocusDateAsync(dateKeyOrName As String, Optional stageHint As String = "") As Task
            If String.IsNullOrWhiteSpace(dateKeyOrName) OrElse IsDisposed OrElse Disposing Then Return
            If Not _isInitialized Then
                _pendingFocusDate = dateKeyOrName.Trim()
                _pendingStageHint = If(stageHint, "").Trim()
                Return
            End If

            ' スキャン実行中なら完了を少し待機
            Dim waitLoops As Integer = 0
            While _isBusy AndAlso waitLoops < 60
                Await Task.Delay(150)
                waitLoops += 1
                If IsDisposed OrElse Disposing Then Return
            End While
            If _isBusy Then Return

            Dim rawDate As String = dateKeyOrName.Trim()
            Dim normKey As String = AppWindowManager.NormalizeDateKeyFromInput(rawDate)

            ' 1. 現在表示中のリストから即検索
            If TrySelectDateInCurrentListView(normKey, rawDate) Then
                AppendLiveLog(String.Format("日次ワークフローから撮影日 {0} を選択しました。", rawDate))
                Return
            End If

            ' 2. アーカイブ表示中で年度フィルタに隠れている場合は「すべて」に切替
            If _currentStage = PhotoStage.Archive AndAlso cmbArchiveYear.SelectedIndex > 0 Then
                Dim hasInAll As Boolean = _stageRecords.Any(Function(r)
                                                                Dim rk As String = AppWindowManager.NormalizeDateKeyFromInput(r.DateKey)
                                                                Return String.Equals(rk, normKey, StringComparison.OrdinalIgnoreCase) OrElse
                                                                       String.Equals(r.DateKey, rawDate, StringComparison.OrdinalIgnoreCase)
                                                            End Function)
                If hasInAll Then
                    _suppressYearEvent = True
                    Try
                        cmbArchiveYear.SelectedIndex = 0
                    Finally
                        _suppressYearEvent = False
                    End Try
                    RenderStageList()
                    If TrySelectDateInCurrentListView(normKey, rawDate) Then
                        AppendLiveLog(String.Format("日次ワークフローから撮影日 {0} を選択しました（年度フィルタを「すべて」へ変更）。", rawDate))
                        Return
                    End If
                End If
            End If

            ' 3. ステージヒント優先で他のステージを自動切替検索
            Dim candidates As New List(Of PhotoStage)()
            Dim hinted As PhotoStage? = ParseStageHint(stageHint)
            If hinted.HasValue AndAlso hinted.Value <> _currentStage Then
                candidates.Add(hinted.Value)
            End If
            For Each st In New PhotoStage() {PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive}
                If st <> _currentStage AndAlso Not candidates.Contains(st) Then
                    candidates.Add(st)
                End If
            Next

            For Each st In candidates
                SetStageRadioSilently(st)
                Dim forceForStage As Boolean = (st = PhotoStage.Working AndAlso (Not _workingHasLiveScanned OrElse _workingDirtyWhileInactive))
                Await RefreshCurrentStageAsync(forceLiveScan:=forceForStage)
                If IsDisposed OrElse Disposing Then Return

                If st = PhotoStage.Archive AndAlso cmbArchiveYear.SelectedIndex > 0 Then
                    _suppressYearEvent = True
                    Try
                        cmbArchiveYear.SelectedIndex = 0
                    Finally
                        _suppressYearEvent = False
                    End Try
                    RenderStageList()
                End If

                If TrySelectDateInCurrentListView(normKey, rawDate) Then
                    AppendLiveLog(String.Format("日次ワークフローから撮影日 {0} を選択しました（{1}）。", rawDate, GetStageLabel(st)))
                    Return
                End If
            Next

            AppendLiveLog(String.Format("指定撮影日 {0} は全ステージの一覧で見つかりませんでした。", rawDate))
        End Function

        Private Sub UpdateSelectionUi()
            If Not _isInitialized OrElse lvDates Is Nothing Then Return
            Dim selCount As Integer = lvDates.SelectedItems.Count
            Dim cntSuffix As String = If(selCount > 1, String.Format(" ({0}件)", selCount), "")

            Select Case _currentStage
                Case PhotoStage.Working
                    btnMoveBack.Text = "← 前の段階なし"
                    btnMoveBack.Enabled = False
                    btnMoveForward.Text = "アーカイブ移動 (作業完了後 G: へ)" & cntSuffix & " →"
                    btnMoveForward.Enabled = (Not _isBusy AndAlso selCount > 0)
                Case PhotoStage.Completed
                    btnMoveBack.Text = "← 作業用 (H:) へ戻す" & cntSuffix
                    btnMoveBack.Enabled = (Not _isBusy AndAlso selCount > 0)
                    btnMoveForward.Text = "アーカイブ移動 (長期アーカイブへ)" & cntSuffix & " →"
                    btnMoveForward.Enabled = (Not _isBusy AndAlso selCount > 0)
                Case PhotoStage.Archive
                    btnMoveBack.Text = "← 作業完了後 (G:) へ戻す" & cntSuffix
                    btnMoveBack.Enabled = (Not _isBusy AndAlso selCount > 0)
                    btnMoveForward.Text = "アーカイブ移動 (長期アーカイブ済)"
                    btnMoveForward.Enabled = False
            End Select

            If selCount = 1 Then
                Dim rec As StageDateRecord = TryCast(lvDates.SelectedItems(0).Tag, StageDateRecord)
                If rec IsNot Nothing Then
                    txtDetImp.Text = If(String.IsNullOrWhiteSpace(rec.ImportPath), "（なし）", rec.ImportPath)
                    txtDetRaw.Text = If(String.IsNullOrWhiteSpace(rec.RawPath), "（なし）", rec.RawPath)
                    txtDetDev.Text = If(String.IsNullOrWhiteSpace(rec.DevPath), "（なし）", rec.DevPath)
                    btnOpenImp.Enabled = Directory.Exists(rec.ImportPath)
                    btnOpenRaw.Enabled = Directory.Exists(rec.RawPath)
                    btnOpenDev.Enabled = Directory.Exists(rec.DevPath)
                    Dim existingRootCount As Integer = 0
                    If Directory.Exists(rec.ImportPath) Then existingRootCount += 1
                    If Directory.Exists(rec.RawPath) Then existingRootCount += 1
                    If Directory.Exists(rec.DevPath) Then existingRootCount += 1
                    btnLaunchDaily.Enabled = Not _isBusy
                    btnSyncDateNames.Enabled = (Not _isBusy AndAlso (rec.MismatchCount > 0 OrElse existingRootCount >= 2))
                    btnSyncDateNames.Text = If(rec.MismatchCount > 0, String.Format("フォルダ名・移動ズレ同期 ({0}件)", rec.MismatchCount), "フォルダ名・移動ズレ同期")
                End If
            ElseIf selCount > 1 Then
                txtDetImp.Text = String.Format("{0} 件の日付フォルダを選択中 — 「アーカイブ移動」で一括移動できます", selCount)
                txtDetRaw.Text = "（※「日次ワークフローを開く」および個別フォルダ「開く」は1件のみ選択時に有効です）"
                txtDetDev.Text = ""
                btnOpenImp.Enabled = False
                btnOpenRaw.Enabled = False
                btnOpenDev.Enabled = False
                btnLaunchDaily.Enabled = False
                btnSyncDateNames.Enabled = False
                btnSyncDateNames.Text = "フォルダ名・移動ズレ同期"
            Else
                txtDetImp.Text = ""
                txtDetRaw.Text = ""
                txtDetDev.Text = ""
                btnOpenImp.Enabled = False
                btnOpenRaw.Enabled = False
                btnOpenDev.Enabled = False
                btnLaunchDaily.Enabled = False
                btnSyncDateNames.Enabled = False
                btnSyncDateNames.Text = "フォルダ名・移動ズレ同期"
            End If
        End Sub

        Private Shared Function GetStageLabel(stage As PhotoStage) As String
            Select Case stage
                Case PhotoStage.Working : Return "作業用 (H:)"
                Case PhotoStage.Completed : Return "作業完了後 (G:)"
                Case Else : Return "長期アーカイブ (J:/L:)"
            End Select
        End Function

        Private Async Sub StageRadio_CheckedChanged(sender As Object, e As EventArgs) Handles rdoStageWorking.CheckedChanged, rdoStageCompleted.CheckedChanged, rdoStageArchive.CheckedChanged
            If Not _isInitialized OrElse _suppressStageRadioEvent Then Return
            Dim rdo As RadioButton = TryCast(sender, RadioButton)
            If rdo Is Nothing OrElse Not rdo.Checked Then Return
            If rdo Is rdoStageWorking Then
                _currentStage = PhotoStage.Working
            ElseIf rdo Is rdoStageCompleted Then
                _currentStage = PhotoStage.Completed
            Else
                _currentStage = PhotoStage.Archive
            End If
            Dim forceWorkingLive As Boolean = (_currentStage = PhotoStage.Working AndAlso (Not _workingHasLiveScanned OrElse _workingDirtyWhileInactive))
            Await RefreshCurrentStageAsync(forceLiveScan:=forceWorkingLive)
        End Sub

        Private Sub cmbArchiveYear_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbArchiveYear.SelectedIndexChanged
            If Not _isInitialized OrElse _suppressYearEvent Then Return
            If _currentStage = PhotoStage.Archive Then RenderStageList()
        End Sub

        Private Sub cmbProgressFilter_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbProgressFilter.SelectedIndexChanged
            If Not _isInitialized OrElse _suppressYearEvent Then Return
            RenderStageList()
        End Sub

        Private Async Sub btnRefreshView_Click(sender As Object, e As EventArgs) Handles btnRefreshView.Click
            If _currentStage = PhotoStage.Working Then
                ClearWorkingAutoRefreshCooldown()
                RestartWorkingWatchers()
            End If
            Await RefreshCurrentStageAsync(forceLiveScan:=True)
        End Sub

        Private Sub lvDates_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvDates.SelectedIndexChanged
            If Not _isInitialized Then Return
            UpdateSelectionUi()
        End Sub

        Private Sub lvDates_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles lvDates.MouseDoubleClick
            If e.Button <> MouseButtons.Left Then Return
            If Not _isInitialized OrElse _isBusy Then Return
            Dim hit As ListViewHitTestInfo = lvDates.HitTest(e.Location)
            Dim item As ListViewItem = If(hit IsNot Nothing AndAlso hit.Item IsNot Nothing,
                                          hit.Item,
                                          If(lvDates.FocusedItem,
                                             If(lvDates.SelectedItems.Count > 0, lvDates.SelectedItems(0), Nothing)))
            If item Is Nothing Then Return
            Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
            If rec Is Nothing Then Return
            _lastDoubleClickLaunchUtc = DateTime.UtcNow
            BeginInvoke(Sub()
                            If IsDisposed OrElse Disposing OrElse _isBusy Then Return
                            LaunchDailyWorkflowForRecord(rec)
                        End Sub)
        End Sub

        Private Sub lvDates_ItemActivate(sender As Object, e As EventArgs) Handles lvDates.ItemActivate
            If Not _isInitialized OrElse _isBusy Then Return
            If (DateTime.UtcNow - _lastDoubleClickLaunchUtc).TotalMilliseconds < 450 Then Return
            Dim item As ListViewItem = If(lvDates.SelectedItems.Count > 0, lvDates.SelectedItems(0), lvDates.FocusedItem)
            If item Is Nothing Then Return
            Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
            If rec Is Nothing Then Return
            _lastDoubleClickLaunchUtc = DateTime.UtcNow
            BeginInvoke(Sub()
                            If IsDisposed OrElse Disposing OrElse _isBusy Then Return
                            LaunchDailyWorkflowForRecord(rec)
                        End Sub)
        End Sub

        Private Sub lvIssues_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles lvIssues.MouseDoubleClick
            If e.Button <> MouseButtons.Left Then Return
            If Not _isInitialized OrElse _isBusy Then Return
            Dim hit As ListViewHitTestInfo = lvIssues.HitTest(e.Location)
            Dim item As ListViewItem = If(hit IsNot Nothing AndAlso hit.Item IsNot Nothing,
                                          hit.Item,
                                          If(lvIssues.SelectedItems.Count > 0, lvIssues.SelectedItems(0), lvIssues.FocusedItem))
            If item Is Nothing Then Return
            Dim iss As DiagnosticIssue = TryCast(item.Tag, DiagnosticIssue)
            If iss Is Nothing OrElse String.IsNullOrWhiteSpace(iss.TargetPath) Then Return
            Dim targetDir As String = If(Directory.Exists(iss.TargetPath), iss.TargetPath, Path.GetDirectoryName(iss.TargetPath))
            If String.IsNullOrWhiteSpace(targetDir) OrElse Not Directory.Exists(targetDir) Then Return
            BeginInvoke(Sub()
                            If IsDisposed OrElse Disposing OrElse _isBusy Then Return
                            AppWindowManager.OpenWorkflow(targetDir, _cfg)
                            AppendLiveLog("診断一覧から日次ワークフローを開きました: " & targetDir)
                        End Sub)
        End Sub

        Private Sub btnOpenImp_Click(sender As Object, e As EventArgs) Handles btnOpenImp.Click
            OpenFolderInExplorer(txtDetImp.Text)
        End Sub

        Private Sub btnOpenRaw_Click(sender As Object, e As EventArgs) Handles btnOpenRaw.Click
            OpenFolderInExplorer(txtDetRaw.Text)
        End Sub

        Private Sub btnOpenDev_Click(sender As Object, e As EventArgs) Handles btnOpenDev.Click
            OpenFolderInExplorer(txtDetDev.Text)
        End Sub

        Private Shared Sub OpenFolderInExplorer(folderPath As String)
            If Not String.IsNullOrWhiteSpace(folderPath) AndAlso Directory.Exists(folderPath) Then
                Try
                    Process.Start(New ProcessStartInfo("explorer.exe", """" & folderPath & """") With {.UseShellExecute = True})
                Catch ex As Exception
                    MessageBox.Show("フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

        Private Async Sub btnMoveForward_Click(sender As Object, e As EventArgs) Handles btnMoveForward.Click
            Dim targetStage As PhotoStage = If(_currentStage = PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive)
            Await MoveSelectedRecordsAsync(targetStage)
        End Sub

        Private Async Sub btnMoveBack_Click(sender As Object, e As EventArgs) Handles btnMoveBack.Click
            Dim targetStage As PhotoStage = If(_currentStage = PhotoStage.Archive, PhotoStage.Completed, PhotoStage.Working)
            Await MoveSelectedRecordsAsync(targetStage)
        End Sub

        Private Function MoveSelectedRecordsAsync(targetStage As PhotoStage) As Task
            If _isBusy OrElse lvDates.SelectedItems.Count = 0 Then Return Task.CompletedTask
            Dim selected As New List(Of StageDateRecord)()
            For Each item As ListViewItem In lvDates.SelectedItems
                Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
                If rec IsNot Nothing Then selected.Add(rec)
            Next
            If selected.Count = 0 Then Return Task.CompletedTask

            ' 既に移動中の日付が含まれている場合は二重移動を防止して進捗ウィンドウを前面表示
            For Each rec In selected
                If AppWindowManager.IsDateMoving(rec.DateKey) Then
                    Dim activeDlg As ArchiveMoveProgressDialog = AppWindowManager.FindActiveMoveDialogForDate(rec.DateKey)
                    MessageBox.Show(Me,
                        String.Format("「{0}」は現在アーカイブ移動を実行中です。完了後に操作してください。", rec.DateKey),
                        "アーカイブ移動中", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    If activeDlg IsNot Nothing AndAlso Not activeDlg.IsDisposed Then
                        AppWindowManager.BringFormToFront(activeDlg)
                    End If
                    Return Task.CompletedTask
                End If
            Next

            Dim ans As DialogResult = MessageBox.Show(Me,
                String.Format("選択した {0} 件の日付フォルダを「{1}」へ移動します。{2}（移動はバックグラウンドで実行され、移動中も他の撮影日や台帳等を操作できます）",
                              selected.Count, GetStageLabel(targetStage), Environment.NewLine),
                "移動確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If ans <> DialogResult.Yes Then Return Task.CompletedTask

            Dim dateKeys As List(Of String) = selected.Select(Function(r) r.DateKey).ToList()
            AppWindowManager.CloseOpenEditorsAndWorkflowsForDates(dateKeys)

            Dim firstDateKey As String = selected(0).DateKey
            Dim subtitle As String = If(selected.Count = 1,
                                        String.Format("対象: {0}  →  {1}", firstDateKey, GetStageLabel(targetStage)),
                                        String.Format("対象: {0} ほか {1} 件（計 {2} 日付）  →  {3}", firstDateKey, selected.Count - 1, selected.Count, GetStageLabel(targetStage)))
            Dim title As String = String.Format("アーカイブ移動（{0} へ）", GetStageLabel(targetStage))
            Dim cfgSnapshot As AppConfig = _cfg
            Dim selectedCount As Integer = selected.Count

            AppWindowManager.StartBackgroundArchiveMove(
                title,
                subtitle,
                dateKeys,
                Function(logCb, progCb, cancelCb) MasterStageService.MoveDateRecordsWithProgress(selected, targetStage, cfgSnapshot, logCb, progCb, cancelCb),
                AddressOf AppendLiveLog,
                AddressOf UpdateBackgroundMoveStatus,
                Sub(completedDlg)
                    If completedDlg.LastError IsNot Nothing Then
                        AppendLiveLog("移動エラー: " & completedDlg.LastError.Message)
                    ElseIf completedDlg.WasCancelled Then
                        AppendLiveLog("移動を中止しました（移動済み分のみ反映・途中フォルダの移動元は安全に保持されています）。")
                    Else
                        Dim filesSummary As String = If(completedDlg.LastProgress IsNot Nothing, String.Format(" / 計{0:#,0}ファイル", completedDlg.LastProgress.TotalFiles), "")
                        AppendLiveLog(String.Format("移動完了: {0}日付 / 計{1}ルート移動{2}", selectedCount, completedDlg.MovedCount, filesSummary))
                    End If
                End Sub)

            RenderStageList()
            Return Task.CompletedTask
        End Function

        Private Function ShowPreviewConfirmDialog(title As String,
                                                  headerText As String,
                                                  items As List(Of StageChangePreviewItem),
                                                  executeButtonText As String) As Boolean
            Dim execCount As Integer = items.Where(Function(x) x.CanExecute).Count()
            Dim skipCount As Integer = items.Count - execCount

            Using dlg As New Form()
                dlg.Text = title
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.Size = New Size(980, 520)
                dlg.MinimumSize = New Size(760, 400)
                dlg.Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Regular, GraphicsUnit.Point)
                dlg.BackColor = Color.FromArgb(248, 250, 252)

                Dim lblHeader As New Label() With {
                    .Location = New Point(14, 12),
                    .Size = New Size(936, 38),
                    .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                    .Text = String.Format("{0}{1}対象: 計 {2} 件（実行予定: {3} 件 / スキップ: {4} 件）",
                                          headerText, Environment.NewLine, items.Count, execCount, skipCount)
                }

                Dim lv As New ListView() With {
                    .Location = New Point(14, 56),
                    .Size = New Size(936, 364),
                    .Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right,
                    .View = View.Details,
                    .FullRowSelect = True,
                    .GridLines = True
                }
                lv.Columns.Add("撮影日", 104)
                lv.Columns.Add("対象ルート", 162)
                lv.Columns.Add("変更前", 240)
                lv.Columns.Add("変更後", 240)
                lv.Columns.Add("状態", 170)

                For Each it As StageChangePreviewItem In items
                    Dim lvi As New ListViewItem(it.DateKey)
                    lvi.SubItems.Add(it.RootLabel)
                    lvi.SubItems.Add(it.BeforeText)
                    lvi.SubItems.Add(it.AfterText)
                    lvi.SubItems.Add(it.Note)
                    lvi.ToolTipText = String.Format("変更前: {0}{1}変更後: {2}", it.SourcePath, Environment.NewLine, it.TargetPath)
                    If Not it.CanExecute Then
                        lvi.ForeColor = Color.FromArgb(148, 163, 184)
                    End If
                    lv.Items.Add(lvi)
                Next

                Dim btnExec As New Button() With {
                    .Text = executeButtonText,
                    .DialogResult = DialogResult.OK,
                    .Location = New Point(726, 432),
                    .Size = New Size(126, 32),
                    .Anchor = AnchorStyles.Bottom Or AnchorStyles.Right,
                    .BackColor = Color.FromArgb(37, 99, 235),
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Bold, GraphicsUnit.Point),
                    .Enabled = (execCount > 0)
                }
                Dim btnCancel As New Button() With {
                    .Text = "キャンセル",
                    .DialogResult = DialogResult.Cancel,
                    .Location = New Point(860, 432),
                    .Size = New Size(90, 32),
                    .Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
                }

                dlg.Controls.Add(lblHeader)
                dlg.Controls.Add(lv)
                dlg.Controls.Add(btnExec)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnExec
                dlg.CancelButton = btnCancel

                Return dlg.ShowDialog(Me) = DialogResult.OK
            End Using
        End Function

        Private Async Sub btnSyncDateNames_Click(sender As Object, e As EventArgs) Handles btnSyncDateNames.Click
            If _isBusy OrElse lvDates.SelectedItems.Count <> 1 Then Return
            Dim rec As StageDateRecord = TryCast(lvDates.SelectedItems(0).Tag, StageDateRecord)
            If rec Is Nothing Then Return

            SetBusy(True, "フォルダ名ズレ・ファイル移動のプレビューを作成中...")
            Dim previewItems As List(Of StageChangePreviewItem) = Nothing
            Try
                previewItems = Await Task.Run(Function() MasterStageService.PreviewSubfolderNameSync(rec, _cfg))
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "プレビューエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                SetBusy(False, "プレビューエラー")
                Return
            Finally
                SetBusy(False, "確認待機中")
            End Try

            If previewItems Is Nothing OrElse previewItems.Count = 0 Then
                MessageBox.Show(Me, "同期対象となるフォルダ名ズレ・ファイル移動ズレは見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If Not ShowPreviewConfirmDialog("フォルダ名・ファイル移動ズレ同期 — 事前プレビュー確認",
                                            String.Format("撮影日 {0} の取込元・RAWについて、現像後（現像後がない場合はRAW）に準拠してフォルダ名とファイル移動を同期します。", rec.DateKey),
                                            previewItems,
                                            "同期を実行") Then
                Return
            End If

            SetBusy(True, "フォルダ名・ファイル移動ズレを自動同期中...")
            Try
                Dim cnt As Integer = Await Task.Run(Function() MasterStageService.SyncSubfolderNamesForDate(rec, AddressOf AppendLiveLog, _cfg))
                MessageBox.Show(Me, String.Format("{0} 件のフォルダ名・ファイル移動を同期しました。", cnt), "同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "同期エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "同期完了")
            End Try
            Await RefreshCurrentStageAsync(forceLiveScan:=(_currentStage = PhotoStage.Working))
        End Sub

        Private Sub LaunchSelectedDailyWorkflow()
            If _isBusy Then Return
            Dim item As ListViewItem = If(lvDates.SelectedItems.Count = 1, lvDates.SelectedItems(0), lvDates.FocusedItem)
            If item Is Nothing Then Return
            Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
            LaunchDailyWorkflowForRecord(rec)
        End Sub

        Private Sub LaunchDailyWorkflowForRecord(rec As StageDateRecord)
            If _isBusy OrElse rec Is Nothing Then Return
            Dim target As String = If(Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath), rec.DevPath,
                                   If(Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath), rec.ImportPath, rec.RawPath))
            If String.IsNullOrWhiteSpace(target) OrElse Not Directory.Exists(target) Then
                MessageBox.Show(Me, "選択された日付フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            AppWindowManager.OpenWorkflow(target, _cfg)
            AppendLiveLog("日次ワークフローを開きました: " & target)
        End Sub

        Private Sub btnLaunchDaily_Click(sender As Object, e As EventArgs) Handles btnLaunchDaily.Click
            LaunchSelectedDailyWorkflow()
        End Sub

        Private Async Sub btnOpenSettings_Click(sender As Object, e As EventArgs) Handles btnOpenSettings.Click
            Using dlg As New SettingsForm(_cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    _cfg = ConfigService.Load(_cfg.IniPath)
                    AppWindowManager.ApplyResidentSettings(_cfg)
                    MegaBackgroundQueueService.UpdateConfig(_cfg)
                    RestartWorkingWatchers()
                    AppendLiveLog(String.Format("settings.ini を再読込しました（常駐={0} / 自動起動={1} / 自動更新インターバル={2}秒）。",
                                                If(_cfg.EnableResidentMode, "ON", "OFF"),
                                                If(_cfg.StartWithWindows, "ON", "OFF"),
                                                _cfg.WorkingAutoRefreshCooldownSeconds))
                    If _currentStage = PhotoStage.Working Then
                        ClearWorkingAutoRefreshCooldown()
                        Await RefreshCurrentStageAsync(forceLiveScan:=True, refreshCountsFromDisk:=True)
                    End If
                End If
            End Using
        End Sub

        Private Async Sub btnRunCheck_Click(sender As Object, e As EventArgs) Handles btnRunCheck.Click
            If _isBusy Then Return
            SetBusy(True, "全3段階の診断を実行中...")
            Try
                Dim issues As List(Of DiagnosticIssue) = Await Task.Run(Function() MasterStageService.RunDiagnostics(_cfg, AddressOf AppendLiveLog))
                lvIssues.BeginUpdate()
                lvIssues.Items.Clear()
                For Each iss In issues
                    Dim lvi As New ListViewItem(iss.Category) With {.Tag = iss}
                    lvi.SubItems.Add(iss.DateKey)
                    lvi.SubItems.Add(iss.Description)
                    lvi.SubItems.Add(iss.TargetPath)
                    lvIssues.Items.Add(lvi)
                Next
                lvIssues.EndUpdate()
                AppendLiveLog(String.Format("診断完了: {0} 件の検出", issues.Count))
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "診断エラー", "MasterForm", ex, "btnRunCheck_Click")
                UpdateLogButtonBadge()
            Finally
                SetBusy(False, "診断完了")
            End Try
        End Sub

        Private Async Sub btnSyncAllMismatches_Click(sender As Object, e As EventArgs) Handles btnSyncAllMismatches.Click
            If _isBusy Then Return

            SetBusy(True, "全段階のフォルダ名ズレ・ファイル移動ズレをスキャン中...")
            Dim previewItems As List(Of StageChangePreviewItem) = Nothing
            Try
                previewItems = Await Task.Run(Function() MasterStageService.PreviewAllSubfolderNameSync(_cfg))
            Catch ex As Exception
                AppendLiveLog("一括同期プレビューエラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "プレビューエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                SetBusy(False, "プレビューエラー")
                Return
            Finally
                SetBusy(False, "確認待機中")
            End Try

            If previewItems Is Nothing OrElse previewItems.Count = 0 Then
                MessageBox.Show(Me, "全段階において同期対象となるフォルダ名ズレ・ファイル移動ズレは見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If Not ShowPreviewConfirmDialog("全段階 フォルダ名・ファイル移動ズレ一括同期 — 事前プレビュー確認",
                                            "作業用・作業完了後・長期アーカイブの全段階で検出されたフォルダ名ズレおよびファイル移動を、現像後優先（現像後なし時はRAW優先）で一括同期します。",
                                            previewItems,
                                            "一括同期を実行") Then
                Return
            End If

            SetBusy(True, "全段階のフォルダ名・ファイル移動ズレを一括同期中...")
            Try
                Dim total As Integer = Await Task.Run(Function()
                                                          Dim cnt As Integer = 0
                                                          For Each st In New PhotoStage() {PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive}
                                                              For Each rec In MasterStageService.ScanStage(st, _cfg)
                                                                  cnt += MasterStageService.SyncSubfolderNamesForDate(rec, AddressOf AppendLiveLog, _cfg)
                                                              Next
                                                          Next
                                                          Return cnt
                                                      End Function)
                MessageBox.Show(Me, String.Format("合計 {0} 件のフォルダ名・ファイル移動を同期しました。", total), "一括同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppendLiveLog("一括同期エラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "一括同期エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "一括同期完了")
            End Try
            Await RefreshCurrentStageAsync(forceLiveScan:=(_currentStage = PhotoStage.Working))
        End Sub

        Private Async Sub btnFixArchivePeriods_Click(sender As Object, e As EventArgs) Handles btnFixArchivePeriods.Click
            If _isBusy Then Return

            SetBusy(True, "アーカイブ年\期仕分けのプレビューを作成中...")
            Dim previewItems As List(Of StageChangePreviewItem) = Nothing
            Try
                previewItems = Await Task.Run(Function() MasterStageService.PreviewArchivePeriodFix(_cfg))
            Catch ex As Exception
                AppendLiveLog("アーカイブ整理プレビューエラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "プレビューエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                SetBusy(False, "プレビューエラー")
                Return
            Finally
                SetBusy(False, "確認待機中")
            End Try

            If previewItems Is Nothing OrElse previewItems.Count = 0 Then
                MessageBox.Show(Me, "年\期配下へ移動が必要な直下アーカイブフォルダは見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If Not ShowPreviewConfirmDialog("アーカイブ年\期整理 — 事前プレビュー確認",
                                            "アーカイブ直下に配置されている日付フォルダを、撮影日に応じた「YYYY年\N期」配下へ移動します。",
                                            previewItems,
                                            "整理を実行") Then
                Return
            End If

            Dim movingDateKeys As List(Of String) = previewItems.Select(Function(x) x.DateKey).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            For Each dk In movingDateKeys
                If AppWindowManager.IsDateMoving(dk) Then
                    MessageBox.Show(Me, String.Format("「{0}」は現在アーカイブ移動を実行中です。完了後に整理を実行してください。", dk), "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If
            Next

            Dim cfgSnapshot As AppConfig = _cfg
            AppWindowManager.StartBackgroundArchiveMove(
                "アーカイブ年\期仕分け整理を実行中...",
                String.Format("対象: {0} 件のアーカイブ直下日付フォルダを年\期配下へ移動します", previewItems.Count),
                movingDateKeys,
                Function(logCb, progCb, cancelCb) MasterStageService.FixArchivePeriods(cfgSnapshot, logCb, progCb, cancelCb),
                AddressOf AppendLiveLog,
                AddressOf UpdateBackgroundMoveStatus,
                Sub(completedDlg)
                    If completedDlg.LastError IsNot Nothing Then
                        AppendLiveLog("アーカイブ整理エラー: " & completedDlg.LastError.Message)
                    ElseIf completedDlg.WasCancelled Then
                        AppendLiveLog("アーカイブ整理を中止しました。")
                    Else
                        AppendLiveLog(String.Format("アーカイブ年\期整理完了: 合計 {0} 件を整理しました。", completedDlg.MovedCount))
                    End If
                End Sub)
            RenderStageList()
        End Sub

        Private Async Sub btnSyncLedger_Click(sender As Object, e As EventArgs) Handles btnSyncLedger.Click
            If _isBusy Then Return
            SetBusy(True, "全8ルート横断スキャン・SQLite DB同期＆Excel台帳補完を実行中...")
            Try
                Dim cfgRef As AppConfig = _cfg
                Dim tupleRes As Tuple(Of DbMigrationResult, BackfillHealResult) = Await Task.Run(Function()
                                                                                                      Dim dbRes As DbMigrationResult = DbMigrationService.RescanAllRootsAndSyncDb(cfgRef, includeExcelAndJson:=True, progressLog:=AddressOf AppendLiveLog)
                                                                                                      Dim exRes As BackfillHealResult = ExcelLedgerService.InvokeFullBackfillAndHeal(cfgRef, AddressOf AppendLiveLog)
                                                                                                      HybridSyncService.MarkExcelSyncPending(cfgRef, False)
                                                                                                      Return Tuple.Create(dbRes, exRes)
                                                                                                  End Function)
                Dim dbR As DbMigrationResult = tupleRes.Item1
                Dim res As BackfillHealResult = tupleRes.Item2
                Dim summary As String =
                    "=== 全8ルート SQLite DB同期 ＆ Excel台帳自動補完結果 ===" & ControlChars.CrLf &
                    String.Format("実行日時           : {0:yyyy/MM/dd HH:mm:ss}", DateTime.Now) & ControlChars.CrLf &
                    String.Format("[SQLite] 同期フォルダ : {0} 件 / 写真枚数更新: {1} 件 / 未接続保全: {2} 件", dbR.ImportedFolders, dbR.UpdatedPhotoCounts, dbR.MarkedMissingFolders) & ControlChars.CrLf &
                    String.Format("[Excel] スキャン対象  : {0} 相対フォルダ", res.ScannedRelativeCount) & ControlChars.CrLf &
                    String.Format("[Excel] 新規補完登録  : {0} 行 / 空欄補完: {1} セル / リンク修復: {2} セル", res.AddedNewRowCount, res.FilledBlankCellCount, res.HealedBrokenLinkCount) & ControlChars.CrLf &
                    String.Format("[Excel] 撮影日修復    : {0} 件 / 未接続パス保全: {1} セル", res.DateRepairedCount, res.PreservedOfflineCount) & ControlChars.CrLf &
                    String.Format("[Excel] 更新後総行数  : {0} 行 / 閲覧用コピー: {1}", res.TotalRowsAfter, If(res.ViewerCopySynced, "更新成功", "スキップ")) & ControlChars.CrLf
                txtLedgerSummary.Text = summary
                MessageBox.Show(Me, summary, "SQLite DB・台帳同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppendLiveLog("DB・台帳同期エラー: " & ex.Message)
                ErrorReportDialog.ShowError(Me, "台帳同期エラー", "MasterForm", ex, "btnSyncLedger_Click")
                UpdateLogButtonBadge()
            Finally
                SetBusy(False, "DB・台帳同期完了")
            End Try
            Await RefreshCurrentStageAsync(forceLiveScan:=(_currentStage = PhotoStage.Working))
        End Sub

        Private Sub btnOpenViewerExcel_Click(sender As Object, e As EventArgs) Handles btnOpenViewerExcel.Click
            Dim viewerPath As String = ExcelLedgerService.GetViewerCopyPath(_cfg.ExcelPath)
            If Not String.IsNullOrWhiteSpace(viewerPath) AndAlso File.Exists(_cfg.ExcelPath) Then
                ExcelLedgerService.SyncViewerCopy(_cfg.ExcelPath)
            End If
            Dim openTarget As String = If(File.Exists(viewerPath), viewerPath, _cfg.ExcelPath)
            If File.Exists(openTarget) Then
                Try
                    Process.Start(New ProcessStartInfo(openTarget) With {.UseShellExecute = True})
                    AppLogger.Write("MasterForm", "Excel台帳を開きました: " & openTarget, "INFO")
                Catch ex As Exception
                    ErrorReportDialog.ShowError(Me, "Excel台帳オープンエラー", "MasterForm", ex, "btnOpenViewerExcel_Click")
                    UpdateLogButtonBadge()
                End Try
            Else
                MessageBox.Show(Me, "Excel台帳が見つかりません。先に「全ルート再スキャン＆DB・台帳同期」を実行してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End Sub

        Private Sub btnOpenModelManagerHeader_Click(sender As Object, e As EventArgs) Handles btnOpenModelManagerHeader.Click
            AppLogger.Write("MasterForm", "モデル管理画面を開きました。", "INFO")
            Dim dlg As New ModelManagerForm(_cfg)
            dlg.Show(Me)
        End Sub

        Private Sub btnOpenLedgerViewer_Click(sender As Object, e As EventArgs) Handles btnOpenLedgerViewer.Click, btnOpenLedgerViewerHeader.Click
            AppLogger.Write("MasterForm", "台帳ツリービューアを開きました。", "INFO")
            Dim dlg As New LedgerViewerForm(_cfg)
            dlg.Show(Me)
        End Sub

        Private Sub btnOpenLogs_Click(sender As Object, e As EventArgs) Handles btnOpenLogs.Click
            Using dlg As New LogViewerDialog()
                dlg.ShowDialog(Me)
            End Using
            UpdateLogButtonBadge()
        End Sub

        Private Sub btnOpenHelp_Click(sender As Object, e As EventArgs) Handles btnOpenHelp.Click
            AppWindowManager.OpenHelpCenter(HelpContentService.TopicMaster, False, Me)
        End Sub

        Private Sub btnOpenAbout_Click(sender As Object, e As EventArgs) Handles btnOpenAbout.Click
            AppWindowManager.OpenAboutDialog(Me)
        End Sub

    End Class

End Namespace
