Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Public Class SettingsForm
        Inherits System.Windows.Forms.Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Try
                If disposing AndAlso components IsNot Nothing Then
                    components.Dispose()
                End If
            Finally
                MyBase.Dispose(disposing)
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.tabMain = New System.Windows.Forms.TabControl()
            Me.tabPaths = New System.Windows.Forms.TabPage()
            Me.lblImportRoot1 = New System.Windows.Forms.Label()
            Me.txtImportRoot1 = New System.Windows.Forms.TextBox()
            Me.btnBrowseImport1 = New System.Windows.Forms.Button()
            Me.lblImportRoot2 = New System.Windows.Forms.Label()
            Me.txtImportRoot2 = New System.Windows.Forms.TextBox()
            Me.btnBrowseImport2 = New System.Windows.Forms.Button()
            Me.lblRawSaveRoot = New System.Windows.Forms.Label()
            Me.txtRawSaveRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseRaw1 = New System.Windows.Forms.Button()
            Me.lblRawSaveRoot2 = New System.Windows.Forms.Label()
            Me.txtRawSaveRoot2 = New System.Windows.Forms.TextBox()
            Me.btnBrowseRaw2 = New System.Windows.Forms.Button()
            Me.lblDevelopedRoot = New System.Windows.Forms.Label()
            Me.txtDevelopedRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseDev = New System.Windows.Forms.Button()
            Me.lblRawArchiveRoot = New System.Windows.Forms.Label()
            Me.txtRawArchiveRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseRawArch = New System.Windows.Forms.Button()
            Me.lblDevArchiveRoot = New System.Windows.Forms.Label()
            Me.txtDevArchiveRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseDevArch = New System.Windows.Forms.Button()
            Me.lblImportArchiveRoot = New System.Windows.Forms.Label()
            Me.txtImportArchiveRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseImportArch = New System.Windows.Forms.Button()
            Me.lblDataDir = New System.Windows.Forms.Label()
            Me.txtDataDir = New System.Windows.Forms.TextBox()
            Me.btnBrowseDataDir = New System.Windows.Forms.Button()
            Me.lblExcelPath = New System.Windows.Forms.Label()
            Me.txtExcelPath = New System.Windows.Forms.TextBox()
            Me.btnBrowseExcel = New System.Windows.Forms.Button()
            Me.lblDevelopOutputFolder = New System.Windows.Forms.Label()
            Me.txtDevelopOutputFolder = New System.Windows.Forms.TextBox()
            Me.btnBrowseDevelopOutput = New System.Windows.Forms.Button()
            Me.lblDevelopOutputHint = New System.Windows.Forms.Label()
            Me.lblLuminarNeoExe = New System.Windows.Forms.Label()
            Me.txtLuminarNeoExe = New System.Windows.Forms.TextBox()
            Me.btnBrowseLuminarNeo = New System.Windows.Forms.Button()
            Me.lblLuminarNeoHint = New System.Windows.Forms.Label()
            Me.tabPeriodMega = New System.Windows.Forms.TabPage()
            Me.grpPeriods = New System.Windows.Forms.GroupBox()
            Me.lblQ1 = New System.Windows.Forms.Label()
            Me.txtQ1 = New System.Windows.Forms.TextBox()
            Me.lblQ2 = New System.Windows.Forms.Label()
            Me.txtQ2 = New System.Windows.Forms.TextBox()
            Me.lblQ3 = New System.Windows.Forms.Label()
            Me.txtQ3 = New System.Windows.Forms.TextBox()
            Me.lblQ4 = New System.Windows.Forms.Label()
            Me.txtQ4 = New System.Windows.Forms.TextBox()
            Me.grpExtensions = New System.Windows.Forms.GroupBox()
            Me.lblRawExt = New System.Windows.Forms.Label()
            Me.txtRawExt = New System.Windows.Forms.TextBox()
            Me.lblImgExt = New System.Windows.Forms.Label()
            Me.txtImgExt = New System.Windows.Forms.TextBox()
            Me.grpMega = New System.Windows.Forms.GroupBox()
            Me.lblMegaCmdPath = New System.Windows.Forms.Label()
            Me.txtMegaCmdPath = New System.Windows.Forms.TextBox()
            Me.btnBrowseMegaCmd = New System.Windows.Forms.Button()
            Me.lblMegaRemoteRoot = New System.Windows.Forms.Label()
            Me.txtMegaRemoteRoot = New System.Windows.Forms.TextBox()
            Me.lblMegaSyncRoot = New System.Windows.Forms.Label()
            Me.txtMegaSyncRoot = New System.Windows.Forms.TextBox()
            Me.btnBrowseMegaSync = New System.Windows.Forms.Button()
            Me.lblMegaLogPath = New System.Windows.Forms.Label()
            Me.txtMegaLogPath = New System.Windows.Forms.TextBox()
            Me.tabOsData = New System.Windows.Forms.TabPage()
            Me.grpOsReg = New System.Windows.Forms.GroupBox()
            Me.lblOsNote = New System.Windows.Forms.Label()
            Me.btnRegContextMenu = New System.Windows.Forms.Button()
            Me.btnUnregContextMenu = New System.Windows.Forms.Button()
            Me.btnRegProtocol = New System.Windows.Forms.Button()
            Me.btnRegSendTo = New System.Windows.Forms.Button()
            Me.btnRunFirstSetup = New System.Windows.Forms.Button()
            Me.btnUnregAllOs = New System.Windows.Forms.Button()
            Me.btnRemoveLegacyMemo = New System.Windows.Forms.Button()
            Me.chkEnableFolderInfoTip = New System.Windows.Forms.CheckBox()
            Me.btnSyncFolderInfoTips = New System.Windows.Forms.Button()
            Me.lblFolderInfoTipHint = New System.Windows.Forms.Label()
            Me.grpDataTools = New System.Windows.Forms.GroupBox()
            Me.lblIniPathInfo = New System.Windows.Forms.Label()
            Me.btnOpenDataFolder = New System.Windows.Forms.Button()
            Me.btnOpenLogFolder = New System.Windows.Forms.Button()
            Me.btnCleanupLegacyPsFiles = New System.Windows.Forms.Button()
            Me.grpResident = New System.Windows.Forms.GroupBox()
            Me.chkEnableResidentMode = New System.Windows.Forms.CheckBox()
            Me.chkStartWithWindows = New System.Windows.Forms.CheckBox()
            Me.chkShowTrayBalloon = New System.Windows.Forms.CheckBox()
            Me.lblResidentStatus = New System.Windows.Forms.Label()
            Me.tabTemplates = New System.Windows.Forms.TabPage()
            Me.lstTemplates = New System.Windows.Forms.ListBox()
            Me.btnAddTemplate = New System.Windows.Forms.Button()
            Me.btnDupTemplate = New System.Windows.Forms.Button()
            Me.btnDeleteTemplate = New System.Windows.Forms.Button()
            Me.btnRestoreDefaultTemplates = New System.Windows.Forms.Button()
            Me.lblTplName = New System.Windows.Forms.Label()
            Me.txtTplName = New System.Windows.Forms.TextBox()
            Me.lblTplCategory = New System.Windows.Forms.Label()
            Me.cmbTplCategory = New System.Windows.Forms.ComboBox()
            Me.chkTplDefault = New System.Windows.Forms.CheckBox()
            Me.lblTplBody = New System.Windows.Forms.Label()
            Me.flpTplTokens = New System.Windows.Forms.FlowLayoutPanel()
            Me.txtTplBody = New System.Windows.Forms.TextBox()
            Me.btnSaveTemplateItem = New System.Windows.Forms.Button()
            Me.lblTplTokens = New System.Windows.Forms.Label()
            Me.grpMegaPresets = New System.Windows.Forms.GroupBox()
            Me.lblDefaultMegaPreset = New System.Windows.Forms.Label()
            Me.cmbDefaultMegaPreset = New System.Windows.Forms.ComboBox()
            Me.btnAddMegaPreset = New System.Windows.Forms.Button()
            Me.btnDeleteMegaPreset = New System.Windows.Forms.Button()
            Me.chkMegaPresetDefault = New System.Windows.Forms.CheckBox()
            Me.lblMegaPresetName = New System.Windows.Forms.Label()
            Me.txtMegaPresetName = New System.Windows.Forms.TextBox()
            Me.lblMegaPresetHint = New System.Windows.Forms.Label()
            Me.txtMegaPresetBody = New System.Windows.Forms.TextBox()
            Me.tabAiSettings = New System.Windows.Forms.TabPage()
            Me.grpAiKey = New System.Windows.Forms.GroupBox()
            Me.lblApiKeyStatus = New System.Windows.Forms.Label()
            Me.lblApiKeyInput = New System.Windows.Forms.Label()
            Me.txtGeminiApiKey = New System.Windows.Forms.TextBox()
            Me.btnSaveApiKey = New System.Windows.Forms.Button()
            Me.btnDeleteApiKey = New System.Windows.Forms.Button()
            Me.grpAiOptions = New System.Windows.Forms.GroupBox()
            Me.lblAiModel = New System.Windows.Forms.Label()
            Me.cmbAiModel = New System.Windows.Forms.ComboBox()
            Me.btnFetchAiModels = New System.Windows.Forms.Button()
            Me.btnTestAiConnection = New System.Windows.Forms.Button()
            Me.chkPaidTierConfirmed = New System.Windows.Forms.CheckBox()
            Me.lblMaxEdge = New System.Windows.Forms.Label()
            Me.numMaxEdge = New System.Windows.Forms.NumericUpDown()
            Me.lblJpegQuality = New System.Windows.Forms.Label()
            Me.numJpegQuality = New System.Windows.Forms.NumericUpDown()
            Me.lblDefaultMaskStyle = New System.Windows.Forms.Label()
            Me.cmbDefaultMaskStyle = New System.Windows.Forms.ComboBox()
            Me.lblDefaultOutputFmt = New System.Windows.Forms.Label()
            Me.cmbDefaultOutputFmt = New System.Windows.Forms.ComboBox()
            Me.tabDatabase = New System.Windows.Forms.TabPage()
            Me.grpDbStatus = New System.Windows.Forms.GroupBox()
            Me.txtDbStatusInfo = New System.Windows.Forms.TextBox()
            Me.btnRefreshDbStatus = New System.Windows.Forms.Button()
            Me.grpDbActions = New System.Windows.Forms.GroupBox()
            Me.btnDbManualBackup = New System.Windows.Forms.Button()
            Me.btnDbRestoreBackup = New System.Windows.Forms.Button()
            Me.btnDbRescanAll = New System.Windows.Forms.Button()
            Me.btnDbSyncToExcel = New System.Windows.Forms.Button()
            Me.btnDbOpenBackupFolder = New System.Windows.Forms.Button()
            Me.btnDbOpenModelManager = New System.Windows.Forms.Button()
            Me.lblDbActionHint = New System.Windows.Forms.Label()
            Me.pnlBottom = New System.Windows.Forms.Panel()
            Me.lblStatus = New System.Windows.Forms.Label()
            Me.btnSaveAll = New System.Windows.Forms.Button()
            Me.btnClose = New System.Windows.Forms.Button()

            Me.tabMain.SuspendLayout()
            Me.tabPaths.SuspendLayout()
            Me.tabPeriodMega.SuspendLayout()
            Me.grpPeriods.SuspendLayout()
            Me.grpExtensions.SuspendLayout()
            Me.grpMega.SuspendLayout()
            Me.tabOsData.SuspendLayout()
            Me.grpOsReg.SuspendLayout()
            Me.grpDataTools.SuspendLayout()
            Me.grpResident.SuspendLayout()
            Me.tabTemplates.SuspendLayout()
            Me.grpMegaPresets.SuspendLayout()
            Me.tabAiSettings.SuspendLayout()
            Me.grpAiKey.SuspendLayout()
            Me.grpAiOptions.SuspendLayout()
            Me.tabDatabase.SuspendLayout()
            Me.grpDbStatus.SuspendLayout()
            Me.grpDbActions.SuspendLayout()
            CType(Me.numMaxEdge, System.ComponentModel.ISupportInitialize).BeginInit()
            CType(Me.numJpegQuality, System.ComponentModel.ISupportInitialize).BeginInit()
            Me.pnlBottom.SuspendLayout()
            Me.SuspendLayout()

            '
            ' tabMain
            '
            Me.tabMain.Controls.Add(Me.tabPaths)
            Me.tabMain.Controls.Add(Me.tabPeriodMega)
            Me.tabMain.Controls.Add(Me.tabOsData)
            Me.tabMain.Controls.Add(Me.tabTemplates)
            Me.tabMain.Controls.Add(Me.tabAiSettings)
            Me.tabMain.Controls.Add(Me.tabDatabase)
            Me.tabMain.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tabMain.Location = New System.Drawing.Point(0, 0)
            Me.tabMain.Name = "tabMain"
            Me.tabMain.SelectedIndex = 0
            Me.tabMain.Size = New System.Drawing.Size(884, 524)
            Me.tabMain.TabIndex = 0

            '
            ' tabPaths
            '
            Me.tabPaths.BackColor = System.Drawing.Color.White
            Me.tabPaths.Controls.Add(Me.lblImportRoot1)
            Me.tabPaths.Controls.Add(Me.txtImportRoot1)
            Me.tabPaths.Controls.Add(Me.btnBrowseImport1)
            Me.tabPaths.Controls.Add(Me.lblImportRoot2)
            Me.tabPaths.Controls.Add(Me.txtImportRoot2)
            Me.tabPaths.Controls.Add(Me.btnBrowseImport2)
            Me.tabPaths.Controls.Add(Me.lblRawSaveRoot)
            Me.tabPaths.Controls.Add(Me.txtRawSaveRoot)
            Me.tabPaths.Controls.Add(Me.btnBrowseRaw1)
            Me.tabPaths.Controls.Add(Me.lblRawSaveRoot2)
            Me.tabPaths.Controls.Add(Me.txtRawSaveRoot2)
            Me.tabPaths.Controls.Add(Me.btnBrowseRaw2)
            Me.tabPaths.Controls.Add(Me.lblDevelopedRoot)
            Me.tabPaths.Controls.Add(Me.txtDevelopedRoot)
            Me.tabPaths.Controls.Add(Me.btnBrowseDev)
            Me.tabPaths.Controls.Add(Me.lblRawArchiveRoot)
            Me.tabPaths.Controls.Add(Me.txtRawArchiveRoot)
            Me.tabPaths.Controls.Add(Me.btnBrowseRawArch)
            Me.tabPaths.Controls.Add(Me.lblDevArchiveRoot)
            Me.tabPaths.Controls.Add(Me.txtDevArchiveRoot)
            Me.tabPaths.Controls.Add(Me.btnBrowseDevArch)
            Me.tabPaths.Controls.Add(Me.lblImportArchiveRoot)
            Me.tabPaths.Controls.Add(Me.txtImportArchiveRoot)
            Me.tabPaths.Controls.Add(Me.btnBrowseImportArch)
            Me.tabPaths.Controls.Add(Me.lblDataDir)
            Me.tabPaths.Controls.Add(Me.txtDataDir)
            Me.tabPaths.Controls.Add(Me.btnBrowseDataDir)
            Me.tabPaths.Controls.Add(Me.lblExcelPath)
            Me.tabPaths.Controls.Add(Me.txtExcelPath)
            Me.tabPaths.Controls.Add(Me.btnBrowseExcel)
            Me.tabPaths.Controls.Add(Me.lblDevelopOutputFolder)
            Me.tabPaths.Controls.Add(Me.txtDevelopOutputFolder)
            Me.tabPaths.Controls.Add(Me.btnBrowseDevelopOutput)
            Me.tabPaths.Controls.Add(Me.lblDevelopOutputHint)
            Me.tabPaths.Controls.Add(Me.lblLuminarNeoExe)
            Me.tabPaths.Controls.Add(Me.txtLuminarNeoExe)
            Me.tabPaths.Controls.Add(Me.btnBrowseLuminarNeo)
            Me.tabPaths.Controls.Add(Me.lblLuminarNeoHint)
            Me.tabPaths.Location = New System.Drawing.Point(4, 24)
            Me.tabPaths.Name = "tabPaths"
            Me.tabPaths.Padding = New System.Windows.Forms.Padding(12)
            Me.tabPaths.Size = New System.Drawing.Size(876, 496)
            Me.tabPaths.TabIndex = 0
            Me.tabPaths.Text = "フォルダ・台帳パス"

            Me.lblImportRoot1.Location = New System.Drawing.Point(16, 20)
            Me.lblImportRoot1.Name = "lblImportRoot1"
            Me.lblImportRoot1.Size = New System.Drawing.Size(175, 22)
            Me.lblImportRoot1.Text = "取込ルート1 (EOS等):"
            Me.txtImportRoot1.Location = New System.Drawing.Point(198, 17)
            Me.txtImportRoot1.Name = "txtImportRoot1"
            Me.txtImportRoot1.Size = New System.Drawing.Size(575, 23)
            Me.txtImportRoot1.TabIndex = 0
            Me.btnBrowseImport1.Location = New System.Drawing.Point(780, 16)
            Me.btnBrowseImport1.Name = "btnBrowseImport1"
            Me.btnBrowseImport1.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseImport1.TabIndex = 1
            Me.btnBrowseImport1.Text = "参照..."

            Me.lblImportRoot2.Location = New System.Drawing.Point(16, 54)
            Me.lblImportRoot2.Name = "lblImportRoot2"
            Me.lblImportRoot2.Size = New System.Drawing.Size(175, 22)
            Me.lblImportRoot2.Text = "取込ルート2 (作業用):"
            Me.txtImportRoot2.Location = New System.Drawing.Point(198, 51)
            Me.txtImportRoot2.Name = "txtImportRoot2"
            Me.txtImportRoot2.Size = New System.Drawing.Size(575, 23)
            Me.txtImportRoot2.TabIndex = 2
            Me.btnBrowseImport2.Location = New System.Drawing.Point(780, 50)
            Me.btnBrowseImport2.Name = "btnBrowseImport2"
            Me.btnBrowseImport2.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseImport2.TabIndex = 3
            Me.btnBrowseImport2.Text = "参照..."

            Me.lblRawSaveRoot.Location = New System.Drawing.Point(16, 88)
            Me.lblRawSaveRoot.Name = "lblRawSaveRoot"
            Me.lblRawSaveRoot.Size = New System.Drawing.Size(175, 22)
            Me.lblRawSaveRoot.Text = "RAW保存ルート1:"
            Me.txtRawSaveRoot.Location = New System.Drawing.Point(198, 85)
            Me.txtRawSaveRoot.Name = "txtRawSaveRoot"
            Me.txtRawSaveRoot.Size = New System.Drawing.Size(575, 23)
            Me.txtRawSaveRoot.TabIndex = 4
            Me.btnBrowseRaw1.Location = New System.Drawing.Point(780, 84)
            Me.btnBrowseRaw1.Name = "btnBrowseRaw1"
            Me.btnBrowseRaw1.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseRaw1.TabIndex = 5
            Me.btnBrowseRaw1.Text = "参照..."

            Me.lblRawSaveRoot2.Location = New System.Drawing.Point(16, 122)
            Me.lblRawSaveRoot2.Name = "lblRawSaveRoot2"
            Me.lblRawSaveRoot2.Size = New System.Drawing.Size(175, 22)
            Me.lblRawSaveRoot2.Text = "RAW保存ルート2 (作業用):"
            Me.txtRawSaveRoot2.Location = New System.Drawing.Point(198, 119)
            Me.txtRawSaveRoot2.Name = "txtRawSaveRoot2"
            Me.txtRawSaveRoot2.Size = New System.Drawing.Size(575, 23)
            Me.txtRawSaveRoot2.TabIndex = 6
            Me.btnBrowseRaw2.Location = New System.Drawing.Point(780, 118)
            Me.btnBrowseRaw2.Name = "btnBrowseRaw2"
            Me.btnBrowseRaw2.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseRaw2.TabIndex = 7
            Me.btnBrowseRaw2.Text = "参照..."

            Me.lblDevelopedRoot.Location = New System.Drawing.Point(16, 156)
            Me.lblDevelopedRoot.Name = "lblDevelopedRoot"
            Me.lblDevelopedRoot.Size = New System.Drawing.Size(175, 22)
            Me.lblDevelopedRoot.Text = "現像後ルート:"
            Me.txtDevelopedRoot.Location = New System.Drawing.Point(198, 153)
            Me.txtDevelopedRoot.Name = "txtDevelopedRoot"
            Me.txtDevelopedRoot.Size = New System.Drawing.Size(575, 23)
            Me.txtDevelopedRoot.TabIndex = 8
            Me.btnBrowseDev.Location = New System.Drawing.Point(780, 152)
            Me.btnBrowseDev.Name = "btnBrowseDev"
            Me.btnBrowseDev.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseDev.TabIndex = 9
            Me.btnBrowseDev.Text = "参照..."

            Me.lblRawArchiveRoot.Location = New System.Drawing.Point(16, 198)
            Me.lblRawArchiveRoot.Name = "lblRawArchiveRoot"
            Me.lblRawArchiveRoot.Size = New System.Drawing.Size(175, 22)
            Me.lblRawArchiveRoot.Text = "RAWアーカイブ先:"
            Me.txtRawArchiveRoot.Location = New System.Drawing.Point(198, 195)
            Me.txtRawArchiveRoot.Name = "txtRawArchiveRoot"
            Me.txtRawArchiveRoot.Size = New System.Drawing.Size(575, 23)
            Me.txtRawArchiveRoot.TabIndex = 10
            Me.btnBrowseRawArch.Location = New System.Drawing.Point(780, 194)
            Me.btnBrowseRawArch.Name = "btnBrowseRawArch"
            Me.btnBrowseRawArch.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseRawArch.TabIndex = 11
            Me.btnBrowseRawArch.Text = "参照..."

            Me.lblDevArchiveRoot.Location = New System.Drawing.Point(16, 232)
            Me.lblDevArchiveRoot.Name = "lblDevArchiveRoot"
            Me.lblDevArchiveRoot.Size = New System.Drawing.Size(175, 22)
            Me.lblDevArchiveRoot.Text = "現像後アーカイブ先:"
            Me.txtDevArchiveRoot.Location = New System.Drawing.Point(198, 229)
            Me.txtDevArchiveRoot.Name = "txtDevArchiveRoot"
            Me.txtDevArchiveRoot.Size = New System.Drawing.Size(575, 23)
            Me.txtDevArchiveRoot.TabIndex = 12
            Me.btnBrowseDevArch.Location = New System.Drawing.Point(780, 228)
            Me.btnBrowseDevArch.Name = "btnBrowseDevArch"
            Me.btnBrowseDevArch.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseDevArch.TabIndex = 13
            Me.btnBrowseDevArch.Text = "参照..."

            Me.lblImportArchiveRoot.Location = New System.Drawing.Point(16, 266)
            Me.lblImportArchiveRoot.Name = "lblImportArchiveRoot"
            Me.lblImportArchiveRoot.Size = New System.Drawing.Size(175, 22)
            Me.lblImportArchiveRoot.Text = "取込アーカイブ先:"
            Me.txtImportArchiveRoot.Location = New System.Drawing.Point(198, 263)
            Me.txtImportArchiveRoot.Name = "txtImportArchiveRoot"
            Me.txtImportArchiveRoot.Size = New System.Drawing.Size(575, 23)
            Me.txtImportArchiveRoot.TabIndex = 14
            Me.btnBrowseImportArch.Location = New System.Drawing.Point(780, 262)
            Me.btnBrowseImportArch.Name = "btnBrowseImportArch"
            Me.btnBrowseImportArch.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseImportArch.TabIndex = 15
            Me.btnBrowseImportArch.Text = "参照..."

            Me.lblDataDir.Location = New System.Drawing.Point(16, 312)
            Me.lblDataDir.Name = "lblDataDir"
            Me.lblDataDir.Size = New System.Drawing.Size(175, 22)
            Me.lblDataDir.Text = "データ・履歴フォルダ:"
            Me.txtDataDir.Location = New System.Drawing.Point(198, 309)
            Me.txtDataDir.Name = "txtDataDir"
            Me.txtDataDir.Size = New System.Drawing.Size(575, 23)
            Me.txtDataDir.TabIndex = 16
            Me.btnBrowseDataDir.Location = New System.Drawing.Point(780, 308)
            Me.btnBrowseDataDir.Name = "btnBrowseDataDir"
            Me.btnBrowseDataDir.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseDataDir.TabIndex = 17
            Me.btnBrowseDataDir.Text = "参照..."

            Me.lblExcelPath.Location = New System.Drawing.Point(16, 346)
            Me.lblExcelPath.Name = "lblExcelPath"
            Me.lblExcelPath.Size = New System.Drawing.Size(175, 22)
            Me.lblExcelPath.Text = "Excel管理台帳 (.xlsx):"
            Me.txtExcelPath.Location = New System.Drawing.Point(198, 343)
            Me.txtExcelPath.Name = "txtExcelPath"
            Me.txtExcelPath.Size = New System.Drawing.Size(575, 23)
            Me.txtExcelPath.TabIndex = 18
            Me.btnBrowseExcel.Location = New System.Drawing.Point(780, 342)
            Me.btnBrowseExcel.Name = "btnBrowseExcel"
            Me.btnBrowseExcel.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseExcel.TabIndex = 19
            Me.btnBrowseExcel.Text = "参照..."

            Me.lblDevelopOutputFolder.Location = New System.Drawing.Point(16, 384)
            Me.lblDevelopOutputFolder.Name = "lblDevelopOutputFolder"
            Me.lblDevelopOutputFolder.Size = New System.Drawing.Size(175, 22)
            Me.lblDevelopOutputFolder.Text = "固定現像出力先 (Step5監視):"
            Me.txtDevelopOutputFolder.Location = New System.Drawing.Point(198, 381)
            Me.txtDevelopOutputFolder.Name = "txtDevelopOutputFolder"
            Me.txtDevelopOutputFolder.Size = New System.Drawing.Size(575, 23)
            Me.txtDevelopOutputFolder.TabIndex = 20
            Me.btnBrowseDevelopOutput.Location = New System.Drawing.Point(780, 380)
            Me.btnBrowseDevelopOutput.Name = "btnBrowseDevelopOutput"
            Me.btnBrowseDevelopOutput.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseDevelopOutput.TabIndex = 21
            Me.btnBrowseDevelopOutput.Text = "参照..."

            Me.lblDevelopOutputHint.ForeColor = System.Drawing.Color.DimGray
            Me.lblDevelopOutputHint.Location = New System.Drawing.Point(198, 408)
            Me.lblDevelopOutputHint.Name = "lblDevelopOutputHint"
            Me.lblDevelopOutputHint.Size = New System.Drawing.Size(658, 20)
            Me.lblDevelopOutputHint.Text = "※Step 5 で自動移動連動をONにすると、直下の画像を現在日付の現像後へ移動して仕分けします（空欄可）。"

            Me.lblLuminarNeoExe.Location = New System.Drawing.Point(16, 438)
            Me.lblLuminarNeoExe.Name = "lblLuminarNeoExe"
            Me.lblLuminarNeoExe.Size = New System.Drawing.Size(175, 22)
            Me.lblLuminarNeoExe.Text = "Luminar (.exe):"
            Me.txtLuminarNeoExe.Location = New System.Drawing.Point(198, 435)
            Me.txtLuminarNeoExe.Name = "txtLuminarNeoExe"
            Me.txtLuminarNeoExe.Size = New System.Drawing.Size(575, 23)
            Me.txtLuminarNeoExe.TabIndex = 22
            Me.btnBrowseLuminarNeo.Location = New System.Drawing.Point(780, 434)
            Me.btnBrowseLuminarNeo.Name = "btnBrowseLuminarNeo"
            Me.btnBrowseLuminarNeo.Size = New System.Drawing.Size(76, 25)
            Me.btnBrowseLuminarNeo.TabIndex = 23
            Me.btnBrowseLuminarNeo.Text = "参照..."

            Me.lblLuminarNeoHint.ForeColor = System.Drawing.Color.DimGray
            Me.lblLuminarNeoHint.Location = New System.Drawing.Point(198, 462)
            Me.lblLuminarNeoHint.Name = "lblLuminarNeoHint"
            Me.lblLuminarNeoHint.Size = New System.Drawing.Size(658, 20)
            Me.lblLuminarNeoHint.Text = "※空欄時は標準インストール先（C:\Program Files\Skylum\Luminar\Luminar.exe / Luminar Neo.exe 等）を自動検出します。"

            '
            ' tabPeriodMega
            '
            Me.tabPeriodMega.BackColor = System.Drawing.Color.White
            Me.tabPeriodMega.Controls.Add(Me.grpPeriods)
            Me.tabPeriodMega.Controls.Add(Me.grpExtensions)
            Me.tabPeriodMega.Controls.Add(Me.grpMega)
            Me.tabPeriodMega.Location = New System.Drawing.Point(4, 24)
            Me.tabPeriodMega.Name = "tabPeriodMega"
            Me.tabPeriodMega.Padding = New System.Windows.Forms.Padding(12)
            Me.tabPeriodMega.Size = New System.Drawing.Size(876, 496)
            Me.tabPeriodMega.TabIndex = 1
            Me.tabPeriodMega.Text = "期分け・拡張子・MEGA"

            Me.grpPeriods.Controls.Add(Me.lblQ1)
            Me.grpPeriods.Controls.Add(Me.txtQ1)
            Me.grpPeriods.Controls.Add(Me.lblQ2)
            Me.grpPeriods.Controls.Add(Me.txtQ2)
            Me.grpPeriods.Controls.Add(Me.lblQ3)
            Me.grpPeriods.Controls.Add(Me.txtQ3)
            Me.grpPeriods.Controls.Add(Me.lblQ4)
            Me.grpPeriods.Controls.Add(Me.txtQ4)
            Me.grpPeriods.Location = New System.Drawing.Point(16, 16)
            Me.grpPeriods.Name = "grpPeriods"
            Me.grpPeriods.Size = New System.Drawing.Size(840, 88)
            Me.grpPeriods.TabIndex = 0
            Me.grpPeriods.TabStop = False
            Me.grpPeriods.Text = "アーカイブ期分け（カンマ区切りの月番号）"

            Me.lblQ1.Location = New System.Drawing.Point(18, 34)
            Me.lblQ1.Name = "lblQ1"
            Me.lblQ1.Size = New System.Drawing.Size(44, 22)
            Me.lblQ1.Text = "1期:"
            Me.txtQ1.Location = New System.Drawing.Point(64, 31)
            Me.txtQ1.Name = "txtQ1"
            Me.txtQ1.Size = New System.Drawing.Size(130, 23)
            Me.txtQ1.TabIndex = 0

            Me.lblQ2.Location = New System.Drawing.Point(220, 34)
            Me.lblQ2.Name = "lblQ2"
            Me.lblQ2.Size = New System.Drawing.Size(44, 22)
            Me.lblQ2.Text = "2期:"
            Me.txtQ2.Location = New System.Drawing.Point(266, 31)
            Me.txtQ2.Name = "txtQ2"
            Me.txtQ2.Size = New System.Drawing.Size(130, 23)
            Me.txtQ2.TabIndex = 1

            Me.lblQ3.Location = New System.Drawing.Point(424, 34)
            Me.lblQ3.Name = "lblQ3"
            Me.lblQ3.Size = New System.Drawing.Size(44, 22)
            Me.lblQ3.Text = "3期:"
            Me.txtQ3.Location = New System.Drawing.Point(470, 31)
            Me.txtQ3.Name = "txtQ3"
            Me.txtQ3.Size = New System.Drawing.Size(130, 23)
            Me.txtQ3.TabIndex = 2

            Me.lblQ4.Location = New System.Drawing.Point(628, 34)
            Me.lblQ4.Name = "lblQ4"
            Me.lblQ4.Size = New System.Drawing.Size(44, 22)
            Me.lblQ4.Text = "4期:"
            Me.txtQ4.Location = New System.Drawing.Point(674, 31)
            Me.txtQ4.Name = "txtQ4"
            Me.txtQ4.Size = New System.Drawing.Size(130, 23)
            Me.txtQ4.TabIndex = 3

            Me.grpExtensions.Controls.Add(Me.lblRawExt)
            Me.grpExtensions.Controls.Add(Me.txtRawExt)
            Me.grpExtensions.Controls.Add(Me.lblImgExt)
            Me.grpExtensions.Controls.Add(Me.txtImgExt)
            Me.grpExtensions.Location = New System.Drawing.Point(16, 118)
            Me.grpExtensions.Name = "grpExtensions"
            Me.grpExtensions.Size = New System.Drawing.Size(840, 108)
            Me.grpExtensions.TabIndex = 1
            Me.grpExtensions.TabStop = False
            Me.grpExtensions.Text = "対象ファイル拡張子"

            Me.lblRawExt.Location = New System.Drawing.Point(18, 32)
            Me.lblRawExt.Name = "lblRawExt"
            Me.lblRawExt.Size = New System.Drawing.Size(145, 22)
            Me.lblRawExt.Text = "RAW拡張子:"
            Me.txtRawExt.Location = New System.Drawing.Point(170, 29)
            Me.txtRawExt.Name = "txtRawExt"
            Me.txtRawExt.Size = New System.Drawing.Size(646, 23)
            Me.txtRawExt.TabIndex = 0

            Me.lblImgExt.Location = New System.Drawing.Point(18, 66)
            Me.lblImgExt.Name = "lblImgExt"
            Me.lblImgExt.Size = New System.Drawing.Size(145, 22)
            Me.lblImgExt.Text = "画像拡張子:"
            Me.txtImgExt.Location = New System.Drawing.Point(170, 63)
            Me.txtImgExt.Name = "txtImgExt"
            Me.txtImgExt.Size = New System.Drawing.Size(646, 23)
            Me.txtImgExt.TabIndex = 1

            Me.grpMega.Controls.Add(Me.lblMegaCmdPath)
            Me.grpMega.Controls.Add(Me.txtMegaCmdPath)
            Me.grpMega.Controls.Add(Me.btnBrowseMegaCmd)
            Me.grpMega.Controls.Add(Me.lblMegaRemoteRoot)
            Me.grpMega.Controls.Add(Me.txtMegaRemoteRoot)
            Me.grpMega.Controls.Add(Me.lblMegaSyncRoot)
            Me.grpMega.Controls.Add(Me.txtMegaSyncRoot)
            Me.grpMega.Controls.Add(Me.btnBrowseMegaSync)
            Me.grpMega.Controls.Add(Me.lblMegaLogPath)
            Me.grpMega.Controls.Add(Me.txtMegaLogPath)
            Me.grpMega.Location = New System.Drawing.Point(16, 240)
            Me.grpMega.Name = "grpMega"
            Me.grpMega.Size = New System.Drawing.Size(840, 184)
            Me.grpMega.TabIndex = 2
            Me.grpMega.TabStop = False
            Me.grpMega.Text = "MEGAcmd 共有リンク発行設定"

            Me.lblMegaCmdPath.Location = New System.Drawing.Point(18, 32)
            Me.lblMegaCmdPath.Name = "lblMegaCmdPath"
            Me.lblMegaCmdPath.Size = New System.Drawing.Size(145, 22)
            Me.lblMegaCmdPath.Text = "mega-export.bat:"
            Me.txtMegaCmdPath.Location = New System.Drawing.Point(170, 29)
            Me.txtMegaCmdPath.Name = "txtMegaCmdPath"
            Me.txtMegaCmdPath.Size = New System.Drawing.Size(564, 23)
            Me.txtMegaCmdPath.TabIndex = 0
            Me.btnBrowseMegaCmd.Location = New System.Drawing.Point(742, 28)
            Me.btnBrowseMegaCmd.Name = "btnBrowseMegaCmd"
            Me.btnBrowseMegaCmd.Size = New System.Drawing.Size(74, 25)
            Me.btnBrowseMegaCmd.TabIndex = 1
            Me.btnBrowseMegaCmd.Text = "参照..."

            Me.lblMegaRemoteRoot.Location = New System.Drawing.Point(18, 68)
            Me.lblMegaRemoteRoot.Name = "lblMegaRemoteRoot"
            Me.lblMegaRemoteRoot.Size = New System.Drawing.Size(145, 22)
            Me.lblMegaRemoteRoot.Text = "MEGAリモートルート:"
            Me.txtMegaRemoteRoot.Location = New System.Drawing.Point(170, 65)
            Me.txtMegaRemoteRoot.Name = "txtMegaRemoteRoot"
            Me.txtMegaRemoteRoot.Size = New System.Drawing.Size(646, 23)
            Me.txtMegaRemoteRoot.TabIndex = 2

            Me.lblMegaSyncRoot.Location = New System.Drawing.Point(18, 104)
            Me.lblMegaSyncRoot.Name = "lblMegaSyncRoot"
            Me.lblMegaSyncRoot.Size = New System.Drawing.Size(145, 22)
            Me.lblMegaSyncRoot.Text = "MEGA同期ローカル:"
            Me.txtMegaSyncRoot.Location = New System.Drawing.Point(170, 101)
            Me.txtMegaSyncRoot.Name = "txtMegaSyncRoot"
            Me.txtMegaSyncRoot.Size = New System.Drawing.Size(564, 23)
            Me.txtMegaSyncRoot.TabIndex = 3
            Me.btnBrowseMegaSync.Location = New System.Drawing.Point(742, 100)
            Me.btnBrowseMegaSync.Name = "btnBrowseMegaSync"
            Me.btnBrowseMegaSync.Size = New System.Drawing.Size(74, 25)
            Me.btnBrowseMegaSync.TabIndex = 4
            Me.btnBrowseMegaSync.Text = "参照..."

            Me.lblMegaLogPath.Location = New System.Drawing.Point(18, 140)
            Me.lblMegaLogPath.Name = "lblMegaLogPath"
            Me.lblMegaLogPath.Size = New System.Drawing.Size(145, 22)
            Me.lblMegaLogPath.Text = "MEGAデバッグログ:"
            Me.txtMegaLogPath.Location = New System.Drawing.Point(170, 137)
            Me.txtMegaLogPath.Name = "txtMegaLogPath"
            Me.txtMegaLogPath.Size = New System.Drawing.Size(646, 23)
            Me.txtMegaLogPath.TabIndex = 5

            '
            ' tabOsData
            '
            Me.tabOsData.BackColor = System.Drawing.Color.White
            Me.tabOsData.Controls.Add(Me.grpOsReg)
            Me.tabOsData.Controls.Add(Me.grpDataTools)
            Me.tabOsData.Controls.Add(Me.grpResident)
            Me.tabOsData.Location = New System.Drawing.Point(4, 24)
            Me.tabOsData.Name = "tabOsData"
            Me.tabOsData.Padding = New System.Windows.Forms.Padding(12)
            Me.tabOsData.Size = New System.Drawing.Size(876, 496)
            Me.tabOsData.TabIndex = 2
            Me.tabOsData.Text = "OS登録・データ管理"

            Me.grpOsReg.Controls.Add(Me.lblOsNote)
            Me.grpOsReg.Controls.Add(Me.btnRegContextMenu)
            Me.grpOsReg.Controls.Add(Me.btnUnregContextMenu)
            Me.grpOsReg.Controls.Add(Me.btnRegProtocol)
            Me.grpOsReg.Controls.Add(Me.btnRegSendTo)
            Me.grpOsReg.Controls.Add(Me.btnRunFirstSetup)
            Me.grpOsReg.Controls.Add(Me.btnUnregAllOs)
            Me.grpOsReg.Controls.Add(Me.btnRemoveLegacyMemo)
            Me.grpOsReg.Controls.Add(Me.chkEnableFolderInfoTip)
            Me.grpOsReg.Controls.Add(Me.btnSyncFolderInfoTips)
            Me.grpOsReg.Controls.Add(Me.lblFolderInfoTipHint)
            Me.grpOsReg.Location = New System.Drawing.Point(16, 10)
            Me.grpOsReg.Name = "grpOsReg"
            Me.grpOsReg.Size = New System.Drawing.Size(840, 238)
            Me.grpOsReg.TabIndex = 0
            Me.grpOsReg.TabStop = False
            Me.grpOsReg.Text = "Windows エクスプローラー / Excel 連携登録（HKCU・管理者権限不要）"

            Me.lblOsNote.Location = New System.Drawing.Point(18, 22)
            Me.lblOsNote.Name = "lblOsNote"
            Me.lblOsNote.Size = New System.Drawing.Size(800, 34)
            Me.lblOsNote.Text = "実行中の PhotoTools.exe をフォルダ右クリックメニュー（アイコン付）・phototools:// カスタムプロトコル・送るメニュー（ギガファイル便）へ登録します。"

            Me.btnRegContextMenu.Location = New System.Drawing.Point(18, 60)
            Me.btnRegContextMenu.Name = "btnRegContextMenu"
            Me.btnRegContextMenu.Size = New System.Drawing.Size(260, 32)
            Me.btnRegContextMenu.TabIndex = 0
            Me.btnRegContextMenu.Text = "フォルダ右クリックメニューを登録"

            Me.btnUnregContextMenu.Location = New System.Drawing.Point(294, 60)
            Me.btnUnregContextMenu.Name = "btnUnregContextMenu"
            Me.btnUnregContextMenu.Size = New System.Drawing.Size(280, 32)
            Me.btnUnregContextMenu.TabIndex = 1
            Me.btnUnregContextMenu.Text = "右クリックメニュー登録を解除"

            Me.btnRegProtocol.Location = New System.Drawing.Point(18, 98)
            Me.btnRegProtocol.Name = "btnRegProtocol"
            Me.btnRegProtocol.Size = New System.Drawing.Size(260, 32)
            Me.btnRegProtocol.TabIndex = 2
            Me.btnRegProtocol.Text = "phototools:// プロトコル登録 (Excel連携)"

            Me.btnRegSendTo.Location = New System.Drawing.Point(294, 98)
            Me.btnRegSendTo.Name = "btnRegSendTo"
            Me.btnRegSendTo.Size = New System.Drawing.Size(280, 32)
            Me.btnRegSendTo.TabIndex = 3
            Me.btnRegSendTo.Text = "送る (SendTo) へギガファイル便を登録"

            Me.btnRunFirstSetup.BackColor = System.Drawing.Color.AliceBlue
            Me.btnRunFirstSetup.Location = New System.Drawing.Point(590, 60)
            Me.btnRunFirstSetup.Name = "btnRunFirstSetup"
            Me.btnRunFirstSetup.Size = New System.Drawing.Size(230, 32)
            Me.btnRunFirstSetup.TabIndex = 4
            Me.btnRunFirstSetup.Text = "初回セットアップを一括実行..."
            Me.btnRunFirstSetup.UseVisualStyleBackColor = False

            Me.btnUnregAllOs.BackColor = System.Drawing.Color.MistyRose
            Me.btnUnregAllOs.Location = New System.Drawing.Point(590, 98)
            Me.btnUnregAllOs.Name = "btnUnregAllOs"
            Me.btnUnregAllOs.Size = New System.Drawing.Size(230, 32)
            Me.btnUnregAllOs.TabIndex = 5
            Me.btnUnregAllOs.Text = "OS連携をすべて解除（削除前推奨）"
            Me.btnUnregAllOs.UseVisualStyleBackColor = False

            Me.btnRemoveLegacyMemo.BackColor = System.Drawing.Color.FromArgb(CType(CType(254, Byte), Integer), CType(CType(243, Byte), Integer), CType(CType(199, Byte), Integer))
            Me.btnRemoveLegacyMemo.Location = New System.Drawing.Point(18, 136)
            Me.btnRemoveLegacyMemo.Name = "btnRemoveLegacyMemo"
            Me.btnRemoveLegacyMemo.Size = New System.Drawing.Size(420, 32)
            Me.btnRemoveLegacyMemo.TabIndex = 6
            Me.btnRemoveLegacyMemo.Text = "旧右クリックメニュー「被写体情報メモを作成」を検索して削除"
            Me.btnRemoveLegacyMemo.UseVisualStyleBackColor = False

            Me.chkEnableFolderInfoTip.AutoSize = True
            Me.chkEnableFolderInfoTip.Checked = True
            Me.chkEnableFolderInfoTip.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkEnableFolderInfoTip.Location = New System.Drawing.Point(18, 180)
            Me.chkEnableFolderInfoTip.Name = "chkEnableFolderInfoTip"
            Me.chkEnableFolderInfoTip.Size = New System.Drawing.Size(510, 20)
            Me.chkEnableFolderInfoTip.TabIndex = 7
            Me.chkEnableFolderInfoTip.Text = "保存時にフォルダ説明 (desktop.ini) を自動反映（エクスプローラーでホバー表示）"
            Me.chkEnableFolderInfoTip.UseVisualStyleBackColor = True

            Me.btnSyncFolderInfoTips.BackColor = System.Drawing.Color.FromArgb(CType(CType(239, Byte), Integer), CType(CType(246, Byte), Integer), CType(CType(255, Byte), Integer))
            Me.btnSyncFolderInfoTips.Location = New System.Drawing.Point(590, 174)
            Me.btnSyncFolderInfoTips.Name = "btnSyncFolderInfoTips"
            Me.btnSyncFolderInfoTips.Size = New System.Drawing.Size(230, 32)
            Me.btnSyncFolderInfoTips.TabIndex = 8
            Me.btnSyncFolderInfoTips.Text = "既存フォルダへ説明を一括反映"
            Me.btnSyncFolderInfoTips.UseVisualStyleBackColor = False

            Me.lblFolderInfoTipHint.ForeColor = System.Drawing.Color.DimGray
            Me.lblFolderInfoTipHint.Location = New System.Drawing.Point(36, 210)
            Me.lblFolderInfoTipHint.Name = "lblFolderInfoTipHint"
            Me.lblFolderInfoTipHint.Size = New System.Drawing.Size(784, 20)
            Me.lblFolderInfoTipHint.Text = "※モデル名・衣装・送付状況をフォルダにマウスを乗せるだけで表示します（ギガファイル便ZIP作成時は自動除外）。"

            Me.grpDataTools.Controls.Add(Me.lblIniPathInfo)
            Me.grpDataTools.Controls.Add(Me.btnOpenDataFolder)
            Me.grpDataTools.Controls.Add(Me.btnOpenLogFolder)
            Me.grpDataTools.Controls.Add(Me.btnCleanupLegacyPsFiles)
            Me.grpDataTools.Location = New System.Drawing.Point(16, 254)
            Me.grpDataTools.Name = "grpDataTools"
            Me.grpDataTools.Size = New System.Drawing.Size(840, 102)
            Me.grpDataTools.TabIndex = 1
            Me.grpDataTools.TabStop = False
            Me.grpDataTools.Text = "設定ファイル・データフォルダ・不要ファイル整理"

            Me.lblIniPathInfo.Location = New System.Drawing.Point(18, 22)
            Me.lblIniPathInfo.Name = "lblIniPathInfo"
            Me.lblIniPathInfo.Size = New System.Drawing.Size(800, 24)
            Me.lblIniPathInfo.Text = "settings.ini:"

            Me.btnOpenDataFolder.Location = New System.Drawing.Point(18, 52)
            Me.btnOpenDataFolder.Name = "btnOpenDataFolder"
            Me.btnOpenDataFolder.Size = New System.Drawing.Size(210, 34)
            Me.btnOpenDataFolder.TabIndex = 0
            Me.btnOpenDataFolder.Text = "data フォルダを開く"

            Me.btnOpenLogFolder.Location = New System.Drawing.Point(244, 52)
            Me.btnOpenLogFolder.Name = "btnOpenLogFolder"
            Me.btnOpenLogFolder.Size = New System.Drawing.Size(210, 34)
            Me.btnOpenLogFolder.TabIndex = 1
            Me.btnOpenLogFolder.Text = "logs フォルダを開く"

            Me.btnCleanupLegacyPsFiles.BackColor = System.Drawing.Color.FromArgb(CType(CType(254, Byte), Integer), CType(CType(243, Byte), Integer), CType(CType(199, Byte), Integer))
            Me.btnCleanupLegacyPsFiles.Location = New System.Drawing.Point(470, 52)
            Me.btnCleanupLegacyPsFiles.Name = "btnCleanupLegacyPsFiles"
            Me.btnCleanupLegacyPsFiles.Size = New System.Drawing.Size(350, 34)
            Me.btnCleanupLegacyPsFiles.TabIndex = 2
            Me.btnCleanupLegacyPsFiles.Text = "旧PS版の不要ファイルを整理 (設定・dataは保護)"
            Me.btnCleanupLegacyPsFiles.UseVisualStyleBackColor = False

            Me.grpResident.Controls.Add(Me.chkEnableResidentMode)
            Me.grpResident.Controls.Add(Me.chkStartWithWindows)
            Me.grpResident.Controls.Add(Me.chkShowTrayBalloon)
            Me.grpResident.Controls.Add(Me.lblResidentStatus)
            Me.grpResident.Location = New System.Drawing.Point(16, 364)
            Me.grpResident.Name = "grpResident"
            Me.grpResident.Size = New System.Drawing.Size(840, 122)
            Me.grpResident.TabIndex = 2
            Me.grpResident.TabStop = False
            Me.grpResident.Text = "システムトレイ常駐・Windows 自動起動（サービス化不要・いつでもOFF切替可能）"

            Me.chkEnableResidentMode.AutoSize = True
            Me.chkEnableResidentMode.Checked = True
            Me.chkEnableResidentMode.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkEnableResidentMode.Location = New System.Drawing.Point(18, 26)
            Me.chkEnableResidentMode.Name = "chkEnableResidentMode"
            Me.chkEnableResidentMode.Size = New System.Drawing.Size(442, 20)
            Me.chkEnableResidentMode.TabIndex = 0
            Me.chkEnableResidentMode.Text = "ウィンドウを閉じてもシステムトレイに常駐する（今後の常駐機能向け基盤）"
            Me.chkEnableResidentMode.UseVisualStyleBackColor = True

            Me.chkShowTrayBalloon.AutoSize = True
            Me.chkShowTrayBalloon.Checked = True
            Me.chkShowTrayBalloon.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkShowTrayBalloon.Location = New System.Drawing.Point(512, 26)
            Me.chkShowTrayBalloon.Name = "chkShowTrayBalloon"
            Me.chkShowTrayBalloon.Size = New System.Drawing.Size(260, 20)
            Me.chkShowTrayBalloon.TabIndex = 1
            Me.chkShowTrayBalloon.Text = "トレイ格納時に通知バルーンを表示する"
            Me.chkShowTrayBalloon.UseVisualStyleBackColor = True

            Me.chkStartWithWindows.AutoSize = True
            Me.chkStartWithWindows.Checked = True
            Me.chkStartWithWindows.CheckState = System.Windows.Forms.CheckState.Checked
            Me.chkStartWithWindows.Location = New System.Drawing.Point(18, 54)
            Me.chkStartWithWindows.Name = "chkStartWithWindows"
            Me.chkStartWithWindows.Size = New System.Drawing.Size(520, 20)
            Me.chkStartWithWindows.TabIndex = 2
            Me.chkStartWithWindows.Text = "Windows 起動時にトレイ常駐で自動起動する（HKCU スタートアップ登録・管理者権限不要）"
            Me.chkStartWithWindows.UseVisualStyleBackColor = True

            Me.lblResidentStatus.ForeColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.lblResidentStatus.Location = New System.Drawing.Point(18, 82)
            Me.lblResidentStatus.Name = "lblResidentStatus"
            Me.lblResidentStatus.Size = New System.Drawing.Size(804, 30)
            Me.lblResidentStatus.Text = "状態確認中..."

            '
            ' tabTemplates
            '
            Me.tabTemplates.BackColor = System.Drawing.Color.White
            Me.tabTemplates.Controls.Add(Me.lstTemplates)
            Me.tabTemplates.Controls.Add(Me.btnAddTemplate)
            Me.tabTemplates.Controls.Add(Me.btnDupTemplate)
            Me.tabTemplates.Controls.Add(Me.btnDeleteTemplate)
            Me.tabTemplates.Controls.Add(Me.btnRestoreDefaultTemplates)
            Me.tabTemplates.Controls.Add(Me.lblTplName)
            Me.tabTemplates.Controls.Add(Me.txtTplName)
            Me.tabTemplates.Controls.Add(Me.lblTplCategory)
            Me.tabTemplates.Controls.Add(Me.cmbTplCategory)
            Me.tabTemplates.Controls.Add(Me.chkTplDefault)
            Me.tabTemplates.Controls.Add(Me.btnSaveTemplateItem)
            Me.tabTemplates.Controls.Add(Me.lblTplTokens)
            Me.tabTemplates.Controls.Add(Me.flpTplTokens)
            Me.tabTemplates.Controls.Add(Me.lblTplBody)
            Me.tabTemplates.Controls.Add(Me.txtTplBody)
            Me.tabTemplates.Controls.Add(Me.grpMegaPresets)
            Me.tabTemplates.Location = New System.Drawing.Point(4, 24)
            Me.tabTemplates.Name = "tabTemplates"
            Me.tabTemplates.Padding = New System.Windows.Forms.Padding(12)
            Me.tabTemplates.Size = New System.Drawing.Size(876, 496)
            Me.tabTemplates.TabIndex = 3
            Me.tabTemplates.Text = "定型文・MEGAコメント"

            Me.lstTemplates.FormattingEnabled = True
            Me.lstTemplates.ItemHeight = 16
            Me.lstTemplates.Location = New System.Drawing.Point(16, 16)
            Me.lstTemplates.Name = "lstTemplates"
            Me.lstTemplates.Size = New System.Drawing.Size(230, 224)
            Me.lstTemplates.TabIndex = 0

            Me.btnAddTemplate.Location = New System.Drawing.Point(16, 246)
            Me.btnAddTemplate.Name = "btnAddTemplate"
            Me.btnAddTemplate.Size = New System.Drawing.Size(72, 28)
            Me.btnAddTemplate.TabIndex = 1
            Me.btnAddTemplate.Text = "+ 新規"

            Me.btnDupTemplate.Location = New System.Drawing.Point(94, 246)
            Me.btnDupTemplate.Name = "btnDupTemplate"
            Me.btnDupTemplate.Size = New System.Drawing.Size(72, 28)
            Me.btnDupTemplate.TabIndex = 2
            Me.btnDupTemplate.Text = "複製"

            Me.btnDeleteTemplate.Location = New System.Drawing.Point(172, 246)
            Me.btnDeleteTemplate.Name = "btnDeleteTemplate"
            Me.btnDeleteTemplate.Size = New System.Drawing.Size(74, 28)
            Me.btnDeleteTemplate.TabIndex = 3
            Me.btnDeleteTemplate.Text = "削除"

            Me.btnRestoreDefaultTemplates.Location = New System.Drawing.Point(16, 280)
            Me.btnRestoreDefaultTemplates.Name = "btnRestoreDefaultTemplates"
            Me.btnRestoreDefaultTemplates.Size = New System.Drawing.Size(230, 26)
            Me.btnRestoreDefaultTemplates.TabIndex = 4
            Me.btnRestoreDefaultTemplates.Text = "初期テンプレートを補完"

            Me.lblTplName.Location = New System.Drawing.Point(260, 19)
            Me.lblTplName.Name = "lblTplName"
            Me.lblTplName.Size = New System.Drawing.Size(84, 20)
            Me.lblTplName.Text = "定型文名:"
            Me.txtTplName.Location = New System.Drawing.Point(346, 16)
            Me.txtTplName.Name = "txtTplName"
            Me.txtTplName.Size = New System.Drawing.Size(250, 23)
            Me.txtTplName.TabIndex = 5

            Me.lblTplCategory.Location = New System.Drawing.Point(604, 19)
            Me.lblTplCategory.Name = "lblTplCategory"
            Me.lblTplCategory.Size = New System.Drawing.Size(52, 20)
            Me.lblTplCategory.Text = "区分:"
            Me.cmbTplCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbTplCategory.Items.AddRange(New Object() {"イベント", "個撮", "併せ", "スタジオ", "その他", "共通"})
            Me.cmbTplCategory.Location = New System.Drawing.Point(658, 16)
            Me.cmbTplCategory.Name = "cmbTplCategory"
            Me.cmbTplCategory.Size = New System.Drawing.Size(198, 23)
            Me.cmbTplCategory.TabIndex = 6

            Me.chkTplDefault.AutoSize = True
            Me.chkTplDefault.Location = New System.Drawing.Point(260, 48)
            Me.chkTplDefault.Name = "chkTplDefault"
            Me.chkTplDefault.Size = New System.Drawing.Size(220, 19)
            Me.chkTplDefault.TabIndex = 7
            Me.chkTplDefault.Text = "この撮影区分の既定テンプレートにする"

            Me.btnSaveTemplateItem.Location = New System.Drawing.Point(716, 44)
            Me.btnSaveTemplateItem.Name = "btnSaveTemplateItem"
            Me.btnSaveTemplateItem.Size = New System.Drawing.Size(140, 26)
            Me.btnSaveTemplateItem.TabIndex = 8
            Me.btnSaveTemplateItem.Text = "この定型文を反映"

            Me.lblTplTokens.ForeColor = System.Drawing.Color.FromArgb(3, 105, 161)
            Me.lblTplTokens.Location = New System.Drawing.Point(260, 74)
            Me.lblTplTokens.Name = "lblTplTokens"
            Me.lblTplTokens.Size = New System.Drawing.Size(596, 18)
            Me.lblTplTokens.Text = "差し込み変数（クリックでカーソル位置へ挿入）:"

            Me.flpTplTokens.Location = New System.Drawing.Point(258, 93)
            Me.flpTplTokens.Name = "flpTplTokens"
            Me.flpTplTokens.Size = New System.Drawing.Size(600, 50)
            Me.flpTplTokens.TabIndex = 9
            Me.flpTplTokens.WrapContents = True

            Me.lblTplBody.Location = New System.Drawing.Point(260, 145)
            Me.lblTplBody.Name = "lblTplBody"
            Me.lblTplBody.Size = New System.Drawing.Size(120, 18)
            Me.lblTplBody.Text = "メッセージ本文:"

            Me.txtTplBody.AcceptsReturn = True
            Me.txtTplBody.Location = New System.Drawing.Point(260, 164)
            Me.txtTplBody.Multiline = True
            Me.txtTplBody.Name = "txtTplBody"
            Me.txtTplBody.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtTplBody.Size = New System.Drawing.Size(596, 142)
            Me.txtTplBody.TabIndex = 10

            '
            ' grpMegaPresets
            '
            Me.grpMegaPresets.Controls.Add(Me.lblDefaultMegaPreset)
            Me.grpMegaPresets.Controls.Add(Me.cmbDefaultMegaPreset)
            Me.grpMegaPresets.Controls.Add(Me.btnAddMegaPreset)
            Me.grpMegaPresets.Controls.Add(Me.btnDeleteMegaPreset)
            Me.grpMegaPresets.Controls.Add(Me.chkMegaPresetDefault)
            Me.grpMegaPresets.Controls.Add(Me.lblMegaPresetName)
            Me.grpMegaPresets.Controls.Add(Me.txtMegaPresetName)
            Me.grpMegaPresets.Controls.Add(Me.lblMegaPresetHint)
            Me.grpMegaPresets.Controls.Add(Me.txtMegaPresetBody)
            Me.grpMegaPresets.Location = New System.Drawing.Point(16, 314)
            Me.grpMegaPresets.Name = "grpMegaPresets"
            Me.grpMegaPresets.Size = New System.Drawing.Size(840, 170)
            Me.grpMegaPresets.TabIndex = 11
            Me.grpMegaPresets.TabStop = False
            Me.grpMegaPresets.Text = "MEGA選択時のコメント設定（全テンプレート共通・作成画面で切替可能）"

            Me.lblDefaultMegaPreset.Location = New System.Drawing.Point(14, 25)
            Me.lblDefaultMegaPreset.Name = "lblDefaultMegaPreset"
            Me.lblDefaultMegaPreset.Size = New System.Drawing.Size(88, 20)
            Me.lblDefaultMegaPreset.Text = "パターン選択:"

            Me.cmbDefaultMegaPreset.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbDefaultMegaPreset.Location = New System.Drawing.Point(106, 22)
            Me.cmbDefaultMegaPreset.Name = "cmbDefaultMegaPreset"
            Me.cmbDefaultMegaPreset.Size = New System.Drawing.Size(220, 23)
            Me.cmbDefaultMegaPreset.TabIndex = 0

            Me.btnAddMegaPreset.Location = New System.Drawing.Point(332, 20)
            Me.btnAddMegaPreset.Name = "btnAddMegaPreset"
            Me.btnAddMegaPreset.Size = New System.Drawing.Size(68, 26)
            Me.btnAddMegaPreset.TabIndex = 1
            Me.btnAddMegaPreset.Text = "+ 追加"

            Me.btnDeleteMegaPreset.Location = New System.Drawing.Point(406, 20)
            Me.btnDeleteMegaPreset.Name = "btnDeleteMegaPreset"
            Me.btnDeleteMegaPreset.Size = New System.Drawing.Size(60, 26)
            Me.btnDeleteMegaPreset.TabIndex = 2
            Me.btnDeleteMegaPreset.Text = "削除"

            Me.chkMegaPresetDefault.AutoSize = True
            Me.chkMegaPresetDefault.Location = New System.Drawing.Point(480, 24)
            Me.chkMegaPresetDefault.Name = "chkMegaPresetDefault"
            Me.chkMegaPresetDefault.Size = New System.Drawing.Size(230, 19)
            Me.chkMegaPresetDefault.TabIndex = 3
            Me.chkMegaPresetDefault.Text = "このパターンを初期選択（既定）にする"

            Me.lblMegaPresetName.Location = New System.Drawing.Point(14, 55)
            Me.lblMegaPresetName.Name = "lblMegaPresetName"
            Me.lblMegaPresetName.Size = New System.Drawing.Size(88, 20)
            Me.lblMegaPresetName.Text = "パターン名:"

            Me.txtMegaPresetName.Location = New System.Drawing.Point(106, 52)
            Me.txtMegaPresetName.Name = "txtMegaPresetName"
            Me.txtMegaPresetName.Size = New System.Drawing.Size(268, 23)
            Me.txtMegaPresetName.TabIndex = 4

            Me.lblMegaPresetHint.ForeColor = System.Drawing.Color.DimGray
            Me.lblMegaPresetHint.Location = New System.Drawing.Point(384, 55)
            Me.lblMegaPresetHint.Name = "lblMegaPresetHint"
            Me.lblMegaPresetHint.Size = New System.Drawing.Size(444, 18)
            Me.lblMegaPresetHint.Text = "※本文に {MEGAコメント} が無い場合は {データリンク} の直下へ自動付与されます。"

            Me.txtMegaPresetBody.AcceptsReturn = True
            Me.txtMegaPresetBody.Location = New System.Drawing.Point(14, 82)
            Me.txtMegaPresetBody.Multiline = True
            Me.txtMegaPresetBody.Name = "txtMegaPresetBody"
            Me.txtMegaPresetBody.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtMegaPresetBody.Size = New System.Drawing.Size(812, 76)
            Me.txtMegaPresetBody.TabIndex = 5

            '
            ' tabAiSettings
            '
            Me.tabAiSettings.BackColor = System.Drawing.Color.White
            Me.tabAiSettings.Controls.Add(Me.grpAiKey)
            Me.tabAiSettings.Controls.Add(Me.grpAiOptions)
            Me.tabAiSettings.Location = New System.Drawing.Point(4, 24)
            Me.tabAiSettings.Name = "tabAiSettings"
            Me.tabAiSettings.Padding = New System.Windows.Forms.Padding(12)
            Me.tabAiSettings.Size = New System.Drawing.Size(876, 496)
            Me.tabAiSettings.TabIndex = 4
            Me.tabAiSettings.Text = "AIキャラ名検索設定"

            Me.grpAiKey.Controls.Add(Me.lblApiKeyStatus)
            Me.grpAiKey.Controls.Add(Me.lblApiKeyInput)
            Me.grpAiKey.Controls.Add(Me.txtGeminiApiKey)
            Me.grpAiKey.Controls.Add(Me.btnSaveApiKey)
            Me.grpAiKey.Controls.Add(Me.btnDeleteApiKey)
            Me.grpAiKey.Location = New System.Drawing.Point(16, 16)
            Me.grpAiKey.Name = "grpAiKey"
            Me.grpAiKey.Size = New System.Drawing.Size(840, 146)
            Me.grpAiKey.TabIndex = 0
            Me.grpAiKey.TabStop = False
            Me.grpAiKey.Text = "Gemini APIキー（DPAPI暗号化保存・PowerShell版と完全互換）"

            Me.lblApiKeyStatus.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.lblApiKeyStatus.Location = New System.Drawing.Point(18, 28)
            Me.lblApiKeyStatus.Name = "lblApiKeyStatus"
            Me.lblApiKeyStatus.Size = New System.Drawing.Size(790, 24)
            Me.lblApiKeyStatus.Text = "状態: 未登録"

            Me.lblApiKeyInput.Location = New System.Drawing.Point(18, 66)
            Me.lblApiKeyInput.Name = "lblApiKeyInput"
            Me.lblApiKeyInput.Size = New System.Drawing.Size(145, 22)
            Me.lblApiKeyInput.Text = "新しいAPIキー:"

            Me.txtGeminiApiKey.Location = New System.Drawing.Point(168, 63)
            Me.txtGeminiApiKey.Name = "txtGeminiApiKey"
            Me.txtGeminiApiKey.Size = New System.Drawing.Size(440, 23)
            Me.txtGeminiApiKey.TabIndex = 0
            Me.txtGeminiApiKey.UseSystemPasswordChar = True

            Me.btnSaveApiKey.Location = New System.Drawing.Point(618, 61)
            Me.btnSaveApiKey.Name = "btnSaveApiKey"
            Me.btnSaveApiKey.Size = New System.Drawing.Size(102, 27)
            Me.btnSaveApiKey.TabIndex = 1
            Me.btnSaveApiKey.Text = "暗号化保存"

            Me.btnDeleteApiKey.Location = New System.Drawing.Point(728, 61)
            Me.btnDeleteApiKey.Name = "btnDeleteApiKey"
            Me.btnDeleteApiKey.Size = New System.Drawing.Size(92, 27)
            Me.btnDeleteApiKey.TabIndex = 2
            Me.btnDeleteApiKey.Text = "キー削除"

            Me.grpAiOptions.Controls.Add(Me.lblAiModel)
            Me.grpAiOptions.Controls.Add(Me.cmbAiModel)
            Me.grpAiOptions.Controls.Add(Me.btnFetchAiModels)
            Me.grpAiOptions.Controls.Add(Me.btnTestAiConnection)
            Me.grpAiOptions.Controls.Add(Me.chkPaidTierConfirmed)
            Me.grpAiOptions.Controls.Add(Me.lblMaxEdge)
            Me.grpAiOptions.Controls.Add(Me.numMaxEdge)
            Me.grpAiOptions.Controls.Add(Me.lblJpegQuality)
            Me.grpAiOptions.Controls.Add(Me.numJpegQuality)
            Me.grpAiOptions.Controls.Add(Me.lblDefaultMaskStyle)
            Me.grpAiOptions.Controls.Add(Me.cmbDefaultMaskStyle)
            Me.grpAiOptions.Controls.Add(Me.lblDefaultOutputFmt)
            Me.grpAiOptions.Controls.Add(Me.cmbDefaultOutputFmt)
            Me.grpAiOptions.Location = New System.Drawing.Point(16, 178)
            Me.grpAiOptions.Name = "grpAiOptions"
            Me.grpAiOptions.Size = New System.Drawing.Size(840, 260)
            Me.grpAiOptions.TabIndex = 1
            Me.grpAiOptions.TabStop = False
            Me.grpAiOptions.Text = "送信画像保護・モデル設定（6層漏洩対策）"

            Me.lblAiModel.Location = New System.Drawing.Point(18, 34)
            Me.lblAiModel.Name = "lblAiModel"
            Me.lblAiModel.Size = New System.Drawing.Size(150, 22)
            Me.lblAiModel.Text = "使用モデル:"
            Me.cmbAiModel.Items.AddRange(New Object() {"gemini-4-hydrogen", "gemini-3.1-flash-lite", "gemini-2.5-flash", "gemini-2.5-pro"})
            Me.cmbAiModel.Location = New System.Drawing.Point(174, 31)
            Me.cmbAiModel.Name = "cmbAiModel"
            Me.cmbAiModel.Size = New System.Drawing.Size(280, 23)
            Me.cmbAiModel.TabIndex = 0

            Me.btnFetchAiModels.Location = New System.Drawing.Point(464, 29)
            Me.btnFetchAiModels.Name = "btnFetchAiModels"
            Me.btnFetchAiModels.Size = New System.Drawing.Size(124, 27)
            Me.btnFetchAiModels.TabIndex = 6
            Me.btnFetchAiModels.Text = "モデル一覧取得"

            Me.btnTestAiConnection.Location = New System.Drawing.Point(596, 29)
            Me.btnTestAiConnection.Name = "btnTestAiConnection"
            Me.btnTestAiConnection.Size = New System.Drawing.Size(102, 27)
            Me.btnTestAiConnection.TabIndex = 7
            Me.btnTestAiConnection.Text = "接続テスト"

            Me.chkPaidTierConfirmed.AutoSize = True
            Me.chkPaidTierConfirmed.Location = New System.Drawing.Point(174, 68)
            Me.chkPaidTierConfirmed.Name = "chkPaidTierConfirmed"
            Me.chkPaidTierConfirmed.Size = New System.Drawing.Size(440, 19)
            Me.chkPaidTierConfirmed.TabIndex = 1
            Me.chkPaidTierConfirmed.Text = "有料枠（学習不使用ポリシー適用アカウント）であることを確認済み"

            Me.lblMaxEdge.Location = New System.Drawing.Point(18, 108)
            Me.lblMaxEdge.Name = "lblMaxEdge"
            Me.lblMaxEdge.Size = New System.Drawing.Size(150, 22)
            Me.lblMaxEdge.Text = "送信画像の最大長辺(px):"
            Me.numMaxEdge.Increment = New Decimal(New Integer() {64, 0, 0, 0})
            Me.numMaxEdge.Location = New System.Drawing.Point(174, 105)
            Me.numMaxEdge.Maximum = New Decimal(New Integer() {1280, 0, 0, 0})
            Me.numMaxEdge.Minimum = New Decimal(New Integer() {320, 0, 0, 0})
            Me.numMaxEdge.Name = "numMaxEdge"
            Me.numMaxEdge.Size = New System.Drawing.Size(100, 23)
            Me.numMaxEdge.TabIndex = 2
            Me.numMaxEdge.Value = New Decimal(New Integer() {640, 0, 0, 0})

            Me.lblJpegQuality.Location = New System.Drawing.Point(310, 108)
            Me.lblJpegQuality.Name = "lblJpegQuality"
            Me.lblJpegQuality.Size = New System.Drawing.Size(110, 22)
            Me.lblJpegQuality.Text = "JPEG品質(40-95):"
            Me.numJpegQuality.Location = New System.Drawing.Point(426, 105)
            Me.numJpegQuality.Maximum = New Decimal(New Integer() {95, 0, 0, 0})
            Me.numJpegQuality.Minimum = New Decimal(New Integer() {40, 0, 0, 0})
            Me.numJpegQuality.Name = "numJpegQuality"
            Me.numJpegQuality.Size = New System.Drawing.Size(80, 23)
            Me.numJpegQuality.TabIndex = 3
            Me.numJpegQuality.Value = New Decimal(New Integer() {75, 0, 0, 0})

            Me.lblDefaultMaskStyle.Location = New System.Drawing.Point(18, 150)
            Me.lblDefaultMaskStyle.Name = "lblDefaultMaskStyle"
            Me.lblDefaultMaskStyle.Size = New System.Drawing.Size(150, 22)
            Me.lblDefaultMaskStyle.Text = "既定の顔マスク方式:"
            Me.cmbDefaultMaskStyle.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbDefaultMaskStyle.Items.AddRange(New Object() {"Black", "Mosaic"})
            Me.cmbDefaultMaskStyle.Location = New System.Drawing.Point(174, 147)
            Me.cmbDefaultMaskStyle.Name = "cmbDefaultMaskStyle"
            Me.cmbDefaultMaskStyle.Size = New System.Drawing.Size(180, 23)
            Me.cmbDefaultMaskStyle.TabIndex = 4

            Me.lblDefaultOutputFmt.Location = New System.Drawing.Point(18, 192)
            Me.lblDefaultOutputFmt.Name = "lblDefaultOutputFmt"
            Me.lblDefaultOutputFmt.Size = New System.Drawing.Size(150, 22)
            Me.lblDefaultOutputFmt.Text = "衣装/キャラ欄の書式:"
            Me.cmbDefaultOutputFmt.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbDefaultOutputFmt.Items.AddRange(New Object() {"CharWithSeries", "CharOnly", "SeriesSlashChar"})
            Me.cmbDefaultOutputFmt.Location = New System.Drawing.Point(174, 189)
            Me.cmbDefaultOutputFmt.Name = "cmbDefaultOutputFmt"
            Me.cmbDefaultOutputFmt.Size = New System.Drawing.Size(220, 23)
            Me.cmbDefaultOutputFmt.TabIndex = 5

            '
            ' tabDatabase
            '
            Me.tabDatabase.BackColor = System.Drawing.Color.White
            Me.tabDatabase.Controls.Add(Me.grpDbStatus)
            Me.tabDatabase.Controls.Add(Me.grpDbActions)
            Me.tabDatabase.Location = New System.Drawing.Point(4, 24)
            Me.tabDatabase.Name = "tabDatabase"
            Me.tabDatabase.Padding = New System.Windows.Forms.Padding(12)
            Me.tabDatabase.Size = New System.Drawing.Size(876, 496)
            Me.tabDatabase.TabIndex = 5
            Me.tabDatabase.Text = "SQLite DB管理"

            Me.grpDbStatus.Controls.Add(Me.txtDbStatusInfo)
            Me.grpDbStatus.Controls.Add(Me.btnRefreshDbStatus)
            Me.grpDbStatus.Location = New System.Drawing.Point(16, 14)
            Me.grpDbStatus.Name = "grpDbStatus"
            Me.grpDbStatus.Size = New System.Drawing.Size(840, 236)
            Me.grpDbStatus.TabIndex = 0
            Me.grpDbStatus.TabStop = False
            Me.grpDbStatus.Text = "ローカル SQLite データベース状態（WALモード / 自動1日1回・7世代バックアップ）"

            Me.txtDbStatusInfo.BackColor = System.Drawing.Color.FromArgb(248, 250, 252)
            Me.txtDbStatusInfo.Font = New System.Drawing.Font("Consolas", 9.0!)
            Me.txtDbStatusInfo.Location = New System.Drawing.Point(16, 26)
            Me.txtDbStatusInfo.Multiline = True
            Me.txtDbStatusInfo.Name = "txtDbStatusInfo"
            Me.txtDbStatusInfo.ReadOnly = True
            Me.txtDbStatusInfo.ScrollBars = System.Windows.Forms.ScrollBars.Vertical
            Me.txtDbStatusInfo.Size = New System.Drawing.Size(808, 160)
            Me.txtDbStatusInfo.TabIndex = 0
            Me.txtDbStatusInfo.Text = "SQLite DB状態を読み込み中..."

            Me.btnRefreshDbStatus.Location = New System.Drawing.Point(684, 194)
            Me.btnRefreshDbStatus.Name = "btnRefreshDbStatus"
            Me.btnRefreshDbStatus.Size = New System.Drawing.Size(140, 30)
            Me.btnRefreshDbStatus.TabIndex = 1
            Me.btnRefreshDbStatus.Text = "状態を再読込"

            Me.grpDbActions.Controls.Add(Me.btnDbManualBackup)
            Me.grpDbActions.Controls.Add(Me.btnDbRestoreBackup)
            Me.grpDbActions.Controls.Add(Me.btnDbRescanAll)
            Me.grpDbActions.Controls.Add(Me.btnDbSyncToExcel)
            Me.grpDbActions.Controls.Add(Me.btnDbOpenBackupFolder)
            Me.grpDbActions.Controls.Add(Me.btnDbOpenModelManager)
            Me.grpDbActions.Controls.Add(Me.lblDbActionHint)
            Me.grpDbActions.Location = New System.Drawing.Point(16, 262)
            Me.grpDbActions.Name = "grpDbActions"
            Me.grpDbActions.Size = New System.Drawing.Size(840, 218)
            Me.grpDbActions.TabIndex = 1
            Me.grpDbActions.TabStop = False
            Me.grpDbActions.Text = "バックアップ・復元・再同期・モデルマスタ管理"

            Me.btnDbManualBackup.BackColor = System.Drawing.Color.FromArgb(239, 246, 255)
            Me.btnDbManualBackup.Location = New System.Drawing.Point(18, 30)
            Me.btnDbManualBackup.Name = "btnDbManualBackup"
            Me.btnDbManualBackup.Size = New System.Drawing.Size(256, 38)
            Me.btnDbManualBackup.TabIndex = 0
            Me.btnDbManualBackup.Text = "手動バックアップを作成"
            Me.btnDbManualBackup.UseVisualStyleBackColor = False

            Me.btnDbRestoreBackup.BackColor = System.Drawing.Color.FromArgb(254, 243, 199)
            Me.btnDbRestoreBackup.Location = New System.Drawing.Point(292, 30)
            Me.btnDbRestoreBackup.Name = "btnDbRestoreBackup"
            Me.btnDbRestoreBackup.Size = New System.Drawing.Size(256, 38)
            Me.btnDbRestoreBackup.TabIndex = 1
            Me.btnDbRestoreBackup.Text = "バックアップから復元..."
            Me.btnDbRestoreBackup.UseVisualStyleBackColor = False

            Me.btnDbOpenBackupFolder.Location = New System.Drawing.Point(566, 30)
            Me.btnDbOpenBackupFolder.Name = "btnDbOpenBackupFolder"
            Me.btnDbOpenBackupFolder.Size = New System.Drawing.Size(256, 38)
            Me.btnDbOpenBackupFolder.TabIndex = 2
            Me.btnDbOpenBackupFolder.Text = "バックアップフォルダを開く"

            Me.btnDbRescanAll.BackColor = System.Drawing.Color.FromArgb(236, 253, 245)
            Me.btnDbRescanAll.Location = New System.Drawing.Point(18, 82)
            Me.btnDbRescanAll.Name = "btnDbRescanAll"
            Me.btnDbRescanAll.Size = New System.Drawing.Size(256, 38)
            Me.btnDbRescanAll.TabIndex = 3
            Me.btnDbRescanAll.Text = "全ルート再スキャン＆DB同期"
            Me.btnDbRescanAll.UseVisualStyleBackColor = False

            Me.btnDbSyncToExcel.BackColor = System.Drawing.Color.FromArgb(236, 253, 245)
            Me.btnDbSyncToExcel.Location = New System.Drawing.Point(292, 82)
            Me.btnDbSyncToExcel.Name = "btnDbSyncToExcel"
            Me.btnDbSyncToExcel.Size = New System.Drawing.Size(256, 38)
            Me.btnDbSyncToExcel.TabIndex = 4
            Me.btnDbSyncToExcel.Text = "SQLite → Excel台帳へ再同期"
            Me.btnDbSyncToExcel.UseVisualStyleBackColor = False

            Me.btnDbOpenModelManager.BackColor = System.Drawing.Color.FromArgb(245, 243, 255)
            Me.btnDbOpenModelManager.Location = New System.Drawing.Point(566, 82)
            Me.btnDbOpenModelManager.Name = "btnDbOpenModelManager"
            Me.btnDbOpenModelManager.Size = New System.Drawing.Size(256, 38)
            Me.btnDbOpenModelManager.TabIndex = 5
            Me.btnDbOpenModelManager.Text = "モデル管理（名寄せ・履歴）を開く"
            Me.btnDbOpenModelManager.UseVisualStyleBackColor = False

            Me.lblDbActionHint.ForeColor = System.Drawing.Color.DimGray
            Me.lblDbActionHint.Location = New System.Drawing.Point(18, 134)
            Me.lblDbActionHint.Name = "lblDbActionHint"
            Me.lblDbActionHint.Size = New System.Drawing.Size(804, 72)
            Me.lblDbActionHint.Text = "・既存の 写真情報.txt / scene.txt / 写真管理一覧.xlsx / JSON ファイルは削除せず保持されます。" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・外付けHDD未接続時の履歴レコードは削除されず未接続フラグで保全されます。" & Global.Microsoft.VisualBasic.ChrW(13) & Global.Microsoft.VisualBasic.ChrW(10) & "・復元時は SQLite 整合性チェック (PRAGMA integrity_check) を実施し、現行DBを事前退避した上で差し替えます。"

            '
            ' pnlBottom
            '
            Me.pnlBottom.BackColor = System.Drawing.Color.FromArgb(241, 245, 249)
            Me.pnlBottom.Controls.Add(Me.lblStatus)
            Me.pnlBottom.Controls.Add(Me.btnSaveAll)
            Me.pnlBottom.Controls.Add(Me.btnClose)
            Me.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlBottom.Location = New System.Drawing.Point(0, 524)
            Me.pnlBottom.Name = "pnlBottom"
            Me.pnlBottom.Size = New System.Drawing.Size(884, 52)
            Me.pnlBottom.TabIndex = 1

            Me.lblStatus.Location = New System.Drawing.Point(16, 16)
            Me.lblStatus.Name = "lblStatus"
            Me.lblStatus.Size = New System.Drawing.Size(560, 22)
            Me.lblStatus.Text = "settings.ini / message_templates.json / ai_character_settings.json は PowerShell版と完全共有です"

            Me.btnSaveAll.BackColor = System.Drawing.Color.FromArgb(37, 99, 235)
            Me.btnSaveAll.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSaveAll.Font = New System.Drawing.Font("Yu Gothic UI", 9.5!, System.Drawing.FontStyle.Bold)
            Me.btnSaveAll.ForeColor = System.Drawing.Color.White
            Me.btnSaveAll.Location = New System.Drawing.Point(626, 10)
            Me.btnSaveAll.Name = "btnSaveAll"
            Me.btnSaveAll.Size = New System.Drawing.Size(140, 32)
            Me.btnSaveAll.TabIndex = 0
            Me.btnSaveAll.Text = "すべて保存"
            Me.btnSaveAll.UseVisualStyleBackColor = False

            Me.btnClose.Location = New System.Drawing.Point(776, 10)
            Me.btnClose.Name = "btnClose"
            Me.btnClose.Size = New System.Drawing.Size(92, 32)
            Me.btnClose.TabIndex = 1
            Me.btnClose.Text = "閉じる"

            '
            ' SettingsForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(884, 576)
            Me.Controls.Add(Me.tabMain)
            Me.Controls.Add(Me.pnlBottom)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!)
            Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.Name = "SettingsForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
            Me.Text = "PhotoTools 設定エディタ（VB.NET版）"

            Me.tabMain.ResumeLayout(False)
            Me.tabPaths.ResumeLayout(False)
            Me.tabPaths.PerformLayout()
            Me.tabPeriodMega.ResumeLayout(False)
            Me.grpPeriods.ResumeLayout(False)
            Me.grpPeriods.PerformLayout()
            Me.grpExtensions.ResumeLayout(False)
            Me.grpExtensions.PerformLayout()
            Me.grpMega.ResumeLayout(False)
            Me.grpMega.PerformLayout()
            Me.tabOsData.ResumeLayout(False)
            Me.grpOsReg.ResumeLayout(False)
            Me.grpDataTools.ResumeLayout(False)
            Me.grpResident.ResumeLayout(False)
            Me.grpResident.PerformLayout()
            Me.tabTemplates.ResumeLayout(False)
            Me.tabTemplates.PerformLayout()
            Me.grpMegaPresets.ResumeLayout(False)
            Me.grpMegaPresets.PerformLayout()
            Me.tabAiSettings.ResumeLayout(False)
            Me.grpAiKey.ResumeLayout(False)
            Me.grpAiKey.PerformLayout()
            Me.grpAiOptions.ResumeLayout(False)
            Me.grpAiOptions.PerformLayout()
            Me.tabDatabase.ResumeLayout(False)
            Me.grpDbStatus.ResumeLayout(False)
            Me.grpDbStatus.PerformLayout()
            Me.grpDbActions.ResumeLayout(False)
            CType(Me.numMaxEdge, System.ComponentModel.ISupportInitialize).EndInit()
            CType(Me.numJpegQuality, System.ComponentModel.ISupportInitialize).EndInit()
            Me.pnlBottom.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents tabMain As System.Windows.Forms.TabControl
        Friend WithEvents tabPaths As System.Windows.Forms.TabPage
        Friend WithEvents lblImportRoot1 As System.Windows.Forms.Label
        Friend WithEvents txtImportRoot1 As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseImport1 As System.Windows.Forms.Button
        Friend WithEvents lblImportRoot2 As System.Windows.Forms.Label
        Friend WithEvents txtImportRoot2 As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseImport2 As System.Windows.Forms.Button
        Friend WithEvents lblRawSaveRoot As System.Windows.Forms.Label
        Friend WithEvents txtRawSaveRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseRaw1 As System.Windows.Forms.Button
        Friend WithEvents lblRawSaveRoot2 As System.Windows.Forms.Label
        Friend WithEvents txtRawSaveRoot2 As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseRaw2 As System.Windows.Forms.Button
        Friend WithEvents lblDevelopedRoot As System.Windows.Forms.Label
        Friend WithEvents txtDevelopedRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseDev As System.Windows.Forms.Button
        Friend WithEvents lblRawArchiveRoot As System.Windows.Forms.Label
        Friend WithEvents txtRawArchiveRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseRawArch As System.Windows.Forms.Button
        Friend WithEvents lblDevArchiveRoot As System.Windows.Forms.Label
        Friend WithEvents txtDevArchiveRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseDevArch As System.Windows.Forms.Button
        Friend WithEvents lblImportArchiveRoot As System.Windows.Forms.Label
        Friend WithEvents txtImportArchiveRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseImportArch As System.Windows.Forms.Button
        Friend WithEvents lblDataDir As System.Windows.Forms.Label
        Friend WithEvents txtDataDir As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseDataDir As System.Windows.Forms.Button
        Friend WithEvents lblExcelPath As System.Windows.Forms.Label
        Friend WithEvents txtExcelPath As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseExcel As System.Windows.Forms.Button
        Friend WithEvents lblDevelopOutputFolder As System.Windows.Forms.Label
        Friend WithEvents txtDevelopOutputFolder As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseDevelopOutput As System.Windows.Forms.Button
        Friend WithEvents lblDevelopOutputHint As System.Windows.Forms.Label
        Friend WithEvents lblLuminarNeoExe As System.Windows.Forms.Label
        Friend WithEvents txtLuminarNeoExe As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseLuminarNeo As System.Windows.Forms.Button
        Friend WithEvents lblLuminarNeoHint As System.Windows.Forms.Label
        Friend WithEvents tabPeriodMega As System.Windows.Forms.TabPage
        Friend WithEvents grpPeriods As System.Windows.Forms.GroupBox
        Friend WithEvents lblQ1 As System.Windows.Forms.Label
        Friend WithEvents txtQ1 As System.Windows.Forms.TextBox
        Friend WithEvents lblQ2 As System.Windows.Forms.Label
        Friend WithEvents txtQ2 As System.Windows.Forms.TextBox
        Friend WithEvents lblQ3 As System.Windows.Forms.Label
        Friend WithEvents txtQ3 As System.Windows.Forms.TextBox
        Friend WithEvents lblQ4 As System.Windows.Forms.Label
        Friend WithEvents txtQ4 As System.Windows.Forms.TextBox
        Friend WithEvents grpExtensions As System.Windows.Forms.GroupBox
        Friend WithEvents lblRawExt As System.Windows.Forms.Label
        Friend WithEvents txtRawExt As System.Windows.Forms.TextBox
        Friend WithEvents lblImgExt As System.Windows.Forms.Label
        Friend WithEvents txtImgExt As System.Windows.Forms.TextBox
        Friend WithEvents grpMega As System.Windows.Forms.GroupBox
        Friend WithEvents lblMegaCmdPath As System.Windows.Forms.Label
        Friend WithEvents txtMegaCmdPath As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseMegaCmd As System.Windows.Forms.Button
        Friend WithEvents lblMegaRemoteRoot As System.Windows.Forms.Label
        Friend WithEvents txtMegaRemoteRoot As System.Windows.Forms.TextBox
        Friend WithEvents lblMegaSyncRoot As System.Windows.Forms.Label
        Friend WithEvents txtMegaSyncRoot As System.Windows.Forms.TextBox
        Friend WithEvents btnBrowseMegaSync As System.Windows.Forms.Button
        Friend WithEvents lblMegaLogPath As System.Windows.Forms.Label
        Friend WithEvents txtMegaLogPath As System.Windows.Forms.TextBox
        Friend WithEvents tabOsData As System.Windows.Forms.TabPage
        Friend WithEvents grpOsReg As System.Windows.Forms.GroupBox
        Friend WithEvents lblOsNote As System.Windows.Forms.Label
        Friend WithEvents btnRegContextMenu As System.Windows.Forms.Button
        Friend WithEvents btnUnregContextMenu As System.Windows.Forms.Button
        Friend WithEvents btnRegProtocol As System.Windows.Forms.Button
        Friend WithEvents btnRegSendTo As System.Windows.Forms.Button
        Friend WithEvents btnRunFirstSetup As System.Windows.Forms.Button
        Friend WithEvents btnUnregAllOs As System.Windows.Forms.Button
        Friend WithEvents btnRemoveLegacyMemo As System.Windows.Forms.Button
        Friend WithEvents chkEnableFolderInfoTip As System.Windows.Forms.CheckBox
        Friend WithEvents btnSyncFolderInfoTips As System.Windows.Forms.Button
        Friend WithEvents lblFolderInfoTipHint As System.Windows.Forms.Label
        Friend WithEvents grpDataTools As System.Windows.Forms.GroupBox
        Friend WithEvents lblIniPathInfo As System.Windows.Forms.Label
        Friend WithEvents btnOpenDataFolder As System.Windows.Forms.Button
        Friend WithEvents btnOpenLogFolder As System.Windows.Forms.Button
        Friend WithEvents btnCleanupLegacyPsFiles As System.Windows.Forms.Button
        Friend WithEvents grpResident As System.Windows.Forms.GroupBox
        Friend WithEvents chkEnableResidentMode As System.Windows.Forms.CheckBox
        Friend WithEvents chkStartWithWindows As System.Windows.Forms.CheckBox
        Friend WithEvents chkShowTrayBalloon As System.Windows.Forms.CheckBox
        Friend WithEvents lblResidentStatus As System.Windows.Forms.Label
        Friend WithEvents tabTemplates As System.Windows.Forms.TabPage
        Friend WithEvents lstTemplates As System.Windows.Forms.ListBox
        Friend WithEvents btnAddTemplate As System.Windows.Forms.Button
        Friend WithEvents btnDupTemplate As System.Windows.Forms.Button
        Friend WithEvents btnDeleteTemplate As System.Windows.Forms.Button
        Friend WithEvents btnRestoreDefaultTemplates As System.Windows.Forms.Button
        Friend WithEvents lblTplName As System.Windows.Forms.Label
        Friend WithEvents txtTplName As System.Windows.Forms.TextBox
        Friend WithEvents lblTplCategory As System.Windows.Forms.Label
        Friend WithEvents cmbTplCategory As System.Windows.Forms.ComboBox
        Friend WithEvents chkTplDefault As System.Windows.Forms.CheckBox
        Friend WithEvents lblTplBody As System.Windows.Forms.Label
        Friend WithEvents flpTplTokens As System.Windows.Forms.FlowLayoutPanel
        Friend WithEvents txtTplBody As System.Windows.Forms.TextBox
        Friend WithEvents btnSaveTemplateItem As System.Windows.Forms.Button
        Friend WithEvents lblTplTokens As System.Windows.Forms.Label
        Friend WithEvents grpMegaPresets As System.Windows.Forms.GroupBox
        Friend WithEvents lblDefaultMegaPreset As System.Windows.Forms.Label
        Friend WithEvents cmbDefaultMegaPreset As System.Windows.Forms.ComboBox
        Friend WithEvents btnAddMegaPreset As System.Windows.Forms.Button
        Friend WithEvents btnDeleteMegaPreset As System.Windows.Forms.Button
        Friend WithEvents chkMegaPresetDefault As System.Windows.Forms.CheckBox
        Friend WithEvents lblMegaPresetName As System.Windows.Forms.Label
        Friend WithEvents txtMegaPresetName As System.Windows.Forms.TextBox
        Friend WithEvents lblMegaPresetHint As System.Windows.Forms.Label
        Friend WithEvents txtMegaPresetBody As System.Windows.Forms.TextBox
        Friend WithEvents tabAiSettings As System.Windows.Forms.TabPage
        Friend WithEvents grpAiKey As System.Windows.Forms.GroupBox
        Friend WithEvents lblApiKeyStatus As System.Windows.Forms.Label
        Friend WithEvents lblApiKeyInput As System.Windows.Forms.Label
        Friend WithEvents txtGeminiApiKey As System.Windows.Forms.TextBox
        Friend WithEvents btnSaveApiKey As System.Windows.Forms.Button
        Friend WithEvents btnDeleteApiKey As System.Windows.Forms.Button
        Friend WithEvents grpAiOptions As System.Windows.Forms.GroupBox
        Friend WithEvents lblAiModel As System.Windows.Forms.Label
        Friend WithEvents cmbAiModel As System.Windows.Forms.ComboBox
        Friend WithEvents btnFetchAiModels As System.Windows.Forms.Button
        Friend WithEvents btnTestAiConnection As System.Windows.Forms.Button
        Friend WithEvents chkPaidTierConfirmed As System.Windows.Forms.CheckBox
        Friend WithEvents lblMaxEdge As System.Windows.Forms.Label
        Friend WithEvents numMaxEdge As System.Windows.Forms.NumericUpDown
        Friend WithEvents lblJpegQuality As System.Windows.Forms.Label
        Friend WithEvents numJpegQuality As System.Windows.Forms.NumericUpDown
        Friend WithEvents lblDefaultMaskStyle As System.Windows.Forms.Label
        Friend WithEvents cmbDefaultMaskStyle As System.Windows.Forms.ComboBox
        Friend WithEvents lblDefaultOutputFmt As System.Windows.Forms.Label
        Friend WithEvents cmbDefaultOutputFmt As System.Windows.Forms.ComboBox
        Friend WithEvents tabDatabase As System.Windows.Forms.TabPage
        Friend WithEvents grpDbStatus As System.Windows.Forms.GroupBox
        Friend WithEvents txtDbStatusInfo As System.Windows.Forms.TextBox
        Friend WithEvents btnRefreshDbStatus As System.Windows.Forms.Button
        Friend WithEvents grpDbActions As System.Windows.Forms.GroupBox
        Friend WithEvents btnDbManualBackup As System.Windows.Forms.Button
        Friend WithEvents btnDbRestoreBackup As System.Windows.Forms.Button
        Friend WithEvents btnDbRescanAll As System.Windows.Forms.Button
        Friend WithEvents btnDbSyncToExcel As System.Windows.Forms.Button
        Friend WithEvents btnDbOpenBackupFolder As System.Windows.Forms.Button
        Friend WithEvents btnDbOpenModelManager As System.Windows.Forms.Button
        Friend WithEvents lblDbActionHint As System.Windows.Forms.Label
        Friend WithEvents pnlBottom As System.Windows.Forms.Panel
        Friend WithEvents lblStatus As System.Windows.Forms.Label
        Friend WithEvents btnSaveAll As System.Windows.Forms.Button
        Friend WithEvents btnClose As System.Windows.Forms.Button
    End Class

End Namespace
