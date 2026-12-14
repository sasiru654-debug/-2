Option Strict On
Option Explicit On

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

    Public Class SampleImageViewerDialog

        Private ReadOnly _imagePaths As List(Of String)
        Private ReadOnly _sourceLabel As String
        Private _currentIndex As Integer
        Private _loadGeneration As Integer = 0

        Public Sub New()
            _imagePaths = New List(Of String)()
            _sourceLabel = ""
            _currentIndex = 0
            InitializeComponent()
        End Sub

        Public Sub New(imagePaths As IList(Of String), initialIndex As Integer, sourceLabel As String)
            _imagePaths = If(imagePaths IsNot Nothing, New List(Of String)(imagePaths), New List(Of String)())
            _sourceLabel = If(sourceLabel, "")
            _currentIndex = If(_imagePaths.Count > 0, Math.Max(0, Math.Min(initialIndex, _imagePaths.Count - 1)), 0)
            InitializeComponent()
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try
        End Sub

        Public Function GetSelectedIndex() As Integer
            Return _currentIndex
        End Function

        Private Sub SampleImageViewerDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            If String.IsNullOrWhiteSpace(_sourceLabel) Then
                lblSourceBadge.Visible = False
            Else
                lblSourceBadge.Visible = True
                lblSourceBadge.Text = _sourceLabel
                lblSourceBadge.BackColor = If(String.Equals(_sourceLabel, "現像後", StringComparison.Ordinal),
                    Color.FromArgb(15, 118, 110),
                    Color.FromArgb(37, 99, 235))
            End If

            Dim multi As Boolean = (_imagePaths.Count > 1)
            btnPrev.Enabled = multi
            btnNext.Enabled = multi
            btnOpenExternal.Enabled = (_imagePaths.Count > 0)

            ShowCurrentImageAsync()
        End Sub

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
                loaded = Await Task.Run(Function() SampleImageService.LoadOrientedPreviewBitmap(pathStr, 2000))
            Catch ex As Exception
                loadErr = ex.Message
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _loadGeneration Then
                If loaded IsNot Nothing Then loaded.Dispose()
                Return
            End If

            If loaded IsNot Nothing AndAlso loaded.Bitmap IsNot Nothing Then
                Dim bmp As Bitmap = loaded.Bitmap
                loaded.Bitmap = Nothing
                ReplaceViewerImage(bmp)
                lblStatus.Visible = False
                lblMetaInfo.Text = String.Format("{0} / {1}  |  {2}×{3}  |  {4}",
                    _currentIndex + 1,
                    _imagePaths.Count,
                    loaded.OriginalWidth,
                    loaded.OriginalHeight,
                    SampleImageService.FormatFileSize(loaded.FileSizeBytes))
                loaded.Dispose()
            Else
                ReplaceViewerImage(Nothing)
                lblStatus.Text = If(String.IsNullOrWhiteSpace(loadErr),
                    "画像を読み込めませんでした。",
                    "画像を読み込めませんでした: " & loadErr)
                lblStatus.Visible = True
                lblMetaInfo.Text = String.Format("{0} / {1}", _currentIndex + 1, _imagePaths.Count)
            End If
        End Sub

        Private Sub ReplaceViewerImage(nextImg As Image)
            Dim prev As Image = picViewer.Image
            picViewer.Image = nextImg
            If prev IsNot Nothing Then
                prev.Dispose()
            End If
        End Sub

        Private Sub NavigateDelta(delta As Integer)
            If _imagePaths.Count <= 1 Then Return
            _currentIndex = (_currentIndex + delta + _imagePaths.Count) Mod _imagePaths.Count
            ShowCurrentImageAsync()
        End Sub

        Private Sub btnPrev_Click(sender As Object, e As EventArgs) Handles btnPrev.Click
            NavigateDelta(-1)
        End Sub

        Private Sub btnNext_Click(sender As Object, e As EventArgs) Handles btnNext.Click
            NavigateDelta(1)
        End Sub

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

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        Private Sub SampleImageViewerDialog_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.Escape Then
                Close()
                e.Handled = True
            ElseIf e.KeyCode = Keys.Left Then
                NavigateDelta(-1)
                e.Handled = True
            ElseIf e.KeyCode = Keys.Right Then
                NavigateDelta(1)
                e.Handled = True
            End If
        End Sub

        Private Sub SampleImageViewerDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            _loadGeneration += 1
            ReplaceViewerImage(Nothing)
        End Sub

    End Class

End Namespace
