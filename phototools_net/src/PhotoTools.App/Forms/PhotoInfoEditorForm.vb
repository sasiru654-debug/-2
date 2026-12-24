Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoInfoEditorForm.vb
'   被写体フォルダごとの 写真情報.txt を編集するプロパティ画面。人物・作品・キャラ・X履歴補完・AI検索・サンプル画像/RAWプレビュー・送付作成連携を提供する。
' ============================================================================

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

    ''' <summary>
    ''' 被写体フォルダごとの 写真情報.txt を編集するプロパティ画面。人物・作品・キャラ・X履歴補完・AI検索・サンプル画像/RAWプレビュー・送付作成連携を提供する。
    ''' </summary>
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
        Private _sameDayFolders As List(Of SameDayFolderItem) = New List(Of SameDayFolderItem)()
        Private _currentFolderNavIndex As Integer = -1

        ' Googleドライブ共有リンク行（設定で ON 時のみ表示・コード生成）
        Private _lblGoogleDrive As Label
        Private _txtGoogleDrive As TextBox
        Private _btnGetGoogleDrive As Button
        Private _btnCopyGoogleDrive As Button
        Private _btnOpenGoogleDrive As Button

        ''' <summary>
        ''' PhotoInfoEditorForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _targetFolder = ""
            InitializeComponent()
            EnsureGoogleDriveControls()
        End Sub

        ''' <summary>
        ''' PhotoInfoEditorForm のインスタンスを初期化する（引数: targetFolder、cfg、initialPersonIndex）。
        ''' </summary>
        Public Sub New(targetFolder As String, cfg As AppConfig, Optional initialPersonIndex As Integer = 0)
            _cfg = If(cfg, ConfigService.Load())
            _targetFolder = If(targetFolder, "")
            _initialPersonIdx = Math.Max(0, initialPersonIndex)
            InitializeComponent()
            EnsureGoogleDriveControls()
        End Sub

        Private Sub EnsureGoogleDriveControls()
            If _txtGoogleDrive IsNot Nothing Then Return

            _lblGoogleDrive = New Label() With {
                .Name = "lblGoogleDrive",
                .Text = "Googleドライブ:",
                .Location = New Point(15, 172),
                .Size = New Size(88, 22)
            }
            _txtGoogleDrive = New TextBox() With {
                .Name = "txtGoogleDrive",
                .Location = New Point(105, 169),
                .Size = New Size(333, 23)
            }
            AddHandler _txtGoogleDrive.TextChanged, Sub(s, ev)
                                                        If Not _isLoadingUi Then _isDirty = True
                                                    End Sub

            _btnGetGoogleDrive = New Button() With {
                .Name = "btnGetGoogleDrive",
                .Text = "リンク取得",
                .Location = New Point(444, 168),
                .Size = New Size(106, 27),
                .BackColor = Color.FromArgb(220, 252, 231),
                .UseVisualStyleBackColor = False
            }
            AddHandler _btnGetGoogleDrive.Click, AddressOf OnGetGoogleDriveClick

            _btnCopyGoogleDrive = New Button() With {
                .Name = "btnCopyGoogleDrive",
                .Text = "コピー",
                .Location = New Point(555, 168),
                .Size = New Size(58, 27),
                .UseVisualStyleBackColor = True
            }
            AddHandler _btnCopyGoogleDrive.Click, AddressOf OnCopyGoogleDriveClick

            _btnOpenGoogleDrive = New Button() With {
                .Name = "btnOpenGoogleDrive",
                .Text = "開く",
                .Location = New Point(618, 168),
                .Size = New Size(60, 27),
                .UseVisualStyleBackColor = True
            }
            AddHandler _btnOpenGoogleDrive.Click, AddressOf OnOpenGoogleDriveClick

            Me.Controls.Add(_lblGoogleDrive)
            Me.Controls.Add(_txtGoogleDrive)
            Me.Controls.Add(_btnGetGoogleDrive)
            Me.Controls.Add(_btnCopyGoogleDrive)
            Me.Controls.Add(_btnOpenGoogleDrive)
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・モード・UIについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyFeatureAndModeUi()
            If _cfg Is Nothing Then Return
            EnsureGoogleDriveControls()

            Dim showMega As Boolean = _cfg.IsMegaEnabled
            Dim showGoogleDrive As Boolean = _cfg.IsGoogleDriveEnabled

            If lblMega IsNot Nothing Then lblMega.Visible = showMega
            If txtMega IsNot Nothing Then txtMega.Visible = showMega
            If btnGetMega IsNot Nothing Then btnGetMega.Visible = showMega
            If btnCopyMega IsNot Nothing Then btnCopyMega.Visible = showMega
            If btnOpenMega IsNot Nothing Then btnOpenMega.Visible = showMega

            If _lblGoogleDrive IsNot Nothing Then _lblGoogleDrive.Visible = showGoogleDrive
            If _txtGoogleDrive IsNot Nothing Then _txtGoogleDrive.Visible = showGoogleDrive
            If _btnGetGoogleDrive IsNot Nothing Then _btnGetGoogleDrive.Visible = showGoogleDrive
            If _btnCopyGoogleDrive IsNot Nothing Then _btnCopyGoogleDrive.Visible = showGoogleDrive
            If _btnOpenGoogleDrive IsNot Nothing Then _btnOpenGoogleDrive.Visible = showGoogleDrive

            ' リンク行・メモ欄・人物グループの縦位置を動的リフロー（ON/OFF に応じて余白詰め・重なり防止）
            Dim curY As Integer = 135
            If showMega Then
                If lblMega IsNot Nothing Then lblMega.Top = curY + 3
                If txtMega IsNot Nothing Then txtMega.Top = curY
                If btnGetMega IsNot Nothing Then btnGetMega.Top = curY - 1
                If btnCopyMega IsNot Nothing Then btnCopyMega.Top = curY - 1
                If btnOpenMega IsNot Nothing Then btnOpenMega.Top = curY - 1
                curY += 34
            End If
            If showGoogleDrive Then
                If _lblGoogleDrive IsNot Nothing Then _lblGoogleDrive.Top = curY + 3
                If _txtGoogleDrive IsNot Nothing Then _txtGoogleDrive.Top = curY
                If _btnGetGoogleDrive IsNot Nothing Then _btnGetGoogleDrive.Top = curY - 1
                If _btnCopyGoogleDrive IsNot Nothing Then _btnCopyGoogleDrive.Top = curY - 1
                If _btnOpenGoogleDrive IsNot Nothing Then _btnOpenGoogleDrive.Top = curY - 1
                curY += 34
            End If

            If lblGiga IsNot Nothing Then lblGiga.Top = curY + 3
            If txtGiga IsNot Nothing Then txtGiga.Top = curY
            If btnSendGiga IsNot Nothing Then btnSendGiga.Top = curY - 1
            If btnCopyGiga IsNot Nothing Then btnCopyGiga.Top = curY - 1
            curY += 34

            If lblPicolin IsNot Nothing Then lblPicolin.Top = curY + 3
            If txtPicolin IsNot Nothing Then txtPicolin.Top = curY
            If btnSendPicolin IsNot Nothing Then btnSendPicolin.Top = curY - 1
            If btnCopyPicolin IsNot Nothing Then btnCopyPicolin.Top = curY - 1
            If btnOpenPicolin IsNot Nothing Then btnOpenPicolin.Top = curY - 1
            curY += 34

            Dim memoHeight As Integer = If(showMega AndAlso showGoogleDrive, 44, 52)
            If lblMemo IsNot Nothing Then lblMemo.Top = curY + 3
            If txtMemo IsNot Nothing Then
                txtMemo.Top = curY
                txtMemo.Height = memoHeight
            End If
            curY += memoHeight + 11

            If grpPerson IsNot Nothing Then
                grpPerson.Top = curY
                grpPerson.Height = Math.Max(260, 622 - curY)
                If txtComment IsNot Nothing Then
                    txtComment.Height = Math.Max(70, grpPerson.Height - txtComment.Top - 18)
                End If
            End If

            ' Gemini AI キャラ名検索ボタンは配布モードで非表示
            If btnLookupChar IsNot Nothing Then
                btnLookupChar.Visible = _cfg.IsGeminiAiEnabled
                btnLookupChar.Enabled = _cfg.IsGeminiAiEnabled
            End If

            If btnOpenDevFolder IsNot Nothing Then
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If _cfg.EnableDevelopWorkflow Then
                    btnOpenDevFolder.Text = "現像後を開く"
                    toolTip1.SetToolTip(btnOpenDevFolder, "対象フォルダ（現像後優先）をエクスプローラーで開きます")
                Else
                    btnOpenDevFolder.Text = "対象を開く"
                    toolTip1.SetToolTip(btnOpenDevFolder, "対象の取込フォルダをエクスプローラーで開きます（現像機能OFF）")
                End If
            End If
            If btnCreateMessage IsNot Nothing AndAlso Not showMega Then
                toolTip1.SetToolTip(btnCreateMessage, "このフォルダの送付メッセージを作成します（送付済み連動対応）")
            End If
        End Sub

        ''' <summary>
        ''' PhotoInfoEditorForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub PhotoInfoEditorForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicPhotoInfo)
            If Me.Controls("btnContextHelp") Is Nothing AndAlso btnOpenWorkflow IsNot Nothing AndAlso cmbFolderNav IsNot Nothing AndAlso btnNextFolder IsNot Nothing Then
                Const helpShift As Integer = 82
                cmbFolderNav.Width = Math.Max(220, cmbFolderNav.Width - helpShift)
                btnNextFolder.Left -= helpShift
                btnOpenWorkflow.Left -= helpShift
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicPhotoInfo, "? ヘルプ", 76, 28, darkTheme:=False)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Location = New System.Drawing.Point(btnOpenWorkflow.Right + 6, btnOpenWorkflow.Top)
                Me.Controls.Add(btnHelp)
            End If
            ApplyFeatureAndModeUi()
            UiToolTipService.Attach(Me)
            LoadFolderIntoEditor(_targetFolder, _initialPersonIdx)
        End Sub

        ''' <summary>
        ''' Preferred・ディレクトリについて対象パスや設定値を解決する。
        ''' </summary>
        Private Function ResolvePreferredDir() As String
            If _pair IsNot Nothing Then
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                    If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder) Then Return _pair.ImportFolder
                    If Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso Directory.Exists(_pair.TargetFolder) Then Return _pair.TargetFolder
                Else
                    If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso Directory.Exists(_pair.DevFolder) Then Return _pair.DevFolder
                    If Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso Directory.Exists(_pair.TargetFolder) Then Return _pair.TargetFolder
                    If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso Directory.Exists(_pair.ImportFolder) Then Return _pair.ImportFolder
                End If
            End If
            If Not String.IsNullOrWhiteSpace(_targetFolder) AndAlso Directory.Exists(_targetFolder) Then Return _targetFolder
            Return ""
        End Function

        ''' <summary>
        ''' Navigation・フォルダ・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetNavigationFolderKey() As String
            Dim p As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(p) Then p = _targetFolder
            Return ConfigService.NormalizeDirPath(p)
        End Function

        ''' <summary>
        ''' Navigation・撮影日・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetNavigationDateKey() As String
            If _pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_pair.DateFolderName) Then
                Return AppWindowManager.NormalizeDateKeyFromInput(_pair.DateFolderName)
            End If
            Return AppWindowManager.ResolveWorkflowDateKey(ResolveParentDateFolderForWorkflow(), _cfg)
        End Function

        ''' <summary>
        ''' 被写体（人物）・インデックス・有効について項目を選択状態にする。
        ''' </summary>
        Public Sub SelectPersonIndexIfValid(personIndex As Integer)
            If IsDisposed OrElse Disposing OrElse _doc Is Nothing OrElse _doc.Persons Is Nothing Then Return
            If personIndex >= 0 AndAlso personIndex < _doc.Persons.Count AndAlso personIndex <> _currentPersonIdx Then
                CommitCurrentPersonFromUi()
                _currentPersonIdx = personIndex
                RefreshPersonCombo()
                LoadPersonIntoUi(_currentPersonIdx)
            End If
        End Sub

        ''' <summary>
        ''' 外部アプリ・撮影シーン・更新について設定や変更内容を反映・適用する。
        ''' </summary>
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

        ''' <summary>
        ''' 親・撮影日・フォルダ・ワークフローについて対象パスや設定値を解決する。
        ''' </summary>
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

        ''' <summary>
        ''' Copy・クリップボードについて例外を抑止しつつ安全に取得・実行を試みる（クリップボード操作を行う・エラー時はログ記録）。
        ''' </summary>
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

        ''' <summary>
        ''' フォルダ・Into・エディタについて読み込み、画面または内部状態へ反映する（写真情報.txt を操作）。
        ''' </summary>
        Private Sub LoadFolderIntoEditor(folderPath As String, Optional selectPersonIndex As Integer = 0)
            _targetFolder = If(folderPath, "")
            _isLoadingUi = True
            Try
                _pair = FolderPairService.ResolvePairedFolders(_targetFolder, _cfg)
                lblPath.Text = "対象フォルダ: " & _pair.TargetFolder
                toolTip1.SetToolTip(lblPath, _pair.TargetFolder)
                Dim leafTitle As String = Path.GetFileName(If(_pair.TargetFolder, "").TrimEnd("\"c))
                Dim baseTitle As String = If(String.IsNullOrWhiteSpace(leafTitle), "被写体プロパティ (PhotoTools)", "被写体プロパティ - " & leafTitle)
                Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle(baseTitle), baseTitle)

                Dim readFolder As String = ""
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                    If Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso File.Exists(Path.Combine(_pair.ImportFolder, PhotoInfoService.PhotoInfoFileName)) Then
                        readFolder = _pair.ImportFolder
                    ElseIf Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso File.Exists(Path.Combine(_pair.TargetFolder, PhotoInfoService.PhotoInfoFileName)) Then
                        readFolder = _pair.TargetFolder
                    End If
                Else
                    If Not String.IsNullOrWhiteSpace(_pair.DevFolder) AndAlso File.Exists(Path.Combine(_pair.DevFolder, PhotoInfoService.PhotoInfoFileName)) Then
                        readFolder = _pair.DevFolder
                    ElseIf Not String.IsNullOrWhiteSpace(_pair.TargetFolder) AndAlso File.Exists(Path.Combine(_pair.TargetFolder, PhotoInfoService.PhotoInfoFileName)) Then
                        readFolder = _pair.TargetFolder
                    ElseIf Not String.IsNullOrWhiteSpace(_pair.ImportFolder) AndAlso File.Exists(Path.Combine(_pair.ImportFolder, PhotoInfoService.PhotoInfoFileName)) Then
                        readFolder = _pair.ImportFolder
                    End If
                End If
                _doc = PhotoInfoService.Read(If(String.IsNullOrWhiteSpace(readFolder), ResolvePreferredDir(), readFolder))

                Dim sceneProbe As String = ResolvePreferredDir()
                Dim sc As SceneDocument = SceneService.ResolveForFolderPair(_pair, sceneProbe)
                If sc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                    _doc.EventName = sc.EventName.Trim()
                    If Not String.IsNullOrWhiteSpace(sc.Category) Then _doc.Category = sc.Category.Trim()
                End If
                If String.IsNullOrWhiteSpace(_doc.EventName) Then
                    Dim dbScene As Tuple(Of String, String) = SqliteDbService.FindSceneForFolderOrDate(
                        _cfg,
                        New String() {sceneProbe, _pair.DevFolder, _pair.TargetFolder, _pair.ImportFolder, _pair.RawFolder},
                        If(Not String.IsNullOrWhiteSpace(_doc.ShootDate), _doc.ShootDate, _pair.DateFolderName))
                    If dbScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dbScene.Item1) Then
                        _doc.EventName = dbScene.Item1.Trim()
                        If String.IsNullOrWhiteSpace(_doc.Category) AndAlso Not String.IsNullOrWhiteSpace(dbScene.Item2) Then
                            _doc.Category = dbScene.Item2.Trim()
                        End If
                    End If
                End If

                Dim catIdx As Integer = cmbCategory.Items.IndexOf(_doc.Category)
                cmbCategory.SelectedIndex = If(catIdx >= 0, catIdx, 0)
                txtDate.Text = _doc.ShootDate
                txtEvent.Text = _doc.EventName
                txtMega.Text = _doc.MegaLink
                If _txtGoogleDrive IsNot Nothing Then _txtGoogleDrive.Text = _doc.GoogleDriveLink
                txtGiga.Text = _doc.GigaFileLink
                txtPicolin.Text = _doc.PicolinLink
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
            RefreshSameDayFolderNavigator()
            AppWindowManager.UpdateEditorRegistrationKey(Me)
            ReloadSampleImagesAsync(preserveCurrentPath:=False)
        End Sub

        ''' <summary>
        ''' Same・Day・フォルダ・Navigatorについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshSameDayFolderNavigator()
            If cmbFolderNav Is Nothing Then Return
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                _sameDayFolders = FolderPairService.EnumerateSameDayFolders(_pair, _cfg)
                _currentFolderNavIndex = FolderPairService.FindSameDayFolderIndex(_sameDayFolders, _pair, ResolvePreferredDir())

                cmbFolderNav.BeginUpdate()
                Try
                    cmbFolderNav.Items.Clear()
                    For i As Integer = 0 To _sameDayFolders.Count - 1
                        cmbFolderNav.Items.Add(FolderPairService.FormatSameDayFolderLabel(_sameDayFolders(i), i, _sameDayFolders.Count))
                    Next
                    If _currentFolderNavIndex >= 0 AndAlso _currentFolderNavIndex < cmbFolderNav.Items.Count Then
                        cmbFolderNav.SelectedIndex = _currentFolderNavIndex
                    ElseIf cmbFolderNav.Items.Count > 0 Then
                        cmbFolderNav.SelectedIndex = 0
                    End If
                Finally
                    cmbFolderNav.EndUpdate()
                End Try

                Dim hasPrev As Boolean = (_sameDayFolders.Count > 1 AndAlso _currentFolderNavIndex > 0)
                Dim hasNext As Boolean = (_sameDayFolders.Count > 1 AndAlso _currentFolderNavIndex >= 0 AndAlso _currentFolderNavIndex < _sameDayFolders.Count - 1)
                btnPrevFolder.Enabled = hasPrev
                btnNextFolder.Enabled = hasNext
                cmbFolderNav.Enabled = (_sameDayFolders.Count > 1)

                If hasPrev Then
                    Dim prevItem As SameDayFolderItem = _sameDayFolders(_currentFolderNavIndex - 1)
                    toolTip1.SetToolTip(btnPrevFolder, "前のフォルダへ移動 (Alt+←): " & If(prevItem.IsDateRoot, "[日付フォルダ] " & prevItem.LeafName, prevItem.RelativeSubPath))
                Else
                    toolTip1.SetToolTip(btnPrevFolder, "同じ撮影日の先頭フォルダです (Alt+←)")
                End If

                If hasNext Then
                    Dim nextItem As SameDayFolderItem = _sameDayFolders(_currentFolderNavIndex + 1)
                    toolTip1.SetToolTip(btnNextFolder, "次のフォルダへ移動 (Alt+→): " & If(nextItem.IsDateRoot, "[日付フォルダ] " & nextItem.LeafName, nextItem.RelativeSubPath))
                Else
                    toolTip1.SetToolTip(btnNextFolder, "同じ撮影日の末尾フォルダです (Alt+→)")
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
        End Sub

        ''' <summary>
        ''' Unsaved・Before・遷移について実行前の確認ダイアログを表示して承諾を得る（エラー時はログ記録）。
        ''' </summary>
        Private Function ConfirmUnsavedBeforeNavigate(actionDescription As String) As Boolean
            If Not _isDirty Then Return True
            Dim ans As DialogResult = MessageBox.Show(
                Me,
                "未保存の変更があります。保存してから" & actionDescription & "か？" & Environment.NewLine &
                "（はい: 保存して実行 / いいえ: 保存せず実行 / キャンセル: 中止）",
                "未保存の確認",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question)
            If ans = DialogResult.Cancel Then Return False
            If ans = DialogResult.Yes Then
                Try
                    SaveAll(showSuccessMsg:=False, triggerAutoRename:=False)
                Catch ex As Exception
                    AppLogger.WriteError("PhotoInfoEditorForm", ex, "ConfirmUnsavedBeforeNavigate.SaveAll")
                    MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return False
                End Try
            End If
            Return True
        End Function

        ''' <summary>
        ''' フォルダ・Nav・選択状態についてバックアップや履歴から状態を復元する。
        ''' </summary>
        Private Sub RestoreFolderNavSelection()
            If cmbFolderNav Is Nothing Then Return
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                If _currentFolderNavIndex >= 0 AndAlso _currentFolderNavIndex < cmbFolderNav.Items.Count Then
                    cmbFolderNav.SelectedIndex = _currentFolderNavIndex
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
        End Sub

        ''' <summary>
        ''' Same・Day・フォルダ・インデックスについて対象や表示モードを切り替える。
        ''' </summary>
        Private Sub SwitchToSameDayFolderIndex(targetIndex As Integer)
            If _sameDayFolders Is Nothing OrElse targetIndex < 0 OrElse targetIndex >= _sameDayFolders.Count Then
                RestoreFolderNavSelection()
                Return
            End If
            If targetIndex = _currentFolderNavIndex Then Return

            Dim targetItem As SameDayFolderItem = _sameDayFolders(targetIndex)
            If targetItem Is Nothing OrElse String.IsNullOrWhiteSpace(targetItem.FullPath) OrElse Not Directory.Exists(targetItem.FullPath) Then
                MessageBox.Show(Me, "選択されたフォルダが見つかりませんでした。一覧を再読込します。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                RefreshSameDayFolderNavigator()
                Return
            End If

            If AppWindowManager.TryFocusOtherEditorForFolder(Me, targetItem.FullPath) Then
                RestoreFolderNavSelection()
                Return
            End If

            If Not ConfirmUnsavedBeforeNavigate("フォルダを移動します") Then
                RestoreFolderNavSelection()
                Return
            End If

            LoadFolderIntoEditor(targetItem.FullPath, 0)
        End Sub

        ''' <summary>
        ''' 前・フォルダ（btnPrevFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnPrevFolder_Click(sender As Object, e As EventArgs) Handles btnPrevFolder.Click
            SwitchToSameDayFolderIndex(_currentFolderNavIndex - 1)
        End Sub

        ''' <summary>
        ''' 次・フォルダ（btnNextFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnNextFolder_Click(sender As Object, e As EventArgs) Handles btnNextFolder.Click
            SwitchToSameDayFolderIndex(_currentFolderNavIndex + 1)
        End Sub

        ''' <summary>
        ''' フォルダ・Nav（cmbFolderNav）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbFolderNav_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbFolderNav.SelectedIndexChanged
            If _isLoadingUi Then Return
            SwitchToSameDayFolderIndex(cmbFolderNav.SelectedIndex)
        End Sub

        ''' <summary>
        ''' フォーム全体のショートカットキー入力を先取りして処理する。
        ''' </summary>
        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            If keyData = (Keys.Alt Or Keys.Left) Then
                If btnPrevFolder IsNot Nothing AndAlso btnPrevFolder.Enabled Then
                    SwitchToSameDayFolderIndex(_currentFolderNavIndex - 1)
                    Return True
                End If
            ElseIf keyData = (Keys.Alt Or Keys.Right) Then
                If btnNextFolder IsNot Nothing AndAlso btnNextFolder.Enabled Then
                    SwitchToSameDayFolderIndex(_currentFolderNavIndex + 1)
                    Return True
                End If
            ElseIf keyData = (Keys.Control Or Keys.S) Then
                btnSave_Click(btnSave, EventArgs.Empty)
                Return True
            End If
            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        ''' <summary>
        ''' フォルダ・リネーム・コントロール群・状態について状態を最新の内容へ更新する。
        ''' </summary>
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

        ''' <summary>
        ''' 複数・フォルダ・ボタンについて状態を最新の内容へ更新する（写真情報.txt を操作）。
        ''' </summary>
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

        ''' <summary>
        ''' 被写体（人物）・コンボボックスについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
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

        ''' <summary>
        ''' 被写体（人物）・Into・UIについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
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

        ''' <summary>
        ''' 現在選択中・被写体（人物）・UIについて編集内容やトランザクションを確定反映する（写真情報.txt を操作）。
        ''' </summary>
        Private Sub CommitCurrentPersonFromUi()
            If _doc Is Nothing OrElse _currentPersonIdx < 0 OrElse _currentPersonIdx >= _doc.Persons.Count Then Return
            Dim p As PersonEntry = _doc.Persons(_currentPersonIdx)
            p.Name = PhotoInfoService.CleanModelName(cmbName.Text)
            p.CostumeOrChar = cmbCostume.Text.Trim()
            p.XAccount = PhotoInfoService.NormalizeXAccount(txtX.Text)
            p.XUrl = PhotoInfoService.BuildXUrl(p.XAccount)
            p.Comment = txtComment.Text.Trim()
        End Sub

        ''' <summary>
        ''' 撮影区分（cmbCategory）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub MarkDirty(sender As Object, e As EventArgs) Handles cmbCategory.SelectedIndexChanged, txtDate.TextChanged, txtMega.TextChanged, txtGiga.TextChanged, txtPicolin.TextChanged, txtMemo.TextChanged, cmbName.TextChanged, cmbCostume.TextChanged, cmbCostume.SelectedIndexChanged, txtX.TextChanged, txtComment.TextChanged, chkSent.CheckedChanged
            If Not _isLoadingUi Then _isDirty = True
        End Sub

        ''' <summary>
        ''' 被写体（人物）・Select（cmbPersonSelect）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbPersonSelect_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbPersonSelect.SelectedIndexChanged
            If _isLoadingUi OrElse cmbPersonSelect.SelectedIndex < 0 Then Return
            CommitCurrentPersonFromUi()
            _currentPersonIdx = cmbPersonSelect.SelectedIndex
            LoadPersonIntoUi(_currentPersonIdx)
            UpdateMultiFolderButton()
        End Sub

        ''' <summary>
        ''' Same・Day・被写体（人物）・候補について設定や変更内容を反映・適用する（写真情報.txt を操作）。
        ''' </summary>
        Private Sub ApplySameDayPersonCandidate(cand As SameDayPersonCandidate, applyModel As Boolean, applyCostume As Boolean, applyX As Boolean)
            If cand Is Nothing Then Return
            Dim prevModel As String = PhotoInfoService.CleanModelName(cmbName.Text)
            Dim modelChanged As Boolean = False
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                If applyModel AndAlso Not String.IsNullOrWhiteSpace(cand.ModelName) Then
                    modelChanged = Not String.Equals(prevModel, cand.ModelName, StringComparison.OrdinalIgnoreCase)
                    cmbName.Text = cand.ModelName
                End If
                If applyCostume AndAlso Not String.IsNullOrWhiteSpace(cand.CostumeOrChar) Then
                    cmbCostume.Text = cand.CostumeOrChar
                    _lastAutoFilledCostume = cand.CostumeOrChar
                End If
                If applyX Then
                    If Not String.IsNullOrWhiteSpace(cand.XAccount) Then
                        txtX.Text = cand.XAccount
                    ElseIf modelChanged Then
                        txtX.Text = ""
                    End If
                End If
            Finally
                _isLoadingUi = prevLoading
            End Try
            CommitCurrentPersonFromUi()
            RefreshPersonCombo()
            _isDirty = True
            UpdateMultiFolderButton()
        End Sub

        ''' <summary>
        ''' Same・Day・候補・Picker・ダイアログについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Function ShowSameDayCandidatePickerDialog(title As String, headerText As String, candidates As List(Of SameDayPersonCandidate)) As SameDayPersonCandidate
            If candidates Is Nothing OrElse candidates.Count = 0 Then Return Nothing

            Using dlg As New Form()
                dlg.Text = title
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.FormBorderStyle = FormBorderStyle.Sizable
                dlg.MinimizeBox = False
                dlg.MaximizeBox = False
                dlg.Size = New Size(700, 380)
                dlg.MinimumSize = New Size(560, 280)
                dlg.Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point)

                Dim lblHeader As New Label() With {
                    .Text = headerText,
                    .Dock = DockStyle.Top,
                    .Height = 44,
                    .Padding = New Padding(12, 10, 12, 4),
                    .TextAlign = ContentAlignment.MiddleLeft
                }

                Dim lv As New ListView() With {
                    .Dock = DockStyle.Fill,
                    .View = View.Details,
                    .FullRowSelect = True,
                    .MultiSelect = False,
                    .HideSelection = False,
                    .GridLines = True
                }
                lv.Columns.Add("モデル名", 165)
                lv.Columns.Add("Xアカウント", 150)
                lv.Columns.Add("衣装・キャラ", 165)
                lv.Columns.Add("参照元", 180)

                For Each c In candidates
                    Dim item As New ListViewItem(If(String.IsNullOrWhiteSpace(c.ModelName), "（未設定）", c.ModelName))
                    item.SubItems.Add(If(String.IsNullOrWhiteSpace(c.XAccount), "（未設定）", c.XAccount))
                    item.SubItems.Add(If(String.IsNullOrWhiteSpace(c.CostumeOrChar), "（未設定）", c.CostumeOrChar))
                    item.SubItems.Add(If(c.SourceLabel, ""))
                    item.Tag = c
                    lv.Items.Add(item)
                Next
                If lv.Items.Count > 0 Then
                    lv.Items(0).Selected = True
                    lv.Items(0).Focused = True
                End If

                Dim pnlBottom As New FlowLayoutPanel() With {
                    .Dock = DockStyle.Bottom,
                    .Height = 48,
                    .FlowDirection = FlowDirection.RightToLeft,
                    .WrapContents = False,
                    .Padding = New Padding(12, 8, 12, 8)
                }
                Dim btnCancel As New Button() With {
                    .Text = "キャンセル",
                    .DialogResult = DialogResult.Cancel,
                    .Width = 100,
                    .Height = 30,
                    .Margin = New Padding(6, 0, 0, 0)
                }
                Dim btnOk As New Button() With {
                    .Text = "反映",
                    .DialogResult = DialogResult.OK,
                    .Width = 100,
                    .Height = 30,
                    .Margin = New Padding(6, 0, 0, 0)
                }
                pnlBottom.Controls.Add(btnCancel)
                pnlBottom.Controls.Add(btnOk)

                AddHandler lv.DoubleClick,
                    Sub(s As Object, ev As EventArgs)
                        If lv.SelectedItems.Count > 0 Then
                            dlg.DialogResult = DialogResult.OK
                            dlg.Close()
                        End If
                    End Sub

                dlg.Controls.Add(lv)
                dlg.Controls.Add(pnlBottom)
                dlg.Controls.Add(lblHeader)
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso lv.SelectedItems.Count > 0 Then
                    Return TryCast(lv.SelectedItems(0).Tag, SameDayPersonCandidate)
                End If
            End Using

            Return Nothing
        End Function

        ''' <summary>
        ''' 自動・Fill・Same・Day・衣装について例外を抑止しつつ安全に取得・実行を試みる（写真情報.txt を操作）。
        ''' </summary>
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

        ''' <summary>
        ''' 自動・Fill・選択中項目・モデル（被写体）について例外を抑止しつつ安全に取得・実行を試みる（写真情報.txt を操作）。
        ''' </summary>
        Private Sub TryAutoFillForSelectedModel(Optional overrideModelName As String = Nothing, Optional isExplicitSelection As Boolean = False)
            Dim rawModel As String = If(overrideModelName IsNot Nothing, overrideModelName, cmbName.Text)
            Dim selectedName As String = PhotoInfoService.CleanModelName(rawModel)
            If String.IsNullOrWhiteSpace(selectedName) Then Return

            Dim personsList As IList(Of PersonEntry) = If(_doc IsNot Nothing, _doc.Persons, Nothing)
            Dim candidates As List(Of SameDayPersonCandidate) = SceneService.FindSameDayEntriesForModel(
                selectedName,
                txtDate.Text.Trim(),
                _pair,
                personsList,
                _currentPersonIdx,
                _xHistory,
                _cfg.SceneHistoryPath)

            If isExplicitSelection Then
                If candidates.Count = 1 Then
                    ApplySameDayPersonCandidate(candidates(0), applyModel:=False, applyCostume:=True, applyX:=True)
                    Return
                ElseIf candidates.Count > 1 Then
                    Dim picked As SameDayPersonCandidate = ShowSameDayCandidatePickerDialog(
                        "モデル名に対応する候補を選択",
                        String.Format("モデル名「{0}」に該当する同日の候補が {1}件 あります。反映する候補を選択してください。", selectedName, candidates.Count),
                        candidates)
                    If picked IsNot Nothing Then
                        ApplySameDayPersonCandidate(picked, applyModel:=False, applyCostume:=True, applyX:=True)
                    End If
                    Return
                End If

                If String.IsNullOrWhiteSpace(txtX.Text) Then
                    Dim hit As XHistoryEntry = _xHistory.FirstOrDefault(Function(x) String.Equals(PhotoInfoService.CleanModelName(x.Name), selectedName, StringComparison.OrdinalIgnoreCase))
                    If hit IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(hit.XAccount) Then
                        txtX.Text = PhotoInfoService.NormalizeXAccount(hit.XAccount)
                        _isDirty = True
                    End If
                End If
                Return
            End If

            ' フォーカス移動時（手入力後）はダイアログを出さず、一意な同日情報のみ静かに補完
            If candidates.Count = 1 Then
                If String.IsNullOrWhiteSpace(txtX.Text) AndAlso Not String.IsNullOrWhiteSpace(candidates(0).XAccount) Then
                    txtX.Text = candidates(0).XAccount
                    _isDirty = True
                End If
                Dim curCostume As String = cmbCostume.Text.Trim()
                Dim canOverwrite As Boolean = String.IsNullOrWhiteSpace(curCostume) OrElse
                    (Not String.IsNullOrWhiteSpace(_lastAutoFilledCostume) AndAlso String.Equals(curCostume, _lastAutoFilledCostume, StringComparison.OrdinalIgnoreCase))
                If canOverwrite AndAlso Not String.IsNullOrWhiteSpace(candidates(0).CostumeOrChar) Then
                    cmbCostume.Text = candidates(0).CostumeOrChar
                    _lastAutoFilledCostume = candidates(0).CostumeOrChar
                    _isDirty = True
                End If
            ElseIf candidates.Count > 1 Then
                If String.IsNullOrWhiteSpace(txtX.Text) Then
                    Dim distinctX As List(Of String) = candidates.Where(Function(c) Not String.IsNullOrWhiteSpace(c.XAccount)).Select(Function(c) c.XAccount).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    If distinctX.Count = 1 Then
                        txtX.Text = distinctX(0)
                        _isDirty = True
                    End If
                End If
                Dim curCostume As String = cmbCostume.Text.Trim()
                Dim canOverwrite As Boolean = String.IsNullOrWhiteSpace(curCostume) OrElse
                    (Not String.IsNullOrWhiteSpace(_lastAutoFilledCostume) AndAlso String.Equals(curCostume, _lastAutoFilledCostume, StringComparison.OrdinalIgnoreCase))
                If canOverwrite Then
                    Dim distinctCostumes As List(Of String) = candidates.Where(Function(c) Not String.IsNullOrWhiteSpace(c.CostumeOrChar)).Select(Function(c) c.CostumeOrChar).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
                    If distinctCostumes.Count = 1 Then
                        cmbCostume.Text = distinctCostumes(0)
                        _lastAutoFilledCostume = distinctCostumes(0)
                        _isDirty = True
                    End If
                End If
            Else
                If String.IsNullOrWhiteSpace(txtX.Text) Then
                    Dim hit As XHistoryEntry = _xHistory.FirstOrDefault(Function(x) String.Equals(PhotoInfoService.CleanModelName(x.Name), selectedName, StringComparison.OrdinalIgnoreCase))
                    If hit IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(hit.XAccount) Then
                        txtX.Text = PhotoInfoService.NormalizeXAccount(hit.XAccount)
                        _isDirty = True
                    End If
                End If
            End If
        End Sub

        ''' <summary>
        ''' 衣装（cmbCostume）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbCostume_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbCostume.SelectedIndexChanged
            If _isLoadingUi OrElse cmbCostume.SelectedIndex < 0 Then Return
            Dim chosen As String = If(cmbCostume.SelectedItem IsNot Nothing, cmbCostume.SelectedItem.ToString(), cmbCostume.Text).Trim()
            _lastAutoFilledCostume = ""
            If String.IsNullOrWhiteSpace(chosen) Then Return

            Dim personsList As IList(Of PersonEntry) = If(_doc IsNot Nothing, _doc.Persons, Nothing)
            Dim candidates As List(Of SameDayPersonCandidate) = SceneService.FindSameDayPersonsForCostume(
                chosen,
                txtDate.Text.Trim(),
                _pair,
                personsList,
                _currentPersonIdx,
                _xHistory,
                _cfg.SceneHistoryPath)

            If candidates.Count = 1 Then
                ApplySameDayPersonCandidate(candidates(0), applyModel:=True, applyCostume:=False, applyX:=True)
            ElseIf candidates.Count > 1 Then
                Dim picked As SameDayPersonCandidate = ShowSameDayCandidatePickerDialog(
                    "衣装・キャラに対応する候補を選択",
                    String.Format("衣装・キャラ「{0}」に該当する同日の候補が {1}件 あります。反映する候補を選択してください。", chosen, candidates.Count),
                    candidates)
                If picked IsNot Nothing Then
                    ApplySameDayPersonCandidate(picked, applyModel:=True, applyCostume:=False, applyX:=True)
                End If
            End If
        End Sub

        ''' <summary>
        ''' 名称（cmbName）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbName_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbName.SelectedIndexChanged
            If _isLoadingUi OrElse cmbName.SelectedIndex < 0 Then Return
            Dim chosen As String = If(cmbName.SelectedItem IsNot Nothing, cmbName.SelectedItem.ToString(), cmbName.Text)
            TryAutoFillForSelectedModel(chosen, isExplicitSelection:=True)
            UpdateMultiFolderButton()
        End Sub

        ''' <summary>
        ''' 名称（cmbName）のフォーカス離脱時イベントを処理する。
        ''' </summary>
        Private Sub cmbName_Leave(sender As Object, e As EventArgs) Handles cmbName.Leave
            If _isLoadingUi Then Return
            TryAutoFillForSelectedModel(isExplicitSelection:=False)
            UpdateMultiFolderButton()
        End Sub

        ''' <summary>
        ''' 撮影日（txtDate）のフォーカス離脱時イベントを処理する。
        ''' </summary>
        Private Sub txtDate_Leave(sender As Object, e As EventArgs) Handles txtDate.Leave
            If _isLoadingUi Then Return
            ReloadDropdownCandidates(preserveText:=True)
        End Sub

        ''' <summary>
        ''' 複数・フォルダ（btnMultiFolder）のクリック時イベントを処理する（RelatedFoldersDialog を開く）。
        ''' </summary>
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
                    If AppWindowManager.TryFocusOtherEditorForFolder(Me, nextPath) Then Return
                    If Not ConfirmUnsavedBeforeNavigate("フォルダを切り替えます") Then Return
                    LoadFolderIntoEditor(nextPath)
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Add・被写体（人物）（btnAddPerson）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnAddPerson_Click(sender As Object, e As EventArgs) Handles btnAddPerson.Click
            CommitCurrentPersonFromUi()
            _doc.Persons.Add(New PersonEntry())
            _currentPersonIdx = _doc.Persons.Count - 1
            RefreshPersonCombo()
            LoadPersonIntoUi(_currentPersonIdx)
            _isDirty = True
        End Sub

        ''' <summary>
        ''' Del・被写体（人物）（btnDelPerson）のクリック時イベントを処理する。
        ''' </summary>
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

        ''' <summary>
        ''' 日次・ワークフローについて指定対象へ画面・選択位置を遷移させる（エラー時はログ記録）。
        ''' </summary>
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

        ''' <summary>
        ''' Open・ワークフロー（btnOpenWorkflow）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenWorkflow_Click(sender As Object, e As EventArgs) Handles btnOpenWorkflow.Click
            NavigateToDailyWorkflow()
        End Sub

        ''' <summary>
        ''' Open・日次・撮影シーン（btnOpenDailyScene）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenDailyScene_Click(sender As Object, e As EventArgs) Handles btnOpenDailyScene.Click
            NavigateToDailyWorkflow()
        End Sub

        ''' <summary>
        ''' Get・MEGA（btnGetMega）のクリック時イベントを処理する（MegaProgressDialog を開く）。
        ''' </summary>
        Private Sub btnGetMega_Click(sender As Object, e As EventArgs) Handles btnGetMega.Click
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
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

        ''' <summary>
        ''' Copy・MEGA（btnCopyMega）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyMega_Click(sender As Object, e As EventArgs) Handles btnCopyMega.Click
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
            Dim u As String = txtMega.Text.Trim()
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "MEGAリンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        ''' <summary>
        ''' Open・MEGA（btnOpenMega）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenMega_Click(sender As Object, e As EventArgs) Handles btnOpenMega.Click
            ' MEGA連携が有効な場合（通常モード）のみ処理を実行する
            If _cfg IsNot Nothing AndAlso Not _cfg.IsMegaEnabled Then Return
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

        ''' <summary>
        ''' Google ドライブ共有リンク取得ボタン（rclone link）のクリック処理。
        ''' </summary>
        Private Sub OnGetGoogleDriveClick(sender As Object, e As EventArgs)
            If _cfg Is Nothing OrElse Not _cfg.IsGoogleDriveEnabled Then Return
            Dim targetDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Using dlg As New GoogleDriveProgressDialog(targetDir, _cfg)
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.LinkResult IsNot Nothing AndAlso dlg.LinkResult.Success Then
                    Dim url As String = dlg.LinkResult.ShareUrl
                    If _txtGoogleDrive IsNot Nothing Then _txtGoogleDrive.Text = url
                    If _doc IsNot Nothing Then
                        _doc.GoogleDriveLink = url
                        Try
                            FolderPairService.SaveMegaLinkQuietly(_doc, _pair, _cfg)
                        Catch ex As Exception
                            AppLogger.WriteError("PhotoInfoEditorForm", ex, "OnGetGoogleDriveClick.SaveQuietly")
                        End Try
                    End If
                    TryCopyToClipboard(url)
                    _isDirty = False
                    MessageBox.Show(Me, "Googleドライブ共有リンクを取得・保存し、クリップボードへコピーしました。" & ControlChars.CrLf & ControlChars.CrLf & url,
                                    "Googleドライブリンク取得完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End Using
        End Sub

        Private Sub OnCopyGoogleDriveClick(sender As Object, e As EventArgs)
            If _cfg Is Nothing OrElse Not _cfg.IsGoogleDriveEnabled Then Return
            Dim u As String = If(_txtGoogleDrive IsNot Nothing, _txtGoogleDrive.Text.Trim(), "")
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "Googleドライブリンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        Private Sub OnOpenGoogleDriveClick(sender As Object, e As EventArgs)
            If _cfg Is Nothing OrElse Not _cfg.IsGoogleDriveEnabled Then Return
            Dim u As String = If(_txtGoogleDrive IsNot Nothing, _txtGoogleDrive.Text.Trim(), "")
            If String.IsNullOrWhiteSpace(u) Then
                MessageBox.Show(Me, "Googleドライブリンクが入力されていません。先に「リンク取得」または手入力でURLを設定してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            If Not Regex.IsMatch(u, "^https?://", RegexOptions.IgnoreCase) Then
                MessageBox.Show(Me, "有効なURL（http:// または https://）を入力してください。" & ControlChars.CrLf & ControlChars.CrLf & "入力値: " & u, "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(u) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "Googleドライブリンクを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Send・ギガファイル便（btnSendGiga）のクリック時イベントを処理する（GigaFileUploadForm を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Copy・ギガファイル便（btnCopyGiga）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyGiga_Click(sender As Object, e As EventArgs) Handles btnCopyGiga.Click
            Dim u As String = txtGiga.Text.Trim()
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "ギガファイル便リンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        ''' <summary>
        ''' Send・Picolin（btnSendPicolin）のクリック時イベントを処理する（PicolinAssistDialog を開く・エラー時はログ記録）。
        ''' </summary>
        Private Sub btnSendPicolin_Click(sender As Object, e As EventArgs) Handles btnSendPicolin.Click
            If _isDirty Then
                Try
                    SaveAll(False)
                Catch ex As Exception
                    AppLogger.WriteError("PhotoInfoEditorForm", ex, "btnSendPicolin_Click.SaveAll")
                End Try
            End If
            Dim targetDir As String = ResolvePreferredDir()
            If String.IsNullOrWhiteSpace(targetDir) OrElse Not Directory.Exists(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Using dlg As New PicolinAssistDialog(_cfg, New String() {targetDir})
                dlg.OnOpenMessageComposer =
                    Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                        Using compDlg As New MessageComposerForm(folders, _cfg, linkType, pw, exp, _currentPersonIdx)
                            compDlg.ShowDialog(dlg)
                        End Using
                    End Sub
                dlg.ShowDialog(Me)
            End Using

            Dim reloaded As PhotoInfoDocument = PhotoInfoService.Read(targetDir)
            _isLoadingUi = True
            Try
                txtPicolin.Text = reloaded.PicolinLink
                chkSent.Checked = reloaded.IsSent
                If _doc IsNot Nothing Then
                    _doc.PicolinLink = reloaded.PicolinLink
                    _doc.PicolinPassword = reloaded.PicolinPassword
                    _doc.PicolinExpiry = reloaded.PicolinExpiry
                    _doc.IsSent = reloaded.IsSent
                    _doc.SentStatus = reloaded.SentStatus
                End If
            Finally
                _isLoadingUi = False
            End Try
            RefreshSameDayFolderNavigator()
        End Sub

        ''' <summary>
        ''' Copy・Picolin（btnCopyPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyPicolin_Click(sender As Object, e As EventArgs) Handles btnCopyPicolin.Click
            Dim u As String = txtPicolin.Text.Trim()
            If Not String.IsNullOrWhiteSpace(u) Then
                If TryCopyToClipboard(u) Then
                    MessageBox.Show(Me, "Picolin リンクをコピーしました。", "コピー完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            End If
        End Sub

        ''' <summary>
        ''' Open・Picolin（btnOpenPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenPicolin_Click(sender As Object, e As EventArgs) Handles btnOpenPicolin.Click
            Dim u As String = txtPicolin.Text.Trim()
            If String.IsNullOrWhiteSpace(u) Then
                Try
                    PicolinService.OpenPicolinInBrowser()
                Catch ex As Exception
                    MessageBox.Show(Me, "Picolin をブラウザで開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
                Return
            End If
            Dim firstLine As String = u.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
            If String.IsNullOrWhiteSpace(firstLine) Then Return
            Try
                PicolinService.OpenPicolinInBrowser(firstLine.Trim())
            Catch ex As Exception
                MessageBox.Show(Me, "Picolin リンクをブラウザで開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Lookup・文字（btnLookupChar）のクリック時イベントを処理する（CharacterLookupDialog を開く・エラー時はログ記録）。
        ''' </summary>
        Private Sub btnLookupChar_Click(sender As Object, e As EventArgs) Handles btnLookupChar.Click
            If _cfg IsNot Nothing AndAlso Not _cfg.IsGeminiAiEnabled Then Return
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

        ''' <summary>
        ''' Fetch・X（旧Twitter）（btnFetchX）のクリック時イベントを処理する（写真情報.txt を操作）。
        ''' </summary>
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

        ''' <summary>
        ''' Dropdown・候補一覧について最新の状態を再読み込みして更新する。
        ''' </summary>
        Private Sub ReloadDropdownCandidates(preserveText As Boolean)
            Dim prevName As String = cmbName.Text
            Dim prevCostume As String = cmbCostume.Text
            Dim prevLoading As Boolean = _isLoadingUi
            _isLoadingUi = True
            Try
                _xHistory = XHistoryService.LoadHistory(_cfg.XHistoryPath)
                Dim personsList As IEnumerable(Of PersonEntry) = If(_doc IsNot Nothing, _doc.Persons, Nothing)
                Dim sameDay As Tuple(Of List(Of String), List(Of String)) = SceneService.CollectSameDayCandidates(
                    txtDate.Text.Trim(),
                    _pair,
                    personsList,
                    _xHistory,
                    _cfg.SceneHistoryPath)

                Dim seenNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                cmbName.BeginUpdate()
                Try
                    cmbName.Items.Clear()
                    For Each nm In sameDay.Item2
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

        ''' <summary>
        ''' 履歴・X（旧Twitter）（btnHistoryX）のクリック時イベントを処理する（XHistorySearchDialog を開く・写真情報.txt を操作）。
        ''' </summary>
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

        ''' <summary>
        ''' Open・X（旧Twitter）（btnOpenX）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動・写真情報.txt を操作）。
        ''' </summary>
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

        ''' <summary>
        ''' Open・現像後・フォルダ（btnOpenDevFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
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

        ''' <summary>
        ''' Create・送付メッセージ（btnCreateMessage）のクリック時イベントを処理する（MessageComposerForm を開く・写真情報.txt を操作）。
        ''' </summary>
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
            ' 送付済み・リンク更新を画面に再反映
            Dim reloaded As PhotoInfoDocument = PhotoInfoService.Read(targetDir)
            _isLoadingUi = True
            chkSent.Checked = reloaded.IsSent
            txtMega.Text = reloaded.MegaLink
            If _txtGoogleDrive IsNot Nothing Then _txtGoogleDrive.Text = reloaded.GoogleDriveLink
            txtGiga.Text = reloaded.GigaFileLink
            txtPicolin.Text = reloaded.PicolinLink
            If _doc IsNot Nothing Then
                _doc.GoogleDriveLink = reloaded.GoogleDriveLink
                _doc.PicolinLink = reloaded.PicolinLink
                _doc.PicolinPassword = reloaded.PicolinPassword
                _doc.PicolinExpiry = reloaded.PicolinExpiry
            End If
            _isLoadingUi = False
            RefreshSameDayFolderNavigator()
        End Sub

        ''' <summary>
        ''' 全体について現在の内容を保存する。
        ''' </summary>
        Private Sub SaveAll(showSuccessMsg As Boolean, Optional triggerAutoRename As Boolean = False)
            CommitCurrentPersonFromUi()
            _doc.Category = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "イベント")
            _doc.ShootDate = txtDate.Text.Trim()
            _doc.EventName = txtEvent.Text.Trim()
            ' 配布モード時は MEGA UI が非表示のため既存の _doc.MegaLink を非破壊でそのまま保持する
            If _cfg Is Nothing OrElse _cfg.IsMegaEnabled Then
                _doc.MegaLink = txtMega.Text.Trim()
            End If
            ' Googleドライブ連携が OFF の間は UI 非表示のため既存の _doc.GoogleDriveLink を非破壊で保持する
            If _cfg IsNot Nothing AndAlso _cfg.IsGoogleDriveEnabled AndAlso _txtGoogleDrive IsNot Nothing Then
                _doc.GoogleDriveLink = _txtGoogleDrive.Text.Trim()
            End If
            _doc.GigaFileLink = txtGiga.Text.Trim()
            _doc.PicolinLink = txtPicolin.Text.Trim()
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
            RefreshSameDayFolderNavigator()
            AppWindowManager.NotifyPhotoInfoSaved(GetNavigationDateKey())

            Dim renamedOnSave As Boolean = False
            If triggerAutoRename AndAlso chkAutoRenameOnSave.Enabled AndAlso chkAutoRenameOnSave.Checked AndAlso FolderRenameService.IsRenameableSubFolder(_pair) Then
                renamedOnSave = TryInvokeFolderRenameByPerson(isTriggeredBySave:=True)
            End If

            If showSuccessMsg AndAlso Not renamedOnSave Then
                MessageBox.Show(Me,
                                "写真情報.txt（ペア同期）および SQLite DB を保存しました。" & ControlChars.CrLf &
                                "※ Excel 台帳はバックグラウンドで自動更新されます。",
                                "保存完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        ''' <summary>
        ''' 自動・リネーム・Save（chkAutoRenameOnSave）のチェック状態変更時イベントを処理する（settings.ini へ保存・エラー時はログ記録）。
        ''' </summary>
        Private Sub chkAutoRenameOnSave_CheckedChanged(sender As Object, e As EventArgs) Handles chkAutoRenameOnSave.CheckedChanged
            If _isLoadingUi OrElse _cfg Is Nothing Then Return
            _cfg.RenameOnEditorSave = chkAutoRenameOnSave.Checked
            Try
                ConfigService.Save(_cfg)
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "SaveRenameOnEditorSave")
            End Try
        End Sub

        ''' <summary>
        ''' リネーム・フォルダ・被写体（人物）（btnRenameFolderByPerson）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRenameFolderByPerson_Click(sender As Object, e As EventArgs) Handles btnRenameFolderByPerson.Click
            TryInvokeFolderRenameByPerson(isTriggeredBySave:=False)
        End Sub

        ''' <summary>
        ''' Invoke・フォルダ・リネーム・被写体（人物）について例外を抑止しつつ安全に取得・実行を試みる（FolderRenameDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' Rebind・エディタ・After・フォルダ・リネームに関する処理を実行する。
        ''' </summary>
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
            toolTip1.SetToolTip(lblPath, _pair.TargetFolder)
            Dim renamedTitle As String = "被写体プロパティ - " & Path.GetFileName(_pair.TargetFolder.TrimEnd("\"c))
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle(renamedTitle), renamedTitle)
            UpdateFolderRenameControlsState()
            UpdateMultiFolderButton()
            RefreshSameDayFolderNavigator()
            AppWindowManager.UpdateEditorRegistrationKey(Me)
            ReloadSampleImagesAsync(preserveCurrentPath:=False)
            AppWindowManager.NotifyPhotoInfoSaved(GetNavigationDateKey())
        End Sub

        ''' <summary>
        ''' Save（btnSave）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
            Try
                SaveAll(showSuccessMsg:=True, triggerAutoRename:=True)
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "btnSave_Click.SaveAll")
                MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Save・Close（btnSaveAndClose）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnSaveAndClose_Click(sender As Object, e As EventArgs) Handles btnSaveAndClose.Click
            Try
                SaveAll(showSuccessMsg:=False, triggerAutoRename:=True)
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "btnSaveAndClose_Click.SaveAll")
                MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
            Close()
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        ''' <summary>
        ''' PhotoInfoEditorForm 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub PhotoInfoEditorForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            If _isDirty Then
                Dim ans As DialogResult = MessageBox.Show(Me, "未保存の変更があります。保存して閉じますか？", "確認", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question)
                If ans = DialogResult.Cancel Then
                    e.Cancel = True
                ElseIf ans = DialogResult.Yes Then
                    Try
                        SaveAll(showSuccessMsg:=False, triggerAutoRename:=False)
                    Catch ex As Exception
                        AppLogger.WriteError("PhotoInfoEditorForm", ex, "FormClosing.SaveAll")
                        MessageBox.Show(Me, "保存中にエラーが発生しました: " & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                        e.Cancel = True
                    End Try
                End If
            End If
        End Sub

        ' ======================================================================
        ' サンプル画像プレビュー (現像後優先・取込元切替可 / サムネ一覧 / クリック拡大)
        ' ======================================================================
        ''' <summary>
        ''' サンプル画像・画像群について非同期で最新の状態を再読み込みして更新する（エラー時はログ記録）。
        ''' </summary>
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
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                dual = Await Task.Run(Function() SampleImageService.ResolveBothSources(pairSnapshot, fallbackDir))
            Catch ex As Exception
                AppLogger.WriteError("PhotoInfoEditorForm", ex, "ReloadSampleImagesAsync")
                dual = New DualSampleSourceCollection()
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _sampleLoadGen Then Return

            _dualSamples = If(dual, New DualSampleSourceCollection())
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                _activeSampleSourceKey = "Import"
            ElseIf Not preserveCurrentPath OrElse String.IsNullOrWhiteSpace(_activeSampleSourceKey) Then
                _activeSampleSourceKey = _dualSamples.DefaultSourceKey
            Else
                Dim curCol As SampleImageCollection = _dualSamples.GetCollectionByKey(_activeSampleSourceKey)
                If curCol Is Nothing OrElse (curCol.ImagePaths.Count = 0 AndAlso String.IsNullOrWhiteSpace(curCol.SourceDirectory)) Then
                    _activeSampleSourceKey = _dualSamples.DefaultSourceKey
                End If
            End If

            ApplyActiveSampleSource(prevPath)
        End Sub

        ''' <summary>
        ''' アクティブ・サンプル画像・取得元について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyActiveSampleSource(Optional preferPath As String = "", Optional preferIndex As Integer = -1)
            If _dualSamples Is Nothing Then _dualSamples = New DualSampleSourceCollection()
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                _activeSampleSourceKey = "Import"
            End If
            _sampleCollection = _dualSamples.GetCollectionByKey(_activeSampleSourceKey)
            If _sampleCollection Is Nothing Then _sampleCollection = New SampleImageCollection()

            Dim devWorkflowOn As Boolean = (_cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow)
            Dim canSwitch As Boolean = devWorkflowOn AndAlso _dualSamples.DevExists AndAlso _dualSamples.ImportExists
            Dim anySourceExists As Boolean = (devWorkflowOn AndAlso _dualSamples.DevExists) OrElse _dualSamples.ImportExists OrElse (_dualSamples.FallbackCollection IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_dualSamples.FallbackCollection.SourceDirectory))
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

            If _sampleCollection.IsRawFallback Then
                btnSampleSourceSwitch.Text = String.Format("{0} RAW {1}枚{2}", srcLabel, _sampleCollection.ImagePaths.Count, switchMark)
                btnSampleSourceSwitch.BackColor = Color.FromArgb(180, 83, 9)
                btnSampleSourceSwitch.ForeColor = Color.White
            Else
                btnSampleSourceSwitch.Text = String.Format("{0} {1}枚{2}", srcLabel, _sampleCollection.ImagePaths.Count, switchMark)
                If String.Equals(srcLabel, "現像後", StringComparison.Ordinal) Then
                    btnSampleSourceSwitch.BackColor = Color.FromArgb(15, 118, 110)
                    btnSampleSourceSwitch.ForeColor = Color.White
                Else
                    btnSampleSourceSwitch.BackColor = Color.FromArgb(37, 99, 235)
                    btnSampleSourceSwitch.ForeColor = Color.White
                End If
            End If
            toolTip1.SetToolTip(btnSampleSourceSwitch,
                If(canSwitch,
                   String.Format("取得元: {0}{1}（クリックで現像後/取込元を切替）", _sampleCollection.SourceDirectory, If(_sampleCollection.IsRawFallback, " [JPEGなし・RAW表示]", "")),
                   "取得元フォルダ: " & _sampleCollection.SourceDirectory))

            Dim hasMulti As Boolean = (_sampleCollection.ImagePaths.Count > 1)
            btnSamplePrev.Enabled = hasMulti
            btnSampleNext.Enabled = hasMulti
            btnSampleZoom.Enabled = True
            picSample.Cursor = Cursors.Hand

            ShowSampleImageAtIndexAsync(_sampleIndex)
        End Sub

        ''' <summary>
        ''' サンプル画像・画像・インデックスについて非同期で画面・ダイアログ・表示要素を表示する。
        ''' </summary>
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
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                loaded = Await Task.Run(Function() SampleImageService.LoadOrientedPreviewBitmap(filePath, 960))
            Catch ex As Exception
                errMsg = ex.Message
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _sampleLoadGen Then
                If loaded IsNot Nothing Then loaded.Dispose()
                Return
            End If

            Dim isRaw As Boolean = SampleImageService.IsRawFile(filePath)
            If loaded IsNot Nothing AndAlso loaded.Bitmap IsNot Nothing Then
                Dim bmp As Bitmap = loaded.Bitmap
                loaded.Bitmap = Nothing
                ReplaceSamplePreviewImage(bmp)
                lblSampleEmpty.Visible = False
                lblSampleMeta.Text = String.Format(If(isRaw, "{0} / {1}  |  RAW {2}×{3}  |  クリックで拡大", "{0} / {1}  |  {2}×{3}  |  クリックで拡大"),
                    index + 1,
                    _sampleCollection.ImagePaths.Count,
                    loaded.OriginalWidth,
                    loaded.OriginalHeight)
                loaded.Dispose()
            Else
                ReplaceSamplePreviewImage(Nothing)
                lblSampleEmpty.Text = If(String.IsNullOrWhiteSpace(errMsg),
                    If(isRaw, "RAWプレビューを表示できませんでした。", "画像を読み込めませんでした。"),
                    "画像を読み込めませんでした:" & Environment.NewLine & errMsg)
                lblSampleEmpty.Visible = True
                lblSampleMeta.Text = String.Format("{0} / {1}", index + 1, _sampleCollection.ImagePaths.Count)
            End If
        End Sub

        ''' <summary>
        ''' Replace・サンプル画像・プレビュー・画像に関する処理を実行する。
        ''' </summary>
        Private Sub ReplaceSamplePreviewImage(nextImg As Image)
            Dim prev As Image = picSample.Image
            picSample.Image = nextImg
            If prev IsNot Nothing Then
                prev.Dispose()
            End If
        End Sub

        ''' <summary>
        ''' サンプル画像について指定対象へ画面・選択位置を遷移させる。
        ''' </summary>
        Private Sub NavigateSample(delta As Integer)
            If _sampleCollection Is Nothing OrElse _sampleCollection.ImagePaths.Count <= 1 Then Return
            Dim count As Integer = _sampleCollection.ImagePaths.Count
            Dim nextIdx As Integer = (_sampleIndex + delta + count) Mod count
            ShowSampleImageAtIndexAsync(nextIdx)
        End Sub

        ''' <summary>
        ''' サンプル画像・Lightboxについて対象フォルダ・画面・外部ツールを開く（SampleImageViewerDialog を開く）。
        ''' </summary>
        Private Sub OpenSampleLightbox()
            If _sampleCollection Is Nothing OrElse _sampleCollection.ImagePaths.Count = 0 Then Return
            Dim viewerBadge As String = If(_sampleCollection.IsRawFallback, _sampleCollection.SourceLabel & " (RAW)", _sampleCollection.SourceLabel)
            Using dlg As New SampleImageViewerDialog(_sampleCollection.ImagePaths, _sampleIndex, viewerBadge)
                dlg.ShowDialog(Me)
                Dim syncedIdx As Integer = dlg.GetSelectedIndex()
                If syncedIdx >= 0 AndAlso syncedIdx < _sampleCollection.ImagePaths.Count AndAlso syncedIdx <> _sampleIndex Then
                    ShowSampleImageAtIndexAsync(syncedIdx)
                End If
            End Using
        End Sub

        ''' <summary>
        ''' サンプル画像・ギャラリーについて対象フォルダ・画面・外部ツールを開く（PhotoThumbnailGalleryDialog を開く）。
        ''' </summary>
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

        ''' <summary>
        ''' サンプル画像・取得元・Switch（btnSampleSourceSwitch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSampleSourceSwitch_Click(sender As Object, e As EventArgs) Handles btnSampleSourceSwitch.Click
            If _dualSamples Is Nothing OrElse Not (_dualSamples.DevExists AndAlso _dualSamples.ImportExists) Then Return
            If String.Equals(_activeSampleSourceKey, "Dev", StringComparison.OrdinalIgnoreCase) Then
                _activeSampleSourceKey = "Import"
            Else
                _activeSampleSourceKey = "Dev"
            End If
            ApplyActiveSampleSource()
        End Sub

        ''' <summary>
        ''' サンプル画像・ギャラリー（btnSampleGallery）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSampleGallery_Click(sender As Object, e As EventArgs) Handles btnSampleGallery.Click
            OpenSampleGallery()
        End Sub

        ''' <summary>
        ''' サンプル画像・前（btnSamplePrev）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSamplePrev_Click(sender As Object, e As EventArgs) Handles btnSamplePrev.Click
            NavigateSample(-1)
        End Sub

        ''' <summary>
        ''' サンプル画像・次（btnSampleNext）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSampleNext_Click(sender As Object, e As EventArgs) Handles btnSampleNext.Click
            NavigateSample(1)
        End Sub

        ''' <summary>
        ''' サンプル画像・拡大縮小（btnSampleZoom）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSampleZoom_Click(sender As Object, e As EventArgs) Handles btnSampleZoom.Click
            OpenSampleLightbox()
        End Sub

        ''' <summary>
        ''' サンプル画像（picSample）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub picSample_Click(sender As Object, e As EventArgs) Handles picSample.Click
            OpenSampleLightbox()
        End Sub

        ''' <summary>
        ''' サンプル画像・Refresh（btnSampleRefresh）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSampleRefresh_Click(sender As Object, e As EventArgs) Handles btnSampleRefresh.Click
            ReloadSampleImagesAsync(preserveCurrentPath:=True)
        End Sub

        ''' <summary>
        ''' PhotoInfoEditorForm 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub PhotoInfoEditorForm_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            _sampleLoadGen += 1
            ReplaceSamplePreviewImage(Nothing)
        End Sub

    End Class

End Namespace
