Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class MessageComposerForm

        Private Class RecipientCandidate
            Public Property Name As String = ""
            Public Property XAccount As String = ""
            Public Property Display As String = ""

            Public Overrides Function ToString() As String
                Return Display
            End Function
        End Class

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _folderPaths As List(Of String)
        Private ReadOnly _preferredLinkType As String = ""
        Private ReadOnly _overrideDlPassword As String = ""
        Private ReadOnly _overrideExpiryText As String = ""
        Private ReadOnly _initialRecipientIndex As Integer = 0
        Private _store As MessageTemplateStore
        Private ReadOnly _records As New List(Of ComposerFolderRecord)()
        Private ReadOnly _recipients As New List(Of RecipientCandidate)()
        Private _isInitialized As Boolean = False
        Private _isUpdatingUi As Boolean = False
        Private _userSelectedTemplateManually As Boolean = False
        Private _lastAutoSelectedCategory As String = ""

        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _folderPaths = New List(Of String)()
            InitializeComponent()
            _isInitialized = True
        End Sub

        Public Sub New(folderPaths As List(Of String), cfg As AppConfig, Optional preferredLinkType As String = "", Optional overrideDlPassword As String = "", Optional overrideExpiryText As String = "", Optional initialRecipientIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _folderPaths = If(folderPaths, New List(Of String)())
            _preferredLinkType = If(preferredLinkType, "").Trim()
            _overrideDlPassword = If(overrideDlPassword, "").Trim()
            _overrideExpiryText = If(overrideExpiryText, "").Trim()
            _initialRecipientIndex = Math.Max(0, initialRecipientIndex)
            InitializeComponent()
            _isInitialized = True
        End Sub

        Private Sub MessageComposerForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            _isUpdatingUi = True
            Try
                LoadFolderRecords()
                ApplySelectedRecipientToFoldersAndFields()
                ApplyInitialLinkTypeSelection()
                Dim activeCat As String = GetActiveCategory()
                LoadTemplatesAndPresets(activeCat)
                UpdateLinkTypeUi()
                txtMessage.Text = ""
                If Not String.IsNullOrWhiteSpace(activeCat) Then
                    lblStatusMsg.Text = String.Format("撮影区分「{0}」に合わせてテンプレートを自動選択しました（変更可）。", activeCat)
                End If
            Finally
                _isUpdatingUi = False
            End Try
        End Sub

        Private Function GetActiveCategory() As String
            For Each rec In _records
                If rec.Selected AndAlso rec.PhotoInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.Category) Then
                    Return rec.PhotoInfo.Category.Trim()
                End If
            Next
            For Each rec In _records
                If rec.PhotoInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.Category) Then
                    Return rec.PhotoInfo.Category.Trim()
                End If
            Next
            Return ""
        End Function

        Private Sub ApplyInitialLinkTypeSelection()
            If String.Equals(_preferredLinkType, "GigaFile", StringComparison.OrdinalIgnoreCase) Then
                rdoGiga.Checked = True
                Return
            ElseIf String.Equals(_preferredLinkType, "MEGA", StringComparison.OrdinalIgnoreCase) Then
                rdoMega.Checked = True
                Return
            End If

            Dim hasAnyGiga As Boolean = _records.Any(Function(r) r.Selected AndAlso r.PhotoInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(r.PhotoInfo.GigaFileLink))
            If hasAnyGiga Then
                rdoGiga.Checked = True
            Else
                rdoMega.Checked = True
            End If
        End Sub

        Private Sub LoadTemplatesAndPresets(Optional targetCategory As String = "")
            _store = MessageTemplateService.LoadStore(_cfg.MessageTemplatesPath)

            cmbTemplate.Items.Clear()
            If _store.Templates.Count = 0 Then
                cmbTemplate.Items.Add("（テンプレート未登録：右上の「定型文設定」から追加）")
                cmbTemplate.SelectedIndex = 0
            Else
                Dim defTpl As MessageTemplateItem = MessageTemplateService.SelectDefaultTemplateForCategory(_store, targetCategory)
                Dim selIdx As Integer = 0
                For i As Integer = 0 To _store.Templates.Count - 1
                    Dim t As MessageTemplateItem = _store.Templates(i)
                    Dim catLabel As String = MessageTemplateService.NormalizeTemplateCategory(t.Category)
                    Dim defTag As String = If(t.IsDefault, " ★既定", "")
                    cmbTemplate.Items.Add("[" & catLabel & "] " & t.Name & defTag)
                    If defTpl IsNot Nothing AndAlso (Object.ReferenceEquals(t, defTpl) OrElse String.Equals(t.Id, defTpl.Id, StringComparison.OrdinalIgnoreCase)) Then
                        selIdx = i
                    End If
                Next
                cmbTemplate.SelectedIndex = selIdx
                _lastAutoSelectedCategory = If(targetCategory, "").Trim()
            End If

            cmbMegaComment.Items.Clear()
            Dim megaDefIdx As Integer = 0
            For i As Integer = 0 To _store.MegaCommentPresets.Count - 1
                cmbMegaComment.Items.Add(_store.MegaCommentPresets(i).Name)
                If String.Equals(_store.MegaCommentPresets(i).Id, _store.DefaultMegaCommentId, StringComparison.OrdinalIgnoreCase) Then
                    megaDefIdx = i
                End If
            Next
            If cmbMegaComment.Items.Count > 0 Then cmbMegaComment.SelectedIndex = megaDefIdx
            cmbMegaComment.Enabled = rdoMega.Checked
        End Sub

        Private Sub AutoSelectTemplateForCategory(category As String)
            If _store Is Nothing OrElse _store.Templates Is Nothing OrElse _store.Templates.Count = 0 Then Return
            Dim defTpl As MessageTemplateItem = MessageTemplateService.SelectDefaultTemplateForCategory(_store, category)
            If defTpl Is Nothing Then Return
            For i As Integer = 0 To _store.Templates.Count - 1
                If Object.ReferenceEquals(_store.Templates(i), defTpl) OrElse String.Equals(_store.Templates(i).Id, defTpl.Id, StringComparison.OrdinalIgnoreCase) Then
                    If i < cmbTemplate.Items.Count Then
                        Dim prevUpdating As Boolean = _isUpdatingUi
                        _isUpdatingUi = True
                        Try
                            cmbTemplate.SelectedIndex = i
                        Finally
                            _isUpdatingUi = prevUpdating
                        End Try
                    End If
                    _lastAutoSelectedCategory = If(category, "").Trim()
                    Exit For
                End If
            Next
        End Sub

        Private Sub LoadFolderRecords()
            _records.Clear()
            _recipients.Clear()
            Dim seenKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each f In _folderPaths
                If String.IsNullOrWhiteSpace(f) OrElse Not Directory.Exists(f) Then Continue For
                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(f, _cfg)
                Dim infoDir As String = f
                For Each candDir In New String() {pair.DevFolder, pair.TargetFolder, pair.ImportFolder}
                    If Not String.IsNullOrWhiteSpace(candDir) AndAlso File.Exists(Path.Combine(candDir, PhotoInfoService.PhotoInfoFileName)) Then
                        infoDir = candDir
                        Exit For
                    End If
                Next
                Dim doc As PhotoInfoDocument = PhotoInfoService.Read(infoDir)

                ' PS版と同様に scene.txt からイベント名・撮影区分を自動補完
                Dim sc As SceneDocument = SceneService.ResolveForFolder(infoDir)
                If sc Is Nothing AndAlso Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then
                    sc = SceneService.ResolveForFolder(pair.ImportFolder)
                End If
                If sc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                    doc.EventName = sc.EventName.Trim()
                    If Not String.IsNullOrWhiteSpace(sc.Category) Then
                        doc.Category = sc.Category.Trim()
                    End If
                End If
                If String.IsNullOrWhiteSpace(doc.ShootDate) AndAlso Not String.IsNullOrWhiteSpace(pair.DateFolderName) Then
                    doc.ShootDate = pair.DateFolderName
                End If

                Dim rec As New ComposerFolderRecord() With {
                    .FolderPath = infoDir,
                    .FolderName = Path.GetFileName(infoDir.TrimEnd("\"c)),
                    .PhotoInfo = doc,
                    .Selected = True
                }
                _records.Add(rec)
                For Each p In doc.Persons
                    Dim cleanName As String = If(p.Name, "").Trim()
                    Dim normX As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                    If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then Continue For

                    Dim key As String = If(Not String.IsNullOrWhiteSpace(normX), "X:" & normX, "N:" & cleanName)
                    If seenKeys.Add(key) Then
                        Dim disp As String
                        If Not String.IsNullOrWhiteSpace(cleanName) AndAlso Not String.IsNullOrWhiteSpace(normX) Then
                            disp = cleanName & " (" & normX & ")"
                        ElseIf Not String.IsNullOrWhiteSpace(cleanName) Then
                            disp = cleanName
                        Else
                            disp = normX
                        End If
                        _recipients.Add(New RecipientCandidate() With {
                            .Name = cleanName,
                            .XAccount = normX,
                            .Display = disp
                        })
                    End If
                Next
            Next

            If _recipients.Count = 0 Then
                _recipients.Add(New RecipientCandidate() With {
                    .Name = "",
                    .XAccount = "",
                    .Display = "（モデル未登録）"
                })
            End If

            cmbRecipient.Items.Clear()
            For Each r In _recipients
                cmbRecipient.Items.Add(r)
            Next
            If cmbRecipient.Items.Count > 0 Then
                cmbRecipient.SelectedIndex = Math.Min(_initialRecipientIndex, cmbRecipient.Items.Count - 1)
            End If

            RefreshFolderListView()
        End Sub

        Private Function GetSelectedRecipient() As RecipientCandidate
            Dim sel As RecipientCandidate = TryCast(cmbRecipient.SelectedItem, RecipientCandidate)
            If sel IsNot Nothing Then Return sel
            If cmbRecipient.SelectedIndex >= 0 AndAlso cmbRecipient.SelectedIndex < _recipients.Count Then
                Return _recipients(cmbRecipient.SelectedIndex)
            End If
            Return Nothing
        End Function

        Private Shared Function FolderMatchesRecipient(rec As ComposerFolderRecord, target As RecipientCandidate) As Boolean
            If rec Is Nothing OrElse rec.PhotoInfo Is Nothing OrElse target Is Nothing Then Return False
            Dim targetX As String = PhotoInfoService.NormalizeXAccount(target.XAccount)
            Dim targetName As String = If(target.Name, "").Trim()
            If String.IsNullOrWhiteSpace(targetX) AndAlso String.IsNullOrWhiteSpace(targetName) Then Return True

            For Each p In rec.PhotoInfo.Persons
                Dim px As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                Dim pn As String = If(p.Name, "").Trim()
                If Not String.IsNullOrWhiteSpace(targetX) AndAlso Not String.IsNullOrWhiteSpace(px) Then
                    If String.Equals(targetX, px, StringComparison.OrdinalIgnoreCase) Then Return True
                ElseIf Not String.IsNullOrWhiteSpace(targetName) AndAlso Not String.IsNullOrWhiteSpace(pn) Then
                    If String.Equals(targetName, pn, StringComparison.OrdinalIgnoreCase) Then Return True
                End If
            Next
            Return False
        End Function

        Private Sub ApplySelectedRecipientToFoldersAndFields()
            Dim sel As RecipientCandidate = GetSelectedRecipient()

            If _records.Count > 0 Then
                Dim anyMatched As Boolean = False
                If sel IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(sel.Name) OrElse Not String.IsNullOrWhiteSpace(sel.XAccount)) Then
                    For Each rec In _records
                        If FolderMatchesRecipient(rec, sel) Then
                            anyMatched = True
                            Exit For
                        End If
                    Next
                End If

                For Each rec In _records
                    rec.Selected = If(anyMatched, FolderMatchesRecipient(rec, sel), True)
                Next
            End If

            RefreshFolderListView()

            Dim foundPw As String = _overrideDlPassword
            Dim foundExp As String = If(Not String.IsNullOrWhiteSpace(_overrideExpiryText), MessageTemplateService.FormatGigaFileExpiryText(_overrideExpiryText), "")
            For Each rec In _records
                If Not rec.Selected Then Continue For
                If String.IsNullOrWhiteSpace(foundPw) AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.DlPassword) Then
                    foundPw = rec.PhotoInfo.DlPassword
                End If
                If String.IsNullOrWhiteSpace(foundExp) AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.GigaFileExpiry) Then
                    foundExp = MessageTemplateService.FormatGigaFileExpiryText(rec.PhotoInfo.GigaFileExpiry)
                End If
            Next
            txtDlPw.Text = foundPw
            txtExpiry.Text = foundExp
        End Sub

        Private Sub RefreshFolderListView()
            Dim prevUpdating As Boolean = _isUpdatingUi
            _isUpdatingUi = True
            lvFolders.BeginUpdate()
            Try
                lvFolders.Items.Clear()
                For Each rec In _records
                    Dim lvi As New ListViewItem(rec.FolderName) With {.Tag = rec, .Checked = rec.Selected}
                    Dim catLabel As String = If(String.IsNullOrWhiteSpace(rec.PhotoInfo.Category), "未設定", rec.PhotoInfo.Category.Trim())
                    Dim populatedCount As Integer = Enumerable.Count(rec.PhotoInfo.Persons, Function(p) p IsNot Nothing AndAlso
                        (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar)))
                    lvi.SubItems.Add(String.Format("{0} / {1}名", catLabel, populatedCount))
                    lvi.SubItems.Add(String.Join(" / ", rec.PhotoInfo.Persons.Select(Function(p) p.CostumeOrChar).Where(Function(s) Not String.IsNullOrWhiteSpace(s))))
                    lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.PhotoInfo.GigaFileLink), "未設定", "あり"))
                    lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.PhotoInfo.MegaLink), "未取得", "取得済"))
                    lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.PhotoInfo.SentStatus), "未送付", rec.PhotoInfo.SentStatus))
                    lvFolders.Items.Add(lvi)
                Next
            Finally
                lvFolders.EndUpdate()
                _isUpdatingUi = prevUpdating
            End Try
        End Sub

        Private Function CollectCheckedRecords() As List(Of ComposerFolderRecord)
            Dim checkedRecords As New List(Of ComposerFolderRecord)()
            For Each lvi As ListViewItem In lvFolders.Items
                Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                If rec IsNot Nothing Then
                    rec.Selected = lvi.Checked
                    If lvi.Checked Then checkedRecords.Add(rec)
                End If
            Next
            Return checkedRecords
        End Function

        Private Sub RenderMessageForRecords(checkedRecords As List(Of ComposerFolderRecord))
            Dim recipientName As String = ""
            Dim recipientX As String = ""
            Dim sel As RecipientCandidate = GetSelectedRecipient()
            If sel IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(sel.Name) OrElse Not String.IsNullOrWhiteSpace(sel.XAccount)) Then
                recipientName = sel.Name
                recipientX = sel.XAccount
            ElseIf checkedRecords.Count > 0 AndAlso checkedRecords(0).PhotoInfo.Persons.Count > 0 Then
                recipientName = checkedRecords(0).PhotoInfo.Persons(0).Name
                recipientX = checkedRecords(0).PhotoInfo.Persons(0).XAccount
            End If

            Dim tplBody As String = ""
            If _store IsNot Nothing AndAlso _store.Templates IsNot Nothing AndAlso cmbTemplate.SelectedIndex >= 0 AndAlso cmbTemplate.SelectedIndex < _store.Templates.Count Then
                tplBody = _store.Templates(cmbTemplate.SelectedIndex).Body
            End If

            Dim megaCommentBody As String = ""
            If _store IsNot Nothing AndAlso _store.MegaCommentPresets IsNot Nothing AndAlso cmbMegaComment.SelectedIndex >= 0 AndAlso cmbMegaComment.SelectedIndex < _store.MegaCommentPresets.Count Then
                megaCommentBody = _store.MegaCommentPresets(cmbMegaComment.SelectedIndex).Body
            End If

            Dim useMega As Boolean = rdoMega.Checked
            txtMessage.Text = MessageTemplateService.BuildMessage(tplBody, recipientName, recipientX, checkedRecords, useMega, megaCommentBody, txtDlPw.Text, txtExpiry.Text)
        End Sub

        Private Sub UpdateLinkTypeUi()
            If rdoGiga Is Nothing OrElse rdoMega Is Nothing OrElse cmbMegaComment Is Nothing OrElse txtDlPw Is Nothing OrElse txtExpiry Is Nothing Then Return
            cmbMegaComment.Enabled = rdoMega.Checked
            txtDlPw.Enabled = rdoGiga.Checked
            txtExpiry.Enabled = rdoGiga.Checked
        End Sub

        Private Sub rdoLinkType_CheckedChanged(sender As Object, e As EventArgs) Handles rdoGiga.CheckedChanged, rdoMega.CheckedChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            UpdateLinkTypeUi()
        End Sub

        Private Sub cmbTemplate_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbTemplate.SelectedIndexChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            _userSelectedTemplateManually = True
            lblStatusMsg.Text = "テンプレートを変更しました。「メッセージを作成」ボタンを押すと反映されます。"
        End Sub

        Private Sub lvFolders_ItemChecked(sender As Object, e As ItemCheckedEventArgs) Handles lvFolders.ItemChecked
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            Dim rec As ComposerFolderRecord = TryCast(e.Item.Tag, ComposerFolderRecord)
            If rec IsNot Nothing Then rec.Selected = e.Item.Checked
            If Not _userSelectedTemplateManually Then
                Dim activeCat As String = GetActiveCategory()
                If Not String.IsNullOrWhiteSpace(activeCat) AndAlso Not String.Equals(activeCat, _lastAutoSelectedCategory, StringComparison.Ordinal) Then
                    AutoSelectTemplateForCategory(activeCat)
                    lblStatusMsg.Text = String.Format("撮影区分「{0}」に合わせてテンプレートを自動選択しました（変更可）。", activeCat)
                End If
            End If
        End Sub

        Private Sub cmbRecipient_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbRecipient.SelectedIndexChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            _isUpdatingUi = True
            Try
                Dim hadMessage As Boolean = Not String.IsNullOrWhiteSpace(txtMessage.Text)
                ApplySelectedRecipientToFoldersAndFields()
                ApplyInitialLinkTypeSelection()
                UpdateLinkTypeUi()
                If Not _userSelectedTemplateManually Then
                    AutoSelectTemplateForCategory(GetActiveCategory())
                End If
                If hadMessage Then
                    Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
                    If checkedRecords.Count > 0 Then
                        RenderMessageForRecords(checkedRecords)
                        lblStatusMsg.Text = "送信先の変更に合わせてメッセージを更新しました。"
                    Else
                        txtMessage.Text = ""
                        lblStatusMsg.Text = "送信先を変更しました。対象フォルダにチェックを入れて「メッセージを作成」を押してください。"
                    End If
                Else
                    lblStatusMsg.Text = "送信先を変更しました。「メッセージを作成」ボタンを押してください。"
                End If
            Finally
                _isUpdatingUi = False
            End Try
        End Sub

        Private Sub btnCreateMsg_Click(sender As Object, e As EventArgs) Handles btnCreateMsg.Click
            Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
            If checkedRecords.Count = 0 Then
                MessageBox.Show(Me, "出力対象のフォルダにチェックを入れてください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            If _store Is Nothing OrElse _store.Templates Is Nothing OrElse _store.Templates.Count = 0 Then
                If MessageBox.Show(Me, "メッセージ定型文がまだ登録されていません。設定画面を開いてテンプレートを作成しますか？", "テンプレート未登録", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
                    btnOpenTplSettings.PerformClick()
                End If
                Return
            End If

            Dim useMega As Boolean = rdoMega.Checked
            If useMega Then
                Dim missingMega As List(Of ComposerFolderRecord) = checkedRecords.Where(Function(r) String.IsNullOrWhiteSpace(r.PhotoInfo.MegaLink)).ToList()
                If missingMega.Count > 0 Then
                    Dim ans As DialogResult = MessageBox.Show(Me,
                        String.Format("MEGAリンク未取得のフォルダが {0} 件あります。今すぐMEGA共有リンクを取得しますか？", missingMega.Count),
                        "MEGAリンク取得確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If ans = DialogResult.Yes Then
                        For Each mRec In missingMega
                            Using dlg As New MegaProgressDialog(mRec.FolderPath, _cfg)
                                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.ExportResult IsNot Nothing AndAlso dlg.ExportResult.Success Then
                                    mRec.PhotoInfo.MegaLink = dlg.ExportResult.ShareUrl
                                    Try
                                        Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(mRec.FolderPath, _cfg)
                                        FolderPairService.SavePhotoInfoAndSyncLedger(mRec.PhotoInfo, pair, _cfg)
                                    Catch ex As Exception
                                        AppLogger.WriteError("MessageComposerForm", ex, "btnCreateMsg.SaveMega")
                                        MessageBox.Show(Me, "MEGAリンクの保存・台帳同期中にエラーが発生しました: " & ex.Message, "保存警告", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                    End Try
                                End If
                            End Using
                        Next
                        RefreshFolderListView()
                    End If
                End If
            End If

            RenderMessageForRecords(checkedRecords)
            lblStatusMsg.Text = "メッセージを生成しました。内容を確認しコピーしてください。"
        End Sub

        Private Sub btnOpenSelectedMega_Click(sender As Object, e As EventArgs) Handles btnOpenSelectedMega.Click
            Dim targetUrl As String = ""
            Dim targetLabel As String = ""

            If lvFolders.SelectedItems.Count > 0 Then
                Dim selRec As ComposerFolderRecord = TryCast(lvFolders.SelectedItems(0).Tag, ComposerFolderRecord)
                targetLabel = lvFolders.SelectedItems(0).Text
                If selRec IsNot Nothing Then targetUrl = If(selRec.PhotoInfo.MegaLink, "").Trim()
                If String.IsNullOrWhiteSpace(targetUrl) Then
                    MessageBox.Show(Me, String.Format("選択中のフォルダ「{0}」にはMEGAリンクが設定されていません。", targetLabel), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
            Else
                For Each lvi As ListViewItem In lvFolders.Items
                    If lvi.Checked Then
                        Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                        If rec IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.MegaLink) Then
                            targetUrl = rec.PhotoInfo.MegaLink.Trim()
                            targetLabel = lvi.Text
                            Exit For
                        End If
                    End If
                Next
                If String.IsNullOrWhiteSpace(targetUrl) Then
                    For Each lvi As ListViewItem In lvFolders.Items
                        Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                        If rec IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rec.PhotoInfo.MegaLink) Then
                            targetUrl = rec.PhotoInfo.MegaLink.Trim()
                            targetLabel = lvi.Text
                            Exit For
                        End If
                    Next
                End If
                If String.IsNullOrWhiteSpace(targetUrl) Then
                    MessageBox.Show(Me, "開けるMEGAリンクが設定されているフォルダがありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
            End If

            If Not Regex.IsMatch(targetUrl, "^https?://", RegexOptions.IgnoreCase) Then
                MessageBox.Show(Me, "有効なURL（http:// または https://）ではありません。" & ControlChars.CrLf & targetUrl, "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Try
                Process.Start(New ProcessStartInfo(targetUrl) With {.UseShellExecute = True})
                lblStatusMsg.Text = String.Format("MEGAリンクをブラウザで開きました（{0}）。", targetLabel)
            Catch ex As Exception
                MessageBox.Show(Me, "MEGAリンクをブラウザで開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnCopyMessage_Click(sender As Object, e As EventArgs) Handles btnCopyMessage.Click
            Dim body As String = txtMessage.Text.Trim()
            If String.IsNullOrWhiteSpace(body) Then
                MessageBox.Show(Me, "コピーするメッセージが空です。先に「メッセージを作成」を実行してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Clipboard.SetText(body)
            Catch ex As Exception
                AppLogger.WriteError("MessageComposerForm", ex, "Clipboard.SetText")
                MessageBox.Show(Me, "クリップボードへのコピーに失敗しました: " & ex.Message, "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End Try

            Dim notice As String = "メッセージをクリップボードにコピーしました。"
            If chkMarkSent.Checked Then
                Dim updatedCount As Integer = 0
                Dim failedList As New List(Of String)()
                For Each lvi As ListViewItem In lvFolders.Items
                    If lvi.Checked Then
                        Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                        If rec IsNot Nothing Then
                            rec.PhotoInfo.IsSent = True
                            rec.PhotoInfo.SentStatus = "送付済み"
                            rec.PhotoInfo.HasExplicitSentStatus = True
                            If rdoGiga.Checked Then
                                If Not String.IsNullOrWhiteSpace(txtDlPw.Text) Then rec.PhotoInfo.DlPassword = txtDlPw.Text.Trim()
                                If Not String.IsNullOrWhiteSpace(txtExpiry.Text) Then rec.PhotoInfo.GigaFileExpiry = MessageTemplateService.FormatGigaFileExpiryText(txtExpiry.Text.Trim())
                            End If
                            Try
                                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(rec.FolderPath, _cfg)
                                FolderPairService.SavePhotoInfoAndSyncLedger(rec.PhotoInfo, pair, _cfg)
                                updatedCount += 1
                            Catch ex As Exception
                                AppLogger.WriteError("MessageComposerForm", ex, "btnCopyMessage.SaveSent")
                                failedList.Add(rec.FolderName & ": " & ex.Message)
                            End Try
                        End If
                    End If
                Next
                If updatedCount > 0 Then
                    RefreshFolderListView()
                    notice &= ControlChars.CrLf & String.Format("対象フォルダ（{0}件）を「送付済み」へ更新しました。", updatedCount)
                End If
                If failedList.Count > 0 Then
                    notice &= ControlChars.CrLf & "※一部の更新に失敗しました:" & ControlChars.CrLf & String.Join(ControlChars.CrLf, failedList.Take(5))
                End If
            End If

            lblStatusMsg.Text = notice.Replace(ControlChars.CrLf, " ")
            MessageBox.Show(Me, notice, "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End Sub

        Private Sub btnOpenTplSettings_Click(sender As Object, e As EventArgs) Handles btnOpenTplSettings.Click
            Using dlg As New SettingsForm(_cfg, 3)
                dlg.ShowDialog(Me)
            End Using
            _isUpdatingUi = True
            Try
                _userSelectedTemplateManually = False
                LoadTemplatesAndPresets(GetActiveCategory())
            Finally
                _isUpdatingUi = False
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

    End Class

End Namespace
