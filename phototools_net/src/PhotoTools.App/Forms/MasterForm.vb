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
                Me.Text = String.Format("PhotoTools Master — 総合管理 v{0}", asmVer.ToString(3))
            End If
            _suppressYearEvent = True
            Try
                cmbArchiveYear.Items.Clear()
                cmbArchiveYear.Items.Add("すべて")
                cmbArchiveYear.SelectedIndex = 0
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
            UpdateLogButtonBadge()
            AppLogger.Write("MasterForm", "マスター画面を開きました (Stage=" & _currentStage.ToString() & ")", "INFO")
            Await RefreshCurrentStageAsync()
            If Not String.IsNullOrWhiteSpace(_pendingFocusDate) Then
                Dim fd As String = _pendingFocusDate
                Dim sh As String = _pendingStageHint
                _pendingFocusDate = ""
                _pendingStageHint = ""
                Await FocusDateAsync(fd, sh)
            End If
        End Sub

        Private Async Sub MasterForm_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
            Try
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
            progressBar.Style = If(busy, ProgressBarStyle.Marquee, ProgressBarStyle.Blocks)
            btnRefreshView.Enabled = Not busy
            btnRunCheck.Enabled = Not busy
            btnSyncAllMismatches.Enabled = Not busy
            btnFixArchivePeriods.Enabled = Not busy
            btnSyncLedger.Enabled = Not busy
            lblStatusBar.Text = statusText
            UpdateSelectionUi()
        End Sub

        Private Async Function RefreshCurrentStageAsync() As Task
            If Not _isInitialized OrElse _isBusy Then Return
            SetBusy(True, "スキャン中...")
            UpdateStageRootsBanner()
            Try
                Dim stage As PhotoStage = _currentStage
                Dim list As List(Of StageDateRecord) = Await Task.Run(Function() MasterStageService.ScanStage(stage, _cfg, AddressOf AppendLiveLog))
                _stageRecords = list

                If stage = PhotoStage.Archive Then
                    _suppressYearEvent = True
                    Try
                        Dim prevYear As String = If(cmbArchiveYear.SelectedItem IsNot Nothing, cmbArchiveYear.SelectedItem.ToString(), "すべて")
                        cmbArchiveYear.Items.Clear()
                        cmbArchiveYear.Items.Add("すべて")
                        For Each y In list.Select(Function(x) x.YearText).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct().OrderByDescending(Function(s) s)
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
            Catch ex As Exception
                AppendLiveLog("スキャンエラー: " & ex.Message)
                ErrorReportDialog.ShowError(Me, "スキャンエラー", "MasterForm", ex, "RefreshCurrentStageAsync")
                UpdateLogButtonBadge()
            Finally
                SetBusy(False, String.Format("{0} 表示中（{1}件）", GetStageLabel(_currentStage), lvDates.Items.Count))
            End Try
        End Function

        Private Sub UpdateStageRootsBanner()
            If _cfg Is Nothing OrElse lblStageRootsInfo Is Nothing Then Return
            Select Case _currentStage
                Case PhotoStage.Working
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2}", _cfg.ImportRoot2, _cfg.RawSaveRoot2, _cfg.DevelopedRoot)
                Case PhotoStage.Completed
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2} (※作業中日付は自動除外)", _cfg.ImportRoot1, _cfg.RawSaveRoot, _cfg.DevelopedRoot)
                Case PhotoStage.Archive
                    lblStageRootsInfo.Text = String.Format("スキャン対象 → 取込元: {0}  |  RAW: {1}  |  現像後: {2}", _cfg.ImportArchiveRoot, _cfg.RawArchiveRoot, _cfg.DevelopedArchiveRoot)
            End Select
        End Sub

        Private Sub RenderStageList()
            lvDates.BeginUpdate()
            lvDates.Items.Clear()
            Dim yearFilter As String = If(_currentStage = PhotoStage.Archive AndAlso cmbArchiveYear.SelectedItem IsNot Nothing, cmbArchiveYear.SelectedItem.ToString(), "すべて")

            Dim shownCount As Integer = 0
            Dim mismatchDates As Integer = 0
            For Each rec In _stageRecords
                If yearFilter <> "すべて" AndAlso Not String.Equals(rec.YearText, yearFilter, StringComparison.OrdinalIgnoreCase) Then Continue For
                Dim lvi As New ListViewItem(rec.DateKey) With {.Tag = rec}
                lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.EventSummary), "—", rec.EventSummary))
                lvi.SubItems.Add((rec.YearText & " " & rec.PeriodText).Trim())
                lvi.SubItems.Add(rec.StatusSummary)
                lvi.SubItems.Add(rec.SubFolderCount.ToString())
                lvi.SubItems.Add(If(rec.MismatchCount > 0, String.Format("ズレ {0}件 ({1})", rec.MismatchCount, rec.MismatchDetail), "OK"))
                If rec.EventNames IsNot Nothing AndAlso rec.EventNames.Count > 0 Then
                    lvi.ToolTipText = "イベント・場所名: " & String.Join(" / ", rec.EventNames)
                End If
                lvDates.Items.Add(lvi)
                shownCount += 1
                If rec.MismatchCount > 0 Then mismatchDates += 1
            Next
            lvDates.EndUpdate()
            lblDateListInfo.Text = String.Format("日付フォルダ一覧 [{0}] : {1}件 / フォルダ名ズレあり: {2} 日付 （複数選択で一括移動可／ダブルクリックまたは1件選択で日次ワークフロー起動可）",
                                                 GetStageLabel(_currentStage), shownCount, mismatchDates)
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

        Public Sub RequestStageRefresh()
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(AddressOf RequestStageRefresh))
                Return
            End If
            Dim _fire As Task = RefreshCurrentStageAsync()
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
                Await RefreshCurrentStageAsync()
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
                    btnLaunchDaily.Enabled = Not _isBusy
                    btnSyncDateNames.Enabled = (Not _isBusy AndAlso rec.MismatchCount > 0)
                    btnSyncDateNames.Text = If(rec.MismatchCount > 0, String.Format("フォルダ名ズレを自動同期 ({0}件)", rec.MismatchCount), "フォルダ名ズレを自動同期")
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
                btnSyncDateNames.Text = "フォルダ名ズレを自動同期"
            Else
                txtDetImp.Text = ""
                txtDetRaw.Text = ""
                txtDetDev.Text = ""
                btnOpenImp.Enabled = False
                btnOpenRaw.Enabled = False
                btnOpenDev.Enabled = False
                btnLaunchDaily.Enabled = False
                btnSyncDateNames.Enabled = False
                btnSyncDateNames.Text = "フォルダ名ズレを自動同期"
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
            Await RefreshCurrentStageAsync()
        End Sub

        Private Sub cmbArchiveYear_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbArchiveYear.SelectedIndexChanged
            If Not _isInitialized OrElse _suppressYearEvent Then Return
            If _currentStage = PhotoStage.Archive Then RenderStageList()
        End Sub

        Private Async Sub btnRefreshView_Click(sender As Object, e As EventArgs) Handles btnRefreshView.Click
            Await RefreshCurrentStageAsync()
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

        Private Async Function MoveSelectedRecordsAsync(targetStage As PhotoStage) As Task
            If _isBusy OrElse lvDates.SelectedItems.Count = 0 Then Return
            Dim selected As New List(Of StageDateRecord)()
            For Each item As ListViewItem In lvDates.SelectedItems
                Dim rec As StageDateRecord = TryCast(item.Tag, StageDateRecord)
                If rec IsNot Nothing Then selected.Add(rec)
            Next
            If selected.Count = 0 Then Return

            Dim ans As DialogResult = MessageBox.Show(Me,
                String.Format("選択した {0} 件の日付フォルダを「{1}」へ移動します。よろしいですか？", selected.Count, GetStageLabel(targetStage)),
                "移動確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If ans <> DialogResult.Yes Then Return

            SetBusy(True, "移動処理を実行中...")
            Try
                Dim movedRootsTotal As Integer = Await Task.Run(Function()
                                                                    Dim total As Integer = 0
                                                                    For Each rec In selected
                                                                        total += MasterStageService.MoveDateRecord(rec, targetStage, _cfg, AddressOf AppendLiveLog)
                                                                    Next
                                                                    Return total
                                                                End Function)
                AppendLiveLog(String.Format("移動完了: {0}日付 / 計{1}ルート移動", selected.Count, movedRootsTotal))
            Catch ex As Exception
                AppendLiveLog("移動エラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "移動エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "移動完了")
            End Try
            Await RefreshCurrentStageAsync()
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
                dlg.Size = New Size(900, 500)
                dlg.MinimumSize = New Size(720, 380)
                dlg.Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Regular, GraphicsUnit.Point)
                dlg.BackColor = Color.FromArgb(248, 250, 252)

                Dim lblHeader As New Label() With {
                    .Location = New Point(14, 12),
                    .Size = New Size(856, 38),
                    .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                    .Text = String.Format("{0}{1}対象: 計 {2} 件（実行予定: {3} 件 / スキップ: {4} 件）",
                                          headerText, Environment.NewLine, items.Count, execCount, skipCount)
                }

                Dim lv As New ListView() With {
                    .Location = New Point(14, 56),
                    .Size = New Size(856, 344),
                    .Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right,
                    .View = View.Details,
                    .FullRowSelect = True,
                    .GridLines = True
                }
                lv.Columns.Add("撮影日", 104)
                lv.Columns.Add("対象ルート", 136)
                lv.Columns.Add("変更前", 220)
                lv.Columns.Add("変更後", 240)
                lv.Columns.Add("状態", 136)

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
                    .Location = New Point(646, 412),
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
                    .Location = New Point(780, 412),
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

            SetBusy(True, "フォルダ名ズレのプレビューを作成中...")
            Dim previewItems As List(Of StageChangePreviewItem) = Nothing
            Try
                previewItems = Await Task.Run(Function() MasterStageService.PreviewSubfolderNameSync(rec))
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "プレビューエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                SetBusy(False, "プレビューエラー")
                Return
            Finally
                SetBusy(False, "確認待機中")
            End Try

            If previewItems Is Nothing OrElse previewItems.Count = 0 Then
                MessageBox.Show(Me, "同期対象となるフォルダ名ズレは見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If Not ShowPreviewConfirmDialog("フォルダ名ズレ同期 — 事前プレビュー確認",
                                            String.Format("撮影日 {0} の取込元・RAWフォルダ名を現像後フォルダ名へ同期します。", rec.DateKey),
                                            previewItems,
                                            "同期を実行") Then
                Return
            End If

            SetBusy(True, "フォルダ名ズレを自動同期中...")
            Try
                Dim cnt As Integer = Await Task.Run(Function() MasterStageService.SyncSubfolderNamesForDate(rec, AddressOf AppendLiveLog))
                MessageBox.Show(Me, String.Format("{0} 件のフォルダ名を現像後に合わせて同期しました。", cnt), "同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "同期エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "同期完了")
            End Try
            Await RefreshCurrentStageAsync()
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

        Private Sub btnOpenSettings_Click(sender As Object, e As EventArgs) Handles btnOpenSettings.Click
            Using dlg As New SettingsForm(_cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    _cfg = ConfigService.Load(_cfg.IniPath)
                    AppendLiveLog("settings.ini を再読込しました。")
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

            SetBusy(True, "全段階のフォルダ名ズレをスキャン中...")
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
                MessageBox.Show(Me, "全段階において同期対象となるフォルダ名ズレは見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If Not ShowPreviewConfirmDialog("全段階 フォルダ名ズレ一括同期 — 事前プレビュー確認",
                                            "作業用・作業完了後・長期アーカイブの全段階で検出されたフォルダ名ズレを現像後名へ一括同期します。",
                                            previewItems,
                                            "一括同期を実行") Then
                Return
            End If

            SetBusy(True, "全段階のフォルダ名ズレを一括同期中...")
            Try
                Dim total As Integer = Await Task.Run(Function()
                                                          Dim cnt As Integer = 0
                                                          For Each st In New PhotoStage() {PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive}
                                                              For Each rec In MasterStageService.ScanStage(st, _cfg)
                                                                  If rec.MismatchCount > 0 Then
                                                                      cnt += MasterStageService.SyncSubfolderNamesForDate(rec, AddressOf AppendLiveLog)
                                                                  End If
                                                              Next
                                                          Next
                                                          Return cnt
                                                      End Function)
                MessageBox.Show(Me, String.Format("合計 {0} 件のフォルダ名ズレを同期しました。", total), "一括同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppendLiveLog("一括同期エラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "一括同期エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "一括同期完了")
            End Try
            Await RefreshCurrentStageAsync()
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

            SetBusy(True, "アーカイブ年\期仕分けを整理中...")
            Try
                Dim cnt As Integer = Await Task.Run(Function() MasterStageService.FixArchivePeriods(_cfg, AddressOf AppendLiveLog))
                MessageBox.Show(Me, String.Format("合計 {0} 件のアーカイブフォルダを年\期配下へ整理しました。", cnt), "整理完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppendLiveLog("アーカイブ整理エラー: " & ex.Message)
                MessageBox.Show(Me, ex.Message, "アーカイブ整理エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                SetBusy(False, "アーカイブ整理完了")
            End Try
            Await RefreshCurrentStageAsync()
        End Sub

        Private Async Sub btnSyncLedger_Click(sender As Object, e As EventArgs) Handles btnSyncLedger.Click
            If _isBusy Then Return
            SetBusy(True, "全8ルート横断スキャン・台帳自動補完＆リンク修復を実行中...")
            Try
                Dim res As BackfillHealResult = Await Task.Run(Function() ExcelLedgerService.InvokeFullBackfillAndHeal(_cfg, AddressOf AppendLiveLog))
                Dim summary As String =
                    "=== 全8ルート 台帳自動補完・セルフヒーリング結果 ===" & ControlChars.CrLf &
                    String.Format("実行日時           : {0:yyyy/MM/dd HH:mm:ss}", DateTime.Now) & ControlChars.CrLf &
                    String.Format("スキャン対象数     : {0} 相対フォルダ", res.ScannedRelativeCount) & ControlChars.CrLf &
                    String.Format("新規補完登録       : {0} 行", res.AddedNewRowCount) & ControlChars.CrLf &
                    String.Format("既存空欄補完       : {0} セル", res.FilledBlankCellCount) & ControlChars.CrLf &
                    String.Format("リンク切れ修復     : {0} セル", res.HealedBrokenLinkCount) & ControlChars.CrLf &
                    String.Format("撮影日誤記修復     : {0} 件", res.DateRepairedCount) & ControlChars.CrLf &
                    String.Format("空データ区分クリア : {0} 件", res.CategoryClearedCount) & ControlChars.CrLf &
                    String.Format("未接続パス保全     : {0} セル", res.PreservedOfflineCount) & ControlChars.CrLf &
                    String.Format("更新後総行数       : {0} 行", res.TotalRowsAfter) & ControlChars.CrLf &
                    String.Format("閲覧用コピー       : {0}", If(res.ViewerCopySynced, "更新成功", "スキップ（閲覧中など）")) & ControlChars.CrLf
                txtLedgerSummary.Text = summary
                MessageBox.Show(Me, summary, "台帳補完・リンク修復完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppendLiveLog("台帳補完エラー: " & ex.Message)
                ErrorReportDialog.ShowError(Me, "台帳エラー", "MasterForm", ex, "btnSyncLedger_Click")
                UpdateLogButtonBadge()
            Finally
                SetBusy(False, "台帳補完完了")
            End Try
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
                MessageBox.Show(Me, "Excel台帳が見つかりません。先に「全ルート台帳補完・リンク修復を実行」を実行してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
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

    End Class

End Namespace
