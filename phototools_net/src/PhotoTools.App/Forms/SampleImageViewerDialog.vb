Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SampleImageViewerDialog.vb
'   サンプル画像（JPEG および RAW 内蔵プレビュー）をウィンドウ拡大表示し、前後送り・外部アプリ起動・削除を行える画像ビューアダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' サンプル画像（JPEG および RAW 内蔵プレビュー）をウィンドウ拡大表示し、前後送り・外部アプリ起動・削除を行える画像ビューアダイアログ。
    ''' </summary>
    Public Class SampleImageViewerDialog

        Private ReadOnly _imagePaths As List(Of String)
        Private ReadOnly _sourceLabel As String
        Private ReadOnly _onDeleteRequested As Func(Of Integer, Boolean)
        Private _btnDeleteCurrent As Button = Nothing
        Private _currentIndex As Integer
        Private _loadGeneration As Integer = 0

        ''' <summary>
        ''' SampleImageViewerDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _imagePaths = New List(Of String)()
            _sourceLabel = ""
            _onDeleteRequested = Nothing
            _currentIndex = 0
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' SampleImageViewerDialog のインスタンスを初期化する（引数: imagePaths、initialIndex、sourceLabel、onDeleteRequested）。
        ''' </summary>
        Public Sub New(imagePaths As IList(Of String), initialIndex As Integer, sourceLabel As String, Optional onDeleteRequested As Func(Of Integer, Boolean) = Nothing)
            _imagePaths = If(imagePaths IsNot Nothing, New List(Of String)(imagePaths), New List(Of String)())
            _sourceLabel = If(sourceLabel, "")
            _onDeleteRequested = onDeleteRequested
            _currentIndex = If(_imagePaths.Count > 0, Math.Max(0, Math.Min(initialIndex, _imagePaths.Count - 1)), 0)
            InitializeComponent()
            If _onDeleteRequested IsNot Nothing Then
                _btnDeleteCurrent = New Button() With {
                    .BackColor = Color.FromArgb(185, 28, 28),
                    .FlatStyle = FlatStyle.Flat,
                    .Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Bold, GraphicsUnit.Point),
                    .ForeColor = Color.White,
                    .Location = New Point(288, 11),
                    .Name = "btnDeleteCurrent",
                    .Size = New Size(138, 34),
                    .Text = "削除予定 (Del)",
                    .UseVisualStyleBackColor = False
                }
                AddHandler _btnDeleteCurrent.Click, AddressOf btnDeleteCurrent_Click
                pnlBottom.Controls.Add(_btnDeleteCurrent)
            End If
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・インデックスについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetSelectedIndex() As Integer
            Return _currentIndex
        End Function

        ''' <summary>
        ''' SampleImageViewerDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub SampleImageViewerDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            If String.IsNullOrWhiteSpace(_sourceLabel) Then
                lblSourceBadge.Visible = False
            Else
                lblSourceBadge.Visible = True
                lblSourceBadge.Text = _sourceLabel
                If _sourceLabel.IndexOf("RAW", StringComparison.OrdinalIgnoreCase) >= 0 Then
                    lblSourceBadge.BackColor = Color.FromArgb(180, 83, 9)
                ElseIf _sourceLabel.StartsWith("現像後", StringComparison.Ordinal) Then
                    lblSourceBadge.BackColor = Color.FromArgb(15, 118, 110)
                Else
                    lblSourceBadge.BackColor = Color.FromArgb(37, 99, 235)
                End If
            End If

            Dim multi As Boolean = (_imagePaths.Count > 1)
            btnPrev.Enabled = multi
            btnNext.Enabled = multi
            btnOpenExternal.Enabled = (_imagePaths.Count > 0)

            UiToolTipService.Attach(Me)
            ShowCurrentImageAsync()
        End Sub

        ''' <summary>
        ''' 現在選択中・画像について非同期で画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Async Sub ShowCurrentImageAsync()
            _loadGeneration += 1
            Dim gen As Integer = _loadGeneration

            If _imagePaths.Count = 0 OrElse _currentIndex < 0 OrElse _currentIndex >= _imagePaths.Count Then
                ReplaceViewerImage(Nothing)
                lblFileTitle.Text = "画像がありません"
                lblMetaInfo.Text = ""
                lblStatus.Text = "表示できる画像がありません。"
                lblStatus.Visible = True
                Return
            End If

            Dim pathStr As String = _imagePaths(_currentIndex)
            Dim fileName As String = Path.GetFileName(pathStr)
            lblFileTitle.Text = fileName
            lblMetaInfo.Text = String.Format("{0} / {1}  読込中...", _currentIndex + 1, _imagePaths.Count)
            Me.Text = String.Format("サンプル画像 拡大プレビュー ({0}/{1}) - {2}", _currentIndex + 1, _imagePaths.Count, fileName)

            lblStatus.Text = "画像を読み込み中..."
            lblStatus.Visible = (picViewer.Image Is Nothing)

            Dim loaded As SampleImageLoadResult = Nothing
            Dim loadErr As String = ""
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                loaded = Await Task.Run(Function() SampleImageService.LoadOrientedPreviewBitmap(pathStr, 2000))
            Catch ex As Exception
                loadErr = ex.Message
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _loadGeneration Then
                If loaded IsNot Nothing Then loaded.Dispose()
                Return
            End If

            Dim isRaw As Boolean = SampleImageService.IsRawFile(pathStr)
            If loaded IsNot Nothing AndAlso loaded.Bitmap IsNot Nothing Then
                Dim bmp As Bitmap = loaded.Bitmap
                loaded.Bitmap = Nothing
                ReplaceViewerImage(bmp)
                lblStatus.Visible = False
                lblMetaInfo.Text = String.Format(If(isRaw, "{0} / {1}  |  RAWプレビュー {2}×{3}  |  {4}", "{0} / {1}  |  {2}×{3}  |  {4}"),
                    _currentIndex + 1,
                    _imagePaths.Count,
                    loaded.OriginalWidth,
                    loaded.OriginalHeight,
                    SampleImageService.FormatFileSize(loaded.FileSizeBytes))
                loaded.Dispose()
            Else
                ReplaceViewerImage(Nothing)
                lblStatus.Text = If(String.IsNullOrWhiteSpace(loadErr),
                    If(isRaw, "RAWプレビューを読み込めませんでした。", "画像を読み込めませんでした。"),
                    "画像を読み込めませんでした: " & loadErr)
                lblStatus.Visible = True
                lblMetaInfo.Text = String.Format("{0} / {1}", _currentIndex + 1, _imagePaths.Count)
            End If
        End Sub

        ''' <summary>
        ''' Replace・ビューア・画像に関する処理を実行する。
        ''' </summary>
        Private Sub ReplaceViewerImage(nextImg As Image)
            Dim prev As Image = picViewer.Image
            picViewer.Image = nextImg
            If prev IsNot Nothing Then
                prev.Dispose()
            End If
        End Sub

        ''' <summary>
        ''' Deltaについて指定対象へ画面・選択位置を遷移させる。
        ''' </summary>
        Private Sub NavigateDelta(delta As Integer)
            If _imagePaths.Count <= 1 Then Return
            _currentIndex = (_currentIndex + delta + _imagePaths.Count) Mod _imagePaths.Count
            ShowCurrentImageAsync()
        End Sub

        ''' <summary>
        ''' 前（btnPrev）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnPrev_Click(sender As Object, e As EventArgs) Handles btnPrev.Click
            NavigateDelta(-1)
        End Sub

        ''' <summary>
        ''' 次（btnNext）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnNext_Click(sender As Object, e As EventArgs) Handles btnNext.Click
            NavigateDelta(1)
        End Sub

        ''' <summary>
        ''' Open・外部アプリ（btnOpenExternal）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenExternal_Click(sender As Object, e As EventArgs) Handles btnOpenExternal.Click
            If _imagePaths.Count = 0 OrElse _currentIndex < 0 OrElse _currentIndex >= _imagePaths.Count Then Return
            Dim p As String = _imagePaths(_currentIndex)
            If Not File.Exists(p) Then Return
            Try
                Process.Start(New ProcessStartInfo(p) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "既定アプリで開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        ''' <summary>
        ''' Delete・現在選択中（btnDeleteCurrent）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnDeleteCurrent_Click(sender As Object, e As EventArgs)
            TriggerDeleteCurrent()
        End Sub

        ''' <summary>
        ''' Delete・現在選択中について連動処理を発火させる。
        ''' </summary>
        Private Sub TriggerDeleteCurrent()
            If _onDeleteRequested Is Nothing Then Return
            If _imagePaths.Count = 0 OrElse _currentIndex < 0 OrElse _currentIndex >= _imagePaths.Count Then Return

            Dim removed As Boolean = _onDeleteRequested(_currentIndex)
            If removed Then
                _imagePaths.RemoveAt(_currentIndex)
                If _imagePaths.Count = 0 Then
                    Close()
                    Return
                End If
                If _currentIndex >= _imagePaths.Count Then
                    _currentIndex = _imagePaths.Count - 1
                End If
                Dim multi As Boolean = (_imagePaths.Count > 1)
                btnPrev.Enabled = multi
                btnNext.Enabled = multi
                ShowCurrentImageAsync()
            ElseIf _imagePaths.Count > 1 Then
                NavigateDelta(1)
            End If
        End Sub

        ''' <summary>
        ''' フォーム全体のショートカットキー入力を先取りして処理する。
        ''' </summary>
        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            Dim keyCode As Keys = keyData And Keys.KeyCode
            Dim hasMod As Boolean = ((keyData And (Keys.Control Or Keys.Alt)) <> Keys.None)
            If Not hasMod Then
                Select Case keyCode
                    Case Keys.Escape
                        Close()
                        Return True
                    Case Keys.Left
                        NavigateDelta(-1)
                        Return True
                    Case Keys.Right
                        NavigateDelta(1)
                        Return True
                    Case Keys.Delete
                        If _onDeleteRequested IsNot Nothing Then
                            TriggerDeleteCurrent()
                            Return True
                        End If
                End Select
            End If
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        ''' <summary>
        ''' SampleImageViewerDialog 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub SampleImageViewerDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            _loadGeneration += 1
            ReplaceViewerImage(Nothing)
        End Sub

    End Class

End Namespace
