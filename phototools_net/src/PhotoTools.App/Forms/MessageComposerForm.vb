Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class MessageComposerForm

        Private Class RecipientCandidate
            Public Property Key As String = ""
            Public Property Name As String = ""
            Public Property XAccount As String = ""
            Public Property Display As String = ""
            Public Property Characters As New List(Of String)()
            Public Property FolderCount As Integer = 0
            Public Property SentFolderCount As Integer = 0

            Public ReadOnly Property CharactersDisplay As String
                Get
                    Return String.Join(" / ", Characters)
                End Get
            End Property

            Public ReadOnly Property SentProgressDisplay As String
                Get
                    If FolderCount <= 0 Then Return "-"
                    If SentFolderCount >= FolderCount Then Return "送付済"
                    If SentFolderCount > 0 Then Return String.Format("{0}/{1}", SentFolderCount, FolderCount)
                    Return "未送付"
                End Get
            End Property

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
        Private _sameDayExpanded As Boolean = False
        Private _xDmCts As CancellationTokenSource = Nothing
        Private _isRunningXDm As Boolean = False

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
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try

            AddHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
            AddHandler MegaBackgroundQueueService.FolderMegaLinkAcquired, AddressOf OnBackgroundMegaLinkAcquired
            UpdateMegaQueueStatusLabel(MegaBackgroundQueueService.GetCurrentStatus())

            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicMessageComposer)
            If pnlHeader IsNot Nothing AndAlso btnOpenTplSettings IsNot Nothing AndAlso pnlHeader.Controls("btnContextHelp") Is Nothing Then
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicMessageComposer, "? ヘルプ", 86, 30, darkTheme:=True)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                btnHelp.Location = New System.Drawing.Point(btnOpenTplSettings.Left - 94, btnOpenTplSettings.Top)
                pnlHeader.Controls.Add(btnHelp)
            End If

            _isUpdatingUi = True
            Try
                LoadFolderRecords()
                ApplySelectedRecipientToFoldersAndFields()
                ApplyInitialGigaCheckboxSelection()
                Dim activeCat As String = GetActiveCategory()
                LoadTemplatesAndPresets(activeCat)
                UpdateLinkTypeUi()
                UpdateSameDayExpandButtonVisibility()
                txtMessage.Text = ""
                If Not String.IsNullOrWhiteSpace(activeCat) Then
                    lblStatusMsg.Text = String.Format("左のメンバー一覧から相手を選択できます（撮影区分「{0}」のテンプレートを選択済）。", activeCat)
                End If
            Finally
                _isUpdatingUi = False
            End Try
        End Sub

        Private Sub MessageComposerForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            Try
                If _xDmCts IsNot Nothing Then
                    _xDmCts.Cancel()
                    _xDmCts.Dispose()
                    _xDmCts = Nothing
                End If
            Catch
            End Try
            RemoveHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
            RemoveHandler MegaBackgroundQueueService.FolderMegaLinkAcquired, AddressOf OnBackgroundMegaLinkAcquired
        End Sub

        Private Sub OnMegaQueueStatusChanged(snapshot As MegaQueueStatusSnapshot)
            If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            Try
                BeginInvoke(New Action(Sub() UpdateMegaQueueStatusLabel(snapshot)))
            Catch
            End Try
        End Sub

        Private Sub UpdateMegaQueueStatusLabel(snapshot As MegaQueueStatusSnapshot)
            If lblMegaBgStatus Is Nothing OrElse IsDisposed Then Return
            Dim text As String = If(snapshot IsNot Nothing, snapshot.SummaryText, "")
            lblMegaBgStatus.Text = If(String.IsNullOrWhiteSpace(text), "MEGA自動取得: 待機中（実ファイルありの未取得フォルダを余裕時に自動補完）", text)
        End Sub

        Private Sub OnBackgroundMegaLinkAcquired(devFolderPath As String, megaUrl As String)
            If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            Try
                BeginInvoke(New Action(Sub()
                                           Dim normTarget As String = ConfigService.NormalizeDirPath(devFolderPath)
                                           Dim changed As Boolean = False
                                           For Each rec In _records
                                               Dim recPair As FolderPair = FolderPairService.ResolvePairedFolders(rec.FolderPath, _cfg)
                                               Dim recDev As String = ConfigService.NormalizeDirPath(recPair.DevFolder)
                                               Dim recNorm As String = ConfigService.NormalizeDirPath(rec.FolderPath)
                                               If String.Equals(recNorm, normTarget, StringComparison.OrdinalIgnoreCase) OrElse
                                                  (Not String.IsNullOrWhiteSpace(recDev) AndAlso String.Equals(recDev, normTarget, StringComparison.OrdinalIgnoreCase)) Then
                                                   rec.PhotoInfo.MegaLink = megaUrl
                                                   changed = True
                                               End If
                                           Next
                                           If changed Then
                                               RefreshFolderListView()
                                               lblStatusMsg.Text = "バックグラウンドでMEGAリンクを取得しました（一覧に自動反映済）。"
                                           End If
                                       End Sub))
            Catch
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

        Private Sub ApplyInitialGigaCheckboxSelection()
            ' 原則 MEGA のみ出力。ギガファイル便 / Picolin から明示起動された場合のみ初期ON
            chkIncludeGigaFile.Checked = String.Equals(_preferredLinkType, "GigaFile", StringComparison.OrdinalIgnoreCase)
            chkIncludePicolin.Checked = String.Equals(_preferredLinkType, "Picolin", StringComparison.OrdinalIgnoreCase)
        End Sub

        Private Sub LoadTemplatesAndPresets(Optional targetCategory As String = "")
            _store = MessageTemplateService.LoadStore(_cfg)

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
            ' MEGA は常に含めるため MEGAコメントは常に有効
            cmbMegaComment.Enabled = True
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

        Private Function ReadComposerRecord(folderPath As String) As ComposerFolderRecord
            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(folderPath, _cfg)
            Dim infoDir As String = folderPath
            For Each candDir In New String() {pair.DevFolder, pair.TargetFolder, pair.ImportFolder}
                If Not String.IsNullOrWhiteSpace(candDir) AndAlso File.Exists(Path.Combine(candDir, PhotoInfoService.PhotoInfoFileName)) Then
                    infoDir = candDir
                    Exit For
                End If
            Next
            Dim doc As PhotoInfoDocument = PhotoInfoService.Read(infoDir)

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

            ' 孫フォルダがある場合は「親\孫」が識別しやすい表示名にする
            Dim dispName As String = Path.GetFileName(infoDir.TrimEnd("\"c, "/"c))
            If Not String.IsNullOrWhiteSpace(pair.SubFolderRelative) AndAlso pair.SubFolderRelative.Contains("\") Then
                dispName = pair.SubFolderRelative
            End If

            Return New ComposerFolderRecord() With {
                .FolderPath = infoDir,
                .FolderName = dispName,
                .PhotoInfo = doc,
                .Selected = True
            }
        End Function

        Private Sub LoadFolderRecords()
            _records.Clear()
            Dim seenFolders As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each f In _folderPaths
                If String.IsNullOrWhiteSpace(f) OrElse Not Directory.Exists(f) Then Continue For
                Dim norm As String = ConfigService.NormalizeDirPath(f)
                If Not seenFolders.Add(norm) Then Continue For
                _records.Add(ReadComposerRecord(norm))
            Next

            RebuildRecipientsList(preserveKey:="")
            RefreshFolderListView()
        End Sub

        Private Sub RebuildRecipientsList(Optional preserveKey As String = "")
            _recipients.Clear()
            Dim byKey As New Dictionary(Of String, RecipientCandidate)(StringComparer.OrdinalIgnoreCase)

            For Each rec In _records
                If rec Is Nothing OrElse rec.PhotoInfo Is Nothing OrElse rec.PhotoInfo.Persons Is Nothing Then Continue For
                Dim recKeysAdded As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Dim isSent As Boolean = rec.PhotoInfo.IsSent OrElse
                                        String.Equals(If(rec.PhotoInfo.SentStatus, "").Trim(), "送付済み", StringComparison.OrdinalIgnoreCase) OrElse
                                        String.Equals(If(rec.PhotoInfo.SentStatus, "").Trim(), "送付済", StringComparison.OrdinalIgnoreCase)

                For Each p In rec.PhotoInfo.Persons
                    If p Is Nothing Then Continue For
                    Dim cleanName As String = If(p.Name, "").Trim()
                    Dim normX As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                    Dim pChar As String = If(p.CostumeOrChar, "").Trim()
                    If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) AndAlso String.IsNullOrWhiteSpace(pChar) Then Continue For

                    Dim key As String
                    If Not String.IsNullOrWhiteSpace(normX) Then
                        key = "X:" & normX
                    ElseIf Not String.IsNullOrWhiteSpace(cleanName) Then
                        key = "N:" & cleanName
                    Else
                        key = "C:" & pChar
                    End If

                    Dim cand As RecipientCandidate = Nothing
                    If Not byKey.TryGetValue(key, cand) Then
                        Dim disp As String
                        If Not String.IsNullOrWhiteSpace(cleanName) AndAlso Not String.IsNullOrWhiteSpace(normX) Then
                            disp = cleanName & " (" & normX & ")"
                        ElseIf Not String.IsNullOrWhiteSpace(cleanName) Then
                            disp = cleanName
                        ElseIf Not String.IsNullOrWhiteSpace(normX) Then
                            disp = normX
                        Else
                            disp = pChar
                        End If
                        cand = New RecipientCandidate() With {
                            .Key = key,
                            .Name = cleanName,
                            .XAccount = normX,
                            .Display = disp
                        }
                        byKey(key) = cand
                        _recipients.Add(cand)
                    Else
                        If String.IsNullOrWhiteSpace(cand.Name) AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                            cand.Name = cleanName
                            cand.Display = If(Not String.IsNullOrWhiteSpace(cand.XAccount), cand.Name & " (" & cand.XAccount & ")", cand.Name)
                        End If
                    End If

                    If Not String.IsNullOrWhiteSpace(pChar) AndAlso Not cand.Characters.Contains(pChar, StringComparer.OrdinalIgnoreCase) Then
                        cand.Characters.Add(pChar)
                    End If

                    If recKeysAdded.Add(key) Then
                        cand.FolderCount += 1
                        If isSent Then cand.SentFolderCount += 1
                    End If
                Next
            Next

            If _recipients.Count = 0 Then
                _recipients.Add(New RecipientCandidate() With {
                    .Key = "",
                    .Name = "",
                    .XAccount = "",
                    .Display = "（モデル未登録）",
                    .FolderCount = _records.Count
                })
            End If

            Dim prevUpdating As Boolean = _isUpdatingUi
            _isUpdatingUi = True
            Try
                cmbRecipient.Items.Clear()
                Dim selIdx As Integer = 0
                For i As Integer = 0 To _recipients.Count - 1
                    cmbRecipient.Items.Add(_recipients(i))
                    If Not String.IsNullOrWhiteSpace(preserveKey) AndAlso String.Equals(_recipients(i).Key, preserveKey, StringComparison.OrdinalIgnoreCase) Then
                        selIdx = i
                    End If
                Next
                If String.IsNullOrWhiteSpace(preserveKey) Then
                    selIdx = Math.Min(_initialRecipientIndex, Math.Max(0, cmbRecipient.Items.Count - 1))
                End If
                If cmbRecipient.Items.Count > 0 Then
                    cmbRecipient.SelectedIndex = selIdx
                End If
            Finally
                _isUpdatingUi = prevUpdating
            End Try

            RefreshMemberListView()
        End Sub

        Private Sub RefreshMemberListView()
            If lvMembers Is Nothing Then Return
            Dim prevUpdating As Boolean = _isUpdatingUi
            _isUpdatingUi = True
            lvMembers.BeginUpdate()
            Try
                Dim query As String = If(txtMemberSearch.Text, "").Trim()
                Dim selectedCand As RecipientCandidate = GetSelectedRecipient()
                lvMembers.Items.Clear()

                For Each r In _recipients
                    If Not String.IsNullOrWhiteSpace(query) Then
                        Dim hay As String = String.Join(" ", New String() {r.Display, r.Name, r.XAccount, r.CharactersDisplay})
                        If hay.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 Then
                            Continue For
                        End If
                    End If

                    Dim lvi As New ListViewItem(r.Display) With {.Tag = r}
                    lvi.SubItems.Add(r.CharactersDisplay)
                    lvi.SubItems.Add(r.FolderCount.ToString() & "件")
                    lvi.SubItems.Add(r.SentProgressDisplay)

                    If r.FolderCount > 0 AndAlso r.SentFolderCount >= r.FolderCount Then
                        lvi.ForeColor = Color.FromArgb(4, 120, 87)
                    ElseIf r.SentFolderCount > 0 Then
                        lvi.ForeColor = Color.FromArgb(180, 83, 9)
                    End If

                    If selectedCand IsNot Nothing AndAlso String.Equals(selectedCand.Key, r.Key, StringComparison.OrdinalIgnoreCase) Then
                        lvi.Selected = True
                        lvi.Focused = True
                    End If
                    lvMembers.Items.Add(lvi)
                Next
            Finally
                lvMembers.EndUpdate()
                _isUpdatingUi = prevUpdating
            End Try
        End Sub

        Private Sub UpdateMemberProgressCounts()
            For Each cand In _recipients
                cand.FolderCount = 0
                cand.SentFolderCount = 0
            Next
            For Each rec In _records
                If rec Is Nothing OrElse rec.PhotoInfo Is Nothing Then Continue For
                Dim isSent As Boolean = rec.PhotoInfo.IsSent OrElse
                                        String.Equals(If(rec.PhotoInfo.SentStatus, "").Trim(), "送付済み", StringComparison.OrdinalIgnoreCase) OrElse
                                        String.Equals(If(rec.PhotoInfo.SentStatus, "").Trim(), "送付済", StringComparison.OrdinalIgnoreCase)
                For Each cand In _recipients
                    If String.IsNullOrWhiteSpace(cand.Key) Then
                        cand.FolderCount += 1
                        If isSent Then cand.SentFolderCount += 1
                    ElseIf FolderMatchesRecipient(rec, cand) Then
                        cand.FolderCount += 1
                        If isSent Then cand.SentFolderCount += 1
                    End If
                Next
            Next
            RefreshMemberListView()
        End Sub

        Private Sub UpdateSameDayExpandButtonVisibility()
            If btnLoadSameDay Is Nothing Then Return
            If _sameDayExpanded OrElse _records.Count <> 1 Then
                btnLoadSameDay.Visible = False
                Return
            End If
            Try
                Dim firstPair As FolderPair = FolderPairService.ResolvePairedFolders(_records(0).FolderPath, _cfg)
                Dim siblings As List(Of SameDayFolderItem) = FolderPairService.EnumerateSameDayFolders(firstPair, _cfg)
                Dim otherCount As Integer = 0
                For Each it In siblings
                    If it Is Nothing OrElse it.IsDateRoot Then Continue For
                    Dim p As String = it.FullPath
                    If Not String.IsNullOrWhiteSpace(p) AndAlso Directory.Exists(p) Then
                        If Not String.Equals(ConfigService.NormalizeDirPath(p), ConfigService.NormalizeDirPath(_records(0).FolderPath), StringComparison.OrdinalIgnoreCase) Then
                            otherCount += 1
                        End If
                    End If
                Next
                btnLoadSameDay.Visible = (otherCount > 0)
                If otherCount > 0 Then
                    btnLoadSameDay.Text = String.Format("同日の他フォルダも読込 (+{0}件)", otherCount)
                End If
            Catch
                btnLoadSameDay.Visible = False
            End Try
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
            If String.IsNullOrWhiteSpace(targetX) AndAlso String.IsNullOrWhiteSpace(targetName) Then
                If target.Key.StartsWith("C:", StringComparison.OrdinalIgnoreCase) Then
                    Dim targetChar As String = target.Key.Substring(2)
                    For Each p In rec.PhotoInfo.Persons
                        If p IsNot Nothing AndAlso String.Equals(If(p.CostumeOrChar, "").Trim(), targetChar, StringComparison.OrdinalIgnoreCase) Then Return True
                    Next
                    Return False
                End If
                Return True
            End If

            For Each p In rec.PhotoInfo.Persons
                If p Is Nothing Then Continue For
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
                If sel IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sel.Key) Then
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
            PopulateBulkOverrideFieldsFromChecked()
        End Sub

        Private Sub PopulateBulkOverrideFieldsFromChecked()
            Dim preferPicolinOnly As Boolean = (chkIncludePicolin IsNot Nothing AndAlso chkIncludePicolin.Checked AndAlso Not chkIncludeGigaFile.Checked)

            ' チェック済みフォルダが全て同一のパスワード／期限なら表示、フォルダごとに異なる場合は空欄にして個別値を維持する
            If Not String.IsNullOrWhiteSpace(_overrideDlPassword) Then
                txtDlPw.Text = _overrideDlPassword
            Else
                Dim distinctPws As New HashSet(Of String)(StringComparer.Ordinal)
                For Each rec In _records
                    If Not rec.Selected OrElse rec.PhotoInfo Is Nothing Then Continue For
                    Dim pw As String = If(preferPicolinOnly, If(rec.PhotoInfo.PicolinPassword, "").Trim(), If(rec.PhotoInfo.DlPassword, "").Trim())
                    If Not String.IsNullOrWhiteSpace(pw) Then distinctPws.Add(pw)
                Next
                txtDlPw.Text = If(distinctPws.Count = 1, distinctPws.First(), "")
            End If

            If Not String.IsNullOrWhiteSpace(_overrideExpiryText) Then
                txtExpiry.Text = MessageTemplateService.FormatGigaFileExpiryText(_overrideExpiryText)
            Else
                Dim distinctExps As New HashSet(Of String)(StringComparer.Ordinal)
                For Each rec In _records
                    If Not rec.Selected OrElse rec.PhotoInfo Is Nothing Then Continue For
                    Dim rawEx As String = If(preferPicolinOnly, If(rec.PhotoInfo.PicolinExpiry, "").Trim(), If(rec.PhotoInfo.GigaFileExpiry, "").Trim())
                    Dim ex As String = MessageTemplateService.FormatGigaFileExpiryText(rawEx)
                    If Not String.IsNullOrWhiteSpace(ex) Then distinctExps.Add(ex)
                Next
                txtExpiry.Text = If(distinctExps.Count = 1, distinctExps.First(), "")
            End If
        End Sub

        Private Sub RefreshFolderListView()
            Dim prevUpdating As Boolean = _isUpdatingUi
            _isUpdatingUi = True
            lvFolders.BeginUpdate()
            Try
                lvFolders.Items.Clear()
                ' チェック済み（選択メンバー該当）のフォルダを上部に並べる
                Dim ordered As New List(Of ComposerFolderRecord)()
                For Each r In _records
                    If r.Selected Then ordered.Add(r)
                Next
                For Each r In _records
                    If Not r.Selected Then ordered.Add(r)
                Next

                For Each rec In ordered
                    Dim lvi As New ListViewItem(rec.FolderName) With {.Tag = rec, .Checked = rec.Selected}
                    Dim catLabel As String = If(String.IsNullOrWhiteSpace(rec.PhotoInfo.Category), "未設定", rec.PhotoInfo.Category.Trim())
                    Dim populatedCount As Integer = 0
                    If rec.PhotoInfo.Persons IsNot Nothing Then
                        For Each p In rec.PhotoInfo.Persons
                            If p IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar)) Then
                                populatedCount += 1
                            End If
                        Next
                    End If
                    Dim kindTag As String = If(populatedCount >= 2, String.Format("{0} / 複数({1}名)", catLabel, populatedCount), String.Format("{0} / 個人", catLabel))
                    lvi.SubItems.Add(kindTag)
                    lvi.SubItems.Add(String.Join(" / ", rec.PhotoInfo.Persons.Select(Function(p) p.CostumeOrChar).Where(Function(s) Not String.IsNullOrWhiteSpace(s))))

                    Dim megaOk As Boolean = Not String.IsNullOrWhiteSpace(rec.PhotoInfo.MegaLink)
                    lvi.SubItems.Add(If(megaOk, "取得済", "未取得"))

                    Dim expDt As DateTime? = Nothing
                    Dim gigaState As MessageTemplateService.GigaFileLinkState = MessageTemplateService.EvaluateGigaFileStatus(rec.PhotoInfo, expDt)
                    lvi.SubItems.Add(MessageTemplateService.FormatGigaFileStatusBadge(rec.PhotoInfo))

                    Dim picoExpDt As DateTime? = Nothing
                    Dim picoState As MessageTemplateService.GigaFileLinkState = PicolinService.EvaluatePicolinStatus(rec.PhotoInfo, picoExpDt)
                    lvi.SubItems.Add(PicolinService.FormatPicolinStatusBadge(rec.PhotoInfo))

                    lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(rec.PhotoInfo.SentStatus), "未送付", rec.PhotoInfo.SentStatus))

                    If rec.Selected Then
                        If (gigaState = MessageTemplateService.GigaFileLinkState.Expired AndAlso chkIncludeGigaFile.Checked) OrElse
                           (picoState = MessageTemplateService.GigaFileLinkState.Expired AndAlso chkIncludePicolin.Checked) Then
                            lvi.ForeColor = Color.FromArgb(185, 28, 28)
                        ElseIf Not megaOk Then
                            lvi.ForeColor = Color.FromArgb(180, 83, 9)
                        End If
                    Else
                        lvi.ForeColor = Color.FromArgb(100, 116, 139)
                    End If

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

            Dim includeGiga As Boolean = chkIncludeGigaFile.Checked
            Dim includePicolin As Boolean = chkIncludePicolin.Checked
            txtMessage.Text = MessageTemplateService.BuildMessage(
                tplBody,
                recipientName,
                recipientX,
                checkedRecords,
                includeMega:=True,
                includeGigaFile:=includeGiga,
                megaCommentBody:=megaCommentBody,
                dlPassword:=If(includeGiga, txtDlPw.Text, ""),
                expiryText:=If(includeGiga, txtExpiry.Text, ""),
                includePicolin:=includePicolin,
                picolinPassword:=If(includePicolin, txtDlPw.Text, ""),
                picolinExpiryText:=If(includePicolin, txtExpiry.Text, ""))
        End Sub

        Private Sub UpdateLinkTypeUi()
            If chkIncludeGigaFile Is Nothing OrElse chkIncludePicolin Is Nothing OrElse cmbMegaComment Is Nothing OrElse txtDlPw Is Nothing OrElse txtExpiry Is Nothing Then Return
            cmbMegaComment.Enabled = True
            Dim needsExtraFields As Boolean = (chkIncludeGigaFile.Checked OrElse chkIncludePicolin.Checked)
            txtDlPw.Enabled = needsExtraFields
            txtExpiry.Enabled = needsExtraFields
        End Sub

        Private Sub chkIncludeGigaFile_CheckedChanged(sender As Object, e As EventArgs) Handles chkIncludeGigaFile.CheckedChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            UpdateLinkTypeUi()
            RefreshFolderListView()
            PopulateBulkOverrideFieldsFromChecked()
            If chkIncludeGigaFile.Checked Then
                lblStatusMsg.Text = "ギガファイル便追加ON：期限内リンクは再利用し、未作成・期限切れは「メッセージを作成」時に作成フェーズへ移行します。"
            ElseIf chkIncludePicolin.Checked Then
                lblStatusMsg.Text = "MEGA + Picolin で作成します。「メッセージを作成」ボタンを押してください。"
            Else
                lblStatusMsg.Text = "MEGAリンクのみで作成します。「メッセージを作成」ボタンを押してください。"
            End If
        End Sub

        Private Sub chkIncludePicolin_CheckedChanged(sender As Object, e As EventArgs) Handles chkIncludePicolin.CheckedChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            UpdateLinkTypeUi()
            RefreshFolderListView()
            PopulateBulkOverrideFieldsFromChecked()
            If chkIncludePicolin.Checked Then
                lblStatusMsg.Text = "Picolin追加ON：登録済みリンクを出力します。未登録・期限切れフォルダは「Picolin連携・取込」または作成時に取り込めます。"
            ElseIf chkIncludeGigaFile.Checked Then
                lblStatusMsg.Text = "MEGA + ギガファイル便で作成します。「メッセージを作成」ボタンを押してください。"
            Else
                lblStatusMsg.Text = "MEGAリンクのみで作成します。「メッセージを作成」ボタンを押してください。"
            End If
        End Sub

        Private Sub btnOpenPicolinAssist_Click(sender As Object, e As EventArgs) Handles btnOpenPicolinAssist.Click
            Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
            Dim targets As List(Of ComposerFolderRecord) = If(checkedRecords.Count > 0, checkedRecords, _records)
            If targets.Count = 0 Then
                MessageBox.Show(Me, "対象フォルダがありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            OpenPicolinAssistForRecords(targets)
        End Sub

        Private Sub OpenPicolinAssistForRecords(targetRecords As List(Of ComposerFolderRecord))
            Dim targetPaths As New List(Of String)()
            For Each nr In targetRecords
                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(nr.FolderPath, _cfg)
                Dim targetDir As String = If(Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder), pair.DevFolder, nr.FolderPath)
                If Directory.Exists(targetDir) Then targetPaths.Add(targetDir)
            Next
            If targetPaths.Count = 0 Then Return

            Using picoDlg As New PicolinAssistDialog(_cfg, targetPaths)
                picoDlg.ShowOpenComposerButton = False
                picoDlg.ShowDialog(Me)
            End Using

            For Each nr In targetRecords
                Dim refreshed As ComposerFolderRecord = ReadComposerRecord(nr.FolderPath)
                nr.PhotoInfo = refreshed.PhotoInfo
            Next
            RefreshFolderListView()
            PopulateBulkOverrideFieldsFromChecked()
        End Sub

        Private Sub txtMemberSearch_TextChanged(sender As Object, e As EventArgs) Handles txtMemberSearch.TextChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            RefreshMemberListView()
        End Sub

        Private Sub lvMembers_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvMembers.SelectedIndexChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            If lvMembers.SelectedItems.Count = 0 Then Return
            Dim cand As RecipientCandidate = TryCast(lvMembers.SelectedItems(0).Tag, RecipientCandidate)
            If cand Is Nothing Then Return

            Dim targetIdx As Integer = _recipients.IndexOf(cand)
            If targetIdx >= 0 AndAlso targetIdx < cmbRecipient.Items.Count AndAlso cmbRecipient.SelectedIndex <> targetIdx Then
                cmbRecipient.SelectedIndex = targetIdx
            End If
        End Sub

        Private Sub btnLoadSameDay_Click(sender As Object, e As EventArgs) Handles btnLoadSameDay.Click
            If _records.Count = 0 Then Return
            Dim firstPair As FolderPair = FolderPairService.ResolvePairedFolders(_records(0).FolderPath, _cfg)
            Dim siblings As List(Of SameDayFolderItem) = FolderPairService.EnumerateSameDayFolders(firstPair, _cfg)
            Dim existing As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each r In _records
                existing.Add(ConfigService.NormalizeDirPath(r.FolderPath))
            Next

            ' 孫フォルダを持つ親の子フォルダは一覧重複を防ぐためリーフ優先で追加
            Dim hasGrandChildSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each it In siblings
                If it IsNot Nothing AndAlso it.Depth = 2 AndAlso Not String.IsNullOrWhiteSpace(it.RelativeSubPath) Then
                    Dim slashIdx As Integer = it.RelativeSubPath.IndexOf("\"c)
                    If slashIdx > 0 Then hasGrandChildSet.Add(it.RelativeSubPath.Substring(0, slashIdx))
                End If
            Next

            Dim addedCount As Integer = 0
            For Each it In siblings
                If it Is Nothing OrElse it.IsDateRoot Then Continue For
                If it.Depth = 1 AndAlso hasGrandChildSet.Contains(it.RelativeSubPath) Then Continue For
                Dim pathCand As String = it.FullPath
                If String.IsNullOrWhiteSpace(pathCand) OrElse Not Directory.Exists(pathCand) Then Continue For
                Dim norm As String = ConfigService.NormalizeDirPath(pathCand)
                If existing.Add(norm) Then
                    _folderPaths.Add(norm)
                    _records.Add(ReadComposerRecord(norm))
                    addedCount += 1
                End If
            Next

            _sameDayExpanded = True
            btnLoadSameDay.Visible = False
            If addedCount > 0 Then
                Dim curKey As String = If(GetSelectedRecipient() IsNot Nothing, GetSelectedRecipient().Key, "")
                RebuildRecipientsList(preserveKey:=curKey)
                ApplySelectedRecipientToFoldersAndFields()
                lblStatusMsg.Text = String.Format("同日の他フォルダを {0} 件読み込みました。左のメンバー一覧から選択できます。", addedCount)
            End If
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
            PopulateBulkOverrideFieldsFromChecked()
            If Not _userSelectedTemplateManually Then
                Dim activeCat As String = GetActiveCategory()
                If Not String.IsNullOrWhiteSpace(activeCat) AndAlso Not String.Equals(activeCat, _lastAutoSelectedCategory, StringComparison.Ordinal) Then
                    AutoSelectTemplateForCategory(activeCat)
                    lblStatusMsg.Text = String.Format("撮影区分「{0}」に合わせてテンプレートを自動選択しました（変更可）。", activeCat)
                End If
            End If
        End Sub

        Private Sub lvFolders_DoubleClick(sender As Object, e As EventArgs) Handles lvFolders.DoubleClick
            OpenPhotoTilePreview(preferSelectedRow:=True)
        End Sub

        Private Sub btnPreviewPhotos_Click(sender As Object, e As EventArgs) Handles btnPreviewPhotos.Click
            OpenPhotoTilePreview(preferSelectedRow:=False)
        End Sub

        Private Sub OpenPhotoTilePreview(preferSelectedRow As Boolean)
            Dim targets As New List(Of PhotoThumbnailGalleryDialog.GalleryFolderTarget)()
            Dim initialIdx As Integer = 0
            Dim selectedRowRec As ComposerFolderRecord = If(lvFolders.SelectedItems.Count > 0, TryCast(lvFolders.SelectedItems(0).Tag, ComposerFolderRecord), Nothing)

            Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
            Dim sourceList As List(Of ComposerFolderRecord) = If(checkedRecords.Count > 0, checkedRecords, _records)

            If preferSelectedRow AndAlso selectedRowRec IsNot Nothing AndAlso Not sourceList.Contains(selectedRowRec) Then
                sourceList = New List(Of ComposerFolderRecord) From {selectedRowRec}
            End If

            For i As Integer = 0 To sourceList.Count - 1
                Dim rec As ComposerFolderRecord = sourceList(i)
                If rec Is Nothing OrElse String.IsNullOrWhiteSpace(rec.FolderPath) Then Continue For
                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(rec.FolderPath, _cfg)
                Dim headingHint As String = ""
                If rec.PhotoInfo IsNot Nothing AndAlso rec.PhotoInfo.Persons IsNot Nothing AndAlso rec.PhotoInfo.Persons.Count > 0 Then
                    Dim chars As List(Of String) = rec.PhotoInfo.Persons.Select(Function(p) If(p.CostumeOrChar, "").Trim()).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).ToList()
                    If chars.Count > 0 Then headingHint = " [" & String.Join(" / ", chars) & "]"
                End If
                If selectedRowRec IsNot Nothing AndAlso Object.ReferenceEquals(rec, selectedRowRec) Then
                    initialIdx = targets.Count
                End If
                targets.Add(New PhotoThumbnailGalleryDialog.GalleryFolderTarget() With {
                    .DisplayLabel = rec.FolderName & headingHint,
                    .Pair = pair,
                    .FallbackFolder = rec.FolderPath,
                    .TitleSuffix = rec.FolderName & headingHint
                })
            Next

            If targets.Count = 0 Then
                MessageBox.Show(Me, "写真を確認する対象フォルダがありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            If targets.Count = 1 Then
                Using dlg As New PhotoThumbnailGalleryDialog(targets(0).Pair, targets(0).FallbackFolder, "Dev", 0, targets(0).TitleSuffix)
                    dlg.ShowDialog(Me)
                End Using
            Else
                Using dlg As New PhotoThumbnailGalleryDialog(targets, initialIdx, "Dev")
                    dlg.ShowDialog(Me)
                End Using
            End If
        End Sub

        Private Sub cmbRecipient_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbRecipient.SelectedIndexChanged
            If Not _isInitialized OrElse _isUpdatingUi Then Return
            _isUpdatingUi = True
            Try
                Dim hadMessage As Boolean = Not String.IsNullOrWhiteSpace(txtMessage.Text)
                ApplySelectedRecipientToFoldersAndFields()
                RefreshMemberListView()
                UpdateLinkTypeUi()
                If Not _userSelectedTemplateManually Then
                    AutoSelectTemplateForCategory(GetActiveCategory())
                End If
                Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
                If hadMessage Then
                    If checkedRecords.Count > 0 Then
                        RenderMessageForRecords(checkedRecords)
                        lblStatusMsg.Text = String.Format("送信先を変更し、対象 {0} フォルダでメッセージを更新しました。", checkedRecords.Count)
                    Else
                        txtMessage.Text = ""
                        lblStatusMsg.Text = "送信先を変更しました。対象フォルダにチェックを入れて「メッセージを作成」を押してください。"
                    End If
                Else
                    lblStatusMsg.Text = String.Format("送信先を選択しました（該当 {0} フォルダを自動チェック済）。「メッセージを作成」を押してください。", checkedRecords.Count)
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

            ' 1. MEGA リンクは常時出力するため、未取得フォルダがあれば確認のうえ即時取得（実ファイル存在フォルダ対象）
            Dim missingMega As List(Of ComposerFolderRecord) = checkedRecords.Where(Function(r) r.PhotoInfo Is Nothing OrElse String.IsNullOrWhiteSpace(r.PhotoInfo.MegaLink)).ToList()
            If missingMega.Count > 0 Then
                Dim ans As DialogResult = MessageBox.Show(Me,
                    String.Format("MEGAリンク未取得のフォルダが {0} 件あります。今すぐMEGA共有リンクを取得しますか？", missingMega.Count),
                    "MEGAリンク取得確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                If ans = DialogResult.Yes Then
                    Dim savedAnyMega As Boolean = False
                    Using MegaBackgroundQueueService.BeginBusyScope()
                        For Each mRec In missingMega
                            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(mRec.FolderPath, _cfg)
                            Dim megaTarget As String = If(Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder), pair.DevFolder, mRec.FolderPath)
                            If Not MegaService.HasRealDataFiles(megaTarget) Then
                                MessageBox.Show(Me, String.Format("フォルダ「{0}」にはまだ実ファイル（写真等）が入っていないためMEGA取得をスキップしました。", mRec.FolderName), "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                Continue For
                            End If
                            Using dlg As New MegaProgressDialog(megaTarget, _cfg)
                                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.ExportResult IsNot Nothing AndAlso dlg.ExportResult.Success Then
                                    mRec.PhotoInfo.MegaLink = dlg.ExportResult.ShareUrl
                                    Try
                                        ' 複数フォルダ連続取得時に毎回 Excel 全体を書換えないよう軽量保存（写真情報.txt + SQLite即時反映）
                                        FolderPairService.SaveMegaLinkQuietly(mRec.PhotoInfo, pair, _cfg)
                                        savedAnyMega = True
                                    Catch ex As Exception
                                        AppLogger.WriteError("MessageComposerForm", ex, "btnCreateMsg.SaveMega")
                                        MessageBox.Show(Me, "MEGAリンクの保存中にエラーが発生しました: " & ex.Message, "保存警告", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                    End Try
                                End If
                            End Using
                        Next
                    End Using
                    If savedAnyMega Then
                        HybridSyncService.ScheduleBackgroundExcelSync(_cfg, delayMs:=3000)
                    End If
                    RefreshFolderListView()
                End If
            End If

            ' 2. ギガファイル便追加が指示されている場合：
            '    - 期限内のリンクがあればそのまま再利用
            '    - 未作成 or 期限切れのフォルダがあれば作成フェーズ（GigaFileUploadForm）へ移行
            If chkIncludeGigaFile.Checked Then
                Dim needCreateRecords As New List(Of ComposerFolderRecord)()
                Dim summaryLines As New List(Of String)()
                For Each rec In checkedRecords
                    Dim expDt As DateTime? = Nothing
                    Dim st As MessageTemplateService.GigaFileLinkState = MessageTemplateService.EvaluateGigaFileStatus(rec.PhotoInfo, expDt)
                    If st = MessageTemplateService.GigaFileLinkState.Missing Then
                        needCreateRecords.Add(rec)
                        summaryLines.Add("・" & rec.FolderName & "（未作成）")
                    ElseIf st = MessageTemplateService.GigaFileLinkState.Expired Then
                        needCreateRecords.Add(rec)
                        Dim dText As String = If(expDt.HasValue, expDt.Value.ToString("yyyy/MM/dd"), "期限切れ")
                        summaryLines.Add("・" & rec.FolderName & "（期限切れ: " & dText & "）")
                    End If
                Next

                If needCreateRecords.Count > 0 Then
                    Dim promptMsg As String = String.Format(
                        "ギガファイル便が未作成または期限切れのフォルダが {0} 件あります。" & ControlChars.CrLf &
                        "{1}" & ControlChars.CrLf & ControlChars.CrLf &
                        "ギガファイル便の作成フェーズ（アップロード画面）へ移行しますか？" & ControlChars.CrLf &
                        "※期限内の既存リンクはそのまま再利用されます。",
                        needCreateRecords.Count,
                        String.Join(ControlChars.CrLf, summaryLines.Take(8)))

                    Dim ansGiga As DialogResult = MessageBox.Show(Me, promptMsg, "ギガファイル便作成フェーズへ移行", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If ansGiga = DialogResult.Yes Then
                        Dim uploadPaths As New List(Of String)()
                        For Each nr In needCreateRecords
                            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(nr.FolderPath, _cfg)
                            Dim targetDir As String = If(Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder), pair.DevFolder, nr.FolderPath)
                            If Directory.Exists(targetDir) Then uploadPaths.Add(targetDir)
                        Next

                        If uploadPaths.Count > 0 Then
                            Using gigaDlg As New GigaFileUploadForm(_cfg, uploadPaths)
                                gigaDlg.InitialMarkSentChecked = False
                                gigaDlg.ShowDialog(Me)
                            End Using

                            ' アップロード後に保存された写真情報.txtを再読込して画面へ反映
                            For Each nr In needCreateRecords
                                Dim refreshed As ComposerFolderRecord = ReadComposerRecord(nr.FolderPath)
                                nr.PhotoInfo = refreshed.PhotoInfo
                            Next
                            RefreshFolderListView()
                            PopulateBulkOverrideFieldsFromChecked()
                        End If
                    End If
                End If
            End If

            ' 3. Picolin 追加が指示されている場合：
            '    - 期限内のリンクがあればそのまま再利用
            '    - 未作成 or 期限切れのフォルダがあれば Picolin連携ダイアログ（URL自動取込）へ移行
            If chkIncludePicolin.Checked Then
                Dim needPicolinRecords As New List(Of ComposerFolderRecord)()
                Dim picoLines As New List(Of String)()
                For Each rec In checkedRecords
                    Dim expDt As DateTime? = Nothing
                    Dim st As MessageTemplateService.GigaFileLinkState = PicolinService.EvaluatePicolinStatus(rec.PhotoInfo, expDt)
                    If st = MessageTemplateService.GigaFileLinkState.Missing Then
                        needPicolinRecords.Add(rec)
                        picoLines.Add("・" & rec.FolderName & "（未登録）")
                    ElseIf st = MessageTemplateService.GigaFileLinkState.Expired Then
                        needPicolinRecords.Add(rec)
                        Dim dText As String = If(expDt.HasValue, expDt.Value.ToString("yyyy/MM/dd"), "期限切れ")
                        picoLines.Add("・" & rec.FolderName & "（期限切れ: " & dText & "）")
                    End If
                Next

                If needPicolinRecords.Count > 0 Then
                    Dim promptPico As String = String.Format(
                        "Picolin リンクが未登録または期限切れのフォルダが {0} 件あります。" & ControlChars.CrLf &
                        "{1}" & ControlChars.CrLf & ControlChars.CrLf &
                        "「Picolin連携・URL自動取込」画面を開いて登録しますか？" & ControlChars.CrLf &
                        "※登録済みの既存リンクはそのまま再利用されます。",
                        needPicolinRecords.Count,
                        String.Join(ControlChars.CrLf, picoLines.Take(8)))

                    Dim ansPico As DialogResult = MessageBox.Show(Me, promptPico, "Picolin リンク登録確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    If ansPico = DialogResult.Yes Then
                        OpenPicolinAssistForRecords(needPicolinRecords)
                    End If
                End If
            End If

            RenderMessageForRecords(checkedRecords)
            Dim modeParts As New List(Of String)() From {"MEGA"}
            If chkIncludeGigaFile.Checked Then modeParts.Add("ギガファイル便")
            If chkIncludePicolin.Checked Then modeParts.Add("Picolin")
            Dim modeLabel As String = String.Join(" + ", modeParts)
            lblStatusMsg.Text = String.Format("メッセージを生成しました（{0} / 対象 {1} フォルダ）。写真確認・内容確認のうえコピーしてください。", modeLabel, checkedRecords.Count)
        End Sub

        Private Async Sub btnCopyImportMega_Click(sender As Object, e As EventArgs) Handles btnCopyImportMega.Click
            ' 特例：取込後（Import）フォルダの MEGA リンクを取得してクリップボードへコピー（写真情報.txt や DB には保存しない）
            Dim targetRec As ComposerFolderRecord = Nothing
            If lvFolders.SelectedItems.Count > 0 Then
                targetRec = TryCast(lvFolders.SelectedItems(0).Tag, ComposerFolderRecord)
            End If
            If targetRec Is Nothing Then
                Dim checkedRecords As List(Of ComposerFolderRecord) = CollectCheckedRecords()
                If checkedRecords.Count > 0 Then targetRec = checkedRecords(0)
            End If
            If targetRec Is Nothing AndAlso _records.Count > 0 Then
                targetRec = _records(0)
            End If
            If targetRec Is Nothing Then
                MessageBox.Show(Me, "対象のフォルダを選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(targetRec.FolderPath, _cfg)
            Dim importDir As String = If(pair IsNot Nothing, If(pair.ImportFolder, "").Trim(), "")
            If String.IsNullOrWhiteSpace(importDir) OrElse Not Directory.Exists(importDir) Then
                MessageBox.Show(Me, String.Format("フォルダ「{0}」に対応する取込後（Import）フォルダが見つかりません。", targetRec.FolderName), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If Not MegaService.HasRealDataFiles(importDir) Then
                MessageBox.Show(Me, String.Format("取込後フォルダ「{0}」に実ファイルが存在しません。", Path.GetFileName(importDir)), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            btnCopyImportMega.Enabled = False
            lblStatusMsg.Text = String.Format("取込後フォルダ「{0}」のMEGAリンクを取得中（データ非保存・コピー専用）...", targetRec.FolderName)
            Cursor = Cursors.WaitCursor
            Try
                Dim res As MegaExportResult = Nothing
                Using MegaBackgroundQueueService.BeginBusyScope()
                    Using cts As New CancellationTokenSource(TimeSpan.FromSeconds(65))
                        res = Await MegaService.GetOrCreateImportShareLinkAsync(importDir, _cfg, Nothing, cts.Token)
                    End Using
                End Using

                If res IsNot Nothing AndAlso res.Success AndAlso Not String.IsNullOrWhiteSpace(res.ShareUrl) Then
                    Try
                        Clipboard.SetText(res.ShareUrl.Trim())
                    Catch exClip As Exception
                        AppLogger.WriteError("MessageComposerForm", exClip, "btnCopyImportMega.Clipboard")
                        MessageBox.Show(Me, "URLは取得できましたがクリップボードコピーに失敗しました:" & ControlChars.CrLf & res.ShareUrl, "コピー警告", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End Try
                    lblStatusMsg.Text = String.Format("取込後MEGAリンクをクリップボードへコピーしました（データには未保存）: {0}", res.ShareUrl)
                    MessageBox.Show(Me,
                        "取込後フォルダのMEGAリンクを取得し、クリップボードへコピーしました。" & ControlChars.CrLf &
                        "※写真情報.txt・DB・台帳には保存していません。" & ControlChars.CrLf & ControlChars.CrLf &
                        res.ShareUrl,
                        "取込後MEGAリンクコピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    Dim diag As String = If(res IsNot Nothing, res.Diagnostics, "詳細不明")
                    lblStatusMsg.Text = "取込後MEGAリンクを取得できませんでした。"
                    MessageBox.Show(Me,
                        "取込後フォルダのMEGAリンクを取得できませんでした。" & ControlChars.CrLf &
                        "（設定画面の「取込後MEGAリモートルート」もご確認ください）" & ControlChars.CrLf & ControlChars.CrLf &
                        diag,
                        "MEGA取得失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Catch ex As Exception
                AppLogger.WriteError("MessageComposerForm", ex, "btnCopyImportMega_Click")
                MessageBox.Show(Me, "取込後MEGAリンクの取得中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                Cursor = Cursors.Default
                If Not IsDisposed Then btnCopyImportMega.Enabled = True
            End Try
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

        Private Function ResolveTargetXAccountForDm() As String
            Dim selRec As RecipientCandidate = GetSelectedRecipient()
            If selRec IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(selRec.XAccount) Then
                Dim norm As String = XBrowserDmService.NormalizeHandleForUrl(selRec.XAccount)
                If Not String.IsNullOrWhiteSpace(norm) Then Return norm
            End If

            ' 選択中の送信先に X が空の場合、チェック済みフォルダの人物情報から補完探索
            Dim targetName As String = If(selRec IsNot Nothing, If(selRec.Name, "").Trim(), "")
            Dim fallbackHandle As String = ""
            For Each lvi As ListViewItem In lvFolders.Items
                If Not lvi.Checked Then Continue For
                Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                If rec Is Nothing OrElse rec.PhotoInfo Is Nothing OrElse rec.PhotoInfo.Persons Is Nothing Then Continue For
                For Each p In rec.PhotoInfo.Persons
                    Dim h As String = XBrowserDmService.NormalizeHandleForUrl(p.XAccount)
                    If String.IsNullOrWhiteSpace(h) Then Continue For
                    If Not String.IsNullOrWhiteSpace(targetName) AndAlso
                       String.Equals(PhotoInfoService.CleanModelName(p.Name), targetName, StringComparison.OrdinalIgnoreCase) Then
                        Return h
                    End If
                    If String.IsNullOrWhiteSpace(fallbackHandle) Then fallbackHandle = h
                Next
            Next
            Return fallbackHandle
        End Function

        Private Function ApplyMarkSentAndDeliveryLog(actionLabel As String) As String
            Dim extra As String = ""
            Dim loggedCount As Integer = 0
            Dim includeGiga As Boolean = chkIncludeGigaFile.Checked
            Dim includePicolin As Boolean = chkIncludePicolin.Checked
            Dim chParts As New List(Of String)() From {"MEGA"}
            If includeGiga Then chParts.Add("ギガファイル便")
            If includePicolin Then chParts.Add("Picolin")
            Dim deliveryChannel As String = String.Join("+", chParts)
            Dim selRec As RecipientCandidate = GetSelectedRecipient()
            Dim recipientName As String = If(selRec IsNot Nothing, If(selRec.Name, "").Trim(), "")
            Dim recipientX As String = If(selRec IsNot Nothing, If(selRec.XAccount, "").Trim(), "")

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
                            If includeGiga Then
                                If Not String.IsNullOrWhiteSpace(txtDlPw.Text) Then rec.PhotoInfo.DlPassword = txtDlPw.Text.Trim()
                                If Not String.IsNullOrWhiteSpace(txtExpiry.Text) Then rec.PhotoInfo.GigaFileExpiry = MessageTemplateService.FormatGigaFileExpiryText(txtExpiry.Text.Trim())
                            End If
                            If includePicolin Then
                                If Not String.IsNullOrWhiteSpace(txtDlPw.Text) Then rec.PhotoInfo.PicolinPassword = txtDlPw.Text.Trim()
                                If Not String.IsNullOrWhiteSpace(txtExpiry.Text) Then rec.PhotoInfo.PicolinExpiry = MessageTemplateService.FormatGigaFileExpiryText(txtExpiry.Text.Trim())
                            End If
                            Try
                                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(rec.FolderPath, _cfg)
                                FolderPairService.SavePhotoInfoAndSyncLedger(rec.PhotoInfo, pair, _cfg)
                                updatedCount += 1
                            Catch ex As Exception
                                AppLogger.WriteError("MessageComposerForm", ex, "ApplyMarkSent.SaveSent")
                                failedList.Add(rec.FolderName & ": " & ex.Message)
                            End Try
                        End If
                    End If
                Next
                If updatedCount > 0 Then
                    RefreshFolderListView()
                    UpdateMemberProgressCounts()
                    extra &= ControlChars.CrLf & String.Format("対象フォルダ（{0}件）を「送付済み」へ更新しました。", updatedCount)
                End If
                If failedList.Count > 0 Then
                    extra &= ControlChars.CrLf & "※一部の更新に失敗しました:" & ControlChars.CrLf & String.Join(ControlChars.CrLf, failedList.Take(5))
                End If
            End If

            ' 送付履歴ログ (delivery_logs) へ自動記録
            For Each lvi As ListViewItem In lvFolders.Items
                If lvi.Checked Then
                    Dim rec As ComposerFolderRecord = TryCast(lvi.Tag, ComposerFolderRecord)
                    If rec IsNot Nothing AndAlso rec.PhotoInfo IsNot Nothing Then
                        Dim urlParts As New List(Of String)()
                        Dim megaU As String = If(rec.PhotoInfo.MegaLink, "").Trim()
                        Dim gigaU As String = If(includeGiga, If(rec.PhotoInfo.GigaFileLink, "").Trim(), "")
                        Dim picoU As String = If(includePicolin, If(rec.PhotoInfo.PicolinLink, "").Trim(), "")
                        If Not String.IsNullOrWhiteSpace(megaU) Then urlParts.Add(megaU)
                        If Not String.IsNullOrWhiteSpace(gigaU) Then urlParts.Add(gigaU)
                        If Not String.IsNullOrWhiteSpace(picoU) Then urlParts.Add(picoU)
                        Dim linkUrl As String = String.Join(" / ", urlParts)

                        Dim pwText As String = ""
                        Dim expText As String = ""
                        If includeGiga Then
                            pwText = If(Not String.IsNullOrWhiteSpace(txtDlPw.Text), txtDlPw.Text.Trim(), If(rec.PhotoInfo.DlPassword, "").Trim())
                            expText = MessageTemplateService.FormatGigaFileExpiryText(If(Not String.IsNullOrWhiteSpace(txtExpiry.Text), txtExpiry.Text.Trim(), If(rec.PhotoInfo.GigaFileExpiry, "").Trim()))
                        ElseIf includePicolin Then
                            pwText = If(Not String.IsNullOrWhiteSpace(txtDlPw.Text), txtDlPw.Text.Trim(), If(rec.PhotoInfo.PicolinPassword, "").Trim())
                            expText = MessageTemplateService.FormatGigaFileExpiryText(If(Not String.IsNullOrWhiteSpace(txtExpiry.Text), txtExpiry.Text.Trim(), If(rec.PhotoInfo.PicolinExpiry, "").Trim()))
                        End If

                        If DeliveryLogRepository.RecordDelivery(_cfg, rec.FolderPath, deliveryChannel, linkUrl, pwText, expText, actionLabel, recipientName, recipientX) > 0 Then
                            loggedCount += 1
                        End If
                    End If
                End If
            Next
            If loggedCount > 0 Then
                extra &= ControlChars.CrLf & String.Format("SQLite 送付履歴ログへ {0} 件を記録しました。", loggedCount)
            End If

            Return extra
        End Function

        Private Async Sub btnOpenXDmAndPaste_Click(sender As Object, e As EventArgs) Handles btnOpenXDmAndPaste.Click
            If _isRunningXDm Then
                Try
                    If _xDmCts IsNot Nothing Then _xDmCts.Cancel()
                Catch
                End Try
                Return
            End If

            Dim body As String = txtMessage.Text.Trim()
            If String.IsNullOrWhiteSpace(body) Then
                MessageBox.Show(Me, "貼り付けるメッセージが空です。先に「メッセージを作成」を実行してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim targetHandle As String = ResolveTargetXAccountForDm()
            If String.IsNullOrWhiteSpace(targetHandle) Then
                MessageBox.Show(Me, "送信先の X アカウント（@ID）が未登録です。" & ControlChars.CrLf & "被写体プロパティで X アカウントを登録するか、手動コピーをご利用ください。", "Xアカウント未登録", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            ' 失敗時・手動操作時にもすぐ貼り付けできるよう先にクリップボードへコピー（STAスレッド）
            Try
                Clipboard.SetText(body)
            Catch ex As Exception
                AppLogger.WriteError("MessageComposerForm", ex, "btnOpenXDmAndPaste.Clipboard")
            End Try

            _isRunningXDm = True
            _xDmCts = New CancellationTokenSource()
            Dim ct As CancellationToken = _xDmCts.Token
            btnOpenXDmAndPaste.Text = "X DM操作を中止"
            btnOpenXDmAndPaste.BackColor = Color.FromArgb(185, 28, 28)
            btnCopyMessage.Enabled = False
            btnCreateMsg.Enabled = False
            lblStatusMsg.Text = String.Format("X DM ブラウザ操作を開始しています（@{0}）...", targetHandle)

            Dim dmResult As XBrowserDmResult = Nothing
            Try
                Dim statusCb As Action(Of String) =
                    Sub(msg As String)
                        If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
                        Try
                            BeginInvoke(New Action(Sub()
                                                       If Not IsDisposed AndAlso lblStatusMsg IsNot Nothing Then
                                                           lblStatusMsg.Text = msg
                                                       End If
                                                   End Sub))
                        Catch
                        End Try
                    End Sub

                dmResult = Await XBrowserDmService.OpenDmAndPasteMessageAsync(targetHandle, body, _cfg, statusCb, ct)
            Catch ex As Exception
                AppLogger.WriteError("MessageComposerForm", ex, "btnOpenXDmAndPaste")
                dmResult = New XBrowserDmResult() With {
                    .Success = False,
                    .Message = "X DM 操作でエラーが発生しました: " & ex.Message & "（メッセージはクリップボードにコピー済みです）"
                }
            Finally
                _isRunningXDm = False
                If _xDmCts IsNot Nothing Then
                    Try
                        _xDmCts.Dispose()
                    Catch
                    End Try
                    _xDmCts = Nothing
                End If
                If Not IsDisposed AndAlso Not Disposing Then
                    btnOpenXDmAndPaste.Text = "X DMに貼り付け"
                    btnOpenXDmAndPaste.BackColor = Color.FromArgb(15, 23, 42)
                    btnCopyMessage.Enabled = True
                    btnCreateMsg.Enabled = True
                End If
            End Try

            If IsDisposed OrElse Disposing OrElse dmResult Is Nothing Then Return

            If dmResult.Success Then
                Dim extra As String = ApplyMarkSentAndDeliveryLog("X DM貼付")
                lblStatusMsg.Text = dmResult.Message & If(String.IsNullOrWhiteSpace(extra), "", " " & extra.Replace(ControlChars.CrLf, " ").Trim())
                ' ブラウザが前面にある状態を維持するため、成功時はフォーカスを奪うモーダルダイアログを出さない
            ElseIf dmResult.Canceled Then
                lblStatusMsg.Text = dmResult.Message
            Else
                lblStatusMsg.Text = dmResult.Message
                MessageBox.Show(Me, dmResult.Message, "X DM 自動貼り付け", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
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

            Dim notice As String = "メッセージをクリップボードにコピーしました。" & ApplyMarkSentAndDeliveryLog("メッセージコピー")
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
