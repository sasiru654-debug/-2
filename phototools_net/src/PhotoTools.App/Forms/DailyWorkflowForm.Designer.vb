Namespace Forms

    <Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
    Partial Class DailyWorkflowForm
        Inherits System.Windows.Forms.Form

        <System.Diagnostics.DebuggerNonUserCode()>
        Protected Overrides Sub Dispose(ByVal disposing As Boolean)
            Try
                If disposing Then
                    If tvFolders IsNot Nothing AndAlso Not tvFolders.IsDisposed Then
                        For Each n As System.Windows.Forms.TreeNode In tvFolders.Nodes
                            n.NodeFont = Nothing
                        Next
                    End If
                    If components IsNot Nothing Then
                        components.Dispose()
                    End If
                End If
            Finally
                MyBase.Dispose(disposing)
                If disposing AndAlso _rootBoldFont IsNot Nothing Then
                    _rootBoldFont.Dispose()
                    _rootBoldFont = Nothing
                End If
            End Try
        End Sub

        Private components As System.ComponentModel.IContainer

        <System.Diagnostics.DebuggerStepThrough()>
        Private Sub InitializeComponent()
            Me.components = New System.ComponentModel.Container()
            Me.pnlHeader = New System.Windows.Forms.Panel()
            Me.lblTitle = New System.Windows.Forms.Label()
            Me.lblDateBadge = New System.Windows.Forms.Label()
            Me.btnOpenMaster = New System.Windows.Forms.Button()
            Me.grpRoots = New System.Windows.Forms.GroupBox()
            Me.lblImpRoot = New System.Windows.Forms.Label()
            Me.txtImpPath = New System.Windows.Forms.TextBox()
            Me.lblRawRoot = New System.Windows.Forms.Label()
            Me.txtRawPath = New System.Windows.Forms.TextBox()
            Me.lblDevRoot = New System.Windows.Forms.Label()
            Me.txtDevPath = New System.Windows.Forms.TextBox()
            Me.grpScene = New System.Windows.Forms.GroupBox()
            Me.lblSceneMode = New System.Windows.Forms.Label()
            Me.rdoPatternA = New System.Windows.Forms.RadioButton()
            Me.rdoPatternB = New System.Windows.Forms.RadioButton()
            Me.lblPatternTarget = New System.Windows.Forms.Label()
            Me.btnAddChildFolder = New System.Windows.Forms.Button()
            Me.lblCategory = New System.Windows.Forms.Label()
            Me.cmbCategory = New System.Windows.Forms.ComboBox()
            Me.lblEventName = New System.Windows.Forms.Label()
            Me.cmbEventName = New System.Windows.Forms.ComboBox()
            Me.btnSaveScene = New System.Windows.Forms.Button()
            Me.grpSteps = New System.Windows.Forms.GroupBox()
            Me.btnStep1 = New System.Windows.Forms.Button()
            Me.btnImportSort = New System.Windows.Forms.Button()
            Me.btnStep2 = New System.Windows.Forms.Button()
            Me.btnLaunchLuminarNeo = New System.Windows.Forms.Button()
            Me.btnStep3 = New System.Windows.Forms.Button()
            Me.btnStep4 = New System.Windows.Forms.Button()
            Me.btnStep5 = New System.Windows.Forms.Button()
            Me.grpTree = New System.Windows.Forms.GroupBox()
            Me.tvFolders = New System.Windows.Forms.TreeView()
            Me.ctxTreeMenu = New System.Windows.Forms.ContextMenuStrip(Me.components)
            Me.mnuCtxEditPhotoInfo = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxPhotoGallery = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxImportSort = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxSendGiga = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxSendPicolin = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxComposeMessage = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxOpenExplorer = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxRenameSub = New System.Windows.Forms.ToolStripMenuItem()
            Me.mnuCtxRenameByPerson = New System.Windows.Forms.ToolStripMenuItem()
            Me.pnlTreeButtons = New System.Windows.Forms.Panel()
            Me.btnEditPhotoInfo = New System.Windows.Forms.Button()
            Me.btnPhotoGallery = New System.Windows.Forms.Button()
            Me.btnSendGiga = New System.Windows.Forms.Button()
            Me.btnSendPicolin = New System.Windows.Forms.Button()
            Me.btnComposeMessage = New System.Windows.Forms.Button()
            Me.btnOpenExplorer = New System.Windows.Forms.Button()
            Me.btnRenameSub = New System.Windows.Forms.Button()
            Me.btnRenameByPerson = New System.Windows.Forms.Button()
            Me.btnReloadTree = New System.Windows.Forms.Button()
            Me.pnlHeader.SuspendLayout()
            Me.grpRoots.SuspendLayout()
            Me.grpScene.SuspendLayout()
            Me.grpSteps.SuspendLayout()
            Me.grpTree.SuspendLayout()
            Me.ctxTreeMenu.SuspendLayout()
            Me.pnlTreeButtons.SuspendLayout()
            Me.SuspendLayout()
            '
            'pnlHeader
            '
            Me.pnlHeader.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.pnlHeader.Controls.Add(Me.btnOpenMaster)
            Me.pnlHeader.Controls.Add(Me.lblDateBadge)
            Me.pnlHeader.Controls.Add(Me.lblTitle)
            Me.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top
            Me.pnlHeader.Location = New System.Drawing.Point(0, 0)
            Me.pnlHeader.Name = "pnlHeader"
            Me.pnlHeader.Size = New System.Drawing.Size(960, 46)
            Me.pnlHeader.TabIndex = 0
            '
            'lblTitle
            '
            Me.lblTitle.AutoSize = True
            Me.lblTitle.Font = New System.Drawing.Font("Yu Gothic UI", 11.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblTitle.ForeColor = System.Drawing.Color.White
            Me.lblTitle.Location = New System.Drawing.Point(14, 12)
            Me.lblTitle.Name = "lblTitle"
            Me.lblTitle.Size = New System.Drawing.Size(265, 20)
            Me.lblTitle.TabIndex = 0
            Me.lblTitle.Text = "日次ワークフロー (Step 1〜7 統括)"
            '
            'lblDateBadge
            '
            Me.lblDateBadge.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblDateBadge.Font = New System.Drawing.Font("Consolas", 10.5!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.lblDateBadge.ForeColor = System.Drawing.Color.White
            Me.lblDateBadge.Location = New System.Drawing.Point(546, 13)
            Me.lblDateBadge.Name = "lblDateBadge"
            Me.lblDateBadge.Size = New System.Drawing.Size(258, 20)
            Me.lblDateBadge.TabIndex = 1
            Me.lblDateBadge.Text = "YYYY_MM_DD"
            Me.lblDateBadge.TextAlign = System.Drawing.ContentAlignment.MiddleRight
            '
            'btnOpenMaster
            '
            Me.btnOpenMaster.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnOpenMaster.BackColor = System.Drawing.Color.FromArgb(CType(CType(30, Byte), Integer), CType(CType(64, Byte), Integer), CType(CType(175, Byte), Integer))
            Me.btnOpenMaster.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(CType(CType(147, Byte), Integer), CType(CType(197, Byte), Integer), CType(CType(253, Byte), Integer))
            Me.btnOpenMaster.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnOpenMaster.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnOpenMaster.ForeColor = System.Drawing.Color.White
            Me.btnOpenMaster.Location = New System.Drawing.Point(814, 8)
            Me.btnOpenMaster.Name = "btnOpenMaster"
            Me.btnOpenMaster.Size = New System.Drawing.Size(132, 30)
            Me.btnOpenMaster.TabIndex = 2
            Me.btnOpenMaster.Text = "マスターを開く"
            Me.btnOpenMaster.UseVisualStyleBackColor = False
            '
            'grpRoots
            '
            Me.grpRoots.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpRoots.Controls.Add(Me.txtDevPath)
            Me.grpRoots.Controls.Add(Me.lblDevRoot)
            Me.grpRoots.Controls.Add(Me.txtRawPath)
            Me.grpRoots.Controls.Add(Me.lblRawRoot)
            Me.grpRoots.Controls.Add(Me.txtImpPath)
            Me.grpRoots.Controls.Add(Me.lblImpRoot)
            Me.grpRoots.Location = New System.Drawing.Point(12, 54)
            Me.grpRoots.Name = "grpRoots"
            Me.grpRoots.Size = New System.Drawing.Size(936, 102)
            Me.grpRoots.TabIndex = 1
            Me.grpRoots.TabStop = False
            Me.grpRoots.Text = "自動紐づけ3ルート"
            '
            'lblImpRoot
            '
            Me.lblImpRoot.Location = New System.Drawing.Point(10, 22)
            Me.lblImpRoot.Name = "lblImpRoot"
            Me.lblImpRoot.Size = New System.Drawing.Size(70, 20)
            Me.lblImpRoot.TabIndex = 0
            Me.lblImpRoot.Text = "取込元 :"
            '
            'txtImpPath
            '
            Me.txtImpPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtImpPath.Location = New System.Drawing.Point(84, 19)
            Me.txtImpPath.Name = "txtImpPath"
            Me.txtImpPath.ReadOnly = True
            Me.txtImpPath.Size = New System.Drawing.Size(838, 23)
            Me.txtImpPath.TabIndex = 1
            '
            'lblRawRoot
            '
            Me.lblRawRoot.Location = New System.Drawing.Point(10, 48)
            Me.lblRawRoot.Name = "lblRawRoot"
            Me.lblRawRoot.Size = New System.Drawing.Size(70, 20)
            Me.lblRawRoot.TabIndex = 2
            Me.lblRawRoot.Text = "RAW :"
            '
            'txtRawPath
            '
            Me.txtRawPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtRawPath.Location = New System.Drawing.Point(84, 45)
            Me.txtRawPath.Name = "txtRawPath"
            Me.txtRawPath.ReadOnly = True
            Me.txtRawPath.Size = New System.Drawing.Size(838, 23)
            Me.txtRawPath.TabIndex = 3
            '
            'lblDevRoot
            '
            Me.lblDevRoot.Location = New System.Drawing.Point(10, 74)
            Me.lblDevRoot.Name = "lblDevRoot"
            Me.lblDevRoot.Size = New System.Drawing.Size(70, 20)
            Me.lblDevRoot.TabIndex = 4
            Me.lblDevRoot.Text = "現像後 :"
            '
            'txtDevPath
            '
            Me.txtDevPath.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.txtDevPath.Location = New System.Drawing.Point(84, 71)
            Me.txtDevPath.Name = "txtDevPath"
            Me.txtDevPath.ReadOnly = True
            Me.txtDevPath.Size = New System.Drawing.Size(838, 23)
            Me.txtDevPath.TabIndex = 5
            '
            'grpScene
            '
            Me.grpScene.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpScene.Controls.Add(Me.btnSaveScene)
            Me.grpScene.Controls.Add(Me.cmbEventName)
            Me.grpScene.Controls.Add(Me.lblEventName)
            Me.grpScene.Controls.Add(Me.cmbCategory)
            Me.grpScene.Controls.Add(Me.lblCategory)
            Me.grpScene.Controls.Add(Me.btnAddChildFolder)
            Me.grpScene.Controls.Add(Me.lblPatternTarget)
            Me.grpScene.Controls.Add(Me.rdoPatternB)
            Me.grpScene.Controls.Add(Me.rdoPatternA)
            Me.grpScene.Controls.Add(Me.lblSceneMode)
            Me.grpScene.Location = New System.Drawing.Point(12, 162)
            Me.grpScene.Name = "grpScene"
            Me.grpScene.Size = New System.Drawing.Size(936, 96)
            Me.grpScene.TabIndex = 2
            Me.grpScene.TabStop = False
            Me.grpScene.Text = "scene.txt 配置・イベント / 併せ / スタジオ / 場所 登録"
            '
            'lblSceneMode
            '
            Me.lblSceneMode.Location = New System.Drawing.Point(10, 24)
            Me.lblSceneMode.Name = "lblSceneMode"
            Me.lblSceneMode.Size = New System.Drawing.Size(52, 20)
            Me.lblSceneMode.TabIndex = 0
            Me.lblSceneMode.Text = "置き場:"
            '
            'rdoPatternA
            '
            Me.rdoPatternA.Checked = True
            Me.rdoPatternA.Location = New System.Drawing.Point(66, 22)
            Me.rdoPatternA.Name = "rdoPatternA"
            Me.rdoPatternA.Size = New System.Drawing.Size(222, 24)
            Me.rdoPatternA.TabIndex = 1
            Me.rdoPatternA.TabStop = True
            Me.rdoPatternA.Text = "日付フォルダ直下 (通常：1日1件)"
            Me.rdoPatternA.UseVisualStyleBackColor = True
            '
            'rdoPatternB
            '
            Me.rdoPatternB.Location = New System.Drawing.Point(294, 22)
            Me.rdoPatternB.Name = "rdoPatternB"
            Me.rdoPatternB.Size = New System.Drawing.Size(204, 24)
            Me.rdoPatternB.TabIndex = 2
            Me.rdoPatternB.Text = "子フォルダ直下 (1日2件以上)"
            Me.rdoPatternB.UseVisualStyleBackColor = True
            '
            'lblPatternTarget
            '
            Me.lblPatternTarget.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.lblPatternTarget.AutoEllipsis = True
            Me.lblPatternTarget.ForeColor = System.Drawing.Color.DimGray
            Me.lblPatternTarget.Location = New System.Drawing.Point(504, 24)
            Me.lblPatternTarget.Name = "lblPatternTarget"
            Me.lblPatternTarget.Size = New System.Drawing.Size(286, 20)
            Me.lblPatternTarget.TabIndex = 3
            Me.lblPatternTarget.Text = "配置先: (読込中)"
            '
            'btnAddChildFolder
            '
            Me.btnAddChildFolder.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnAddChildFolder.Location = New System.Drawing.Point(800, 20)
            Me.btnAddChildFolder.Name = "btnAddChildFolder"
            Me.btnAddChildFolder.Size = New System.Drawing.Size(122, 26)
            Me.btnAddChildFolder.TabIndex = 4
            Me.btnAddChildFolder.Text = "＋子フォルダ作成"
            Me.btnAddChildFolder.UseVisualStyleBackColor = True
            '
            'lblCategory
            '
            Me.lblCategory.Location = New System.Drawing.Point(10, 60)
            Me.lblCategory.Name = "lblCategory"
            Me.lblCategory.Size = New System.Drawing.Size(68, 20)
            Me.lblCategory.TabIndex = 5
            Me.lblCategory.Text = "撮影区分:"
            '
            'cmbCategory
            '
            Me.cmbCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
            Me.cmbCategory.Items.AddRange(New Object() {"イベント", "個撮", "併せ", "スタジオ", "その他"})
            Me.cmbCategory.Location = New System.Drawing.Point(82, 57)
            Me.cmbCategory.Name = "cmbCategory"
            Me.cmbCategory.Size = New System.Drawing.Size(120, 23)
            Me.cmbCategory.TabIndex = 6
            '
            'lblEventName
            '
            Me.lblEventName.Location = New System.Drawing.Point(214, 60)
            Me.lblEventName.Name = "lblEventName"
            Me.lblEventName.Size = New System.Drawing.Size(102, 20)
            Me.lblEventName.TabIndex = 7
            Me.lblEventName.Text = "イベント・場所:"
            '
            'cmbEventName
            '
            Me.cmbEventName.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.cmbEventName.Location = New System.Drawing.Point(320, 57)
            Me.cmbEventName.Name = "cmbEventName"
            Me.cmbEventName.Size = New System.Drawing.Size(470, 23)
            Me.cmbEventName.TabIndex = 8
            '
            'btnSaveScene
            '
            Me.btnSaveScene.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnSaveScene.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnSaveScene.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSaveScene.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSaveScene.ForeColor = System.Drawing.Color.White
            Me.btnSaveScene.Location = New System.Drawing.Point(800, 55)
            Me.btnSaveScene.Name = "btnSaveScene"
            Me.btnSaveScene.Size = New System.Drawing.Size(122, 28)
            Me.btnSaveScene.TabIndex = 9
            Me.btnSaveScene.Text = "scene.txt 保存"
            Me.btnSaveScene.UseVisualStyleBackColor = False
            '
            'grpSteps
            '
            Me.grpSteps.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpSteps.Controls.Add(Me.btnStep5)
            Me.grpSteps.Controls.Add(Me.btnStep4)
            Me.grpSteps.Controls.Add(Me.btnStep3)
            Me.grpSteps.Controls.Add(Me.btnLaunchLuminarNeo)
            Me.grpSteps.Controls.Add(Me.btnStep2)
            Me.grpSteps.Controls.Add(Me.btnImportSort)
            Me.grpSteps.Controls.Add(Me.btnStep1)
            Me.grpSteps.Location = New System.Drawing.Point(12, 264)
            Me.grpSteps.Name = "grpSteps"
            Me.grpSteps.Size = New System.Drawing.Size(936, 66)
            Me.grpSteps.TabIndex = 3
            Me.grpSteps.TabStop = False
            Me.grpSteps.Text = "ワークフロー実行 (Step 1 〜 Step 7)"
            '
            'btnStep1
            '
            Me.btnStep1.Location = New System.Drawing.Point(10, 22)
            Me.btnStep1.Name = "btnStep1"
            Me.btnStep1.Size = New System.Drawing.Size(107, 34)
            Me.btnStep1.TabIndex = 0
            Me.btnStep1.Text = "Step1: 連番作成"
            Me.btnStep1.UseVisualStyleBackColor = True
            '
            'btnImportSort
            '
            Me.btnImportSort.BackColor = System.Drawing.Color.FromArgb(CType(CType(2, Byte), Integer), CType(CType(132, Byte), Integer), CType(CType(199, Byte), Integer))
            Me.btnImportSort.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnImportSort.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnImportSort.ForeColor = System.Drawing.Color.White
            Me.btnImportSort.Location = New System.Drawing.Point(122, 22)
            Me.btnImportSort.Name = "btnImportSort"
            Me.btnImportSort.Size = New System.Drawing.Size(115, 34)
            Me.btnImportSort.TabIndex = 1
            Me.btnImportSort.Text = "Step2: 仕分け支援"
            Me.btnImportSort.UseVisualStyleBackColor = False
            '
            'btnStep2
            '
            Me.btnStep2.Location = New System.Drawing.Point(242, 22)
            Me.btnStep2.Name = "btnStep2"
            Me.btnStep2.Size = New System.Drawing.Size(134, 34)
            Me.btnStep2.TabIndex = 2
            Me.btnStep2.Text = "Step3: RAW移動・複製"
            Me.btnStep2.UseVisualStyleBackColor = True
            '
            'btnLaunchLuminarNeo
            '
            Me.btnLaunchLuminarNeo.BackColor = System.Drawing.Color.FromArgb(CType(CType(67, Byte), Integer), CType(CType(56, Byte), Integer), CType(CType(202, Byte), Integer))
            Me.btnLaunchLuminarNeo.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnLaunchLuminarNeo.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnLaunchLuminarNeo.ForeColor = System.Drawing.Color.White
            Me.btnLaunchLuminarNeo.Location = New System.Drawing.Point(381, 22)
            Me.btnLaunchLuminarNeo.Name = "btnLaunchLuminarNeo"
            Me.btnLaunchLuminarNeo.Size = New System.Drawing.Size(136, 34)
            Me.btnLaunchLuminarNeo.TabIndex = 3
            Me.btnLaunchLuminarNeo.Text = "Step4: 現像(Luminar)"
            Me.btnLaunchLuminarNeo.UseVisualStyleBackColor = False
            '
            'btnStep3
            '
            Me.btnStep3.BackColor = System.Drawing.Color.AliceBlue
            Me.btnStep3.Location = New System.Drawing.Point(522, 22)
            Me.btnStep3.Name = "btnStep3"
            Me.btnStep3.Size = New System.Drawing.Size(134, 34)
            Me.btnStep3.TabIndex = 4
            Me.btnStep3.Text = "Step5: JPEG振分・監視"
            Me.btnStep3.UseVisualStyleBackColor = False
            '
            'btnStep4
            '
            Me.btnStep4.Location = New System.Drawing.Point(661, 22)
            Me.btnStep4.Name = "btnStep4"
            Me.btnStep4.Size = New System.Drawing.Size(136, 34)
            Me.btnStep4.TabIndex = 5
            Me.btnStep4.Text = "Step6: 現像比較・削除"
            Me.btnStep4.UseVisualStyleBackColor = True
            '
            'btnStep5
            '
            Me.btnStep5.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnStep5.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnStep5.ForeColor = System.Drawing.Color.White
            Me.btnStep5.Location = New System.Drawing.Point(802, 22)
            Me.btnStep5.Name = "btnStep5"
            Me.btnStep5.Size = New System.Drawing.Size(124, 34)
            Me.btnStep5.TabIndex = 6
            Me.btnStep5.Text = "Step7: アーカイブ移動"
            Me.btnStep5.UseVisualStyleBackColor = False
            '
            'grpTree
            '
            Me.grpTree.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.grpTree.Controls.Add(Me.tvFolders)
            Me.grpTree.Controls.Add(Me.pnlTreeButtons)
            Me.grpTree.Location = New System.Drawing.Point(12, 336)
            Me.grpTree.Name = "grpTree"
            Me.grpTree.Size = New System.Drawing.Size(936, 314)
            Me.grpTree.TabIndex = 4
            Me.grpTree.TabStop = False
            Me.grpTree.Text = "開いている日付以下の統合フォルダ構成（ダブルクリックで被写体プロパティを開く／1日1人の場合は日付フォルダ自体も設定可）"
            '
            'tvFolders
            '
            Me.tvFolders.BackColor = System.Drawing.Color.White
            Me.tvFolders.ContextMenuStrip = Me.ctxTreeMenu
            Me.tvFolders.Dock = System.Windows.Forms.DockStyle.Fill
            Me.tvFolders.FullRowSelect = True
            Me.tvFolders.HideSelection = False
            Me.tvFolders.ItemHeight = 22
            Me.tvFolders.Location = New System.Drawing.Point(3, 19)
            Me.tvFolders.Name = "tvFolders"
            Me.tvFolders.ShowLines = True
            Me.tvFolders.ShowPlusMinus = True
            Me.tvFolders.ShowRootLines = True
            Me.tvFolders.Size = New System.Drawing.Size(930, 258)
            Me.tvFolders.TabIndex = 0
            '
            'ctxTreeMenu
            '
            Me.ctxTreeMenu.Items.AddRange(New System.Windows.Forms.ToolStripItem() {Me.mnuCtxEditPhotoInfo, Me.mnuCtxPhotoGallery, Me.mnuCtxImportSort, Me.mnuCtxSendGiga, Me.mnuCtxSendPicolin, Me.mnuCtxComposeMessage, Me.mnuCtxOpenExplorer, Me.mnuCtxRenameSub, Me.mnuCtxRenameByPerson})
            Me.ctxTreeMenu.Name = "ctxTreeMenu"
            Me.ctxTreeMenu.Size = New System.Drawing.Size(316, 202)
            '
            'mnuCtxEditPhotoInfo
            '
            Me.mnuCtxEditPhotoInfo.Name = "mnuCtxEditPhotoInfo"
            Me.mnuCtxEditPhotoInfo.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxEditPhotoInfo.Text = "被写体プロパティを開く"
            '
            'mnuCtxPhotoGallery
            '
            Me.mnuCtxPhotoGallery.Name = "mnuCtxPhotoGallery"
            Me.mnuCtxPhotoGallery.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxPhotoGallery.Text = "写真をサムネイル一覧で見る"
            '
            'mnuCtxImportSort
            '
            Me.mnuCtxImportSort.Name = "mnuCtxImportSort"
            Me.mnuCtxImportSort.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxImportSort.Text = "取込後写真を仕分け支援で整理する"
            '
            'mnuCtxSendGiga
            '
            Me.mnuCtxSendGiga.Name = "mnuCtxSendGiga"
            Me.mnuCtxSendGiga.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxSendGiga.Text = "ギガファイル便で送る"
            '
            'mnuCtxSendPicolin
            '
            Me.mnuCtxSendPicolin.Name = "mnuCtxSendPicolin"
            Me.mnuCtxSendPicolin.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxSendPicolin.Text = "Picolin連携・URL自動取込"
            '
            'mnuCtxComposeMessage
            '
            Me.mnuCtxComposeMessage.Name = "mnuCtxComposeMessage"
            Me.mnuCtxComposeMessage.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxComposeMessage.Text = "メッセージ作成（同一Xアカウントまとめ可）"
            '
            'mnuCtxOpenExplorer
            '
            Me.mnuCtxOpenExplorer.Name = "mnuCtxOpenExplorer"
            Me.mnuCtxOpenExplorer.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxOpenExplorer.Text = "フォルダをエクスプローラーで開く"
            '
            'mnuCtxRenameSub
            '
            Me.mnuCtxRenameSub.Name = "mnuCtxRenameSub"
            Me.mnuCtxRenameSub.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxRenameSub.Text = "子・孫フォルダ名を手動変更（3ルート一括同期）"
            '
            'mnuCtxRenameByPerson
            '
            Me.mnuCtxRenameByPerson.Name = "mnuCtxRenameByPerson"
            Me.mnuCtxRenameByPerson.Size = New System.Drawing.Size(315, 22)
            Me.mnuCtxRenameByPerson.Text = "名前/キャラでフォルダ名変更（3ルート連動）"
            '
            'pnlTreeButtons
            '
            Me.pnlTreeButtons.Controls.Add(Me.btnReloadTree)
            Me.pnlTreeButtons.Controls.Add(Me.btnRenameByPerson)
            Me.pnlTreeButtons.Controls.Add(Me.btnRenameSub)
            Me.pnlTreeButtons.Controls.Add(Me.btnOpenExplorer)
            Me.pnlTreeButtons.Controls.Add(Me.btnComposeMessage)
            Me.pnlTreeButtons.Controls.Add(Me.btnSendPicolin)
            Me.pnlTreeButtons.Controls.Add(Me.btnSendGiga)
            Me.pnlTreeButtons.Controls.Add(Me.btnPhotoGallery)
            Me.pnlTreeButtons.Controls.Add(Me.btnEditPhotoInfo)
            Me.pnlTreeButtons.Dock = System.Windows.Forms.DockStyle.Bottom
            Me.pnlTreeButtons.Location = New System.Drawing.Point(3, 277)
            Me.pnlTreeButtons.Name = "pnlTreeButtons"
            Me.pnlTreeButtons.Size = New System.Drawing.Size(930, 50)
            Me.pnlTreeButtons.TabIndex = 1
            '
            'btnEditPhotoInfo
            '
            Me.btnEditPhotoInfo.Location = New System.Drawing.Point(6, 8)
            Me.btnEditPhotoInfo.Name = "btnEditPhotoInfo"
            Me.btnEditPhotoInfo.Size = New System.Drawing.Size(104, 34)
            Me.btnEditPhotoInfo.TabIndex = 0
            Me.btnEditPhotoInfo.Text = "被写体プロパティ"
            Me.btnEditPhotoInfo.UseVisualStyleBackColor = True
            '
            'btnPhotoGallery
            '
            Me.btnPhotoGallery.BackColor = System.Drawing.Color.FromArgb(CType(CType(51, Byte), Integer), CType(CType(65, Byte), Integer), CType(CType(85, Byte), Integer))
            Me.btnPhotoGallery.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnPhotoGallery.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnPhotoGallery.ForeColor = System.Drawing.Color.White
            Me.btnPhotoGallery.Location = New System.Drawing.Point(114, 8)
            Me.btnPhotoGallery.Name = "btnPhotoGallery"
            Me.btnPhotoGallery.Size = New System.Drawing.Size(68, 34)
            Me.btnPhotoGallery.TabIndex = 1
            Me.btnPhotoGallery.Text = "写真一覧"
            Me.btnPhotoGallery.UseVisualStyleBackColor = False
            '
            'btnSendGiga
            '
            Me.btnSendGiga.BackColor = System.Drawing.Color.FromArgb(CType(CType(26, Byte), Integer), CType(CType(115, Byte), Integer), CType(CType(232, Byte), Integer))
            Me.btnSendGiga.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSendGiga.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSendGiga.ForeColor = System.Drawing.Color.White
            Me.btnSendGiga.Location = New System.Drawing.Point(186, 8)
            Me.btnSendGiga.Name = "btnSendGiga"
            Me.btnSendGiga.Size = New System.Drawing.Size(100, 34)
            Me.btnSendGiga.TabIndex = 2
            Me.btnSendGiga.Text = "ギガファイル便"
            Me.btnSendGiga.UseVisualStyleBackColor = False
            '
            'btnSendPicolin
            '
            Me.btnSendPicolin.BackColor = System.Drawing.Color.FromArgb(CType(CType(13, Byte), Integer), CType(CType(148, Byte), Integer), CType(CType(136, Byte), Integer))
            Me.btnSendPicolin.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnSendPicolin.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnSendPicolin.ForeColor = System.Drawing.Color.White
            Me.btnSendPicolin.Location = New System.Drawing.Point(290, 8)
            Me.btnSendPicolin.Name = "btnSendPicolin"
            Me.btnSendPicolin.Size = New System.Drawing.Size(92, 34)
            Me.btnSendPicolin.TabIndex = 3
            Me.btnSendPicolin.Text = "Picolin連携"
            Me.btnSendPicolin.UseVisualStyleBackColor = False
            '
            'btnComposeMessage
            '
            Me.btnComposeMessage.BackColor = System.Drawing.Color.FromArgb(CType(CType(15, Byte), Integer), CType(CType(118, Byte), Integer), CType(CType(110, Byte), Integer))
            Me.btnComposeMessage.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnComposeMessage.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnComposeMessage.ForeColor = System.Drawing.Color.White
            Me.btnComposeMessage.Location = New System.Drawing.Point(386, 8)
            Me.btnComposeMessage.Name = "btnComposeMessage"
            Me.btnComposeMessage.Size = New System.Drawing.Size(112, 34)
            Me.btnComposeMessage.TabIndex = 4
            Me.btnComposeMessage.Text = "メッセージ作成"
            Me.btnComposeMessage.UseVisualStyleBackColor = False
            '
            'btnOpenExplorer
            '
            Me.btnOpenExplorer.Location = New System.Drawing.Point(502, 8)
            Me.btnOpenExplorer.Name = "btnOpenExplorer"
            Me.btnOpenExplorer.Size = New System.Drawing.Size(96, 34)
            Me.btnOpenExplorer.TabIndex = 5
            Me.btnOpenExplorer.Text = "フォルダを開く"
            Me.btnOpenExplorer.UseVisualStyleBackColor = True
            '
            'btnRenameSub
            '
            Me.btnRenameSub.Location = New System.Drawing.Point(602, 8)
            Me.btnRenameSub.Name = "btnRenameSub"
            Me.btnRenameSub.Size = New System.Drawing.Size(110, 34)
            Me.btnRenameSub.TabIndex = 6
            Me.btnRenameSub.Text = "手動フォルダ変更"
            Me.btnRenameSub.UseVisualStyleBackColor = True
            '
            'btnRenameByPerson
            '
            Me.btnRenameByPerson.BackColor = System.Drawing.Color.FromArgb(CType(CType(79, Byte), Integer), CType(CType(70, Byte), Integer), CType(CType(229, Byte), Integer))
            Me.btnRenameByPerson.FlatStyle = System.Windows.Forms.FlatStyle.Flat
            Me.btnRenameByPerson.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point)
            Me.btnRenameByPerson.ForeColor = System.Drawing.Color.White
            Me.btnRenameByPerson.Location = New System.Drawing.Point(716, 8)
            Me.btnRenameByPerson.Name = "btnRenameByPerson"
            Me.btnRenameByPerson.Size = New System.Drawing.Size(144, 34)
            Me.btnRenameByPerson.TabIndex = 7
            Me.btnRenameByPerson.Text = "名前/キャラ変更(3同期)"
            Me.btnRenameByPerson.UseVisualStyleBackColor = False
            '
            'btnReloadTree
            '
            Me.btnReloadTree.Anchor = CType((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
            Me.btnReloadTree.Location = New System.Drawing.Point(864, 8)
            Me.btnReloadTree.Name = "btnReloadTree"
            Me.btnReloadTree.Size = New System.Drawing.Size(60, 34)
            Me.btnReloadTree.TabIndex = 8
            Me.btnReloadTree.Text = "再読込"
            Me.btnReloadTree.UseVisualStyleBackColor = True
            '
            'DailyWorkflowForm
            '
            Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
            Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
            Me.ClientSize = New System.Drawing.Size(960, 690)
            Me.Controls.Add(Me.grpTree)
            Me.Controls.Add(Me.grpSteps)
            Me.Controls.Add(Me.grpScene)
            Me.Controls.Add(Me.grpRoots)
            Me.Controls.Add(Me.pnlHeader)
            Me.Font = New System.Drawing.Font("Yu Gothic UI", 9.0!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point)
            Me.MinimumSize = New System.Drawing.Size(960, 620)
            Me.Name = "DailyWorkflowForm"
            Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
            Me.Text = "日次ワークフロー (PhotoTools VB.NET)"
            Me.pnlHeader.ResumeLayout(False)
            Me.pnlHeader.PerformLayout()
            Me.grpRoots.ResumeLayout(False)
            Me.grpRoots.PerformLayout()
            Me.grpScene.ResumeLayout(False)
            Me.grpSteps.ResumeLayout(False)
            Me.grpTree.ResumeLayout(False)
            Me.ctxTreeMenu.ResumeLayout(False)
            Me.pnlTreeButtons.ResumeLayout(False)
            Me.ResumeLayout(False)
        End Sub

        Friend WithEvents pnlHeader As System.Windows.Forms.Panel
        Friend WithEvents lblTitle As System.Windows.Forms.Label
        Friend WithEvents lblDateBadge As System.Windows.Forms.Label
        Friend WithEvents btnOpenMaster As System.Windows.Forms.Button
        Friend WithEvents grpRoots As System.Windows.Forms.GroupBox
        Friend WithEvents lblImpRoot As System.Windows.Forms.Label
        Friend WithEvents txtImpPath As System.Windows.Forms.TextBox
        Friend WithEvents lblRawRoot As System.Windows.Forms.Label
        Friend WithEvents txtRawPath As System.Windows.Forms.TextBox
        Friend WithEvents lblDevRoot As System.Windows.Forms.Label
        Friend WithEvents txtDevPath As System.Windows.Forms.TextBox
        Friend WithEvents grpScene As System.Windows.Forms.GroupBox
        Friend WithEvents lblSceneMode As System.Windows.Forms.Label
        Friend WithEvents rdoPatternA As System.Windows.Forms.RadioButton
        Friend WithEvents rdoPatternB As System.Windows.Forms.RadioButton
        Friend WithEvents lblPatternTarget As System.Windows.Forms.Label
        Friend WithEvents btnAddChildFolder As System.Windows.Forms.Button
        Friend WithEvents lblCategory As System.Windows.Forms.Label
        Friend WithEvents cmbCategory As System.Windows.Forms.ComboBox
        Friend WithEvents lblEventName As System.Windows.Forms.Label
        Friend WithEvents cmbEventName As System.Windows.Forms.ComboBox
        Friend WithEvents btnSaveScene As System.Windows.Forms.Button
        Friend WithEvents grpSteps As System.Windows.Forms.GroupBox
        Friend WithEvents btnStep1 As System.Windows.Forms.Button
        Friend WithEvents btnImportSort As System.Windows.Forms.Button
        Friend WithEvents btnStep2 As System.Windows.Forms.Button
        Friend WithEvents btnLaunchLuminarNeo As System.Windows.Forms.Button
        Friend WithEvents btnStep3 As System.Windows.Forms.Button
        Friend WithEvents btnStep4 As System.Windows.Forms.Button
        Friend WithEvents btnStep5 As System.Windows.Forms.Button
        Friend WithEvents grpTree As System.Windows.Forms.GroupBox
        Friend WithEvents tvFolders As System.Windows.Forms.TreeView
        Friend WithEvents ctxTreeMenu As System.Windows.Forms.ContextMenuStrip
        Friend WithEvents mnuCtxEditPhotoInfo As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxPhotoGallery As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxImportSort As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxSendGiga As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxSendPicolin As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxComposeMessage As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxOpenExplorer As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxRenameSub As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents mnuCtxRenameByPerson As System.Windows.Forms.ToolStripMenuItem
        Friend WithEvents pnlTreeButtons As System.Windows.Forms.Panel
        Friend WithEvents btnEditPhotoInfo As System.Windows.Forms.Button
        Friend WithEvents btnPhotoGallery As System.Windows.Forms.Button
        Friend WithEvents btnSendGiga As System.Windows.Forms.Button
        Friend WithEvents btnSendPicolin As System.Windows.Forms.Button
        Friend WithEvents btnComposeMessage As System.Windows.Forms.Button
        Friend WithEvents btnOpenExplorer As System.Windows.Forms.Button
        Friend WithEvents btnRenameSub As System.Windows.Forms.Button
        Friend WithEvents btnRenameByPerson As System.Windows.Forms.Button
        Friend WithEvents btnReloadTree As System.Windows.Forms.Button

    End Class

End Namespace
