Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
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
        Private _isSyncingResidentChecks As Boolean = False

        ' Discord・完了監視タブ（コード生成）
        Private _tabDiscord As TabPage
        Private _numExportSoundSettle As NumericUpDown
        Private _numExportIdleFallback As NumericUpDown
        Private _numExportPowerCountdown As NumericUpDown
        Private _chkExportAbortOnUnsorted As CheckBox
        Private _chkDiscordEnabled As CheckBox
        Private _txtDiscordBotToken As TextBox
        Private _btnSaveDiscordToken As Button
        Private _btnDeleteDiscordToken As Button
        Private _lblDiscordTokenStatus As Label
        Private _txtDiscordChannelId As TextBox
        Private _txtDiscordAllowedUserId As TextBox
        Private _numDiscordRemoteTimeout As NumericUpDown
        Private _btnVerifyDiscordBot As Button
        Private _btnTestDiscordNotify As Button
        Private _lblDiscordBotStatus As Label
        Private _txtMegaImportRemoteRoot As TextBox
        Private _numWorkingRefreshCooldown As NumericUpDown
        Private _cmbXBrowserType As ComboBox
        Private _lblXBrowserDetected As Label
        Private _txtXBrowserExe As TextBox
        Private _btnBrowseXBrowser As Button
        Private _btnTestXBrowserLogin As Button

        Public Sub New()
            _cfg = New AppConfig()
            InitializeComponent()
            InitializeDiscordSettingsTab()
            InitializeExtraMegaAndWatcherControls()
            _isInitialized = True
        End Sub

        Public Sub New(cfg As AppConfig, Optional initialTabIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _initialTabIndex = initialTabIndex
            InitializeComponent()
            InitializeDiscordSettingsTab()
            InitializeExtraMegaAndWatcherControls()
            _isInitialized = True
        End Sub

        Private Sub InitializeExtraMegaAndWatcherControls()
            If grpMega IsNot Nothing AndAlso _txtMegaImportRemoteRoot Is Nothing Then
                grpMega.Size = New Size(grpMega.Width, 218)
                If lblMegaSyncRoot IsNot Nothing Then lblMegaSyncRoot.Location = New Point(lblMegaSyncRoot.Left, 138)
                If txtMegaSyncRoot IsNot Nothing Then txtMegaSyncRoot.Location = New Point(txtMegaSyncRoot.Left, 135)
                If btnBrowseMegaSync IsNot Nothing Then btnBrowseMegaSync.Location = New Point(btnBrowseMegaSync.Left, 134)
                If lblMegaLogPath IsNot Nothing Then lblMegaLogPath.Location = New Point(lblMegaLogPath.Left, 174)
                If txtMegaLogPath IsNot Nothing Then txtMegaLogPath.Location = New Point(txtMegaLogPath.Left, 171)

                Dim lblImpRemote As New Label() With {
                    .Location = New Point(18, 102),
                    .Size = New Size(148, 22),
                    .Text = "取込後MEGAリモート:"
                }
                _txtMegaImportRemoteRoot = New TextBox() With {
                    .Location = New Point(170, 99),
                    .Size = New Size(646, 23),
                    .PlaceholderText = "特例コピー用（例: /写真1/eos ／ 空欄時は自動推定）"
                }
                grpMega.Controls.Add(lblImpRemote)
                grpMega.Controls.Add(_txtMegaImportRemoteRoot)
            End If

            If grpResident IsNot Nothing AndAlso _numWorkingRefreshCooldown Is Nothing Then
                grpResident.Size = New Size(grpResident.Width, 132)
                Dim lblCool As New Label() With {
                    .AutoSize = True,
                    .Location = New Point(18, 82),
                    .Text = "メイン画面の自動更新後インターバル（負荷抑制）:"
                }
                _numWorkingRefreshCooldown = New NumericUpDown() With {
                    .Location = New Point(328, 79),
                    .Size = New Size(72, 23),
                    .Minimum = 5,
                    .Maximum = 300,
                    .Value = 30
                }
                Dim lblCoolUnit As New Label() With {
                    .AutoSize = True,
                    .Location = New Point(406, 82),
                    .ForeColor = Color.DimGray,
                    .Text = "秒（インターバル中の変化は終了後にまとめて1回更新）"
                }
                grpResident.Controls.Add(lblCool)
                grpResident.Controls.Add(_numWorkingRefreshCooldown)
                grpResident.Controls.Add(lblCoolUnit)
                If lblResidentStatus IsNot Nothing Then
                    lblResidentStatus.Location = New Point(18, 106)
                    lblResidentStatus.Size = New Size(804, 22)
                End If
            End If

            If tabPaths IsNot Nothing AndAlso _txtXBrowserExe Is Nothing Then
                tabPaths.AutoScroll = True

                Dim lblXBrowserType As New Label() With {
                    .Location = New Point(16, 492),
                    .Size = New Size(175, 22),
                    .Text = "X DM 連携ブラウザ:"
                }
                _cmbXBrowserType = New ComboBox() With {
                    .Location = New Point(198, 489),
                    .Size = New Size(236, 23),
                    .DropDownStyle = ComboBoxStyle.DropDownList
                }
                _cmbXBrowserType.Items.Add("自動検出（Chrome 優先 → Edge）")
                _cmbXBrowserType.Items.Add("Google Chrome")
                _cmbXBrowserType.Items.Add("Microsoft Edge")
                _cmbXBrowserType.SelectedIndex = 0
                AddHandler _cmbXBrowserType.SelectedIndexChanged, Sub(s, ev) UpdateXBrowserDetectedLabel()

                _btnTestXBrowserLogin = New Button() With {
                    .Location = New Point(442, 488),
                    .Size = New Size(118, 25),
                    .Text = "Xログイン確認"
                }
                AddHandler _btnTestXBrowserLogin.Click, AddressOf OnTestXBrowserLoginClick

                _lblXBrowserDetected = New Label() With {
                    .ForeColor = Color.DimGray,
                    .Location = New Point(568, 492),
                    .Size = New Size(292, 22),
                    .Text = ""
                }

                Dim lblXBrowserExe As New Label() With {
                    .Location = New Point(16, 522),
                    .Size = New Size(175, 22),
                    .Text = "ブラウザ実行ファイル (任意):"
                }
                _txtXBrowserExe = New TextBox() With {
                    .Location = New Point(198, 519),
                    .Size = New Size(575, 23),
                    .PlaceholderText = "空欄時は上の選択（Chrome / Edge）を自動検出"
                }
                AddHandler _txtXBrowserExe.TextChanged, Sub(s, ev) UpdateXBrowserDetectedLabel()

                _btnBrowseXBrowser = New Button() With {
                    .Location = New Point(780, 518),
                    .Size = New Size(76, 25),
                    .Text = "参照..."
                }
                AddHandler _btnBrowseXBrowser.Click, AddressOf OnBrowseXBrowserClick

                Dim lblXBrowserHint As New Label() With {
                    .ForeColor = Color.DimGray,
                    .Location = New Point(198, 546),
                    .Size = New Size(658, 22),
                    .Text = "※送付メッセージ「X DMに貼り付け」で使用します。Chrome / Edge は個別の専用プロファイルでログイン状態を保持します。"
                }

                tabPaths.Controls.Add(lblXBrowserType)
                tabPaths.Controls.Add(_cmbXBrowserType)
                tabPaths.Controls.Add(_btnTestXBrowserLogin)
                tabPaths.Controls.Add(_lblXBrowserDetected)
                tabPaths.Controls.Add(lblXBrowserExe)
                tabPaths.Controls.Add(_txtXBrowserExe)
                tabPaths.Controls.Add(_btnBrowseXBrowser)
                tabPaths.Controls.Add(lblXBrowserHint)
            End If
        End Sub

        Private Function GetSelectedXBrowserTypeKey() As String
            If _cmbXBrowserType Is Nothing Then Return XBrowserDmService.BrowserTypeAuto
            Select Case _cmbXBrowserType.SelectedIndex
                Case 1
                    Return XBrowserDmService.BrowserTypeChrome
                Case 2
                    Return XBrowserDmService.BrowserTypeEdge
                Case Else
                    Return XBrowserDmService.BrowserTypeAuto
            End Select
        End Function

        Private Sub SetSelectedXBrowserTypeKey(browserType As String)
            If _cmbXBrowserType Is Nothing Then Return
            Dim norm As String = XBrowserDmService.NormalizeBrowserType(browserType)
            Select Case norm
                Case XBrowserDmService.BrowserTypeChrome
                    _cmbXBrowserType.SelectedIndex = 1
                Case XBrowserDmService.BrowserTypeEdge
                    _cmbXBrowserType.SelectedIndex = 2
                Case Else
                    _cmbXBrowserType.SelectedIndex = 0
            End Select
        End Sub

        Private Sub UpdateXBrowserDetectedLabel()
            If _lblXBrowserDetected Is Nothing Then Return
            Dim exeOverride As String = If(_txtXBrowserExe IsNot Nothing, _txtXBrowserExe.Text.Trim().Trim(""""c), "")
            Dim info As XBrowserResolvedInfo = XBrowserDmService.ResolveBrowser(GetSelectedXBrowserTypeKey(), exeOverride)
            If Not String.IsNullOrWhiteSpace(info.ExePath) Then
                _lblXBrowserDetected.Text = "使用予定: " & info.DisplayName
                _lblXBrowserDetected.ForeColor = Color.FromArgb(4, 120, 87)
            Else
                _lblXBrowserDetected.Text = "未検出: " & info.DisplayName
                _lblXBrowserDetected.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        Private Sub OnBrowseXBrowserClick(sender As Object, e As EventArgs)
            Using dlg As New OpenFileDialog()
                dlg.Title = "X DM 連携に使用する Chrome / Edge (.exe) を選択してください"
                dlg.Filter = "実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*"
                Dim cur As String = If(_txtXBrowserExe IsNot Nothing, _txtXBrowserExe.Text.Trim(), "")
                If Not String.IsNullOrWhiteSpace(cur) AndAlso File.Exists(cur) Then
                    dlg.InitialDirectory = Path.GetDirectoryName(cur)
                    dlg.FileName = Path.GetFileName(cur)
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso _txtXBrowserExe IsNot Nothing Then
                    _txtXBrowserExe.Text = dlg.FileName
                    UpdateXBrowserDetectedLabel()
                End If
            End Using
        End Sub

        Private Async Sub OnTestXBrowserLoginClick(sender As Object, e As EventArgs)
            If _btnTestXBrowserLogin Is Nothing Then Return
            _btnTestXBrowserLogin.Enabled = False
            Try
                Dim tempCfg As New AppConfig() With {
                    .XBrowserType = GetSelectedXBrowserTypeKey(),
                    .XBrowserExePath = If(_txtXBrowserExe IsNot Nothing, _txtXBrowserExe.Text.Trim().Trim(""""c), ""),
                    .XBrowserDebugPort = _cfg.XBrowserDebugPort
                }
                Dim res As XBrowserDmResult = Await XBrowserDmService.OpenBrowserForLoginAsync(tempCfg)
                If Not res.Success Then
                    MessageBox.Show(Me, res.Message, "X 連携ブラウザ確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Catch ex As Exception
                MessageBox.Show(Me, "X 連携ブラウザの起動に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                If Not IsDisposed AndAlso _btnTestXBrowserLogin IsNot Nothing Then
                    _btnTestXBrowserLogin.Enabled = True
                End If
            End Try
        End Sub

        Private Sub SettingsForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicSettings)
            If pnlBottom IsNot Nothing AndAlso btnSaveAll IsNot Nothing AndAlso pnlBottom.Controls("btnContextHelp") Is Nothing Then
                If lblStatus IsNot Nothing Then
                    lblStatus.Width = Math.Max(260, lblStatus.Width - 96)
                End If
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicSettings, "? ヘルプ", 88, 32, darkTheme:=False)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                btnHelp.Location = New System.Drawing.Point(btnSaveAll.Left - 96, btnSaveAll.Top)
                pnlBottom.Controls.Add(btnHelp)
            End If
            LoadConfigToUi()
            LoadTemplatesToUi()
            LoadAiSettingsToUi()
            RefreshDatabaseStatusUi()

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
            SetSelectedXBrowserTypeKey(_cfg.XBrowserType)
            If _txtXBrowserExe IsNot Nothing Then
                _txtXBrowserExe.Text = If(_cfg.XBrowserExePath, "")
            End If
            UpdateXBrowserDetectedLabel()

            txtQ1.Text = String.Join(",", _cfg.Q1Months)
            txtQ2.Text = String.Join(",", _cfg.Q2Months)
            txtQ3.Text = String.Join(",", _cfg.Q3Months)
            txtQ4.Text = String.Join(",", _cfg.Q4Months)

            txtRawExt.Text = String.Join(",", _cfg.RawExtensions)
            txtImgExt.Text = String.Join(",", _cfg.ImageExtensions)

            txtMegaCmdPath.Text = _cfg.MegaCmdPath
            txtMegaRemoteRoot.Text = _cfg.MegaRemoteRoot
            If _txtMegaImportRemoteRoot IsNot Nothing Then
                _txtMegaImportRemoteRoot.Text = If(_cfg.MegaImportRemoteRoot, "")
            End If
            txtMegaSyncRoot.Text = _cfg.MegaSyncRootPath
            txtMegaLogPath.Text = _cfg.MegaLogPath
            chkEnableFolderInfoTip.Checked = _cfg.EnableFolderInfoTip

            _isSyncingResidentChecks = True
            chkEnableResidentMode.Checked = _cfg.EnableResidentMode
            chkStartWithWindows.Checked = _cfg.StartWithWindows AndAlso _cfg.EnableResidentMode
            chkShowTrayBalloon.Checked = _cfg.ShowTrayBalloon
            chkShowTrayBalloon.Enabled = _cfg.EnableResidentMode
            If _numWorkingRefreshCooldown IsNot Nothing Then
                _numWorkingRefreshCooldown.Value = Math.Max(5, Math.Min(300, _cfg.WorkingAutoRefreshCooldownSeconds))
            End If
            _isSyncingResidentChecks = False
            UpdateResidentStatusLabel()
            LoadDiscordSettingsToUi()

            lblIniPathInfo.Text = "settings.ini: " & _cfg.IniPath
        End Sub

        Private Sub UpdateResidentStatusLabel()
            If lblResidentStatus Is Nothing Then Return
            Dim startupRegistered As Boolean = OsRegistrationService.IsWindowsStartupRegistered()
            Dim hostRunning As Boolean = AppWindowManager.IsResidentHostRunning()
            Dim residentText As String = If(chkEnableResidentMode.Checked, "ON", "OFF")
            Dim startupText As String = If(startupRegistered, "登録済み", "未登録")
            Dim hostText As String = If(hostRunning, "トレイ常駐稼働中", "未常駐")
            lblResidentStatus.Text = String.Format("状態: 常駐設定={0}（{1}） / Windows自動起動={2}  ※トレイアイコン右クリックからも即時OFF・完全終了できます",
                                                   residentText, hostText, startupText)
            lblResidentStatus.ForeColor = If(chkEnableResidentMode.Checked, Color.FromArgb(15, 118, 110), Color.FromArgb(100, 116, 139))
        End Sub

        Private Sub chkEnableResidentMode_CheckedChanged(sender As Object, e As EventArgs) Handles chkEnableResidentMode.CheckedChanged
            If Not _isInitialized OrElse _isSyncingResidentChecks Then Return
            _isSyncingResidentChecks = True
            If Not chkEnableResidentMode.Checked Then
                chkStartWithWindows.Checked = False
            End If
            chkShowTrayBalloon.Enabled = chkEnableResidentMode.Checked
            _isSyncingResidentChecks = False
            UpdateResidentStatusLabel()
        End Sub

        Private Sub chkStartWithWindows_CheckedChanged(sender As Object, e As EventArgs) Handles chkStartWithWindows.CheckedChanged
            If Not _isInitialized OrElse _isSyncingResidentChecks Then Return
            _isSyncingResidentChecks = True
            If chkStartWithWindows.Checked AndAlso Not chkEnableResidentMode.Checked Then
                chkEnableResidentMode.Checked = True
                chkShowTrayBalloon.Enabled = True
            End If
            _isSyncingResidentChecks = False
            UpdateResidentStatusLabel()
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
            _templateStore = MessageTemplateService.LoadStore(_cfg)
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
                dlg.Title = "Luminar 実行ファイルを選択"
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
            If MessageBox.Show(Me, "フォルダ右クリック（被写体プロパティ / ギガファイル便）・ファイル右クリック・送る (SendTo)・ギガファイル便ショートカット・phototools:// プロトコル・Windows自動起動の登録をすべて解除しますか？", "OS連携の全解除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Try
                InstallStateService.UnregisterAllAndSave()
                _isSyncingResidentChecks = True
                chkStartWithWindows.Checked = False
                _isSyncingResidentChecks = False
                _cfg.StartWithWindows = False
                ConfigService.Save(_cfg)
                UpdateResidentStatusLabel()
                MessageBox.Show(Me, "すべての Windows OS 連携・ギガファイル便ショートカット・Windows自動起動登録を解除しました。アプリをアンインストールする準備が完了しました。", "全解除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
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

        Private Sub btnCleanupLegacyPsFiles_Click(sender As Object, e As EventArgs) Handles btnCleanupLegacyPsFiles.Click
            Dim targetDir As String = SingleFileInstallerService.DefaultUnifiedInstallDir
            If Not Directory.Exists(targetDir) Then
                targetDir = If(Path.GetDirectoryName(Application.ExecutablePath), "")
            End If
            If String.IsNullOrWhiteSpace(targetDir) OrElse Not Directory.Exists(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが見つかりませんでした。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim targets As List(Of String) = SingleFileInstallerService.FindLegacyPowerShellArtifacts(targetDir)
            If targets.Count = 0 Then
                MessageBox.Show(Me,
                                targetDir & " 内に削除対象となる旧PowerShell版の不要ファイルは見つかりませんでした。",
                                "整理不要",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information)
                Return
            End If

            Dim msg As String =
                String.Format("{0} 内に旧PowerShell版の不要ファイル／フォルダが {1} 件見つかりました。{2}{2}" &
                              "【削除対象】{2}{3}{2}{2}" &
                              "※ settings.ini・data フォルダ・ログ・VB.NETアプリ本体など現在継続使用するファイルは一切削除されません。{2}" &
                              "削除を実行しますか？",
                              targetDir,
                              targets.Count,
                              Environment.NewLine,
                              String.Join(Environment.NewLine, targets.Select(Function(x) "・" & x)))

            If MessageBox.Show(Me, msg, "旧PS版不要ファイルの整理", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If

            Dim removed As List(Of String) = SingleFileInstallerService.CleanupLegacyPowerShellArtifacts(targetDir)
            lblStatus.Text = String.Format("旧PS版不要ファイルを {0} 件整理しました", removed.Count)
            MessageBox.Show(Me,
                            String.Format("旧PowerShell版の不要ファイル {0} 件を削除しました。{1}（settings.ini・data フォルダ等の設定ファイルは保護されています）",
                                          removed.Count, Environment.NewLine),
                            "整理完了",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information)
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
                _cfg.XBrowserType = GetSelectedXBrowserTypeKey()
                If _txtXBrowserExe IsNot Nothing Then
                    _cfg.XBrowserExePath = _txtXBrowserExe.Text.Trim().Trim(""""c)
                End If

                _cfg.Q1Months = ParseMonthsInput(txtQ1.Text, New Integer() {1, 2, 3})
                _cfg.Q2Months = ParseMonthsInput(txtQ2.Text, New Integer() {4, 5, 6})
                _cfg.Q3Months = ParseMonthsInput(txtQ3.Text, New Integer() {7, 8, 9})
                _cfg.Q4Months = ParseMonthsInput(txtQ4.Text, New Integer() {10, 11, 12})

                _cfg.RawExtensions = ParseExtInput(txtRawExt.Text)
                _cfg.ImageExtensions = ParseExtInput(txtImgExt.Text)

                _cfg.MegaCmdPath = txtMegaCmdPath.Text.Trim()
                _cfg.MegaRemoteRoot = txtMegaRemoteRoot.Text.Trim()
                If _txtMegaImportRemoteRoot IsNot Nothing Then
                    _cfg.MegaImportRemoteRoot = _txtMegaImportRemoteRoot.Text.Trim()
                End If
                _cfg.MegaSyncRootPath = ConfigService.NormalizeDirPath(txtMegaSyncRoot.Text)
                _cfg.MegaLogPath = txtMegaLogPath.Text.Trim()
                _cfg.EnableFolderInfoTip = chkEnableFolderInfoTip.Checked
                _cfg.EnableResidentMode = chkEnableResidentMode.Checked
                _cfg.StartWithWindows = chkStartWithWindows.Checked AndAlso chkEnableResidentMode.Checked
                _cfg.ShowTrayBalloon = chkShowTrayBalloon.Checked
                If _numWorkingRefreshCooldown IsNot Nothing Then
                    _cfg.WorkingAutoRefreshCooldownSeconds = CInt(_numWorkingRefreshCooldown.Value)
                End If

                If _numExportSoundSettle IsNot Nothing Then
                    _cfg.ExportSoundSettleSeconds = CInt(_numExportSoundSettle.Value)
                    _cfg.ExportIdleFallbackSeconds = CInt(_numExportIdleFallback.Value)
                    _cfg.ExportPowerCountdownSeconds = CInt(_numExportPowerCountdown.Value)
                    _cfg.ExportAbortPowerOnUnsorted = _chkExportAbortOnUnsorted.Checked
                    _cfg.DiscordEnabled = _chkDiscordEnabled.Checked
                    _cfg.DiscordChannelId = _txtDiscordChannelId.Text.Trim()
                    _cfg.DiscordAllowedUserId = _txtDiscordAllowedUserId.Text.Trim()
                    _cfg.DiscordRemoteTimeoutMinutes = CInt(_numDiscordRemoteTimeout.Value)
                End If

                ConfigService.Save(_cfg)
                MegaBackgroundQueueService.UpdateConfig(_cfg)

                If _cfg.StartWithWindows Then
                    OsRegistrationService.RegisterWindowsStartup(Application.ExecutablePath)
                Else
                    OsRegistrationService.UnregisterWindowsStartup()
                End If
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableWindowsStartup:=_cfg.StartWithWindows)
                AppWindowManager.ApplyResidentSettings(_cfg)
                UpdateResidentStatusLabel()

                CommitMegaPresetAt(cmbDefaultMegaPreset.SelectedIndex)
                MessageTemplateService.SaveStore(_cfg, _templateStore)

                _aiSettings.ModelName = GeminiCharacterService.NormalizeModelName(cmbAiModel.Text)
                _aiSettings.PaidTierConfirmed = chkPaidTierConfirmed.Checked
                _aiSettings.MaxImageEdgePx = CInt(numMaxEdge.Value)
                _aiSettings.JpegQuality = CInt(numJpegQuality.Value)
                _aiSettings.DefaultMaskStyle = If(cmbDefaultMaskStyle.SelectedItem IsNot Nothing, cmbDefaultMaskStyle.SelectedItem.ToString(), "Black")
                _aiSettings.DefaultOutputFormat = If(cmbDefaultOutputFmt.SelectedItem IsNot Nothing, cmbDefaultOutputFmt.SelectedItem.ToString(), "CharWithSeries")
                GeminiCharacterService.SaveSettings(_cfg.AiCharacterSettingsPath, _aiSettings)

                AppLogger.Write("SettingsForm", String.Format("設定を保存しました: Ini={0} / Resident={1} / Startup={2}",
                                                              _cfg.IniPath, _cfg.EnableResidentMode, _cfg.StartWithWindows), "INFO")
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

        Private Sub RefreshDatabaseStatusUi()
            If txtDbStatusInfo Is Nothing Then Return
            Try
                SqliteDbService.EnsureDatabaseReady(_cfg)
                Dim st As DbStatusSummary = SqliteDbService.GetStatusSummary(_cfg)
                Dim sizeKb As Double = st.FileSizeBytes / 1024.0R
                Dim sb As New System.Text.StringBuilder()
                sb.AppendLine("DBファイル   : " & st.DbPath)
                sb.AppendLine(String.Format("状態 / サイズ: {0} / {1:F1} KB (Schema v{2})", If(st.Exists, "稼働中 (WAL)", "未作成"), sizeKb, st.SchemaVersion))
                sb.AppendLine(String.Format("撮影日マスタ : {0} 件 (shoots)", st.ShootsCount))
                sb.AppendLine(String.Format("フォルダ台帳 : {0} 件 (folders / 未接続保全: {1} 件)", st.FoldersCount, st.MissingFoldersCount))
                sb.AppendLine(String.Format("モデルマスタ : {0} 名 (models) / 旧名・別名: {1} 件 (model_aliases)", st.ModelsCount, st.AliasesCount))
                sb.AppendLine(String.Format("撮影人物記録 : {0} 件 (folder_persons) / 送付履歴: {1} 件 (delivery_logs)", st.FolderPersonsCount, st.DeliveryLogsCount))
                sb.AppendLine(String.Format("定型文マスタ : {0} 件 (message_templates)", st.TemplatesCount))
                sb.AppendLine("Excel同期状態: " & If(st.PendingExcelSync, "保留あり（Excelロック等で未反映 → 再同期ボタンで反映可）", "同期済み"))
                sb.AppendLine(String.Format("バックアップ : {0} 世代 ({1})", st.BackupCount, If(String.IsNullOrWhiteSpace(st.LastBackupPath), "未作成", Path.GetFileName(st.LastBackupPath))))
                txtDbStatusInfo.Text = sb.ToString()
            Catch ex As Exception
                txtDbStatusInfo.Text = "SQLite DB状態の取得に失敗しました: " & ex.Message
            End Try
        End Sub

        Private Sub btnRefreshDbStatus_Click(sender As Object, e As EventArgs) Handles btnRefreshDbStatus.Click
            RefreshDatabaseStatusUi()
            lblStatus.Text = "SQLite DB状態を再読込しました: " & DateTime.Now.ToString("HH:mm:ss")
        End Sub

        Private Sub btnDbManualBackup_Click(sender As Object, e As EventArgs) Handles btnDbManualBackup.Click
            Try
                Dim res As DbBackupResult = SqliteBackupService.CreateManualBackup(_cfg)
                RefreshDatabaseStatusUi()
                If res.Success Then
                    lblStatus.Text = "手動バックアップを作成しました: " & Path.GetFileName(res.BackupFilePath)
                    MessageBox.Show(Me,
                                    "SQLite データベースのバックアップを作成しました。" & Environment.NewLine & res.BackupFilePath,
                                    "バックアップ完了",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information)
                Else
                    MessageBox.Show(Me, "バックアップ作成に失敗しました: " & res.ErrorMessage, "バックアップエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "DBバックアップエラー", "SettingsForm", ex, "DbManualBackup")
            End Try
        End Sub

        Private Sub btnDbRestoreBackup_Click(sender As Object, e As EventArgs) Handles btnDbRestoreBackup.Click
            Using dlg As New OpenFileDialog()
                dlg.Title = "復元する SQLite バックアップファイルを選択"
                dlg.Filter = "SQLite データベース (*.db)|*.db|すべてのファイル (*.*)|*.*"
                If Directory.Exists(_cfg.DbBackupDir) Then
                    dlg.InitialDirectory = _cfg.DbBackupDir
                End If
                If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

                Dim confirmMsg As String =
                    "選択したバックアップファイルから SQLite データベースを復元しますか？" & Environment.NewLine &
                    dlg.FileName & Environment.NewLine & Environment.NewLine &
                    "※復元前に整合性チェック (PRAGMA integrity_check) を実施し、現行DBも自動退避します。"
                If MessageBox.Show(Me, confirmMsg, "DB復元の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
                    Return
                End If

                Dim res As DbBackupResult = SqliteBackupService.RestoreFromBackup(_cfg, dlg.FileName)
                RefreshDatabaseStatusUi()
                If res.Success Then
                    LoadTemplatesToUi()
                    lblStatus.Text = "SQLite DBをバックアップから復元しました。"
                    MessageBox.Show(Me, "バックアップからの復元が完了しました。", "復元完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    MessageBox.Show(Me, "復元に失敗しました:" & Environment.NewLine & res.ErrorMessage, "復元エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            End Using
        End Sub

        Private Async Sub btnDbRescanAll_Click(sender As Object, e As EventArgs) Handles btnDbRescanAll.Click
            If MessageBox.Show(Me,
                               "全8ルート（作業用・完了後・長期アーカイブ）＋既存Excel・JSONを再スキャンして SQLite DB を最新化しますか？" & Environment.NewLine &
                               "（外付けHDD未接続時の既存履歴は削除せず保全されます）",
                               "全ルート再スキャン＆DB同期",
                               MessageBoxButtons.YesNo,
                               MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If

            btnDbRescanAll.Enabled = False
            btnDbSyncToExcel.Enabled = False
            lblStatus.Text = "全ルート再スキャン＆SQLite DB同期を実行中..."
            Try
                Dim res As DbMigrationResult = Await Task.Run(Function()
                                                                  Return DbMigrationService.RescanAllRootsAndSyncDb(
                                                                      _cfg,
                                                                      includeExcelAndJson:=True,
                                                                      progressLog:=Sub(msg As String)
                                                                                       If Not Me.IsDisposed Then
                                                                                           Me.BeginInvoke(Sub() lblStatus.Text = msg)
                                                                                       End If
                                                                                   End Sub)
                                                              End Function)
                RefreshDatabaseStatusUi()
                lblStatus.Text = String.Format("DB同期完了: 撮影日 {0} / フォルダ {1} / 枚数更新 {2} / 未接続保全 {3}",
                                               res.ImportedShoots, res.ImportedFolders, res.UpdatedPhotoCounts, res.MarkedMissingFolders)
                MessageBox.Show(Me,
                                String.Format("全ルート再スキャン＆SQLite DB同期が完了しました。{0}{0}撮影日: {1} 件{0}フォルダ: {2} 件{0}写真枚数キャッシュ更新: {3} 件{0}未接続ドライブ保全: {4} 件",
                                              Environment.NewLine, res.ImportedShoots, res.ImportedFolders, res.UpdatedPhotoCounts, res.MarkedMissingFolders),
                                "DB同期完了",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information)
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "全ルートDB同期エラー", "SettingsForm", ex, "DbRescanAll")
            Finally
                btnDbRescanAll.Enabled = True
                btnDbSyncToExcel.Enabled = True
            End Try
        End Sub

        Private Async Sub btnDbSyncToExcel_Click(sender As Object, e As EventArgs) Handles btnDbSyncToExcel.Click
            btnDbRescanAll.Enabled = False
            btnDbSyncToExcel.Enabled = False
            lblStatus.Text = "SQLite DB → Excel台帳へ再同期中..."
            Try
                Dim ok As Boolean = Await Task.Run(Function()
                                                       Return HybridSyncService.ExportDbToExcelLedger(
                                                           _cfg,
                                                           Sub(msg As String)
                                                               If Not Me.IsDisposed Then
                                                                   Me.BeginInvoke(Sub() lblStatus.Text = msg)
                                                               End If
                                                           End Sub)
                                                   End Function)
                RefreshDatabaseStatusUi()
                If ok Then
                    MessageBox.Show(Me, "SQLite DB の内容を Excel管理台帳（写真管理一覧.xlsx）へ再同期しました。", "Excel同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    MessageBox.Show(Me, "Excel台帳への同期に失敗しました。Excel で台帳ファイルを開いている場合は閉じてから再実行してください。", "Excel同期保留", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "Excel台帳同期エラー", "SettingsForm", ex, "DbSyncToExcel")
            Finally
                btnDbRescanAll.Enabled = True
                btnDbSyncToExcel.Enabled = True
            End Try
        End Sub

        Private Sub btnDbOpenBackupFolder_Click(sender As Object, e As EventArgs) Handles btnDbOpenBackupFolder.Click
            Try
                Directory.CreateDirectory(_cfg.DbBackupDir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _cfg.DbBackupDir & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "バックアップフォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnDbOpenModelManager_Click(sender As Object, e As EventArgs) Handles btnDbOpenModelManager.Click
            Using dlg As New ModelManagerForm(_cfg)
                dlg.ShowDialog(Me)
            End Using
            RefreshDatabaseStatusUi()
        End Sub

        Private Shared Function ParseExtInput(raw As String) As List(Of String)
            Dim list As New List(Of String)()
            For Each tok In If(raw, "").Split(New Char() {","c, " "c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                Dim s As String = tok.Trim().ToUpperInvariant()
                If Not s.StartsWith(".") Then s = "." & s
                If Not list.Contains(s) Then list.Add(s)
            Next
            Return list
        End Function

#Region "Discord・完了監視タブ"

        Private Sub InitializeDiscordSettingsTab()
            If tabMain Is Nothing Then Return

            _tabDiscord = New TabPage() With {
                .Name = "tabDiscord",
                .Text = "Discord・完了監視",
                .BackColor = Color.White,
                .Padding = New Padding(12)
            }

            ' 1) Luminar 完了監視・電源制御グループ
            Dim grpExportWatch As New GroupBox() With {
                .Text = "Luminar エクスポート完了監視・電源制御設定（Step 5）",
                .Location = New Point(16, 10),
                .Size = New Size(840, 134)
            }

            Dim lblSoundSettle As New Label() With {
                .Text = "完了音検知後の最終待機 (秒):",
                .Location = New Point(18, 28),
                .Size = New Size(192, 22)
            }
            _numExportSoundSettle = New NumericUpDown() With {
                .Location = New Point(214, 25),
                .Size = New Size(66, 23),
                .Minimum = 3,
                .Maximum = 60,
                .Value = 8
            }

            Dim lblIdleFallback As New Label() With {
                .Text = "無音時のアイドル判定 (秒):",
                .Location = New Point(306, 28),
                .Size = New Size(176, 22)
            }
            _numExportIdleFallback = New NumericUpDown() With {
                .Location = New Point(486, 25),
                .Size = New Size(72, 23),
                .Minimum = 15,
                .Maximum = 600,
                .Value = 90
            }

            Dim lblCountdown As New Label() With {
                .Text = "電源操作カウントダウン (秒):",
                .Location = New Point(18, 62),
                .Size = New Size(192, 22)
            }
            _numExportPowerCountdown = New NumericUpDown() With {
                .Location = New Point(214, 59),
                .Size = New Size(66, 23),
                .Minimum = 10,
                .Maximum = 300,
                .Value = 60
            }

            Dim lblWatchTip As New Label() With {
                .Text = "※Luminar 専用の音量ミキサー出力音＋CPU/GPU/書込I/Oを組み合わせて完了を判定します。",
                .ForeColor = Color.DimGray,
                .Location = New Point(306, 62),
                .Size = New Size(520, 22)
            }

            _chkExportAbortOnUnsorted = New CheckBox() With {
                .Text = "未振分・保留ファイルが残っている場合はスリープ／シャットダウンを自動中止する（安全ガード）",
                .AutoSize = True,
                .Checked = True,
                .Location = New Point(18, 98)
            }

            grpExportWatch.Controls.Add(lblSoundSettle)
            grpExportWatch.Controls.Add(_numExportSoundSettle)
            grpExportWatch.Controls.Add(lblIdleFallback)
            grpExportWatch.Controls.Add(_numExportIdleFallback)
            grpExportWatch.Controls.Add(lblCountdown)
            grpExportWatch.Controls.Add(_numExportPowerCountdown)
            grpExportWatch.Controls.Add(lblWatchTip)
            grpExportWatch.Controls.Add(_chkExportAbortOnUnsorted)

            ' 2) Discord リモート通知・ボタン操作グループ
            Dim grpDiscord As New GroupBox() With {
                .Text = "Android / Discord リモート通知・ボタン操作設定（ポート開放・特権インテント不要）",
                .Location = New Point(16, 152),
                .Size = New Size(840, 336)
            }

            _chkDiscordEnabled = New CheckBox() With {
                .Text = "エクスポート完了時の Discord 通知・Android ボタン操作を有効にする",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(18, 24)
            }

            Dim lblToken As New Label() With {
                .Text = "Discord Bot トークン:",
                .Location = New Point(18, 56),
                .Size = New Size(150, 22)
            }
            _txtDiscordBotToken = New TextBox() With {
                .Location = New Point(172, 53),
                .Size = New Size(442, 23),
                .UseSystemPasswordChar = True
            }
            _btnSaveDiscordToken = New Button() With {
                .Text = "暗号化保存",
                .Location = New Point(620, 52),
                .Size = New Size(106, 26),
                .BackColor = Color.FromArgb(239, 246, 255),
                .UseVisualStyleBackColor = False
            }
            _btnDeleteDiscordToken = New Button() With {
                .Text = "削除",
                .Location = New Point(732, 52),
                .Size = New Size(90, 26)
            }
            AddHandler _btnSaveDiscordToken.Click, AddressOf OnSaveDiscordTokenClick
            AddHandler _btnDeleteDiscordToken.Click, AddressOf OnDeleteDiscordTokenClick

            _lblDiscordTokenStatus = New Label() With {
                .Location = New Point(172, 82),
                .Size = New Size(650, 20),
                .Text = "状態: 未登録"
            }

            Dim lblChannelId As New Label() With {
                .Text = "通知先チャンネル ID:",
                .Location = New Point(18, 110),
                .Size = New Size(150, 22)
            }
            _txtDiscordChannelId = New TextBox() With {
                .Location = New Point(172, 107),
                .Size = New Size(220, 23)
            }

            Dim lblAllowedUser As New Label() With {
                .Text = "操作許可ユーザー ID (必須):",
                .Location = New Point(406, 110),
                .Size = New Size(162, 22)
            }
            _txtDiscordAllowedUserId = New TextBox() With {
                .Location = New Point(572, 107),
                .Size = New Size(250, 23)
            }

            Dim lblTimeout As New Label() With {
                .Text = "ボタン待機タイムアウト(分):",
                .Location = New Point(18, 144),
                .Size = New Size(154, 22)
            }
            _numDiscordRemoteTimeout = New NumericUpDown() With {
                .Location = New Point(172, 141),
                .Size = New Size(66, 23),
                .Minimum = 5,
                .Maximum = 180,
                .Value = 30
            }

            _btnVerifyDiscordBot = New Button() With {
                .Text = "Bot確認・招待URLコピー",
                .Location = New Point(256, 138),
                .Size = New Size(226, 29),
                .BackColor = Color.FromArgb(241, 245, 249),
                .UseVisualStyleBackColor = False
            }
            _btnTestDiscordNotify = New Button() With {
                .Text = "テスト通知＆ボタン受信テスト (60秒)",
                .Location = New Point(492, 138),
                .Size = New Size(330, 29),
                .BackColor = Color.FromArgb(220, 252, 231),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .UseVisualStyleBackColor = False
            }
            AddHandler _btnVerifyDiscordBot.Click, AddressOf OnVerifyDiscordBotClick
            AddHandler _btnTestDiscordNotify.Click, AddressOf OnTestDiscordNotifyClick

            _lblDiscordBotStatus = New Label() With {
                .Location = New Point(18, 174),
                .Size = New Size(804, 20),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "※操作許可ユーザー ID を設定したアカウントのみ Discord ボタンから PC を操作できます。"
            }

            Dim txtGuide As New TextBox() With {
                .Location = New Point(18, 198),
                .Size = New Size(804, 126),
                .Multiline = True,
                .ReadOnly = True,
                .ScrollBars = ScrollBars.Vertical,
                .BackColor = Color.FromArgb(248, 250, 252),
                .ForeColor = Color.FromArgb(51, 65, 85),
                .Text = "【初回セットアップ手順（約3分・無料・ポート開放不要）】" & ControlChars.CrLf &
                        "1. Discord Developer Portal (https://discord.com/developers/applications) で「New Application」を作成します。" & ControlChars.CrLf &
                        "2. 左メニュー「Bot」→「Reset Token」でトークンを発行し、上の欄へ貼り付けて「暗号化保存」を押します（特権インテント設定は不要です）。" & ControlChars.CrLf &
                        "3. 「Bot確認・招待URLコピー」を押し、表示された招待URLをブラウザで開いて、ご自身の専用サーバーへ Bot を招待します。" & ControlChars.CrLf &
                        "4. Discord の設定 → 詳細設定 →「開発者モード」を ON にし、通知先チャンネル右クリック「チャンネルIDをコピー」と、ご自身のアイコン右クリック「ユーザーIDをコピー」をそれぞれ入力します。" & ControlChars.CrLf &
                        "5. 「テスト通知＆ボタン受信テスト」を押し、Android の Discord に届いたボタンをタップして成功すれば準備完了です！"
            }

            grpDiscord.Controls.Add(_chkDiscordEnabled)
            grpDiscord.Controls.Add(lblToken)
            grpDiscord.Controls.Add(_txtDiscordBotToken)
            grpDiscord.Controls.Add(_btnSaveDiscordToken)
            grpDiscord.Controls.Add(_btnDeleteDiscordToken)
            grpDiscord.Controls.Add(_lblDiscordTokenStatus)
            grpDiscord.Controls.Add(lblChannelId)
            grpDiscord.Controls.Add(_txtDiscordChannelId)
            grpDiscord.Controls.Add(lblAllowedUser)
            grpDiscord.Controls.Add(_txtDiscordAllowedUserId)
            grpDiscord.Controls.Add(lblTimeout)
            grpDiscord.Controls.Add(_numDiscordRemoteTimeout)
            grpDiscord.Controls.Add(_btnVerifyDiscordBot)
            grpDiscord.Controls.Add(_btnTestDiscordNotify)
            grpDiscord.Controls.Add(_lblDiscordBotStatus)
            grpDiscord.Controls.Add(txtGuide)

            _tabDiscord.Controls.Add(grpExportWatch)
            _tabDiscord.Controls.Add(grpDiscord)
            tabMain.Controls.Add(_tabDiscord)
        End Sub

        Private Sub LoadDiscordSettingsToUi()
            If _numExportSoundSettle Is Nothing Then Return
            _numExportSoundSettle.Value = Math.Max(_numExportSoundSettle.Minimum, Math.Min(_numExportSoundSettle.Maximum, CDec(_cfg.ExportSoundSettleSeconds)))
            _numExportIdleFallback.Value = Math.Max(_numExportIdleFallback.Minimum, Math.Min(_numExportIdleFallback.Maximum, CDec(_cfg.ExportIdleFallbackSeconds)))
            _numExportPowerCountdown.Value = Math.Max(_numExportPowerCountdown.Minimum, Math.Min(_numExportPowerCountdown.Maximum, CDec(_cfg.ExportPowerCountdownSeconds)))
            _chkExportAbortOnUnsorted.Checked = _cfg.ExportAbortPowerOnUnsorted

            _chkDiscordEnabled.Checked = _cfg.DiscordEnabled
            _txtDiscordChannelId.Text = _cfg.DiscordChannelId
            _txtDiscordAllowedUserId.Text = _cfg.DiscordAllowedUserId
            _numDiscordRemoteTimeout.Value = Math.Max(_numDiscordRemoteTimeout.Minimum, Math.Min(_numDiscordRemoteTimeout.Maximum, CDec(_cfg.DiscordRemoteTimeoutMinutes)))

            UpdateDiscordTokenStatusLabel()
        End Sub

        Private Sub UpdateDiscordTokenStatusLabel()
            If _lblDiscordTokenStatus Is Nothing Then Return
            If DiscordRemoteService.HasBotToken(_cfg) Then
                _lblDiscordTokenStatus.Text = "状態: 登録済み（DPAPI 暗号化ファイル: " & _cfg.DiscordBotTokenPath & "）"
                _lblDiscordTokenStatus.ForeColor = Color.FromArgb(22, 163, 74)
            Else
                _lblDiscordTokenStatus.Text = "状態: 未登録（Bot トークンを入力して「暗号化保存」を押してください）"
                _lblDiscordTokenStatus.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        Private Function ResolveEffectiveDiscordToken() As String
            Dim typed As String = If(_txtDiscordBotToken IsNot Nothing, _txtDiscordBotToken.Text.Trim(), "")
            If Not String.IsNullOrWhiteSpace(typed) Then Return typed
            Return DiscordRemoteService.LoadBotToken(_cfg)
        End Function

        Private Sub OnSaveDiscordTokenClick(sender As Object, e As EventArgs)
            Dim rawToken As String = _txtDiscordBotToken.Text.Trim()
            If String.IsNullOrWhiteSpace(rawToken) Then
                MessageBox.Show(Me, "保存する Discord Bot トークンを入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                DiscordRemoteService.SaveBotToken(_cfg, rawToken)
                _txtDiscordBotToken.Clear()
                UpdateDiscordTokenStatusLabel()
                MessageBox.Show(Me, "Discord Bot トークンを Windows DPAPI で暗号化保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "トークンの保存に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnDeleteDiscordTokenClick(sender As Object, e As EventArgs)
            If MessageBox.Show(Me, "保存済みの Discord Bot トークンを削除しますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            DiscordRemoteService.DeleteBotToken(_cfg)
            UpdateDiscordTokenStatusLabel()
        End Sub

        Private Async Sub OnVerifyDiscordBotClick(sender As Object, e As EventArgs)
            Dim token As String = ResolveEffectiveDiscordToken()
            If String.IsNullOrWhiteSpace(token) Then
                MessageBox.Show(Me, "Discord Bot トークンを入力するか、先に暗号化保存してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            _btnVerifyDiscordBot.Enabled = False
            _btnTestDiscordNotify.Enabled = False
            _lblDiscordBotStatus.Text = "Discord Bot 情報を確認中..."
            _lblDiscordBotStatus.ForeColor = Color.FromArgb(37, 99, 235)
            Try
                Dim info As DiscordBotInfo = Await DiscordRemoteService.ValidateBotTokenAsync(token)
                If Not info.Success Then
                    _lblDiscordBotStatus.Text = "確認失敗: " & info.ErrorMessage
                    _lblDiscordBotStatus.ForeColor = Color.FromArgb(185, 28, 28)
                    MessageBox.Show(Me, info.ErrorMessage, "Bot確認エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return
                End If

                _cfg.DiscordClientId = info.BotId
                Dim inviteUrl As String = DiscordRemoteService.BuildBotInviteUrl(info.BotId)
                Try
                    Clipboard.SetText(inviteUrl)
                Catch
                End Try

                _lblDiscordBotStatus.Text = String.Format("Bot確認OK: {0} (ID: {1}) / 招待URLをクリップボードへコピーしました", info.Username, info.BotId)
                _lblDiscordBotStatus.ForeColor = Color.FromArgb(22, 163, 74)

                Dim msg As String =
                    String.Format("Bot 認証に成功しました！{0}{0}Bot名: {1}{0}Client ID: {2}{0}{0}" &
                                  "サーバー招待URLをクリップボードへコピーしました。{0}" &
                                  "今すぐブラウザで招待ページを開きますか？（すでに招待済みの場合は「いいえ」で閉じてください）",
                                  Environment.NewLine, info.Username, info.BotId)
                If MessageBox.Show(Me, msg, "Bot確認完了", MessageBoxButtons.YesNo, MessageBoxIcon.Information) = DialogResult.Yes Then
                    Process.Start(New ProcessStartInfo(inviteUrl) With {.UseShellExecute = True})
                End If
            Catch ex As Exception
                _lblDiscordBotStatus.Text = "Bot確認例外: " & DiscordRemoteService.RedactToken(ex.Message, token)
                _lblDiscordBotStatus.ForeColor = Color.FromArgb(185, 28, 28)
            Finally
                _btnVerifyDiscordBot.Enabled = True
                _btnTestDiscordNotify.Enabled = True
            End Try
        End Sub

        Private Async Sub OnTestDiscordNotifyClick(sender As Object, e As EventArgs)
            Dim token As String = ResolveEffectiveDiscordToken()
            Dim channelId As String = _txtDiscordChannelId.Text.Trim()
            Dim allowedUserId As String = _txtDiscordAllowedUserId.Text.Trim()

            If String.IsNullOrWhiteSpace(token) Then
                MessageBox.Show(Me, "Discord Bot トークンを入力するか、先に暗号化保存してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If String.IsNullOrWhiteSpace(channelId) Then
                MessageBox.Show(Me, "通知先チャンネル ID を入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If String.IsNullOrWhiteSpace(allowedUserId) Then
                MessageBox.Show(Me, "セキュリティのため、操作許可ユーザー ID（ご自身の Discord ユーザーID）を入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            _btnVerifyDiscordBot.Enabled = False
            _btnTestDiscordNotify.Enabled = False
            _lblDiscordBotStatus.Text = "Discord Gateway へ接続し、テスト通知を送信しています..."
            _lblDiscordBotStatus.ForeColor = Color.FromArgb(37, 99, 235)
            lblStatus.Text = "Discord テスト通知＆ボタン受信テスト実行中（最大60秒待機）..."

            Using session As New DiscordRemoteSession(token, allowedUserId)
                Try
                    Dim ready As Boolean = Await session.StartAndWaitReadyAsync(15000)
                    If Not ready Then
                        _lblDiscordBotStatus.Text = "Discord Gateway への接続に失敗しました（トークンまたはネットワークを確認してください）。"
                        _lblDiscordBotStatus.ForeColor = Color.FromArgb(185, 28, 28)
                        MessageBox.Show(Me, _lblDiscordBotStatus.Text, "接続エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End If

                    Dim nonce As String = DiscordRemoteService.GenerateSessionNonce()
                    Dim expiresUtc As DateTime = DateTime.UtcNow.AddSeconds(60)
                    Dim waitTask As Task(Of DiscordInteractionResult) = session.ExpectAction(nonce, expiresUtc)

                    Dim buttons As New List(Of DiscordButtonSpec) From {
                        New DiscordButtonSpec("test_ok", "テスト応答 OK（ここをタップ）", DiscordButtonStyle.Success)
                    }
                    Dim testMsg As String =
                        "🔔 **PhotoTools 接続テスト**" & ControlChars.CrLf &
                        "PC からの通知と Android からのボタン応答を確認しています。" & ControlChars.CrLf &
                        "60秒以内に下のボタンをタップしてください。"

                    Dim sendRes As DiscordMessageSendResult = Await DiscordRemoteService.SendMessageWithButtonsAsync(token, channelId, testMsg, nonce, buttons)
                    If Not sendRes.Success Then
                        _lblDiscordBotStatus.Text = "送信失敗: " & sendRes.ErrorMessage
                        _lblDiscordBotStatus.ForeColor = Color.FromArgb(185, 28, 28)
                        MessageBox.Show(Me, sendRes.ErrorMessage & Environment.NewLine & "※Bot が対象サーバー・チャンネルに招待されているか確認してください。", "送信エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        Return
                    End If

                    _lblDiscordBotStatus.Text = "テスト通知を送信しました！60秒以内に Android の Discord でボタンをタップしてください..."
                    _lblDiscordBotStatus.ForeColor = Color.FromArgb(15, 118, 110)

                    Dim timeoutTask As Task = Task.Delay(60000)
                    Dim completed As Task = Await Task.WhenAny(waitTask, timeoutTask)

                    If completed Is waitTask AndAlso waitTask.Status = TaskStatus.RanToCompletion Then
                        Dim interaction As DiscordInteractionResult = Await waitTask
                        Await DiscordRemoteService.RespondUpdateMessageAsync(
                            interaction.InteractionId,
                            interaction.InteractionToken,
                            "✅ **PhotoTools 接続テスト成功！**" & ControlChars.CrLf &
                            String.Format("操作ユーザー: `{0}` (`{1}`)", interaction.Username, interaction.UserId) & ControlChars.CrLf &
                            "外出先からのシャットダウン／スリープ指示を受け取れる状態です。")

                        _lblDiscordBotStatus.Text = String.Format("ボタン受信テスト成功！ ユーザー: {0} ({1})", interaction.Username, interaction.UserId)
                        _lblDiscordBotStatus.ForeColor = Color.FromArgb(22, 163, 74)
                        lblStatus.Text = "Discord 連携テストに成功しました。"
                        MessageBox.Show(Me,
                                        String.Format("Android / Discord からのボタン応答を正常に受信しました！{0}操作ユーザー: {1} ({2}){0}{0}「すべて保存」を押して設定を確定してください。",
                                                      Environment.NewLine, interaction.Username, interaction.UserId),
                                        "連携テスト成功",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Information)
                    Else
                        session.ClearExpectedAction()
                        Await DiscordRemoteService.UpdateMessageAsync(
                            token,
                            channelId,
                            sendRes.MessageId,
                            "⏱ **PhotoTools 接続テスト（タイムアウト）**" & ControlChars.CrLf &
                            "60秒以内にタップが確認できなかったためテストを終了しました。")

                        _lblDiscordBotStatus.Text = "通知送信は成功しましたが、60秒以内にボタン応答がありませんでした（許可ユーザーIDも確認してください）。"
                        _lblDiscordBotStatus.ForeColor = Color.FromArgb(180, 83, 9)
                        MessageBox.Show(Me, _lblDiscordBotStatus.Text, "タイムアウト", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                Catch ex As Exception
                    _lblDiscordBotStatus.Text = "テスト例外: " & DiscordRemoteService.RedactToken(ex.Message, token)
                    _lblDiscordBotStatus.ForeColor = Color.FromArgb(185, 28, 28)
                    MessageBox.Show(Me, _lblDiscordBotStatus.Text, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Finally
                    _btnVerifyDiscordBot.Enabled = True
                    _btnTestDiscordNotify.Enabled = True
                End Try
            End Using
        End Sub

#End Region
    End Class

End Namespace
