Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Partial Public Class SettingsForm
        Private ReadOnly _cfg As AppConfig
        Private _templateStore As MessageTemplateStore = New MessageTemplateStore()
        Private _aiSettings As GeminiCharacterSettings = New GeminiCharacterSettings()
        Private _initialTabIndex As Integer = 0
        Private _isLoadingTemplate As Boolean = False
        Private _isLoadingMegaPreset As Boolean = False
        Private _prevTplIdx As Integer = -1
        Private _prevMegaPresetIdx As Integer = -1
        Private _isInitialized As Boolean = False

        Public Sub New()
            _cfg = New AppConfig()
            InitializeComponent()
            _isInitialized = True
        End Sub

        Public Sub New(cfg As AppConfig, Optional initialTabIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _initialTabIndex = initialTabIndex
            InitializeComponent()
            _isInitialized = True
        End Sub

        Private Sub SettingsForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            LoadConfigToUi()
            LoadTemplatesToUi()
            LoadAiSettingsToUi()

            If _initialTabIndex >= 0 AndAlso _initialTabIndex < tabMain.TabCount Then
                tabMain.SelectedIndex = _initialTabIndex
            End If
        End Sub

        Private Sub LoadConfigToUi()
            txtImportRoot1.Text = _cfg.ImportRoot1
            txtImportRoot2.Text = _cfg.ImportRoot2
            txtRawSaveRoot.Text = _cfg.RawSaveRoot
            txtRawSaveRoot2.Text = _cfg.RawSaveRoot2
            txtDevelopedRoot.Text = _cfg.DevelopedRoot
            txtRawArchiveRoot.Text = _cfg.RawArchiveRoot
            txtDevArchiveRoot.Text = _cfg.DevelopedArchiveRoot
            txtImportArchiveRoot.Text = _cfg.ImportArchiveRoot
            txtDataDir.Text = _cfg.DataDir
            txtExcelPath.Text = _cfg.ExcelPath
            txtDevelopOutputFolder.Text = _cfg.DevelopOutputFolder
            txtLuminarNeoExe.Text = _cfg.LuminarNeoExePath

            txtQ1.Text = String.Join(",", _cfg.Q1Months)
            txtQ2.Text = String.Join(",", _cfg.Q2Months)
            txtQ3.Text = String.Join(",", _cfg.Q3Months)
            txtQ4.Text = String.Join(",", _cfg.Q4Months)

            txtRawExt.Text = String.Join(",", _cfg.RawExtensions)
            txtImgExt.Text = String.Join(",", _cfg.ImageExtensions)

            txtMegaCmdPath.Text = _cfg.MegaCmdPath
            txtMegaRemoteRoot.Text = _cfg.MegaRemoteRoot
            txtMegaSyncRoot.Text = _cfg.MegaSyncRootPath
            txtMegaLogPath.Text = _cfg.MegaLogPath
            txtPsToolsRoot.Text = _cfg.PsToolsRootDir
            chkEnableFolderInfoTip.Checked = _cfg.EnableFolderInfoTip

            lblIniPathInfo.Text = "settings.ini: " & _cfg.IniPath
            UpdatePsToolsStatusLabel()
        End Sub

        Private Sub UpdatePsToolsStatusLabel()
            If lblPsToolsStatus Is Nothing OrElse txtPsToolsRoot Is Nothing Then Return
            lblPsToolsStatus.Text = PsLauncherService.GetAvailabilitySummary(_cfg, txtPsToolsRoot.Text.Trim())
        End Sub

        Private Sub BuildTemplateTokenButtons()
            If flpTplTokens Is Nothing Then Return
            flpTplTokens.Controls.Clear()
            For Each token In MessageTemplateService.PlaceholderTokens
                Dim tok As String = token
                Dim btn As New Button() With {
                    .Text = tok,
                    .AutoSize = True,
                    .Height = 22,
                    .Margin = New Padding(2, 1, 3, 2),
                    .Padding = New Padding(3, 0, 3, 0),
                    .BackColor = Color.FromArgb(241, 245, 249),
                    .FlatStyle = FlatStyle.Flat,
                    .Font = New Font("Yu Gothic UI", 8.0!, FontStyle.Regular)
                }
                AddHandler btn.Click, Sub(s, ev)
                                          If Not txtTplBody.Enabled Then Return
                                          Dim selStart As Integer = txtTplBody.SelectionStart
                                          Dim selLen As Integer = txtTplBody.SelectionLength
                                          Dim curTxt As String = txtTplBody.Text
                                          txtTplBody.Text = curTxt.Substring(0, selStart) & tok & curTxt.Substring(selStart + selLen)
                                          txtTplBody.SelectionStart = selStart + tok.Length
                                          txtTplBody.SelectionLength = 0
                                          txtTplBody.Focus()
                                      End Sub
                flpTplTokens.Controls.Add(btn)
            Next
        End Sub

        Private Sub LoadTemplatesToUi()
            BuildTemplateTokenButtons()
            _templateStore = MessageTemplateService.LoadStore(_cfg.MessageTemplatesPath)
            If _templateStore.Templates.Count = 0 Then
                _templateStore.Templates = MessageTemplateService.GetDefaultTemplates()
            End If
            If _templateStore.MegaCommentPresets Is Nothing OrElse _templateStore.MegaCommentPresets.Count = 0 Then
                _templateStore.MegaCommentPresets = MessageTemplateService.GetDefaultMegaCommentPresets()
            End If

            _prevTplIdx = -1
            RefreshTemplateList(0)
            _prevMegaPresetIdx = -1
            RefreshMegaPresetList(-1)
        End Sub

        Private Sub RefreshTemplateList(selectIndex As Integer)
            _isLoadingTemplate = True
            lstTemplates.Items.Clear()
            For Each t In _templateStore.Templates
                Dim nm As String = If(String.IsNullOrWhiteSpace(t.Name), "(無題)", t.Name.Trim())
                Dim cat As String = MessageTemplateService.NormalizeTemplateCategory(t.Category)
                Dim suffix As String = If(t.IsDefault, " ★", "")
                lstTemplates.Items.Add("[" & cat & "] " & nm & suffix)
            Next
            _isLoadingTemplate = False

            Dim hasItems As Boolean = (lstTemplates.Items.Count > 0)
            txtTplName.Enabled = hasItems
            cmbTplCategory.Enabled = hasItems
            chkTplDefault.Enabled = hasItems
            txtTplBody.Enabled = hasItems
            btnDupTemplate.Enabled = hasItems
            btnDeleteTemplate.Enabled = hasItems

            If hasItems Then
                Dim idx As Integer = Math.Max(0, Math.Min(selectIndex, lstTemplates.Items.Count - 1))
                _isLoadingTemplate = True
                lstTemplates.SelectedIndex = idx
                _prevTplIdx = idx
                _isLoadingTemplate = False
                BindSelectedTemplate()
            Else
                _prevTplIdx = -1
                txtTplName.Text = ""
                txtTplBody.Text = ""
                chkTplDefault.Checked = False
            End If
        End Sub

        Private Sub BindSelectedTemplate()
            Dim idx As Integer = lstTemplates.SelectedIndex
            If idx < 0 OrElse idx >= _templateStore.Templates.Count Then Return
            Dim item As MessageTemplateItem = _templateStore.Templates(idx)
            _isLoadingTemplate = True
            txtTplName.Text = item.Name
            Dim normCat As String = MessageTemplateService.NormalizeTemplateCategory(item.Category)
            Dim catIdx As Integer = cmbTplCategory.Items.IndexOf(normCat)
            cmbTplCategory.SelectedIndex = If(catIdx >= 0, catIdx, 0)
            chkTplDefault.Checked = item.IsDefault
            txtTplBody.Text = EncodingHelper.NormalizeCrlf(If(item.Body, ""))
            _isLoadingTemplate = False
        End Sub

        Private Sub CommitMegaPresetAt(idx As Integer)
            If idx < 0 OrElse idx >= _templateStore.MegaCommentPresets.Count Then Return
            Dim mp As MegaCommentPreset = _templateStore.MegaCommentPresets(idx)
            mp.Name = If(String.IsNullOrWhiteSpace(txtMegaPresetName.Text), "無題パターン", txtMegaPresetName.Text.Trim())
            mp.Body = EncodingHelper.NormalizeCrlf(txtMegaPresetBody.Text)
            If chkMegaPresetDefault.Checked Then
                _templateStore.DefaultMegaCommentId = mp.Id
            End If
        End Sub

        Private Sub RefreshMegaPresetList(selectIndex As Integer)
            _isLoadingMegaPreset = True
            cmbDefaultMegaPreset.Items.Clear()
            Dim defIdx As Integer = 0
            For i As Integer = 0 To _templateStore.MegaCommentPresets.Count - 1
                Dim p As MegaCommentPreset = _templateStore.MegaCommentPresets(i)
                Dim isDef As Boolean = String.Equals(p.Id, _templateStore.DefaultMegaCommentId, StringComparison.OrdinalIgnoreCase)
                If isDef Then defIdx = i
                cmbDefaultMegaPreset.Items.Add(p.Name & If(isDef, " ★既定", ""))
            Next
            If cmbDefaultMegaPreset.Items.Count > 0 Then
                Dim idx As Integer = If(selectIndex >= 0 AndAlso selectIndex < cmbDefaultMegaPreset.Items.Count, selectIndex, defIdx)
                cmbDefaultMegaPreset.SelectedIndex = idx
                _prevMegaPresetIdx = idx
                Dim cur As MegaCommentPreset = _templateStore.MegaCommentPresets(idx)
                txtMegaPresetName.Text = cur.Name
                txtMegaPresetBody.Text = EncodingHelper.NormalizeCrlf(If(cur.Body, ""))
                chkMegaPresetDefault.Checked = String.Equals(cur.Id, _templateStore.DefaultMegaCommentId, StringComparison.OrdinalIgnoreCase)
            Else
                _prevMegaPresetIdx = -1
                txtMegaPresetName.Text = ""
                txtMegaPresetBody.Text = ""
                chkMegaPresetDefault.Checked = False
            End If
            _isLoadingMegaPreset = False
        End Sub

        Private Sub LoadAiSettingsToUi()
            _aiSettings = GeminiCharacterService.LoadSettings(_cfg.AiCharacterSettingsPath)
            cmbAiModel.Text = _aiSettings.ModelName
            chkPaidTierConfirmed.Checked = _aiSettings.PaidTierConfirmed
            numMaxEdge.Value = Math.Max(numMaxEdge.Minimum, Math.Min(numMaxEdge.Maximum, CDec(_aiSettings.MaxImageEdgePx)))
            numJpegQuality.Value = Math.Max(numJpegQuality.Minimum, Math.Min(numJpegQuality.Maximum, CDec(_aiSettings.JpegQuality)))

            Dim maskIdx As Integer = cmbDefaultMaskStyle.Items.IndexOf(_aiSettings.DefaultMaskStyle)
            cmbDefaultMaskStyle.SelectedIndex = If(maskIdx >= 0, maskIdx, 0)

            Dim fmtIdx As Integer = cmbDefaultOutputFmt.Items.IndexOf(_aiSettings.DefaultOutputFormat)
            cmbDefaultOutputFmt.SelectedIndex = If(fmtIdx >= 0, fmtIdx, 0)

            UpdateApiKeyStatusLabel()
        End Sub

        Private Sub UpdateApiKeyStatusLabel()
            If GeminiCharacterService.HasStoredApiKey(_cfg.GeminiApiKeyPath) Then
                lblApiKeyStatus.Text = "状態: 登録済み（DPAPI 暗号化ファイル: " & _cfg.GeminiApiKeyPath & "）"
                lblApiKeyStatus.ForeColor = Color.FromArgb(22, 163, 74)
            Else
                lblApiKeyStatus.Text = "状態: 未登録（AIキャラ名検索を使う前にAPIキーを登録してください）"
                lblApiKeyStatus.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        Private Sub BrowseFolderInto(targetBox As TextBox)
            Using dlg As New FolderBrowserDialog()
                If Not String.IsNullOrWhiteSpace(targetBox.Text) AndAlso Directory.Exists(targetBox.Text) Then
                    dlg.SelectedPath = targetBox.Text
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    targetBox.Text = dlg.SelectedPath
                End If
            End Using
        End Sub

        Private Sub btnBrowseImport1_Click(sender As Object, e As EventArgs) Handles btnBrowseImport1.Click
            BrowseFolderInto(txtImportRoot1)
        End Sub

        Private Sub btnBrowseImport2_Click(sender As Object, e As EventArgs) Handles btnBrowseImport2.Click
            BrowseFolderInto(txtImportRoot2)
        End Sub

        Private Sub btnBrowseRaw1_Click(sender As Object, e As EventArgs) Handles btnBrowseRaw1.Click
            BrowseFolderInto(txtRawSaveRoot)
        End Sub

        Private Sub btnBrowseRaw2_Click(sender As Object, e As EventArgs) Handles btnBrowseRaw2.Click
            BrowseFolderInto(txtRawSaveRoot2)
        End Sub

        Private Sub btnBrowseDev_Click(sender As Object, e As EventArgs) Handles btnBrowseDev.Click
            BrowseFolderInto(txtDevelopedRoot)
        End Sub

        Private Sub btnBrowseRawArch_Click(sender As Object, e As EventArgs) Handles btnBrowseRawArch.Click
            BrowseFolderInto(txtRawArchiveRoot)
        End Sub

        Private Sub btnBrowseDevArch_Click(sender As Object, e As EventArgs) Handles btnBrowseDevArch.Click
            BrowseFolderInto(txtDevArchiveRoot)
        End Sub

        Private Sub btnBrowseImportArch_Click(sender As Object, e As EventArgs) Handles btnBrowseImportArch.Click
            BrowseFolderInto(txtImportArchiveRoot)
        End Sub

        Private Sub btnBrowseDataDir_Click(sender As Object, e As EventArgs) Handles btnBrowseDataDir.Click
            BrowseFolderInto(txtDataDir)
        End Sub

        Private Sub btnBrowseMegaSync_Click(sender As Object, e As EventArgs) Handles btnBrowseMegaSync.Click
            BrowseFolderInto(txtMegaSyncRoot)
        End Sub

        Private Sub btnBrowseDevelopOutput_Click(sender As Object, e As EventArgs) Handles btnBrowseDevelopOutput.Click
            BrowseFolderInto(txtDevelopOutputFolder)
        End Sub

        Private Sub btnBrowseLuminarNeo_Click(sender As Object, e As EventArgs) Handles btnBrowseLuminarNeo.Click
            Using dlg As New OpenFileDialog()
                dlg.Title = "Luminar Neo 実行ファイルを選択"
                dlg.Filter = "実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*"
                Dim cur As String = txtLuminarNeoExe.Text.Trim()
                If Not String.IsNullOrWhiteSpace(cur) Then
                    Dim dir As String = Path.GetDirectoryName(cur)
                    If Not String.IsNullOrWhiteSpace(dir) AndAlso Directory.Exists(dir) Then
                        dlg.InitialDirectory = dir
                    End If
                    dlg.FileName = Path.GetFileName(cur)
                Else
                    Dim detected As String = LuminarNeoLauncherService.ResolveExecutablePath("")
                    If Not String.IsNullOrWhiteSpace(detected) Then
                        dlg.InitialDirectory = Path.GetDirectoryName(detected)
                        dlg.FileName = Path.GetFileName(detected)
                    End If
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    txtLuminarNeoExe.Text = dlg.FileName
                End If
            End Using
        End Sub

        Private Sub btnBrowseExcel_Click(sender As Object, e As EventArgs) Handles btnBrowseExcel.Click
            Using dlg As New SaveFileDialog()
                dlg.Filter = "Excel ブック (*.xlsx)|*.xlsx"
                dlg.OverwritePrompt = False
                If Not String.IsNullOrWhiteSpace(txtExcelPath.Text) Then
                    dlg.InitialDirectory = Path.GetDirectoryName(txtExcelPath.Text)
                    dlg.FileName = Path.GetFileName(txtExcelPath.Text)
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    txtExcelPath.Text = dlg.FileName
                End If
            End Using
        End Sub

        Private Sub btnBrowseMegaCmd_Click(sender As Object, e As EventArgs) Handles btnBrowseMegaCmd.Click
            Using dlg As New OpenFileDialog()
                dlg.Filter = "バッチ/実行ファイル (*.bat;*.exe)|*.bat;*.exe|すべてのファイル (*.*)|*.*"
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    txtMegaCmdPath.Text = dlg.FileName
                End If
            End Using
        End Sub

        Private Sub btnRegContextMenu_Click(sender As Object, e As EventArgs) Handles btnRegContextMenu.Click
            Try
                OsRegistrationService.RegisterFolderContextMenu(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableContextMenu:=True)
                MessageBox.Show(Me, "フォルダ右クリックメニュー（被写体プロパティ）を登録しました。", "OS登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnUnregContextMenu_Click(sender As Object, e As EventArgs) Handles btnUnregContextMenu.Click
            Try
                OsRegistrationService.UnregisterFolderContextMenu()
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableContextMenu:=False)
                MessageBox.Show(Me, "フォルダ右クリックメニュー登録を解除しました。", "解除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "解除に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnRegProtocol_Click(sender As Object, e As EventArgs) Handles btnRegProtocol.Click
            Try
                OsRegistrationService.RegisterCustomProtocol(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableProtocol:=True)
                MessageBox.Show(Me, "phototools:// カスタムプロトコルを登録しました。", "プロトコル登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnRegSendTo_Click(sender As Object, e As EventArgs) Handles btnRegSendTo.Click
            Try
                Dim createdCmd As String = OsRegistrationService.RegisterGigaFileSendToViaPhotoTools(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableSendTo:=True)
                MessageBox.Show(Me, "送る (SendTo) へギガファイル便アップローダーを登録しました:" & Environment.NewLine & createdCmd, "SendTo登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnRunFirstSetup_Click(sender As Object, e As EventArgs) Handles btnRunFirstSetup.Click
            Using dlg As New FirstRunSetupDialog(_cfg)
                dlg.ShowDialog(Me)
            End Using
        End Sub

        Private Sub btnUnregAllOs_Click(sender As Object, e As EventArgs) Handles btnUnregAllOs.Click
            If MessageBox.Show(Me, "フォルダ右クリック（被写体プロパティ / ギガファイル便）・ファイル右クリック・送る (SendTo)・ギガファイル便ショートカット・phototools:// プロトコルの登録をすべて解除しますか？", "OS連携の全解除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Try
                InstallStateService.UnregisterAllAndSave()
                MessageBox.Show(Me, "すべての Windows OS 連携・ギガファイル便ショートカット登録を解除しました。アプリをアンインストールする準備が完了しました。", "全解除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "解除に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnRemoveLegacyMemo_Click(sender As Object, e As EventArgs) Handles btnRemoveLegacyMemo.Click
            Try
                Dim res As LegacyContextMenuCleanupResult = OsRegistrationService.RemoveLegacyMemoContextMenus(allowUacPromptForHklm:=True)
                If res.TotalRemovedCount > 0 Then
                    Dim details As New List(Of String)()
                    details.AddRange(res.RemovedHkcuKeys)
                    details.AddRange(res.RemovedHklmKeys)
                    Dim msg As String = String.Format("旧右クリックメニュー「被写体情報メモを作成」を {0} 件削除しました。{1}{1}{2}",
                                                      res.TotalRemovedCount, Environment.NewLine, String.Join(Environment.NewLine, details))
                    If res.RemainingHklmKeys.Count > 0 Then
                        msg &= Environment.NewLine & Environment.NewLine & "※以下の管理者領域キーは残存しています:" & Environment.NewLine & String.Join(Environment.NewLine, res.RemainingHklmKeys)
                    End If
                    MessageBox.Show(Me, msg, "旧メニュー削除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                ElseIf res.UacCancelled AndAlso res.RemainingHklmKeys.Count > 0 Then
                    MessageBox.Show(Me,
                                    "「被写体情報メモを作成」は管理者領域 (HKLM) に登録されているため、削除には管理者権限の許可が必要です。" & Environment.NewLine &
                                    "もう一度ボタンを押して「はい」を選択してください。",
                                    "管理者権限が必要", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                ElseIf res.RemainingHklmKeys.Count > 0 Then
                    MessageBox.Show(Me,
                                    "管理者領域のメニューを削除できませんでした:" & Environment.NewLine & String.Join(Environment.NewLine, res.RemainingHklmKeys),
                                    "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Else
                    MessageBox.Show(Me, "「被写体情報メモを作成」のレジストリ登録は見つかりませんでした（すでに削除済みです）。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                MessageBox.Show(Me, "削除処理中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Async Sub btnSyncFolderInfoTips_Click(sender As Object, e As EventArgs) Handles btnSyncFolderInfoTips.Click
            If MessageBox.Show(Me,
                               "設定済みの全フォルダ（現像後・取込元・アーカイブ）配下にある既存の「写真情報.txt」「scene.txt」を読み取り、エクスプローラーのポップアップ説明（desktop.ini）を一括反映しますか？",
                               "フォルダ説明の一括反映",
                               MessageBoxButtons.YesNo,
                               MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If

            Dim snapshotCfg As New AppConfig() With {
                .DevelopedRoot = ConfigService.NormalizeDirPath(txtDevelopedRoot.Text),
                .ImportRoot1 = ConfigService.NormalizeDirPath(txtImportRoot1.Text),
                .ImportRoot2 = ConfigService.NormalizeDirPath(txtImportRoot2.Text),
                .DevelopedArchiveRoot = ConfigService.NormalizeDirPath(txtDevArchiveRoot.Text),
                .ImportArchiveRoot = ConfigService.NormalizeDirPath(txtImportArchiveRoot.Text),
                .EnableFolderInfoTip = True
            }

            btnSyncFolderInfoTips.Enabled = False
            lblStatus.Text = "既存フォルダへ説明 (desktop.ini) を一括反映中..."
            Try
                Dim res As FolderInfoTipSyncResult = Await Task.Run(Function()
                                                                        Return FolderInfoTipService.SyncAllFoldersUnderConfig(
                                                                            snapshotCfg,
                                                                            Sub(msg As String)
                                                                                If Not Me.IsDisposed Then
                                                                                    Me.BeginInvoke(Sub() lblStatus.Text = msg)
                                                                                End If
                                                                            End Sub)
                                                                    End Function)
                lblStatus.Text = String.Format("フォルダ説明を一括反映しました: 更新 {0} 件 / スキップ {1} 件 / エラー {2} 件",
                                               res.UpdatedCount, res.SkippedCount, res.ErrorCount)
                MessageBox.Show(Me,
                                String.Format("エクスプローラーのフォルダ説明 (desktop.ini) の一括反映が完了しました。{0}{0}更新: {1} フォルダ{0}スキップ: {2} フォルダ{0}エラー: {3} フォルダ",
                                              Environment.NewLine, res.UpdatedCount, res.SkippedCount, res.ErrorCount),
                                "一括反映完了",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information)
            Catch ex As Exception
                lblStatus.Text = "フォルダ説明の一括反映に失敗しました"
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ説明の一括反映エラー", "SettingsForm", ex, "SyncFolderInfoTips")
            Finally
                btnSyncFolderInfoTips.Enabled = True
            End Try
        End Sub

        Private Sub btnOpenDataFolder_Click(sender As Object, e As EventArgs) Handles btnOpenDataFolder.Click
            Dim dir As String = txtDataDir.Text.Trim()
            If Not String.IsNullOrWhiteSpace(dir) Then
                Directory.CreateDirectory(dir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dir & """") With {.UseShellExecute = True})
            End If
        End Sub

        Private Sub btnOpenLogFolder_Click(sender As Object, e As EventArgs) Handles btnOpenLogFolder.Click
            Dim dir As String = Path.Combine(txtDataDir.Text.Trim(), "logs")
            If Not String.IsNullOrWhiteSpace(dir) Then
                Directory.CreateDirectory(dir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dir & """") With {.UseShellExecute = True})
            End If
        End Sub

        Private Sub btnBrowsePsToolsRoot_Click(sender As Object, e As EventArgs) Handles btnBrowsePsToolsRoot.Click
            BrowseFolderInto(txtPsToolsRoot)
            UpdatePsToolsStatusLabel()
        End Sub

        Private Sub txtPsToolsRoot_TextChanged(sender As Object, e As EventArgs) Handles txtPsToolsRoot.TextChanged
            If Not _isInitialized Then Return
            UpdatePsToolsStatusLabel()
        End Sub

        Private Sub lstTemplates_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstTemplates.SelectedIndexChanged
            If Not _isInitialized OrElse _isLoadingTemplate Then Return
            If _prevTplIdx >= 0 AndAlso _prevTplIdx < _templateStore.Templates.Count AndAlso _prevTplIdx <> lstTemplates.SelectedIndex Then
                ApplyTemplateEditsAt(_prevTplIdx)
            End If
            _prevTplIdx = lstTemplates.SelectedIndex
            BindSelectedTemplate()
        End Sub

        Private Sub btnAddTemplate_Click(sender As Object, e As EventArgs) Handles btnAddTemplate.Click
            ApplyCurrentTemplateEdits()
            Dim item As New MessageTemplateItem() With {
                .Id = Guid.NewGuid().ToString("N"),
                .Name = "新規定型文 " & (_templateStore.Templates.Count + 1).ToString(),
                .Category = "イベント",
                .IsDefault = (_templateStore.Templates.Count = 0),
                .Body = "{名前}様" & ControlChars.CrLf & ControlChars.CrLf & "{撮影日}（{イベント名}）のお写真をお送りいたします。" & ControlChars.CrLf & "{データリンク}" & ControlChars.CrLf & ControlChars.CrLf & "{MEGAコメント}"
            }
            _templateStore.Templates.Add(item)
            RefreshTemplateList(_templateStore.Templates.Count - 1)
            txtTplName.Focus()
            txtTplName.SelectAll()
        End Sub

        Private Sub btnDupTemplate_Click(sender As Object, e As EventArgs) Handles btnDupTemplate.Click
            ApplyCurrentTemplateEdits()
            Dim idx As Integer = lstTemplates.SelectedIndex
            If idx < 0 OrElse idx >= _templateStore.Templates.Count Then Return
            Dim src As MessageTemplateItem = _templateStore.Templates(idx)
            Dim dup As New MessageTemplateItem() With {
                .Id = Guid.NewGuid().ToString("N"),
                .Name = src.Name & " (コピー)",
                .Category = src.Category,
                .IsDefault = False,
                .Body = src.Body
            }
            _templateStore.Templates.Add(dup)
            RefreshTemplateList(_templateStore.Templates.Count - 1)
        End Sub

        Private Sub btnDeleteTemplate_Click(sender As Object, e As EventArgs) Handles btnDeleteTemplate.Click
            Dim idx As Integer = lstTemplates.SelectedIndex
            If idx < 0 OrElse idx >= _templateStore.Templates.Count Then Return
            If MessageBox.Show(Me, String.Format("選択中のテンプレート「{0}」を削除しますか？", _templateStore.Templates(idx).Name), "削除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            _templateStore.Templates.RemoveAt(idx)
            RefreshTemplateList(Math.Max(0, idx - 1))
        End Sub

        Private Sub btnRestoreDefaultTemplates_Click(sender As Object, e As EventArgs) Handles btnRestoreDefaultTemplates.Click
            ApplyCurrentTemplateEdits()
            Dim added As Integer = MessageTemplateService.MergeMissingDefaultTemplates(_templateStore)
            If added > 0 Then
                RefreshTemplateList(_templateStore.Templates.Count - 1)
                MessageBox.Show(Me, String.Format("未登録区分の初期テンプレートを {0} 件追加しました。{1}「すべて保存」でファイルへ反映してください。", added, Environment.NewLine), "初期テンプレート補完", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Else
                MessageBox.Show(Me, "全区分（イベント・個撮・併せ・スタジオ・その他・共通）のテンプレートは既に登録済みです。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        Private Sub btnSaveTemplateItem_Click(sender As Object, e As EventArgs) Handles btnSaveTemplateItem.Click
            ApplyCurrentTemplateEdits()
            RefreshTemplateList(lstTemplates.SelectedIndex)
            lblStatus.Text = "選択中の定型文を一覧に反映しました（「すべて保存」でファイルへ書き出します）。"
        End Sub

        Private Sub ApplyCurrentTemplateEdits()
            ApplyTemplateEditsAt(lstTemplates.SelectedIndex)
        End Sub

        Private Sub ApplyTemplateEditsAt(idx As Integer)
            If idx < 0 OrElse idx >= _templateStore.Templates.Count Then Return
            Dim item As MessageTemplateItem = _templateStore.Templates(idx)
            item.Name = If(String.IsNullOrWhiteSpace(txtTplName.Text), "無題テンプレート", txtTplName.Text.Trim())
            item.Category = If(cmbTplCategory.SelectedItem IsNot Nothing, cmbTplCategory.SelectedItem.ToString(), "共通")
            item.Body = EncodingHelper.NormalizeCrlf(txtTplBody.Text)
            If chkTplDefault.Checked Then
                For Each t In _templateStore.Templates
                    If t IsNot item AndAlso String.Equals(MessageTemplateService.NormalizeTemplateCategory(t.Category), item.Category, StringComparison.Ordinal) Then
                        t.IsDefault = False
                    End If
                Next
                item.IsDefault = True
            Else
                item.IsDefault = False
            End If
        End Sub

        Private Sub cmbDefaultMegaPreset_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbDefaultMegaPreset.SelectedIndexChanged
            If Not _isInitialized OrElse _isLoadingMegaPreset Then Return
            If _prevMegaPresetIdx >= 0 AndAlso _prevMegaPresetIdx < _templateStore.MegaCommentPresets.Count AndAlso _prevMegaPresetIdx <> cmbDefaultMegaPreset.SelectedIndex Then
                CommitMegaPresetAt(_prevMegaPresetIdx)
            End If
            Dim idx As Integer = cmbDefaultMegaPreset.SelectedIndex
            _prevMegaPresetIdx = idx
            If idx >= 0 AndAlso idx < _templateStore.MegaCommentPresets.Count Then
                _isLoadingMegaPreset = True
                Dim cur As MegaCommentPreset = _templateStore.MegaCommentPresets(idx)
                txtMegaPresetName.Text = cur.Name
                txtMegaPresetBody.Text = EncodingHelper.NormalizeCrlf(If(cur.Body, ""))
                chkMegaPresetDefault.Checked = String.Equals(cur.Id, _templateStore.DefaultMegaCommentId, StringComparison.OrdinalIgnoreCase)
                _isLoadingMegaPreset = False
            End If
        End Sub

        Private Sub btnAddMegaPreset_Click(sender As Object, e As EventArgs) Handles btnAddMegaPreset.Click
            CommitMegaPresetAt(cmbDefaultMegaPreset.SelectedIndex)
            Dim mp As New MegaCommentPreset() With {
                .Id = "mega_custom_" & Guid.NewGuid().ToString("N").Substring(0, 8),
                .Name = "カスタムコメント" & (_templateStore.MegaCommentPresets.Count + 1).ToString(),
                .Body = ""
            }
            _templateStore.MegaCommentPresets.Add(mp)
            RefreshMegaPresetList(_templateStore.MegaCommentPresets.Count - 1)
            txtMegaPresetName.Focus()
            txtMegaPresetName.SelectAll()
        End Sub

        Private Sub btnDeleteMegaPreset_Click(sender As Object, e As EventArgs) Handles btnDeleteMegaPreset.Click
            Dim idx As Integer = cmbDefaultMegaPreset.SelectedIndex
            If idx < 0 OrElse idx >= _templateStore.MegaCommentPresets.Count Then Return
            If _templateStore.MegaCommentPresets.Count <= 1 Then
                MessageBox.Show(Me, "MEGAコメントパターンは最低1件必要です。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If MessageBox.Show(Me, String.Format("パターン「{0}」を削除しますか？", _templateStore.MegaCommentPresets(idx).Name), "削除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Dim removedId As String = _templateStore.MegaCommentPresets(idx).Id
            _templateStore.MegaCommentPresets.RemoveAt(idx)
            If String.Equals(_templateStore.DefaultMegaCommentId, removedId, StringComparison.OrdinalIgnoreCase) AndAlso _templateStore.MegaCommentPresets.Count > 0 Then
                _templateStore.DefaultMegaCommentId = _templateStore.MegaCommentPresets(0).Id
            End If
            RefreshMegaPresetList(Math.Max(0, idx - 1))
        End Sub

        Private Sub chkMegaPresetDefault_CheckedChanged(sender As Object, e As EventArgs) Handles chkMegaPresetDefault.CheckedChanged
            If Not _isInitialized OrElse _isLoadingMegaPreset Then Return
            Dim idx As Integer = cmbDefaultMegaPreset.SelectedIndex
            If chkMegaPresetDefault.Checked AndAlso idx >= 0 AndAlso idx < _templateStore.MegaCommentPresets.Count Then
                CommitMegaPresetAt(idx)
                _templateStore.DefaultMegaCommentId = _templateStore.MegaCommentPresets(idx).Id
                RefreshMegaPresetList(idx)
            End If
        End Sub

        Private Sub btnSaveApiKey_Click(sender As Object, e As EventArgs) Handles btnSaveApiKey.Click
            Dim rawKey As String = txtGeminiApiKey.Text.Trim()
            If String.IsNullOrWhiteSpace(rawKey) Then
                MessageBox.Show(Me, "保存するAPIキーを入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                GeminiCharacterService.SaveApiKey(_cfg.GeminiApiKeyPath, rawKey)
                txtGeminiApiKey.Clear()
                UpdateApiKeyStatusLabel()
                MessageBox.Show(Me, "Gemini APIキーを DPAPI で暗号化保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "APIキーの保存に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnDeleteApiKey_Click(sender As Object, e As EventArgs) Handles btnDeleteApiKey.Click
            If MessageBox.Show(Me, "保存済みの Gemini APIキーを削除しますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Try
                GeminiCharacterService.DeleteApiKey(_cfg.GeminiApiKeyPath)
                UpdateApiKeyStatusLabel()
            Catch ex As Exception
                MessageBox.Show(Me, "削除に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Function ResolveEffectiveApiKey() As String
            Dim typed As String = txtGeminiApiKey.Text.Trim()
            If Not String.IsNullOrWhiteSpace(typed) Then Return typed
            Return GeminiCharacterService.LoadApiKey(_cfg.GeminiApiKeyPath)
        End Function

        Private Async Sub btnFetchAiModels_Click(sender As Object, e As EventArgs) Handles btnFetchAiModels.Click
            Dim apiKey As String = ResolveEffectiveApiKey()
            If String.IsNullOrWhiteSpace(apiKey) Then
                MessageBox.Show(Me, "APIキーを入力するか、先に暗号化保存してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            btnFetchAiModels.Enabled = False
            btnTestAiConnection.Enabled = False
            lblStatus.Text = "Gemini 利用可能モデル一覧を取得中..."
            Try
                Dim models As List(Of GeminiModelInfo) = Await GeminiCharacterService.GetAvailableModelsAsync(apiKey)
                If models.Count = 0 Then
                    MessageBox.Show(Me, "利用可能な画像判定対応 Gemini モデルが見つかりませんでした。", "取得結果", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If
                Dim prevModel As String = GeminiCharacterService.NormalizeModelName(cmbAiModel.Text)
                cmbAiModel.BeginUpdate()
                cmbAiModel.Items.Clear()
                For Each m In models
                    cmbAiModel.Items.Add(m.ModelName)
                Next
                cmbAiModel.EndUpdate()
                If models.Any(Function(x) String.Equals(x.ModelName, prevModel, StringComparison.OrdinalIgnoreCase)) Then
                    cmbAiModel.Text = prevModel
                Else
                    cmbAiModel.Text = models(0).ModelName
                End If
                lblStatus.Text = String.Format("利用可能モデル {0} 件を取得しました（推奨: {1}）", models.Count, models(0).ModelName)
                MessageBox.Show(Me, String.Format("利用可能なモデルを {0} 件取得しました。{1}最優先推奨モデル: {2}", models.Count, Environment.NewLine, models(0).ModelName), "モデル一覧取得", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                lblStatus.Text = "モデル一覧の取得に失敗しました"
                MessageBox.Show(Me, GeminiCharacterService.RedactApiKey(ex.Message), "取得エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                btnFetchAiModels.Enabled = True
                btnTestAiConnection.Enabled = True
            End Try
        End Sub

        Private Async Sub btnTestAiConnection_Click(sender As Object, e As EventArgs) Handles btnTestAiConnection.Click
            Dim apiKey As String = ResolveEffectiveApiKey()
            If String.IsNullOrWhiteSpace(apiKey) Then
                MessageBox.Show(Me, "APIキーを入力するか、先に暗号化保存してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            btnFetchAiModels.Enabled = False
            btnTestAiConnection.Enabled = False
            lblStatus.Text = "Gemini API 接続テスト実行中..."
            Try
                Dim targetModel As String = GeminiCharacterService.NormalizeModelName(cmbAiModel.Text)
                Dim res As GeminiConnectionTestResult = Await GeminiCharacterService.TestConnectionAsync(apiKey, targetModel)
                If res.AutoSwitched Then
                    If res.AvailableModels IsNot Nothing AndAlso res.AvailableModels.Count > 0 Then
                        cmbAiModel.BeginUpdate()
                        cmbAiModel.Items.Clear()
                        For Each m In res.AvailableModels
                            cmbAiModel.Items.Add(m)
                        Next
                        cmbAiModel.EndUpdate()
                    End If
                    cmbAiModel.Text = res.ModelName
                    _aiSettings.ModelName = res.ModelName
                    GeminiCharacterService.SaveSettings(_cfg.AiCharacterSettingsPath, _aiSettings)
                    lblStatus.Text = String.Format("接続成功（自動切替: {0} → {1}）", res.PreviousModel, res.ModelName)
                    MessageBox.Show(Me, String.Format("指定モデル '{0}' が未検出(404)だったため、利用可能な推奨モデルへ自動切替しました。{1}{1}新モデル: {2} ({3})", res.PreviousModel, Environment.NewLine, res.ModelName, res.DisplayName), "接続テスト成功（自動切替）", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    lblStatus.Text = String.Format("接続成功: {0} ({1})", res.ModelName, res.DisplayName)
                    MessageBox.Show(Me, String.Format("Gemini API への接続に成功しました。{0}モデル: {1} ({2})", Environment.NewLine, res.ModelName, res.DisplayName), "接続テスト成功", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                lblStatus.Text = "Gemini API 接続テストに失敗しました"
                MessageBox.Show(Me, GeminiCharacterService.RedactApiKey(ex.Message), "接続テスト失敗", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                btnFetchAiModels.Enabled = True
                btnTestAiConnection.Enabled = True
            End Try
        End Sub

        Private Sub btnSaveAll_Click(sender As Object, e As EventArgs) Handles btnSaveAll.Click
            Try
                ApplyCurrentTemplateEdits()

                _cfg.ImportRoot1 = ConfigService.NormalizeDirPath(txtImportRoot1.Text)
                _cfg.ImportRoot2 = ConfigService.NormalizeDirPath(txtImportRoot2.Text)
                _cfg.RawSaveRoot = ConfigService.NormalizeDirPath(txtRawSaveRoot.Text)
                _cfg.RawSaveRoot2 = ConfigService.NormalizeDirPath(txtRawSaveRoot2.Text)
                _cfg.DevelopedRoot = ConfigService.NormalizeDirPath(txtDevelopedRoot.Text)
                _cfg.RawArchiveRoot = ConfigService.NormalizeDirPath(txtRawArchiveRoot.Text)
                _cfg.DevelopedArchiveRoot = ConfigService.NormalizeDirPath(txtDevArchiveRoot.Text)
                _cfg.ImportArchiveRoot = ConfigService.NormalizeDirPath(txtImportArchiveRoot.Text)
                _cfg.DataDir = ConfigService.NormalizeDirPath(txtDataDir.Text)
                _cfg.ExcelPath = txtExcelPath.Text.Trim()
                _cfg.DevelopOutputFolder = ConfigService.NormalizeDirPath(txtDevelopOutputFolder.Text)
                _cfg.LuminarNeoExePath = txtLuminarNeoExe.Text.Trim().Trim(""""c)

                _cfg.Q1Months = ParseMonthsInput(txtQ1.Text, New Integer() {1, 2, 3})
                _cfg.Q2Months = ParseMonthsInput(txtQ2.Text, New Integer() {4, 5, 6})
                _cfg.Q3Months = ParseMonthsInput(txtQ3.Text, New Integer() {7, 8, 9})
                _cfg.Q4Months = ParseMonthsInput(txtQ4.Text, New Integer() {10, 11, 12})

                _cfg.RawExtensions = ParseExtInput(txtRawExt.Text)
                _cfg.ImageExtensions = ParseExtInput(txtImgExt.Text)

                _cfg.MegaCmdPath = txtMegaCmdPath.Text.Trim()
                _cfg.MegaRemoteRoot = txtMegaRemoteRoot.Text.Trim()
                _cfg.MegaSyncRootPath = ConfigService.NormalizeDirPath(txtMegaSyncRoot.Text)
                _cfg.MegaLogPath = txtMegaLogPath.Text.Trim()
                _cfg.PsToolsRootDir = ConfigService.NormalizeDirPath(txtPsToolsRoot.Text)
                _cfg.EnableFolderInfoTip = chkEnableFolderInfoTip.Checked

                ConfigService.Save(_cfg)

                CommitMegaPresetAt(cmbDefaultMegaPreset.SelectedIndex)
                MessageTemplateService.SaveStore(_cfg.MessageTemplatesPath, _templateStore)

                _aiSettings.ModelName = GeminiCharacterService.NormalizeModelName(cmbAiModel.Text)
                _aiSettings.PaidTierConfirmed = chkPaidTierConfirmed.Checked
                _aiSettings.MaxImageEdgePx = CInt(numMaxEdge.Value)
                _aiSettings.JpegQuality = CInt(numJpegQuality.Value)
                _aiSettings.DefaultMaskStyle = If(cmbDefaultMaskStyle.SelectedItem IsNot Nothing, cmbDefaultMaskStyle.SelectedItem.ToString(), "Black")
                _aiSettings.DefaultOutputFormat = If(cmbDefaultOutputFmt.SelectedItem IsNot Nothing, cmbDefaultOutputFmt.SelectedItem.ToString(), "CharWithSeries")
                GeminiCharacterService.SaveSettings(_cfg.AiCharacterSettingsPath, _aiSettings)

                AppLogger.Write("SettingsForm", "設定を保存しました: Ini=" & _cfg.IniPath & " / LogDir=" & _cfg.LogDir, "INFO")
                lblStatus.Text = "全設定を保存しました: " & DateTime.Now.ToString("HH:mm:ss")
                Me.DialogResult = DialogResult.OK
                MessageBox.Show(Me, "設定を保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "設定保存エラー", "SettingsForm", ex, "SaveAll")
            End Try
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Me.Close()
        End Sub

        Private Shared Function ParseMonthsInput(raw As String, defaults As Integer()) As List(Of Integer)
            Dim list As New List(Of Integer)()
            For Each tok In If(raw, "").Split(New Char() {","c, " "c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                Dim n As Integer
                If Integer.TryParse(tok.Trim(), n) AndAlso n >= 1 AndAlso n <= 12 AndAlso Not list.Contains(n) Then
                    list.Add(n)
                End If
            Next
            If list.Count = 0 Then list.AddRange(defaults)
            Return list
        End Function

        Private Shared Function ParseExtInput(raw As String) As List(Of String)
            Dim list As New List(Of String)()
            For Each tok In If(raw, "").Split(New Char() {","c, " "c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                Dim s As String = tok.Trim().ToUpperInvariant()
                If Not s.StartsWith(".") Then s = "." & s
                If Not list.Contains(s) Then list.Add(s)
            Next
            Return list
        End Function
    End Class

End Namespace
