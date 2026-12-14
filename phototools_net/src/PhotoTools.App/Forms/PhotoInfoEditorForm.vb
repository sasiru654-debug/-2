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
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class PhotoInfoEditorForm

        Private ReadOnly _cfg As AppConfig
        Private _targetFolder As String
        Private _initialPersonIdx As Integer = 0
        Private _pair As FolderPair
        Private _doc As PhotoInfoDocument
        Private _xHistory As List(Of XHistoryEntry) = New List(Of XHistoryEntry)()
        Private _relatedFolders As List(Of RelatedModelFolder) = New List(Of RelatedModelFolder)()
        Private _currentPersonIdx As Integer = 0
        Private _isLoadingUi As Boolean = True
        Private _isDirty As Boolean = False
        Private _dualSamples As DualSampleSourceCollection = New DualSampleSourceCollection()
        Private _activeSampleSourceKey As String = ""
        Private _sampleCollection As SampleImageCollection = New SampleImageCollection()
        Private _sampleIndex As Integer = 0
        Private _sampleLoadGen As Integer = 0
        Private _lastAutoFilledCostume As String = ""

        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _targetFolder = ""
            InitializeComponent()
        End Sub

        Public Sub New(targetFolder As String, cfg As AppConfig, Optional initialPersonIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _targetFolder = If(targetFolder, "")
            _initialPersonIdx = Math.Max(0, initialPersonIndex)
            InitializeComponent()
        End Sub

        Private Sub PhotoInfoEditorForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            LoadFolderIntoEditor(_targetFolder, _initialPersonIdx)
        End Sub

        Private Function ResolvePreferredDir() As String
            If _pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder) Then Return _pair.DevFolder
                If Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso Directory.Exists(_pair.TargetFolder) Then Return _pair.TargetFolder
                If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder) Then Return _pair.ImportFolder
            End If
            If Not String.IsNullOrWhiteSpace(_targetFolder) AndAlso Directory.Exists(_targetFolder) Then Return _targetFolder
            Return ""
        End Function

        Public Function GetNavigationFolderKey() As String
            Dim p As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(p) Then p = _targetFolder
            Return ConfigService.NormalizeDirPath(p)
        End Function

        Public Function GetNavigationDateKey() As String
            If _pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DateFolderName) Then
                Return AppWindowManager.NormalizeDateKeyFromInput(_pair.DateFolderName)
            End If
            Return AppWindowManager.ResolveWorkflowDateKey(ResolveParentDateFolderForWorkflow(), _cfg)
        End Function

        Public Sub SelectPersonIndexIfValid(personIndex As Integer)
            If IsDisposed OrElse Disposing OrElse _doc Is Nothing OrElse _doc.Persons Is Nothing Then Return
            If personIndex >= 0 AndAlso personIndex < _doc.Persons.Count AndAlso personIndex <> _currentPersonIdx Then
                CommitCurrentPersonFromUi()
                _currentPersonIdx = personIndex
                RefreshPersonCombo()
                LoadPersonIntoUi(_currentPersonIdx)
            End If
        End Sub

        Public Sub ApplyExternalSceneUpdate(eventName As String, category As String)
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of String, String)(AddressOf ApplyExternalSceneUpdate), eventName, category)
                Return
            End If
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                If Not String.IsNullOrWhiteSpace(eventName) Then
                    txtEvent.Text = eventName.Trim()
                End If
                If Not String.IsNullOrWhiteSpace(category) Then
                    Dim idx As Integer = cmbCategory.Items.IndexOf(category.Trim())
                    If idx >= 0 Then cmbCategory.SelectedIndex = idx
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
        End Sub

        Private Function ResolveParentDateFolderForWorkflow() As String
            Dim startDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(startDir) Then Return ""
            Dim curr As String = ConfigService.NormalizeDirPath(startDir)
            For depth As Integer = 0 To 8
                If String.IsNullOrWhiteSpace(curr) Then Exit For
                Dim leaf As String = Path.GetFileName(curr)
                If ConfigService.IsDateFolderName(leaf) Then
                    Return curr
                End If
                curr = Path.GetDirectoryName(curr)
            Next
            If _pair IsNot Nothing AndAlso Not _pair.IsDateRootMode Then
                Dim p As String = Path.GetDirectoryName(startDir)
                If Not String.IsNullOrWhiteSpace(p) AndAlso Directory.Exists(p) Then Return p
            End If
            Return startDir
        End Function

        Private Function TryCopyToClipboard(text As String) As Boolean
            If String.IsNullOrEmpty(text) Then Return False
            Try
                Clipboard.SetText(text)
                Return True
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "Clipboard.SetText")
                MessageBox.Show(Me, "クリップボードへのコピーに失敗しました: " & ex.Message, "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return False
            End Try
        End Function

        Private Sub LoadFolderIntoEditor(folderPath As String, Optional selectPersonIndex As Integer = 0)
            _targetFolder = If(folderPath, "")
            _isLoadingUi = True
            Try
                _pair = FolderPairService.ResolvePairedFolders(_targetFolder, _cfg)
                lblPath.Text = "対象フォルダ: " & _pair.TargetFolder

                Dim readFolder As String = ""
                If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso File.Exists(Path.Combine(_pair.DevFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readFolder = _pair.DevFolder
                ElseIf Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso File.Exists(Path.Combine(_pair.TargetFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readFolder = _pair.TargetFolder
                ElseIf Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso File.Exists(Path.Combine(_pair.ImportFolder, PhotoInfoService.PhotoInfoFileName)) Then
                    readFolder = _pair.ImportFolder
                End If
                _doc = PhotoInfoService.Read(If(String.IsNullOrWhiteSpace(readFolder), ResolvePreferredDir(), readFolder))

                Dim sceneProbe As String = ResolvePreferredDir()
                Dim sc As SceneDocument = SceneService.ResolveForFolder(sceneProbe)
                If sc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                    _doc.EventName = sc.EventName
                    If Not String.IsNullOrWhiteSpace(sc.Category) Then _doc.Category = sc.Category
                End If

                Dim catIdx As Integer = cmbCategory.Items.IndexOf(_doc.Category)
                cmbCategory.SelectedIndex = If(catIdx >= 0, catIdx, 0)
                txtDate.Text = _doc.ShootDate
                txtEvent.Text = _doc.EventName
                txtMega.Text = _doc.MegaLink
                txtGiga.Text = _doc.GigaFileLink
                txtMemo.Text = _doc.Notes
                chkSent.Checked = _doc.IsSent

                If _doc.Persons.Count = 0 Then _doc.Persons.Add(New PersonEntry())
                _currentPersonIdx = If(selectPersonIndex >= 0 AndAlso selectPersonIndex < _doc.Persons.Count, selectPersonIndex, 0)
                ReloadDropdownCandidates(preserveText:=False)
                RefreshPersonCombo()
                LoadPersonIntoUi(_currentPersonIdx)
                _isDirty = False
            Finally
                _isLoadingUi = False
            End Try
            UpdateFolderRenameControlsState()
            UpdateMultiFolderButton()
            ReloadSampleImagesAsync(preserveCurrentPath:=False)
        End Sub

        Private Sub UpdateFolderRenameControlsState()
            Dim canRename As Boolean = FolderRenameService.IsRenameableSubFolder(_pair)
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                btnRenameFolderByPerson.Enabled = canRename
                chkAutoRenameOnSave.Enabled = canRename
                chkAutoRenameOnSave.Checked = (_cfg IsNot Nothing AndAlso _cfg.RenameOnEditorSave)
                If canRename Then
                    lblRenameScopeHint.Text = "3ルート・台帳連動"
                    lblRenameScopeHint.ForeColor = Color.FromArgb(15, 118, 110)
                Else
                    lblRenameScopeHint.Text = "日付フォルダは対象外"
                    lblRenameScopeHint.ForeColor = Color.FromArgb(185, 28, 28)
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
        End Sub

        Private Sub UpdateMultiFolderButton()
            _relatedFolders = New List(Of RelatedModelFolder)()
            If btnMultiFolder Is Nothing Then Return
            btnMultiFolder.Visible = False
            If _pair Is Nothing OrElse _doc Is Nothing Then Return

            Dim curModel As String = PhotoInfoService.CleanModelName(cmbName.Text)
            If String.IsNullOrWhiteSpace(curModel) AndAlso _currentPersonIdx >= 0 AndAlso _currentPersonIdx < _doc.Persons.Count Then
                curModel = PhotoInfoService.CleanModelName(_doc.Persons(_currentPersonIdx).Name)
            End If
            If String.IsNullOrWhiteSpace(curModel) Then Return

            Dim found As List(Of RelatedModelFolder) = SceneService.FindSameModelFoldersOnDate(
                _pair.TargetFolder,
                txtDate.Text.Trim(),
                curModel,
                New String() {_pair.ImportFolder, _pair.DevFolder})

            If found.Count > 1 Then
                _relatedFolders = found
                btnMultiFolder.Text = String.Format("複数あり ({0}件)", found.Count)
                btnMultiFolder.Visible = True
            End If
        End Sub

        Private Sub RefreshPersonCombo()
            Dim prev As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                cmbPersonSelect.Items.Clear()
                For i As Integer = 0 To _doc.Persons.Count - 1
                    Dim nm As String = If(String.IsNullOrWhiteSpace(_doc.Persons(i).Name), "（未入力）", _doc.Persons(i).Name)
                    cmbPersonSelect.Items.Add(String.Format("{0}人目: {1}", i + 1, nm))
                Next
                If _currentPersonIdx >= 0 AndAlso _currentPersonIdx < cmbPersonSelect.Items.Count Then
                    cmbPersonSelect.SelectedIndex = _currentPersonIdx
                End If
            Finally
                _isLoadingUi = prev
            End Try
        End Sub

        Private Sub LoadPersonIntoUi(idx As Integer)
            If idx < 0 OrElse idx >= _doc.Persons.Count Then Return
            Dim prev As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                Dim p As PersonEntry = _doc.Persons(idx)
                cmbName.Text = p.Name
                cmbCostume.Text = p.CostumeOrChar
                txtX.Text = p.XAccount
                txtComment.Text = p.Comment
                _lastAutoFilledCostume = ""
            Finally
                _isLoadingUi = prev
            End Try
        End Sub

        Private Sub CommitCurrentPersonFromUi()
            If _doc Is Nothing OrElse _currentPersonIdx < 0 OrElse _currentPersonIdx >= _doc.Persons.Count Then Return
            Dim p As PersonEntry = _doc.Persons(_currentPersonIdx)
            p.Name = PhotoInfoService.CleanModelName(cmbName.Text)
            p.CostumeOrChar = cmbCostume.Text.Trim()
            p.XAccount = PhotoInfoService.NormalizeXAccount(txtX.Text)
            p.XUrl = PhotoInfoService.BuildXUrl(p.XAccount)
            p.Comment = txtComment.Text.Trim()
        End Sub

        Private Sub MarkDirty(sender As Object, e As EventArgs) Handles cmbCategory.SelectedIndexChanged, txtDate.TextChanged, txtMega.TextChanged, txtGiga.TextChanged, txtMemo.TextChanged, cmbName.TextChanged, cmbCostume.TextChanged, cmbCostume.SelectedIndexChanged, txtX.TextChanged, txtComment.TextChanged, chkSent.CheckedChanged
            If Not _isLoadingUi Then _isDirty = True
        End Sub

        Private Sub cmbPersonSelect_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbPersonSelect.SelectedIndexChanged
            If _isLoadingUi OrElse cmbPersonSelect.SelectedIndex < 0 Then Return
            CommitCurrentPersonFromUi()
            _currentPersonIdx = cmbPersonSelect.SelectedIndex
            LoadPersonIntoUi(_currentPersonIdx)
            UpdateMultiFolderButton()
        End Sub

        Private Sub TryAutoFillSameDayCostume(Optional overrideModelName As String = Nothing)
            Dim curCostume As String = cmbCostume.Text.Trim()
            Dim canOverwrite As Boolean = String.IsNullOrWhiteSpace(curCostume) OrElse
                (Not String.IsNullOrWhiteSpace(_lastAutoFilledCostume) AndAlso String.Equals(curCostume, _lastAutoFilledCostume, StringComparison.OrdinalIgnoreCase))
            If Not canOverwrite Then Return

            Dim rawModel As String = If(overrideModelName IsNot Nothing, overrideModelName, cmbName.Text)
            Dim modelName As String = PhotoInfoService.CleanModelName(rawModel)
            If String.IsNullOrWhiteSpace(modelName) Then Return

            Dim personsList As IList(Of PersonEntry) = If(_doc IsNot Nothing, _doc.Persons, Nothing)
            Dim foundCostume As String = SceneService.FindSameDayCostumeForModel(
                modelName,
                txtDate.Text.Trim(),
                _pair,
                personsList,
                _currentPersonIdx,
                _xHistory,
                _cfg.SceneHistoryPath)
            If Not String.IsNullOrWhiteSpace(foundCostume) Then
                cmbCostume.Text = foundCostume
                _lastAutoFilledCostume = foundCostume
                _isDirty = True
            End If
        End Sub

        Private Sub TryAutoFillForSelectedModel(Optional overrideModelName As String = Nothing)
            Dim rawModel As String = If(overrideModelName IsNot Nothing, overrideModelName, cmbName.Text)
            Dim selectedName As String = PhotoInfoService.CleanModelName(rawModel)
            If String.IsNullOrWhiteSpace(selectedName) Then Return

            If String.IsNullOrWhiteSpace(txtX.Text) Then
                Dim hit As XHistoryEntry = _xHistory.FirstOrDefault(Function(x) String.Equals(x.Name, selectedName, StringComparison.OrdinalIgnoreCase))
                If hit IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(hit.XAccount) Then
                    txtX.Text = hit.XAccount
                    _isDirty = True
                End If
            End If

            TryAutoFillSameDayCostume(selectedName)
        End Sub

        Private Sub cmbName_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbName.SelectedIndexChanged
            If _isLoadingUi Then Return
            Dim chosen As String = If(cmbName.SelectedIndex >= 0 AndAlso cmbName.SelectedItem IsNot Nothing, cmbName.SelectedItem.ToString(), cmbName.Text)
            TryAutoFillForSelectedModel(chosen)
            UpdateMultiFolderButton()
        End Sub

        Private Sub cmbName_Leave(sender As Object, e As EventArgs) Handles cmbName.Leave
            If _isLoadingUi Then Return
            TryAutoFillForSelectedModel()
            UpdateMultiFolderButton()
        End Sub

        Private Sub btnMultiFolder_Click(sender As Object, e As EventArgs) Handles btnMultiFolder.Click
            If _relatedFolders Is Nothing OrElse _relatedFolders.Count <= 1 Then Return
            Using dlg As New RelatedFoldersDialog(_relatedFolders, _pair.TargetFolder)
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso Not String.IsNullOrWhiteSpace(dlg.SelectedFolderPath) Then
                    Dim nextPath As String = dlg.SelectedFolderPath.TrimEnd("\"c)
                    If String.Equals(nextPath, _pair.TargetFolder.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then Return
                    If Not Directory.Exists(nextPath) Then
                        MessageBox.Show(Me, "選択されたフォルダが見つかりません:" & ControlChars.CrLf & nextPath, "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End If
                    If _isDirty Then
                        Dim ans As DialogResult = MessageBox.Show(Me, "未保存の変更があります。保存してからフォルダを切り替えますか？", "確認", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                        If ans = DialogResult.Cancel Then Return
                        If ans = DialogResult.Yes Then SaveAll(False)
                    End If
                    LoadFolderIntoEditor(nextPath)
                End If
            End Using
        End Sub

        Private Sub btnAddPerson_Click(sender As Object, e As EventArgs) Handles btnAddPerson.Click
            CommitCurrentPersonFromUi()
            _doc.Persons.Add(New PersonEntry())
            _currentPersonIdx = _doc.Persons.Count - 1
            RefreshPersonCombo()
            LoadPersonIntoUi(_currentPersonIdx)
            _isDirty = True
        End Sub

        Private Sub btnDelPerson_Click(sender As Object, e As EventArgs) Handles btnDelPerson.Click
            If _doc.Persons.Count <= 1 Then
                MessageBox.Show(Me, "最後の1人は削除できません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            _doc.Persons.RemoveAt(_currentPersonIdx)
            If _currentPersonIdx >= _doc.Persons.Count Then _currentPersonIdx = _doc.Persons.Count - 1
            RefreshPersonCombo()
            LoadPersonIntoUi(_currentPersonIdx)
            _isDirty = True
        End Sub

        Private Sub NavigateToDailyWorkflow()
            If _isDirty Then
                Dim ans As DialogResult = MessageBox.Show(
                    Me,
                    "未保存の変更があります。保存してから日次ワークフローを開きますか？" & Environment.NewLine &
                    "（はい: 保存して開く / いいえ: 保存せず開く / キャンセル: 中止）",
                    "未保存の確認",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question)
                If ans = DialogResult.Cancel Then Return
                If ans = DialogResult.Yes Then
                    Try
                        SaveAll(False)
                    Catch ex As Exception
                        AppLogger.WriteError("PhotoInfoEditorForm", ex, "NavigateToDailyWorkflow.SaveAll")
                        MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End Try
                End If
            End If

            Dim dateFolder As String = ResolveParentDateFolderForWorkflow()
            If String.IsNullOrWhiteSpace(dateFolder) OrElse Not Directory.Exists(dateFolder) Then
                MessageBox.Show(Me, "対象の日付フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Try
                AppWindowManager.OpenWorkflow(dateFolder, _cfg)
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "NavigateToDailyWorkflow")
                MessageBox.Show(Me, "日次ワークフローの起動中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnOpenWorkflow_Click(sender As Object, e As EventArgs) Handles btnOpenWorkflow.Click
            NavigateToDailyWorkflow()
        End Sub

        Private Sub btnOpenDailyScene_Click(sender As Object, e As EventArgs) Handles btnOpenDailyScene.Click
            NavigateToDailyWorkflow()
        End Sub

        Private Sub btnGetMega_Click(sender As Object, e As EventArgs) Handles btnGetMega.Click
            Dim targetDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Using dlg As New MegaProgressDialog(targetDir, _cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.ExportResult IsNot Nothing AndAlso dlg.ExportResult.Success Then
                    txtMega.Text = dlg.ExportResult.ShareUrl
                    TryCopyToClipboard(dlg.ExportResult.ShareUrl)
                    _isDirty = True
                    MessageBox.Show(Me, "MEGAリンクを取得し、クリップボードへコピーしました。" & ControlChars.CrLf & ControlChars.CrLf & dlg.ExportResult.ShareUrl,
                                    "MEGAリンク取得完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        End Sub

        Private Sub btnCopyMega_Click(sender As Object, e As EventArgs) Handles btnCopyMega.Click
            Dim u As String = txtMega.Text.Trim()
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "MEGAリンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        Private Sub btnOpenMega_Click(sender As Object, e As EventArgs) Handles btnOpenMega.Click
            Dim u As String = txtMega.Text.Trim()
            If String.IsNullOrWhiteSpace(u) Then
                MessageBox.Show(Me, "MEGAリンクが入力されていません。先に「リンク取得/診断」または手入力でURLを設定してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If Not Regex.IsMatch(u, "^https?://", RegexOptions.IgnoreCase) Then
                MessageBox.Show(Me, "有効なURL（http:// または https://）を入力してください。" & ControlChars.CrLf & ControlChars.CrLf & "入力値: " & u, "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(u) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "MEGAリンクを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnSendGiga_Click(sender As Object, e As EventArgs) Handles btnSendGiga.Click
            Dim targetDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(targetDir) OrElse Not Directory.Exists(targetDir) Then
                MessageBox.Show(Me, "アップロード対象フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            CommitCurrentPersonFromUi()
            Dim liveDoc As New PhotoInfoDocument() With {
                .FolderPath = targetDir,
                .ShootDate = txtDate.Text.Trim(),
                .EventName = txtEvent.Text.Trim()
            }
            If _doc IsNot Nothing AndAlso _doc.Persons IsNot Nothing Then
                For Each p In _doc.Persons
                    liveDoc.Persons.Add(New PersonEntry() With {
                        .Name = p.Name,
                        .CostumeOrChar = p.CostumeOrChar
                    })
                Next
            End If
            Dim suggestedZip As String = GigaFileService.BuildAutoZipFileName(liveDoc, targetDir)

            Using dlg As New GigaFileUploadForm(_cfg, New String() {targetDir}, suggestedZip)
                dlg.OnOpenMessageComposer =
                    Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                        Using compDlg As New MessageComposerForm(folders, _cfg, linkType, pw, exp, _currentPersonIdx)
                            compDlg.ShowDialog(dlg)
                        End Using
                    End Sub
                dlg.ShowDialog(Me)
                Dim res As GigaFileUploadResult = dlg.LastUploadResult
                If res IsNot Nothing AndAlso res.Success AndAlso Not String.IsNullOrWhiteSpace(res.DownloadUrl) Then
                    txtGiga.Text = res.DownloadUrl
                    Dim reloadedAfterGiga As PhotoInfoDocument = PhotoInfoService.Read(targetDir)
                    If dlg.MarkSentRequested OrElse (reloadedAfterGiga IsNot Nothing AndAlso reloadedAfterGiga.IsSent) Then
                        chkSent.Checked = True
                    End If
                    If _doc IsNot Nothing Then
                        _doc.GigaFileLink = res.DownloadUrl
                        If Not String.IsNullOrWhiteSpace(res.Password) Then _doc.DlPassword = res.Password
                        If Not String.IsNullOrWhiteSpace(res.ExpiryText) Then _doc.GigaFileExpiry = res.ExpiryText
                    End If

                    Dim passNote As String = If(Not String.IsNullOrWhiteSpace(res.Password), " / PW: " & res.Password, "")
                    Dim expNote As String = If(Not String.IsNullOrWhiteSpace(res.ExpiryText), " / 期限: " & res.ExpiryText, "")
                    Dim delNote As String = If(Not String.IsNullOrWhiteSpace(res.DeleteKey), " / 削除キー: " & res.DeleteKey, "")
                    Dim memoLine As String = "【ギガファイル便】" & res.DownloadUrl & passNote & expNote & delNote
                    Dim curMemo As String = txtMemo.Text.Trim()
                    If String.IsNullOrWhiteSpace(curMemo) Then
                        txtMemo.Text = memoLine
                    ElseIf curMemo.IndexOf(res.DownloadUrl, StringComparison.OrdinalIgnoreCase) < 0 Then
                        txtMemo.Text = curMemo & ControlChars.CrLf & memoLine
                    End If
                    _isDirty = True
                End If
            End Using
        End Sub

        Private Sub btnCopyGiga_Click(sender As Object, e As EventArgs) Handles btnCopyGiga.Click
            Dim u As String = txtGiga.Text.Trim()
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "ギガファイル便リンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        Private Sub btnLookupChar_Click(sender As Object, e As EventArgs) Handles btnLookupChar.Click
            Dim imgFolder As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(imgFolder) Then
                MessageBox.Show(Me, "写真フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Using dlg As New CharacterLookupDialog(imgFolder, _cfg)
                    If dlg.ShowDialog(Me) = DialogResult.OK AndAlso Not String.IsNullOrWhiteSpace(dlg.SelectedResultText) Then
                        cmbCostume.Text = dlg.SelectedResultText
                        _isDirty = True
                    End If
                End Using
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "btnLookupChar_Click")
                MessageBox.Show(Me, "AIキャラ名判定画面の表示中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Async Sub btnFetchX_Click(sender As Object, e As EventArgs) Handles btnFetchX.Click
            Dim xRaw As String = txtX.Text.Trim()
            If String.IsNullOrWhiteSpace(xRaw) Then
                MessageBox.Show(Me, "Xアカウントを入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim normX As String = PhotoInfoService.NormalizeXAccount(xRaw)
            btnFetchX.Enabled = False
            Try
                Dim fetched As String = Await XHistoryService.FetchDisplayNameAsync(xRaw)
                If Not String.IsNullOrWhiteSpace(fetched) Then
                    cmbName.Text = fetched
                    txtX.Text = normX
                    TryAutoFillSameDayCostume()
                    CommitCurrentPersonFromUi()
                    RefreshPersonCombo()
                    _isDirty = True
                    XHistoryService.UpsertHistory(_cfg.XHistoryPath, fetched, normX, txtDate.Text.Trim(), cmbCostume.Text.Trim())
                    ReloadDropdownCandidates(preserveText:=True)
                    UpdateMultiFolderButton()
                Else
                    Dim cached As XHistoryEntry = XHistoryService.TryFindByAccount(_xHistory, xRaw)
                    If cached IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cached.Name) Then
                        cmbName.Text = cached.Name
                        txtX.Text = normX
                        TryAutoFillSameDayCostume()
                        CommitCurrentPersonFromUi()
                        RefreshPersonCombo()
                        _isDirty = True
                        UpdateMultiFolderButton()
                        MessageBox.Show(Me, "Xへのオンライン取得に失敗したため、過去の登録履歴から表示名を補完しました: " & cached.Name, "履歴から補完", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Else
                        MessageBox.Show(Me, "Xから表示名を取得できませんでした。" & ControlChars.CrLf & "アカウントID・URLを確認するか、モデル名を直接入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    End If
                End If
            Finally
                btnFetchX.Enabled = True
            End Try
        End Sub

        Private Sub ReloadDropdownCandidates(preserveText As Boolean)
            Dim prevName As String = cmbName.Text
            Dim prevCostume As String = cmbCostume.Text
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                _xHistory = XHistoryService.LoadHistory(_cfg.XHistoryPath)
                Dim sceneCands As SceneHistoryCandidates = SceneService.LoadHistoryCandidates(_cfg.SceneHistoryPath)
                Dim personsList As IEnumerable(Of PersonEntry) = If(_doc IsNot Nothing, _doc.Persons, Nothing)
                Dim sameDay As Tuple(Of List(Of String), List(Of String)) = SceneService.CollectSameDayCandidates(txtDate.Text.Trim(), _pair, personsList)

                Dim seenNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                cmbName.BeginUpdate()
                Try
                    cmbName.Items.Clear()
                    For Each nm In sameDay.Item2
                        If Not String.IsNullOrWhiteSpace(nm) AndAlso seenNames.Add(nm) Then cmbName.Items.Add(nm)
                    Next
                    For Each entry In _xHistory
                        If Not String.IsNullOrWhiteSpace(entry.Name) AndAlso seenNames.Add(entry.Name) Then cmbName.Items.Add(entry.Name)
                    Next
                    For Each nm In sceneCands.Models
                        If Not String.IsNullOrWhiteSpace(nm) AndAlso seenNames.Add(nm) Then cmbName.Items.Add(nm)
                    Next
                Finally
                    cmbName.EndUpdate()
                End Try

                Dim seenCostumes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                cmbCostume.BeginUpdate()
                Try
                    cmbCostume.Items.Clear()
                    For Each cs In sameDay.Item1
                        If Not String.IsNullOrWhiteSpace(cs) AndAlso seenCostumes.Add(cs) Then cmbCostume.Items.Add(cs)
                    Next
                    For Each cs In sceneCands.Costumes
                        If Not String.IsNullOrWhiteSpace(cs) AndAlso seenCostumes.Add(cs) Then cmbCostume.Items.Add(cs)
                    Next
                    For Each entry In _xHistory
                        If Not String.IsNullOrWhiteSpace(entry.CostumeOrChar) AndAlso seenCostumes.Add(entry.CostumeOrChar) Then cmbCostume.Items.Add(entry.CostumeOrChar)
                    Next
                Finally
                    cmbCostume.EndUpdate()
                End Try

                If preserveText Then
                    cmbName.Text = prevName
                    cmbCostume.Text = prevCostume
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
        End Sub

        Private Sub btnHistoryX_Click(sender As Object, e As EventArgs) Handles btnHistoryX.Click
            Using dlg As New XHistorySearchDialog(_cfg, txtDate.Text.Trim())
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.SelectedEntry IsNot Nothing Then
                    Dim sel As XHistoryEntry = dlg.SelectedEntry
                    If Not String.IsNullOrWhiteSpace(sel.XAccount) Then
                        txtX.Text = PhotoInfoService.NormalizeXAccount(sel.XAccount)
                    End If
                    If Not String.IsNullOrWhiteSpace(sel.Name) Then
                        cmbName.Text = PhotoInfoService.CleanModelName(sel.Name)
                    End If
                    TryAutoFillSameDayCostume()
                    If String.IsNullOrWhiteSpace(cmbCostume.Text) AndAlso
                       SceneService.AreSameShootDate(sel.LastDate, txtDate.Text.Trim()) AndAlso
                       Not String.IsNullOrWhiteSpace(sel.CostumeOrChar) Then
                        cmbCostume.Text = sel.CostumeOrChar
                    End If
                    CommitCurrentPersonFromUi()
                    RefreshPersonCombo()
                    _isDirty = True
                    UpdateMultiFolderButton()
                End If
            End Using
        End Sub

        Private Sub btnOpenX_Click(sender As Object, e As EventArgs) Handles btnOpenX.Click
            Dim url As String = PhotoInfoService.BuildXUrl(txtX.Text)
            If String.IsNullOrWhiteSpace(url) Then
                MessageBox.Show(Me, "有効なXアカウントを入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "Xページを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnOpenDevFolder_Click(sender As Object, e As EventArgs) Handles btnOpenDevFolder.Click
            Dim dir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(dir) Then
                MessageBox.Show(Me, "開くフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dir & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnCreateMessage_Click(sender As Object, e As EventArgs) Handles btnCreateMessage.Click
            If _isDirty Then
                Try
                    SaveAll(False)
                Catch ex As Exception
                    AppLogger.WriteError("PhotoInfoEditorForm", ex, "btnCreateMessage_Click.SaveAll")
                    MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return
                End Try
            End If
            Dim targetDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Using dlg As New MessageComposerForm(New List(Of String) From {targetDir}, _cfg, "", If(_doc IsNot Nothing, _doc.DlPassword, ""), If(_doc IsNot Nothing, _doc.GigaFileExpiry, ""), _currentPersonIdx)
                dlg.ShowDialog(Me)
            End Using
            ' 送付済み更新を画面に再反映
            Dim reloaded As PhotoInfoDocument = PhotoInfoService.Read(targetDir)
            _isLoadingUi = True
            chkSent.Checked = reloaded.IsSent
            txtMega.Text = reloaded.MegaLink
            _isLoadingUi = False
        End Sub

        Private Sub SaveAll(showSuccessMsg As Boolean)
            CommitCurrentPersonFromUi()
            _doc.Category = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "イベント")
            _doc.ShootDate = txtDate.Text.Trim()
            _doc.EventName = txtEvent.Text.Trim()
            _doc.MegaLink = txtMega.Text.Trim()
            _doc.GigaFileLink = txtGiga.Text.Trim()
            _doc.Notes = txtMemo.Text.Trim()
            _doc.IsSent = chkSent.Checked
            _doc.HasExplicitSentStatus = True

            FolderPairService.SavePhotoInfoAndSyncLedger(_doc, _pair, _cfg)
            AppLogger.Write("PhotoInfoEditorForm", String.Format("写真情報保存＆台帳同期完了: Target={0}, Persons={1}, Sent={2}",
                                                                 If(_pair IsNot Nothing, _pair.RelativePath, _targetFolder),
                                                                 If(_doc IsNot Nothing AndAlso _doc.Persons IsNot Nothing, _doc.Persons.Count, 0),
                                                                 If(_doc IsNot Nothing, _doc.IsSent, False)), "INFO")
            ReloadDropdownCandidates(preserveText:=True)
            RefreshPersonCombo()
            UpdateMultiFolderButton()
            _isDirty = False
            AppWindowManager.NotifyPhotoInfoSaved(GetNavigationDateKey())

            Dim renamedOnSave As Boolean = False
            If showSuccessMsg AndAlso chkAutoRenameOnSave.Enabled AndAlso chkAutoRenameOnSave.Checked AndAlso FolderRenameService.IsRenameableSubFolder(_pair) Then
                renamedOnSave = TryInvokeFolderRenameByPerson(isTriggeredBySave:=True)
            End If

            If showSuccessMsg AndAlso Not renamedOnSave Then
                MessageBox.Show(Me, "写真情報.txt（ペア同期）および Excel 台帳を保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        Private Sub chkAutoRenameOnSave_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoRenameOnSave.CheckedChanged
            If _isLoadingUi OrElse _cfg Is Nothing Then Return
            _cfg.RenameOnEditorSave = chkAutoRenameOnSave.Checked
            Try
                ConfigService.Save(_cfg)
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "SaveRenameOnEditorSave")
            End Try
        End Sub

        Private Sub btnRenameFolderByPerson_Click(sender As Object, e As EventArgs) Handles btnRenameFolderByPerson.Click
            TryInvokeFolderRenameByPerson(isTriggeredBySave:=False)
        End Sub

        Private Function TryInvokeFolderRenameByPerson(isTriggeredBySave As Boolean) As Boolean
            If Not FolderRenameService.IsRenameableSubFolder(_pair) Then
                If Not isTriggeredBySave Then
                    MessageBox.Show(Me, "日付フォルダ名は変更対象外です。子フォルダまたは孫フォルダを開いて実行してください。", "対象外", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
                Return False
            End If

            CommitCurrentPersonFromUi()
            Dim opts As FolderRenameOptions = FolderRenameService.CreateOptionsFromConfig(_cfg)
            Dim plan As FolderRenamePlanItem = FolderRenameService.BuildSinglePlan(_pair, _doc, opts)

            If isTriggeredBySave Then
                ' 保存時自動連携では、名前・キャラ未入力または既に同じフォルダ名なら確認ダイアログを出さずにスキップ
                If plan.Status = FolderRenameStatus.NoInfo OrElse plan.Status = FolderRenameStatus.Unchanged Then
                    Return False
                End If
            End If

            Dim relSub As String = FolderRenameService.NormalizeRelativeSubPath(_pair.SubFolderRelative)
            Dim importDateDir As String = FolderRenameService.ResolveDateRootFolder(_pair.ImportFolder, relSub)
            Dim rawDateDir As String = FolderRenameService.ResolveDateRootFolder(_pair.RawFolder, relSub)
            Dim devDateDir As String = FolderRenameService.ResolveDateRootFolder(_pair.DevFolder, relSub)

            Dim singleList As New List(Of FolderRenamePlanItem) From {plan}
            Using dlg As New FolderRenameDialog(_pair.DateFolderName, importDateDir, rawDateDir, devDateDir, singleList, _cfg, isSingleMode:=True)
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return False
                Dim res As FolderRenameBatchResult = dlg.ExecutionResult
                If res Is Nothing OrElse res.RenamedItems.Count = 0 Then
                    If res IsNot Nothing AndAlso res.Errors.Count > 0 Then
                        MessageBox.Show(Me, "フォルダ名変更でエラーが発生しました:" & Environment.NewLine & String.Join(Environment.NewLine, res.Errors), "変更エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End If
                    Return False
                End If

                Dim execItem As FolderRenameExecutedItem = res.RenamedItems(0)
                RebindEditorAfterFolderRename(execItem, importDateDir, rawDateDir, devDateDir)

                Dim msg As String = String.Format("フォルダ名を「{0}」→「{1}」へ変更しました。{2}連動ルート: {3} / 台帳更新: {4} 行",
                                                  execItem.OldLeafName,
                                                  execItem.NewLeafName,
                                                  Environment.NewLine,
                                                  String.Join(" / ", execItem.MovedRoots),
                                                  res.LedgerUpdatedRows)
                If isTriggeredBySave Then
                    msg = "写真情報.txt および Excel 台帳を保存し、" & Environment.NewLine & msg
                End If
                If res.Errors.Count > 0 Then
                    msg &= Environment.NewLine & Environment.NewLine & "一部警告:" & Environment.NewLine & String.Join(Environment.NewLine, res.Errors)
                End If
                MessageBox.Show(Me, msg, "フォルダ名変更完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return True
            End Using
        End Function

        Private Sub RebindEditorAfterFolderRename(execItem As FolderRenameExecutedItem,
                                                  importDateDir As String,
                                                  rawDateDir As String,
                                                  devDateDir As String)
            If execItem Is Nothing Then Return
            Dim newRel As String = execItem.NewRelativeSubPath
            Dim nextTarget As String = ""

            If Not String.IsNullOrWhiteSpace(_targetFolder) Then
                Dim parentDir As String = Path.GetDirectoryName(_targetFolder.TrimEnd("\"c))
                If Not String.IsNullOrWhiteSpace(parentDir) Then
                    Dim cand As String = Path.Combine(parentDir, execItem.NewLeafName)
                    If Directory.Exists(cand) Then nextTarget = cand
                End If
            End If
            If String.IsNullOrWhiteSpace(nextTarget) AndAlso Not String.IsNullOrWhiteSpace(devDateDir) Then
                Dim cand As String = Path.Combine(devDateDir, newRel)
                If Directory.Exists(cand) Then nextTarget = cand
            End If
            If String.IsNullOrWhiteSpace(nextTarget) AndAlso Not String.IsNullOrWhiteSpace(importDateDir) Then
                Dim cand As String = Path.Combine(importDateDir, newRel)
                If Directory.Exists(cand) Then nextTarget = cand
            End If
            If String.IsNullOrWhiteSpace(nextTarget) AndAlso Not String.IsNullOrWhiteSpace(rawDateDir) Then
                Dim cand As String = Path.Combine(rawDateDir, newRel)
                If Directory.Exists(cand) Then nextTarget = cand
            End If
            If String.IsNullOrWhiteSpace(nextTarget) Then Return

            _targetFolder = nextTarget
            _pair = FolderPairService.ResolvePairedFolders(nextTarget, _cfg)
            If _doc IsNot Nothing Then
                _doc.FolderPath = nextTarget
                _doc.FolderName = execItem.NewLeafName
            End If
            lblPath.Text = "対象フォルダ: " & _pair.TargetFolder
            Me.Text = "被写体プロパティ - " & Path.GetFileName(_pair.TargetFolder.TrimEnd("\"c))
            UpdateFolderRenameControlsState()
            UpdateMultiFolderButton()
            ReloadSampleImagesAsync(preserveCurrentPath:=False)
            AppWindowManager.NotifyPhotoInfoSaved(GetNavigationDateKey())
        End Sub

        Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
            Try
                SaveAll(True)
            Catch ex As Exception
                MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        Private Sub PhotoInfoEditorForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            If _isDirty Then
                Dim ans As DialogResult = MessageBox.Show(Me, "未保存の変更があります。保存して閉じますか？", "確認", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                If ans = DialogResult.Cancel Then
                    e.Cancel = True
                ElseIf ans = DialogResult.Yes Then
                    Try
                        SaveAll(False)
                    Catch ex As Exception
                        AppLogger.WriteError("PhotoInfoEditorForm", ex, "FormClosing.SaveAll")
                        MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        e.Cancel = True
                    End Try
                End If
            End If
        End Sub

        Private Sub btnOpenPsEditor_Click(sender As Object, e As EventArgs) Handles btnOpenPsEditor.Click
            If _isDirty Then
                Dim ans As DialogResult = MessageBox.Show(
                    Me,
                    "未保存の変更があります。保存してからPS版を開きますか？" & Environment.NewLine &
                    "（はい: 保存して開く / いいえ: 保存せず開く / キャンセル: 中止）",
                    "未保存の確認",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question)
                If ans = DialogResult.Cancel Then Return
                If ans = DialogResult.Yes Then
                    Try
                        SaveAll(False)
                    Catch ex As Exception
                        MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End Try
                End If
            End If

            Dim targetDir As String = ""
            If _pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder) Then
                    targetDir = _pair.DevFolder
                ElseIf Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso Directory.Exists(_pair.TargetFolder) Then
                    targetDir = _pair.TargetFolder
                End If
            End If
            If String.IsNullOrWhiteSpace(targetDir) AndAlso Not String.IsNullOrWhiteSpace(_targetFolder) AndAlso Directory.Exists(_targetFolder) Then
                targetDir = _targetFolder
            End If

            PsLauncherService.LaunchWithInteractiveFallback(Me, PsLaunchTarget.PhotoInfoEditor, _cfg, targetDir)
        End Sub

        ' ======================================================================
        ' サンプル画像プレビュー (現像後優先・取込元切替可 / サムネ一覧 / クリック拡大)
        ' ======================================================================
        Private Async Sub ReloadSampleImagesAsync(Optional preserveCurrentPath As Boolean = False)
            _sampleLoadGen += 1
            Dim gen As Integer = _sampleLoadGen
            Dim prevPath As String = ""
            If preserveCurrentPath AndAlso _sampleCollection IsNot Nothing AndAlso _sampleIndex >= 0 AndAlso _sampleIndex < _sampleCollection.ImagePaths.Count Then
                prevPath = _sampleCollection.ImagePaths(_sampleIndex)
            End If

            btnSampleSourceSwitch.Text = "検索中..."
            btnSampleSourceSwitch.BackColor = Color.FromArgb(226, 232, 240)
            btnSampleSourceSwitch.ForeColor = Color.FromArgb(71, 85, 105)
            btnSampleSourceSwitch.Enabled = False
            btnSampleGallery.Enabled = False
            btnSamplePrev.Enabled = False
            btnSampleNext.Enabled = False
            btnSampleZoom.Enabled = False
            If picSample.Image Is Nothing Then
                lblSampleEmpty.Text = "サンプル画像を検索中..."
                lblSampleEmpty.Visible = True
            End If

            Dim pairSnapshot As FolderPair = _pair
            Dim fallbackDir As String = _targetFolder
            Dim dual As DualSampleSourceCollection = Nothing
            Try
                dual = Await Task.Run(Function() SampleImageService.ResolveBothSources(pairSnapshot, fallbackDir))
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "ReloadSampleImagesAsync")
                dual = New DualSampleSourceCollection()
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _sampleLoadGen Then Return

            _dualSamples = If(dual, New DualSampleSourceCollection())
            If Not preserveCurrentPath OrElse String.IsNullOrWhiteSpace(_activeSampleSourceKey) Then
                _activeSampleSourceKey = _dualSamples.DefaultSourceKey
            Else
                Dim curCol As SampleImageCollection = _dualSamples.GetCollectionByKey(_activeSampleSourceKey)
                If curCol Is Nothing OrElse (curCol.ImagePaths.Count = 0 AndAlso String.IsNullOrWhiteSpace(curCol.SourceDirectory)) Then
                    _activeSampleSourceKey = _dualSamples.DefaultSourceKey
                End If
            End If

            ApplyActiveSampleSource(prevPath)
        End Sub

        Private Sub ApplyActiveSampleSource(Optional preferPath As String = "", Optional preferIndex As Integer = -1)
            If _dualSamples Is Nothing Then _dualSamples = New DualSampleSourceCollection()
            _sampleCollection = _dualSamples.GetCollectionByKey(_activeSampleSourceKey)
            If _sampleCollection Is Nothing Then _sampleCollection = New SampleImageCollection()

            Dim canSwitch As Boolean = _dualSamples.DevExists AndAlso _dualSamples.ImportExists
            Dim anySourceExists As Boolean = _dualSamples.DevExists OrElse _dualSamples.ImportExists OrElse (_dualSamples.FallbackCollection IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_dualSamples.FallbackCollection.SourceDirectory))
            btnSampleGallery.Enabled = anySourceExists

            Dim srcLabel As String = If(String.IsNullOrWhiteSpace(_sampleCollection.SourceLabel), "対象フォルダ", _sampleCollection.SourceLabel)
            Dim switchMark As String = If(canSwitch, " ⇄", "")
            btnSampleSourceSwitch.Enabled = canSwitch

            If _sampleCollection.ImagePaths.Count = 0 Then
                _sampleIndex = 0
                ReplaceSamplePreviewImage(Nothing)
                If _sampleCollection.RawFileCount > 0 Then
                    btnSampleSourceSwitch.Text = String.Format("{0} RAW{1}", srcLabel, switchMark)
                    btnSampleSourceSwitch.BackColor = Color.FromArgb(254, 243, 199)
                    btnSampleSourceSwitch.ForeColor = Color.FromArgb(146, 64, 14)
                    lblSampleEmpty.Text = String.Format("表示可能な画像 (JPEG/PNG等) がありません。{0}{0}RAWファイルのみ検出: {1} 件", Environment.NewLine, _sampleCollection.RawFileCount)
                Else
                    btnSampleSourceSwitch.Text = If(canSwitch, String.Format("{0} 0枚{1}", srcLabel, switchMark), "画像なし")
                    btnSampleSourceSwitch.BackColor = Color.FromArgb(226, 232, 240)
                    btnSampleSourceSwitch.ForeColor = Color.FromArgb(71, 85, 105)
                    lblSampleEmpty.Text = String.Format("「{0}」にサンプル画像が見つかりませんでした。", srcLabel)
                End If
                If canSwitch Then
                    Dim otherKey As String = If(String.Equals(_activeSampleSourceKey, "Dev", StringComparison.OrdinalIgnoreCase), "Import", "Dev")
                    Dim otherCol As SampleImageCollection = _dualSamples.GetCollectionByKey(otherKey)
                    If otherCol IsNot Nothing AndAlso otherCol.ImagePaths.Count > 0 Then
                        lblSampleEmpty.Text &= String.Format("{0}{0}※「{1}」に {2} 枚あります（上のボタンで切替可）", Environment.NewLine, otherCol.SourceLabel, otherCol.ImagePaths.Count)
                    End If
                End If
                toolTip1.SetToolTip(btnSampleSourceSwitch, If(canSwitch, "クリックで「現像後」と「取込元」を切り替えます", "取得元フォルダ: " & _sampleCollection.SourceDirectory))
                lblSampleEmpty.Visible = True
                lblSampleFileName.Text = ""
                lblSampleMeta.Text = "0 件"
                btnSamplePrev.Enabled = False
                btnSampleNext.Enabled = False
                btnSampleZoom.Enabled = False
                picSample.Cursor = Cursors.Default
                Return
            End If

            Dim nextIdx As Integer = 0
            If preferIndex >= 0 AndAlso preferIndex < _sampleCollection.ImagePaths.Count Then
                nextIdx = preferIndex
            ElseIf Not String.IsNullOrWhiteSpace(preferPath) Then
                Dim hitIdx As Integer = _sampleCollection.ImagePaths.FindIndex(Function(p) String.Equals(p, preferPath, StringComparison.OrdinalIgnoreCase))
                If hitIdx >= 0 Then nextIdx = hitIdx
            End If
            _sampleIndex = nextIdx

            btnSampleSourceSwitch.Text = String.Format("{0} {1}枚{2}", srcLabel, _sampleCollection.ImagePaths.Count, switchMark)
            If String.Equals(srcLabel, "現像後", StringComparison.Ordinal) Then
                btnSampleSourceSwitch.BackColor = Color.FromArgb(15, 118, 110)
                btnSampleSourceSwitch.ForeColor = Color.White
            Else
                btnSampleSourceSwitch.BackColor = Color.FromArgb(37, 99, 235)
                btnSampleSourceSwitch.ForeColor = Color.White
            End If
            toolTip1.SetToolTip(btnSampleSourceSwitch,
                If(canSwitch,
                   String.Format("取得元: {0}（クリックで現像後/取込元を切替）", _sampleCollection.SourceDirectory),
                   "取得元フォルダ: " & _sampleCollection.SourceDirectory))

            Dim hasMulti As Boolean = (_sampleCollection.ImagePaths.Count > 1)
            btnSamplePrev.Enabled = hasMulti
            btnSampleNext.Enabled = hasMulti
            btnSampleZoom.Enabled = True
            picSample.Cursor = Cursors.Hand

            ShowSampleImageAtIndexAsync(_sampleIndex)
        End Sub

        Private Async Sub ShowSampleImageAtIndexAsync(index As Integer)
            If _sampleCollection Is Nothing OrElse _sampleCollection.ImagePaths.Count = 0 Then Return
            If index < 0 OrElse index >= _sampleCollection.ImagePaths.Count Then Return

            _sampleLoadGen += 1
            Dim gen As Integer = _sampleLoadGen
            _sampleIndex = index

            Dim filePath As String = _sampleCollection.ImagePaths(index)
            Dim fileName As String = Path.GetFileName(filePath)
            lblSampleFileName.Text = fileName
            toolTip1.SetToolTip(lblSampleFileName, filePath)
            lblSampleMeta.Text = String.Format("{0} / {1}  読込中...", index + 1, _sampleCollection.ImagePaths.Count)
            If picSample.Image Is Nothing Then
                lblSampleEmpty.Text = "画像を読み込み中..."
                lblSampleEmpty.Visible = True
            End If

            Dim loaded As SampleImageLoadResult = Nothing
            Dim errMsg As String = ""
            Try
                loaded = Await Task.Run(Function() SampleImageService.LoadOrientedPreviewBitmap(filePath, 960))
            Catch ex As Exception
                errMsg = ex.Message
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _sampleLoadGen Then
                If loaded IsNot Nothing Then loaded.Dispose()
                Return
            End If

            If loaded IsNot Nothing AndAlso loaded.Bitmap IsNot Nothing Then
                Dim bmp As Bitmap = loaded.Bitmap
                loaded.Bitmap = Nothing
                ReplaceSamplePreviewImage(bmp)
                lblSampleEmpty.Visible = False
                lblSampleMeta.Text = String.Format("{0} / {1}  |  {2}×{3}  |  クリックで拡大",
                    index + 1,
                    _sampleCollection.ImagePaths.Count,
                    loaded.OriginalWidth,
                    loaded.OriginalHeight)
                loaded.Dispose()
            Else
                ReplaceSamplePreviewImage(Nothing)
                lblSampleEmpty.Text = If(String.IsNullOrWhiteSpace(errMsg),
                    "画像を読み込めませんでした。",
                    "画像を読み込めませんでした:" & Environment.NewLine & errMsg)
                lblSampleEmpty.Visible = True
                lblSampleMeta.Text = String.Format("{0} / {1}", index + 1, _sampleCollection.ImagePaths.Count)
            End If
        End Sub

        Private Sub ReplaceSamplePreviewImage(nextImg As Image)
            Dim prev As Image = picSample.Image
            picSample.Image = nextImg
            If prev IsNot Nothing Then
                prev.Dispose()
            End If
        End Sub

        Private Sub NavigateSample(delta As Integer)
            If _sampleCollection Is Nothing OrElse _sampleCollection.ImagePaths.Count <= 1 Then Return
            Dim count As Integer = _sampleCollection.ImagePaths.Count
            Dim nextIdx As Integer = (_sampleIndex + delta + count) Mod count
            ShowSampleImageAtIndexAsync(nextIdx)
        End Sub

        Private Sub OpenSampleLightbox()
            If _sampleCollection Is Nothing OrElse _sampleCollection.ImagePaths.Count = 0 Then Return
            Using dlg As New SampleImageViewerDialog(_sampleCollection.ImagePaths, _sampleIndex, _sampleCollection.SourceLabel)
                dlg.ShowDialog(Me)
                Dim syncedIdx As Integer = dlg.GetSelectedIndex()
                If syncedIdx >= 0 AndAlso syncedIdx < _sampleCollection.ImagePaths.Count AndAlso syncedIdx <> _sampleIndex Then
                    ShowSampleImageAtIndexAsync(syncedIdx)
                End If
            End Using
        End Sub

        Private Sub OpenSampleGallery()
            Dim folderName As String = If(Not String.IsNullOrWhiteSpace(_targetFolder), Path.GetFileName(_targetFolder.TrimEnd("\"c)), "")
            Using dlg As New PhotoThumbnailGalleryDialog(_pair, _targetFolder, _activeSampleSourceKey, _sampleIndex, folderName)
                dlg.ShowDialog(Me)
                Dim newSourceKey As String = dlg.GetSelectedSourceKey()
                Dim newIndex As Integer = dlg.GetSelectedIndex()
                If Not String.IsNullOrWhiteSpace(newSourceKey) Then
                    _activeSampleSourceKey = newSourceKey
                End If
                ApplyActiveSampleSource(preferIndex:=Math.Max(0, newIndex))
            End Using
        End Sub

        Private Sub btnSampleSourceSwitch_Click(sender As Object, e As EventArgs) Handles btnSampleSourceSwitch.Click
            If _dualSamples Is Nothing OrElse Not (_dualSamples.DevExists AndAlso _dualSamples.ImportExists) Then Return
            If String.Equals(_activeSampleSourceKey, "Dev", StringComparison.OrdinalIgnoreCase) Then
                _activeSampleSourceKey = "Import"
            Else
                _activeSampleSourceKey = "Dev"
            End If
            ApplyActiveSampleSource()
        End Sub

        Private Sub btnSampleGallery_Click(sender As Object, e As EventArgs) Handles btnSampleGallery.Click
            OpenSampleGallery()
        End Sub

        Private Sub btnSamplePrev_Click(sender As Object, e As EventArgs) Handles btnSamplePrev.Click
            NavigateSample(-1)
        End Sub

        Private Sub btnSampleNext_Click(sender As Object, e As EventArgs) Handles btnSampleNext.Click
            NavigateSample(1)
        End Sub

        Private Sub btnSampleZoom_Click(sender As Object, e As EventArgs) Handles btnSampleZoom.Click
            OpenSampleLightbox()
        End Sub

        Private Sub picSample_Click(sender As Object, e As EventArgs) Handles picSample.Click
            OpenSampleLightbox()
        End Sub

        Private Sub btnSampleRefresh_Click(sender As Object, e As EventArgs) Handles btnSampleRefresh.Click
            ReloadSampleImagesAsync(preserveCurrentPath:=True)
        End Sub

        Private Sub PhotoInfoEditorForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            _sampleLoadGen += 1
            ReplaceSamplePreviewImage(Nothing)
        End Sub

    End Class

End Namespace
