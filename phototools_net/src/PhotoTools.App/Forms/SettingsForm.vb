Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SettingsForm.vb
'   アプリ全設定を8タブで管理する環境設定画面（フォルダパス・期/MEGA・定型文・AI/X・OS連携・DB/台帳・Discord遠隔・機能ON/OFF/モード/ツールチップ）。
' ============================================================================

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

    ''' <summary>
    ''' アプリ全設定を8タブで管理する環境設定画面（フォルダパス・期/MEGA・定型文・AI/X・OS連携・DB/台帳・Discord遠隔・機能ON/OFF/モード/ツールチップ）。
    ''' </summary>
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
        Private _grpExportWatch As GroupBox
        Private _grpDiscord As GroupBox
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
        Private _lblXBrowserType As Label
        Private _cmbXBrowserType As ComboBox
        Private _lblXBrowserDetected As Label
        Private _lblXBrowserExe As Label
        Private _txtXBrowserExe As TextBox
        Private _btnBrowseXBrowser As Button
        Private _btnTestXBrowserLogin As Button
        Private _lblXBrowserHint As Label

        ' 機能ON/OFF・モードタブ（コード生成）
        Private _tabFeatures As TabPage
        Private _grpFeatureToggles As GroupBox
        Private _grpThirdParty As GroupBox
        Private _txtPhotographerName As TextBox
        Private _cmbFeaturePreset As ComboBox
        Private _chkEnableRaw As CheckBox
        Private _chkEnableDevelop As CheckBox
        Private _chkEnableArchive As CheckBox
        Private _btnOpenFeatureWizard As Button
        Private _lblFeatureSummary As Label
        Private _chkThirdPartyMode As CheckBox
        Private _lblThirdPartyStatus As Label
        Private _chkEnableUiToolTips As CheckBox
        Private _isSyncingFeatureControls As Boolean = False

        ' Googleドライブ連携（rclone）タブ（コード生成・通常/配布両モード対応）
        Private _tabGoogleDrive As TabPage
        Private _chkGoogleDriveEnabled As CheckBox
        Private _grpGoogleDriveConfig As GroupBox
        Private _txtRcloneExePath As TextBox
        Private _btnBrowseRcloneExe As Button
        Private _btnDetectRcloneExe As Button
        Private _lblRcloneExeStatus As Label
        Private _cmbGoogleDriveRemote As ComboBox
        Private _btnDetectGoogleDriveRemotes As Button
        Private _btnLaunchRcloneConfig As Button
        Private _txtGoogleDriveLocalRoot As TextBox
        Private _btnBrowseGoogleDriveLocalRoot As Button
        Private _txtGoogleDriveRemoteRoot As TextBox
        Private _btnTestGoogleDriveConnection As Button
        Private _btnOpenRcloneDownload As Button
        Private _btnOpenGoogleDriveHelp As Button
        Private _lblGoogleDriveTestStatus As Label
        Private _isSyncingGoogleDriveControls As Boolean = False

        ' 撮影データ分析・EXIF集計（ExifTool）タブ（コード生成・通常/配布両モード対応）
        Private _tabPhotoStats As TabPage
        Private _chkPhotoStatsEnabled As CheckBox
        Private _grpPhotoStatsConfig As GroupBox
        Private _txtExifToolExePath As TextBox
        Private _btnBrowseExifToolExe As Button
        Private _btnDetectExifToolExe As Button
        Private _lblExifToolExeStatus As Label
        Private _chkPhotoStatsAutoImport As CheckBox
        Private _chkPhotoStatsAutoDevelop As CheckBox
        Private _chkPhotoStatsIncludeRaw As CheckBox
        Private _btnTestExifTool As Button
        Private _btnOpenExifToolDownload As Button
        Private _btnOpenPhotoStatsHelp As Button
        Private _lblExifToolTestStatus As Label
        Private _isSyncingPhotoStatsControls As Boolean = False

        ''' <summary>
        ''' SettingsForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = New AppConfig()
            InitializeComponent()
            InitializeDiscordSettingsTab()
            InitializeGoogleDriveSettingsTab()
            InitializePhotoStatsSettingsTab()
            InitializeFeaturesAndModeTab()
            InitializeExtraMegaAndWatcherControls()
            _isInitialized = True
        End Sub

        ''' <summary>
        ''' SettingsForm のインスタンスを初期化する（引数: cfg、initialTabIndex）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional initialTabIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _initialTabIndex = initialTabIndex
            InitializeComponent()
            InitializeDiscordSettingsTab()
            InitializeGoogleDriveSettingsTab()
            InitializePhotoStatsSettingsTab()
            InitializeFeaturesAndModeTab()
            InitializeExtraMegaAndWatcherControls()
            _isInitialized = True
        End Sub

        ''' <summary>
        ''' 追加・MEGA・監視・コントロール群について初期化して構築する。
        ''' </summary>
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

                _lblXBrowserType = New Label() With {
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

                _lblXBrowserExe = New Label() With {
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

                _lblXBrowserHint = New Label() With {
                    .ForeColor = Color.DimGray,
                    .Location = New Point(198, 546),
                    .Size = New Size(658, 22),
                    .Text = "※送付メッセージ「X DMに貼り付け」で使用します。Chrome / Edge は個別の専用プロファイルでログイン状態を保持します。"
                }

                tabPaths.Controls.Add(_lblXBrowserType)
                tabPaths.Controls.Add(_cmbXBrowserType)
                tabPaths.Controls.Add(_btnTestXBrowserLogin)
                tabPaths.Controls.Add(_lblXBrowserDetected)
                tabPaths.Controls.Add(_lblXBrowserExe)
                tabPaths.Controls.Add(_txtXBrowserExe)
                tabPaths.Controls.Add(_btnBrowseXBrowser)
                tabPaths.Controls.Add(_lblXBrowserHint)
            End If
        End Sub

        ''' <summary>
        ''' 選択中項目・X（旧Twitter）・ブラウザ・Type・キーについて対象の値または情報を取得する。
        ''' </summary>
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

        ''' <summary>
        ''' 選択中項目・X（旧Twitter）・ブラウザ・Type・キーについて対象の値を設定する。
        ''' </summary>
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

        ''' <summary>
        ''' X（旧Twitter）・ブラウザ・Detected・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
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

        ''' <summary>
        ''' Browse・X（旧Twitter）・ブラウザ・Clickについてイベント発生時の後続処理を実行する（OpenFileDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Test・X（旧Twitter）・ブラウザ・Login・Clickについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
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

        ''' <summary>
        ''' SettingsForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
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
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 設定・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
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
            LoadGoogleDriveSettingsToUi()
            LoadPhotoStatsSettingsToUi()
            LoadFeatureAndModeSettingsToUi()
            ApplyFeatureAndModeUiInSettings()

            lblIniPathInfo.Text = "settings.ini: " & _cfg.IniPath
        End Sub

        ''' <summary>
        ''' 常駐・ステータス・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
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

        ''' <summary>
        ''' Enable・常駐・モード（chkEnableResidentMode）のチェック状態変更時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Start・Windows（chkStartWithWindows）のチェック状態変更時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' 定型文テンプレート・トークン・Buttonsについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Sub BuildTemplateTokenButtons()
            If flpTplTokens Is Nothing Then Return
            flpTplTokens.Controls.Clear()
            Dim hideMegaToken As Boolean = IsCurrentUiThirdPartyMode()
            Dim showGoogleDriveToken As Boolean = IsCurrentUiGoogleDriveEnabled()
            For Each token In MessageTemplateService.PlaceholderTokens
                If hideMegaToken AndAlso String.Equals(token, "{MEGAコメント}", StringComparison.Ordinal) Then
                    Continue For
                End If
                If (Not showGoogleDriveToken) AndAlso String.Equals(token, "{GoogleドライブURL}", StringComparison.Ordinal) Then
                    Continue For
                End If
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

        ''' <summary>
        ''' 定型文一覧・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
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

        ''' <summary>
        ''' 定型文テンプレート・一覧について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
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

        ''' <summary>
        ''' 選択中項目・定型文テンプレートについてデータを画面コントロールへバインド表示する。
        ''' </summary>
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

        ''' <summary>
        ''' MEGA・プリセットについて編集内容やトランザクションを確定反映する。
        ''' </summary>
        Private Sub CommitMegaPresetAt(idx As Integer)
            If idx < 0 OrElse idx >= _templateStore.MegaCommentPresets.Count Then Return
            Dim mp As MegaCommentPreset = _templateStore.MegaCommentPresets(idx)
            mp.Name = If(String.IsNullOrWhiteSpace(txtMegaPresetName.Text), "無題パターン", txtMegaPresetName.Text.Trim())
            mp.Body = EncodingHelper.NormalizeCrlf(txtMegaPresetBody.Text)
            If chkMegaPresetDefault.Checked Then
                _templateStore.DefaultMegaCommentId = mp.Id
            End If
        End Sub

        ''' <summary>
        ''' MEGA・プリセット・一覧について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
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

        ''' <summary>
        ''' AI・設定・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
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

        ''' <summary>
        ''' API・キー・ステータス・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateApiKeyStatusLabel()
            If GeminiCharacterService.HasStoredApiKey(_cfg.GeminiApiKeyPath) Then
                lblApiKeyStatus.Text = "状態: 登録済み（DPAPI 暗号化ファイル: " & _cfg.GeminiApiKeyPath & "）"
                lblApiKeyStatus.ForeColor = Color.FromArgb(22, 163, 74)
            Else
                lblApiKeyStatus.Text = "状態: 未登録（AIキャラ名検索を使う前にAPIキーを登録してください）"
                lblApiKeyStatus.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        ''' <summary>
        ''' Browse・フォルダ・Intoに関する処理を実行する（FolderBrowserDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Browse・取込元・1（btnBrowseImport1）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseImport1_Click(sender As Object, e As EventArgs) Handles btnBrowseImport1.Click
            BrowseFolderInto(txtImportRoot1)
        End Sub

        ''' <summary>
        ''' Browse・取込元・2（btnBrowseImport2）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseImport2_Click(sender As Object, e As EventArgs) Handles btnBrowseImport2.Click
            BrowseFolderInto(txtImportRoot2)
        End Sub

        ''' <summary>
        ''' Browse・RAW・1（btnBrowseRaw1）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseRaw1_Click(sender As Object, e As EventArgs) Handles btnBrowseRaw1.Click
            BrowseFolderInto(txtRawSaveRoot)
        End Sub

        ''' <summary>
        ''' Browse・RAW・2（btnBrowseRaw2）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseRaw2_Click(sender As Object, e As EventArgs) Handles btnBrowseRaw2.Click
            BrowseFolderInto(txtRawSaveRoot2)
        End Sub

        ''' <summary>
        ''' Browse・現像後（btnBrowseDev）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseDev_Click(sender As Object, e As EventArgs) Handles btnBrowseDev.Click
            BrowseFolderInto(txtDevelopedRoot)
        End Sub

        ''' <summary>
        ''' Browse・RAW・Arch（btnBrowseRawArch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseRawArch_Click(sender As Object, e As EventArgs) Handles btnBrowseRawArch.Click
            BrowseFolderInto(txtRawArchiveRoot)
        End Sub

        ''' <summary>
        ''' Browse・現像後・Arch（btnBrowseDevArch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseDevArch_Click(sender As Object, e As EventArgs) Handles btnBrowseDevArch.Click
            BrowseFolderInto(txtDevArchiveRoot)
        End Sub

        ''' <summary>
        ''' Browse・取込元・Arch（btnBrowseImportArch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseImportArch_Click(sender As Object, e As EventArgs) Handles btnBrowseImportArch.Click
            BrowseFolderInto(txtImportArchiveRoot)
        End Sub

        ''' <summary>
        ''' Browse・Data・ディレクトリ（btnBrowseDataDir）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseDataDir_Click(sender As Object, e As EventArgs) Handles btnBrowseDataDir.Click
            BrowseFolderInto(txtDataDir)
        End Sub

        ''' <summary>
        ''' Browse・MEGA・Sync（btnBrowseMegaSync）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseMegaSync_Click(sender As Object, e As EventArgs) Handles btnBrowseMegaSync.Click
            BrowseFolderInto(txtMegaSyncRoot)
        End Sub

        ''' <summary>
        ''' Browse・現像・出力先（btnBrowseDevelopOutput）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnBrowseDevelopOutput_Click(sender As Object, e As EventArgs) Handles btnBrowseDevelopOutput.Click
            BrowseFolderInto(txtDevelopOutputFolder)
        End Sub

        ''' <summary>
        ''' Browse・Luminar Neo（btnBrowseLuminarNeo）のクリック時イベントを処理する（OpenFileDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Browse・Excel台帳（btnBrowseExcel）のクリック時イベントを処理する（SaveFileDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Browse・MEGA・Cmd（btnBrowseMegaCmd）のクリック時イベントを処理する（OpenFileDialog を開く）。
        ''' </summary>
        Private Sub btnBrowseMegaCmd_Click(sender As Object, e As EventArgs) Handles btnBrowseMegaCmd.Click
            Using dlg As New OpenFileDialog()
                dlg.Filter = "バッチ/実行ファイル (*.bat;*.exe)|*.bat;*.exe|すべてのファイル (*.*)|*.*"
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    txtMegaCmdPath.Text = dlg.FileName
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Reg・コンテキスト・メニュー（btnRegContextMenu）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRegContextMenu_Click(sender As Object, e As EventArgs) Handles btnRegContextMenu.Click
            Try
                OsRegistrationService.RegisterFolderContextMenu(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableContextMenu:=True)
                MessageBox.Show(Me, "フォルダ右クリックメニュー（被写体プロパティ）を登録しました。", "OS登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Unreg・コンテキスト・メニュー（btnUnregContextMenu）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnUnregContextMenu_Click(sender As Object, e As EventArgs) Handles btnUnregContextMenu.Click
            Try
                OsRegistrationService.UnregisterFolderContextMenu()
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableContextMenu:=False)
                MessageBox.Show(Me, "フォルダ右クリックメニュー登録を解除しました。", "解除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "解除に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Reg・Protocol（btnRegProtocol）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRegProtocol_Click(sender As Object, e As EventArgs) Handles btnRegProtocol.Click
            Try
                OsRegistrationService.RegisterCustomProtocol(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableProtocol:=True)
                MessageBox.Show(Me, "phototools:// カスタムプロトコルを登録しました。", "プロトコル登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Reg・送る(SendTo)（btnRegSendTo）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRegSendTo_Click(sender As Object, e As EventArgs) Handles btnRegSendTo.Click
            Try
                Dim createdCmd As String = OsRegistrationService.RegisterGigaFileSendToViaPhotoTools(Application.ExecutablePath)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableSendTo:=True)
                MessageBox.Show(Me, "送る (SendTo) へギガファイル便アップローダーを登録しました:" & Environment.NewLine & createdCmd, "SendTo登録完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(Me, "登録に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Run・先頭・初期設定（btnRunFirstSetup）のクリック時イベントを処理する（FirstRunSetupDialog を開く）。
        ''' </summary>
        Private Sub btnRunFirstSetup_Click(sender As Object, e As EventArgs) Handles btnRunFirstSetup.Click
            Using dlg As New FirstRunSetupDialog(_cfg)
                dlg.ShowDialog(Me)
            End Using
        End Sub

        ''' <summary>
        ''' Unreg・全体・Os（btnUnregAllOs）のクリック時イベントを処理する（settings.ini へ保存）。
        ''' </summary>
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

        ''' <summary>
        ''' Remove・旧形式・メモ（btnRemoveLegacyMemo）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Sync・フォルダ・写真情報・Tips（btnSyncFolderInfoTips）のクリック時イベントを処理する。
        ''' </summary>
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
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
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

        ''' <summary>
        ''' Open・Data・フォルダ（btnOpenDataFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenDataFolder_Click(sender As Object, e As EventArgs) Handles btnOpenDataFolder.Click
            Dim dir As String = txtDataDir.Text.Trim()
            If Not String.IsNullOrWhiteSpace(dir) Then
                Directory.CreateDirectory(dir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dir & """") With {.UseShellExecute = True})
            End If
        End Sub

        ''' <summary>
        ''' Open・ログ・フォルダ（btnOpenLogFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenLogFolder_Click(sender As Object, e As EventArgs) Handles btnOpenLogFolder.Click
            Dim dir As String = Path.Combine(txtDataDir.Text.Trim(), "logs")
            If Not String.IsNullOrWhiteSpace(dir) Then
                Directory.CreateDirectory(dir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dir & """") With {.UseShellExecute = True})
            End If
        End Sub

        ''' <summary>
        ''' lst・定型文一覧（lstTemplates）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lstTemplates_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lstTemplates.SelectedIndexChanged
            If Not _isInitialized OrElse _isLoadingTemplate Then Return
            If _prevTplIdx >= 0 AndAlso _prevTplIdx < _templateStore.Templates.Count AndAlso _prevTplIdx <> lstTemplates.SelectedIndex Then
                ApplyTemplateEditsAt(_prevTplIdx)
            End If
            _prevTplIdx = lstTemplates.SelectedIndex
            BindSelectedTemplate()
        End Sub

        ''' <summary>
        ''' Add・定型文テンプレート（btnAddTemplate）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Dup・定型文テンプレート（btnDupTemplate）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Delete・定型文テンプレート（btnDeleteTemplate）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnDeleteTemplate_Click(sender As Object, e As EventArgs) Handles btnDeleteTemplate.Click
            Dim idx As Integer = lstTemplates.SelectedIndex
            If idx < 0 OrElse idx >= _templateStore.Templates.Count Then Return
            If MessageBox.Show(Me, String.Format("選択中のテンプレート「{0}」を削除しますか？", _templateStore.Templates(idx).Name), "削除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            _templateStore.Templates.RemoveAt(idx)
            RefreshTemplateList(Math.Max(0, idx - 1))
        End Sub

        ''' <summary>
        ''' Restore・既定値・定型文一覧（btnRestoreDefaultTemplates）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Save・定型文テンプレート・項目（btnSaveTemplateItem）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSaveTemplateItem_Click(sender As Object, e As EventArgs) Handles btnSaveTemplateItem.Click
            ApplyCurrentTemplateEdits()
            RefreshTemplateList(lstTemplates.SelectedIndex)
            lblStatus.Text = "選択中の定型文を一覧に反映しました（「すべて保存」でファイルへ書き出します）。"
        End Sub

        ''' <summary>
        ''' 現在選択中・定型文テンプレート・Editsについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyCurrentTemplateEdits()
            ApplyTemplateEditsAt(lstTemplates.SelectedIndex)
        End Sub

        ''' <summary>
        ''' 定型文テンプレート・Editsについて設定や変更内容を反映・適用する。
        ''' </summary>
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

        ''' <summary>
        ''' 既定値・MEGA・プリセット（cmbDefaultMegaPreset）の選択項目変更時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Add・MEGA・プリセット（btnAddMegaPreset）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Delete・MEGA・プリセット（btnDeleteMegaPreset）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' MEGA・プリセット・既定値（chkMegaPresetDefault）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkMegaPresetDefault_CheckedChanged(sender As Object, e As EventArgs) Handles chkMegaPresetDefault.CheckedChanged
            If Not _isInitialized OrElse _isLoadingMegaPreset Then Return
            Dim idx As Integer = cmbDefaultMegaPreset.SelectedIndex
            If chkMegaPresetDefault.Checked AndAlso idx >= 0 AndAlso idx < _templateStore.MegaCommentPresets.Count Then
                CommitMegaPresetAt(idx)
                _templateStore.DefaultMegaCommentId = _templateStore.MegaCommentPresets(idx).Id
                RefreshMegaPresetList(idx)
            End If
        End Sub

        ''' <summary>
        ''' Save・API・キー（btnSaveApiKey）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Delete・API・キー（btnDeleteApiKey）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Effective・API・キーについて対象パスや設定値を解決する。
        ''' </summary>
        Private Function ResolveEffectiveApiKey() As String
            Dim typed As String = txtGeminiApiKey.Text.Trim()
            If Not String.IsNullOrWhiteSpace(typed) Then Return typed
            Return GeminiCharacterService.LoadApiKey(_cfg.GeminiApiKeyPath)
        End Function

        ''' <summary>
        ''' Fetch・AI・モデル一覧（btnFetchAiModels）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Test・AI・接続（btnTestAiConnection）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' Save・全体（btnSaveAll）のクリック時イベントを処理する（settings.ini へ保存）。
        ''' </summary>
        Private Sub btnSaveAll_Click(sender As Object, e As EventArgs) Handles btnSaveAll.Click
            Try
                ApplyCurrentTemplateEdits()

                ' 配布モード設定を先に反映（通常モード時は機能ON/OFF保存値を上書きせず非破壊保全）
                If Not _cfg.IsEditionLockedThirdParty AndAlso _chkThirdPartyMode IsNot Nothing Then
                    _cfg.ThirdPartyMode = _chkThirdPartyMode.Checked
                End If
                If _cfg.IsDistributionMode Then
                    If _chkEnableRaw IsNot Nothing Then _cfg.SavedEnableRawWorkflow = _chkEnableRaw.Checked
                    If _chkEnableDevelop IsNot Nothing Then _cfg.SavedEnableDevelopWorkflow = _chkEnableDevelop.Checked
                    If _chkEnableArchive IsNot Nothing Then _cfg.SavedEnableArchiveWorkflow = _chkEnableArchive.Checked
                End If
                If _txtPhotographerName IsNot Nothing Then _cfg.PhotographerName = _txtPhotographerName.Text.Trim()
                If _chkEnableUiToolTips IsNot Nothing Then _cfg.EnableUiToolTips = _chkEnableUiToolTips.Checked
                _cfg.FeatureProfileInitialized = True

                _cfg.ImportRoot1 = ConfigService.NormalizeDirPath(txtImportRoot1.Text)
                If txtImportRoot2.Enabled Then
                    _cfg.ImportRoot2 = ConfigService.NormalizeDirPath(txtImportRoot2.Text)
                End If
                If txtRawSaveRoot.Enabled Then
                    _cfg.RawSaveRoot = ConfigService.NormalizeDirPath(txtRawSaveRoot.Text)
                End If
                If txtRawSaveRoot2.Enabled Then
                    _cfg.RawSaveRoot2 = ConfigService.NormalizeDirPath(txtRawSaveRoot2.Text)
                End If
                If txtDevelopedRoot.Enabled Then
                    _cfg.DevelopedRoot = ConfigService.NormalizeDirPath(txtDevelopedRoot.Text)
                End If
                If txtRawArchiveRoot.Enabled Then
                    _cfg.RawArchiveRoot = ConfigService.NormalizeDirPath(txtRawArchiveRoot.Text)
                End If
                If txtDevArchiveRoot.Enabled Then
                    _cfg.DevelopedArchiveRoot = ConfigService.NormalizeDirPath(txtDevArchiveRoot.Text)
                End If
                If txtImportArchiveRoot.Enabled Then
                    _cfg.ImportArchiveRoot = ConfigService.NormalizeDirPath(txtImportArchiveRoot.Text)
                End If
                _cfg.DataDir = ConfigService.NormalizeDirPath(txtDataDir.Text)
                _cfg.ExcelPath = txtExcelPath.Text.Trim()
                If txtDevelopOutputFolder.Enabled Then
                    _cfg.DevelopOutputFolder = ConfigService.NormalizeDirPath(txtDevelopOutputFolder.Text)
                End If
                If txtLuminarNeoExe.Enabled Then
                    _cfg.LuminarNeoExePath = txtLuminarNeoExe.Text.Trim().Trim(""""c)
                End If
                _cfg.XBrowserType = GetSelectedXBrowserTypeKey()
                If _txtXBrowserExe IsNot Nothing Then
                    _cfg.XBrowserExePath = _txtXBrowserExe.Text.Trim().Trim(""""c)
                End If

                If txtQ1.Enabled Then
                    _cfg.Q1Months = ParseMonthsInput(txtQ1.Text, New Integer() {1, 2, 3})
                    _cfg.Q2Months = ParseMonthsInput(txtQ2.Text, New Integer() {4, 5, 6})
                    _cfg.Q3Months = ParseMonthsInput(txtQ3.Text, New Integer() {7, 8, 9})
                    _cfg.Q4Months = ParseMonthsInput(txtQ4.Text, New Integer() {10, 11, 12})
                End If

                If txtRawExt.Enabled Then
                    _cfg.RawExtensions = ParseExtInput(txtRawExt.Text)
                End If
                _cfg.ImageExtensions = ParseExtInput(txtImgExt.Text)

                ' 配布モード中は MEGA 関連設定を上書きせず既存値をそのまま保全
                If _cfg.IsMegaEnabled Then
                    _cfg.MegaCmdPath = txtMegaCmdPath.Text.Trim()
                    _cfg.MegaRemoteRoot = txtMegaRemoteRoot.Text.Trim()
                    If _txtMegaImportRemoteRoot IsNot Nothing Then
                        _cfg.MegaImportRemoteRoot = _txtMegaImportRemoteRoot.Text.Trim()
                    End If
                    _cfg.MegaSyncRootPath = ConfigService.NormalizeDirPath(txtMegaSyncRoot.Text)
                    _cfg.MegaLogPath = txtMegaLogPath.Text.Trim()
                End If
                _cfg.EnableFolderInfoTip = chkEnableFolderInfoTip.Checked
                _cfg.EnableResidentMode = chkEnableResidentMode.Checked
                _cfg.StartWithWindows = chkStartWithWindows.Checked AndAlso chkEnableResidentMode.Checked
                _cfg.ShowTrayBalloon = chkShowTrayBalloon.Checked
                If _numWorkingRefreshCooldown IsNot Nothing Then
                    _cfg.WorkingAutoRefreshCooldownSeconds = CInt(_numWorkingRefreshCooldown.Value)
                End If

                ' 配布モード時は Discord・完了監視設定を上書きせず非破壊保全
                If _cfg.IsDiscordEnabled AndAlso _numExportSoundSettle IsNot Nothing Then
                    If _numExportSoundSettle.Enabled Then
                        _cfg.ExportSoundSettleSeconds = CInt(_numExportSoundSettle.Value)
                        _cfg.ExportIdleFallbackSeconds = CInt(_numExportIdleFallback.Value)
                        _cfg.ExportPowerCountdownSeconds = CInt(_numExportPowerCountdown.Value)
                        _cfg.ExportAbortPowerOnUnsorted = _chkExportAbortOnUnsorted.Checked
                    End If
                    _cfg.DiscordEnabled = _chkDiscordEnabled.Checked
                    _cfg.DiscordChannelId = _txtDiscordChannelId.Text.Trim()
                    _cfg.DiscordAllowedUserId = _txtDiscordAllowedUserId.Text.Trim()
                    _cfg.DiscordRemoteTimeoutMinutes = CInt(_numDiscordRemoteTimeout.Value)
                End If

                ' Googleドライブ連携（rclone）設定を保存（OFF 時も入力済みパス・リモート名は非破壊で保持）
                If _chkGoogleDriveEnabled IsNot Nothing Then
                    _cfg.EnableGoogleDriveIntegration = _chkGoogleDriveEnabled.Checked
                End If
                If _txtRcloneExePath IsNot Nothing Then
                    _cfg.RcloneExePath = _txtRcloneExePath.Text.Trim().Trim(""""c)
                End If
                If _cmbGoogleDriveRemote IsNot Nothing Then
                    _cfg.GoogleDriveRcloneRemote = GoogleDriveRcloneService.NormalizeRemoteName(_cmbGoogleDriveRemote.Text)
                End If
                If _txtGoogleDriveLocalRoot IsNot Nothing Then
                    _cfg.GoogleDriveLocalSyncRoot = ConfigService.NormalizeDirPath(_txtGoogleDriveLocalRoot.Text)
                End If
                If _txtGoogleDriveRemoteRoot IsNot Nothing Then
                    _cfg.GoogleDriveRemoteRoot = _txtGoogleDriveRemoteRoot.Text.Trim()
                End If

                ' 撮影データ分析・EXIF集計（ExifTool）設定を保存（OFF 時もパス・自動登録オプション・DBデータは非破壊で保持）
                If _chkPhotoStatsEnabled IsNot Nothing Then
                    _cfg.EnablePhotoStats = _chkPhotoStatsEnabled.Checked
                End If
                If _txtExifToolExePath IsNot Nothing Then
                    _cfg.ExifToolExePath = _txtExifToolExePath.Text.Trim().Trim(""""c)
                End If
                If _chkPhotoStatsAutoImport IsNot Nothing Then
                    _cfg.PhotoStatsAutoScanOnImport = _chkPhotoStatsAutoImport.Checked
                End If
                If _chkPhotoStatsAutoDevelop IsNot Nothing Then
                    _cfg.PhotoStatsAutoScanOnDevelop = _chkPhotoStatsAutoDevelop.Checked
                End If
                If _chkPhotoStatsIncludeRaw IsNot Nothing Then
                    _cfg.PhotoStatsIncludeRaw = _chkPhotoStatsIncludeRaw.Checked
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

                ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
                If _cfg.IsMegaEnabled Then
                    CommitMegaPresetAt(cmbDefaultMegaPreset.SelectedIndex)
                End If
                MessageTemplateService.SaveStore(_cfg, _templateStore)

                ' Gemini AI 設定は通常モード時のみ保存（配布モード時は既存設定・APIキーを非破壊保全）
                If _cfg.IsGeminiAiEnabled Then
                    _aiSettings.ModelName = GeminiCharacterService.NormalizeModelName(cmbAiModel.Text)
                    _aiSettings.PaidTierConfirmed = chkPaidTierConfirmed.Checked
                    _aiSettings.MaxImageEdgePx = CInt(numMaxEdge.Value)
                    _aiSettings.JpegQuality = CInt(numJpegQuality.Value)
                    _aiSettings.DefaultMaskStyle = If(cmbDefaultMaskStyle.SelectedItem IsNot Nothing, cmbDefaultMaskStyle.SelectedItem.ToString(), "Black")
                    _aiSettings.DefaultOutputFormat = If(cmbDefaultOutputFmt.SelectedItem IsNot Nothing, cmbDefaultOutputFmt.SelectedItem.ToString(), "CharWithSeries")
                    GeminiCharacterService.SaveSettings(_cfg.AiCharacterSettingsPath, _aiSettings)
                End If

                AppLogger.Write("SettingsForm", String.Format("設定を保存しました: Ini={0} / Resident={1} / Startup={2} / RAW={3} / Dev={4} / Arch={5} / ThirdParty={6}",
                                                              _cfg.IniPath, _cfg.EnableResidentMode, _cfg.StartWithWindows,
                                                              _cfg.EnableRawWorkflow, _cfg.EnableDevelopWorkflow, _cfg.EnableArchiveWorkflow,
                                                              _cfg.EffectiveThirdPartyMode), "INFO")
                lblStatus.Text = "全設定を保存しました: " & DateTime.Now.ToString("HH:mm:ss")
                Me.DialogResult = DialogResult.OK
                MessageBox.Show(Me, "設定を保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "設定保存エラー", "SettingsForm", ex, "SaveAll")
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Me.Close()
        End Sub

        ''' <summary>
        ''' Months・Inputについて文字列やデータを解析して構造化する。
        ''' </summary>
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

        ''' <summary>
        ''' データベース・ステータス・UIについて表示内容や一覧を最新状態へ再描画・更新する（SQLite DB へアクセス）。
        ''' </summary>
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

        ''' <summary>
        ''' Refresh・SQLite DB・ステータス（btnRefreshDbStatus）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRefreshDbStatus_Click(sender As Object, e As EventArgs) Handles btnRefreshDbStatus.Click
            RefreshDatabaseStatusUi()
            lblStatus.Text = "SQLite DB状態を再読込しました: " & DateTime.Now.ToString("HH:mm:ss")
        End Sub

        ''' <summary>
        ''' SQLite DB・マニュアル・バックアップ（btnDbManualBackup）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' SQLite DB・Restore・バックアップ（btnDbRestoreBackup）のクリック時イベントを処理する（OpenFileDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' SQLite DB・Rescan・全体（btnDbRescanAll）のクリック時イベントを処理する。
        ''' </summary>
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
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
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

        ''' <summary>
        ''' SQLite DB・Sync・Excel台帳（btnDbSyncToExcel）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnDbSyncToExcel_Click(sender As Object, e As EventArgs) Handles btnDbSyncToExcel.Click
            btnDbRescanAll.Enabled = False
            btnDbSyncToExcel.Enabled = False
            lblStatus.Text = "SQLite DB → Excel台帳へ再同期中..."
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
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

        ''' <summary>
        ''' SQLite DB・Open・バックアップ・フォルダ（btnDbOpenBackupFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnDbOpenBackupFolder_Click(sender As Object, e As EventArgs) Handles btnDbOpenBackupFolder.Click
            Try
                Directory.CreateDirectory(_cfg.DbBackupDir)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & _cfg.DbBackupDir & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "バックアップフォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' SQLite DB・Open・モデル（被写体）・管理（btnDbOpenModelManager）のクリック時イベントを処理する（ModelManagerForm を開く）。
        ''' </summary>
        Private Sub btnDbOpenModelManager_Click(sender As Object, e As EventArgs) Handles btnDbOpenModelManager.Click
            Using dlg As New ModelManagerForm(_cfg)
                dlg.ShowDialog(Me)
            End Using
            RefreshDatabaseStatusUi()
        End Sub

        ''' <summary>
        ''' 拡張子・Inputについて文字列やデータを解析して構造化する。
        ''' </summary>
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

        ''' <summary>
        ''' Discord・設定・タブについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeDiscordSettingsTab()
            If tabMain Is Nothing Then Return

            _tabDiscord = New TabPage() With {
                .Name = "tabDiscord",
                .Text = "Discord・完了監視",
                .BackColor = Color.White,
                .Padding = New Padding(12)
            }

            ' 1) Luminar 完了監視・電源制御グループ
            _grpExportWatch = New GroupBox() With {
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

            _grpExportWatch.Controls.Add(lblSoundSettle)
            _grpExportWatch.Controls.Add(_numExportSoundSettle)
            _grpExportWatch.Controls.Add(lblIdleFallback)
            _grpExportWatch.Controls.Add(_numExportIdleFallback)
            _grpExportWatch.Controls.Add(lblCountdown)
            _grpExportWatch.Controls.Add(_numExportPowerCountdown)
            _grpExportWatch.Controls.Add(lblWatchTip)
            _grpExportWatch.Controls.Add(_chkExportAbortOnUnsorted)

            ' 2) Discord リモート通知・ボタン操作グループ
            _grpDiscord = New GroupBox() With {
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

            _grpDiscord.Controls.Add(_chkDiscordEnabled)
            _grpDiscord.Controls.Add(lblToken)
            _grpDiscord.Controls.Add(_txtDiscordBotToken)
            _grpDiscord.Controls.Add(_btnSaveDiscordToken)
            _grpDiscord.Controls.Add(_btnDeleteDiscordToken)
            _grpDiscord.Controls.Add(_lblDiscordTokenStatus)
            _grpDiscord.Controls.Add(lblChannelId)
            _grpDiscord.Controls.Add(_txtDiscordChannelId)
            _grpDiscord.Controls.Add(lblAllowedUser)
            _grpDiscord.Controls.Add(_txtDiscordAllowedUserId)
            _grpDiscord.Controls.Add(lblTimeout)
            _grpDiscord.Controls.Add(_numDiscordRemoteTimeout)
            _grpDiscord.Controls.Add(_btnVerifyDiscordBot)
            _grpDiscord.Controls.Add(_btnTestDiscordNotify)
            _grpDiscord.Controls.Add(_lblDiscordBotStatus)
            _grpDiscord.Controls.Add(txtGuide)

            _tabDiscord.Controls.Add(_grpExportWatch)
            _tabDiscord.Controls.Add(_grpDiscord)
            tabMain.Controls.Add(_tabDiscord)
        End Sub

        ''' <summary>
        ''' Discord・設定・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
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

        ''' <summary>
        ''' Discord・トークン・ステータス・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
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

        ''' <summary>
        ''' Effective・Discord・トークンについて対象パスや設定値を解決する。
        ''' </summary>
        Private Function ResolveEffectiveDiscordToken() As String
            Dim typed As String = If(_txtDiscordBotToken IsNot Nothing, _txtDiscordBotToken.Text.Trim(), "")
            If Not String.IsNullOrWhiteSpace(typed) Then Return typed
            Return DiscordRemoteService.LoadBotToken(_cfg)
        End Function

        ''' <summary>
        ''' Save・Discord・トークン・Clickについてイベント発生時の後続処理を実行する。
        ''' </summary>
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

        ''' <summary>
        ''' Delete・Discord・トークン・Clickについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnDeleteDiscordTokenClick(sender As Object, e As EventArgs)
            If MessageBox.Show(Me, "保存済みの Discord Bot トークンを削除しますか？", "確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            DiscordRemoteService.DeleteBotToken(_cfg)
            UpdateDiscordTokenStatusLabel()
        End Sub

        ''' <summary>
        ''' Verify・Discord・Bot・Clickについて非同期でイベント発生時の後続処理を実行する（外部アプリまたはエクスプローラーを起動・クリップボード操作を行う）。
        ''' </summary>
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

        ''' <summary>
        ''' Test・Discord・Notify・Clickについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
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

#Region "機能ON/OFF・モードタブ"

        ''' <summary>
        ''' 機能ON/OFF設定・モード・タブについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeFeaturesAndModeTab()
            If tabMain Is Nothing Then Return

            _tabFeatures = New TabPage() With {
                .Name = "tabFeatures",
                .Text = "機能ON/OFF・モード",
                .BackColor = Color.White,
                .Padding = New Padding(12)
            }

            ' 1) プロフィール（撮影者名）・操作ガイド設定グループ
            Dim grpProfile As New GroupBox() With {
                .Text = "撮影者プロフィール・操作ガイド設定",
                .Location = New Point(16, 10),
                .Size = New Size(840, 88)
            }
            Dim lblPhotographer As New Label() With {
                .Text = "撮影者名 / ハンドルネーム:",
                .Location = New Point(18, 26),
                .Size = New Size(170, 22)
            }
            _txtPhotographerName = New TextBox() With {
                .Location = New Point(194, 23),
                .Size = New Size(320, 23),
                .PlaceholderText = "例: カメラマン名（空欄時は定型文で省略されます）"
            }
            Dim lblPhotographerHint As New Label() With {
                .Text = "※送付メッセージ定型文で {撮影者名} に自動置換されます。",
                .ForeColor = Color.DimGray,
                .Location = New Point(522, 26),
                .Size = New Size(306, 22)
            }
            _chkEnableUiToolTips = New CheckBox() With {
                .Name = "chkEnableUiToolTips",
                .Text = "マウスを置いたボタン・タブ・入力項目に詳細なツールチップ説明を表示する（全画面共通・保存で即時反映）",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(18, 56),
                .Checked = True
            }
            grpProfile.Controls.Add(lblPhotographer)
            grpProfile.Controls.Add(_txtPhotographerName)
            grpProfile.Controls.Add(lblPhotographerHint)
            grpProfile.Controls.Add(_chkEnableUiToolTips)

            ' 2) 機能のON/OFF設定グループ（配布モード時のみ表示・通常モードでは非表示）
            _grpFeatureToggles = New GroupBox() With {
                .Text = "利用する機能の ON / OFF（OFF にした関連ボタン・項目は非表示になります）",
                .Location = New Point(16, 104),
                .Size = New Size(840, 236)
            }

            Dim lblPreset As New Label() With {
                .Text = "かんたんプリセット:",
                .Location = New Point(18, 26),
                .Size = New Size(136, 22)
            }
            _cmbFeaturePreset = New ComboBox() With {
                .Location = New Point(158, 23),
                .Size = New Size(310, 23),
                .DropDownStyle = ComboBoxStyle.DropDownList
            }
            _cmbFeaturePreset.Items.Add("フル機能（RAW + 現像 + アーカイブ）")
            _cmbFeaturePreset.Items.Add("RAW + 現像（アーカイブなし）")
            _cmbFeaturePreset.Items.Add("JPEGのみ・シンプル運用（すべてOFF）")
            _cmbFeaturePreset.Items.Add("カスタム（下のチェックで個別に設定）")
            AddHandler _cmbFeaturePreset.SelectedIndexChanged, AddressOf OnFeaturePresetChanged

            _btnOpenFeatureWizard = New Button() With {
                .Text = "初回機能選択ウィザードを開く...",
                .Location = New Point(596, 21),
                .Size = New Size(226, 28),
                .BackColor = Color.FromArgb(239, 246, 255),
                .UseVisualStyleBackColor = False
            }
            AddHandler _btnOpenFeatureWizard.Click, AddressOf OnOpenFeatureWizardClick

            _chkEnableRaw = New CheckBox() With {
                .Text = "RAWデータ管理を使う（取込時のRAW分離保存・RAWフォルダ管理・RAWアーカイブ）",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(22, 62)
            }
            _chkEnableDevelop = New CheckBox() With {
                .Text = "現像ワークフローを使う（現像後フォルダへの振分・管理。OFF時は取込フォルダを直接管理・送付対象にします）",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(22, 92)
            }
            _chkEnableArchive = New CheckBox() With {
                .Text = "アーカイブ機能を使う（期別アーカイブ退避・メイン画面の「長期アーカイブ」表示）",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(22, 122)
            }

            AddHandler _chkEnableRaw.CheckedChanged, AddressOf OnFeatureToggleCheckChanged
            AddHandler _chkEnableDevelop.CheckedChanged, AddressOf OnFeatureToggleCheckChanged
            AddHandler _chkEnableArchive.CheckedChanged, AddressOf OnFeatureToggleCheckChanged

            _lblFeatureSummary = New Label() With {
                .Location = New Point(22, 152),
                .Size = New Size(798, 72),
                .BackColor = Color.FromArgb(248, 250, 252),
                .ForeColor = Color.FromArgb(51, 65, 85),
                .BorderStyle = BorderStyle.FixedSingle,
                .Padding = New Padding(8, 6, 8, 6),
                .Text = ""
            }

            _grpFeatureToggles.Controls.Add(lblPreset)
            _grpFeatureToggles.Controls.Add(_cmbFeaturePreset)
            _grpFeatureToggles.Controls.Add(_btnOpenFeatureWizard)
            _grpFeatureToggles.Controls.Add(_chkEnableRaw)
            _grpFeatureToggles.Controls.Add(_chkEnableDevelop)
            _grpFeatureToggles.Controls.Add(_chkEnableArchive)
            _grpFeatureToggles.Controls.Add(_lblFeatureSummary)

            ' 3) 配布モード設定グループ
            _grpThirdParty = New GroupBox() With {
                .Text = "配布モード設定",
                .Location = New Point(16, 346),
                .Size = New Size(840, 134)
            }

            _chkThirdPartyMode = New CheckBox() With {
                .Text = "配布モードを有効にする（配布版テスト用：機能ON/OFF設定を有効化し、MEGA・Luminar・Discord・AI・作業用2段階を非表示）",
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold, GraphicsUnit.Point),
                .Location = New Point(22, 26)
            }
            AddHandler _chkThirdPartyMode.CheckedChanged, AddressOf OnFeatureToggleCheckChanged

            _lblThirdPartyStatus = New Label() With {
                .Location = New Point(22, 54),
                .Size = New Size(798, 68),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = ""
            }

            _grpThirdParty.Controls.Add(_chkThirdPartyMode)
            _grpThirdParty.Controls.Add(_lblThirdPartyStatus)

            _tabFeatures.Controls.Add(grpProfile)
            _tabFeatures.Controls.Add(_grpFeatureToggles)
            _tabFeatures.Controls.Add(_grpThirdParty)
            tabMain.Controls.Add(_tabFeatures)
        End Sub

        ''' <summary>
        ''' Google ドライブ連携（rclone）タブを構築する（通常モード・配布モード共通で利用可能）。
        ''' </summary>
        Private Sub InitializeGoogleDriveSettingsTab()
            If tabMain Is Nothing OrElse _tabGoogleDrive IsNot Nothing Then Return

            _tabGoogleDrive = New TabPage("Googleドライブ連携") With {
                .Name = "tabGoogleDrive",
                .BackColor = Color.White,
                .Padding = New Padding(10),
                .AutoScroll = True
            }

            Dim grpToggle As New GroupBox() With {
                .Text = "Google ドライブ共有リンク取得機能（rclone 連携）",
                .Location = New Point(12, 10),
                .Size = New Size(868, 92)
            }
            _chkGoogleDriveEnabled = New CheckBox() With {
                .Name = "chkGoogleDriveEnabled",
                .Text = "Googleドライブ共有リンク取得機能を有効にする（通常モード・配布モード両対応 / 既定 OFF）",
                .Location = New Point(14, 24),
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.5!, FontStyle.Bold),
                .ForeColor = Color.FromArgb(15, 118, 110)
            }
            AddHandler _chkGoogleDriveEnabled.CheckedChanged, AddressOf OnGoogleDriveEnabledChanged

            Dim lblToggleHint As New Label() With {
                .Text = "※OFF の間は写真情報エディタ・送付メッセージ画面の Google ドライブ欄を非表示にします（取得済み URL や下記設定は消去されません）。" & Environment.NewLine &
                        "※パソコン版 Google ドライブで同期済みのフォルダに対し、rclone link を使ってワンクリックで共有 URL を取得します（GCP開発者設定不要）。",
                .Location = New Point(18, 50),
                .Size = New Size(836, 36),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            grpToggle.Controls.Add(_chkGoogleDriveEnabled)
            grpToggle.Controls.Add(lblToggleHint)

            _grpGoogleDriveConfig = New GroupBox() With {
                .Text = "rclone 実行ファイル・リモート・パス対応設定",
                .Location = New Point(12, 112),
                .Size = New Size(868, 336)
            }

            ' Row 1: rclone.exe パス
            Dim lblExe As New Label() With {.Text = "rclone.exe パス", .Location = New Point(14, 30), .Size = New Size(156, 20)}
            _txtRcloneExePath = New TextBox() With {.Name = "txtRcloneExePath", .Location = New Point(176, 27), .Size = New Size(486, 23)}
            AddHandler _txtRcloneExePath.TextChanged, Sub(s, ev) UpdateRcloneExeStatusLabel()
            _btnBrowseRcloneExe = New Button() With {.Name = "btnBrowseRcloneExe", .Text = "参照...", .Location = New Point(668, 26), .Size = New Size(80, 26)}
            AddHandler _btnBrowseRcloneExe.Click, AddressOf OnBrowseRcloneExeClick
            _btnDetectRcloneExe = New Button() With {.Name = "btnDetectRcloneExe", .Text = "自動検出", .Location = New Point(754, 26), .Size = New Size(96, 26)}
            AddHandler _btnDetectRcloneExe.Click, AddressOf OnDetectRcloneExeClick
            _lblRcloneExeStatus = New Label() With {
                .Location = New Point(176, 54),
                .Size = New Size(674, 20),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "空欄時は PATH および標準配置先から rclone.exe を自動検出します。"
            }

            ' Row 2: rclone リモート名
            Dim lblRemote As New Label() With {.Text = "rclone リモート名", .Location = New Point(14, 86), .Size = New Size(156, 20)}
            _cmbGoogleDriveRemote = New ComboBox() With {
                .Name = "cmbGoogleDriveRemote",
                .DropDownStyle = ComboBoxStyle.DropDown,
                .Location = New Point(176, 83),
                .Size = New Size(256, 23)
            }
            _btnDetectGoogleDriveRemotes = New Button() With {
                .Name = "btnDetectGoogleDriveRemotes",
                .Text = "リモート自動検出",
                .Location = New Point(440, 82),
                .Size = New Size(146, 26),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnDetectGoogleDriveRemotes.Click, AddressOf OnDetectGoogleDriveRemotesClick
            _btnLaunchRcloneConfig = New Button() With {
                .Name = "btnLaunchRcloneConfig",
                .Text = "rclone初期設定を開く",
                .Location = New Point(594, 82),
                .Size = New Size(164, 26),
                .BackColor = Color.FromArgb(224, 242, 254),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnLaunchRcloneConfig.Click, AddressOf OnLaunchRcloneConfigClick
            Dim lblRemoteHint As New Label() With {
                .Text = "例: gdrive（rclone config で作成した Google Drive 用リモート名。未作成時は右の「rclone初期設定を開く」からブラウザログインで作成できます）",
                .Location = New Point(176, 111),
                .Size = New Size(674, 20),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }

            ' Row 3: ローカル同期ルート
            Dim lblLocalRoot As New Label() With {.Text = "ローカル同期ルート", .Location = New Point(14, 144), .Size = New Size(156, 20)}
            _txtGoogleDriveLocalRoot = New TextBox() With {.Name = "txtGoogleDriveLocalRoot", .Location = New Point(176, 141), .Size = New Size(582, 23)}
            _btnBrowseGoogleDriveLocalRoot = New Button() With {.Name = "btnBrowseGoogleDriveLocalRoot", .Text = "参照...", .Location = New Point(764, 140), .Size = New Size(86, 26)}
            AddHandler _btnBrowseGoogleDriveLocalRoot.Click, AddressOf OnBrowseGoogleDriveLocalRootClick
            Dim lblLocalHint As New Label() With {
                .Text = "例: G:\マイドライブ\写真\現像後（空欄時は PhotoTools の現像後ルート／取込ルートを基準フォルダとして自動参照します）",
                .Location = New Point(176, 168),
                .Size = New Size(674, 20),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }

            ' Row 4: Googleドライブ側の基準パス
            Dim lblRemoteRoot As New Label() With {.Text = "Googleドライブ基準パス", .Location = New Point(14, 200), .Size = New Size(156, 20)}
            _txtGoogleDriveRemoteRoot = New TextBox() With {.Name = "txtGoogleDriveRemoteRoot", .Location = New Point(176, 197), .Size = New Size(674, 23)}
            Dim lblRemoteRootHint As New Label() With {
                .Text = "例: /写真/現像後（上記ローカル同期ルートに対応する Google ドライブ上のフォルダパス。マイドライブ直下なら空欄）",
                .Location = New Point(176, 224),
                .Size = New Size(674, 20),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }

            ' Row 5: 接続テスト・公式サイト・ヘルプ
            _btnTestGoogleDriveConnection = New Button() With {
                .Name = "btnTestGoogleDriveConnection",
                .Text = "接続テスト（フォルダ存在確認）",
                .Location = New Point(176, 256),
                .Size = New Size(224, 30),
                .BackColor = Color.FromArgb(15, 118, 110),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnTestGoogleDriveConnection.Click, AddressOf OnTestGoogleDriveConnectionClick

            _btnOpenRcloneDownload = New Button() With {
                .Name = "btnOpenRcloneDownload",
                .Text = "rclone ダウンロードページを開く",
                .Location = New Point(410, 256),
                .Size = New Size(220, 30),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnOpenRcloneDownload.Click, AddressOf OnOpenRcloneDownloadClick

            _btnOpenGoogleDriveHelp = New Button() With {
                .Name = "btnOpenGoogleDriveHelp",
                .Text = "導入手順ヘルプを見る",
                .Location = New Point(640, 256),
                .Size = New Size(176, 30),
                .BackColor = Color.FromArgb(238, 242, 255),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnOpenGoogleDriveHelp.Click, AddressOf OnOpenGoogleDriveHelpClick

            _lblGoogleDriveTestStatus = New Label() With {
                .Location = New Point(176, 294),
                .Size = New Size(674, 34),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "接続テストを実行すると rclone のログイン状態と基準フォルダの到達性を確認します。"
            }

            _grpGoogleDriveConfig.Controls.AddRange(New Control() {
                lblExe, _txtRcloneExePath, _btnBrowseRcloneExe, _btnDetectRcloneExe, _lblRcloneExeStatus,
                lblRemote, _cmbGoogleDriveRemote, _btnDetectGoogleDriveRemotes, _btnLaunchRcloneConfig, lblRemoteHint,
                lblLocalRoot, _txtGoogleDriveLocalRoot, _btnBrowseGoogleDriveLocalRoot, lblLocalHint,
                lblRemoteRoot, _txtGoogleDriveRemoteRoot, lblRemoteRootHint,
                _btnTestGoogleDriveConnection, _btnOpenRcloneDownload, _btnOpenGoogleDriveHelp, _lblGoogleDriveTestStatus
            })

            _tabGoogleDrive.Controls.Add(grpToggle)
            _tabGoogleDrive.Controls.Add(_grpGoogleDriveConfig)
            tabMain.Controls.Add(_tabGoogleDrive)
        End Sub

        Private Function IsCurrentUiGoogleDriveEnabled() As Boolean
            If _chkGoogleDriveEnabled IsNot Nothing Then Return _chkGoogleDriveEnabled.Checked
            Return _cfg.IsGoogleDriveEnabled
        End Function

        Private Sub LoadGoogleDriveSettingsToUi()
            _isSyncingGoogleDriveControls = True
            Try
                If _chkGoogleDriveEnabled IsNot Nothing Then
                    _chkGoogleDriveEnabled.Checked = _cfg.EnableGoogleDriveIntegration
                End If
                If _txtRcloneExePath IsNot Nothing Then
                    _txtRcloneExePath.Text = If(_cfg.RcloneExePath, "")
                End If
                If _cmbGoogleDriveRemote IsNot Nothing Then
                    _cmbGoogleDriveRemote.Text = GoogleDriveRcloneService.NormalizeRemoteName(_cfg.GoogleDriveRcloneRemote)
                End If
                If _txtGoogleDriveLocalRoot IsNot Nothing Then
                    _txtGoogleDriveLocalRoot.Text = If(_cfg.GoogleDriveLocalSyncRoot, "")
                End If
                If _txtGoogleDriveRemoteRoot IsNot Nothing Then
                    _txtGoogleDriveRemoteRoot.Text = If(_cfg.GoogleDriveRemoteRoot, "")
                End If
                UpdateRcloneExeStatusLabel()
                UpdateGoogleDrivePanelEnabledState()
            Finally
                _isSyncingGoogleDriveControls = False
            End Try
        End Sub

        Private Sub OnGoogleDriveEnabledChanged(sender As Object, e As EventArgs)
            If _isSyncingGoogleDriveControls Then Return
            UpdateGoogleDrivePanelEnabledState()
            BuildTemplateTokenButtons()
        End Sub

        Private Sub UpdateGoogleDrivePanelEnabledState()
            If _grpGoogleDriveConfig Is Nothing Then Return
            Dim isOn As Boolean = IsCurrentUiGoogleDriveEnabled()
            _grpGoogleDriveConfig.Enabled = isOn
        End Sub

        Private Sub UpdateRcloneExeStatusLabel()
            If _lblRcloneExeStatus Is Nothing Then Return
            Dim rawPath As String = If(_txtRcloneExePath IsNot Nothing, _txtRcloneExePath.Text.Trim(), "")
            Dim resolved As String = GoogleDriveRcloneService.ResolveRcloneExePath(rawPath)
            If Not String.IsNullOrWhiteSpace(resolved) Then
                _lblRcloneExeStatus.Text = "検出済み: " & resolved
                _lblRcloneExeStatus.ForeColor = Color.FromArgb(4, 120, 87)
            Else
                _lblRcloneExeStatus.Text = "未検出: rclone.exe が見つかりません。「rclone ダウンロードページを開く」または winget install Rclone.Rclone で導入してください。"
                _lblRcloneExeStatus.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        Private Sub OnBrowseRcloneExeClick(sender As Object, e As EventArgs)
            Using dlg As New OpenFileDialog()
                dlg.Title = "rclone.exe を選択してください"
                dlg.Filter = "rclone 実行ファイル (rclone.exe)|rclone.exe|実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*"
                Dim cur As String = If(_txtRcloneExePath IsNot Nothing, _txtRcloneExePath.Text.Trim(), "")
                If Not String.IsNullOrWhiteSpace(cur) AndAlso File.Exists(cur) Then
                    dlg.InitialDirectory = Path.GetDirectoryName(cur)
                    dlg.FileName = Path.GetFileName(cur)
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso _txtRcloneExePath IsNot Nothing Then
                    _txtRcloneExePath.Text = dlg.FileName
                    UpdateRcloneExeStatusLabel()
                End If
            End Using
        End Sub

        Private Sub OnDetectRcloneExeClick(sender As Object, e As EventArgs)
            Dim detected As String = GoogleDriveRcloneService.ResolveRcloneExePath("")
            If Not String.IsNullOrWhiteSpace(detected) Then
                If _txtRcloneExePath IsNot Nothing Then _txtRcloneExePath.Text = detected
                UpdateRcloneExeStatusLabel()
                lblStatus.Text = "rclone.exe を自動検出しました: " & detected
            Else
                UpdateRcloneExeStatusLabel()
                MessageBox.Show(Me, "PATH や標準配置先から rclone.exe が見つかりませんでした。" & Environment.NewLine &
                                    "「rclone ダウンロードページを開く」から導入するか、参照ボタンで rclone.exe を選択してください。",
                                "rclone 未検出", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        Private Async Sub OnDetectGoogleDriveRemotesClick(sender As Object, e As EventArgs)
            If _btnDetectGoogleDriveRemotes Is Nothing Then Return
            _btnDetectGoogleDriveRemotes.Enabled = False
            If _lblGoogleDriveTestStatus IsNot Nothing Then
                _lblGoogleDriveTestStatus.Text = "rclone listremotes を実行してリモート一覧を取得しています..."
                _lblGoogleDriveTestStatus.ForeColor = Color.FromArgb(15, 118, 110)
            End If
            Try
                Dim exePath As String = If(_txtRcloneExePath IsNot Nothing, _txtRcloneExePath.Text.Trim(), "")
                Dim res As Tuple(Of Boolean, List(Of String), String) = Await GoogleDriveRcloneService.ListRemotesAsync(exePath, CancellationToken.None)
                If Not res.Item1 Then
                    If _lblGoogleDriveTestStatus IsNot Nothing Then
                        _lblGoogleDriveTestStatus.Text = res.Item3
                        _lblGoogleDriveTestStatus.ForeColor = Color.FromArgb(185, 28, 28)
                    End If
                    MessageBox.Show(Me, res.Item3, "リモート検出エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If

                Dim curText As String = GoogleDriveRcloneService.NormalizeRemoteName(If(_cmbGoogleDriveRemote IsNot Nothing, _cmbGoogleDriveRemote.Text, ""))
                If _cmbGoogleDriveRemote IsNot Nothing Then
                    _cmbGoogleDriveRemote.Items.Clear()
                    For Each rm In res.Item2
                        _cmbGoogleDriveRemote.Items.Add(rm)
                    Next
                    If res.Item2.Count > 0 Then
                        If Not String.IsNullOrWhiteSpace(curText) AndAlso res.Item2.Any(Function(r) String.Equals(r, curText, StringComparison.OrdinalIgnoreCase)) Then
                            _cmbGoogleDriveRemote.Text = curText
                        Else
                            _cmbGoogleDriveRemote.SelectedIndex = 0
                        End If
                    End If
                End If

                If res.Item2.Count > 0 Then
                    If _lblGoogleDriveTestStatus IsNot Nothing Then
                        _lblGoogleDriveTestStatus.Text = String.Format("リモートを {0} 件検出しました: {1}", res.Item2.Count, String.Join(", ", res.Item2))
                        _lblGoogleDriveTestStatus.ForeColor = Color.FromArgb(22, 163, 74)
                    End If
                Else
                    If _lblGoogleDriveTestStatus IsNot Nothing Then
                        _lblGoogleDriveTestStatus.Text = "rclone に登録済みリモートがありません。「rclone初期設定を開く」から Google Drive を追加してください。"
                        _lblGoogleDriveTestStatus.ForeColor = Color.FromArgb(180, 83, 9)
                    End If
                End If
            Finally
                If Not IsDisposed AndAlso _btnDetectGoogleDriveRemotes IsNot Nothing Then
                    _btnDetectGoogleDriveRemotes.Enabled = True
                End If
            End Try
        End Sub

        Private Sub OnLaunchRcloneConfigClick(sender As Object, e As EventArgs)
            Dim exePath As String = If(_txtRcloneExePath IsNot Nothing, _txtRcloneExePath.Text.Trim(), "")
            Dim errMsg As String = ""
            If Not GoogleDriveRcloneService.LaunchInteractiveRcloneConfig(exePath, errMsg) Then
                MessageBox.Show(Me, errMsg, "rclone 起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Else
                lblStatus.Text = "rclone config を開きました。設定完了後に「リモート自動検出」を押してください。"
            End If
        End Sub

        Private Sub OnBrowseGoogleDriveLocalRootClick(sender As Object, e As EventArgs)
            If _txtGoogleDriveLocalRoot Is Nothing Then Return
            BrowseFolderInto(_txtGoogleDriveLocalRoot)
        End Sub

        Private Async Sub OnTestGoogleDriveConnectionClick(sender As Object, e As EventArgs)
            If _btnTestGoogleDriveConnection Is Nothing Then Return
            _btnTestGoogleDriveConnection.Enabled = False
            If _lblGoogleDriveTestStatus IsNot Nothing Then
                _lblGoogleDriveTestStatus.Text = "Google ドライブへの接続・基準フォルダ存在確認を実行しています..."
                _lblGoogleDriveTestStatus.ForeColor = Color.FromArgb(15, 118, 110)
            End If
            Try
                Dim exePath As String = If(_txtRcloneExePath IsNot Nothing, _txtRcloneExePath.Text.Trim(), "")
                Dim remoteName As String = If(_cmbGoogleDriveRemote IsNot Nothing, _cmbGoogleDriveRemote.Text.Trim(), "")
                Dim remoteRoot As String = If(_txtGoogleDriveRemoteRoot IsNot Nothing, _txtGoogleDriveRemoteRoot.Text.Trim(), "")
                Dim res As Tuple(Of Boolean, String) = Await GoogleDriveRcloneService.TestConnectionAsync(exePath, remoteName, remoteRoot, CancellationToken.None)
                If _lblGoogleDriveTestStatus IsNot Nothing Then
                    _lblGoogleDriveTestStatus.Text = res.Item2
                    _lblGoogleDriveTestStatus.ForeColor = If(res.Item1, Color.FromArgb(22, 163, 74), Color.FromArgb(185, 28, 28))
                End If
                MessageBox.Show(Me, res.Item2, If(res.Item1, "Googleドライブ接続テスト成功", "Googleドライブ接続テスト失敗"),
                                MessageBoxButtons.OK, If(res.Item1, MessageBoxIcon.Information, MessageBoxIcon.Warning))
            Finally
                If Not IsDisposed AndAlso _btnTestGoogleDriveConnection IsNot Nothing Then
                    _btnTestGoogleDriveConnection.Enabled = True
                End If
            End Try
        End Sub

        Private Sub OnOpenRcloneDownloadClick(sender As Object, e As EventArgs)
            Try
                Process.Start(New ProcessStartInfo() With {.FileName = GoogleDriveRcloneService.RcloneDownloadUrl, .UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ブラウザを起動できませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnOpenGoogleDriveHelpClick(sender As Object, e As EventArgs)
            HelpCenterForm.ShowTopic(HelpContentService.TopicGoogleDrive, True, Me)
        End Sub

        ''' <summary>
        ''' 撮影データ分析・EXIF集計（ExifTool）タブを構築する（通常モード・配布モード共通で利用可能）。
        ''' </summary>
        Private Sub InitializePhotoStatsSettingsTab()
            If tabMain Is Nothing OrElse _tabPhotoStats IsNot Nothing Then Return

            _tabPhotoStats = New TabPage("撮影データ分析") With {
                .Name = "tabPhotoStats",
                .BackColor = Color.White,
                .Padding = New Padding(10),
                .AutoScroll = True
            }

            Dim grpToggle As New GroupBox() With {
                .Text = "撮影データ分析・EXIF集計機能（ExifTool 連携）",
                .Location = New Point(12, 10),
                .Size = New Size(868, 96)
            }
            _chkPhotoStatsEnabled = New CheckBox() With {
                .Name = "chkPhotoStatsEnabled",
                .Text = "撮影データ分析（EXIF・Canon固有タグのSQLite登録＆集計）を有効にする（通常/配布両モード対応 / 既定 OFF）",
                .Location = New Point(14, 24),
                .AutoSize = True,
                .Font = New Font("Yu Gothic UI", 9.5!, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 64, 175)
            }
            AddHandler _chkPhotoStatsEnabled.CheckedChanged, AddressOf OnPhotoStatsEnabledChanged

            Dim lblToggleHint As New Label() With {
                .Text = "※OFF の間はメイン画面・日別画面の分析ボタンを非表示にし、自動登録も停止します（入力済みパスや蓄積済み SQLite データは消去されません）。" & Environment.NewLine &
                        "※F値・SS・ISO・露出補正・測光・撮影モード(Fv含む)・ドライブ・WB補正・ピクチャースタイル・ストロボ調光補正を含む全タグを DB へ保存します。",
                .Location = New Point(18, 50),
                .Size = New Size(836, 38),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            grpToggle.Controls.Add(_chkPhotoStatsEnabled)
            grpToggle.Controls.Add(lblToggleHint)

            _grpPhotoStatsConfig = New GroupBox() With {
                .Text = "ExifTool 実行ファイル・自動登録オプション",
                .Location = New Point(12, 116),
                .Size = New Size(868, 300)
            }

            ' Row 1: exiftool.exe パス
            Dim lblExe As New Label() With {.Text = "exiftool.exe パス", .Location = New Point(14, 30), .Size = New Size(156, 20)}
            _txtExifToolExePath = New TextBox() With {.Name = "txtExifToolExePath", .Location = New Point(176, 27), .Size = New Size(486, 23)}
            AddHandler _txtExifToolExePath.TextChanged, Sub(s, ev) UpdateExifToolExeStatusLabel()
            _btnBrowseExifToolExe = New Button() With {.Name = "btnBrowseExifToolExe", .Text = "参照...", .Location = New Point(668, 26), .Size = New Size(80, 26)}
            AddHandler _btnBrowseExifToolExe.Click, AddressOf OnBrowseExifToolExeClick
            _btnDetectExifToolExe = New Button() With {.Name = "btnDetectExifToolExe", .Text = "自動検出", .Location = New Point(754, 26), .Size = New Size(96, 26)}
            AddHandler _btnDetectExifToolExe.Click, AddressOf OnDetectExifToolExeClick
            _lblExifToolExeStatus = New Label() With {
                .Location = New Point(176, 54),
                .Size = New Size(674, 32),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "空欄時は PATH・アプリ配下 tools\exiftool\ 等から exiftool.exe を自動検出します。"
            }

            ' Row 2-4: 自動登録・RAW読取オプション
            _chkPhotoStatsAutoImport = New CheckBox() With {
                .Name = "chkPhotoStatsAutoImport",
                .Text = "取込仕分け（ImportSort）確定時に、移動完了した写真をバックグラウンドで自動登録する",
                .Location = New Point(176, 98),
                .AutoSize = True
            }
            _chkPhotoStatsAutoDevelop = New CheckBox() With {
                .Name = "chkPhotoStatsAutoDevelop",
                .Text = "現像後の自動仕分け（Step 5）完了時に、書き出し画像をバックグラウンドで自動登録する",
                .Location = New Point(176, 126),
                .AutoSize = True
            }
            _chkPhotoStatsIncludeRaw = New CheckBox() With {
                .Name = "chkPhotoStatsIncludeRaw",
                .Text = "RAW ファイル（.CR3 / .CR2 等）もスキャン・自動登録の対象に含める（推奨：Canon固有タグが最も完全）",
                .Location = New Point(176, 154),
                .AutoSize = True
            }

            ' Row 5: 動作テスト・ダウンロード・ヘルプ
            _btnTestExifTool = New Button() With {
                .Name = "btnTestExifTool",
                .Text = "ExifTool 動作テスト（バージョン確認）",
                .Location = New Point(176, 194),
                .Size = New Size(242, 30),
                .BackColor = Color.FromArgb(30, 64, 175),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnTestExifTool.Click, AddressOf OnTestExifToolClick

            _btnOpenExifToolDownload = New Button() With {
                .Name = "btnOpenExifToolDownload",
                .Text = "ExifTool 公式サイトを開く",
                .Location = New Point(428, 194),
                .Size = New Size(194, 30),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnOpenExifToolDownload.Click, AddressOf OnOpenExifToolDownloadClick

            _btnOpenPhotoStatsHelp = New Button() With {
                .Name = "btnOpenPhotoStatsHelp",
                .Text = "導入手順ヘルプを見る",
                .Location = New Point(632, 194),
                .Size = New Size(180, 30),
                .BackColor = Color.FromArgb(238, 242, 255),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnOpenPhotoStatsHelp.Click, AddressOf OnOpenPhotoStatsHelpClick

            _lblExifToolTestStatus = New Label() With {
                .Location = New Point(176, 234),
                .Size = New Size(674, 54),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "※Windows版 ZIP に含まれる exiftool(-k).exe は、ファイル名を exiftool.exe へリネームしてご利用ください（exiftool_files フォルダも同じ階層に配置）。"
            }

            _grpPhotoStatsConfig.Controls.AddRange(New Control() {
                lblExe, _txtExifToolExePath, _btnBrowseExifToolExe, _btnDetectExifToolExe, _lblExifToolExeStatus,
                _chkPhotoStatsAutoImport, _chkPhotoStatsAutoDevelop, _chkPhotoStatsIncludeRaw,
                _btnTestExifTool, _btnOpenExifToolDownload, _btnOpenPhotoStatsHelp, _lblExifToolTestStatus
            })

            _tabPhotoStats.Controls.Add(grpToggle)
            _tabPhotoStats.Controls.Add(_grpPhotoStatsConfig)
            tabMain.Controls.Add(_tabPhotoStats)
        End Sub

        Private Sub LoadPhotoStatsSettingsToUi()
            _isSyncingPhotoStatsControls = True
            Try
                If _chkPhotoStatsEnabled IsNot Nothing Then
                    _chkPhotoStatsEnabled.Checked = _cfg.EnablePhotoStats
                End If
                If _txtExifToolExePath IsNot Nothing Then
                    _txtExifToolExePath.Text = If(_cfg.ExifToolExePath, "")
                End If
                If _chkPhotoStatsAutoImport IsNot Nothing Then
                    _chkPhotoStatsAutoImport.Checked = _cfg.PhotoStatsAutoScanOnImport
                End If
                If _chkPhotoStatsAutoDevelop IsNot Nothing Then
                    _chkPhotoStatsAutoDevelop.Checked = _cfg.PhotoStatsAutoScanOnDevelop
                End If
                If _chkPhotoStatsIncludeRaw IsNot Nothing Then
                    _chkPhotoStatsIncludeRaw.Checked = _cfg.PhotoStatsIncludeRaw
                End If
                UpdateExifToolExeStatusLabel()
                UpdatePhotoStatsPanelEnabledState()
            Finally
                _isSyncingPhotoStatsControls = False
            End Try
        End Sub

        Private Sub OnPhotoStatsEnabledChanged(sender As Object, e As EventArgs)
            If _isSyncingPhotoStatsControls Then Return
            UpdatePhotoStatsPanelEnabledState()
        End Sub

        Private Sub UpdatePhotoStatsPanelEnabledState()
            If _grpPhotoStatsConfig Is Nothing Then Return
            Dim isOn As Boolean = If(_chkPhotoStatsEnabled IsNot Nothing, _chkPhotoStatsEnabled.Checked, _cfg.IsPhotoStatsEnabled)
            _grpPhotoStatsConfig.Enabled = isOn
        End Sub

        Private Sub UpdateExifToolExeStatusLabel()
            If _lblExifToolExeStatus Is Nothing Then Return
            Dim rawPath As String = If(_txtExifToolExePath IsNot Nothing, _txtExifToolExePath.Text.Trim(), "")
            Dim resolved As String = PhotoExifToolService.ResolveExifToolExePath(rawPath)
            If Not String.IsNullOrWhiteSpace(resolved) Then
                If PhotoExifToolService.IsPauseKVariantPath(resolved) Then
                    _lblExifToolExeStatus.Text = "注意: exiftool(-k).exe が検出されました。exiftool.exe へリネームしてご使用ください (" & resolved & ")"
                    _lblExifToolExeStatus.ForeColor = Color.FromArgb(180, 83, 9)
                Else
                    _lblExifToolExeStatus.Text = "検出済み: " & resolved
                    _lblExifToolExeStatus.ForeColor = Color.FromArgb(4, 120, 87)
                End If
            Else
                _lblExifToolExeStatus.Text = "未検出: exiftool.exe が見つかりません。「ExifTool 公式サイトを開く」から Windows 版を導入するか、参照で指定してください。"
                _lblExifToolExeStatus.ForeColor = Color.FromArgb(180, 83, 9)
            End If
        End Sub

        Private Sub OnBrowseExifToolExeClick(sender As Object, e As EventArgs)
            Using dlg As New OpenFileDialog()
                dlg.Title = "exiftool.exe を選択してください"
                dlg.Filter = "ExifTool 実行ファイル (exiftool*.exe)|exiftool*.exe|実行ファイル (*.exe)|*.exe|すべてのファイル (*.*)|*.*"
                Dim cur As String = If(_txtExifToolExePath IsNot Nothing, _txtExifToolExePath.Text.Trim(), "")
                If Not String.IsNullOrWhiteSpace(cur) AndAlso File.Exists(cur) Then
                    dlg.InitialDirectory = Path.GetDirectoryName(cur)
                    dlg.FileName = Path.GetFileName(cur)
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso _txtExifToolExePath IsNot Nothing Then
                    _txtExifToolExePath.Text = dlg.FileName
                    UpdateExifToolExeStatusLabel()
                End If
            End Using
        End Sub

        Private Sub OnDetectExifToolExeClick(sender As Object, e As EventArgs)
            Dim detected As String = PhotoExifToolService.ResolveExifToolExePath("")
            If Not String.IsNullOrWhiteSpace(detected) Then
                If _txtExifToolExePath IsNot Nothing Then _txtExifToolExePath.Text = detected
                UpdateExifToolExeStatusLabel()
                lblStatus.Text = "exiftool.exe を自動検出しました: " & detected
            Else
                UpdateExifToolExeStatusLabel()
                MessageBox.Show(Me, "PATH や標準配置先から exiftool.exe が見つかりませんでした。" & Environment.NewLine &
                                    "「ExifTool 公式サイトを開く」からダウンロード・展開し、exiftool.exe を選択してください。",
                                "ExifTool 未検出", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        Private Async Sub OnTestExifToolClick(sender As Object, e As EventArgs)
            If _btnTestExifTool Is Nothing Then Return
            _btnTestExifTool.Enabled = False
            If _lblExifToolTestStatus IsNot Nothing Then
                _lblExifToolTestStatus.Text = "ExifTool の起動・バージョン確認を実行しています..."
                _lblExifToolTestStatus.ForeColor = Color.FromArgb(30, 64, 175)
            End If
            Try
                Dim exePath As String = If(_txtExifToolExePath IsNot Nothing, _txtExifToolExePath.Text.Trim(), "")
                Dim res As ExifToolTestResult = Await PhotoExifToolService.TestExifToolAsync(exePath, CancellationToken.None)
                If _lblExifToolTestStatus IsNot Nothing Then
                    _lblExifToolTestStatus.Text = res.Message
                    _lblExifToolTestStatus.ForeColor = If(res.Success, Color.FromArgb(22, 163, 74), Color.FromArgb(185, 28, 28))
                End If
                MessageBox.Show(Me, res.Message, If(res.Success, "ExifTool 動作テスト成功", "ExifTool 動作テスト失敗"),
                                MessageBoxButtons.OK, If(res.Success, MessageBoxIcon.Information, MessageBoxIcon.Warning))
            Finally
                If Not IsDisposed AndAlso _btnTestExifTool IsNot Nothing Then
                    _btnTestExifTool.Enabled = True
                End If
            End Try
        End Sub

        Private Sub OnOpenExifToolDownloadClick(sender As Object, e As EventArgs)
            Try
                Process.Start(New ProcessStartInfo() With {.FileName = PhotoExifToolService.ExifToolDownloadUrl, .UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ブラウザを起動できませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnOpenPhotoStatsHelpClick(sender As Object, e As EventArgs)
            HelpCenterForm.ShowTopic(HelpContentService.TopicPhotoStats, True, Me)
        End Sub

        ''' <summary>
        ''' 現在選択中の UI 設定が配布モードかどうかを判定する。
        ''' </summary>
        Private Function IsCurrentUiThirdPartyMode() As Boolean
            If _cfg.IsEditionLockedThirdParty Then Return True
            If _chkThirdPartyMode IsNot Nothing Then Return _chkThirdPartyMode.Checked
            Return _cfg.EffectiveThirdPartyMode
        End Function

        ''' <summary>
        ''' 機能ON/OFF・モード・設定・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadFeatureAndModeSettingsToUi()
            _isSyncingFeatureControls = True
            Try
                If _txtPhotographerName IsNot Nothing Then
                    _txtPhotographerName.Text = If(_cfg.PhotographerName, "")
                End If
                If _chkEnableUiToolTips IsNot Nothing Then _chkEnableUiToolTips.Checked = _cfg.EnableUiToolTips
                ' 配布モード用の保存済み機能ON/OFF値を読み込む（通常モード時もチェックボックス内に保全）
                If _chkEnableRaw IsNot Nothing Then _chkEnableRaw.Checked = _cfg.SavedEnableRawWorkflow
                If _chkEnableDevelop IsNot Nothing Then _chkEnableDevelop.Checked = _cfg.SavedEnableDevelopWorkflow
                If _chkEnableArchive IsNot Nothing Then _chkEnableArchive.Checked = _cfg.SavedEnableArchiveWorkflow

                If _chkThirdPartyMode IsNot Nothing Then
                    If _cfg.IsEditionLockedThirdParty Then
                        _chkThirdPartyMode.Visible = False
                        _chkThirdPartyMode.Checked = True
                    Else
                        _chkThirdPartyMode.Visible = True
                        _chkThirdPartyMode.Checked = _cfg.ThirdPartyMode
                    End If
                End If
                SyncFeaturePresetSelection()
            Finally
                _isSyncingFeatureControls = False
            End Try
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・プリセット・選択状態について関連データや画面状態を同期する。
        ''' </summary>
        Private Sub SyncFeaturePresetSelection()
            If _cmbFeaturePreset Is Nothing OrElse _chkEnableRaw Is Nothing Then Return
            Dim r As Boolean = _chkEnableRaw.Checked
            Dim d As Boolean = _chkEnableDevelop.Checked
            Dim a As Boolean = _chkEnableArchive.Checked

            If r AndAlso d AndAlso a Then
                _cmbFeaturePreset.SelectedIndex = 0
            ElseIf r AndAlso d AndAlso Not a Then
                _cmbFeaturePreset.SelectedIndex = 1
            ElseIf Not r AndAlso Not d AndAlso Not a Then
                _cmbFeaturePreset.SelectedIndex = 2
            Else
                _cmbFeaturePreset.SelectedIndex = 3
            End If
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・プリセット・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnFeaturePresetChanged(sender As Object, e As EventArgs)
            If _isSyncingFeatureControls OrElse _cmbFeaturePreset Is Nothing Then Return
            _isSyncingFeatureControls = True
            Try
                Select Case _cmbFeaturePreset.SelectedIndex
                    Case 0
                        _chkEnableRaw.Checked = True
                        _chkEnableDevelop.Checked = True
                        _chkEnableArchive.Checked = True
                    Case 1
                        _chkEnableRaw.Checked = True
                        _chkEnableDevelop.Checked = True
                        _chkEnableArchive.Checked = False
                    Case 2
                        _chkEnableRaw.Checked = False
                        _chkEnableDevelop.Checked = False
                        _chkEnableArchive.Checked = False
                End Select
            Finally
                _isSyncingFeatureControls = False
            End Try
            ApplyFeatureAndModeUiInSettings()
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・Toggle・チェック状態・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnFeatureToggleCheckChanged(sender As Object, e As EventArgs)
            If _isSyncingFeatureControls Then Return
            _isSyncingFeatureControls = True
            Try
                SyncFeaturePresetSelection()
            Finally
                _isSyncingFeatureControls = False
            End Try
            ApplyFeatureAndModeUiInSettings()
        End Sub

        ''' <summary>
        ''' Open・機能ON/OFF・ウィザード・Clickについてイベント発生時の後続処理を実行する（FeatureSetupWizardDialog を開く）。
        ''' </summary>
        Private Sub OnOpenFeatureWizardClick(sender As Object, e As EventArgs)
            Using dlg As New FeatureSetupWizardDialog(_cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    LoadConfigToUi()
                    lblStatus.Text = "機能選択ウィザードの設定を反映しました。"
                End If
            End Using
        End Sub

        ''' <summary>
        ''' コントロールの有効/無効および配布モード時の表示/非表示を一括設定する。
        ''' </summary>
        Private Sub SetControlEnabledWithTip(ctrl As Control, isEnabled As Boolean, disabledTip As String, Optional hideWhenDisabled As Boolean = False)
            If ctrl Is Nothing Then Return
            ctrl.Enabled = isEnabled
            ctrl.Visible = (Not hideWhenDisabled) OrElse isEnabled
        End Sub

        ''' <summary>
        ''' タブページの表示/非表示を安全に切り替える（非表示時もコントロールと入力値を破棄せず保持）。
        ''' </summary>
        Private Sub SetSettingsTabVisible(page As TabPage, isVisible As Boolean, insertBeforePage As TabPage)
            If tabMain Is Nothing OrElse page Is Nothing Then Return
            Dim exists As Boolean = tabMain.TabPages.Contains(page)
            If isVisible AndAlso Not exists Then
                Dim idx As Integer = If(insertBeforePage IsNot Nothing, tabMain.TabPages.IndexOf(insertBeforePage), -1)
                If idx >= 0 Then
                    tabMain.TabPages.Insert(idx, page)
                Else
                    tabMain.TabPages.Add(page)
                End If
            ElseIf Not isVisible AndAlso exists Then
                If Object.ReferenceEquals(tabMain.SelectedTab, page) Then
                    If tabPaths IsNot Nothing AndAlso tabMain.TabPages.Contains(tabPaths) Then
                        tabMain.SelectedTab = tabPaths
                    ElseIf tabMain.TabPages.Count > 1 Then
                        tabMain.SelectedIndex = 0
                    End If
                End If
                tabMain.TabPages.Remove(page)
            End If
        End Sub

        ''' <summary>
        ''' フォルダ・台帳パスタブの行表示と縦位置を現在の機能ON/OFF・配布モードに応じて整列する。
        ''' </summary>
        Private Sub ReflowPathsTabLayout(hideUnavailable As Boolean, effWorking As Boolean, effRaw As Boolean, effDev As Boolean, effArch As Boolean, effLuminar As Boolean)
            Dim showWorkImp As Boolean = (Not hideUnavailable) OrElse effWorking
            Dim showRaw As Boolean = (Not hideUnavailable) OrElse effRaw
            Dim showWorkRaw As Boolean = ((Not hideUnavailable) OrElse effWorking) AndAlso showRaw
            Dim showDev As Boolean = (Not hideUnavailable) OrElse effDev
            Dim showRawArch As Boolean = (Not hideUnavailable) OrElse (effRaw AndAlso effArch)
            Dim showDevArch As Boolean = (Not hideUnavailable) OrElse (effDev AndAlso effArch)
            Dim showImpArch As Boolean = (Not hideUnavailable) OrElse effArch
            Dim showLum As Boolean = (Not hideUnavailable) OrElse effLuminar

            If lblImportRoot1 IsNot Nothing Then
                lblImportRoot1.Text = If(hideUnavailable, "取込写真フォルダ:", "取込ルート1 (完了後):")
            End If
            If lblRawSaveRoot IsNot Nothing Then
                lblRawSaveRoot.Text = If(hideUnavailable, "RAW保存フォルダ:", "RAW保存ルート1 (完了後):")
                lblRawSaveRoot.Visible = showRaw
            End If
            If lblImportRoot2 IsNot Nothing Then lblImportRoot2.Visible = showWorkImp
            If lblRawSaveRoot2 IsNot Nothing Then lblRawSaveRoot2.Visible = showWorkRaw
            If lblDevelopedRoot IsNot Nothing Then lblDevelopedRoot.Visible = showDev
            If lblRawArchiveRoot IsNot Nothing Then lblRawArchiveRoot.Visible = showRawArch
            If lblDevArchiveRoot IsNot Nothing Then lblDevArchiveRoot.Visible = showDevArch
            If lblImportArchiveRoot IsNot Nothing Then lblImportArchiveRoot.Visible = showImpArch
            If lblDevelopOutputFolder IsNot Nothing Then lblDevelopOutputFolder.Visible = showDev
            If lblDevelopOutputHint IsNot Nothing Then lblDevelopOutputHint.Visible = showDev
            If lblLuminarNeoExe IsNot Nothing Then lblLuminarNeoExe.Visible = showLum
            If lblLuminarNeoHint IsNot Nothing Then lblLuminarNeoHint.Visible = showLum

            Dim curY As Integer = 17
            Dim positionRow As Action(Of Label, TextBox, Button, Label, Boolean, Integer) =
                Sub(lbl As Label, txt As TextBox, btn As Button, hint As Label, isVisible As Boolean, extraGap As Integer)
                    If Not isVisible Then Return
                    If lbl IsNot Nothing Then lbl.Top = curY + 3
                    If txt IsNot Nothing Then txt.Top = curY
                    If btn IsNot Nothing Then btn.Top = curY - 1
                    If hint IsNot Nothing Then
                        hint.Top = curY + 27
                        curY += 54 + extraGap
                    Else
                        curY += 34 + extraGap
                    End If
                End Sub

            positionRow(lblImportRoot1, txtImportRoot1, btnBrowseImport1, Nothing, True, 0)
            positionRow(lblImportRoot2, txtImportRoot2, btnBrowseImport2, Nothing, showWorkImp, 0)
            positionRow(lblRawSaveRoot, txtRawSaveRoot, btnBrowseRaw1, Nothing, showRaw, 0)
            positionRow(lblRawSaveRoot2, txtRawSaveRoot2, btnBrowseRaw2, Nothing, showWorkRaw, 0)
            positionRow(lblDevelopedRoot, txtDevelopedRoot, btnBrowseDev, Nothing, showDev, 0)
            If showRawArch OrElse showDevArch OrElse showImpArch Then curY += 8
            positionRow(lblRawArchiveRoot, txtRawArchiveRoot, btnBrowseRawArch, Nothing, showRawArch, 0)
            positionRow(lblDevArchiveRoot, txtDevArchiveRoot, btnBrowseDevArch, Nothing, showDevArch, 0)
            positionRow(lblImportArchiveRoot, txtImportArchiveRoot, btnBrowseImportArch, Nothing, showImpArch, 0)
            curY += 8
            positionRow(lblDataDir, txtDataDir, btnBrowseDataDir, Nothing, True, 0)
            positionRow(lblExcelPath, txtExcelPath, btnBrowseExcel, Nothing, True, 4)
            positionRow(lblDevelopOutputFolder, txtDevelopOutputFolder, btnBrowseDevelopOutput, lblDevelopOutputHint, showDev, 0)
            positionRow(lblLuminarNeoExe, txtLuminarNeoExe, btnBrowseLuminarNeo, lblLuminarNeoHint, showLum, 0)

            If _lblXBrowserType IsNot Nothing Then _lblXBrowserType.Top = curY + 3
            If _cmbXBrowserType IsNot Nothing Then _cmbXBrowserType.Top = curY
            If _btnTestXBrowserLogin IsNot Nothing Then _btnTestXBrowserLogin.Top = curY - 1
            If _lblXBrowserDetected IsNot Nothing Then _lblXBrowserDetected.Top = curY + 3
            curY += 30
            If _lblXBrowserExe IsNot Nothing Then _lblXBrowserExe.Top = curY + 3
            If _txtXBrowserExe IsNot Nothing Then _txtXBrowserExe.Top = curY
            If _btnBrowseXBrowser IsNot Nothing Then _btnBrowseXBrowser.Top = curY - 1
            If _lblXBrowserHint IsNot Nothing Then _lblXBrowserHint.Top = curY + 27
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・モード・UI・設定について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyFeatureAndModeUiInSettings()
            Dim effThirdParty As Boolean = IsCurrentUiThirdPartyMode()
            ' 通常モードは設定値に関係なく常にフル機能、配布モード時のみチェックボックスを実効化
            Dim effRaw As Boolean = If(effThirdParty, If(_chkEnableRaw IsNot Nothing, _chkEnableRaw.Checked, _cfg.SavedEnableRawWorkflow), True)
            Dim effDev As Boolean = If(effThirdParty, If(_chkEnableDevelop IsNot Nothing, _chkEnableDevelop.Checked, _cfg.SavedEnableDevelopWorkflow), True)
            Dim effArch As Boolean = If(effThirdParty, If(_chkEnableArchive IsNot Nothing, _chkEnableArchive.Checked, _cfg.SavedEnableArchiveWorkflow), True)
            Dim effWorking As Boolean = Not effThirdParty
            Dim effMega As Boolean = Not effThirdParty
            Dim effLuminar As Boolean = effDev AndAlso Not effThirdParty
            Dim effDiscord As Boolean = Not effThirdParty
            Dim effGeminiAi As Boolean = Not effThirdParty

            ' 通常モード時は「利用する機能の ON / OFF」グループを非表示にし、「配布モード設定」を上詰め配置
            If _grpFeatureToggles IsNot Nothing Then
                _grpFeatureToggles.Visible = effThirdParty
            End If
            If _grpThirdParty IsNot Nothing Then
                _grpThirdParty.Top = If(effThirdParty, 346, 104)
            End If
            If _tabFeatures IsNot Nothing Then
                _tabFeatures.Text = If(effThirdParty, "機能ON/OFF・モード", "プロフィール・モード")
            End If

            ' 配布モード時は AIキャラ名検索設定タブ・Discord/完了監視タブ自体を非表示（通常モードで再挿入）
            SetSettingsTabVisible(tabAiSettings, effGeminiAi, tabDatabase)
            SetSettingsTabVisible(_tabDiscord, effDiscord, _tabFeatures)

            ' 通常版でテスト用に配布モードONの時だけタイトルに [配布モード] を付与
            Dim titleText As String = "PhotoTools 設定エディタ"
            If (Not _cfg.IsEditionLockedThirdParty) AndAlso effThirdParty Then
                titleText &= " [配布モード]"
            End If
            Me.Text = titleText

            ' 1) MEGA関連は配布モードで非表示（データは非破壊で保全）
            If grpMega IsNot Nothing Then grpMega.Visible = effMega
            If grpMegaPresets IsNot Nothing Then grpMegaPresets.Visible = effMega
            If tabPeriodMega IsNot Nothing Then
                If effMega Then
                    tabPeriodMega.Text = "期設定・拡張子・MEGA"
                ElseIf effArch Then
                    tabPeriodMega.Text = "期設定・拡張子"
                Else
                    tabPeriodMega.Text = "拡張子"
                End If
            End If
            If tabTemplates IsNot Nothing Then
                tabTemplates.Text = If(effMega, "送付メッセージ定型文・MEGAコメント", "送付メッセージ定型文")
            End If
            BuildTemplateTokenButtons()

            ' 2) 機能OFF・作業用ルート2・Luminar無効のコントロール制御（配布モードは非表示）
            Const rawOffTip As String = "RAWデータ管理が OFF のため無効です（「機能ON/OFF・モード」タブで変更できます）。"
            Const devOffTip As String = "現像ワークフローが OFF のため無効です（「機能ON/OFF・モード」タブで変更できます）。"
            Const archOffTip As String = "アーカイブ機能が OFF のため無効です（「機能ON/OFF・モード」タブで変更できます）。"
            Const workOffTip As String = "配布モードでは単一の管理中フォルダに統合されるため使用しません。"
            Dim lumOffTip As String = If(effThirdParty,
                                         "配布モードでは Luminar 連携は無効です。",
                                         devOffTip)

            SetControlEnabledWithTip(txtImportRoot2, effWorking, workOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseImport2, effWorking, workOffTip, hideWhenDisabled:=effThirdParty)

            SetControlEnabledWithTip(txtRawSaveRoot, effRaw, rawOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseRaw1, effRaw, rawOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtRawSaveRoot2, effWorking AndAlso effRaw, If(Not effWorking, workOffTip, rawOffTip), hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseRaw2, effWorking AndAlso effRaw, If(Not effWorking, workOffTip, rawOffTip), hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtRawExt, effRaw, rawOffTip, hideWhenDisabled:=effThirdParty)

            SetControlEnabledWithTip(txtDevelopedRoot, effDev, devOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseDev, effDev, devOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtDevelopOutputFolder, effDev, devOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseDevelopOutput, effDev, devOffTip, hideWhenDisabled:=effThirdParty)

            SetControlEnabledWithTip(txtImportArchiveRoot, effArch, archOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseImportArch, effArch, archOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtQ1, effArch, archOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtQ2, effArch, archOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtQ3, effArch, archOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(txtQ4, effArch, archOffTip, hideWhenDisabled:=effThirdParty)

            Dim rawArchOn As Boolean = effRaw AndAlso effArch
            Dim rawArchTip As String = If(Not effRaw, rawOffTip, archOffTip)
            SetControlEnabledWithTip(txtRawArchiveRoot, rawArchOn, rawArchTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseRawArch, rawArchOn, rawArchTip, hideWhenDisabled:=effThirdParty)

            Dim devArchOn As Boolean = effDev AndAlso effArch
            Dim devArchTip As String = If(Not effDev, devOffTip, archOffTip)
            SetControlEnabledWithTip(txtDevArchiveRoot, devArchOn, devArchTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseDevArch, devArchOn, devArchTip, hideWhenDisabled:=effThirdParty)

            SetControlEnabledWithTip(txtLuminarNeoExe, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(btnBrowseLuminarNeo, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(_numExportSoundSettle, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(_numExportIdleFallback, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(_numExportPowerCountdown, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)
            SetControlEnabledWithTip(_chkExportAbortOnUnsorted, effLuminar, lumOffTip, hideWhenDisabled:=effThirdParty)

            ' パスタブ・期設定タブ・Discordタブのグループ／行の表示と位置を詰める
            ReflowPathsTabLayout(effThirdParty, effWorking, effRaw, effDev, effArch, effLuminar)

            If grpPeriods IsNot Nothing Then
                grpPeriods.Visible = (Not effThirdParty) OrElse effArch
            End If
            If lblRawExt IsNot Nothing Then
                lblRawExt.Visible = (Not effThirdParty) OrElse effRaw
            End If
            If grpExtensions IsNot Nothing Then
                grpExtensions.Top = If(grpPeriods IsNot Nothing AndAlso grpPeriods.Visible, 118, 16)
                If lblRawExt IsNot Nothing AndAlso lblRawExt.Visible Then
                    If lblImgExt IsNot Nothing Then lblImgExt.Top = 66
                    If txtImgExt IsNot Nothing Then txtImgExt.Top = 63
                    grpExtensions.Height = 108
                Else
                    If lblImgExt IsNot Nothing Then lblImgExt.Top = 32
                    If txtImgExt IsNot Nothing Then txtImgExt.Top = 29
                    grpExtensions.Height = 74
                End If
            End If
            If _grpExportWatch IsNot Nothing Then
                _grpExportWatch.Visible = (Not effThirdParty) OrElse effLuminar
            End If
            If _grpDiscord IsNot Nothing Then
                _grpDiscord.Top = If(_grpExportWatch IsNot Nothing AndAlso _grpExportWatch.Visible, 152, 10)
            End If
            If _tabDiscord IsNot Nothing Then
                _tabDiscord.Text = If(_grpExportWatch IsNot Nothing AndAlso _grpExportWatch.Visible, "Discord・完了監視", "Discord連携")
            End If

            ' 3) 影響サマリー・モード説明ラベルを更新
            If _lblFeatureSummary IsNot Nothing Then
                Dim lines As New List(Of String)()
                lines.Add(String.Format("現在の構成: RAW={0} / 現像={1} / アーカイブ={2}",
                                        If(effRaw, "ON", "OFF"), If(effDev, "ON", "OFF"), If(effArch, "ON", "OFF")))
                If effDev Then
                    lines.Add("・管理・送付・サムネイル確認の対象: 現像後フォルダ（未振分時は取込フォルダを参照）")
                Else
                    lines.Add("・管理・送付・サムネイル確認の対象: 取込フォルダをそのまま直接対象にします（現像・振分ステップは無効）")
                End If
                lines.Add("※OFF にした設定値（フォルダパスや拡張子など）は削除されず保持されます。再ON すると元の設定のまま復帰します。")
                _lblFeatureSummary.Text = String.Join(Environment.NewLine, lines)
            End If

            If _lblThirdPartyStatus IsNot Nothing Then
                If _cfg.IsEditionLockedThirdParty Then
                    _lblThirdPartyStatus.Text =
                        "現在のエディション: 配布版（配布モード固定）" & Environment.NewLine &
                        "・MEGA・Luminar・Discord・AIキャラ検索・作業用2段階および OFF 機能の項目は非表示になります。" & Environment.NewLine &
                        "・通常版とは別の設定保存領域（PhotoTools_Public）を使用します。"
                    _lblThirdPartyStatus.ForeColor = Color.FromArgb(30, 64, 175)
                ElseIf effThirdParty Then
                    _lblThirdPartyStatus.Text =
                        "状態: 配布モード・テスト中（保存後に全画面へ反映されます）" & Environment.NewLine &
                        "・上の機能ON/OFF設定を有効化し、MEGA・Luminar・Discord・AI・作業用2段階を非表示にして配布版の挙動を確認できます。" & Environment.NewLine &
                        "・既存のフォルダパス・MEGA・Discord・Gemini APIキー・Luminarパスは一切消去されません。"
                    _lblThirdPartyStatus.ForeColor = Color.FromArgb(180, 83, 9)
                Else
                    _lblThirdPartyStatus.Text =
                        "状態: 通常モード（常にフル機能：RAW・現像・アーカイブ・3段階管理・全連携ON）" & Environment.NewLine &
                        "・上のチェックを ON にすると配布モードテストへ切り替わり、機能ON/OFF設定が表示・有効化されます。" & Environment.NewLine &
                        "・チェックを OFF に戻して保存すれば、既存データを壊さず即座に通常モードへ復帰します。"
                    _lblThirdPartyStatus.ForeColor = Color.FromArgb(71, 85, 105)
                End If
            End If
        End Sub

        ''' <summary>
        ''' フォームを閉じた後のリソース解放・イベント解除・後処理を行う。
        ''' </summary>
        Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
            MyBase.OnFormClosed(e)
        End Sub

#End Region
    End Class

End Namespace
