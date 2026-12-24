Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 Step3MonitorDialog.vb
'   Step 5（Luminar Neo 書き出し監視＆自動仕分け）のリアルタイム監視画面。ファイル検出ログ、完了判定、Discord 通知、完了後電源アクションを制御する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' Step 5（Luminar Neo 書き出し監視＆自動仕分け）のリアルタイム監視画面。ファイル検出ログ、完了判定、Discord 通知、完了後電源アクションを制御する。
    ''' </summary>
    Public Class Step3MonitorDialog

        ''' <summary>
        ''' Flow・フィルタ・モード（FlowFilterMode）を表す列挙型。
        ''' </summary>
        Private Enum FlowFilterMode
            All = 0
            Unsorted = 1
            Sorted = 2
        End Enum

        ''' <summary>
        ''' Flow・行・ステータス（FlowRowStatus）を表す列挙型。
        ''' </summary>
        Private Enum FlowRowStatus
            Sorted = 0
            DevPending = 1
            FixedWaiting = 2
            Held = 3
        End Enum

        ''' <summary>
        ''' セッション・Flow・行（SessionFlowRow）を表すクラス。
        ''' </summary>
        Private Class SessionFlowRow
            Public Property FileName As String = ""
            Public Property FromFixedOutput As Boolean = False
            Public Property FixedDone As Boolean = False
            Public Property FixedWaiting As Boolean = False
            Public Property FixedTime As Nullable(Of DateTime) = Nothing
            Public Property DevDone As Boolean = False
            Public Property DevWaiting As Boolean = False
            Public Property DevTime As Nullable(Of DateTime) = Nothing
            Public Property TargetSubFolder As String = ""
            Public Property SortedTime As Nullable(Of DateTime) = Nothing
            Public Property Status As FlowRowStatus = FlowRowStatus.Held
            Public Property ActiveHoldStage As Nullable(Of Step3FlowStage) = Nothing
            Public Property Reason As String = ""
            Public Property LastUpdatedAt As DateTime = DateTime.Now
        End Class

        Private ReadOnly _devDateFolder As String
        Private ReadOnly _rawDateFolder As String
        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _fileCache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _sessionRows As New Dictionary(Of String, SessionFlowRow)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _filterFontActive As New Font("Yu Gothic UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point)
        Private ReadOnly _filterFontNormal As New Font("Yu Gothic UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point)
        Private _currentFilter As FlowFilterMode = FlowFilterMode.All
        Private _isMonitoring As Boolean = False
        Private _isSweeping As Boolean = False
        Private _pendingResweep As Boolean = False
        Private _devWatcher As FileSystemWatcher = Nothing
        Private _outputWatcher As FileSystemWatcher = Nothing
        Private _totalMovedToDev As Integer = 0
        Private _totalMoved As Integer = 0
        Private _lastHoldCount As Integer = 0
        Private _isInitializingUi As Boolean = True

        ' Luminar エクスポート完了監視・電源制御・Discord リモート操作
        ''' <summary>
        ''' Post・書き出し・アクション・モード（PostExportActionMode）を表す列挙型。
        ''' </summary>
        Private Enum PostExportActionMode
            NoneContinue = 0
            StopMonitorOnly = 1
            StopAndSleep = 2
            StopAndShutdown = 3
            DiscordRemoteChoice = 4
        End Enum

        Private _pnlCompletion As Panel
        Private _cmbAfterExportAction As ComboBox
        Private _chkSendDiscordOnComplete As CheckBox
        Private _chkAbortOnUnsorted As CheckBox
        Private _btnCancelRemoteWait As Button
        Private _lblExportWatchStatus As Label
        Private _exportWatchTimer As System.Windows.Forms.Timer
        Private _luminarSampler As LuminarActivitySampler
        Private _isSamplingLuminar As Boolean = False
        Private _hasExportActivitySinceMonitorStart As Boolean = False
        Private _lastFileActivityUtc As DateTime = DateTime.MinValue
        Private _soundDetectedUtc As Nullable(Of DateTime) = Nothing
        Private _idleSinceUtc As Nullable(Of DateTime) = Nothing
        Private _isHandlingCompletion As Boolean = False
        Private _completionHandledForCurrentRun As Boolean = False
        Private _remoteCts As CancellationTokenSource = Nothing
        Private _activeRemoteSession As DiscordRemoteSession = Nothing
        Private _remotePendingMessageId As String = ""

        ''' <summary>
        ''' Step3MonitorDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _devDateFolder = ""
            _rawDateFolder = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
            InitializeCompletionControlPanel()
            InitializeOutputMoveState()
        End Sub

        ''' <summary>
        ''' Step3MonitorDialog のインスタンスを初期化する（引数: devDateFolder、rawDateFolder、cfg）。
        ''' </summary>
        Public Sub New(devDateFolder As String, rawDateFolder As String, cfg As AppConfig)
            _devDateFolder = If(devDateFolder, "")
            _rawDateFolder = If(rawDateFolder, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
            InitializeCompletionControlPanel()
            InitializeOutputMoveState()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 出力先・Move・状態について初期化して構築する。
        ''' </summary>
        Private Sub InitializeOutputMoveState()
            _isInitializingUi = True
            Try
                Dim outDir As String = If(_cfg.DevelopOutputFolder, "").Trim()
                Dim hasValidOutput As Boolean = Not String.IsNullOrWhiteSpace(outDir) AndAlso Directory.Exists(outDir)

                If String.IsNullOrWhiteSpace(outDir) Then
                    lblOutputPathInfo.Text = "固定現像出力先: 未設定（設定画面「フォルダ・台帳パス」で指定してください）"
                    lblOutputPathInfo.ForeColor = Color.FromArgb(146, 64, 14)
                    btnOpenOutput.Enabled = False
                ElseIf Not Directory.Exists(outDir) Then
                    lblOutputPathInfo.Text = "固定現像出力先 (未検出): " & outDir & "  ※設定画面でパスを確認してください"
                    lblOutputPathInfo.ForeColor = Color.FromArgb(185, 28, 28)
                    btnOpenOutput.Enabled = False
                Else
                    lblOutputPathInfo.Text = "固定現像出力先: " & outDir & "  →  移動先: " & _devDateFolder
                    lblOutputPathInfo.ForeColor = Color.FromArgb(51, 65, 85)
                    btnOpenOutput.Enabled = True
                End If

                chkAutoMoveOutput.Checked = hasValidOutput AndAlso _cfg.AutoMoveFromOutputFolder
                UpdateRunOnceButtonLabel()
                UpdateFilterButtonsUi(0, 0, 0)
                UpdateMonitorStatusLabel()
            Finally
                _isInitializingUi = False
            End Try
        End Sub

        ''' <summary>
        ''' Run・Once・ボタン・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateRunOnceButtonLabel()
            If chkAutoMoveOutput.Checked Then
                btnRunOnce.Text = "今すぐ1回移動+振分"
            Else
                btnRunOnce.Text = "今すぐ1回振分"
            End If
        End Sub

        ''' <summary>
        ''' 監視・ステータス・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateMonitorStatusLabel()
            Dim stateText As String
            If _isMonitoring Then
                stateText = If(chkAutoMoveOutput.Checked, "ON (即時・移動+振分)", "ON (即時・振分のみ)")
                lblMonitorState.ForeColor = Color.FromArgb(15, 118, 110)
            Else
                stateText = "OFF"
                lblMonitorState.ForeColor = Color.DimGray
            End If
            lblMonitorState.Text = String.Format("監視: {0} / 移動: {1}件 / 振分: {2}件 / 保留: {3}件",
                                                 stateText, _totalMovedToDev, _totalMoved, _lastHoldCount)
        End Sub

        ''' <summary>
        ''' 出力先・フォルダ・Useについて入力値や前提条件の妥当性を検証する。
        ''' </summary>
        Private Function ValidateOutputFolderForUse(actionLabel As String) As Boolean
            Dim outDir As String = If(_cfg.DevelopOutputFolder, "").Trim()
            If String.IsNullOrWhiteSpace(outDir) Then
                MessageBox.Show(Me,
                                actionLabel & "を使用するには、設定画面の「フォルダ・台帳パス」タブで「固定現像出力先 (Step5監視)」を設定してください。",
                                "固定現像出力先が未設定",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
                Return False
            End If
            If Not Directory.Exists(outDir) Then
                MessageBox.Show(Me,
                                "設定されている固定現像出力先フォルダが見つかりません:" & Environment.NewLine & outDir & Environment.NewLine & Environment.NewLine &
                                "フォルダを作成するか、設定画面で正しいパスを指定してください。",
                                "フォルダ未検出",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
                Return False
            End If
            Return True
        End Function

        ''' <summary>
        ''' Create・セッション・行について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetOrCreateSessionRow(fileName As String) As SessionFlowRow
            Dim row As SessionFlowRow = Nothing
            If Not _sessionRows.TryGetValue(fileName, row) Then
                row = New SessionFlowRow() With {
                    .FileName = fileName,
                    .LastUpdatedAt = DateTime.Now
                }
                _sessionRows(fileName) = row
            End If
            Return row
        End Function

        ''' <summary>
        ''' 管理段階・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatStageText(label As String, ts As Nullable(Of DateTime)) As String
            If String.IsNullOrWhiteSpace(label) Then Return ""
            If ts.HasValue Then
                Return String.Format("{0} ({1:HH:mm:ss})", label, ts.Value)
            End If
            Return label
        End Function

        ''' <summary>
        ''' Sweep・結果・Into・セッションについて複数データを統合・マージする。
        ''' </summary>
        Private Sub MergeSweepResultIntoSession(res As Step3SweepResult, sweptFixedOutput As Boolean, sweptDevRoot As Boolean)
            If res Is Nothing Then Return

            Dim touchedInFixed As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim touchedInDev As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            If res.ProcessedItems IsNot Nothing Then
                For Each ev In res.ProcessedItems
                    If ev Is Nothing OrElse String.IsNullOrWhiteSpace(ev.FileName) Then Continue For
                    Dim row As SessionFlowRow = GetOrCreateSessionRow(ev.FileName)

                    If ev.SourceStage = Step3FlowStage.FixedOutput AndAlso ev.TargetStage = Step3FlowStage.DevRoot Then
                        row.FromFixedOutput = True
                        row.FixedDone = True
                        row.FixedWaiting = False
                        row.FixedTime = ev.ProcessedAt
                        row.DevDone = False
                        row.DevWaiting = True
                        row.DevTime = ev.ProcessedAt
                        row.TargetSubFolder = ""
                        row.SortedTime = Nothing
                        row.Status = FlowRowStatus.DevPending
                        row.ActiveHoldStage = Nothing
                        row.Reason = "現像後直下へ移動済（未振分）"
                        row.LastUpdatedAt = ev.ProcessedAt
                        touchedInFixed.Add(ev.FileName)
                        touchedInDev.Add(ev.FileName)
                    ElseIf ev.SourceStage = Step3FlowStage.DevRoot AndAlso ev.TargetStage = Step3FlowStage.SortedSubFolder Then
                        If row.Status = FlowRowStatus.Sorted AndAlso Not touchedInFixed.Contains(ev.FileName) Then
                            row.FromFixedOutput = False
                            row.FixedDone = False
                            row.FixedWaiting = False
                            row.FixedTime = Nothing
                        End If
                        row.DevDone = True
                        row.DevWaiting = False
                        row.DevTime = ev.ProcessedAt
                        row.TargetSubFolder = If(ev.TargetSubFolder, "")
                        row.SortedTime = ev.ProcessedAt
                        row.Status = FlowRowStatus.Sorted
                        row.ActiveHoldStage = Nothing
                        row.Reason = ""
                        row.LastUpdatedAt = ev.ProcessedAt
                        touchedInDev.Add(ev.FileName)
                    End If
                Next
            End If

            If res.HoldItems IsNot Nothing Then
                For Each h In res.HoldItems
                    If h Is Nothing OrElse String.IsNullOrWhiteSpace(h.FileName) Then Continue For
                    Dim row As SessionFlowRow = GetOrCreateSessionRow(h.FileName)
                    Dim rText As String = If(h.Reason, "")

                    If h.SourceStage = Step3FlowStage.FixedOutput Then
                        touchedInFixed.Add(h.FileName)
                        row.FromFixedOutput = True
                        row.FixedDone = False
                        row.FixedWaiting = True
                        row.FixedTime = h.DetectedAt
                        row.DevDone = False
                        row.DevWaiting = False
                        row.DevTime = Nothing
                        row.TargetSubFolder = ""
                        row.SortedTime = Nothing
                        row.Status = If(rText.Contains("書き出し中") OrElse rText.Contains("使用中") OrElse rText.Contains("ロック中"),
                                        FlowRowStatus.FixedWaiting,
                                        FlowRowStatus.Held)
                        row.ActiveHoldStage = Step3FlowStage.FixedOutput
                        row.Reason = rText
                        row.LastUpdatedAt = h.DetectedAt
                    Else
                        touchedInDev.Add(h.FileName)
                        If row.Status = FlowRowStatus.Sorted AndAlso Not touchedInFixed.Contains(h.FileName) Then
                            row.FromFixedOutput = False
                            row.FixedDone = False
                            row.FixedWaiting = False
                            row.FixedTime = Nothing
                        End If
                        row.DevDone = False
                        row.DevWaiting = True
                        row.DevTime = h.DetectedAt
                        row.TargetSubFolder = ""
                        row.SortedTime = Nothing
                        row.Status = FlowRowStatus.Held
                        row.ActiveHoldStage = Step3FlowStage.DevRoot
                        row.Reason = rText
                        row.LastUpdatedAt = h.DetectedAt
                    End If
                Next
            End If

            ' 外部で移動・削除されて走査対象フォルダから消えた未振分・保留行を整理（振分済履歴は維持）
            Dim staleKeys As New List(Of String)()
            For Each kvp In _sessionRows
                Dim row As SessionFlowRow = kvp.Value
                If row.Status = FlowRowStatus.Sorted Then Continue For

                If sweptFixedOutput AndAlso row.ActiveHoldStage.HasValue AndAlso row.ActiveHoldStage.Value = Step3FlowStage.FixedOutput Then
                    If Not touchedInFixed.Contains(kvp.Key) Then
                        staleKeys.Add(kvp.Key)
                    End If
                ElseIf sweptDevRoot Then
                    Dim isDevTracked As Boolean = (row.Status = FlowRowStatus.DevPending) OrElse
                                                  (row.ActiveHoldStage.HasValue AndAlso row.ActiveHoldStage.Value = Step3FlowStage.DevRoot)
                    If isDevTracked AndAlso Not touchedInDev.Contains(kvp.Key) Then
                        staleKeys.Add(kvp.Key)
                    End If
                End If
            Next

            For Each k In staleKeys
                _sessionRows.Remove(k)
            Next
        End Sub

        ''' <summary>
        ''' フィルタ・Buttons・UIについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateFilterButtonsUi(allCount As Integer, unsortedCount As Integer, sortedCount As Integer)
            btnFilterAll.Text = String.Format("全て ({0})", allCount)
            btnFilterUnsorted.Text = String.Format("未振分 ({0})", unsortedCount)
            btnFilterSorted.Text = String.Format("振分済 ({0})", sortedCount)

            ApplyFilterButtonStyle(btnFilterAll, _currentFilter = FlowFilterMode.All)
            ApplyFilterButtonStyle(btnFilterUnsorted, _currentFilter = FlowFilterMode.Unsorted)
            ApplyFilterButtonStyle(btnFilterSorted, _currentFilter = FlowFilterMode.Sorted)
        End Sub

        ''' <summary>
        ''' フィルタ・ボタン・書式スタイルについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyFilterButtonStyle(btn As Button, isActive As Boolean)
            Dim targetFont As Font = If(isActive, _filterFontActive, _filterFontNormal)
            If isActive Then
                btn.BackColor = Color.FromArgb(37, 99, 235)
                btn.ForeColor = Color.White
            Else
                btn.BackColor = Color.White
                btn.ForeColor = Color.FromArgb(51, 65, 85)
            End If
            If btn.Font IsNot targetFont Then
                btn.Font = targetFont
            End If
        End Sub

        ''' <summary>
        ''' セッション・Flow・一覧について画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderSessionFlowList()
            Dim allCount As Integer = _sessionRows.Count
            Dim unsortedCount As Integer = 0
            Dim sortedCount As Integer = 0
            For Each r In _sessionRows.Values
                If r.Status = FlowRowStatus.Sorted Then
                    sortedCount += 1
                Else
                    unsortedCount += 1
                End If
            Next

            _lastHoldCount = unsortedCount
            UpdateFilterButtonsUi(allCount, unsortedCount, sortedCount)

            Dim filtered As IEnumerable(Of SessionFlowRow) = _sessionRows.Values
            Select Case _currentFilter
                Case FlowFilterMode.Unsorted
                    filtered = filtered.Where(Function(r) r.Status <> FlowRowStatus.Sorted)
                Case FlowFilterMode.Sorted
                    filtered = filtered.Where(Function(r) r.Status = FlowRowStatus.Sorted)
            End Select

            ' 「全て」表示では対応が必要な未振分・保留を上部、振分済を下部（各グループ内は更新時刻の新しい順）
            Dim ordered As List(Of SessionFlowRow) = filtered.
                OrderBy(Function(r) If(r.Status = FlowRowStatus.Sorted, 1, 0)).
                ThenByDescending(Function(r) r.LastUpdatedAt).
                ThenBy(Function(r) r.FileName, StringComparer.OrdinalIgnoreCase).
                ToList()

            lvHold.BeginUpdate()
            Try
                lvHold.Items.Clear()
                For Each row In ordered
                    Dim statusText As String
                    Dim rowBack As Color
                    Dim rowFore As Color
                    Select Case row.Status
                        Case FlowRowStatus.Sorted
                            statusText = "振分済"
                            rowBack = Color.FromArgb(240, 253, 244)
                            rowFore = Color.FromArgb(22, 101, 52)
                        Case FlowRowStatus.DevPending
                            statusText = "未振分"
                            rowBack = Color.FromArgb(255, 251, 235)
                            rowFore = Color.FromArgb(146, 64, 14)
                        Case FlowRowStatus.FixedWaiting
                            statusText = "移動待機"
                            rowBack = Color.FromArgb(255, 251, 235)
                            rowFore = Color.FromArgb(146, 64, 14)
                        Case Else
                            statusText = "保留"
                            rowBack = Color.FromArgb(254, 242, 242)
                            rowFore = Color.FromArgb(153, 27, 27)
                    End Select

                    Dim fixedText As String = ""
                    If row.FromFixedOutput Then
                        If row.FixedDone Then
                            fixedText = FormatStageText("済", row.FixedTime)
                        ElseIf row.FixedWaiting Then
                            fixedText = FormatStageText("待機", row.FixedTime)
                        End If
                    End If

                    Dim devText As String = ""
                    If row.DevDone Then
                        devText = FormatStageText("済", row.DevTime)
                    ElseIf row.DevWaiting Then
                        devText = FormatStageText("待機", row.DevTime)
                    End If

                    Dim targetText As String = ""
                    If row.Status = FlowRowStatus.Sorted AndAlso Not String.IsNullOrWhiteSpace(row.TargetSubFolder) Then
                        targetText = FormatStageText(row.TargetSubFolder, row.SortedTime)
                    End If

                    Dim lvi As New ListViewItem(row.FileName) With {
                        .Tag = row,
                        .BackColor = rowBack,
                        .ForeColor = rowFore
                    }
                    lvi.SubItems.Add(statusText)
                    lvi.SubItems.Add(fixedText)
                    lvi.SubItems.Add(devText)
                    lvi.SubItems.Add(targetText)
                    lvi.SubItems.Add(If(row.Reason, ""))
                    lvHold.Items.Add(lvi)
                Next
            Finally
                lvHold.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' フィルタ・全体（btnFilterAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnFilterAll_Click(sender As Object, e As EventArgs) Handles btnFilterAll.Click
            _currentFilter = FlowFilterMode.All
            RenderSessionFlowList()
        End Sub

        ''' <summary>
        ''' フィルタ・未仕分け（btnFilterUnsorted）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnFilterUnsorted_Click(sender As Object, e As EventArgs) Handles btnFilterUnsorted.Click
            _currentFilter = FlowFilterMode.Unsorted
            RenderSessionFlowList()
        End Sub

        ''' <summary>
        ''' フィルタ・Sorted（btnFilterSorted）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnFilterSorted_Click(sender As Object, e As EventArgs) Handles btnFilterSorted.Click
            _currentFilter = FlowFilterMode.Sorted
            RenderSessionFlowList()
        End Sub

        ''' <summary>
        ''' 表示・ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendScreenLog(line As String)
            If IsDisposed OrElse Disposing Then Return
            txtLog.AppendText(String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, line, ControlChars.CrLf))
        End Sub

        ''' <summary>
        ''' Sweep・Onceに関する非同期で処理を実行する。
        ''' </summary>
        Private Async Function SweepOnceAsync(Optional isManual As Boolean = False) As Task
            If _isSweeping OrElse IsDisposed OrElse Disposing Then Return
            _isSweeping = True
            Try
                Dim overwrite As Boolean = chkOverwrite.Checked
                Dim moveFromOutput As Boolean = chkAutoMoveOutput.Checked
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim res As Step3SweepResult = Await Task.Run(Function()
                                                                 If moveFromOutput Then
                                                                     Return WorkflowStepsService.ExecuteStep3PipelineOnce(_devDateFolder, _rawDateFolder, _cfg, overwrite, True, _fileCache)
                                                                 Else
                                                                     Return WorkflowStepsService.ExecuteStep3SweepOnce(_devDateFolder, _rawDateFolder, _cfg, overwrite, _fileCache)
                                                                 End If
                                                             End Function)
                If IsDisposed OrElse Disposing Then Return

                _totalMovedToDev += res.MovedToDevCount
                _totalMoved += res.MovedCount

                For Each logLine In res.Logs
                    AppendScreenLog(logLine)
                Next

                If isManual AndAlso res.MovedToDevCount = 0 AndAlso res.MovedCount = 0 AndAlso res.Logs.Count = 0 Then
                    AppendScreenLog(If(moveFromOutput, "固定出力先および現像後直下に新規処理対象の画像はありませんでした。", "現像後直下に新規振分対象の画像はありませんでした。"))
                End If

                If res.MovedToDevCount > 0 OrElse res.MovedCount > 0 Then
                    If _isMonitoring Then
                        _hasExportActivitySinceMonitorStart = True
                        _lastFileActivityUtc = DateTime.UtcNow
                        _idleSinceUtc = Nothing
                        If _soundDetectedUtc.HasValue Then
                            _soundDetectedUtc = Nothing
                        End If
                    End If
                    AppLogger.Write("Step3MonitorDialog",
                                    String.Format("Step5実行完了: 出力先移動={0}件 / RAW振分={1}件 / 保留={2}件 / MoveLink={3}",
                                                  res.MovedToDevCount, res.MovedCount, res.HoldItems.Count, moveFromOutput),
                                    "INFO")
                    EnqueueStep3PhotoExifAutoScan(res)
                End If

                MergeSweepResultIntoSession(res, sweptFixedOutput:=moveFromOutput, sweptDevRoot:=True)
                RenderSessionFlowList()
                UpdateMonitorStatusLabel()

                ' 書き込み中・ロック中で待機中のファイルがある場合のみ再試行タイマーを動かし、なければ完全アイドル待機へ戻す
                If _isMonitoring Then
                    Dim hasWriteLockHold As Boolean = False
                    If res.HoldItems IsNot Nothing Then
                        For Each h In res.HoldItems
                            Dim r As String = If(h.Reason, "")
                            If r.Contains("書き出し中") OrElse r.Contains("使用中") OrElse r.Contains("ロック中") Then
                                hasWriteLockHold = True
                                Exit For
                            End If
                        Next
                    End If
                    If hasWriteLockHold Then
                        If Not tmrWatch.Enabled Then tmrWatch.Start()
                    Else
                        If tmrWatch.Enabled Then tmrWatch.Stop()
                    End If
                Else
                    If tmrWatch.Enabled Then tmrWatch.Stop()
                End If
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "SweepOnceAsync")
                If Not IsDisposed AndAlso Not Disposing Then
                    AppendScreenLog("[エラー] " & ex.Message)
                    If isManual Then
                        PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "Step 5 実行エラー", "Step 5 の処理中にエラーが発生しました。", ex, "Step3MonitorDialog.SweepOnceAsync")
                    End If
                End If
            Finally
                _isSweeping = False
                If _pendingResweep AndAlso _isMonitoring AndAlso Not IsDisposed AndAlso Not Disposing Then
                    _pendingResweep = False
                    ScheduleDebouncedSweep()
                End If
            End Try
        End Function

        ''' <summary>
        ''' 出力先・Onlyについて非同期でファイルまたはフォルダを移動する（エラー時はログ記録）。
        ''' </summary>
        Private Async Function MoveOutputOnlyAsync() As Task
            If _isSweeping OrElse IsDisposed OrElse Disposing Then Return
            If Not ValidateOutputFolderForUse("一括移動") Then Return

            _isSweeping = True
            btnMoveOutputNow.Enabled = False
            Try
                Dim overwrite As Boolean = chkOverwrite.Checked
                Dim outDir As String = _cfg.DevelopOutputFolder
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim res As Step3SweepResult = Await Task.Run(Function() WorkflowStepsService.ExecuteStep3MoveFromOutputFolder(outDir, _devDateFolder, _cfg, overwrite, _fileCache))
                If IsDisposed OrElse Disposing Then Return

                _totalMovedToDev += res.MovedToDevCount
                For Each logLine In res.Logs
                    AppendScreenLog(logLine)
                Next

                If res.MovedToDevCount = 0 AndAlso res.HoldItems.Count = 0 AndAlso res.Logs.Count = 0 Then
                    AppendScreenLog("固定現像出力先に移動対象の画像はありませんでした。")
                Else
                    AppendScreenLog(String.Format("一括移動完了: {0}件を現像後フォルダ直下へ移動しました（保留: {1}件）。", res.MovedToDevCount, res.HoldItems.Count))
                    AppLogger.Write("Step3MonitorDialog",
                                    String.Format("固定現像出力先から一括移動完了: 移動={0}件 / 保留={1}件 / From={2} -> To={3}",
                                                  res.MovedToDevCount, res.HoldItems.Count, outDir, _devDateFolder),
                                    "INFO")
                    If res.MovedToDevCount > 0 Then
                        EnqueueStep3PhotoExifAutoScan(res)
                    End If
                End If

                MergeSweepResultIntoSession(res, sweptFixedOutput:=True, sweptDevRoot:=False)
                RenderSessionFlowList()
                UpdateMonitorStatusLabel()
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "MoveOutputOnlyAsync")
                If Not IsDisposed AndAlso Not Disposing Then
                    AppendScreenLog("[エラー] " & ex.Message)
                    PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "一括移動エラー", "固定現像出力先からの一括移動中にエラーが発生しました。", ex, "Step3MonitorDialog.MoveOutputOnlyAsync")
                End If
            Finally
                _isSweeping = False
                If Not IsDisposed AndAlso Not Disposing Then
                    btnMoveOutputNow.Enabled = True
                    If _pendingResweep AndAlso _isMonitoring Then
                        _pendingResweep = False
                        ScheduleDebouncedSweep()
                    End If
                End If
            End Try
        End Function

        ''' <summary>
        ''' 現像後の移動・自動仕分けが完了した画像ファイルを撮影データ分析のバックグラウンド登録キューへ投入する。
        ''' </summary>
        Private Sub EnqueueStep3PhotoExifAutoScan(res As Step3SweepResult)
            If res Is Nothing OrElse _cfg Is Nothing OrElse Not _cfg.IsPhotoStatsEnabled OrElse Not _cfg.PhotoStatsAutoScanOnDevelop Then Return
            If String.IsNullOrWhiteSpace(_devDateFolder) Then Return
            Try
                Dim destPaths As New List(Of String)()
                If res.ProcessedItems IsNot Nothing AndAlso res.ProcessedItems.Count > 0 Then
                    For Each item In res.ProcessedItems
                        If item Is Nothing OrElse String.IsNullOrWhiteSpace(item.FileName) Then Continue For
                        Dim candidate As String = ""
                        If item.TargetStage = Step3FlowStage.SortedSubFolder AndAlso Not String.IsNullOrWhiteSpace(item.TargetSubFolder) Then
                            candidate = Path.Combine(_devDateFolder, item.TargetSubFolder, item.FileName)
                        ElseIf item.TargetStage = Step3FlowStage.DevRoot Then
                            candidate = Path.Combine(_devDateFolder, item.FileName)
                        End If
                        If Not String.IsNullOrWhiteSpace(candidate) AndAlso File.Exists(candidate) Then
                            destPaths.Add(candidate)
                        End If
                    Next
                End If
                If destPaths.Count > 0 Then
                    PhotoExifBackgroundService.EnqueueFiles(_cfg, destPaths, "Dev")
                End If
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "EnqueueStep3PhotoExifAutoScan")
            End Try
        End Sub

        ''' <summary>
        ''' 自動・Move・出力先（chkAutoMoveOutput）のチェック状態変更時イベントを処理する（settings.ini へ保存・エラー時はログ記録）。
        ''' </summary>
        Private Sub chkAutoMoveOutput_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoMoveOutput.CheckedChanged
            If _isInitializingUi Then Return

            If chkAutoMoveOutput.Checked Then
                If Not ValidateOutputFolderForUse("固定現像出力先からの自動移動連動") Then
                    _isInitializingUi = True
                    chkAutoMoveOutput.Checked = False
                    _isInitializingUi = False
                    Return
                End If
            End If

            _cfg.AutoMoveFromOutputFolder = chkAutoMoveOutput.Checked
            Try
                ConfigService.Save(_cfg)
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "SaveAutoMoveToggle")
            End Try

            UpdateRunOnceButtonLabel()
            UpdateMonitorStatusLabel()
            Dim stateText As String = If(chkAutoMoveOutput.Checked, "ON（固定出力先→現像後→仕分け連動）", "OFF（現像後フォルダの仕分けのみ）")
            AppendScreenLog("自動移動連動を " & stateText & " に切り替えました。")
            AppLogger.Write("Step3MonitorDialog", "自動移動連動切替: " & stateText, "INFO")

            ' 監視中であれば固定出力先ウォッチャーも即座に反映
            If _isMonitoring Then
                RebuildFileWatchers()
                If chkAutoMoveOutput.Checked Then
                    ScheduleDebouncedSweep()
                End If
            End If
        End Sub

        ''' <summary>
        ''' フォルダ・監視について新規に生成する。
        ''' </summary>
        Private Function CreateFolderWatcher(folderPath As String) As FileSystemWatcher
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then Return Nothing
            Dim w As New FileSystemWatcher(folderPath) With {
                .IncludeSubdirectories = False,
                .InternalBufferSize = 65536,
                .NotifyFilter = NotifyFilters.FileName Or NotifyFilters.LastWrite Or NotifyFilters.Size Or NotifyFilters.CreationTime
            }
            AddHandler w.Created, AddressOf OnWatcherFileEvent
            AddHandler w.Changed, AddressOf OnWatcherFileEvent
            AddHandler w.Renamed, AddressOf OnWatcherRenamedEvent
            AddHandler w.Error, AddressOf OnWatcherErrorEvent
            w.EnableRaisingEvents = True
            Return w
        End Function

        ''' <summary>
        ''' 監視について使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeWatcher(ByRef watcher As FileSystemWatcher)
            If watcher Is Nothing Then Return
            Try
                watcher.EnableRaisingEvents = False
                RemoveHandler watcher.Created, AddressOf OnWatcherFileEvent
                RemoveHandler watcher.Changed, AddressOf OnWatcherFileEvent
                RemoveHandler watcher.Renamed, AddressOf OnWatcherRenamedEvent
                RemoveHandler watcher.Error, AddressOf OnWatcherErrorEvent
                watcher.Dispose()
            Catch
            Finally
                watcher = Nothing
            End Try
        End Sub

        ''' <summary>
        ''' 全体・フォルダ監視群について使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeAllWatchers()
            DisposeWatcher(_devWatcher)
            DisposeWatcher(_outputWatcher)
        End Sub

        ''' <summary>
        ''' Rebuild・ファイル・フォルダ監視群に関する処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Private Sub RebuildFileWatchers()
            DisposeAllWatchers()
            If Not _isMonitoring Then Return

            If Not String.IsNullOrWhiteSpace(_devDateFolder) Then
                Try
                    If Not Directory.Exists(_devDateFolder) Then Directory.CreateDirectory(_devDateFolder)
                    _devWatcher = CreateFolderWatcher(_devDateFolder)
                Catch ex As Exception
                    AppLogger.WriteError("Step3MonitorDialog", ex, "CreateDevWatcher")
                    AppendScreenLog("[警告] 現像後フォルダの監視開始に失敗しました: " & ex.Message)
                End Try
            End If

            If chkAutoMoveOutput.Checked Then
                Dim outDir As String = If(_cfg.DevelopOutputFolder, "").Trim()
                If Not String.IsNullOrWhiteSpace(outDir) AndAlso Directory.Exists(outDir) Then
                    Dim normOut As String = Path.GetFullPath(outDir).TrimEnd("\"c, "/"c)
                    Dim normDev As String = If(String.IsNullOrWhiteSpace(_devDateFolder), "", Path.GetFullPath(_devDateFolder).TrimEnd("\"c, "/"c))
                    If Not String.Equals(normOut, normDev, StringComparison.OrdinalIgnoreCase) Then
                        Try
                            _outputWatcher = CreateFolderWatcher(outDir)
                        Catch ex As Exception
                            AppLogger.WriteError("Step3MonitorDialog", ex, "CreateOutputWatcher")
                            AppendScreenLog("[警告] 固定出力先フォルダの監視開始に失敗しました: " & ex.Message)
                        End Try
                    End If
                End If
            End If
        End Sub

        ''' <summary>
        ''' Relevant・Incoming・ファイルが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Function IsRelevantIncomingFile(fullPath As String) As Boolean
            If String.IsNullOrWhiteSpace(fullPath) Then Return False
            Dim ext As String = Path.GetExtension(fullPath)
            If String.IsNullOrWhiteSpace(ext) Then Return False
            If String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase) Then Return False
            If String.Equals(Path.GetFileName(fullPath), FolderInfoTipService.DesktopIniFileName, StringComparison.OrdinalIgnoreCase) Then Return False
            Return _cfg.IsImageExtension(ext)
        End Function

        ''' <summary>
        ''' 監視・ファイル・イベント/場所についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnWatcherFileEvent(sender As Object, e As FileSystemEventArgs)
            If Not _isMonitoring OrElse IsDisposed OrElse Disposing Then Return
            If Not IsRelevantIncomingFile(e.FullPath) Then Return
            NotifyIncomingFileFromWatcher()
        End Sub

        ''' <summary>
        ''' 監視・Renamed・イベント/場所についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnWatcherRenamedEvent(sender As Object, e As RenamedEventArgs)
            If Not _isMonitoring OrElse IsDisposed OrElse Disposing Then Return
            If Not IsRelevantIncomingFile(e.FullPath) Then Return
            NotifyIncomingFileFromWatcher()
        End Sub

        ''' <summary>
        ''' 監視・エラー・イベント/場所についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnWatcherErrorEvent(sender As Object, e As ErrorEventArgs)
            If Not _isMonitoring OrElse IsDisposed OrElse Disposing Then Return
            ' バッファ溢れ等の場合でも取りこぼしを防ぐためスイープを予約
            NotifyIncomingFileFromWatcher()
        End Sub

        ''' <summary>
        ''' Incoming・ファイル・監視について通知イベントを発行・配信する。
        ''' </summary>
        Private Sub NotifyIncomingFileFromWatcher()
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(AddressOf ScheduleDebouncedSweep))
                Catch
                End Try
                Return
            End If
            ScheduleDebouncedSweep()
        End Sub

        ''' <summary>
        ''' Debounced・Sweepについて遅延実行または定期実行を予約する。
        ''' </summary>
        Private Sub ScheduleDebouncedSweep()
            If Not _isMonitoring OrElse IsDisposed OrElse Disposing Then Return
            _hasExportActivitySinceMonitorStart = True
            _lastFileActivityUtc = DateTime.UtcNow
            _idleSinceUtc = Nothing
            If _soundDetectedUtc.HasValue Then
                _soundDetectedUtc = Nothing
            End If
            If _isSweeping Then
                _pendingResweep = True
                Return
            End If
            tmrDebounce.Stop()
            tmrDebounce.Start()
        End Sub

        ''' <summary>
        ''' イベント/場所・Monitoringについて処理・監視・タイマーを停止する。
        ''' </summary>
        Private Sub StopEventMonitoring(Optional writeLog As Boolean = True)
            _isMonitoring = False
            _pendingResweep = False
            tmrDebounce.Stop()
            tmrWatch.Stop()
            StopExportCompletionWatcher()
            DisposeAllWatchers()
            If Not IsDisposed AndAlso Not Disposing Then
                btnToggleMonitor.Text = "フォルダ監視を開始 (現在OFF)"
                btnToggleMonitor.BackColor = Color.FromArgb(26, 115, 232)
                UpdateMonitorStatusLabel()
                If writeLog Then
                    AppendScreenLog("フォルダ即時監視を停止しました。")
                    AppLogger.Write("Step3MonitorDialog", "フォルダ即時監視を停止しました。", "INFO")
                End If
            End If
        End Sub

        ''' <summary>
        ''' Move・出力先・Now（btnMoveOutputNow）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnMoveOutputNow_Click(sender As Object, e As EventArgs) Handles btnMoveOutputNow.Click
            Await MoveOutputOnlyAsync()
        End Sub

        ''' <summary>
        ''' Toggle・監視（btnToggleMonitor）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnToggleMonitor_Click(sender As Object, e As EventArgs) Handles btnToggleMonitor.Click
            If _isMonitoring Then
                CancelActiveRemoteWait(userInitiated:=False)
                StopEventMonitoring(writeLog:=True)
            Else
                If chkAutoMoveOutput.Checked AndAlso Not ValidateOutputFolderForUse("移動連動監視") Then
                    Return
                End If
                _isMonitoring = True
                RebuildFileWatchers()
                StartExportCompletionWatcher()
                btnToggleMonitor.Text = "フォルダ監視を停止 (現在ON)"
                btnToggleMonitor.BackColor = Color.FromArgb(185, 28, 28)
                UpdateMonitorStatusLabel()
                Dim modeText As String = If(chkAutoMoveOutput.Checked, "即時検知・移動+仕分け連動", "即時検知・仕分けのみ")
                AppendScreenLog("フォルダ即時監視を開始しました（モード: " & modeText & " / ファイル到着時に自動実行）。")
                AppLogger.Write("Step3MonitorDialog", "フォルダ即時監視を開始しました: Mode=" & modeText & " / Dev=" & _devDateFolder, "INFO")

                ' 監視開始時に既にフォルダ内に存在する未処理ファイルも初回1回スキャン
                Await SweepOnceAsync(isManual:=False)
            End If
        End Sub

        ''' <summary>
        ''' Run・Once（btnRunOnce）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnRunOnce_Click(sender As Object, e As EventArgs) Handles btnRunOnce.Click
            If chkAutoMoveOutput.Checked AndAlso Not ValidateOutputFolderForUse("移動+振分") Then
                Return
            End If
            Await SweepOnceAsync(isManual:=True)
        End Sub

        ''' <summary>
        ''' 連続発火抑制（デバウンス）（tmrDebounce）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Async Sub tmrDebounce_Tick(sender As Object, e As EventArgs) Handles tmrDebounce.Tick
            tmrDebounce.Stop()
            If Not _isMonitoring Then Return
            Await SweepOnceAsync(isManual:=False)
        End Sub

        ''' <summary>
        ''' Watch（tmrWatch）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Async Sub tmrWatch_Tick(sender As Object, e As EventArgs) Handles tmrWatch.Tick
            If Not _isMonitoring Then
                tmrWatch.Stop()
                Return
            End If
            Await SweepOnceAsync(isManual:=False)
        End Sub

        ''' <summary>
        ''' Clear・Hold・キャッシュ（btnClearHoldCache）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearHoldCache_Click(sender As Object, e As EventArgs) Handles btnClearHoldCache.Click
            _fileCache.Clear()
            AppendScreenLog("保留キャッシュをクリアしました。")
        End Sub

        ''' <summary>
        ''' Open・出力先（btnOpenOutput）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenOutput_Click(sender As Object, e As EventArgs) Handles btnOpenOutput.Click
            If Not ValidateOutputFolderForUse("固定現像出力先を開く") Then Return
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _cfg.DevelopOutputFolder & """") With {.UseShellExecute = True})
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ起動エラー", "固定現像出力先フォルダを開けませんでした。", ex, "Step3MonitorDialog.OpenOutput")
            End Try
        End Sub

        ''' <summary>
        ''' Open・現像後（btnOpenDev）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenDev_Click(sender As Object, e As EventArgs) Handles btnOpenDev.Click
            If String.IsNullOrWhiteSpace(_devDateFolder) OrElse Not Directory.Exists(_devDateFolder) Then
                MessageBox.Show(Me, "現像後フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _devDateFolder & """") With {.UseShellExecute = True})
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ起動エラー", "現像後フォルダを開けませんでした。", ex, "Step3MonitorDialog.OpenDev")
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            CancelActiveRemoteWait(userInitiated:=False)
            StopEventMonitoring(writeLog:=False)
            Close()
        End Sub

        ''' <summary>
        ''' Step3MonitorDialog 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub Step3MonitorDialog_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            CancelActiveRemoteWait(userInitiated:=False)
            StopEventMonitoring(writeLog:=False)
        End Sub

        ''' <summary>
        ''' Step3MonitorDialog 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub Step3MonitorDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            Try
                If _exportWatchTimer IsNot Nothing Then
                    _exportWatchTimer.Stop()
                    _exportWatchTimer.Dispose()
                End If
            Catch
            End Try
            Try
                If _luminarSampler IsNot Nothing Then
                    _luminarSampler.Dispose()
                End If
            Catch
            End Try
            DisposeRemoteSessionResources()
            _filterFontActive.Dispose()
            _filterFontNormal.Dispose()
        End Sub

#Region "Luminar エクスポート完了監視・電源制御・Discord リモート操作"

        ''' <summary>
        ''' Completion・コントロール・パネルについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeCompletionControlPanel()
            _luminarSampler = New LuminarActivitySampler(_cfg.LuminarNeoExePath)

            _pnlCompletion = New Panel() With {
                .Name = "pnlCompletion",
                .BackColor = Color.FromArgb(238, 242, 255),
                .BorderStyle = BorderStyle.FixedSingle,
                .Dock = DockStyle.Top,
                .Height = 66
            }

            Dim lblAction As New Label() With {
                .Text = "エクスポート完了時:",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(30, 41, 59),
                .Location = New Point(12, 11),
                .Size = New Size(118, 20)
            }

            Dim cdSec As Integer = Math.Max(10, Math.Min(300, _cfg.ExportPowerCountdownSeconds))
            _cmbAfterExportAction = New ComboBox() With {
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Location = New Point(132, 7),
                .Size = New Size(292, 24)
            }
            _cmbAfterExportAction.Items.Add("なし（監視継続）")
            _cmbAfterExportAction.Items.Add("監視を自動停止")
            _cmbAfterExportAction.Items.Add(String.Format("監視停止 ＋ PCスリープ（{0}秒カウント）", cdSec))
            _cmbAfterExportAction.Items.Add(String.Format("監視停止 ＋ PCシャットダウン（{0}秒カウント）", cdSec))
            _cmbAfterExportAction.Items.Add("Discordでボタン選択（Android操作）")
            ' 安全のため毎回起動時は必ず「なし（監視継続）」を既定とする
            _cmbAfterExportAction.SelectedIndex = CInt(PostExportActionMode.NoneContinue)
            AddHandler _cmbAfterExportAction.SelectedIndexChanged, AddressOf OnAfterExportActionChanged

            _chkSendDiscordOnComplete = New CheckBox() With {
                .AutoSize = True,
                .Location = New Point(434, 10),
                .Text = "完了時にDiscord通知",
                .Checked = IsDiscordReady(),
                .UseVisualStyleBackColor = True
            }
            AddHandler _chkSendDiscordOnComplete.CheckedChanged, AddressOf OnSendDiscordCheckedChanged

            _chkAbortOnUnsorted = New CheckBox() With {
                .AutoSize = True,
                .Location = New Point(584, 10),
                .Text = "未振分あり時は電源操作中止",
                .Checked = _cfg.ExportAbortPowerOnUnsorted,
                .UseVisualStyleBackColor = True
            }

            _btnCancelRemoteWait = New Button() With {
                .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
                .BackColor = Color.FromArgb(254, 226, 226),
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(153, 27, 27),
                .Location = New Point(888, 6),
                .Size = New Size(138, 26),
                .Text = "リモート待機を中止",
                .Visible = False,
                .UseVisualStyleBackColor = False
            }
            AddHandler _btnCancelRemoteWait.Click, Sub(s, e) CancelActiveRemoteWait(userInitiated:=True)

            _lblExportWatchStatus = New Label() With {
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .AutoEllipsis = True,
                .ForeColor = Color.FromArgb(51, 65, 85),
                .Location = New Point(14, 39),
                .Size = New Size(1012, 20),
                .Text = "Luminar 完了監視: 待機中（フォルダ監視をONにすると、Luminar の完了音・CPU/GPU/書込I/Oを自動監視します）"
            }

            _pnlCompletion.Controls.Add(lblAction)
            _pnlCompletion.Controls.Add(_cmbAfterExportAction)
            _pnlCompletion.Controls.Add(_chkSendDiscordOnComplete)
            _pnlCompletion.Controls.Add(_chkAbortOnUnsorted)
            _pnlCompletion.Controls.Add(_btnCancelRemoteWait)
            _pnlCompletion.Controls.Add(_lblExportWatchStatus)

            ' Dock=Top の表示順: pnlTop -> pnlOutputMove -> _pnlCompletion -> pnlListHeader -> lvHold(Fill)
            Me.Controls.Add(_pnlCompletion)
            Dim listHeaderIdx As Integer = Me.Controls.GetChildIndex(pnlListHeader)
            Me.Controls.SetChildIndex(_pnlCompletion, listHeaderIdx + 1)

            If Me.ClientSize.Height < 686 Then
                Me.ClientSize = New Size(Me.ClientSize.Width, 686)
            End If

            _exportWatchTimer = New System.Windows.Forms.Timer() With {
                .Interval = 1000
            }
            AddHandler _exportWatchTimer.Tick, AddressOf OnExportWatchTimerTick

            ' Luminar連携が無効な場合（配布モードまたは現像OFF）
            If _cfg IsNot Nothing AndAlso Not _cfg.IsLuminarEnabled Then
                _isInitializingUi = True
                If _cmbAfterExportAction IsNot Nothing Then
                    _cmbAfterExportAction.SelectedIndex = CInt(PostExportActionMode.NoneContinue)
                    _cmbAfterExportAction.Enabled = False
                End If
                If _chkSendDiscordOnComplete IsNot Nothing Then
                    _chkSendDiscordOnComplete.Checked = False
                    _chkSendDiscordOnComplete.Enabled = False
                End If
                If _chkAbortOnUnsorted IsNot Nothing Then
                    _chkAbortOnUnsorted.Enabled = False
                End If
                If _btnCancelRemoteWait IsNot Nothing Then
                    _btnCancelRemoteWait.Enabled = False
                End If
                If _cfg.IsDistributionMode AndAlso _pnlCompletion IsNot Nothing Then
                    ' 配布モード時は利用不可のLuminar完了監視パネルを非表示にする
                    _pnlCompletion.Visible = False
                Else
                    UpdateExportWatchStatusText("Luminar 完了監視: 無効です（汎用フォルダ監視・自動振分のみ利用可能）", Color.FromArgb(100, 116, 139))
                End If
                _isInitializingUi = False
            End If
        End Sub

        ''' <summary>
        ''' 選択中項目・Post・書き出し・アクションについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedPostExportAction() As PostExportActionMode
            If _cmbAfterExportAction Is Nothing OrElse _cmbAfterExportAction.SelectedIndex < 0 Then
                Return PostExportActionMode.NoneContinue
            End If
            Return CType(_cmbAfterExportAction.SelectedIndex, PostExportActionMode)
        End Function

        ''' <summary>
        ''' Discord・Readyが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Function IsDiscordReady() As Boolean
            If _cfg Is Nothing OrElse Not _cfg.DiscordEnabled Then Return False
            If String.IsNullOrWhiteSpace(_cfg.DiscordChannelId) Then Return False
            If String.IsNullOrWhiteSpace(_cfg.DiscordAllowedUserId) Then Return False
            Return DiscordRemoteService.HasBotToken(_cfg)
        End Function

        ''' <summary>
        ''' After・書き出し・アクション・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnAfterExportActionChanged(sender As Object, e As EventArgs)
            If _isInitializingUi Then Return
            Dim mode As PostExportActionMode = GetSelectedPostExportAction()
            If mode = PostExportActionMode.DiscordRemoteChoice Then
                If Not IsDiscordReady() Then
                    MessageBox.Show(Me,
                                    "「Discordでボタン選択」を使うには、設定画面の「Discord・完了監視」タブで以下を設定してください。" & Environment.NewLine &
                                    "・Discord 通知を有効化" & Environment.NewLine &
                                    "・Discord Bot トークンを暗号化保存" & Environment.NewLine &
                                    "・通知先チャンネル ID と 操作許可ユーザー ID を入力",
                                    "Discord 設定が未完了",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning)
                    _isInitializingUi = True
                    _cmbAfterExportAction.SelectedIndex = CInt(PostExportActionMode.NoneContinue)
                    _isInitializingUi = False
                    Return
                End If
                _isInitializingUi = True
                _chkSendDiscordOnComplete.Checked = True
                _isInitializingUi = False
            End If

            If _isMonitoring Then
                _completionHandledForCurrentRun = False
                UpdateExportWatchStatusText("Luminar 完了監視: 設定変更を反映しました（モード: " & _cmbAfterExportAction.Text & "）", Color.FromArgb(30, 64, 175))
            End If
        End Sub

        ''' <summary>
        ''' Send・Discord・Checked・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnSendDiscordCheckedChanged(sender As Object, e As EventArgs)
            If _isInitializingUi Then Return
            If _chkSendDiscordOnComplete.Checked AndAlso Not IsDiscordReady() Then
                MessageBox.Show(Me,
                                "Discord 通知を有効にするには、設定画面の「Discord・完了監視」タブで設定を完了してください。",
                                "Discord 設定が未完了",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
                _isInitializingUi = True
                _chkSendDiscordOnComplete.Checked = False
                _isInitializingUi = False
            End If
        End Sub

        ''' <summary>
        ''' 書き出し・Completion・監視について処理・監視・タイマーを開始する。
        ''' </summary>
        Private Sub StartExportCompletionWatcher()
            ' Luminar連携が有効な場合（現像ONかつ通常モード）のみ実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsLuminarEnabled Then
                If _exportWatchTimer IsNot Nothing Then _exportWatchTimer.Stop()
                UpdateExportWatchStatusText("Luminar 完了監視: 配布モードでは無効です（汎用フォルダ監視・自動振分のみ利用可能）", Color.FromArgb(100, 116, 139))
                Return
            End If
            _hasExportActivitySinceMonitorStart = False
            _lastFileActivityUtc = DateTime.MinValue
            _soundDetectedUtc = Nothing
            _idleSinceUtc = Nothing
            _completionHandledForCurrentRun = False
            _isHandlingCompletion = False
            If _luminarSampler IsNot Nothing Then _luminarSampler.Reset()
            If _exportWatchTimer IsNot Nothing Then _exportWatchTimer.Start()
            UpdateExportWatchStatusText("Luminar 完了監視: 稼働中（最初の書き出しファイル到着後に完了判定を開始します）", Color.FromArgb(15, 118, 110))
        End Sub

        ''' <summary>
        ''' 書き出し・Completion・監視について処理・監視・タイマーを停止する。
        ''' </summary>
        Private Sub StopExportCompletionWatcher()
            If _exportWatchTimer IsNot Nothing Then _exportWatchTimer.Stop()
            _hasExportActivitySinceMonitorStart = False
            _soundDetectedUtc = Nothing
            _idleSinceUtc = Nothing
            ' Luminar連携が有効な場合（現像ONかつ通常モード）のみ実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsLuminarEnabled Then Return
            If Not IsDisposed AndAlso Not Disposing AndAlso _lblExportWatchStatus IsNot Nothing AndAlso Not _btnCancelRemoteWait.Visible Then
                UpdateExportWatchStatusText("Luminar 完了監視: 停止中", Color.FromArgb(100, 116, 139))
            End If
        End Sub

        ''' <summary>
        ''' 書き出し・Watch・ステータス・文字列について状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateExportWatchStatusText(text As String, foreColor As Color)
            If IsDisposed OrElse Disposing OrElse _lblExportWatchStatus Is Nothing Then Return
            _lblExportWatchStatus.Text = text
            _lblExportWatchStatus.ForeColor = foreColor
        End Sub

        ''' <summary>
        ''' 書き出し・Watch・タイマー・Tickについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Async Sub OnExportWatchTimerTick(sender As Object, e As EventArgs)
            ' Luminar連携が有効な場合（現像ONかつ通常モード）のみ実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsLuminarEnabled Then Return
            If Not _isMonitoring OrElse _isSamplingLuminar OrElse _isHandlingCompletion OrElse IsDisposed OrElse Disposing Then
                Return
            End If

            _isSamplingLuminar = True
            Dim snap As LuminarActivitySnapshot = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                snap = Await Task.Run(Function() _luminarSampler.Sample())
            Catch
                snap = Nothing
            Finally
                _isSamplingLuminar = False
            End Try

            If Not _isMonitoring OrElse _isHandlingCompletion OrElse IsDisposed OrElse Disposing OrElse snap Is Nothing Then
                Return
            End If

            Dim mode As PostExportActionMode = GetSelectedPostExportAction()
            Dim needTrigger As Boolean = (mode <> PostExportActionMode.NoneContinue) OrElse _chkSendDiscordOnComplete.Checked

            Dim gpuLabel As String = If(snap.GpuAvailable, String.Format("{0:F1}%", snap.GpuPercent), "-")
            Dim procLabel As String = If(snap.IsRunning,
                                         String.Format("{0} 稼働中 (CPU {1:F1}% / GPU {2} / 書込 {3:F0}KB/s / ミキサー:{4})",
                                                       If(String.IsNullOrWhiteSpace(snap.ProcessNameSummary), "Luminar", snap.ProcessNameSummary),
                                                       snap.CpuPercent,
                                                       gpuLabel,
                                                       snap.WriteBytesPerSec / 1024.0,
                                                       If(snap.HasAudioSession, If(snap.IsAudioActive, "再生中!", "待機"), "未検出")),
                                         "Luminar 未起動")

            If Not needTrigger Then
                UpdateExportWatchStatusText("Luminar 状態: " & procLabel & "  | 完了時アクション: なし", Color.FromArgb(71, 85, 105))
                Return
            End If

            If _completionHandledForCurrentRun Then
                Return
            End If

            ' 開始ガード: 監視開始後に1件以上の書き出し／移動／振分が発生してから完了判定を有効化
            If Not _hasExportActivitySinceMonitorStart Then
                UpdateExportWatchStatusText("Luminar 完了監視: 書き出し開始待ち | " & procLabel, Color.FromArgb(71, 85, 105))
                Return
            End If

            Dim nowUtc As DateTime = DateTime.UtcNow
            Dim secSinceFile As Double = If(_lastFileActivityUtc = DateTime.MinValue, 0.0, (nowUtc - _lastFileActivityUtc).TotalSeconds)
            Dim hasActiveLock As Boolean = _isSweeping OrElse tmrWatch.Enabled

            ' 1) 主判定: Luminar 個別 WASAPI 音声セッションでの完了音検知
            If snap.IsAudioActive Then
                If Not _soundDetectedUtc.HasValue Then
                    _soundDetectedUtc = nowUtc
                    AppendScreenLog(String.Format("Luminar の完了音を検知しました（音量ミキサー個別セッション Peak={0:F3}）。最終書込の安定を待機します...", snap.AudioPeak))
                    AppLogger.Write("Step3MonitorDialog", String.Format("Luminar 完了音検知: Peak={0:F4}", snap.AudioPeak), "INFO")
                End If
            End If

            If _soundDetectedUtc.HasValue Then
                Dim settleTarget As Integer = Math.Max(3, Math.Min(60, _cfg.ExportSoundSettleSeconds))
                If hasActiveLock OrElse snap.WriteBytesPerSec >= 32768.0 OrElse (snap.GpuAvailable AndAlso snap.GpuPercent >= 20.0) OrElse secSinceFile < 2.0 Then
                    _soundDetectedUtc = nowUtc
                    UpdateExportWatchStatusText(String.Format("Luminar 完了音検知済 -> 最終処理・書込の完了待ち中 | {0}", procLabel), Color.FromArgb(180, 83, 9))
                    Return
                End If

                Dim settledSec As Double = (nowUtc - _soundDetectedUtc.Value).TotalSeconds
                Dim remainSettle As Integer = Math.Max(0, CInt(Math.Ceiling(settleTarget - settledSec)))
                UpdateExportWatchStatusText(String.Format("Luminar 完了音検知済 -> あと {0} 秒で完了確定 | {1}", remainSettle, procLabel), Color.FromArgb(15, 118, 110))

                If settledSec >= settleTarget Then
                    Await HandleExportCompletedAsync("Luminar 完了音検知（音量ミキサー）")
                End If
                Return
            End If

            ' 2) 補助判定（ミュート時フォールバック）: ファイル停止 ＋ Luminar CPU/GPU/書込アイドル継続
            Dim isIdleNow As Boolean = (Not hasActiveLock) AndAlso (secSinceFile >= 3.0) AndAlso (Not snap.IsRunning OrElse Not snap.IsBusy)
            If isIdleNow Then
                If Not _idleSinceUtc.HasValue Then
                    _idleSinceUtc = nowUtc
                End If
                Dim idleTarget As Integer = Math.Max(15, Math.Min(600, _cfg.ExportIdleFallbackSeconds))
                Dim idleSec As Double = (nowUtc - _idleSinceUtc.Value).TotalSeconds
                Dim remainIdle As Integer = Math.Max(0, CInt(Math.Ceiling(idleTarget - idleSec)))
                UpdateExportWatchStatusText(String.Format("Luminar アイドル監視中（無音時完了まで {0} 秒） | {1}", remainIdle, procLabel), Color.FromArgb(30, 64, 175))

                If idleSec >= idleTarget Then
                    Await HandleExportCompletedAsync(String.Format("アイドル完了判定（{0}秒無活動）", idleTarget))
                End If
            Else
                _idleSinceUtc = Nothing
                UpdateExportWatchStatusText("Luminar 書き出し実行中 | " & procLabel, Color.FromArgb(15, 118, 110))
            End If
        End Sub

        ''' <summary>
        ''' 書き出し・完了後段階について非同期でイベントまたは要求を処理する（エラー時はログ記録）。
        ''' </summary>
        Private Async Function HandleExportCompletedAsync(triggerReason As String) As Task
            If _isHandlingCompletion OrElse IsDisposed OrElse Disposing Then Return
            _isHandlingCompletion = True
            _completionHandledForCurrentRun = True

            Try
                AppendScreenLog(String.Format("エクスポート完了を検知しました（理由: {0}）。最終スイープを実行します...", triggerReason))
                AppLogger.Write("Step3MonitorDialog", "エクスポート完了検知: " & triggerReason, "INFO")

                ' 最終取りこぼし防止スイープ
                Await SweepOnceAsync(isManual:=False)
                If IsDisposed OrElse Disposing Then Return

                Dim mode As PostExportActionMode = GetSelectedPostExportAction()
                Dim sendDiscord As Boolean = _chkSendDiscordOnComplete.Checked AndAlso IsDiscordReady()
                Dim dateLabel As String = Path.GetFileName(_devDateFolder.TrimEnd("\"c, "/"c))
                If String.IsNullOrWhiteSpace(dateLabel) Then dateLabel = "(日付フォルダ)"

                Dim summaryLine As String = String.Format("対象: {0} / 移動: {1}件 / 振分済: {2}件 / 未振分・保留: {3}件 / 判定: {4}",
                                                          dateLabel, _totalMovedToDev, _totalMoved, _lastHoldCount, triggerReason)

                Select Case mode
                    Case PostExportActionMode.NoneContinue
                        UpdateExportWatchStatusText("エクスポート完了を検知しました（監視継続中）", Color.FromArgb(22, 163, 74))
                        If sendDiscord Then
                            Await SendOneWayDiscordNoticeAsync(
                                "✅ **Luminar エクスポート完了（監視継続中）**" & ControlChars.CrLf & summaryLine)
                        End If
                        ' 次の書き出しバッチにも反応できるようリセット
                        _hasExportActivitySinceMonitorStart = False
                        _soundDetectedUtc = Nothing
                        _idleSinceUtc = Nothing
                        _completionHandledForCurrentRun = False

                    Case PostExportActionMode.StopMonitorOnly
                        StopEventMonitoring(writeLog:=True)
                        UpdateExportWatchStatusText("エクスポート完了 -> フォルダ監視を自動停止しました。", Color.FromArgb(22, 163, 74))
                        AppendScreenLog("エクスポート完了に伴い、フォルダ監視を自動停止しました。")
                        If sendDiscord Then
                            Await SendOneWayDiscordNoticeAsync(
                                "✅ **Luminar エクスポート完了・監視を自動停止しました**" & ControlChars.CrLf & summaryLine)
                        End If

                    Case PostExportActionMode.StopAndSleep, PostExportActionMode.StopAndShutdown
                        Dim powerKind As ScheduledPowerActionKind = If(mode = PostExportActionMode.StopAndShutdown,
                                                                       ScheduledPowerActionKind.Shutdown,
                                                                       ScheduledPowerActionKind.Sleep)
                        Dim powerName As String = If(powerKind = ScheduledPowerActionKind.Shutdown, "シャットダウン", "スリープ")
                        StopEventMonitoring(writeLog:=True)

                        If _chkAbortOnUnsorted.Checked AndAlso _lastHoldCount > 0 Then
                            Dim abortMsg As String = String.Format("未振分・保留ファイルが {0} 件残っているため、安全のため PC {1} を中止しました。", _lastHoldCount, powerName)
                            AppendScreenLog("[安全ガード] " & abortMsg)
                            AppLogger.WriteWarn("Step3MonitorDialog", abortMsg)
                            UpdateExportWatchStatusText("[安全ガード] " & abortMsg, Color.FromArgb(185, 28, 28))
                            If sendDiscord Then
                                Await SendOneWayDiscordNoticeAsync(
                                    String.Format("⚠️ **Luminar 完了（{0}自動中止）**{1}{2}{1}{3}", powerName, ControlChars.CrLf, summaryLine, abortMsg))
                            End If
                            Return
                        End If

                        Await RunCountdownAndExecutePowerAsync(powerKind, summaryLine, enableDiscordAbort:=sendDiscord)

                    Case PostExportActionMode.DiscordRemoteChoice
                        Await RunDiscordRemoteChoiceFlowAsync(summaryLine)
                End Select
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "HandleExportCompletedAsync")
                AppendScreenLog("[エラー] 完了後処理で例外が発生しました: " & ex.Message)
            Finally
                _isHandlingCompletion = False
            End Try
        End Function

        ''' <summary>
        ''' One・Way・Discord・お知らせについて非同期でメッセージまたは通知を送信する。
        ''' </summary>
        Private Async Function SendOneWayDiscordNoticeAsync(messageText As String) As Task
            Try
                Dim token As String = DiscordRemoteService.LoadBotToken(_cfg)
                If String.IsNullOrWhiteSpace(token) OrElse String.IsNullOrWhiteSpace(_cfg.DiscordChannelId) Then Return
                Dim res As DiscordMessageSendResult = Await DiscordRemoteService.SendMessageWithButtonsAsync(
                    token, _cfg.DiscordChannelId, messageText, "", Nothing)
                If res.Success Then
                    AppendScreenLog("Discord へ完了通知を送信しました。")
                Else
                    AppendScreenLog("[警告] Discord 通知送信に失敗しました: " & res.ErrorMessage)
                End If
            Catch ex As Exception
                AppendScreenLog("[警告] Discord 通知送信例外: " & ex.Message)
            End Try
        End Function

        ''' <summary>
        ''' Discord・リモート・Choice・Flowについて非同期で処理を実行する。
        ''' </summary>
        Private Async Function RunDiscordRemoteChoiceFlowAsync(summaryLine As String) As Task
            If Not IsDiscordReady() Then
                AppendScreenLog("[警告] Discord 設定が未完了のためリモート操作を開始できません。")
                StopEventMonitoring(writeLog:=True)
                Return
            End If

            Dim token As String = DiscordRemoteService.LoadBotToken(_cfg)
            Dim channelId As String = _cfg.DiscordChannelId.Trim()
            Dim allowedUserId As String = _cfg.DiscordAllowedUserId.Trim()
            Dim timeoutMin As Integer = Math.Max(5, Math.Min(180, _cfg.DiscordRemoteTimeoutMinutes))

            CancelActiveRemoteWait(userInitiated:=False)
            _remoteCts = New CancellationTokenSource()
            Dim ct As CancellationToken = _remoteCts.Token
            _activeRemoteSession = New DiscordRemoteSession(token, allowedUserId)

            _btnCancelRemoteWait.Visible = True
            UpdateExportWatchStatusText("Discord Gateway へ接続し、Android へ操作ボタンを送信中...", Color.FromArgb(37, 99, 235))

            Try
                Dim ready As Boolean = Await _activeRemoteSession.StartAndWaitReadyAsync(15000, ct)
                If Not ready Then
                    AppendScreenLog("[警告] Discord Gateway 接続に失敗しました。監視を停止します。")
                    UpdateExportWatchStatusText("Discord 接続失敗（監視停止）", Color.FromArgb(185, 28, 28))
                    StopEventMonitoring(writeLog:=True)
                    Return
                End If

                Dim nonce As String = DiscordRemoteService.GenerateSessionNonce()
                Dim expiresUtc As DateTime = DateTime.UtcNow.AddMinutes(timeoutMin)
                Dim waitTask As Task(Of DiscordInteractionResult) = _activeRemoteSession.ExpectAction(nonce, expiresUtc)

                Dim buttons As New List(Of DiscordButtonSpec) From {
                    New DiscordButtonSpec("shutdown", "⏻ シャットダウン", DiscordButtonStyle.Danger),
                    New DiscordButtonSpec("sleep", "💤 スリープ", DiscordButtonStyle.Primary),
                    New DiscordButtonSpec("stop_only", "⏹ 監視停止のみ", DiscordButtonStyle.Success),
                    New DiscordButtonSpec("keep_running", "👀 何もしない（監視継続）", DiscordButtonStyle.Secondary)
                }

                Dim promptText As String =
                    "📸 **Luminar エクスポート完了**" & ControlChars.CrLf &
                    summaryLine & ControlChars.CrLf &
                    String.Format("Android から実行する操作をタップしてください（有効期限: {0}分）。", timeoutMin)

                Dim sendRes As DiscordMessageSendResult = Await DiscordRemoteService.SendMessageWithButtonsAsync(
                    token, channelId, promptText, nonce, buttons, ct)
                If Not sendRes.Success Then
                    AppendScreenLog("[警告] Discord ボタン送信に失敗しました: " & sendRes.ErrorMessage)
                    UpdateExportWatchStatusText("Discord 送信失敗: " & sendRes.ErrorMessage, Color.FromArgb(185, 28, 28))
                    StopEventMonitoring(writeLog:=True)
                    Return
                End If

                _remotePendingMessageId = sendRes.MessageId
                AppendScreenLog(String.Format("Discord へ操作ボタンを送信しました。Android からの指示を待機中（最大 {0} 分）...", timeoutMin))
                UpdateExportWatchStatusText(String.Format("Discord リモート待機中（有効期限 {0:HH:mm} まで）: Android からのボタン指示を待っています...", expiresUtc.ToLocalTime()), Color.FromArgb(15, 118, 110))

                Dim timeoutTask As Task = Task.Delay(TimeSpan.FromMinutes(timeoutMin), ct)
                Dim finished As Task = Await Task.WhenAny(waitTask, timeoutTask)

                If finished Is waitTask AndAlso waitTask.Status = TaskStatus.RanToCompletion Then
                    Dim interaction As DiscordInteractionResult = Await waitTask
                    _remotePendingMessageId = ""
                    AppendScreenLog(String.Format("Discord 指示を受信しました: {0}（操作者: {1}）", interaction.ActionId, interaction.Username))

                    Select Case interaction.ActionId
                        Case "shutdown", "sleep"
                            Dim powerKind As ScheduledPowerActionKind = If(interaction.ActionId = "shutdown",
                                                                           ScheduledPowerActionKind.Shutdown,
                                                                           ScheduledPowerActionKind.Sleep)
                            Dim powerName As String = If(powerKind = ScheduledPowerActionKind.Shutdown, "シャットダウン", "スリープ")
                            StopEventMonitoring(writeLog:=True)

                            If _chkAbortOnUnsorted.Checked AndAlso _lastHoldCount > 0 Then
                                Dim abortMsg As String = String.Format("未振分・保留が {0} 件残っているため、安全のため PC {1} を中止しました。", _lastHoldCount, powerName)
                                AppendScreenLog("[安全ガード] " & abortMsg)
                                Await DiscordRemoteService.RespondUpdateMessageAsync(
                                    interaction.InteractionId,
                                    interaction.InteractionToken,
                                    String.Format("⚠️ **PC{0}を自動中止しました**{1}{2}{1}{3}", powerName, ControlChars.CrLf, summaryLine, abortMsg))
                                UpdateExportWatchStatusText("[安全ガード] " & abortMsg, Color.FromArgb(185, 28, 28))
                                Return
                            End If

                            Await RunCountdownAndExecutePowerAsync(
                                powerKind,
                                summaryLine & Environment.NewLine & String.Format("指示元: Discord ({0})", interaction.Username),
                                enableDiscordAbort:=True,
                                existingSession:=_activeRemoteSession,
                                triggerInteraction:=interaction)

                        Case "stop_only"
                            StopEventMonitoring(writeLog:=True)
                            Await DiscordRemoteService.RespondUpdateMessageAsync(
                                interaction.InteractionId,
                                interaction.InteractionToken,
                                "⏹ **Step 5 の監視を停止しました**（PC 電源はそのまま維持）" & ControlChars.CrLf & summaryLine)
                            UpdateExportWatchStatusText("Discord 指示によりフォルダ監視を停止しました。", Color.FromArgb(22, 163, 74))

                        Case Else ' keep_running
                            Await DiscordRemoteService.RespondUpdateMessageAsync(
                                interaction.InteractionId,
                                interaction.InteractionToken,
                                "👀 **監視を継続します**" & ControlChars.CrLf & summaryLine)
                            _hasExportActivitySinceMonitorStart = False
                            _soundDetectedUtc = Nothing
                            _idleSinceUtc = Nothing
                            _completionHandledForCurrentRun = False
                            UpdateExportWatchStatusText("Discord 指示により監視を継続中（次の書き出し待機）", Color.FromArgb(15, 118, 110))
                    End Select
                ElseIf ct.IsCancellationRequested Then
                    If Not String.IsNullOrWhiteSpace(_remotePendingMessageId) Then
                        Dim msgIdToClear As String = _remotePendingMessageId
                        _remotePendingMessageId = ""
                        Await DiscordRemoteService.UpdateMessageAsync(
                            token, channelId, msgIdToClear,
                            "🛑 **PC 側からリモート待機が中止されました**" & ControlChars.CrLf & summaryLine)
                    End If
                Else
                    ' タイムアウト
                    _activeRemoteSession.ClearExpectedAction()
                    Dim msgIdToClear As String = _remotePendingMessageId
                    _remotePendingMessageId = ""
                    If Not String.IsNullOrWhiteSpace(msgIdToClear) Then
                        Await DiscordRemoteService.UpdateMessageAsync(
                            token, channelId, msgIdToClear,
                            String.Format("⏱ **タイムアウト（{0}分経過）**{1}操作がなかったため安全のため監視のみ停止しました。{1}{2}", timeoutMin, ControlChars.CrLf, summaryLine))
                    End If
                    AppendScreenLog(String.Format("Discord リモート待機が {0} 分でタイムアウトしたため、監視のみ停止しました。", timeoutMin))
                    StopEventMonitoring(writeLog:=True)
                    UpdateExportWatchStatusText("Discord リモート待機タイムアウト（監視停止）", Color.FromArgb(180, 83, 9))
                End If
            Catch ex As OperationCanceledException
                ' 中止時は正常終了扱い
            Catch ex As Exception
                AppLogger.WriteError("Step3MonitorDialog", ex, "RunDiscordRemoteChoiceFlowAsync")
                AppendScreenLog("[警告] Discord リモート処理で例外が発生しました: " & ex.Message)
            Finally
                If Not IsDisposed AndAlso Not Disposing AndAlso _btnCancelRemoteWait IsNot Nothing Then
                    _btnCancelRemoteWait.Visible = False
                End If
                DisposeRemoteSessionResources()
            End Try
        End Function

        ''' <summary>
        ''' カウントダウン・Execute・電源操作について非同期で処理を実行する。
        ''' </summary>
        Private Async Function RunCountdownAndExecutePowerAsync(powerKind As ScheduledPowerActionKind,
                                                                 summaryText As String,
                                                                 enableDiscordAbort As Boolean,
                                                                 Optional existingSession As DiscordRemoteSession = Nothing,
                                                                 Optional triggerInteraction As DiscordInteractionResult = Nothing) As Task
            Dim isShutdown As Boolean = (powerKind = ScheduledPowerActionKind.Shutdown)
            Dim powerName As String = If(isShutdown, "シャットダウン", "スリープ")
            Dim cdSec As Integer = Math.Max(10, Math.Min(300, _cfg.ExportPowerCountdownSeconds))

            Dim token As String = If(enableDiscordAbort, DiscordRemoteService.LoadBotToken(_cfg), "")
            Dim channelId As String = If(enableDiscordAbort, _cfg.DiscordChannelId.Trim(), "")
            Dim allowedUserId As String = If(enableDiscordAbort, _cfg.DiscordAllowedUserId.Trim(), "")
            Dim canUseDiscordAbort As Boolean = enableDiscordAbort AndAlso Not String.IsNullOrWhiteSpace(token) AndAlso
                                                Not String.IsNullOrWhiteSpace(channelId) AndAlso Not String.IsNullOrWhiteSpace(allowedUserId)

            Dim ownedSession As DiscordRemoteSession = Nothing
            Dim session As DiscordRemoteSession = existingSession
            Dim abortMessageId As String = ""
            Dim abortInteraction As DiscordInteractionResult = Nothing
            Dim abortWaitTask As Task(Of DiscordInteractionResult) = Nothing

            Using dlg As New PowerActionCountdownDialog(powerKind, cdSec, summaryText, remoteAbortEnabled:=canUseDiscordAbort)
                Try
                    If canUseDiscordAbort Then
                        If session Is Nothing Then
                            ownedSession = New DiscordRemoteSession(token, allowedUserId)
                            Dim ready As Boolean = Await ownedSession.StartAndWaitReadyAsync(10000)
                            If ready Then
                                session = ownedSession
                            End If
                        End If

                        If session IsNot Nothing Then
                            Dim abortNonce As String = DiscordRemoteService.GenerateSessionNonce()
                            abortWaitTask = session.ExpectAction(abortNonce, DateTime.UtcNow.AddSeconds(cdSec + 15))

                            Dim abortButtons As New List(Of DiscordButtonSpec) From {
                                New DiscordButtonSpec("abort_power", "🛑 実行を中止する", DiscordButtonStyle.Danger)
                            }
                            Dim cdMessage As String =
                                String.Format("⏳ **まもなく PC を{0}します（{1}秒カウントダウン中）**{2}{3}{2}中止する場合は下のボタンをタップしてください。",
                                              powerName, cdSec, ControlChars.CrLf, summaryText)

                            If triggerInteraction IsNot Nothing Then
                                Await DiscordRemoteService.RespondUpdateMessageAsync(
                                    triggerInteraction.InteractionId,
                                    triggerInteraction.InteractionToken,
                                    cdMessage,
                                    abortNonce,
                                    abortButtons)
                                abortMessageId = triggerInteraction.MessageId
                            Else
                                Dim sendRes As DiscordMessageSendResult = Await DiscordRemoteService.SendMessageWithButtonsAsync(
                                    token, channelId, cdMessage, abortNonce, abortButtons)
                                If sendRes.Success Then abortMessageId = sendRes.MessageId
                            End If

                            ' バックグラウンドで Discord 中止ボタン押下を監視し、押されたら即座にカウントダウンを中止
                            Dim capturedDlg As PowerActionCountdownDialog = dlg
                            Dim capturedWait As Task(Of DiscordInteractionResult) = abortWaitTask
                            Dim monitorAbortTask As Task = Task.Run(Async Function()
                                                                        Try
                                                                            Dim res As DiscordInteractionResult = Await capturedWait.ConfigureAwait(False)
                                                                            If res IsNot Nothing AndAlso String.Equals(res.ActionId, "abort_power", StringComparison.Ordinal) Then
                                                                                abortInteraction = res
                                                                                capturedDlg.CancelFromRemote(String.Format("Android Discord ({0}) から中止指示を受信しました。", res.Username))
                                                                            End If
                                                                        Catch
                                                                        End Try
                                                                    End Function)
                        End If
                    End If

                    UpdateExportWatchStatusText(String.Format("PC {0} カウントダウン表示中（{1}秒）...", powerName, cdSec), Color.FromArgb(185, 28, 28))
                    Dim dr As DialogResult = dlg.ShowDialog(Me)

                    If session IsNot Nothing Then
                        session.ClearExpectedAction()
                    End If

                    If dr = DialogResult.OK Then
                        AppendScreenLog(String.Format("カウントダウン完了 -> Luminar を安全終了して PC を{0}します。", powerName))
                        UpdateExportWatchStatusText(String.Format("PC を{0}しています...", powerName), Color.FromArgb(185, 28, 28))

                        If canUseDiscordAbort AndAlso Not String.IsNullOrWhiteSpace(abortMessageId) Then
                            Dim execIcon As String = If(isShutdown, "⏻", "💤")
                            Await DiscordRemoteService.UpdateMessageAsync(
                                token, channelId, abortMessageId,
                                String.Format("{0} **PC の{1}を実行しています...**{2}{3}", execIcon, powerName, ControlChars.CrLf, summaryText))
                            Await Task.Delay(400)
                        End If

                        ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                        Dim ok As Boolean = Await Task.Run(Function()
                                                               If isShutdown Then
                                                                   Return SystemPowerService.ExecuteShutdown(_cfg.LuminarNeoExePath)
                                                               Else
                                                                   Return SystemPowerService.ExecuteSleep(_cfg.LuminarNeoExePath)
                                                               End If
                                                           End Function)
                        If Not ok Then
                            AppendScreenLog(String.Format("[警告] PC の{0}実行に失敗しました。", powerName))
                            UpdateExportWatchStatusText(String.Format("PC の{0}実行に失敗しました。", powerName), Color.FromArgb(185, 28, 28))
                        End If
                    Else
                        Dim reason As String = If(String.IsNullOrWhiteSpace(dlg.CancelReason), "キャンセルされました。", dlg.CancelReason)
                        AppendScreenLog(String.Format("PC {0} を中止しました（{1}）", powerName, reason))
                        UpdateExportWatchStatusText(String.Format("PC {0} を中止しました（{1}）", powerName, reason), Color.FromArgb(180, 83, 9))

                        If canUseDiscordAbort Then
                            Dim cancelMsg As String = String.Format("🛑 **PC の{0}を中止しました**{1}理由: {2}", powerName, ControlChars.CrLf, reason)
                            If abortInteraction IsNot Nothing Then
                                Await DiscordRemoteService.RespondUpdateMessageAsync(
                                    abortInteraction.InteractionId,
                                    abortInteraction.InteractionToken,
                                    cancelMsg)
                            ElseIf Not String.IsNullOrWhiteSpace(abortMessageId) Then
                                Await DiscordRemoteService.UpdateMessageAsync(token, channelId, abortMessageId, cancelMsg)
                            End If
                        End If
                    End If
                Finally
                    If ownedSession IsNot Nothing Then
                        ownedSession.Dispose()
                    End If
                End Try
            End Using
        End Function

        ''' <summary>
        ''' アクティブ・リモート・Waitについて実行中の処理にキャンセルを要求する。
        ''' </summary>
        Private Sub CancelActiveRemoteWait(userInitiated As Boolean)
            Try
                If _remoteCts IsNot Nothing AndAlso Not _remoteCts.IsCancellationRequested Then
                    _remoteCts.Cancel()
                End If
            Catch
            End Try
            If userInitiated Then
                AppendScreenLog("Discord リモート操作の待機を PC 側から中止しました。")
                UpdateExportWatchStatusText("Discord リモート待機を中止しました。", Color.FromArgb(180, 83, 9))
            End If
        End Sub

        ''' <summary>
        ''' リモート・セッション・Resourcesについて使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeRemoteSessionResources()
            Try
                If _activeRemoteSession IsNot Nothing Then
                    _activeRemoteSession.Dispose()
                    _activeRemoteSession = Nothing
                End If
            Catch
            End Try
            Try
                If _remoteCts IsNot Nothing Then
                    _remoteCts.Dispose()
                    _remoteCts = Nothing
                End If
            Catch
            End Try
            _remotePendingMessageId = ""
        End Sub

#End Region

    End Class

End Namespace
