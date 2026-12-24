Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 DailyWorkflowForm.vb
'   撮影日単位の日次作業ハブ画面。撮影シーン編集、Step1〜7のワークフロー実行、フォルダツリー管理、被写体プロパティ／送付作成への連携を提供する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 撮影日単位の日次作業ハブ画面。撮影シーン編集、Step1〜7のワークフロー実行、フォルダツリー管理、被写体プロパティ／送付作成への連携を提供する。
    ''' </summary>
    Public Class DailyWorkflowForm

        ''' <summary>
        ''' フォルダツリー・ツリーノード・Meta（TreeNodeMeta）を表すクラス。
        ''' </summary>
        Private Class TreeNodeMeta
            Public Property FolderPath As String = ""
            Public Property RelSubPath As String = ""
            Public Property TopChildRel As String = ""
            Public Property IsDateRoot As Boolean = False
            Public Property IsPersonNode As Boolean = False
            Public Property PersonIndex As Integer = -1
        End Class

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _initialPath As String
        Private _pair As FolderPair
        Private _currentStage As PhotoStage = PhotoStage.Working
        Private _rootBoldFont As Font
        Private _isUpdatingSceneUi As Boolean = False
        Private _selectedChildSceneRel As String = ""
        Private _mnuCtxCopyImportMega As ToolStripMenuItem
        Private _pnlMegaStatusBar As Panel
        Private _lblMegaStatusBar As Label
        Private _btnOpenPhotoStats As Button

        ''' <summary>
        ''' DailyWorkflowForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _initialPath = ""
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' DailyWorkflowForm のインスタンスを初期化する（引数: targetPath、cfg）。
        ''' </summary>
        Public Sub New(targetPath As String, cfg As AppConfig)
            _cfg = If(cfg, ConfigService.Load())
            _initialPath = If(targetPath, "")
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' DailyWorkflowForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub DailyWorkflowForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            InitializeExtraWorkflowUi()
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg.IsMegaEnabled Then
                AddHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
                UpdateMegaQueueStatusLabel(MegaBackgroundQueueService.GetCurrentStatus())
            End If

            cmbCategory.SelectedIndex = 0
            UpdateSceneCategoryLabel()
            LoadSceneHistoryToCombo()

            ResolveRoots()
            AppWindowManager.UpdateWorkflowRegistrationKey(Me)
            LoadScene()
            ReloadTree()
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg.IsMegaEnabled Then
                EnqueueCurrentDateDevFoldersForMega()
            End If
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 追加・ワークフロー・UIについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeExtraWorkflowUi()
            Dim showMega As Boolean = (_cfg Is Nothing OrElse _cfg.IsMegaEnabled)
            If ctxTreeMenu IsNot Nothing AndAlso _mnuCtxCopyImportMega Is Nothing Then
                _mnuCtxCopyImportMega = New ToolStripMenuItem("取込後MEGAリンク取得（コピーのみ・非保存）") With {
                    .Visible = showMega
                }
                AddHandler _mnuCtxCopyImportMega.Click, AddressOf OnCtxCopyImportMegaClick
                Dim insertIdx As Integer = ctxTreeMenu.Items.IndexOf(mnuCtxComposeMessage)
                If insertIdx >= 0 Then
                    ctxTreeMenu.Items.Insert(insertIdx + 1, _mnuCtxCopyImportMega)
                Else
                    ctxTreeMenu.Items.Add(_mnuCtxCopyImportMega)
                End If
            ElseIf _mnuCtxCopyImportMega IsNot Nothing Then
                _mnuCtxCopyImportMega.Visible = showMega
            End If

            If _pnlMegaStatusBar Is Nothing Then
                _pnlMegaStatusBar = New Panel() With {
                    .Dock = DockStyle.Bottom,
                    .Height = 26,
                    .BackColor = Color.FromArgb(241, 245, 249),
                    .Padding = New Padding(12, 0, 12, 0),
                    .Visible = showMega
                }
                _lblMegaStatusBar = New Label() With {
                    .Dock = DockStyle.Fill,
                    .AutoSize = False,
                    .AutoEllipsis = True,
                    .TextAlign = ContentAlignment.MiddleLeft,
                    .ForeColor = Color.FromArgb(71, 85, 105),
                    .Font = New Font("Yu Gothic UI", 8.5F),
                    .Text = ""
                }
                _pnlMegaStatusBar.Controls.Add(_lblMegaStatusBar)
                Me.Controls.Add(_pnlMegaStatusBar)
                _pnlMegaStatusBar.BringToFront()

                ' grpTree の下端が下部ステータスバーに重ならないよう DPI に応じて確実に余白を確保
                If showMega AndAlso grpTree IsNot Nothing Then
                    Dim maxTreeBottom As Integer = Me.ClientSize.Height - _pnlMegaStatusBar.Height - 10
                    If grpTree.Bottom > maxTreeBottom Then
                        grpTree.Height = Math.Max(180, maxTreeBottom - grpTree.Top)
                    End If
                End If
            Else
                _pnlMegaStatusBar.Visible = showMega
            End If

            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicWorkflow)
            If pnlHeader IsNot Nothing AndAlso btnOpenMaster IsNot Nothing Then
                Dim btnHelp As Button = TryCast(pnlHeader.Controls("btnContextHelp"), Button)
                If btnHelp Is Nothing Then
                    btnHelp = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicWorkflow, "? ヘルプ", 84, 30, darkTheme:=True)
                    btnHelp.Name = "btnContextHelp"
                    btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                    btnHelp.Location = New System.Drawing.Point(btnOpenMaster.Left - 92, btnOpenMaster.Top)
                    pnlHeader.Controls.Add(btnHelp)
                End If

                Dim showPhotoStats As Boolean = (_cfg IsNot Nothing AndAlso _cfg.IsPhotoStatsEnabled)
                If _btnOpenPhotoStats Is Nothing Then
                    _btnOpenPhotoStats = New Button() With {
                        .Name = "btnOpenPhotoStats",
                        .Text = "撮影データ分析",
                        .Size = New Size(108, 30),
                        .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
                        .Location = New Point(btnHelp.Left - 116, btnOpenMaster.Top),
                        .BackColor = Color.FromArgb(14, 116, 144),
                        .ForeColor = Color.White,
                        .FlatStyle = FlatStyle.Flat,
                        .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold),
                        .UseVisualStyleBackColor = False,
                        .Visible = showPhotoStats
                    }
                    AddHandler _btnOpenPhotoStats.Click, AddressOf OnOpenPhotoStatsClick
                    pnlHeader.Controls.Add(_btnOpenPhotoStats)
                Else
                    _btnOpenPhotoStats.Location = New Point(btnHelp.Left - 116, btnOpenMaster.Top)
                    _btnOpenPhotoStats.Visible = showPhotoStats
                End If

                If lblDateBadge IsNot Nothing Then
                    Dim rightAnchorX As Integer = If(showPhotoStats, _btnOpenPhotoStats.Left - 10, btnHelp.Left - 10)
                    lblDateBadge.Left = Math.Max(260, rightAnchorX - lblDateBadge.Width)
                End If
            End If
        End Sub

        Private Sub OnOpenPhotoStatsClick(sender As Object, e As EventArgs)
            If _cfg Is Nothing OrElse Not _cfg.IsPhotoStatsEnabled Then Return
            Try
                Dim dateKey As String = If(_pair IsNot Nothing, _pair.DateFolderName, "")
                Dim frm As New PhotoStatsForm(_cfg, dateKey)
                frm.Show(Me)
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "OnOpenPhotoStatsClick")
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "撮影データ分析エラー", "撮影データ分析画面を開けませんでした。", ex, "DailyWorkflowForm.OnOpenPhotoStatsClick")
            End Try
        End Sub

        ''' <summary>
        ''' MEGA・キュー・ステータス・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnMegaQueueStatusChanged(snapshot As MegaQueueStatusSnapshot)
            If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
            Try
                BeginInvoke(New Action(Sub() UpdateMegaQueueStatusLabel(snapshot)))
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' MEGA・キュー・ステータス・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateMegaQueueStatusLabel(snapshot As MegaQueueStatusSnapshot)
            If _lblMegaStatusBar Is Nothing OrElse IsDisposed Then Return
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
            Dim text As String = If(snapshot IsNot Nothing, snapshot.SummaryText, "")
            _lblMegaStatusBar.Text = If(String.IsNullOrWhiteSpace(text), "MEGA自動取得: 待機中（実ファイルありの未取得フォルダを余裕時に自動補完）", text)
        End Sub

        ''' <summary>
        ''' 現在選択中・撮影日・現像後・Folders・MEGAについてバックグラウンド処理キューへ登録する。
        ''' </summary>
        Private Sub EnqueueCurrentDateDevFoldersForMega()
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _pair Is Nothing OrElse _cfg Is Nothing OrElse Not _cfg.IsMegaEnabled Then Return
            Dim devDir As String = If(_cfg.EnableDevelopWorkflow, _pair.DevFolder, _pair.ImportFolder)
            Dim cfgRef As AppConfig = _cfg
            If String.IsNullOrWhiteSpace(devDir) Then Return
            System.Threading.Tasks.Task.Run(Sub()
                                                Try
                                                    If Directory.Exists(devDir) Then
                                                        MegaBackgroundQueueService.EnqueueDateFolderLeafChildren(devDir, cfgRef)
                                                    End If
                                                Catch
                                                End Try
                                            End Sub)
        End Sub

        ''' <summary>
        ''' Navigation・撮影日・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetNavigationDateKey() As String
            If _pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DateFolderName) Then
                Return AppWindowManager.NormalizeDateKeyFromInput(_pair.DateFolderName)
            End If
            Return AppWindowManager.ResolveWorkflowDateKey(_initialPath, _cfg)
        End Function

        ''' <summary>
        ''' Preferred・撮影日・フォルダ・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetPreferredDateFolderPath() As String
            If _pair IsNot Nothing Then
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                    If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder) Then Return _pair.ImportFolder
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If _cfg.EnableRawWorkflow AndAlso Not String.IsNullOrWhiteSpace(_pair.RawFolder) AndAlso Directory.Exists(_pair.RawFolder) Then Return _pair.RawFolder
                Else
                    If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder) Then Return _pair.DevFolder
                    If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder) Then Return _pair.ImportFolder
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If (_cfg Is Nothing OrElse _cfg.EnableRawWorkflow) AndAlso Not String.IsNullOrWhiteSpace(_pair.RawFolder) AndAlso Directory.Exists(_pair.RawFolder) Then Return _pair.RawFolder
                End If
            End If
            Return If(_initialPath, "")
        End Function

        ''' <summary>
        ''' 外部アプリ・Navigationについて表示内容や一覧を最新状態へ再描画・更新する（エラー時はログ記録）。
        ''' </summary>
        Public Sub RefreshFromExternalNavigation()
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(AddressOf RefreshFromExternalNavigation))
                Return
            End If
            Try
                Dim prevMeta As TreeNodeMeta = GetSelectedNodeMeta()
                Dim prevRel As String = If(prevMeta IsNot Nothing, prevMeta.RelSubPath, "")
                LoadScene()
                ReloadTree(prevRel)
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "RefreshFromExternalNavigation")
            End Try
        End Sub

        ''' <summary>
        ''' DailyWorkflowForm 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub DailyWorkflowForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            RemoveHandler MegaBackgroundQueueService.StatusChanged, AddressOf OnMegaQueueStatusChanged
            ' _rootBoldFont は Designer.vb の Dispose 内で TreeView 破棄後に安全に解放する
        End Sub

        ''' <summary>
        ''' 撮影区分（cmbCategory）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbCategory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbCategory.SelectedIndexChanged
            UpdateSceneCategoryLabel()
        End Sub

        ''' <summary>
        ''' 撮影シーン・履歴・コンボボックスについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadSceneHistoryToCombo()
            Dim curText As String = cmbEventName.Text
            cmbEventName.Items.Clear()
            For Each h In SceneService.LoadHistory(_cfg.SceneHistoryPath)
                If Not String.IsNullOrWhiteSpace(h) Then
                    cmbEventName.Items.Add(h)
                End If
            Next
            cmbEventName.Text = curText
        End Sub

        ''' <summary>
        ''' 撮影シーン・撮影区分・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateSceneCategoryLabel()
            If cmbCategory Is Nothing OrElse lblEventName Is Nothing Then Return
            Dim cat As String = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "")
            Select Case cat
                Case "イベント"
                    lblEventName.Text = "イベント名:"
                Case "個撮", "スタジオ"
                    lblEventName.Text = "スタジオ名:"
                Case "併せ"
                    lblEventName.Text = "併せ名:"
                Case "その他"
                    lblEventName.Text = "場所:"
                Case Else
                    lblEventName.Text = "イベント・場所:"
            End Select
        End Sub

        ''' <summary>
        ''' 各ルートフォルダについて対象パスや設定値を解決する。
        ''' </summary>
        Private Sub ResolveRoots()
            _pair = FolderPairService.ResolvePairedFolders(_initialPath, _cfg)
            lblDateBadge.Text = If(String.IsNullOrWhiteSpace(_pair.DateFolderName), "日付未指定", _pair.DateFolderName)
            Dim baseTitle As String = If(String.IsNullOrWhiteSpace(_pair.DateFolderName), "日次ワークフロー (PhotoTools)", "日次ワークフロー - " & _pair.DateFolderName)
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle(baseTitle), baseTitle)

            Dim enRaw As Boolean = (_cfg Is Nothing OrElse _cfg.EnableRawWorkflow)
            Dim enDev As Boolean = (_cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow)
            Dim enArch As Boolean = (_cfg Is Nothing OrElse _cfg.EnableArchiveWorkflow)
            Dim enLum As Boolean = (_cfg Is Nothing OrElse _cfg.IsLuminarEnabled)
            Dim hideUnavailable As Boolean = (_cfg IsNot Nothing AndAlso _cfg.IsDistributionMode)

            Dim hasImport As Boolean = Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder)
            Dim hasRaw As Boolean = enRaw AndAlso Not String.IsNullOrWhiteSpace(_pair.RawFolder) AndAlso Directory.Exists(_pair.RawFolder)
            Dim hasDev As Boolean = enDev AndAlso Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder)

            If hasImport Then
                txtImpPath.Text = _pair.ImportFolder
                txtImpPath.ForeColor = Color.FromArgb(15, 23, 42)
                txtImpPath.BackColor = Color.White
            Else
                txtImpPath.Text = "(なし / データ削減済みまたは未作成)"
                txtImpPath.ForeColor = Color.FromArgb(100, 116, 139)
                txtImpPath.BackColor = Color.FromArgb(241, 245, 249)
            End If

            If Not enRaw Then
                txtRawPath.Text = "(RAWデータ管理 OFF — 設定画面から変更可)"
                txtRawPath.ForeColor = Color.FromArgb(100, 116, 139)
                txtRawPath.BackColor = Color.FromArgb(241, 245, 249)
            ElseIf hasRaw Then
                txtRawPath.Text = _pair.RawFolder
                txtRawPath.ForeColor = Color.FromArgb(15, 23, 42)
                txtRawPath.BackColor = Color.White
            Else
                txtRawPath.Text = "(なし / RAWデータ削減済みまたは未検出)"
                txtRawPath.ForeColor = Color.FromArgb(100, 116, 139)
                txtRawPath.BackColor = Color.FromArgb(241, 245, 249)
            End If

            If Not enDev Then
                txtDevPath.Text = "(現像機能 OFF — 取込フォルダを直接管理・送付対象とします)"
                txtDevPath.ForeColor = Color.FromArgb(100, 116, 139)
                txtDevPath.BackColor = Color.FromArgb(241, 245, 249)
            ElseIf hasDev Then
                txtDevPath.Text = _pair.DevFolder
                txtDevPath.ForeColor = Color.FromArgb(15, 23, 42)
                txtDevPath.BackColor = Color.White
            Else
                txtDevPath.Text = "(なし / 現像前または未作成)"
                txtDevPath.ForeColor = Color.FromArgb(100, 116, 139)
                txtDevPath.BackColor = Color.FromArgb(241, 245, 249)
            End If

            ' 配布モード時はOFF機能（RAW・現像）のルート表示行を非表示にして上下の余白を詰める
            Dim showRawRow As Boolean = (Not hideUnavailable) OrElse enRaw
            Dim showDevRow As Boolean = (Not hideUnavailable) OrElse enDev
            If lblRawRoot IsNot Nothing Then lblRawRoot.Visible = showRawRow
            If txtRawPath IsNot Nothing Then txtRawPath.Visible = showRawRow
            If lblDevRoot IsNot Nothing Then lblDevRoot.Visible = showDevRow
            If txtDevPath IsNot Nothing Then txtDevPath.Visible = showDevRow
            If grpRoots IsNot Nothing Then
                Dim nextRootY As Integer = 45
                If showRawRow Then
                    If lblRawRoot IsNot Nothing Then lblRawRoot.Top = nextRootY + 3
                    If txtRawPath IsNot Nothing Then txtRawPath.Top = nextRootY
                    nextRootY += 26
                End If
                If showDevRow Then
                    If lblDevRoot IsNot Nothing Then lblDevRoot.Top = nextRootY + 3
                    If txtDevPath IsNot Nothing Then txtDevPath.Top = nextRootY
                    nextRootY += 26
                End If
                Dim targetRootsHeight As Integer = nextRootY + 5
                Dim deltaH As Integer = targetRootsHeight - grpRoots.Height
                If deltaH <> 0 Then
                    grpRoots.Height = targetRootsHeight
                    If grpScene IsNot Nothing Then grpScene.Top += deltaH
                    If grpSteps IsNot Nothing Then grpSteps.Top += deltaH
                    If grpTree IsNot Nothing Then
                        grpTree.Top += deltaH
                        grpTree.Height = Math.Max(180, grpTree.Height - deltaH)
                    End If
                End If
            End If

            Dim showStep5 As Boolean = True
            Select Case _pair.StageName
                Case "Archive"
                    _currentStage = PhotoStage.Archive
                    btnStep5.Enabled = False
                    btnStep5.Text = "Step7: 長期アーカイブ済"
                    showStep5 = Not hideUnavailable
                Case "Completed"
                    _currentStage = PhotoStage.Completed
                    btnStep5.Enabled = enArch AndAlso (hasDev OrElse hasRaw OrElse hasImport)
                    btnStep5.Text = "Step7: " & _cfg.GetStageDisplayLabel(PhotoStage.Archive) & "へ移動"
                    showStep5 = (Not hideUnavailable) OrElse enArch
                Case Else
                    If _cfg IsNot Nothing AndAlso Not _cfg.IsWorkingStageEnabled Then
                        _currentStage = PhotoStage.Completed
                        btnStep5.Enabled = enArch AndAlso (hasDev OrElse hasRaw OrElse hasImport)
                        btnStep5.Text = "Step7: " & _cfg.GetStageDisplayLabel(PhotoStage.Archive) & "へ移動"
                        showStep5 = enArch
                    Else
                        _currentStage = PhotoStage.Working
                        btnStep5.Enabled = (hasImport OrElse hasRaw) AndAlso Not String.IsNullOrWhiteSpace(_cfg.ImportRoot1)
                        btnStep5.Text = "Step7: " & _cfg.GetStageDisplayLabel(PhotoStage.Completed) & "へ移動"
                        showStep5 = True
                    End If
            End Select

            Dim isNotArchive As Boolean = (_currentStage <> PhotoStage.Archive)
            btnStep1.Enabled = isNotArchive AndAlso (hasImport OrElse Not String.IsNullOrWhiteSpace(_cfg.ImportRoot1))
            btnImportSort.Enabled = isNotArchive AndAlso hasImport
            btnStep2.Enabled = isNotArchive AndAlso enRaw AndAlso hasImport
            btnLaunchLuminarNeo.Enabled = enLum AndAlso (hasRaw OrElse hasImport)
            btnStep3.Enabled = isNotArchive AndAlso enDev AndAlso hasDev
            btnStep4.Enabled = isNotArchive AndAlso enDev AndAlso hasImport

            ' 配布モード時は非対応（Luminar）や機能OFF（RAW・現像・アーカイブ）のステップボタンを非表示にし左詰め配置する
            btnStep1.Visible = True
            btnImportSort.Visible = True
            btnStep2.Visible = (Not hideUnavailable) OrElse enRaw
            btnLaunchLuminarNeo.Visible = (Not hideUnavailable) OrElse enLum
            btnStep3.Visible = (Not hideUnavailable) OrElse enDev
            btnStep4.Visible = (Not hideUnavailable) OrElse enDev
            btnStep5.Visible = showStep5

            Dim nextStepX As Integer = 10
            For Each stepBtn As Button In New Button() {btnStep1, btnImportSort, btnStep2, btnLaunchLuminarNeo, btnStep3, btnStep4, btnStep5}
                If stepBtn IsNot Nothing AndAlso stepBtn.Visible Then
                    stepBtn.Left = nextStepX
                    nextStepX += stepBtn.Width + 5
                End If
            Next
        End Sub

        ''' <summary>
        ''' Pattern・B・対象・子・Relについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetPatternBTargetChildRel() As String
            If Not String.IsNullOrWhiteSpace(_selectedChildSceneRel) Then
                Dim parts As String() = _selectedChildSceneRel.Trim().Trim("\"c, "/"c).Split("\"c, "/"c)
                If parts.Length > 0 AndAlso Not String.IsNullOrWhiteSpace(parts(0)) Then
                    Return parts(0)
                End If
            End If
            Dim topNames As List(Of String) = GetMergedChildDirNames("")
            If topNames.Count > 0 Then
                Return topNames(0)
            End If
            Return ""
        End Function

        ''' <summary>
        ''' 撮影シーン・Inputs・対象について読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadSceneInputsForTarget(relSubPath As String)
            _isUpdatingSceneUi = True
            Try
                Dim sc As SceneDocument = FindExistingSceneInPairedDirs(relSubPath)
                If sc Is Nothing AndAlso String.IsNullOrWhiteSpace(relSubPath) AndAlso _pair IsNot Nothing Then
                    Dim probe As String = If(Directory.Exists(_pair.DevFolder), _pair.DevFolder, _pair.ImportFolder)
                    If Not String.IsNullOrWhiteSpace(probe) Then
                        sc = SceneService.ResolveForFolder(probe)
                    End If
                End If
                If sc IsNot Nothing Then
                    Dim normCat As String = MessageTemplateService.NormalizeTemplateCategory(sc.Category)
                    If String.Equals(normCat, "共通", StringComparison.OrdinalIgnoreCase) Then normCat = "イベント"
                    Dim idx As Integer = cmbCategory.Items.IndexOf(normCat)
                    If idx >= 0 Then
                        cmbCategory.SelectedIndex = idx
                    ElseIf cmbCategory.Items.Count > 0 Then
                        cmbCategory.SelectedIndex = 0
                    End If
                    UpdateSceneCategoryLabel()
                    cmbEventName.Text = If(sc.EventName, "")
                Else
                    cmbEventName.Text = ""
                End If
            Finally
                _isUpdatingSceneUi = False
            End Try
        End Sub

        ''' <summary>
        ''' 撮影シーン・モード・UIについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateSceneModeUi(reloadContent As Boolean)
            If rdoPatternA.Checked Then
                Dim dateLeaf As String = If(_pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DateFolderName), _pair.DateFolderName, "(日付)")
                lblPatternTarget.Text = String.Format("配置先: {0}\scene.txt", dateLeaf)
                lblPatternTarget.ForeColor = Color.FromArgb(3, 105, 161)
                If reloadContent Then LoadSceneInputsForTarget("")
            Else
                Dim childRel As String = GetPatternBTargetChildRel()
                If Not String.IsNullOrWhiteSpace(childRel) Then
                    _selectedChildSceneRel = childRel
                    lblPatternTarget.Text = String.Format("配置先: {0}\scene.txt", childRel)
                    lblPatternTarget.ForeColor = Color.FromArgb(180, 83, 9)
                    If reloadContent Then LoadSceneInputsForTarget(childRel)
                Else
                    lblPatternTarget.Text = "配置先: (子フォルダを選択または作成)"
                    lblPatternTarget.ForeColor = Color.Crimson
                    If reloadContent Then LoadSceneInputsForTarget("")
                End If
            End If
        End Sub

        ''' <summary>
        ''' 撮影シーンについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadScene()
            Dim childNames As List(Of String) = GetMergedChildDirNames("")
            Dim foundChildRel As String = ""
            For Each cn As String In childNames
                Dim sc As SceneDocument = FindExistingSceneInPairedDirs(cn)
                If sc IsNot Nothing Then
                    foundChildRel = cn
                    Exit For
                End If
            Next
            Dim foundDateScene As SceneDocument = FindExistingSceneInPairedDirs("")

            _isUpdatingSceneUi = True
            Try
                If Not String.IsNullOrWhiteSpace(foundChildRel) AndAlso foundDateScene Is Nothing Then
                    _selectedChildSceneRel = foundChildRel
                    rdoPatternB.Checked = True
                    rdoPatternA.Checked = False
                Else
                    rdoPatternA.Checked = True
                    rdoPatternB.Checked = False
                End If
            Finally
                _isUpdatingSceneUi = False
            End Try
            UpdateSceneModeUi(True)
        End Sub

        ''' <summary>
        ''' Pattern・A（rdoPatternA）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub rdoPatternA_CheckedChanged(sender As Object, e As EventArgs) Handles rdoPatternA.CheckedChanged
            If _isUpdatingSceneUi OrElse Not rdoPatternA.Checked Then Return
            UpdateSceneModeUi(True)
        End Sub

        ''' <summary>
        ''' Pattern・B（rdoPatternB）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub rdoPatternB_CheckedChanged(sender As Object, e As EventArgs) Handles rdoPatternB.CheckedChanged
            If _isUpdatingSceneUi OrElse Not rdoPatternB.Checked Then Return
            UpdateSceneModeUi(True)
        End Sub

        ''' <summary>
        ''' アクティブ・Basesについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetActiveBases() As List(Of String)
            Dim list As New List(Of String)()
            If _pair Is Nothing Then Return list
            Dim ordered As New List(Of String)()
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                ordered.Add(_pair.ImportFolder)
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If _cfg.EnableRawWorkflow Then ordered.Add(_pair.RawFolder)
            Else
                ordered.Add(_pair.DevFolder)
                ordered.Add(_pair.ImportFolder)
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If _cfg Is Nothing OrElse _cfg.EnableRawWorkflow Then ordered.Add(_pair.RawFolder)
            End If
            For Each r In ordered
                If Not String.IsNullOrWhiteSpace(r) Then
                    Dim norm As String = r.Trim().TrimEnd("\"c, "/"c)
                    If Not String.IsNullOrWhiteSpace(norm) AndAlso Not list.Contains(norm, StringComparer.OrdinalIgnoreCase) Then
                        list.Add(norm)
                    End If
                End If
            Next
            Return list
        End Function

        ''' <summary>
        ''' Preferred・サブ・フォルダ・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Private Function ResolvePreferredSubFolderPath(relSubPath As String) As String
            Dim cleanRel As String = If(relSubPath, "").Trim().Trim("\"c, "/"c)
            Dim bases As List(Of String) = GetActiveBases()
            For Each b In bases
                Dim cand As String = If(String.IsNullOrWhiteSpace(cleanRel), b, Path.Combine(b, cleanRel))
                If Directory.Exists(cand) Then Return cand
            Next
            If bases.Count > 0 Then
                Return If(String.IsNullOrWhiteSpace(cleanRel), bases(0), Path.Combine(bases(0), cleanRel))
            End If
            Return If(_initialPath, "")
        End Function

        ''' <summary>
        ''' 既存・写真・写真情報・Txtが条件に一致する項目を検索して取得する（写真情報.txt を操作）。
        ''' </summary>
        Private Function FindExistingPhotoInfoTxt(relSubPath As String) As String
            Dim cleanRel As String = If(relSubPath, "").Trim().Trim("\"c, "/"c)
            Dim bestPath As String = ""
            Dim bestTime As DateTime = DateTime.MinValue

            For Each b In GetActiveBases()
                Dim dirPath As String = If(String.IsNullOrWhiteSpace(cleanRel), b, Path.Combine(b, cleanRel))
                If Not Directory.Exists(dirPath) Then Continue For
                For Each fn In New String() {PhotoInfoService.PhotoInfoFileName, "info.txt"}
                    Dim fp As String = Path.Combine(dirPath, fn)
                    If File.Exists(fp) Then
                        Try
                            Dim wt As DateTime = File.GetLastWriteTimeUtc(fp)
                            If wt >= bestTime Then
                                bestTime = wt
                                bestPath = fp
                            End If
                        Catch
                            If String.IsNullOrWhiteSpace(bestPath) Then bestPath = fp
                        End Try
                    End If
                Next
            Next

            Return bestPath
        End Function

        ''' <summary>
        ''' 既存・撮影シーン・Paired・Dirsが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Function FindExistingSceneInPairedDirs(relSubPath As String) As SceneDocument
            Dim cleanRel As String = If(relSubPath, "").Trim().Trim("\"c, "/"c)
            For Each b In GetActiveBases()
                Dim dirPath As String = If(String.IsNullOrWhiteSpace(cleanRel), b, Path.Combine(b, cleanRel))
                If Not Directory.Exists(dirPath) Then Continue For
                Dim scFile As String = Path.Combine(dirPath, SceneService.SceneFileName)
                If File.Exists(scFile) Then
                    Dim parsed As SceneDocument = SceneService.ReadFile(scFile)
                    If parsed IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(parsed.EventName) OrElse Not String.IsNullOrWhiteSpace(parsed.Category)) Then
                        Return parsed
                    End If
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' Merged・子・ディレクトリ・名称群について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetMergedChildDirNames(relParent As String) As List(Of String)
            Dim cleanRel As String = If(relParent, "").Trim().Trim("\"c, "/"c)
            Dim names As New SortedSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each b In GetActiveBases()
                Dim scanDir As String = If(String.IsNullOrWhiteSpace(cleanRel), b, Path.Combine(b, cleanRel))
                If Not Directory.Exists(scanDir) Then Continue For
                Try
                    For Each d In Directory.GetDirectories(scanDir)
                        Dim nm As String = Path.GetFileName(d)
                        If Not String.IsNullOrWhiteSpace(nm) Then names.Add(nm)
                    Next
                Catch
                End Try
            Next
            Return names.ToList()
        End Function

        ''' <summary>
        ''' 送付済み・ラベルについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatSentLabel(info As PhotoInfoDocument) As String
            If info Is Nothing Then Return "未送付"
            If info.IsSent OrElse String.Equals(info.SentStatus, "送付済み", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(info.SentStatus, "送付済", StringComparison.OrdinalIgnoreCase) Then
                Return "送付済み"
            End If
            Return "未送付"
        End Function

        ''' <summary>
        ''' 写真情報・表示・ツリーノードについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Sub BuildInfoDisplayForNode(baseLabel As String,
                                                   info As PhotoInfoDocument,
                                                   ByRef outText As String,
                                                   ByRef outColor As Color,
                                                   ByRef outPersonEntries As List(Of String),
                                                   ByRef outSentLabel As String)
            outPersonEntries = New List(Of String)()
            outSentLabel = FormatSentLabel(info)
            Dim isSent As Boolean = String.Equals(outSentLabel, "送付済み", StringComparison.OrdinalIgnoreCase)
            outColor = If(isSent, Color.FromArgb(4, 120, 87), Color.FromArgb(180, 83, 9))

            Dim persons As List(Of PersonEntry) = If(info IsNot Nothing AndAlso info.Persons IsNot Nothing, info.Persons, New List(Of PersonEntry)())
            If persons.Count >= 2 Then
                outText = String.Format("{0}  |  複数人 ({1}名)  |  {2}", baseLabel, persons.Count, outSentLabel)
                For pi As Integer = 0 To persons.Count - 1
                    Dim p As PersonEntry = persons(pi)
                    Dim pn As String = If(p Is Nothing OrElse String.IsNullOrWhiteSpace(p.Name), "(名前未入力)", p.Name.Trim())
                    Dim pc As String = If(p Is Nothing OrElse String.IsNullOrWhiteSpace(p.CostumeOrChar), "(キャラ未入力)", p.CostumeOrChar.Trim())
                    outPersonEntries.Add(String.Format("{0}人目: {1} / {2}  |  {3}", pi + 1, pn, pc, outSentLabel))
                Next
            Else
                Dim p0 As PersonEntry = If(persons.Count > 0, persons(0), Nothing)
                Dim pn As String = If(p0 Is Nothing OrElse String.IsNullOrWhiteSpace(p0.Name), "(名前未入力)", p0.Name.Trim())
                Dim pc As String = If(p0 Is Nothing OrElse String.IsNullOrWhiteSpace(p0.CostumeOrChar), "(キャラ未入力)", p0.CostumeOrChar.Trim())
                outText = String.Format("{0}  |  {1} / {2}  |  {3}", baseLabel, pn, pc, outSentLabel)
            End If
        End Sub

        ''' <summary>
        ''' サブ・フォルダ・Nodesについて項目を追加する（写真情報.txt を操作）。
        ''' </summary>
        Private Sub AddSubFolderNodes(parentNode As TreeNode, relParent As String, depth As Integer, topChildRel As String, nodeByRel As Dictionary(Of String, TreeNode))
            Dim childNames As List(Of String) = GetMergedChildDirNames(relParent)
            For Each childName As String In childNames
                Dim curRel As String = If(String.IsNullOrWhiteSpace(relParent), childName, Path.Combine(relParent, childName))
                Dim curTopChild As String = If(depth = 1, childName, topChildRel)
                Dim prefDir As String = ResolvePreferredSubFolderPath(curRel)

                Dim hasDev As Boolean = (_cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow) AndAlso Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(Path.Combine(_pair.DevFolder, curRel))
                Dim hasImp As Boolean = Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(Path.Combine(_pair.ImportFolder, curRel))
                Dim locTag As String = ""
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If _cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow Then
                    If hasDev AndAlso Not hasImp Then
                        locTag = " [現像のみ]"
                    ElseIf hasImp AndAlso Not hasDev Then
                        locTag = " [取込のみ]"
                    End If
                End If

                Dim txtFile As String = FindExistingPhotoInfoTxt(curRel)
                Dim nodeText As String = childName & locTag
                Dim nodeColor As Color = Color.FromArgb(30, 41, 59)
                Dim personEntries As New List(Of String)()
                Dim sentLabel As String = ""

                If Not String.IsNullOrWhiteSpace(txtFile) Then
                    Dim info As PhotoInfoDocument = PhotoInfoService.Read(prefDir, txtFile)
                    BuildInfoDisplayForNode(childName & locTag, info, nodeText, nodeColor, personEntries, sentLabel)
                ElseIf depth = 1 Then
                    Dim childScene As SceneDocument = FindExistingSceneInPairedDirs(curRel)
                    If childScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(childScene.EventName) Then
                        nodeText = String.Format("{0}{1}  [scene: {2}]", childName, locTag, childScene.EventName)
                        nodeColor = Color.FromArgb(3, 105, 161)
                    End If
                End If

                Dim node As New TreeNode(nodeText) With {
                    .ForeColor = nodeColor,
                    .Tag = New TreeNodeMeta() With {
                        .FolderPath = prefDir,
                        .RelSubPath = curRel,
                        .TopChildRel = curTopChild,
                        .IsDateRoot = False,
                        .IsPersonNode = False,
                        .PersonIndex = -1
                    }
                }
                parentNode.Nodes.Add(node)
                nodeByRel(curRel.ToLowerInvariant()) = node

                Dim isSent As Boolean = String.Equals(sentLabel, "送付済み", StringComparison.OrdinalIgnoreCase)
                For pi As Integer = 0 To personEntries.Count - 1
                    Dim pNode As New TreeNode(personEntries(pi)) With {
                        .ForeColor = If(isSent, Color.FromArgb(4, 120, 87), Color.FromArgb(71, 85, 105)),
                        .Tag = New TreeNodeMeta() With {
                            .FolderPath = prefDir,
                            .RelSubPath = curRel,
                            .TopChildRel = curTopChild,
                            .IsDateRoot = False,
                            .IsPersonNode = True,
                            .PersonIndex = pi
                        }
                    }
                    node.Nodes.Add(pNode)
                Next

                AddSubFolderNodes(node, curRel, depth + 1, curTopChild, nodeByRel)
            Next
        End Sub

        ''' <summary>
        ''' フォルダツリーについて最新の状態を再読み込みして更新する（写真情報.txt を操作）。
        ''' </summary>
        Private Sub ReloadTree(Optional preferredSelectRel As String = "")
            Dim prevRel As String = preferredSelectRel
            If String.IsNullOrWhiteSpace(prevRel) AndAlso tvFolders.SelectedNode IsNot Nothing Then
                Dim prevMeta As TreeNodeMeta = TryCast(tvFolders.SelectedNode.Tag, TreeNodeMeta)
                If prevMeta IsNot Nothing Then prevRel = prevMeta.RelSubPath
            End If

            tvFolders.BeginUpdate()
            Try
                tvFolders.Nodes.Clear()

                Dim primaryRoot As String = ResolvePreferredSubFolderPath("")
                Dim hasAnyRoot As Boolean = (Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder)) OrElse
                                            (Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder)) OrElse
                                            (Not String.IsNullOrWhiteSpace(_pair.RawFolder) AndAlso Directory.Exists(_pair.RawFolder))

                If String.IsNullOrWhiteSpace(_pair.DateFolderName) OrElse Not hasAnyRoot Then
                    tvFolders.Nodes.Add(New TreeNode("（対象フォルダが見つかりません）"))
                    Return
                End If

                Dim dateScene As SceneDocument = FindExistingSceneInPairedDirs("")
                Dim rootBaseLabel As String = _pair.DateFolderName
                If dateScene IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(dateScene.EventName) OrElse Not String.IsNullOrWhiteSpace(dateScene.Category)) Then
                    Dim scCat As String = If(String.IsNullOrWhiteSpace(dateScene.Category), "イベント", dateScene.Category.Trim())
                    Dim scName As String = If(dateScene.EventName, "").Trim()
                    rootBaseLabel = If(String.IsNullOrWhiteSpace(scName),
                                       String.Format("{0}  [scene: {1}]", _pair.DateFolderName, scCat),
                                       String.Format("{0}  [scene: {1} / {2}]", _pair.DateFolderName, scCat, scName))
                End If

                Dim rootText As String = rootBaseLabel
                Dim rootColor As Color = Color.FromArgb(15, 23, 42)
                Dim rootPersonEntries As New List(Of String)()
                Dim rootSentLabel As String = ""
                Dim rootTxtFile As String = FindExistingPhotoInfoTxt("")

                If Not String.IsNullOrWhiteSpace(rootTxtFile) Then
                    Dim rootInfo As PhotoInfoDocument = PhotoInfoService.Read(primaryRoot, rootTxtFile)
                    BuildInfoDisplayForNode(rootBaseLabel, rootInfo, rootText, rootColor, rootPersonEntries, rootSentLabel)
                End If

                If _rootBoldFont Is Nothing Then
                    Try
                        _rootBoldFont = New Font("Yu Gothic UI", 9.5!, FontStyle.Bold, GraphicsUnit.Point)
                    Catch
                        _rootBoldFont = Nothing
                    End Try
                End If

                Dim rootNode As New TreeNode(rootText) With {
                    .ForeColor = rootColor,
                    .Tag = New TreeNodeMeta() With {
                        .FolderPath = primaryRoot,
                        .RelSubPath = "",
                        .IsDateRoot = True,
                        .IsPersonNode = False,
                        .PersonIndex = -1
                    }
                }
                If _rootBoldFont IsNot Nothing Then
                    rootNode.NodeFont = _rootBoldFont
                End If
                tvFolders.Nodes.Add(rootNode)

                Dim rootIsSent As Boolean = String.Equals(rootSentLabel, "送付済み", StringComparison.OrdinalIgnoreCase)
                For pi As Integer = 0 To rootPersonEntries.Count - 1
                    Dim pNode As New TreeNode(rootPersonEntries(pi)) With {
                        .ForeColor = If(rootIsSent, Color.FromArgb(4, 120, 87), Color.FromArgb(71, 85, 105)),
                        .Tag = New TreeNodeMeta() With {
                            .FolderPath = primaryRoot,
                            .RelSubPath = "",
                            .IsDateRoot = True,
                            .IsPersonNode = True,
                            .PersonIndex = pi
                        }
                    }
                    rootNode.Nodes.Add(pNode)
                Next

                Dim nodeByRel As New Dictionary(Of String, TreeNode)(StringComparer.OrdinalIgnoreCase)
                nodeByRel("") = rootNode
                AddSubFolderNodes(rootNode, "", 1, "", nodeByRel)
                tvFolders.ExpandAll()

                Dim selKey As String = If(prevRel, "").ToLowerInvariant()
                If nodeByRel.ContainsKey(selKey) Then
                    tvFolders.SelectedNode = nodeByRel(selKey)
                Else
                    tvFolders.SelectedNode = rootNode
                End If
            Finally
                tvFolders.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・ツリーノード・Metaについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedNodeMeta() As TreeNodeMeta
            Dim sel As TreeNode = tvFolders.SelectedNode
            If sel Is Nothing Then Return Nothing
            Return TryCast(sel.Tag, TreeNodeMeta)
        End Function

        ''' <summary>
        ''' Input・ダイアログについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Function ShowInputDialog(promptText As String, title As String, defaultValue As String) As String
            Using dlg As New Form()
                dlg.Text = title
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.ShowInTaskbar = False
                dlg.ClientSize = New Size(440, 138)
                dlg.Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Regular, GraphicsUnit.Point)

                Dim lbl As New Label() With {
                    .Text = promptText,
                    .Location = New Point(14, 14),
                    .Size = New Size(412, 36)
                }
                Dim txt As New TextBox() With {
                    .Text = If(defaultValue, ""),
                    .Location = New Point(14, 54),
                    .Size = New Size(412, 24)
                }
                Dim btnOk As New Button() With {
                    .Text = "OK",
                    .DialogResult = DialogResult.OK,
                    .Location = New Point(256, 94),
                    .Size = New Size(82, 30)
                }
                Dim btnCancel As New Button() With {
                    .Text = "キャンセル",
                    .DialogResult = DialogResult.Cancel,
                    .Location = New Point(344, 94),
                    .Size = New Size(82, 30)
                }

                dlg.Controls.Add(lbl)
                dlg.Controls.Add(txt)
                dlg.Controls.Add(btnOk)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    Return txt.Text
                End If
                Return Nothing
            End Using
        End Function

        ''' <summary>
        ''' Add・子・フォルダ（btnAddChildFolder）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnAddChildFolder_Click(sender As Object, e As EventArgs) Handles btnAddChildFolder.Click
            If _pair Is Nothing OrElse String.IsNullOrWhiteSpace(_pair.DateFolderName) Then Return
            Dim rawName As String = ShowInputDialog("作成する子フォルダ名を入力してください（例: 01 / 前半_スタジオ）:", "子フォルダ作成", "")
            If rawName Is Nothing Then Return
            Dim newName As String = rawName.Trim()
            If String.IsNullOrWhiteSpace(newName) Then Return
            If newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Then
                MessageBox.Show(Me, "フォルダ名に使用できない文字が含まれています。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Try
                Dim createdPaths As New List(Of String)()
                For Each baseDir As String In GetActiveBases()
                    If Directory.Exists(baseDir) Then
                        Dim np As String = Path.Combine(baseDir, newName)
                        If Not Directory.Exists(np) Then
                            Directory.CreateDirectory(np)
                        End If
                        createdPaths.Add(np)
                    End If
                Next

                If createdPaths.Count = 0 Then
                    Dim anchor As String = ResolvePreferredSubFolderPath("")
                    If Not String.IsNullOrWhiteSpace(anchor) Then
                        If Not Directory.Exists(anchor) Then Directory.CreateDirectory(anchor)
                        Dim np As String = Path.Combine(anchor, newName)
                        Directory.CreateDirectory(np)
                        createdPaths.Add(np)
                        ResolveRoots()
                    End If
                End If

                If createdPaths.Count > 0 Then
                    _selectedChildSceneRel = newName
                    ReloadTree(newName)
                    If rdoPatternB.Checked Then UpdateSceneModeUi(True)
                    MessageBox.Show(Me, String.Format("子フォルダ「{0}」を作成しました（{1}ルート）。", newName, createdPaths.Count), "作成完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "btnAddChildFolder_Click")
                MessageBox.Show(Me, "子フォルダの作成中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Save・撮影シーン（btnSaveScene）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSaveScene_Click(sender As Object, e As EventArgs) Handles btnSaveScene.Click
            If _pair Is Nothing Then Return
            Dim catVal As String = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "イベント")
            Dim scnVal As String = cmbEventName.Text.Trim()
            If String.IsNullOrWhiteSpace(scnVal) Then
                MessageBox.Show(Me, "イベント名・スタジオ名・併せ名・場所を入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim targetRel As String = If(rdoPatternA.Checked, "", GetPatternBTargetChildRel())
            If Not rdoPatternA.Checked AndAlso String.IsNullOrWhiteSpace(targetRel) Then
                MessageBox.Show(Me, "パターンB（子フォルダ直下）の保存先となる子フォルダを選択または作成してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Try
                Dim doc As New SceneDocument() With {
                    .Category = catVal,
                    .EventName = scnVal
                }

                If rdoPatternB.Checked Then
                    Dim dateSceneFiles As New List(Of String)()
                    For Each rootDir As String In New String() {_pair.DevFolder, _pair.ImportFolder}
                        If Not String.IsNullOrWhiteSpace(rootDir) AndAlso Directory.Exists(rootDir) Then
                            Dim rootSc As String = Path.Combine(rootDir, SceneService.SceneFileName)
                            If File.Exists(rootSc) Then dateSceneFiles.Add(rootSc)
                        End If
                    Next
                    If dateSceneFiles.Count > 0 Then
                        Dim ans As DialogResult = MessageBox.Show(
                            Me,
                            "日付フォルダ直下に既存の scene.txt があります。" & Environment.NewLine &
                            "子フォルダ直下（1日2件以上）へ切り替えるため、日付直下の scene.txt を削除しますか？",
                            "scene.txt 配置切替確認",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question)
                        If ans = DialogResult.Yes Then
                            For Each sf As String In dateSceneFiles
                                Try
                                    File.Delete(sf)
                                Catch
                                End Try
                            Next
                        End If
                    End If
                End If

                Dim savedCount As Integer = 0
                For Each rootDir As String In New String() {_pair.DevFolder, _pair.ImportFolder}
                    If String.IsNullOrWhiteSpace(rootDir) Then Continue For
                    Dim dirPath As String = If(String.IsNullOrWhiteSpace(targetRel), rootDir, Path.Combine(rootDir, targetRel))
                    If Directory.Exists(dirPath) Then
                        SceneService.WriteFile(dirPath, doc)
                        If _cfg.EnableFolderInfoTip Then
                            FolderInfoTipService.ApplyFromScene(dirPath, doc, _cfg)
                        End If
                        savedCount += 1
                    End If
                Next

                If savedCount = 0 Then
                    Dim fallbackDir As String = ResolvePreferredSubFolderPath(targetRel)
                    If Not String.IsNullOrWhiteSpace(fallbackDir) Then
                        If Not Directory.Exists(fallbackDir) Then Directory.CreateDirectory(fallbackDir)
                        SceneService.WriteFile(fallbackDir, doc)
                        If _cfg.EnableFolderInfoTip Then
                            FolderInfoTipService.ApplyFromScene(fallbackDir, doc, _cfg)
                        End If
                        savedCount += 1
                    End If
                End If

                If savedCount = 0 Then
                    MessageBox.Show(Me, "scene.txt を保存できるフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If

                SceneService.AddHistory(_cfg.SceneHistoryPath, doc.EventName)
                LoadSceneHistoryToCombo()
                ReloadTree(targetRel)
                UpdateSceneModeUi(False)
                AppWindowManager.NotifySceneSaved(GetNavigationDateKey(), doc.EventName, doc.Category)
                AppLogger.Write("DailyWorkflowForm", "scene.txt を保存しました: " & If(_pair IsNot Nothing, _pair.DateFolderName, ""), "INFO")
                MessageBox.Show(Me, "scene.txt を保存しました。", "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "scene.txt 保存エラー", "DailyWorkflowForm", ex, "btnSaveScene_Click")
            End Try
        End Sub

        ''' <summary>
        ''' Step1（SD取込）（btnStep1）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnStep1_Click(sender As Object, e As EventArgs) Handles btnStep1.Click
            If _pair Is Nothing OrElse String.IsNullOrWhiteSpace(_pair.ImportFolder) Then
                MessageBox.Show(Me, "取込元フォルダが解決できないため連番フォルダを作成できません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim raw As String = ShowInputDialog("作成する連番フォルダ数を入力してください（例: 3）", "Step 1: 連番フォルダ作成", "3")
            If raw Is Nothing Then Return
            Dim cnt As Integer
            If Not Integer.TryParse(raw.Trim(), cnt) OrElse cnt <= 0 Then
                MessageBox.Show(Me, "1以上の整数を入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                AppLogger.Write("DailyWorkflowForm", String.Format("Step1 実行開始: Folder={0}, Count={1}", _pair.ImportFolder, cnt), "INFO")
                Dim created As List(Of String) = WorkflowStepsService.ExecuteStep1CreateFolders(_pair.ImportFolder, cnt)
                AppLogger.Write("DailyWorkflowForm", String.Format("Step1 完了: {0}件作成 ({1})", created.Count, _pair.ImportFolder), "INFO")
                ReloadTree()
                MessageBox.Show(Me, String.Format("{0} 件の連番フォルダを作成しました。", created.Count), "Step 1 完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 1 エラー", "DailyWorkflowForm", ex, "btnStep1_Click")
            End Try
        End Sub

        ''' <summary>
        ''' 取込元・Sort・ダイアログについて対象フォルダ・画面・外部ツールを開く（ImportSortDialog を開く）。
        ''' </summary>
        Private Sub OpenImportSortDialog()
            If _pair Is Nothing OrElse String.IsNullOrWhiteSpace(_pair.ImportFolder) OrElse Not Directory.Exists(_pair.ImportFolder) Then
                MessageBox.Show(Me, "取込元フォルダが見つかりません: " & If(_pair IsNot Nothing, _pair.ImportFolder, ""), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                AppLogger.Write("DailyWorkflowForm", "Step2 写真仕分け支援画面を開きました: " & _pair.ImportFolder, "INFO")
                Using dlg As New ImportSortDialog(_pair.ImportFolder, _cfg, _pair.RawFolder)
                    dlg.ShowDialog(Me)
                    If dlg.HasCommittedFileChanges Then
                        ReloadTree()
                    End If
                End Using
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 2 (写真仕分け支援) エラー", "DailyWorkflowForm", ex, "OpenImportSortDialog")
            End Try
        End Sub

        ''' <summary>
        ''' 取込元・Sort（btnImportSort）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnImportSort_Click(sender As Object, e As EventArgs) Handles btnImportSort.Click
            OpenImportSortDialog()
        End Sub

        ''' <summary>
        ''' 空・Folders・確認・ダイアログについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Function ShowEmptyFoldersConfirmDialog(emptyRelPaths As List(Of String), ByRef selectedToDelete As List(Of String)) As DialogResult
            selectedToDelete = New List(Of String)()
            Using dlg As New Form()
                dlg.Text = "Step 3: 空フォルダの扱い確認"
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.ShowInTaskbar = False
                dlg.ClientSize = New Size(520, 356)
                dlg.Font = New Font("Yu Gothic UI", 9.0!, FontStyle.Regular, GraphicsUnit.Point)

                Dim lblMsg As New Label() With {
                    .Text = String.Format(
                        "取込元フォルダ内に空のフォルダが {0}件 見つかりました。{1}RAW移動・構成複製の前に削除するフォルダにチェックを入れて操作を選んでください。",
                        emptyRelPaths.Count, Environment.NewLine),
                    .Location = New Point(14, 12),
                    .Size = New Size(492, 40)
                }

                Dim clb As New CheckedListBox() With {
                    .Location = New Point(14, 58),
                    .Size = New Size(492, 214),
                    .CheckOnClick = True,
                    .IntegralHeight = False
                }
                For Each rel In emptyRelPaths
                    clb.Items.Add(rel, True)
                Next

                Dim btnCheckAll As New Button() With {
                    .Text = "すべて選択",
                    .Location = New Point(14, 278),
                    .Size = New Size(86, 26)
                }
                Dim btnUncheckAll As New Button() With {
                    .Text = "すべて解除",
                    .Location = New Point(106, 278),
                    .Size = New Size(86, 26)
                }
                AddHandler btnCheckAll.Click, Sub()
                                                  For i As Integer = 0 To clb.Items.Count - 1
                                                      clb.SetItemChecked(i, True)
                                                  Next
                                              End Sub
                AddHandler btnUncheckAll.Click, Sub()
                                                    For i As Integer = 0 To clb.Items.Count - 1
                                                        clb.SetItemChecked(i, False)
                                                    Next
                                                End Sub

                Dim btnDeleteAndRun As New Button() With {
                    .Text = String.Format("選択した空フォルダを削除して実行 ({0}件)", emptyRelPaths.Count),
                    .DialogResult = DialogResult.Yes,
                    .Location = New Point(14, 312),
                    .Size = New Size(244, 32),
                    .BackColor = Color.FromArgb(37, 99, 235),
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat
                }
                btnDeleteAndRun.FlatAppearance.BorderSize = 0

                Dim updateDeleteButtonText As Action(Of Integer) =
                    Sub(cnt As Integer)
                        If cnt > 0 Then
                            btnDeleteAndRun.Text = String.Format("選択した空フォルダを削除して実行 ({0}件)", cnt)
                        Else
                            btnDeleteAndRun.Text = "空フォルダを削除せず実行 (0件)"
                        End If
                    End Sub

                AddHandler clb.ItemCheck, Sub(s As Object, ev As ItemCheckEventArgs)
                                              Dim delta As Integer = If(ev.NewValue = ev.CurrentValue, 0, If(ev.NewValue = CheckState.Checked, 1, -1))
                                              Dim nextCnt As Integer = Math.Max(0, clb.CheckedItems.Count + delta)
                                              updateDeleteButtonText(nextCnt)
                                          End Sub

                Dim btnKeepAndRun As New Button() With {
                    .Text = "削除せずそのまま実行",
                    .DialogResult = DialogResult.No,
                    .Location = New Point(264, 312),
                    .Size = New Size(148, 32)
                }

                Dim btnCancel As New Button() With {
                    .Text = "キャンセル",
                    .DialogResult = DialogResult.Cancel,
                    .Location = New Point(418, 312),
                    .Size = New Size(88, 32)
                }

                dlg.Controls.Add(lblMsg)
                dlg.Controls.Add(clb)
                dlg.Controls.Add(btnCheckAll)
                dlg.Controls.Add(btnUncheckAll)
                dlg.Controls.Add(btnDeleteAndRun)
                dlg.Controls.Add(btnKeepAndRun)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnDeleteAndRun
                dlg.CancelButton = btnCancel

                Dim dr As DialogResult = dlg.ShowDialog(Me)
                If dr = DialogResult.Yes Then
                    For Each item In clb.CheckedItems
                        Dim rel As String = TryCast(item, String)
                        If Not String.IsNullOrWhiteSpace(rel) Then
                            selectedToDelete.Add(rel)
                        End If
                    Next
                End If
                Return dr
            End Using
        End Function

        ''' <summary>
        ''' Step2（RAW分離・構成複製）（btnStep2）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnStep2_Click(sender As Object, e As EventArgs) Handles btnStep2.Click
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableRawWorkflow Then Return
            If _pair Is Nothing OrElse String.IsNullOrWhiteSpace(_pair.ImportFolder) OrElse Not Directory.Exists(_pair.ImportFolder) Then
                MessageBox.Show(Me, "取込元フォルダが見つかりません: " & If(_pair IsNot Nothing, _pair.ImportFolder, ""), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Dim deletedEmptyCount As Integer = 0
                Dim emptyFolders As List(Of String) = WorkflowStepsService.FindEmptySubFoldersForStep2(_pair.ImportFolder, _pair.RawFolder, _pair.DevFolder)
                If emptyFolders.Count > 0 Then
                    Dim toDelete As List(Of String) = Nothing
                    Dim choice As DialogResult = ShowEmptyFoldersConfirmDialog(emptyFolders, toDelete)
                    If choice = DialogResult.Cancel Then
                        Return
                    End If
                    If choice = DialogResult.Yes AndAlso toDelete IsNot Nothing AndAlso toDelete.Count > 0 Then
                        Dim delErrors As New List(Of String)()
                        deletedEmptyCount = WorkflowStepsService.DeleteEmptySubFoldersForStep2(_pair.ImportFolder, _pair.RawFolder, _pair.DevFolder, toDelete, delErrors)
                        AppLogger.Write("DailyWorkflowForm", String.Format("Step3 空フォルダ削除: {0}件 (エラー={1})", deletedEmptyCount, delErrors.Count), "INFO")
                        If delErrors.Count > 0 Then
                            Dim errText As String = String.Join(Environment.NewLine, delErrors.Take(8).Select(Function(x) "・" & x))
                            Dim contAns As DialogResult = MessageBox.Show(
                                Me,
                                "一部の空フォルダを削除できませんでした（使用中などの可能性があります）:" & Environment.NewLine &
                                errText & Environment.NewLine & Environment.NewLine &
                                "このまま RAW移動・構成複製を続行しますか？",
                                "空フォルダ削除の警告",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Warning)
                            If contAns <> DialogResult.Yes Then
                                ReloadTree()
                                Return
                            End If
                        End If
                    End If
                End If

                AppLogger.Write("DailyWorkflowForm", "Step3 実行開始: " & _pair.ImportFolder, "INFO")
                Dim res As Tuple(Of Integer, Integer) = WorkflowStepsService.ExecuteStep2DistributeRawAndCloneStructure(_pair.ImportFolder, _pair.RawFolder, _pair.DevFolder, _cfg)
                AppLogger.Write("DailyWorkflowForm", String.Format("Step3 完了: 空フォルダ削除={0}, RAW移動={1}, 構成複製={2}", deletedEmptyCount, res.Item1, res.Item2), "INFO")
                ReloadTree()
                Dim summaryMsg As String = If(deletedEmptyCount > 0,
                                              String.Format("空フォルダ削除: {0}件 / RAW移動: {1}ファイル / 構成複製: {2}フォルダ", deletedEmptyCount, res.Item1, res.Item2),
                                              String.Format("RAW移動: {0}ファイル / 構成複製: {1}フォルダ", res.Item1, res.Item2))
                MessageBox.Show(Me, summaryMsg, "Step 3 完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 3 エラー", "DailyWorkflowForm", ex, "btnStep2_Click")
            End Try
        End Sub

        ''' <summary>
        ''' Launch・Luminar Neo（btnLaunchLuminarNeo）のクリック時イベントを処理する（SettingsForm を開く）。
        ''' </summary>
        Private Sub btnLaunchLuminarNeo_Click(sender As Object, e As EventArgs) Handles btnLaunchLuminarNeo.Click
            ' Luminar連携が有効な場合（現像ONかつ通常モード）のみ実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsLuminarEnabled Then Return
            If _pair Is Nothing Then Return
            Try
                Dim res As LuminarNeoLaunchResult = LuminarNeoLauncherService.LaunchForDateFolder(_pair.RawFolder, _pair.ImportFolder, _cfg, copyPathToClipboard:=True)
                If Not res.Success Then
                    If String.IsNullOrWhiteSpace(res.ExePath) AndAlso Not String.IsNullOrWhiteSpace(res.TargetFolder) Then
                        Dim ans As DialogResult = MessageBox.Show(
                            Me,
                            res.ErrorMessage & Environment.NewLine & Environment.NewLine & "今すぐ設定画面を開いて Luminar Neo.exe を指定しますか？",
                            "Luminar Neo 未検出",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning)
                        If ans = DialogResult.Yes Then
                            Using dlg As New SettingsForm(_cfg, 0)
                                dlg.ShowDialog(Me)
                            End Using
                        End If
                    Else
                        MessageBox.Show(Me, res.ErrorMessage, "Luminar Neo 起動確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                    Return
                End If

                Dim clipNote As String = If(res.CopiedToClipboard,
                                            Environment.NewLine & "※対象フォルダパスをクリップボードへコピーしました（Luminar Neo のカタログ「＋フォルダを追加」で Ctrl+V 貼付できます）。",
                                            "")
                MessageBox.Show(
                    Me,
                    String.Format("Step 4: Luminar Neo を起動しました。{0}対象フォルダ ({1}): {2}{3}",
                                  Environment.NewLine, res.TargetSourceKind, res.TargetFolder, clipNote),
                    "Step 4: Luminar Neo 起動",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 4 (Luminar Neo) 起動エラー", "DailyWorkflowForm", ex, "btnLaunchLuminarNeo_Click")
            End Try
        End Sub

        ''' <summary>
        ''' Step5（書き出し監視・自動仕分け）（btnStep3）のクリック時イベントを処理する（Step3MonitorDialog を開く）。
        ''' </summary>
        Private Sub btnStep3_Click(sender As Object, e As EventArgs) Handles btnStep3.Click
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then Return
            If _pair Is Nothing Then Return
            Try
                AppLogger.Write("DailyWorkflowForm", "Step5 監視画面を開きました: " & _pair.DevFolder, "INFO")
                Using dlg As New Step3MonitorDialog(_pair.DevFolder, _pair.RawFolder, _cfg)
                    dlg.ShowDialog(Me)
                End Using
                ReloadTree()
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 5 エラー", "DailyWorkflowForm", ex, "btnStep3_Click")
            End Try
        End Sub

        ''' <summary>
        ''' Step6（取込・現像後比較）（btnStep4）のクリック時イベントを処理する（Step4CompareDialog を開く）。
        ''' </summary>
        Private Sub btnStep4_Click(sender As Object, e As EventArgs) Handles btnStep4.Click
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then Return
            If _pair Is Nothing Then Return
            Try
                AppLogger.Write("DailyWorkflowForm", "Step6 比較画面を開きました: " & _pair.DevFolder, "INFO")
                Using dlg As New Step4CompareDialog(_pair.ImportFolder, _pair.DevFolder, _cfg)
                    dlg.ShowDialog(Me)
                End Using
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 6 エラー", "DailyWorkflowForm", ex, "btnStep4_Click")
            End Try
        End Sub

        ''' <summary>
        ''' Step7（次段階移動）（btnStep5）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnStep5_Click(sender As Object, e As EventArgs) Handles btnStep5.Click
            If _pair Is Nothing OrElse _currentStage = PhotoStage.Archive Then Return
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If _currentStage = PhotoStage.Completed AndAlso _cfg IsNot Nothing AndAlso Not _cfg.EnableArchiveWorkflow Then Return
            If AppWindowManager.IsDateMoving(_pair.DateFolderName) Then
                Dim activeDlg As ArchiveMoveProgressDialog = AppWindowManager.FindActiveMoveDialogForDate(_pair.DateFolderName)
                MessageBox.Show(Me, "この日付フォルダは現在アーカイブ移動を実行中です。", "アーカイブ移動中", MessageBoxButtons.OK, MessageBoxIcon.Information)
                If activeDlg IsNot Nothing AndAlso Not activeDlg.IsDisposed Then
                    AppWindowManager.BringFormToFront(activeDlg)
                End If
                Return
            End If

            Dim nextStageLabel As String = If(_currentStage = PhotoStage.Working, _cfg.GetStageDisplayLabel(PhotoStage.Completed), _cfg.GetStageDisplayLabel(PhotoStage.Archive))
            Dim ans As DialogResult = MessageBox.Show(Me,
                                                      String.Format("この日付フォルダ（{0}）を「{1}」へ移動し、SQLite DB・Excel台帳を更新しますか？{2}（移動は別ウィンドウで実行され、移動中も他画面を操作できます）",
                                                                    _pair.DateFolderName, nextStageLabel, Environment.NewLine),
                                                      "Step 7 確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If ans <> DialogResult.Yes Then Return
            Try
                Dim dateFolderName As String = _pair.DateFolderName
                Dim stageSnapshot As PhotoStage = _currentStage
                Dim impPath As String = _pair.ImportFolder
                Dim rawPath As String = _pair.RawFolder
                Dim devPath As String = _pair.DevFolder
                Dim cfgSnapshot As AppConfig = _cfg

                AppLogger.Write("DailyWorkflowForm", String.Format("Step7 バックグラウンド段階移動開始: Date={0}, CurrentStage={1}", dateFolderName, stageSnapshot.ToString()), "INFO")
                AppWindowManager.StartBackgroundArchiveMove(
                    String.Format("Step 7: アーカイブ移動（{0} へ）", nextStageLabel),
                    String.Format("対象: {0}  →  {1}", dateFolderName, nextStageLabel),
                    New String() {dateFolderName},
                    Function(logCb, progCb, cancelCb) WorkflowStepsService.ExecuteStep5AdvanceStage(
                        dateFolderName, stageSnapshot, impPath, rawPath, devPath, cfgSnapshot, logCb, progCb, cancelCb),
                    Nothing,
                    Nothing,
                    Sub(completedDlg)
                        If completedDlg.LastError IsNot Nothing Then
                            AppLogger.WriteError("DailyWorkflowForm", completedDlg.LastError, "Step7.BackgroundMove")
                        ElseIf completedDlg.WasCancelled Then
                            AppLogger.Write("DailyWorkflowForm", String.Format("Step7 段階移動を中止しました: Date={0}", dateFolderName), "WARN")
                        Else
                            Dim filesCnt As Integer = If(completedDlg.LastProgress IsNot Nothing, completedDlg.LastProgress.TotalFiles, 0)
                            AppLogger.Write("DailyWorkflowForm", String.Format("Step7 段階移動完了: Date={0}, MovedRoots={1}, Files={2}", dateFolderName, completedDlg.MovedCount, filesCnt), "INFO")
                        End If
                    End Sub)

                ' 移動対象となるこの日付のワークフロー画面・プロパティ画面のみ閉じ、他画面の操作を継続可能にする
                AppWindowManager.CloseOpenEditorsAndWorkflowsForDates(New String() {dateFolderName})
                If Not IsDisposed Then Close()
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "Step 7 エラー", "DailyWorkflowForm", ex, "btnStep5_Click")
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・写真・写真情報・エディタについて対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Private Sub OpenSelectedPhotoInfoEditor()
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim pathStr As String = If(meta IsNot Nothing, meta.FolderPath, "")
            If String.IsNullOrWhiteSpace(pathStr) OrElse Not Directory.Exists(pathStr) Then
                MessageBox.Show(Me, "編集するフォルダをツリーから選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim initPersonIdx As Integer = If(meta IsNot Nothing AndAlso meta.IsPersonNode AndAlso meta.PersonIndex >= 0, meta.PersonIndex, 0)
            Try
                AppLogger.Write("DailyWorkflowForm", "被写体プロパティ画面を開きました: " & pathStr, "INFO")
                AppWindowManager.OpenEditor(pathStr, _cfg, initPersonIdx)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Me, "プロパティ画面起動エラー", "DailyWorkflowForm", ex, "OpenSelectedPhotoInfoEditor")
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・写真・ギャラリーについて対象フォルダ・画面・外部ツールを開く（PhotoThumbnailGalleryDialog を開く・エラー時はログ記録）。
        ''' </summary>
        Private Sub OpenSelectedPhotoGallery()
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim relSub As String = If(meta IsNot Nothing AndAlso Not meta.IsDateRoot AndAlso Not String.IsNullOrWhiteSpace(meta.RelSubPath),
                                      meta.RelSubPath.Trim().Trim("\"c, "/"c),
                                      "")
            Dim pathStr As String = If(meta IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(meta.FolderPath),
                                       meta.FolderPath,
                                       ResolvePreferredSubFolderPath(relSub))

            Dim galleryPair As New FolderPair() With {
                .TargetFolder = pathStr,
                .DateFolderName = If(_pair IsNot Nothing, _pair.DateFolderName, ""),
                .SubFolderRelative = relSub,
                .ImportFolder = If(_pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.ImportFolder),
                                   If(String.IsNullOrWhiteSpace(relSub), _pair.ImportFolder, Path.Combine(_pair.ImportFolder, relSub)),
                                   ""),
                .RawFolder = If(_pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.RawFolder),
                                If(String.IsNullOrWhiteSpace(relSub), _pair.RawFolder, Path.Combine(_pair.RawFolder, relSub)),
                                ""),
                .DevFolder = If(_pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DevFolder),
                                If(String.IsNullOrWhiteSpace(relSub), _pair.DevFolder, Path.Combine(_pair.DevFolder, relSub)),
                                "")
            }

            Dim hasAny As Boolean = (Not String.IsNullOrWhiteSpace(galleryPair.DevFolder) AndAlso Directory.Exists(galleryPair.DevFolder)) OrElse
                                    (Not String.IsNullOrWhiteSpace(galleryPair.ImportFolder) AndAlso Directory.Exists(galleryPair.ImportFolder)) OrElse
                                    (Not String.IsNullOrWhiteSpace(pathStr) AndAlso Directory.Exists(pathStr))
            If Not hasAny Then
                MessageBox.Show(Me, "サムネイル一覧を表示するフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim titleSuffix As String = If(Not String.IsNullOrWhiteSpace(relSub),
                                           String.Format("{0}\{1}", galleryPair.DateFolderName, relSub),
                                           galleryPair.DateFolderName)
            Try
                Dim initSrc As String = If(_cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow, "Import", "")
                Using dlg As New PhotoThumbnailGalleryDialog(galleryPair, pathStr, initSrc, 0, titleSuffix)
                    dlg.ShowDialog(Me)
                End Using
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "OpenSelectedPhotoGallery")
                MessageBox.Show(Me, "写真サムネイル一覧の表示中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・ギガファイル便についてメッセージまたは通知を送信する（GigaFileUploadForm を開く）。
        ''' </summary>
        Private Sub SendSelectedToGigaFile()
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim pathStr As String = If(meta IsNot Nothing, meta.FolderPath, ResolvePreferredSubFolderPath(""))
            If String.IsNullOrWhiteSpace(pathStr) OrElse Not Directory.Exists(pathStr) Then
                MessageBox.Show(Me, "ギガファイル便で送信するフォルダをツリーから選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Using dlg As New GigaFileUploadForm(_cfg, New String() {pathStr})
                    dlg.OnOpenMessageComposer =
                        Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                            Using compDlg As New MessageComposerForm(folders, _cfg, linkType, pw, exp)
                                compDlg.ShowDialog(dlg)
                            End Using
                        End Sub
                    dlg.ShowDialog(Me)
                End Using
                ReloadTree(If(meta IsNot Nothing, meta.RelSubPath, ""))
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "SendSelectedToGigaFile")
                MessageBox.Show(Me, "ギガファイル便画面の表示中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・Picolinについてメッセージまたは通知を送信する（PicolinAssistDialog を開く）。
        ''' </summary>
        Private Sub SendSelectedToPicolin()
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim pathStr As String = If(meta IsNot Nothing, meta.FolderPath, ResolvePreferredSubFolderPath(""))
            If String.IsNullOrWhiteSpace(pathStr) OrElse Not Directory.Exists(pathStr) Then
                MessageBox.Show(Me, "Picolin 連携を行うフォルダをツリーから選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Using dlg As New PicolinAssistDialog(_cfg, New String() {pathStr})
                    dlg.OnOpenMessageComposer =
                        Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                            Using compDlg As New MessageComposerForm(folders, _cfg, linkType, pw, exp)
                                compDlg.ShowDialog(dlg)
                            End Using
                        End Sub
                    dlg.ShowDialog(Me)
                End Using
                ReloadTree(If(meta IsNot Nothing, meta.RelSubPath, ""))
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "SendSelectedToPicolin")
                MessageBox.Show(Me, "Picolin 連携画面の表示中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・エクスプローラーについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub OpenSelectedInExplorer()
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim pathStr As String = If(meta IsNot Nothing, meta.FolderPath, ResolvePreferredSubFolderPath(""))
            If String.IsNullOrWhiteSpace(pathStr) OrElse Not Directory.Exists(pathStr) Then
                MessageBox.Show(Me, "開くフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & pathStr & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・サブ・フォルダについてファイルまたはフォルダ名を変更する（エラー時はログ記録）。
        ''' </summary>
        Private Sub RenameSelectedSubFolder()
            If _pair Is Nothing Then Return
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            If meta Is Nothing OrElse meta.IsDateRoot OrElse String.IsNullOrWhiteSpace(meta.RelSubPath) Then
                MessageBox.Show(Me, "リネームする子フォルダを選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim oldRel As String = meta.RelSubPath.Trim().Trim("\"c, "/"c)
            Dim oldLeaf As String = Path.GetFileName(oldRel)
            Dim parentRel As String = Path.GetDirectoryName(oldRel)

            Dim rawNew As String = ShowInputDialog("新しいフォルダ名を入力してください（3ルート同時に変更されます）", "3ルート一括リネーム", oldLeaf)
            If rawNew Is Nothing Then Return
            Dim newLeaf As String = rawNew.Trim()
            If String.IsNullOrWhiteSpace(newLeaf) OrElse String.Equals(oldLeaf, newLeaf, StringComparison.OrdinalIgnoreCase) Then Return
            If newLeaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Then
                MessageBox.Show(Me, "フォルダ名に使用できない文字が含まれています。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim newRel As String = If(String.IsNullOrWhiteSpace(parentRel), newLeaf, Path.Combine(parentRel, newLeaf))
            Try
                Dim renamed As Integer = WorkflowStepsService.RenameSubFolderAcrossRoots(_pair.DateFolderName, oldRel, newRel, _pair.ImportFolder, _pair.RawFolder, _pair.DevFolder, _cfg)
                ReloadTree(newRel)
                MessageBox.Show(Me, String.Format("{0} ルートでフォルダ名を変更し、台帳を同期しました。", renamed), "リネーム完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "RenameSelectedSubFolder")
                MessageBox.Show(Me, "フォルダ名の変更中にエラーが発生しました: " & ex.Message, "リネームエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' フォルダ・リネーム・被写体（人物）・ダイアログについて対象フォルダ・画面・外部ツールを開く（FolderRenameDialog を開く・エラー時はログ記録）。
        ''' </summary>
        Private Sub OpenFolderRenameByPersonDialog(preselectSelectedNodeOnly As Boolean)
            If _pair Is Nothing OrElse String.IsNullOrWhiteSpace(_pair.DateFolderName) Then Return

            Dim preselectRel As String = ""
            If preselectSelectedNodeOnly Then
                Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
                If meta Is Nothing OrElse meta.IsDateRoot OrElse String.IsNullOrWhiteSpace(meta.RelSubPath) Then
                    MessageBox.Show(Me,
                                    "日付フォルダ名は変更対象外です。" & Environment.NewLine &
                                    "子フォルダまたは孫フォルダを選択するか、下の「名前/キャラ変更(3同期)」ボタンから一括変更してください。",
                                    "日付フォルダは対象外",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Information)
                    Return
                End If
                preselectRel = meta.RelSubPath.Trim().Trim("\"c, "/"c)
            End If

            Try
                Dim opts As FolderRenameOptions = FolderRenameService.CreateOptionsFromConfig(_cfg)
                Dim plans As List(Of FolderRenamePlanItem) = FolderRenameService.BuildPlansForDateFolder(
                    _pair.ImportFolder,
                    _pair.RawFolder,
                    _pair.DevFolder,
                    opts,
                    preselectRel)

                If plans.Count = 0 Then
                    MessageBox.Show(Me, "変更対象となる子フォルダ・孫フォルダが見つかりません（日付フォルダは対象外です）。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If

                Using dlg As New FolderRenameDialog(_pair.DateFolderName, _pair.ImportFolder, _pair.RawFolder, _pair.DevFolder, plans, _cfg, isSingleMode:=False)
                    If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
                    Dim res As FolderRenameBatchResult = dlg.ExecutionResult
                    ReloadTree()
                    If res Is Nothing Then Return

                    Dim lines As New List(Of String)()
                    lines.Add(String.Format("フォルダ名変更完了: {0} 件（取込・現像後・RAW 連動）", res.RenamedItems.Count))
                    lines.Add(String.Format("Excel台帳更新: {0} 行", res.LedgerUpdatedRows))
                    If res.SkippedItems.Count > 0 Then
                        lines.Add(String.Format("スキップ: {0} 件", res.SkippedItems.Count))
                    End If
                    If res.Errors.Count > 0 Then
                        lines.Add("")
                        lines.Add("エラー:")
                        For Each errLine In res.Errors.Take(10)
                            lines.Add("・" & errLine)
                        Next
                    End If
                    MessageBox.Show(Me, String.Join(Environment.NewLine, lines), "名前/キャラ フォルダ名変更結果", MessageBoxButtons.OK, If(res.Errors.Count > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))
                End Using
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "OpenFolderRenameByPersonDialog")
                MessageBox.Show(Me, "名前/キャラによるフォルダ名変更画面の実行中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Ctx・Copy・取込元・MEGA・Clickについて非同期でイベント発生時の後続処理を実行する（クリップボード操作を行う・エラー時はログ記録）。
        ''' </summary>
        Private Async Sub OnCtxCopyImportMegaClick(sender As Object, e As EventArgs)
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
            Dim meta As TreeNodeMeta = GetSelectedNodeMeta()
            Dim relSub As String = If(meta IsNot Nothing, If(meta.RelSubPath, "").Trim().Trim("\"c, "/"c), "")
            Dim importDir As String = ""
            If _pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.ImportFolder) Then
                importDir = If(String.IsNullOrWhiteSpace(relSub), _pair.ImportFolder, Path.Combine(_pair.ImportFolder, relSub))
            End If
            If String.IsNullOrWhiteSpace(importDir) OrElse Not Directory.Exists(importDir) Then
                MessageBox.Show(Me, "選択フォルダに対応する取込後（Import）フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If Not MegaService.HasRealDataFiles(importDir) Then
                MessageBox.Show(Me, String.Format("取込後フォルダ「{0}」に実ファイルが存在しません。", Path.GetFileName(importDir)), "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Cursor = Cursors.WaitCursor
            If _lblMegaStatusBar IsNot Nothing Then
                _lblMegaStatusBar.Text = String.Format("取込後MEGAリンク取得中（非保存・コピー専用）: {0}", Path.GetFileName(importDir))
            End If
            Try
                Dim res As MegaExportResult = Nothing
                Using MegaBackgroundQueueService.BeginBusyScope()
                    Using cts As New CancellationTokenSource(TimeSpan.FromSeconds(65))
                        res = Await MegaService.GetOrCreateImportShareLinkAsync(importDir, _cfg, Nothing, cts.Token)
                    End Using
                End Using

                If res IsNot Nothing AndAlso res.Success AndAlso Not String.IsNullOrWhiteSpace(res.ShareUrl) Then
                    Clipboard.SetText(res.ShareUrl.Trim())
                    MessageBox.Show(Me,
                        "取込後フォルダのMEGAリンクを取得し、クリップボードへコピーしました。" & ControlChars.CrLf &
                        "※写真情報.txt・DB・台帳には保存していません。" & ControlChars.CrLf & ControlChars.CrLf &
                        res.ShareUrl,
                        "取込後MEGAリンクコピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    Dim diag As String = If(res IsNot Nothing, res.Diagnostics, "詳細不明")
                    MessageBox.Show(Me,
                        "取込後フォルダのMEGAリンクを取得できませんでした。" & ControlChars.CrLf &
                        "（設定画面の「取込後MEGAリモート」もご確認ください）" & ControlChars.CrLf & ControlChars.CrLf &
                        diag,
                        "MEGA取得失敗", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "OnCtxCopyImportMegaClick")
                MessageBox.Show(Me, "取込後MEGAリンクの取得中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                Cursor = Cursors.Default
                UpdateMegaQueueStatusLabel(MegaBackgroundQueueService.GetCurrentStatus())
            End Try
        End Sub

        ''' <summary>
        ''' Real・Folders・Recursiveについて対象データを収集する。
        ''' </summary>
        Private Sub CollectRealFoldersRecursive(node As TreeNode, folderList As List(Of String), seen As HashSet(Of String))
            If node Is Nothing Then Return
            Dim meta As TreeNodeMeta = TryCast(node.Tag, TreeNodeMeta)

            ' 子・孫フォルダが存在する場合は原則リーフ（子、孫があれば孫）を優先して収集する
            Dim hasChildFolderNode As Boolean = False
            For Each child As TreeNode In node.Nodes
                Dim childMeta As TreeNodeMeta = TryCast(child.Tag, TreeNodeMeta)
                If childMeta IsNot Nothing AndAlso Not childMeta.IsPersonNode Then
                    hasChildFolderNode = True
                    Exit For
                End If
            Next

            If meta IsNot Nothing AndAlso Not meta.IsPersonNode AndAlso Not String.IsNullOrWhiteSpace(meta.FolderPath) Then
                Dim shouldInclude As Boolean
                If meta.IsDateRoot Then
                    shouldInclude = (Not hasChildFolderNode) OrElse Not String.IsNullOrWhiteSpace(FindExistingPhotoInfoTxt(""))
                Else
                    shouldInclude = (Not hasChildFolderNode) OrElse Not String.IsNullOrWhiteSpace(FindExistingPhotoInfoTxt(meta.RelSubPath))
                End If
                If shouldInclude AndAlso seen.Add(meta.FolderPath) Then
                    folderList.Add(meta.FolderPath)
                End If
            End If
            For Each child As TreeNode In node.Nodes
                CollectRealFoldersRecursive(child, folderList, seen)
            Next
        End Sub

        ''' <summary>
        ''' 送付メッセージ・送付メッセージ作成・撮影日について対象フォルダ・画面・外部ツールを開く（MessageComposerForm を開く・エラー時はログ記録）。
        ''' </summary>
        Private Sub OpenMessageComposerForDate()
            Dim folderList As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If tvFolders.Nodes.Count > 0 Then
                CollectRealFoldersRecursive(tvFolders.Nodes(0), folderList, seen)
                If folderList.Count = 0 Then
                    Dim rootMeta As TreeNodeMeta = TryCast(tvFolders.Nodes(0).Tag, TreeNodeMeta)
                    If rootMeta IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rootMeta.FolderPath) Then
                        folderList.Add(rootMeta.FolderPath)
                    End If
                End If
            End If
            If folderList.Count = 0 Then
                MessageBox.Show(Me, "メッセージ作成対象のフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Using dlg As New MessageComposerForm(folderList, _cfg)
                    dlg.ShowDialog(Me)
                End Using
                ReloadTree()
                EnqueueCurrentDateDevFoldersForMega()
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "OpenMessageComposerForDate")
                MessageBox.Show(Me, "メッセージ作成画面の実行中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のツリーノード選択確定時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_AfterSelect(sender As Object, e As TreeViewEventArgs) Handles tvFolders.AfterSelect
            If e Is Nothing OrElse e.Node Is Nothing Then Return
            Dim meta As TreeNodeMeta = TryCast(e.Node.Tag, TreeNodeMeta)
            If meta Is Nothing Then Return
            If Not String.IsNullOrWhiteSpace(meta.TopChildRel) Then
                _selectedChildSceneRel = meta.TopChildRel
                If rdoPatternB.Checked Then
                    UpdateSceneModeUi(True)
                End If
            End If
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のツリーノードクリック時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_NodeMouseClick(sender As Object, e As TreeNodeMouseClickEventArgs) Handles tvFolders.NodeMouseClick
            If e.Button = MouseButtons.Right AndAlso e.Node IsNot Nothing Then
                tvFolders.SelectedNode = e.Node
            End If
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のツリーノードダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_NodeMouseDoubleClick(sender As Object, e As TreeNodeMouseClickEventArgs) Handles tvFolders.NodeMouseDoubleClick
            If e.Button <> MouseButtons.Left Then Return
            If e.Node IsNot Nothing Then tvFolders.SelectedNode = e.Node
            BeginInvoke(Sub()
                            If IsDisposed OrElse Disposing Then Return
                            OpenSelectedPhotoInfoEditor()
                        End Sub)
        End Sub

        ''' <summary>
        ''' Edit・写真・写真情報（btnEditPhotoInfo）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnEditPhotoInfo_Click(sender As Object, e As EventArgs) Handles btnEditPhotoInfo.Click
            OpenSelectedPhotoInfoEditor()
        End Sub

        ''' <summary>
        ''' 写真・ギャラリー（btnPhotoGallery）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnPhotoGallery_Click(sender As Object, e As EventArgs) Handles btnPhotoGallery.Click
            OpenSelectedPhotoGallery()
        End Sub

        ''' <summary>
        ''' Send・ギガファイル便（btnSendGiga）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSendGiga_Click(sender As Object, e As EventArgs) Handles btnSendGiga.Click
            SendSelectedToGigaFile()
        End Sub

        ''' <summary>
        ''' Send・Picolin（btnSendPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSendPicolin_Click(sender As Object, e As EventArgs) Handles btnSendPicolin.Click
            SendSelectedToPicolin()
        End Sub

        ''' <summary>
        ''' Compose・送付メッセージ（btnComposeMessage）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnComposeMessage_Click(sender As Object, e As EventArgs) Handles btnComposeMessage.Click
            OpenMessageComposerForDate()
        End Sub

        ''' <summary>
        ''' Open・エクスプローラー（btnOpenExplorer）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenExplorer_Click(sender As Object, e As EventArgs) Handles btnOpenExplorer.Click
            OpenSelectedInExplorer()
        End Sub

        ''' <summary>
        ''' リネーム・サブ（btnRenameSub）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRenameSub_Click(sender As Object, e As EventArgs) Handles btnRenameSub.Click
            RenameSelectedSubFolder()
        End Sub

        ''' <summary>
        ''' リネーム・被写体（人物）（btnRenameByPerson）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRenameByPerson_Click(sender As Object, e As EventArgs) Handles btnRenameByPerson.Click
            OpenFolderRenameByPersonDialog(preselectSelectedNodeOnly:=False)
        End Sub

        ''' <summary>
        ''' Reload・フォルダツリー（btnReloadTree）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnReloadTree_Click(sender As Object, e As EventArgs) Handles btnReloadTree.Click
            ReloadTree()
        End Sub

        ''' <summary>
        ''' Ctx・Edit・写真・写真情報（mnuCtxEditPhotoInfo）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxEditPhotoInfo_Click(sender As Object, e As EventArgs) Handles mnuCtxEditPhotoInfo.Click
            OpenSelectedPhotoInfoEditor()
        End Sub

        ''' <summary>
        ''' Ctx・写真・ギャラリー（mnuCtxPhotoGallery）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxPhotoGallery_Click(sender As Object, e As EventArgs) Handles mnuCtxPhotoGallery.Click
            OpenSelectedPhotoGallery()
        End Sub

        ''' <summary>
        ''' Ctx・取込元・Sort（mnuCtxImportSort）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxImportSort_Click(sender As Object, e As EventArgs) Handles mnuCtxImportSort.Click
            OpenImportSortDialog()
        End Sub

        ''' <summary>
        ''' Ctx・Send・ギガファイル便（mnuCtxSendGiga）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxSendGiga_Click(sender As Object, e As EventArgs) Handles mnuCtxSendGiga.Click
            SendSelectedToGigaFile()
        End Sub

        ''' <summary>
        ''' Ctx・Send・Picolin（mnuCtxSendPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxSendPicolin_Click(sender As Object, e As EventArgs) Handles mnuCtxSendPicolin.Click
            SendSelectedToPicolin()
        End Sub

        ''' <summary>
        ''' Ctx・Compose・送付メッセージ（mnuCtxComposeMessage）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxComposeMessage_Click(sender As Object, e As EventArgs) Handles mnuCtxComposeMessage.Click
            OpenMessageComposerForDate()
        End Sub

        ''' <summary>
        ''' Ctx・Open・エクスプローラー（mnuCtxOpenExplorer）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxOpenExplorer_Click(sender As Object, e As EventArgs) Handles mnuCtxOpenExplorer.Click
            OpenSelectedInExplorer()
        End Sub

        ''' <summary>
        ''' Ctx・リネーム・サブ（mnuCtxRenameSub）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxRenameSub_Click(sender As Object, e As EventArgs) Handles mnuCtxRenameSub.Click
            RenameSelectedSubFolder()
        End Sub

        ''' <summary>
        ''' Ctx・リネーム・被写体（人物）（mnuCtxRenameByPerson）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuCtxRenameByPerson_Click(sender As Object, e As EventArgs) Handles mnuCtxRenameByPerson.Click
            OpenFolderRenameByPersonDialog(preselectSelectedNodeOnly:=True)
        End Sub

        ''' <summary>
        ''' Open・マスター管理（btnOpenMaster）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnOpenMaster_Click(sender As Object, e As EventArgs) Handles btnOpenMaster.Click
            Try
                Dim focusDate As String = If(_pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DateFolderName),
                                             _pair.DateFolderName,
                                             GetNavigationDateKey())
                Dim stageHint As String = _currentStage.ToString()
                AppWindowManager.OpenMaster(_cfg, focusDate, stageHint)
            Catch ex As Exception
                AppLogger.WriteError("DailyWorkflowForm", ex, "btnOpenMaster_Click")
                MessageBox.Show(Me, "マスター管理画面の起動中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

    End Class

End Namespace
