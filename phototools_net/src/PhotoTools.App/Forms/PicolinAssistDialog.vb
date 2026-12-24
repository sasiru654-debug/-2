Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PicolinAssistDialog.vb
'   Picolin でのデータ配布を補助する連携ダイアログ。Web画面とフォルダを同時展開し、クリップボードへコピーされた共有URL/PW/期限を自動取込・保存する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' Picolin（https://picolin.jp/）配布連携ダイアログ（B案）。
    ''' ・Picolin Web画面と対象フォルダをワンクリックで同時に開き、フォルダ単位のドラッグ＆ドロップを補助
    ''' ・ダイアログ表示中はクリップボードを監視し、Picolin共有URL（＋任意のPW/期限）をコピーした瞬間に自動保存
    ''' ・複数フォルダ時は保存後に次の未登録フォルダへ自動移動
    ''' </summary>
    Public Class PicolinAssistDialog
        Inherits Form

        ''' <summary>
        ''' 対象・項目（TargetItem）を表すクラス。
        ''' </summary>
        Private Class TargetItem
            Public Property FolderPath As String = ""
            Public Property FolderName As String = ""
            Public Property PhotoInfo As PhotoInfoDocument = New PhotoInfoDocument()
        End Class

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _items As New List(Of TargetItem)()
        Private ReadOnly _clipTimer As New System.Windows.Forms.Timer()
        Private _lastSeenClipboard As String = ""
        Private _isUpdatingUi As Boolean = False
        Private _isProcessingClip As Boolean = False
        Private _savedAny As Boolean = False
        Private _lastSavedDoc As PhotoInfoDocument = Nothing

        Private ReadOnly pnlHeader As New Panel()
        Private ReadOnly lblTitle As New Label()
        Private ReadOnly lblSubtitle As New Label()

        Private ReadOnly btnOpenBoth As New Button()
        Private ReadOnly btnOpenWebOnly As New Button()
        Private ReadOnly btnOpenFolderOnly As New Button()
        Private ReadOnly chkAutoCapture As New CheckBox()

        Private ReadOnly pnlBanner As New Panel()
        Private ReadOnly lblBanner As New Label()

        Private ReadOnly lvTargets As New ListView()
        Private ReadOnly grpEdit As New GroupBox()
        Private ReadOnly lblTargetSelected As New Label()
        Private ReadOnly lblUrl As New Label()
        Private ReadOnly txtUrl As New TextBox()
        Private ReadOnly btnPasteClip As New Button()
        Private ReadOnly btnOpenUrl As New Button()
        Private ReadOnly lblPassword As New Label()
        Private ReadOnly txtPassword As New TextBox()
        Private ReadOnly lblExpiry As New Label()
        Private ReadOnly txtExpiry As New TextBox()
        Private ReadOnly btnSaveRow As New Button()
        Private ReadOnly btnCopyUrl As New Button()
        Private ReadOnly lblHint As New Label()

        Private ReadOnly btnOpenComposer As New Button()
        Private ReadOnly btnClose As New Button()

        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property OnOpenMessageComposer As Action(Of List(Of String), String, String, String)
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property ShowOpenComposerButton As Boolean = True

        Public ReadOnly Property SavedAny As Boolean
            Get
                Return _savedAny
            End Get
        End Property

        Public ReadOnly Property LastSavedDocument As PhotoInfoDocument
            Get
                Return _lastSavedDoc
            End Get
        End Property

        ''' <summary>
        ''' PicolinAssistDialog のインスタンスを初期化する（引数: cfg、targetFolders）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, targetFolders As IEnumerable(Of String))
            _cfg = cfg
            BuildLayout()

            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If targetFolders IsNot Nothing Then
                For Each raw In targetFolders
                    If String.IsNullOrWhiteSpace(raw) Then Continue For
                    Dim norm As String = ConfigService.NormalizeDirPath(raw)
                    If String.IsNullOrWhiteSpace(norm) OrElse Not Directory.Exists(norm) Then Continue For
                    If Not seen.Add(norm) Then Continue For
                    _items.Add(LoadTargetItem(norm))
                Next
            End If

            _clipTimer.Interval = 600
            AddHandler _clipTimer.Tick, AddressOf ClipTimer_Tick
            AddHandler Me.Load, AddressOf Dialog_Load
            AddHandler Me.FormClosing, AddressOf Dialog_FormClosing
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' レイアウトについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Sub BuildLayout()
            Me.Text = "Picolin 配布連携・URL自動取込"
            Me.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular, GraphicsUnit.Point)
            Me.ClientSize = New Size(868, 566)
            Me.MinimumSize = New Size(840, 536)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.MinimizeBox = False

            ' Header
            pnlHeader.Dock = DockStyle.Top
            pnlHeader.Height = 52
            pnlHeader.BackColor = Color.FromArgb(15, 118, 110)

            lblTitle.AutoSize = True
            lblTitle.Font = New Font("Yu Gothic UI", 11.0F, FontStyle.Bold, GraphicsUnit.Point)
            lblTitle.ForeColor = Color.White
            lblTitle.Location = New Point(14, 7)
            lblTitle.Text = "Picolin 配布連携・URL自動取込"

            lblSubtitle.AutoSize = True
            lblSubtitle.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point)
            lblSubtitle.ForeColor = Color.FromArgb(204, 251, 241)
            lblSubtitle.Location = New Point(15, 30)
            lblSubtitle.Text = "ブラウザの Picolin へフォルダをドラッグ＆ドロップ → 発行URLをコピーすると自動で写真情報.txtへ保存します"

            pnlHeader.Controls.Add(lblTitle)
            pnlHeader.Controls.Add(lblSubtitle)

            ' Action bar
            btnOpenBoth.Location = New Point(14, 62)
            btnOpenBoth.Size = New Size(256, 34)
            btnOpenBoth.BackColor = Color.FromArgb(26, 115, 232)
            btnOpenBoth.ForeColor = Color.White
            btnOpenBoth.FlatStyle = FlatStyle.Flat
            btnOpenBoth.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point)
            btnOpenBoth.Text = "Picolin とフォルダを開く (D&D準備)"
            AddHandler btnOpenBoth.Click, AddressOf btnOpenBoth_Click

            btnOpenWebOnly.Location = New Point(278, 62)
            btnOpenWebOnly.Size = New Size(134, 34)
            btnOpenWebOnly.Text = "Picolin のみ開く"
            btnOpenWebOnly.UseVisualStyleBackColor = True
            AddHandler btnOpenWebOnly.Click, AddressOf btnOpenWebOnly_Click

            btnOpenFolderOnly.Location = New Point(420, 62)
            btnOpenFolderOnly.Size = New Size(146, 34)
            btnOpenFolderOnly.Text = "選択フォルダを表示"
            btnOpenFolderOnly.UseVisualStyleBackColor = True
            AddHandler btnOpenFolderOnly.Click, AddressOf btnOpenFolderOnly_Click

            chkAutoCapture.AutoSize = True
            chkAutoCapture.Checked = True
            chkAutoCapture.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point)
            chkAutoCapture.ForeColor = Color.FromArgb(4, 120, 87)
            chkAutoCapture.Location = New Point(580, 70)
            chkAutoCapture.Text = "クリップボード自動取込 ON"
            AddHandler chkAutoCapture.CheckedChanged, AddressOf chkAutoCapture_CheckedChanged

            ' Live clipboard status banner
            pnlBanner.Location = New Point(14, 104)
            pnlBanner.Size = New Size(840, 32)
            pnlBanner.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            pnlBanner.BackColor = Color.FromArgb(236, 253, 245)
            pnlBanner.BorderStyle = BorderStyle.FixedSingle

            lblBanner.Dock = DockStyle.Fill
            lblBanner.Padding = New Padding(10, 0, 10, 0)
            lblBanner.TextAlign = ContentAlignment.MiddleLeft
            lblBanner.ForeColor = Color.FromArgb(6, 95, 70)
            lblBanner.Text = "自動取込待機中：Picolin で共有URLをコピーすると、選択中のフォルダへ自動で保存されます。"
            pnlBanner.Controls.Add(lblBanner)

            ' Target folder list
            lvTargets.Location = New Point(14, 144)
            lvTargets.Size = New Size(840, 184)
            lvTargets.Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
            lvTargets.View = View.Details
            lvTargets.FullRowSelect = True
            lvTargets.GridLines = True
            lvTargets.HideSelection = False
            lvTargets.MultiSelect = False
            lvTargets.Columns.Add("フォルダ名", 168)
            lvTargets.Columns.Add("モデル / 衣装", 164)
            lvTargets.Columns.Add("Picolin状況", 104)
            lvTargets.Columns.Add("Picolin URL", 226)
            lvTargets.Columns.Add("PW", 74)
            lvTargets.Columns.Add("保持期限", 96)
            AddHandler lvTargets.SelectedIndexChanged, AddressOf lvTargets_SelectedIndexChanged
            AddHandler lvTargets.DoubleClick, AddressOf btnOpenFolderOnly_Click

            ' Edit box
            grpEdit.Location = New Point(14, 336)
            grpEdit.Size = New Size(840, 168)
            grpEdit.Anchor = AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right
            grpEdit.Text = "選択中フォルダの Picolin 配布情報（手動編集・即時保存可）"

            lblTargetSelected.Location = New Point(12, 22)
            lblTargetSelected.Size = New Size(812, 20)
            lblTargetSelected.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            lblTargetSelected.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point)
            lblTargetSelected.ForeColor = Color.FromArgb(30, 41, 59)
            lblTargetSelected.Text = "対象: （未選択）"

            lblUrl.Location = New Point(12, 51)
            lblUrl.Size = New Size(84, 22)
            lblUrl.Text = "Picolin URL:"

            txtUrl.Location = New Point(100, 48)
            txtUrl.Size = New Size(506, 23)
            txtUrl.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            txtUrl.PlaceholderText = "https://picolin.jp/... （コピーで自動入力されます）"

            btnPasteClip.Location = New Point(614, 46)
            btnPasteClip.Size = New Size(146, 27)
            btnPasteClip.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            btnPasteClip.BackColor = Color.AliceBlue
            btnPasteClip.Text = "クリップボード取込"
            AddHandler btnPasteClip.Click, AddressOf btnPasteClip_Click

            btnOpenUrl.Location = New Point(766, 46)
            btnOpenUrl.Size = New Size(60, 27)
            btnOpenUrl.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            btnOpenUrl.Text = "開く"
            btnOpenUrl.UseVisualStyleBackColor = True
            AddHandler btnOpenUrl.Click, AddressOf btnOpenUrl_Click

            lblPassword.Location = New Point(12, 86)
            lblPassword.Size = New Size(84, 22)
            lblPassword.Text = "パスワード:"

            txtPassword.Location = New Point(100, 83)
            txtPassword.Size = New Size(170, 23)
            txtPassword.PlaceholderText = "任意（未設定時は空欄）"

            lblExpiry.Location = New Point(284, 86)
            lblExpiry.Size = New Size(66, 22)
            lblExpiry.Text = "保持期限:"

            txtExpiry.Location = New Point(354, 83)
            txtExpiry.Size = New Size(192, 23)
            txtExpiry.PlaceholderText = "例: 2026/05/01 または 7日"

            btnSaveRow.Location = New Point(556, 80)
            btnSaveRow.Size = New Size(196, 30)
            btnSaveRow.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            btnSaveRow.BackColor = Color.FromArgb(15, 118, 110)
            btnSaveRow.ForeColor = Color.White
            btnSaveRow.FlatStyle = FlatStyle.Flat
            btnSaveRow.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point)
            btnSaveRow.Text = "このフォルダを保存"
            AddHandler btnSaveRow.Click, AddressOf btnSaveRow_Click

            btnCopyUrl.Location = New Point(758, 80)
            btnCopyUrl.Size = New Size(68, 30)
            btnCopyUrl.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            btnCopyUrl.Text = "コピー"
            btnCopyUrl.UseVisualStyleBackColor = True
            AddHandler btnCopyUrl.Click, AddressOf btnCopyUrl_Click

            lblHint.Location = New Point(12, 120)
            lblHint.Size = New Size(814, 38)
            lblHint.Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            lblHint.ForeColor = Color.FromArgb(71, 85, 105)
            lblHint.Text = "ヒント：URLと一緒にパスワードや期限が含まれるテキストをコピーした場合も自動で抽出します。" & ControlChars.CrLf &
                           "複数フォルダがある場合は、1件保存されるごとに次の未登録フォルダへ自動選択が移動します。"

            grpEdit.Controls.Add(lblTargetSelected)
            grpEdit.Controls.Add(lblUrl)
            grpEdit.Controls.Add(txtUrl)
            grpEdit.Controls.Add(btnPasteClip)
            grpEdit.Controls.Add(btnOpenUrl)
            grpEdit.Controls.Add(lblPassword)
            grpEdit.Controls.Add(txtPassword)
            grpEdit.Controls.Add(lblExpiry)
            grpEdit.Controls.Add(txtExpiry)
            grpEdit.Controls.Add(btnSaveRow)
            grpEdit.Controls.Add(btnCopyUrl)
            grpEdit.Controls.Add(lblHint)

            ' Footer
            btnOpenComposer.Location = New Point(564, 516)
            btnOpenComposer.Size = New Size(188, 36)
            btnOpenComposer.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            btnOpenComposer.BackColor = Color.FromArgb(15, 118, 110)
            btnOpenComposer.ForeColor = Color.White
            btnOpenComposer.FlatStyle = FlatStyle.Flat
            btnOpenComposer.Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point)
            btnOpenComposer.Text = "メッセージ作成へ進む"
            AddHandler btnOpenComposer.Click, AddressOf btnOpenComposer_Click

            btnClose.Location = New Point(760, 516)
            btnClose.Size = New Size(94, 36)
            btnClose.Anchor = AnchorStyles.Bottom Or AnchorStyles.Right
            btnClose.Text = "閉じる"
            btnClose.UseVisualStyleBackColor = True
            AddHandler btnClose.Click, Sub(s, ev) Me.Close()

            Me.Controls.Add(btnClose)
            Me.Controls.Add(btnOpenComposer)
            Me.Controls.Add(grpEdit)
            Me.Controls.Add(lvTargets)
            Me.Controls.Add(pnlBanner)
            Me.Controls.Add(chkAutoCapture)
            Me.Controls.Add(btnOpenFolderOnly)
            Me.Controls.Add(btnOpenWebOnly)
            Me.Controls.Add(btnOpenBoth)
            Me.Controls.Add(pnlHeader)
        End Sub

        ''' <summary>
        ''' 対象・項目について読み込み、画面または内部状態へ反映する（写真情報.txt を操作）。
        ''' </summary>
        Private Function LoadTargetItem(folderPath As String) As TargetItem
            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(folderPath, _cfg)
            Dim readDir As String = folderPath
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso File.Exists(Path.Combine(pair.DevFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.DevFolder
                ElseIf Not String.IsNullOrWhiteSpace(pair.TargetFolder) AndAlso File.Exists(Path.Combine(pair.TargetFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.TargetFolder
                ElseIf Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso File.Exists(Path.Combine(pair.ImportFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readDir = pair.ImportFolder
                End If
            End If

            Dim doc As PhotoInfoDocument = PhotoInfoService.Read(readDir)
            Return New TargetItem() With {
                .FolderPath = folderPath,
                .FolderName = Path.GetFileName(folderPath.TrimEnd("\"c)),
                .PhotoInfo = doc
            }
        End Function

        ''' <summary>
        ''' PicolinAssistDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub Dialog_Load(sender As Object, e As EventArgs)
            btnOpenComposer.Visible = ShowOpenComposerButton
            If Not ShowOpenComposerButton Then
                btnClose.Location = New Point(760, 516)
            End If

            _lastSeenClipboard = ReadClipboardTextSafe()
            RefreshListView(selectFirstUncaptured:=True)
            If chkAutoCapture.Checked Then
                _clipTimer.Start()
            End If
        End Sub

        ''' <summary>
        ''' PicolinAssistDialog 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub Dialog_FormClosing(sender As Object, e As FormClosingEventArgs)
            _clipTimer.Stop()
            _clipTimer.Dispose()
            If _savedAny Then
                Me.DialogResult = DialogResult.OK
            End If
        End Sub

        ''' <summary>
        ''' クリップボード・文字列・安全についてデータを読み取る（クリップボード操作を行う）。
        ''' </summary>
        Private Function ReadClipboardTextSafe() As String
            Try
                If Clipboard.ContainsText() Then
                    Return If(Clipboard.GetText(), "")
                End If
            Catch
            End Try
            Return ""
        End Function

        ''' <summary>
        ''' 一覧・表示について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshListView(Optional selectFirstUncaptured As Boolean = False, Optional preserveIndex As Integer = -1)
            Dim prevUpdating As Boolean = _isUpdatingUi
            _isUpdatingUi = True
            lvTargets.BeginUpdate()
            Try
                lvTargets.Items.Clear()
                Dim firstUncapturedIdx As Integer = -1

                For i As Integer = 0 To _items.Count - 1
                    Dim it As TargetItem = _items(i)
                    Dim lvi As New ListViewItem(it.FolderName) With {.Tag = it}
                    Dim summary As String = BuildModelSummary(it.PhotoInfo)
                    lvi.SubItems.Add(summary)

                    Dim expDt As DateTime? = Nothing
                    Dim st As MessageTemplateService.GigaFileLinkState = PicolinService.EvaluatePicolinStatus(it.PhotoInfo, expDt)
                    lvi.SubItems.Add(PicolinService.FormatPicolinStatusBadge(it.PhotoInfo))
                    lvi.SubItems.Add(If(it.PhotoInfo.PicolinLink, "").Replace(ControlChars.CrLf, " / "))
                    lvi.SubItems.Add(If(it.PhotoInfo.PicolinPassword, ""))
                    lvi.SubItems.Add(If(it.PhotoInfo.PicolinExpiry, ""))

                    If st = MessageTemplateService.GigaFileLinkState.Valid Then
                        lvi.ForeColor = Color.FromArgb(6, 95, 70)
                    ElseIf st = MessageTemplateService.GigaFileLinkState.Expired Then
                        lvi.ForeColor = Color.FromArgb(185, 28, 28)
                        If firstUncapturedIdx < 0 Then firstUncapturedIdx = i
                    Else
                        lvi.ForeColor = Color.FromArgb(30, 41, 59)
                        If firstUncapturedIdx < 0 Then firstUncapturedIdx = i
                    End If

                    lvTargets.Items.Add(lvi)
                Next

                If lvTargets.Items.Count > 0 Then
                    Dim selIdx As Integer = 0
                    If selectFirstUncaptured AndAlso firstUncapturedIdx >= 0 Then
                        selIdx = firstUncapturedIdx
                    ElseIf preserveIndex >= 0 AndAlso preserveIndex < lvTargets.Items.Count Then
                        selIdx = preserveIndex
                    End If
                    lvTargets.Items(selIdx).Selected = True
                    lvTargets.Items(selIdx).EnsureVisible()
                End If
            Finally
                lvTargets.EndUpdate()
                _isUpdatingUi = prevUpdating
            End Try

            LoadSelectedItemToEditor()
        End Sub

        ''' <summary>
        ''' モデル（被写体）・サマリーについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildModelSummary(doc As PhotoInfoDocument) As String
            If doc Is Nothing OrElse doc.Persons Is Nothing OrElse doc.Persons.Count = 0 Then Return ""
            Dim parts As New List(Of String)()
            For Each p In doc.Persons
                If p Is Nothing Then Continue For
                Dim nm As String = If(p.Name, "").Trim()
                Dim cs As String = If(p.CostumeOrChar, "").Trim()
                If Not String.IsNullOrWhiteSpace(nm) AndAlso Not String.IsNullOrWhiteSpace(cs) Then
                    parts.Add(nm & "（" & cs & "）")
                ElseIf Not String.IsNullOrWhiteSpace(nm) Then
                    parts.Add(nm)
                ElseIf Not String.IsNullOrWhiteSpace(cs) Then
                    parts.Add(cs)
                End If
            Next
            Return String.Join(" / ", parts)
        End Function

        ''' <summary>
        ''' 選択中項目・項目について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedItem() As TargetItem
            If lvTargets.SelectedItems.Count > 0 Then
                Return TryCast(lvTargets.SelectedItems(0).Tag, TargetItem)
            End If
            If _items.Count > 0 Then Return _items(0)
            Return Nothing
        End Function

        ''' <summary>
        ''' 選択中項目・インデックスについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedIndex() As Integer
            If lvTargets.SelectedItems.Count > 0 Then
                Return lvTargets.SelectedItems(0).Index
            End If
            Return If(_items.Count > 0, 0, -1)
        End Function

        ''' <summary>
        ''' 選択中項目・項目・エディタについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadSelectedItemToEditor()
            Dim it As TargetItem = GetSelectedItem()
            If it Is Nothing Then
                lblTargetSelected.Text = "対象: （フォルダなし）"
                txtUrl.Text = ""
                txtPassword.Text = ""
                txtExpiry.Text = ""
                btnSaveRow.Enabled = False
                Return
            End If

            lblTargetSelected.Text = String.Format("対象フォルダ: {0}  ({1})", it.FolderName, it.FolderPath)
            txtUrl.Text = If(it.PhotoInfo.PicolinLink, "")
            txtPassword.Text = If(it.PhotoInfo.PicolinPassword, "")
            txtExpiry.Text = If(it.PhotoInfo.PicolinExpiry, "")
            btnSaveRow.Enabled = True
        End Sub

        ''' <summary>
        ''' Targets（lvTargets）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvTargets_SelectedIndexChanged(sender As Object, e As EventArgs)
            If _isUpdatingUi Then Return
            LoadSelectedItemToEditor()
        End Sub

        ''' <summary>
        ''' 自動・Capture（chkAutoCapture）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkAutoCapture_CheckedChanged(sender As Object, e As EventArgs)
            If chkAutoCapture.Checked Then
                _lastSeenClipboard = ReadClipboardTextSafe()
                _clipTimer.Start()
                chkAutoCapture.ForeColor = Color.FromArgb(4, 120, 87)
                SetBanner("自動取込待機中：Picolin で共有URLをコピーすると、選択中のフォルダへ自動で保存されます。", isSuccess:=False)
            Else
                _clipTimer.Stop()
                chkAutoCapture.ForeColor = Color.FromArgb(100, 116, 139)
                SetBanner("自動取込は一時停止中です（手動貼り付けまたは「クリップボード取込」ボタンで登録できます）。", isSuccess:=False, isMuted:=True)
            End If
        End Sub

        ''' <summary>
        ''' バナーについて対象の値を設定する。
        ''' </summary>
        Private Sub SetBanner(message As String, isSuccess As Boolean, Optional isMuted As Boolean = False)
            lblBanner.Text = message
            If isSuccess Then
                pnlBanner.BackColor = Color.FromArgb(209, 250, 229)
                lblBanner.ForeColor = Color.FromArgb(4, 120, 87)
            ElseIf isMuted Then
                pnlBanner.BackColor = Color.FromArgb(241, 245, 249)
                lblBanner.ForeColor = Color.FromArgb(71, 85, 105)
            Else
                pnlBanner.BackColor = Color.FromArgb(236, 253, 245)
                lblBanner.ForeColor = Color.FromArgb(6, 95, 70)
            End If
        End Sub

        ''' <summary>
        ''' Clip・タイマー（ClipTimer）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Sub ClipTimer_Tick(sender As Object, e As EventArgs)
            If _isProcessingClip OrElse Not chkAutoCapture.Checked Then Return
            Dim clipText As String = ReadClipboardTextSafe()
            If String.IsNullOrWhiteSpace(clipText) Then Return
            If String.Equals(clipText, _lastSeenClipboard, StringComparison.Ordinal) Then Return

            Dim parsed As PicolinClipboardParseResult = PicolinService.TryParseClipboardText(clipText)
            If Not parsed.Matched Then Return

            _lastSeenClipboard = clipText
            _isProcessingClip = True
            Try
                ApplyParsedClipboardAndSave(parsed, isAutoCapture:=True)
            Finally
                _isProcessingClip = False
            End Try
        End Sub

        ''' <summary>
        ''' Parsed・クリップボード・Saveについて設定や変更内容を反映・適用する（エラー時はログ記録）。
        ''' </summary>
        Private Sub ApplyParsedClipboardAndSave(parsed As PicolinClipboardParseResult, isAutoCapture As Boolean)
            Dim it As TargetItem = GetSelectedItem()
            If it Is Nothing Then Return
            Dim curIdx As Integer = GetSelectedIndex()

            Dim effectivePw As String = If(Not String.IsNullOrWhiteSpace(parsed.Password), parsed.Password, txtPassword.Text.Trim())
            Dim effectiveExp As String = If(Not String.IsNullOrWhiteSpace(parsed.ExpiryText), parsed.ExpiryText, txtExpiry.Text.Trim())

            Try
                Dim savedDoc As PhotoInfoDocument = PicolinService.SavePicolinInfoForFolder(
                    it.FolderPath, parsed.Url, effectivePw, effectiveExp, _cfg)
                it.PhotoInfo = savedDoc
                _savedAny = True
                _lastSavedDoc = savedDoc
                AppLogger.Write("PicolinAssistDialog", String.Format("Picolin URL保存 ({0}): Folder={1}, Url={2}", If(isAutoCapture, "自動取込", "手動取込"), it.FolderName, parsed.Url), "INFO")

                Dim nextUncaptured As Integer = FindNextUncapturedIndex(curIdx)
                If nextUncaptured >= 0 AndAlso nextUncaptured <> curIdx Then
                    RefreshListView(selectFirstUncaptured:=False, preserveIndex:=nextUncaptured)
                    SetBanner(String.Format("自動保存完了：{0} → 次の未登録フォルダ「{1}」へ移動しました。", it.FolderName, _items(nextUncaptured).FolderName), isSuccess:=True)
                Else
                    RefreshListView(selectFirstUncaptured:=False, preserveIndex:=curIdx)
                    SetBanner(String.Format("保存完了：{0} の Picolin リンクを写真情報.txt・SQLiteへ保存しました。", it.FolderName), isSuccess:=True)
                End If
            Catch ex As Exception
                AppLogger.WriteError("PicolinAssistDialog", ex, "ApplyParsedClipboardAndSave")
                SetBanner("保存エラー：" & ex.Message, isSuccess:=False, isMuted:=True)
            End Try
        End Sub

        ''' <summary>
        ''' 次・Uncaptured・インデックスが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Function FindNextUncapturedIndex(currentIndex As Integer) As Integer
            If _items.Count <= 1 Then Return -1
            For offset As Integer = 1 To _items.Count - 1
                Dim idx As Integer = (currentIndex + offset) Mod _items.Count
                Dim expDt As DateTime? = Nothing
                Dim st As MessageTemplateService.GigaFileLinkState = PicolinService.EvaluatePicolinStatus(_items(idx).PhotoInfo, expDt)
                If st <> MessageTemplateService.GigaFileLinkState.Valid Then
                    Return idx
                End If
            Next
            Return -1
        End Function

        ''' <summary>
        ''' Open・Both（btnOpenBoth）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenBoth_Click(sender As Object, e As EventArgs)
            Try
                Dim paths As List(Of String) = _items.Select(Function(x) x.FolderPath).ToList()
                Dim openedCnt As Integer = PicolinService.OpenPicolinAndFolders(paths)
                SetBanner(String.Format("Picolin とフォルダ（{0}箇所）を開きました。ドラッグ＆ドロップ後、共有URLをコピーすると自動保存されます。", openedCnt), isSuccess:=False)
            Catch ex As Exception
                MessageBox.Show(Me, "Picolin またはフォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Open・Web・Only（btnOpenWebOnly）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenWebOnly_Click(sender As Object, e As EventArgs)
            Try
                PicolinService.OpenPicolinInBrowser()
                SetBanner("ブラウザで Picolin を開きました。共有URLをコピーすると自動取込されます。", isSuccess:=False)
            Catch ex As Exception
                MessageBox.Show(Me, "Picolin を開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Open・フォルダ・Only（btnOpenFolderOnly）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenFolderOnly_Click(sender As Object, e As EventArgs)
            Dim it As TargetItem = GetSelectedItem()
            If it Is Nothing OrElse Not Directory.Exists(it.FolderPath) Then Return
            Try
                PicolinService.OpenFoldersForDragDrop(New String() {it.FolderPath})
            Catch ex As Exception
                MessageBox.Show(Me, "フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 貼り付け・Clip（btnPasteClip）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnPasteClip_Click(sender As Object, e As EventArgs)
            Dim clipText As String = ReadClipboardTextSafe()
            If String.IsNullOrWhiteSpace(clipText) Then
                MessageBox.Show(Me, "クリップボードにテキストがありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim parsed As PicolinClipboardParseResult = PicolinService.TryParseClipboardText(clipText)
            If parsed.Matched Then
                _lastSeenClipboard = clipText
                ApplyParsedClipboardAndSave(parsed, isAutoCapture:=False)
            Else
                MessageBox.Show(Me,
                    "クリップボード内に有効な Picolin 共有URL（https://picolin.jp/...）が見つかりませんでした。" & ControlChars.CrLf &
                    "手動で URL 欄へ貼り付けて「このフォルダを保存」を押すこともできます。",
                    "Picolin URL未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        End Sub

        ''' <summary>
        ''' Save・行（btnSaveRow）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnSaveRow_Click(sender As Object, e As EventArgs)
            Dim it As TargetItem = GetSelectedItem()
            If it Is Nothing Then Return
            Dim curIdx As Integer = GetSelectedIndex()

            Dim urlVal As String = txtUrl.Text.Trim()
            Dim pwVal As String = txtPassword.Text.Trim()
            Dim expVal As String = txtExpiry.Text.Trim()

            Try
                Dim savedDoc As PhotoInfoDocument = PicolinService.SavePicolinInfoForFolder(
                    it.FolderPath, urlVal, pwVal, expVal, _cfg)
                it.PhotoInfo = savedDoc
                _savedAny = True
                _lastSavedDoc = savedDoc
                RefreshListView(selectFirstUncaptured:=False, preserveIndex:=curIdx)
                SetBanner(String.Format("保存完了：{0} の Picolin 情報を保存しました。", it.FolderName), isSuccess:=True)
            Catch ex As Exception
                AppLogger.WriteError("PicolinAssistDialog", ex, "btnSaveRow_Click")
                MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Open・URL（btnOpenUrl）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenUrl_Click(sender As Object, e As EventArgs)
            Dim raw As String = txtUrl.Text.Trim()
            If String.IsNullOrWhiteSpace(raw) Then
                MessageBox.Show(Me, "Picolin URL が入力されていません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim firstLine As String = raw.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
            If String.IsNullOrWhiteSpace(firstLine) Then Return
            Try
                PicolinService.OpenPicolinInBrowser(firstLine.Trim())
            Catch ex As Exception
                MessageBox.Show(Me, "URL を開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Copy・URL（btnCopyUrl）のクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub btnCopyUrl_Click(sender As Object, e As EventArgs)
            Dim u As String = txtUrl.Text.Trim()
            If String.IsNullOrWhiteSpace(u) Then Return
            Try
                _lastSeenClipboard = u
                Clipboard.SetText(u)
                SetBanner("Picolin URL をクリップボードへコピーしました。", isSuccess:=True)
            Catch ex As Exception
                MessageBox.Show(Me, "コピーに失敗しました: " & ex.Message, "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Open・送付メッセージ作成（btnOpenComposer）のクリック時イベントを処理する（MessageComposerForm を開く）。
        ''' </summary>
        Private Sub btnOpenComposer_Click(sender As Object, e As EventArgs)
            Dim folders As List(Of String) = _items.Select(Function(x) x.FolderPath).ToList()
            If folders.Count = 0 Then Return

            Dim cur As TargetItem = GetSelectedItem()
            Dim pw As String = If(cur IsNot Nothing AndAlso cur.PhotoInfo IsNot Nothing, If(cur.PhotoInfo.PicolinPassword, "").Trim(), "")
            Dim exp As String = If(cur IsNot Nothing AndAlso cur.PhotoInfo IsNot Nothing, If(cur.PhotoInfo.PicolinExpiry, "").Trim(), "")

            _clipTimer.Stop()
            Try
                If OnOpenMessageComposer IsNot Nothing Then
                    OnOpenMessageComposer.Invoke(folders, "Picolin", pw, exp)
                Else
                    Using compDlg As New MessageComposerForm(folders, _cfg, "Picolin", pw, exp)
                        compDlg.ShowDialog(Me)
                    End Using
                End If
            Finally
                If Not IsDisposed AndAlso chkAutoCapture.Checked Then
                    _lastSeenClipboard = ReadClipboardTextSafe()
                    _clipTimer.Start()
                End If
            End Try
        End Sub
    End Class

End Namespace
