Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PowerActionCountdownDialog.vb
'   Luminar 書き出し完了後のシャットダウン／スリープ実行前にカウントダウン警告と PC 画面／Discord からのキャンセル受付を行うダイアログ。
' ============================================================================

Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace Forms

    ''' <summary>
    ''' Scheduled・電源操作・アクション・Kind（ScheduledPowerActionKind）を表す列挙型。
    ''' </summary>
    Public Enum ScheduledPowerActionKind
        Sleep = 1
        Shutdown = 2
    End Enum

    ''' <summary>
    ''' エクスポート完了後の PC スリープ／シャットダウン直前に表示する最前面カウントダウン確認ダイアログ。
    ''' PC 画面上のキャンセルだけでなく、Discord の「実行を中止する」ボタンからのリモート中止にも対応する。
    ''' </summary>
    Public Class PowerActionCountdownDialog
        Inherits Form

        Private ReadOnly _actionKind As ScheduledPowerActionKind
        Private ReadOnly _totalSeconds As Integer
        Private _remainingSeconds As Integer
        Private _cancelledRemotely As Boolean = False
        Private _cancelReason As String = ""

        Private ReadOnly _lblTitle As New Label()
        Private ReadOnly _lblSummary As New Label()
        Private ReadOnly _lblCountdown As New Label()
        Private ReadOnly _progress As New ProgressBar()
        Private ReadOnly _lblHint As New Label()
        Private ReadOnly _btnExecuteNow As New Button()
        Private ReadOnly _btnCancel As New Button()
        Private ReadOnly _timer As New System.Windows.Forms.Timer()
        Private ReadOnly _fontTitle As New Font("Yu Gothic UI", 12.0F, FontStyle.Bold, GraphicsUnit.Point)
        Private ReadOnly _fontCountdown As New Font("Yu Gothic UI", 22.0F, FontStyle.Bold, GraphicsUnit.Point)
        Private ReadOnly _fontBtnBold As New Font("Yu Gothic UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point)

        Public ReadOnly Property CancelledRemotely As Boolean
            Get
                Return _cancelledRemotely
            End Get
        End Property

        Public ReadOnly Property CancelReason As String
            Get
                Return _cancelReason
            End Get
        End Property

        ''' <summary>
        ''' PowerActionCountdownDialog のインスタンスを初期化する（引数: actionKind、countdownSeconds、summaryText、remoteAbortEnabled）。
        ''' </summary>
        Public Sub New(actionKind As ScheduledPowerActionKind,
                       countdownSeconds As Integer,
                       summaryText As String,
                       Optional remoteAbortEnabled As Boolean = False)
            _actionKind = actionKind
            _totalSeconds = Math.Max(5, Math.Min(300, countdownSeconds))
            _remainingSeconds = _totalSeconds

            Dim isShutdown As Boolean = (actionKind = ScheduledPowerActionKind.Shutdown)
            Dim actionName As String = If(isShutdown, "シャットダウン", "スリープ")

            Me.Text = "PhotoTools - PC" & actionName & " カウントダウン"
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ShowInTaskbar = True
            Me.TopMost = True
            Me.ClientSize = New Size(500, 278)
            Me.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular, GraphicsUnit.Point)
            Me.BackColor = Color.White

            _lblTitle.Location = New Point(20, 16)
            _lblTitle.Size = New Size(460, 28)
            _lblTitle.Font = _fontTitle
            _lblTitle.ForeColor = If(isShutdown, Color.FromArgb(185, 28, 28), Color.FromArgb(30, 64, 175))
            _lblTitle.Text = String.Format("まもなく PC を{0}します", actionName)

            _lblSummary.Location = New Point(20, 50)
            _lblSummary.Size = New Size(460, 52)
            _lblSummary.ForeColor = Color.FromArgb(51, 65, 85)
            _lblSummary.Text = If(String.IsNullOrWhiteSpace(summaryText),
                                  "Luminar のエクスポートおよび仕分けが完了しました。",
                                  summaryText)

            _lblCountdown.Location = New Point(20, 106)
            _lblCountdown.Size = New Size(460, 44)
            _lblCountdown.Font = _fontCountdown
            _lblCountdown.ForeColor = If(isShutdown, Color.FromArgb(185, 28, 28), Color.FromArgb(15, 118, 110))
            _lblCountdown.TextAlign = ContentAlignment.MiddleCenter

            _progress.Location = New Point(20, 158)
            _progress.Size = New Size(460, 18)
            _progress.Minimum = 0
            _progress.Maximum = _totalSeconds
            _progress.Value = _totalSeconds
            _progress.Style = ProgressBarStyle.Continuous

            _lblHint.Location = New Point(20, 184)
            _lblHint.Size = New Size(460, 34)
            _lblHint.ForeColor = Color.FromArgb(100, 116, 139)
            _lblHint.Text = If(remoteAbortEnabled,
                               "※ 実行前に Luminar を安全終了してから電源操作を行います。PC画面または Discord の「実行を中止する」ボタンから中止できます。",
                               "※ 実行前に Luminar を安全終了してから電源操作を行います。不要な場合は「キャンセル」を押してください。")

            _btnExecuteNow.Location = New Point(20, 226)
            _btnExecuteNow.Size = New Size(190, 36)
            _btnExecuteNow.Font = _fontBtnBold
            _btnExecuteNow.FlatStyle = FlatStyle.Flat
            _btnExecuteNow.BackColor = If(isShutdown, Color.FromArgb(185, 28, 28), Color.FromArgb(37, 99, 235))
            _btnExecuteNow.ForeColor = Color.White
            _btnExecuteNow.Text = "今すぐ" & actionName
            AddHandler _btnExecuteNow.Click, Sub(s, e)
                                                 _timer.Stop()
                                                 Me.DialogResult = DialogResult.OK
                                                 Me.Close()
                                             End Sub

            _btnCancel.Location = New Point(226, 226)
            _btnCancel.Size = New Size(254, 36)
            _btnCancel.Font = _fontBtnBold
            _btnCancel.BackColor = Color.FromArgb(241, 245, 249)
            _btnCancel.ForeColor = Color.FromArgb(15, 23, 42)
            _btnCancel.Text = "キャンセル（実行を中止） [Esc]"
            AddHandler _btnCancel.Click, Sub(s, e)
                                             _timer.Stop()
                                             _cancelReason = "PC画面からキャンセルされました。"
                                             Me.DialogResult = DialogResult.Cancel
                                             Me.Close()
                                         End Sub

            Me.CancelButton = _btnCancel
            Me.Controls.Add(_lblTitle)
            Me.Controls.Add(_lblSummary)
            Me.Controls.Add(_lblCountdown)
            Me.Controls.Add(_progress)
            Me.Controls.Add(_lblHint)
            Me.Controls.Add(_btnExecuteNow)
            Me.Controls.Add(_btnCancel)

            UpdateCountdownUi()

            _timer.Interval = 1000
            AddHandler _timer.Tick, AddressOf OnCountdownTick
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' フォームが画面へ表示された直後の初期処理（フォーカス設定や非同期読込開始など）を行う。
        ''' </summary>
        Protected Overrides Sub OnShown(e As EventArgs)
            MyBase.OnShown(e)
            If _cancelledRemotely Then
                Me.DialogResult = DialogResult.Cancel
                Me.Close()
                Return
            End If
            _timer.Start()
            _btnCancel.Focus()
        End Sub

        ''' <summary>
        ''' カウントダウン・Tickについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnCountdownTick(sender As Object, e As EventArgs)
            _remainingSeconds -= 1
            If _remainingSeconds <= 0 Then
                _timer.Stop()
                Me.DialogResult = DialogResult.OK
                Me.Close()
                Return
            End If
            UpdateCountdownUi()
        End Sub

        ''' <summary>
        ''' カウントダウン・UIについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateCountdownUi()
            _lblCountdown.Text = String.Format("残り {0} 秒", Math.Max(0, _remainingSeconds))
            _progress.Value = Math.Max(_progress.Minimum, Math.Min(_progress.Maximum, _remainingSeconds))
        End Sub

        ''' <summary>
        ''' Discord リモート操作等、別スレッドから安全にカウントダウンを中止する。
        ''' </summary>
        Public Sub CancelFromRemote(reason As String)
            If IsDisposed OrElse Disposing Then Return
            _cancelledRemotely = True
            _cancelReason = If(String.IsNullOrWhiteSpace(reason), "Discord から中止されました。", reason)
            If Not IsHandleCreated Then Return
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(Of String)(AddressOf CancelFromRemote), _cancelReason)
                Catch
                End Try
                Return
            End If

            _timer.Stop()
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
        End Sub

        ''' <summary>
        ''' フォームを閉じる直前の確認処理・進行中タスクの安全な停止を行う。
        ''' </summary>
        Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
            _timer.Stop()
            MyBase.OnFormClosing(e)
        End Sub

        ''' <summary>
        ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
        ''' </summary>
        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then
                Try
                    _timer.Stop()
                    _timer.Dispose()
                Catch
                End Try
                Try
                    _fontTitle.Dispose()
                Catch
                End Try
                Try
                    _fontCountdown.Dispose()
                Catch
                End Try
                Try
                    _fontBtnBold.Dispose()
                Catch
                End Try
            End If
            MyBase.Dispose(disposing)
        End Sub
    End Class

End Namespace
