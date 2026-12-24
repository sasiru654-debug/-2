Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ArchiveMoveProgressDialog.vb
'   大量フォルダの段階移動・アーカイブ移動・同期処理中にリアルタイム進捗バー・経過ログ・キャンセル制御を表示する進捗ダイアログ。
' ============================================================================

Imports System
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 大量フォルダの段階移動・アーカイブ移動・同期処理中にリアルタイム進捗バー・経過ログ・キャンセル制御を表示する進捗ダイアログ。
    ''' </summary>
    Public Class ArchiveMoveProgressDialog

        Private ReadOnly _titleText As String
        Private ReadOnly _subtitleText As String
        Private ReadOnly _workFunc As Func(Of Action(Of String), Action(Of ArchiveMoveProgressInfo), Func(Of Boolean), Integer)
        Private ReadOnly _externalLogCallback As Action(Of String)
        Private ReadOnly _onProgressForwarded As Action(Of ArchiveMoveProgressInfo)
        Private ReadOnly _onCompleted As Action(Of ArchiveMoveProgressDialog)
        Private ReadOnly _progressLock As New Object()
        Private ReadOnly _stopwatch As New Stopwatch()

        Private _latestProgress As ArchiveMoveProgressInfo = Nothing
        Private _cancelRequested As Integer = 0
        Private _isRunning As Boolean = False
        Private _transferStarted As Boolean = False
        Private _completedNotified As Boolean = False

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public ReadOnly Property IsRunning As Boolean
            Get
                Return _isRunning
            End Get
        End Property

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property MovedCount As Integer = 0

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property WasCancelled As Boolean = False

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property LastError As Exception = Nothing

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property LastProgress As ArchiveMoveProgressInfo = Nothing

        ''' <summary>
        ''' ArchiveMoveProgressDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _titleText = "アーカイブ移動を実行中..."
            _subtitleText = ""
            _workFunc = Nothing
            _externalLogCallback = Nothing
            _onProgressForwarded = Nothing
            _onCompleted = Nothing
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' ArchiveMoveProgressDialog のインスタンスを初期化する（引数: titleText、subtitleText、workFunc）。
        ''' </summary>
        Public Sub New(titleText As String,
                       subtitleText As String,
                       workFunc As Func(Of Action(Of String), Action(Of ArchiveMoveProgressInfo), Func(Of Boolean), Integer),
                       Optional externalLogCallback As Action(Of String) = Nothing,
                       Optional onProgressForwarded As Action(Of ArchiveMoveProgressInfo) = Nothing,
                       Optional onCompleted As Action(Of ArchiveMoveProgressDialog) = Nothing)
            _titleText = If(String.IsNullOrWhiteSpace(titleText), "アーカイブ移動を実行中...", titleText)
            _subtitleText = If(subtitleText, "")
            _workFunc = workFunc
            _externalLogCallback = externalLogCallback
            _onProgressForwarded = onProgressForwarded
            _onCompleted = onCompleted
            InitializeComponent()
            Me.Text = _titleText
            lblHeaderTitle.Text = _titleText
            lblHeaderSub.Text = _subtitleText
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Cancel・Requestedが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Function IsCancelRequested() As Boolean
            Return Interlocked.CompareExchange(_cancelRequested, 0, 0) <> 0
        End Function

        ''' <summary>
        ''' 進捗・更新についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnProgressUpdate(info As ArchiveMoveProgressInfo)
            If info Is Nothing Then Return
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _progressLock
                _latestProgress = info
                If Not _transferStarted AndAlso
                   (String.Equals(info.Phase, "移動開始", StringComparison.Ordinal) OrElse
                    String.Equals(info.Phase, "整理開始", StringComparison.Ordinal) OrElse
                    String.Equals(info.Phase, "移動中", StringComparison.Ordinal)) Then
                    _transferStarted = True
                    _stopwatch.Restart()
                End If
            End SyncLock
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLog(line As String)
            If String.IsNullOrWhiteSpace(line) Then Return
            If _externalLogCallback IsNot Nothing Then
                Try
                    _externalLogCallback(line)
                Catch
                End Try
            End If
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(Of String)(AddressOf AppendLogToTextBox), line)
                Catch
                End Try
                Return
            End If
            AppendLogToTextBox(line)
        End Sub

        ''' <summary>
        ''' ログ・文字列・Boxについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLogToTextBox(line As String)
            If IsDisposed OrElse Disposing Then Return
            txtLog.AppendText(String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, line, ControlChars.CrLf))
        End Sub

        ''' <summary>
        ''' 完了後段階・Onceについて通知イベントを発行・配信する。
        ''' </summary>
        Private Sub NotifyCompletedOnce()
            If _completedNotified Then Return
            _completedNotified = True
            If _onCompleted IsNot Nothing Then
                Try
                    _onCompleted(Me)
                Catch
                End Try
            End If
        End Sub

        ''' <summary>
        ''' ArchiveMoveProgressDialog 画面の初回表示完了時に後続の初期処理を実行する。
        ''' </summary>
        Private Async Sub ArchiveMoveProgressDialog_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
            If _workFunc Is Nothing Then Return
            _isRunning = True
            tmrRefresh.Start()
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                MovedCount = Await Task.Run(Function() _workFunc(AddressOf AppendLog, AddressOf OnProgressUpdate, AddressOf IsCancelRequested))
                RenderLatestProgress()
                _isRunning = False
                tmrRefresh.Stop()
                NotifyCompletedOnce()
                If Me.Modal Then
                    DialogResult = DialogResult.OK
                End If
                Close()
            Catch ex As OperationCanceledException
                WasCancelled = True
                _isRunning = False
                tmrRefresh.Stop()
                RenderLatestProgress()
                Me.Text = "[中止] " & _titleText
                lblPhaseBadge.Text = "中止"
                lblPhaseBadge.BackColor = Color.FromArgb(254, 243, 199)
                lblPhaseBadge.ForeColor = Color.FromArgb(146, 64, 14)
                lblHeaderTitle.Text = "アーカイブ移動を中止しました"
                lblRemainingFiles.Text = "移動を中止しました（コピー途中だった移動元フォルダは削除せず保持されています）"
                progressBar.Style = ProgressBarStyle.Blocks
                AppendLog("[中止] ユーザー要求によりアーカイブ移動を安全に中断しました。")
                SwitchButtonToClose()
                NotifyCompletedOnce()
            Catch ex As Exception
                LastError = ex
                _isRunning = False
                tmrRefresh.Stop()
                RenderLatestProgress()
                Me.Text = "[エラー] " & _titleText
                lblPhaseBadge.Text = "エラー"
                lblPhaseBadge.BackColor = Color.FromArgb(254, 226, 226)
                lblPhaseBadge.ForeColor = Color.FromArgb(185, 28, 28)
                lblHeaderTitle.Text = "アーカイブ移動中にエラーが発生しました"
                lblRemainingFiles.Text = "エラー: " & ex.Message
                progressBar.Style = ProgressBarStyle.Blocks
                AppendLog("[エラー] " & ex.Message)
                SwitchButtonToClose()
                NotifyCompletedOnce()
            End Try
        End Sub

        ''' <summary>
        ''' Refresh（tmrRefresh）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Sub tmrRefresh_Tick(sender As Object, e As EventArgs) Handles tmrRefresh.Tick
            RenderLatestProgress()
        End Sub

        ''' <summary>
        ''' Latest・進捗について画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderLatestProgress()
            If IsDisposed OrElse Disposing Then Return
            Dim snap As ArchiveMoveProgressInfo = Nothing
            Dim elapsedSec As Double = 0.0
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _progressLock
                snap = _latestProgress
                If _transferStarted Then
                    elapsedSec = _stopwatch.Elapsed.TotalSeconds
                End If
            End SyncLock
            If snap Is Nothing Then Return
            LastProgress = snap

            ' フェーズ表示
            lblPhaseBadge.Text = If(String.IsNullOrWhiteSpace(snap.Phase), "処理中", snap.Phase)
            If String.Equals(snap.Phase, "事前スキャン中", StringComparison.Ordinal) Then
                lblPhaseBadge.BackColor = Color.FromArgb(224, 242, 254)
                lblPhaseBadge.ForeColor = Color.FromArgb(3, 105, 161)
            ElseIf String.Equals(snap.Phase, "DB・台帳を更新中", StringComparison.Ordinal) Then
                lblPhaseBadge.BackColor = Color.FromArgb(237, 233, 254)
                lblPhaseBadge.ForeColor = Color.FromArgb(109, 40, 217)
            ElseIf String.Equals(snap.Phase, "完了", StringComparison.Ordinal) Then
                lblPhaseBadge.BackColor = Color.FromArgb(209, 250, 229)
                lblPhaseBadge.ForeColor = Color.FromArgb(6, 95, 70)
            Else
                lblPhaseBadge.BackColor = Color.FromArgb(204, 251, 241)
                lblPhaseBadge.ForeColor = Color.FromArgb(15, 118, 110)
            End If

            ' 日付進捗
            If snap.TotalDates > 0 Then
                Dim curIdx As Integer = Math.Max(1, Math.Min(snap.TotalDates, snap.DateIndex))
                Dim dateLabel As String = If(String.IsNullOrWhiteSpace(snap.CurrentDateKey), "", "（" & snap.CurrentDateKey & "）")
                lblDateCounter.Text = String.Format("対象: {0} / {1} 件{2}", curIdx, snap.TotalDates, dateLabel)
            Else
                lblDateCounter.Text = If(String.IsNullOrWhiteSpace(snap.StatusDetail), "処理中...", snap.StatusDetail)
            End If

            ' プログレスバー & パーセント
            If String.Equals(snap.Phase, "事前スキャン中", StringComparison.Ordinal) Then
                If progressBar.Style <> ProgressBarStyle.Marquee Then
                    progressBar.Style = ProgressBarStyle.Marquee
                End If
                Me.Text = "[集計中] " & _titleText
                lblPercent.Text = "..."
                lblRemainingFiles.Text = String.Format("移動対象を集計中... 現在 {0:#,0} ファイル ({1})",
                                                       snap.TotalFiles,
                                                       MasterStageService.FormatByteSize(snap.TotalBytes))
                lblBytesAndEta.Text = If(String.IsNullOrWhiteSpace(snap.StatusDetail), "フォルダ構成をスキャンしています...", snap.StatusDetail)
            Else
                If progressBar.Style <> ProgressBarStyle.Blocks Then
                    progressBar.Style = ProgressBarStyle.Blocks
                End If
                Dim pct As Double = snap.Percent
                Dim barVal As Integer = Math.Max(0, Math.Min(1000, CInt(Math.Round(pct * 10.0))))
                progressBar.Value = barVal
                lblPercent.Text = String.Format("{0:0.0}%", pct)
                Me.Text = String.Format("[{0:0}%] 残り {1:#,0}ファイル - {2}", pct, snap.RemainingFiles, _titleText)

                ' 残りファイル数と完了数
                lblRemainingFiles.Text = String.Format("残り {0:#,0} ファイル（完了 {1:#,0} / 全 {2:#,0} ファイル）",
                                                       snap.RemainingFiles,
                                                       snap.CompletedFiles,
                                                       snap.TotalFiles)

                ' 容量・転送速度・残り時間目安
                Dim speedAndEta As String = ""
                If elapsedSec >= 0.6 AndAlso snap.CompletedBytes > 0L AndAlso snap.RemainingBytes > 0L Then
                    Dim bytesPerSec As Double = CDbl(snap.CompletedBytes) / elapsedSec
                    If bytesPerSec > 1024.0 Then
                        Dim mbPerSec As Double = bytesPerSec / (1024.0 * 1024.0)
                        Dim etaSec As Double = CDbl(snap.RemainingBytes) / bytesPerSec
                        speedAndEta = String.Format("  |  速度: {0:0.0} MB/s  |  残り目安: {1}", mbPerSec, FormatEta(etaSec))
                    End If
                End If
                lblBytesAndEta.Text = String.Format("容量: {0} / {1}（残り {2}）{3}",
                                                    MasterStageService.FormatByteSize(snap.CompletedBytes),
                                                    MasterStageService.FormatByteSize(snap.TotalBytes),
                                                    MasterStageService.FormatByteSize(snap.RemainingBytes),
                                                    speedAndEta)
            End If

            ' 現在移動中の詳細項目
            lblTransferMode.Text = If(String.IsNullOrWhiteSpace(snap.TransferMode), "-", snap.TransferMode)
            If Not String.IsNullOrWhiteSpace(snap.CurrentRootLabel) AndAlso Not String.IsNullOrWhiteSpace(snap.CurrentDateKey) Then
                lblCurrentRoot.Text = String.Format("[{0}] {1}", snap.CurrentRootLabel, snap.CurrentDateKey)
            ElseIf Not String.IsNullOrWhiteSpace(snap.CurrentRootLabel) Then
                lblCurrentRoot.Text = snap.CurrentRootLabel
            Else
                lblCurrentRoot.Text = "-"
            End If

            lblCurrentSubFolder.Text = If(String.IsNullOrWhiteSpace(snap.CurrentSubFolder), "-", snap.CurrentSubFolder)
            If Not String.IsNullOrWhiteSpace(snap.CurrentFileName) Then
                If snap.CurrentFileBytes > 0L Then
                    lblCurrentFile.Text = String.Format("{0}  ({1})", snap.CurrentFileName, MasterStageService.FormatByteSize(snap.CurrentFileBytes))
                Else
                    lblCurrentFile.Text = snap.CurrentFileName
                End If
            Else
                lblCurrentFile.Text = If(String.IsNullOrWhiteSpace(snap.StatusDetail), "-", snap.StatusDetail)
            End If
            lblSourcePath.Text = If(String.IsNullOrWhiteSpace(snap.SourcePath), "-", snap.SourcePath)
            lblTargetPath.Text = If(String.IsNullOrWhiteSpace(snap.TargetPath), "-", snap.TargetPath)

            If _onProgressForwarded IsNot Nothing Then
                Try
                    _onProgressForwarded(snap)
                Catch
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Etaについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatEta(seconds As Double) As String
            If Double.IsNaN(seconds) OrElse Double.IsInfinity(seconds) OrElse seconds <= 0.0 Then
                Return "まもなく完了"
            End If
            Dim totalSec As Integer = CInt(Math.Ceiling(seconds))
            If totalSec < 60 Then
                Return String.Format("約 {0}秒", totalSec)
            End If
            Dim mins As Integer = totalSec \ 60
            Dim secs As Integer = totalSec Mod 60
            If mins < 60 Then
                Return String.Format("約 {0}分{1:00}秒", mins, secs)
            End If
            Dim hrs As Integer = mins \ 60
            Dim remMins As Integer = mins Mod 60
            Return String.Format("約 {0}時間{1:00}分", hrs, remMins)
        End Function

        ''' <summary>
        ''' ボタン・Closeについて対象や表示モードを切り替える。
        ''' </summary>
        Private Sub SwitchButtonToClose()
            btnCancelOrClose.Enabled = True
            btnCancelOrClose.Text = "閉じる"
            btnCancelOrClose.BackColor = Color.FromArgb(51, 65, 85)
        End Sub

        ''' <summary>
        ''' Cancel・Close（btnCancelOrClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCancelOrClose_Click(sender As Object, e As EventArgs) Handles btnCancelOrClose.Click
            If Not _isRunning Then
                If Me.Modal Then
                    DialogResult = If(WasCancelled OrElse LastError IsNot Nothing, DialogResult.Cancel, DialogResult.OK)
                End If
                Close()
                Return
            End If
            RequestCancel()
        End Sub

        ''' <summary>
        ''' リクエスト・Cancelに関する処理を実行する。
        ''' </summary>
        Private Sub RequestCancel()
            If Interlocked.Exchange(_cancelRequested, 1) = 0 Then
                btnCancelOrClose.Enabled = False
                btnCancelOrClose.Text = "中止中..."
                lblPhaseBadge.Text = "中止要求中"
                lblPhaseBadge.BackColor = Color.FromArgb(254, 243, 199)
                lblPhaseBadge.ForeColor = Color.FromArgb(146, 64, 14)
                AppendLog("中止要求を受け付けました。安全なタイミングで中断します...")
            End If
        End Sub

        ''' <summary>
        ''' ArchiveMoveProgressDialog 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub ArchiveMoveProgressDialog_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            If _isRunning AndAlso e.CloseReason = CloseReason.UserClosing Then
                e.Cancel = True
                RequestCancel()
            End If
        End Sub

    End Class

End Namespace
