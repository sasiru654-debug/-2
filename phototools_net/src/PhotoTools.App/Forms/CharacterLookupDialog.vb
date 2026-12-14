Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class CharacterLookupDialog

        Private ReadOnly _folderPath As String
        Private ReadOnly _cfg As AppConfig
        Private _settings As GeminiCharacterSettings
        Private _imagePaths As List(Of String) = New List(Of String)()
        Private _sourceBitmap As Bitmap = Nothing
        Private ReadOnly _masks As New List(Of MaskRegion)()
        Private _isDragging As Boolean = False
        Private _dragStartImg As Point = Point.Empty
        Private _dragCurrentImg As Point = Point.Empty

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property SelectedResultText As String = ""

        Public Sub New()
            _folderPath = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        Public Sub New(folderPath As String, cfg As AppConfig)
            _folderPath = If(folderPath, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
        End Sub

        Private Sub CharacterLookupDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            _settings = GeminiCharacterService.LoadSettings(_cfg.AiCharacterSettingsPath)
            chkPaidTier.Checked = _settings.PaidTierConfirmed
            rdoMaskMosaic.Checked = String.Equals(_settings.DefaultMaskStyle, "Mosaic", StringComparison.OrdinalIgnoreCase)
            Select Case _settings.DefaultOutputFormat
                Case "CharOnly" : cmbFormat.SelectedIndex = 1
                Case "SeriesSlashChar" : cmbFormat.SelectedIndex = 2
                Case Else : cmbFormat.SelectedIndex = 0
            End Select

            lstImages.Items.Clear()
            _imagePaths.Clear()
            If Not String.IsNullOrWhiteSpace(_folderPath) AndAlso Directory.Exists(_folderPath) Then
                Try
                    For Each f In Directory.GetFiles(_folderPath).OrderBy(Function(x) x, StringComparer.OrdinalIgnoreCase)
                        If _cfg.IsImageExtension(Path.GetExtension(f)) Then
                            _imagePaths.Add(f)
                            lstImages.Items.Add(Path.GetFileName(f))
                        End If
                    Next
                Catch
                End Try
            End If
            If lstImages.Items.Count > 0 Then
                lstImages.SelectedIndex = 0
                btnAnalyze.Enabled = True
            Else
                btnAnalyze.Enabled = False
            End If
        End Sub

        Private Sub lstImages_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstImages.SelectedIndexChanged
            If lstImages.SelectedIndex < 0 OrElse lstImages.SelectedIndex >= _imagePaths.Count Then Return
            _masks.Clear()
            If _sourceBitmap IsNot Nothing Then
                _sourceBitmap.Dispose()
                _sourceBitmap = Nothing
            End If
            Try
                _sourceBitmap = GeminiCharacterService.LoadOrientedBitmap(_imagePaths(lstImages.SelectedIndex))
                RedrawPreview()
            Catch ex As Exception
                If picPreview.Image IsNot Nothing Then
                    Dim old As Image = picPreview.Image
                    picPreview.Image = Nothing
                    old.Dispose()
                End If
                MessageBox.Show(Me, "画像の読み込みに失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub RedrawPreview()
            If _sourceBitmap Is Nothing OrElse picPreview Is Nothing OrElse picPreview.IsDisposed Then Return
            Try
                If _sourceBitmap.Width <= 0 OrElse _sourceBitmap.Height <= 0 Then Return
                Dim prevImg As Image = picPreview.Image
                Dim previewBmp As New Bitmap(_sourceBitmap.Width, _sourceBitmap.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb)
                Using g As Graphics = Graphics.FromImage(previewBmp)
                    g.DrawImage(_sourceBitmap, 0, 0, _sourceBitmap.Width, _sourceBitmap.Height)
                    For Each m In _masks
                        Using br As New SolidBrush(If(m.Style = "Mosaic", Color.FromArgb(180, 71, 85, 105), Color.Black))
                            g.FillRectangle(br, m.Rect)
                        End Using
                    Next
                    If _isDragging Then
                        Dim r As Rectangle = MakeRect(_dragStartImg, _dragCurrentImg)
                        If r.Width > 0 AndAlso r.Height > 0 Then
                            Using pen As New Pen(Color.Lime, 3.0F)
                                g.DrawRectangle(pen, r)
                            End Using
                        End If
                    End If
                End Using
                picPreview.Image = previewBmp
                If prevImg IsNot Nothing Then prevImg.Dispose()
            Catch ex As Exception
                MessageBox.Show(Me, "プレビュー描画に失敗しました: " & ex.Message, "描画エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        Private Function ClientToImagePoint(clientPt As Point) As Point
            If _sourceBitmap Is Nothing OrElse picPreview.ClientSize.Width <= 0 OrElse picPreview.ClientSize.Height <= 0 Then Return Point.Empty
            Dim ratioX As Double = CDbl(picPreview.ClientSize.Width) / CDbl(_sourceBitmap.Width)
            Dim ratioY As Double = CDbl(picPreview.ClientSize.Height) / CDbl(_sourceBitmap.Height)
            Dim ratio As Double = Math.Min(ratioX, ratioY)
            Dim drawW As Double = _sourceBitmap.Width * ratio
            Dim drawH As Double = _sourceBitmap.Height * ratio
            Dim offsetX As Double = (picPreview.ClientSize.Width - drawW) / 2.0
            Dim offsetY As Double = (picPreview.ClientSize.Height - drawH) / 2.0

            Dim imgX As Integer = CInt(Math.Round((clientPt.X - offsetX) / ratio))
            Dim imgY As Integer = CInt(Math.Round((clientPt.Y - offsetY) / ratio))
            imgX = Math.Max(0, Math.Min(_sourceBitmap.Width - 1, imgX))
            imgY = Math.Max(0, Math.Min(_sourceBitmap.Height - 1, imgY))
            Return New Point(imgX, imgY)
        End Function

        Private Shared Function MakeRect(p1 As Point, p2 As Point) As Rectangle
            Return New Rectangle(Math.Min(p1.X, p2.X), Math.Min(p1.Y, p2.Y), Math.Abs(p2.X - p1.X), Math.Abs(p2.Y - p1.Y))
        End Function

        Private Sub picPreview_MouseDown(sender As Object, e As MouseEventArgs) Handles picPreview.MouseDown
            If e.Button <> MouseButtons.Left OrElse _sourceBitmap Is Nothing Then Return
            _isDragging = True
            _dragStartImg = ClientToImagePoint(e.Location)
            _dragCurrentImg = _dragStartImg
        End Sub

        Private Sub picPreview_MouseMove(sender As Object, e As MouseEventArgs) Handles picPreview.MouseMove
            If Not _isDragging OrElse _sourceBitmap Is Nothing Then Return
            _dragCurrentImg = ClientToImagePoint(e.Location)
            RedrawPreview()
        End Sub

        Private Sub picPreview_MouseUp(sender As Object, e As MouseEventArgs) Handles picPreview.MouseUp
            If Not _isDragging Then Return
            _isDragging = False
            Dim r As Rectangle = MakeRect(_dragStartImg, ClientToImagePoint(e.Location))
            If r.Width >= 6 AndAlso r.Height >= 6 Then
                _masks.Add(New MaskRegion() With {.Rect = r, .Style = If(rdoMaskMosaic.Checked, "Mosaic", "Black")})
            End If
            RedrawPreview()
        End Sub

        Private Sub btnUndoMask_Click(sender As Object, e As EventArgs) Handles btnUndoMask.Click
            If _masks.Count > 0 Then
                _masks.RemoveAt(_masks.Count - 1)
                RedrawPreview()
            End If
        End Sub

        Private Sub btnClearMasks_Click(sender As Object, e As EventArgs) Handles btnClearMasks.Click
            _masks.Clear()
            RedrawPreview()
        End Sub

        Private Async Sub btnAnalyze_Click(sender As Object, e As EventArgs) Handles btnAnalyze.Click
            If _sourceBitmap Is Nothing Then
                MessageBox.Show(Me, "判定する写真を選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If Not chkPaidTier.Checked Then
                MessageBox.Show(Me, "有料枠API（学習不使用）の確認チェックを入れてください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If _masks.Count = 0 Then
                Dim ans As DialogResult = MessageBox.Show(Me, "顔・背景マスクが 0 箇所です。マスクなしでこのままAI判定を実行しますか？", "プライバシー確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                If ans <> DialogResult.Yes Then Return
            End If

            _settings.PaidTierConfirmed = chkPaidTier.Checked
            GeminiCharacterService.SaveSettings(_cfg.AiCharacterSettingsPath, _settings)

            btnAnalyze.Enabled = False
            btnAnalyze.Text = "AI判定中..."
            Try
                Dim sanitizedBytes As Byte() = GeminiCharacterService.BuildSanitizedJpegBytes(_sourceBitmap, _masks, _settings.MaxImageEdgePx, _settings.JpegQuality)
                Dim candidates As List(Of CharacterCandidate) = Await GeminiCharacterService.IdentifyCharacterAsync(sanitizedBytes, _settings, _cfg.GeminiApiKeyPath, _cfg.AiCharacterSettingsPath)

                lvCandidates.BeginUpdate()
                lvCandidates.Items.Clear()
                For Each c In candidates
                    Dim lvi As New ListViewItem(c.CharacterName) With {.Tag = c}
                    lvi.SubItems.Add(c.SeriesName)
                    lvi.SubItems.Add(c.Confidence)
                    lvCandidates.Items.Add(lvi)
                Next
                lvCandidates.EndUpdate()
                If lvCandidates.Items.Count > 0 Then lvCandidates.Items(0).Selected = True
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "AI判定エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                btnAnalyze.Enabled = True
                btnAnalyze.Text = "AIでキャラ名候補を調べる"
            End Try
        End Sub

        Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
            If lvCandidates.SelectedItems.Count = 0 Then
                MessageBox.Show(Me, "反映する候補をリストから選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim cand As CharacterCandidate = TryCast(lvCandidates.SelectedItems(0).Tag, CharacterCandidate)
            If cand Is Nothing Then Return
            Dim fmt As String = If(cmbFormat.SelectedIndex = 1, "CharOnly", If(cmbFormat.SelectedIndex = 2, "SeriesSlashChar", "CharWithSeries"))
            SelectedResultText = cand.FormatDisplay(fmt)
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

        Private Sub CharacterLookupDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            If picPreview IsNot Nothing AndAlso Not picPreview.IsDisposed AndAlso picPreview.Image IsNot Nothing Then
                Dim img As Image = picPreview.Image
                picPreview.Image = Nothing
                img.Dispose()
            End If
            If _sourceBitmap IsNot Nothing Then
                _sourceBitmap.Dispose()
                _sourceBitmap = Nothing
            End If
        End Sub

    End Class

End Namespace
