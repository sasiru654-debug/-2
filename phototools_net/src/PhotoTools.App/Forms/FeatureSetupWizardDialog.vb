Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FeatureSetupWizardDialog.vb
'   初回起動時または設定画面から開く機能選択ウィザード。RAW・現像・アーカイブのON/OFF、撮影者名、基準フォルダ一括提案を案内する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 初回起動時および設定画面から呼び出せる機能ON/OFF・基本プロファイルセットアップウィザード。
    ''' プリセット選択と3機能（RAW / 現像 / アーカイブ）の独立チェックを併用でき、既存設定パスを非破壊で保護する。
    ''' </summary>
    Public Class FeatureSetupWizardDialog
        Inherits Form

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _isReopenFromSettings As Boolean
        Private ReadOnly _saveImmediately As Boolean
        Private _suppressSync As Boolean = False

        Private _lblTitle As Label
        Private _lblSubTitle As Label
        Private _lblModeBadge As Label

        Private _radPresetJpegOnly As RadioButton
        Private _radPresetRawDev As RadioButton
        Private _radPresetFull As RadioButton
        Private _radPresetCustom As RadioButton

        Private _chkEnableRaw As CheckBox
        Private _chkEnableDevelop As CheckBox
        Private _chkEnableArchive As CheckBox
        Private _lblImpactPreview As Label

        Private _txtPhotographerName As TextBox
        Private _txtBaseFolder As TextBox
        Private _btnBrowseBase As Button
        Private _btnAutoSuggest As Button

        Private _txtImportRoot1 As TextBox
        Private _btnBrowseImport1 As Button
        Private _txtRawSaveRoot As TextBox
        Private _btnBrowseRaw As Button
        Private _txtDevelopedRoot As TextBox
        Private _btnBrowseDev As Button
        Private _txtImportArchiveRoot As TextBox
        Private _btnBrowseArchive As Button
        Private _txtExcelPath As TextBox
        Private _btnBrowseExcel As Button

        Private _btnStart As Button
        Private _btnSkip As Button

        ''' <summary>
        ''' FeatureSetupWizardDialog のインスタンスを初期化する（引数: cfg、isReopenFromSettings、saveImmediately）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional isReopenFromSettings As Boolean = False, Optional saveImmediately As Boolean = True)
            _cfg = If(cfg, ConfigService.Load())
            _isReopenFromSettings = isReopenFromSettings
            _saveImmediately = saveImmediately
            InitializeUi()
            LoadFromConfig()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' UIについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeUi()
            Text = _cfg.FormatWindowTitle("PhotoTools 初回セットアップ — 機能選択と基本設定")
            StartPosition = FormStartPosition.CenterScreen
            FormBorderStyle = FormBorderStyle.FixedDialog
            MaximizeBox = False
            MinimizeBox = False
            ClientSize = New Size(760, 710)
            Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            BackColor = Color.FromArgb(248, 250, 252)

            ' ヘッダーバナー
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 76,
                .BackColor = Color.FromArgb(30, 41, 59),
                .Padding = New Padding(18, 12, 18, 10)
            }
            _lblTitle = New Label() With {
                .Text = "PhotoTools 初回セットアップ",
                .Font = New Font("Yu Gothic UI", 13.0F, FontStyle.Bold),
                .ForeColor = Color.White,
                .AutoSize = True,
                .Location = New Point(18, 10)
            }
            _lblModeBadge = New Label() With {
                .Text = If(_cfg.IsEditionLockedThirdParty, "配布版", If(_cfg.IsDistributionTestMode, "配布モード（テスト中）", "通常版")),
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Bold),
                .ForeColor = Color.White,
                .BackColor = If(_cfg.EffectiveThirdPartyMode, Color.FromArgb(14, 116, 144), Color.FromArgb(71, 85, 105)),
                .AutoSize = True,
                .Padding = New Padding(8, 3, 8, 3),
                .Location = New Point(560, 12)
            }
            _lblSubTitle = New Label() With {
                .Text = "撮影・管理スタイルに合わせて使用する機能を選んでください（後から設定画面でいつでも変更できます）。",
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(203, 213, 225),
                .AutoSize = False,
                .Size = New Size(724, 30),
                .Location = New Point(18, 40)
            }
            pnlHeader.Controls.Add(_lblTitle)
            pnlHeader.Controls.Add(_lblModeBadge)
            pnlHeader.Controls.Add(_lblSubTitle)
            Controls.Add(pnlHeader)

            ' 1) 運用スタイル・機能ON/OFF
            Dim grpFeatures As New GroupBox() With {
                .Text = "1. 使用する機能の選択（プリセット ＋ 3項目個別ON/OFF）",
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold),
                .Location = New Point(16, 88),
                .Size = New Size(728, 296),
                .BackColor = Color.White
            }

            Dim lblPresetCap As New Label() With {
                .Text = "運用プリセット:",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .AutoSize = True,
                .Location = New Point(14, 26)
            }
            _radPresetJpegOnly = New RadioButton() With {
                .Text = "JPEGのみシンプル運用（RAW・現像・アーカイブ すべてOFF）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 48)
            }
            _radPresetRawDev = New RadioButton() With {
                .Text = "RAW＋現像のみ（RAW・現像 ON ／ アーカイブ OFF）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 72)
            }
            _radPresetFull = New RadioButton() With {
                .Text = "フル運用（RAW・現像・アーカイブ すべてON）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 96)
            }
            _radPresetCustom = New RadioButton() With {
                .Text = "カスタム（下のチェックで個別に設定）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(400, 96)
            }

            AddHandler _radPresetJpegOnly.CheckedChanged, AddressOf OnPresetRadioChanged
            AddHandler _radPresetRawDev.CheckedChanged, AddressOf OnPresetRadioChanged
            AddHandler _radPresetFull.CheckedChanged, AddressOf OnPresetRadioChanged

            Dim sep1 As New Label() With {
                .BorderStyle = BorderStyle.Fixed3D,
                .Location = New Point(14, 124),
                .Size = New Size(700, 2)
            }

            Dim lblCheckCap As New Label() With {
                .Text = "個別機能ON/OFF（それぞれ独立して切り替え可能）:",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .AutoSize = True,
                .Location = New Point(14, 132)
            }
            _chkEnableRaw = New CheckBox() With {
                .Text = "RAWデータ管理（Step3 RAW移動・複製、RAW保存先管理、RAW連動仕分け）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 155)
            }
            _chkEnableDevelop = New CheckBox() With {
                .Text = "現像機能（現像後フォルダ管理、Step5 JPEG振分、Step6 比較削除）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 180)
            }
            _chkEnableArchive = New CheckBox() With {
                .Text = "アーカイブフォルダ（長期アーカイブ段階、Step7 アーカイブ移動、年\期整理）",
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(26, 205)
            }

            AddHandler _chkEnableRaw.CheckedChanged, AddressOf OnFeatureCheckChanged
            AddHandler _chkEnableDevelop.CheckedChanged, AddressOf OnFeatureCheckChanged
            AddHandler _chkEnableArchive.CheckedChanged, AddressOf OnFeatureCheckChanged

            Dim pnlPreview As New Panel() With {
                .Location = New Point(14, 232),
                .Size = New Size(700, 54),
                .BackColor = Color.FromArgb(241, 245, 249),
                .BorderStyle = BorderStyle.FixedSingle,
                .Padding = New Padding(8, 5, 8, 5)
            }
            _lblImpactPreview = New Label() With {
                .Dock = DockStyle.Fill,
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(30, 41, 59)
            }
            pnlPreview.Controls.Add(_lblImpactPreview)

            grpFeatures.Controls.AddRange(New Control() {
                lblPresetCap, _radPresetJpegOnly, _radPresetRawDev, _radPresetFull, _radPresetCustom,
                sep1, lblCheckCap, _chkEnableRaw, _chkEnableDevelop, _chkEnableArchive, pnlPreview
            })
            Controls.Add(grpFeatures)

            ' 2) 基本設定（撮影者名・フォルダ）
            Dim grpProfile As New GroupBox() With {
                .Text = "2. 基本設定（撮影者名・写真フォルダ）",
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold),
                .Location = New Point(16, 394),
                .Size = New Size(728, 252),
                .BackColor = Color.White
            }

            Dim y As Integer = 26
            AddRowLabel(grpProfile, "撮影者名 (任意):", 14, y + 3)
            _txtPhotographerName = New TextBox() With {
                .Location = New Point(165, y),
                .Size = New Size(240, 24),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .PlaceholderText = "送付文の名乗り用（空欄なら自動省略）"
            }
            Dim lblPhotoHint As New Label() With {
                .Text = "※送付定型文の {撮影者名} に自動反映されます",
                .Font = New Font("Yu Gothic UI", 8.25F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(100, 116, 139),
                .AutoSize = True,
                .Location = New Point(414, y + 4)
            }
            grpProfile.Controls.Add(_txtPhotographerName)
            grpProfile.Controls.Add(lblPhotoHint)

            y += 32
            AddRowLabel(grpProfile, "基準フォルダ一括設定:", 14, y + 3)
            _txtBaseFolder = New TextBox() With {
                .Location = New Point(165, y),
                .Size = New Size(350, 24),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .PlaceholderText = "例: C:\Users\...\Pictures\PhotoTools"
            }
            _btnBrowseBase = CreateBrowseButton(521, y - 1)
            _btnAutoSuggest = New Button() With {
                .Text = "有効フォルダを自動セット",
                .Location = New Point(560, y - 1),
                .Size = New Size(154, 26),
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular),
                .BackColor = Color.FromArgb(224, 242, 254),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnBrowseBase.Click, AddressOf OnBrowseBaseFolderClick
            AddHandler _btnAutoSuggest.Click, AddressOf OnAutoSuggestFoldersClick
            grpProfile.Controls.AddRange(New Control() {_txtBaseFolder, _btnBrowseBase, _btnAutoSuggest})

            y += 34
            AddRowLabel(grpProfile, "取込フォルダ (メイン):", 14, y + 3)
            _txtImportRoot1 = CreatePathBox(165, y)
            _btnBrowseImport1 = CreateBrowseButton(678, y - 1)
            AddHandler _btnBrowseImport1.Click, Sub() BrowseFolderInto(_txtImportRoot1, "取込フォルダを選択")
            grpProfile.Controls.AddRange(New Control() {_txtImportRoot1, _btnBrowseImport1})

            y += 30
            AddRowLabel(grpProfile, "RAW保存先:", 14, y + 3)
            _txtRawSaveRoot = CreatePathBox(165, y)
            _btnBrowseRaw = CreateBrowseButton(678, y - 1)
            AddHandler _btnBrowseRaw.Click, Sub() BrowseFolderInto(_txtRawSaveRoot, "RAW保存先フォルダを選択")
            grpProfile.Controls.AddRange(New Control() {_txtRawSaveRoot, _btnBrowseRaw})

            y += 30
            AddRowLabel(grpProfile, "現像後フォルダ:", 14, y + 3)
            _txtDevelopedRoot = CreatePathBox(165, y)
            _btnBrowseDev = CreateBrowseButton(678, y - 1)
            AddHandler _btnBrowseDev.Click, Sub() BrowseFolderInto(_txtDevelopedRoot, "現像後フォルダを選択")
            grpProfile.Controls.AddRange(New Control() {_txtDevelopedRoot, _btnBrowseDev})

            y += 30
            AddRowLabel(grpProfile, "アーカイブ先 (取込):", 14, y + 3)
            _txtImportArchiveRoot = CreatePathBox(165, y)
            _btnBrowseArchive = CreateBrowseButton(678, y - 1)
            AddHandler _btnBrowseArchive.Click, Sub() BrowseFolderInto(_txtImportArchiveRoot, "アーカイブ先フォルダを選択")
            grpProfile.Controls.AddRange(New Control() {_txtImportArchiveRoot, _btnBrowseArchive})

            y += 30
            AddRowLabel(grpProfile, "Excel管理台帳 (.xlsx):", 14, y + 3)
            _txtExcelPath = CreatePathBox(165, y)
            _btnBrowseExcel = CreateBrowseButton(678, y - 1)
            AddHandler _btnBrowseExcel.Click, AddressOf OnBrowseExcelClick
            grpProfile.Controls.AddRange(New Control() {_txtExcelPath, _btnBrowseExcel})

            Controls.Add(grpProfile)

            ' フッターボタン
            _btnSkip = New Button() With {
                .Text = If(_isReopenFromSettings, "キャンセル", "このまま開始（後で設定）"),
                .Location = New Point(410, 658),
                .Size = New Size(165, 36),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            }
            _btnStart = New Button() With {
                .Text = If(_isReopenFromSettings, "この設定を反映", "この設定で開始"),
                .Location = New Point(584, 658),
                .Size = New Size(160, 36),
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold),
                .BackColor = Color.FromArgb(37, 99, 235),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnSkip.Click, AddressOf OnSkipClick
            AddHandler _btnStart.Click, AddressOf OnStartClick

            Controls.Add(_btnSkip)
            Controls.Add(_btnStart)
            AcceptButton = _btnStart
            CancelButton = _btnSkip
        End Sub

        ''' <summary>
        ''' 行・ラベルについて項目を追加する。
        ''' </summary>
        Private Shared Sub AddRowLabel(parent As Control, text As String, x As Integer, y As Integer)
            parent.Controls.Add(New Label() With {
                .Text = text,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Regular),
                .AutoSize = True,
                .Location = New Point(x, y)
            })
        End Sub

        ''' <summary>
        ''' パス・Boxについて新規に生成する。
        ''' </summary>
        Private Shared Function CreatePathBox(x As Integer, y As Integer) As TextBox
            Return New TextBox() With {
                .Location = New Point(x, y),
                .Size = New Size(506, 24),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            }
        End Function

        ''' <summary>
        ''' Browse・ボタンについて新規に生成する。
        ''' </summary>
        Private Shared Function CreateBrowseButton(x As Integer, y As Integer) As Button
            Return New Button() With {
                .Text = "...",
                .Location = New Point(x, y),
                .Size = New Size(34, 25),
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
            }
        End Function

        ''' <summary>
        ''' 設定について読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadFromConfig()
            _suppressSync = True
            Try
                Dim isNewInstall As Boolean = Not _cfg.HasExistingIniFile AndAlso Not _cfg.FeatureProfileInitialized
                ' 配布モード向けの初期機能構成を適用する
                If isNewInstall AndAlso _cfg.EffectiveThirdPartyMode Then
                    _chkEnableRaw.Checked = False
                    _chkEnableDevelop.Checked = False
                    _chkEnableArchive.Checked = False
                Else
                    _chkEnableRaw.Checked = _cfg.SavedEnableRawWorkflow
                    _chkEnableDevelop.Checked = _cfg.SavedEnableDevelopWorkflow
                    _chkEnableArchive.Checked = _cfg.SavedEnableArchiveWorkflow
                End If

                If _cfg.HasExistingIniFile AndAlso Not _isReopenFromSettings Then
                    _lblSubTitle.Text = "既存の設定を検出しました（既存パス・データはそのまま保護されます）。使用する機能を確認して開始してください。"
                End If

                _txtPhotographerName.Text = If(_cfg.PhotographerName, "")
                _txtImportRoot1.Text = If(_cfg.ImportRoot1, "")
                _txtRawSaveRoot.Text = If(_cfg.RawSaveRoot, "")
                _txtDevelopedRoot.Text = If(_cfg.DevelopedRoot, "")
                _txtImportArchiveRoot.Text = If(_cfg.ImportArchiveRoot, "")
                _txtExcelPath.Text = If(_cfg.ExcelPath, "")

                If String.IsNullOrWhiteSpace(_cfg.ImportRoot1) Then
                    Dim pics As String = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
                    If Not String.IsNullOrWhiteSpace(pics) Then
                        _txtBaseFolder.Text = Path.Combine(pics, "PhotoTools")
                    End If
                End If

                SyncPresetRadioFromChecks()
            Finally
                _suppressSync = False
            End Try
            RefreshDynamicState()
        End Sub

        ''' <summary>
        ''' プリセット・ラジオ選択・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnPresetRadioChanged(sender As Object, e As EventArgs)
            If _suppressSync Then Return
            Dim rad As RadioButton = TryCast(sender, RadioButton)
            If rad Is Nothing OrElse Not rad.Checked Then Return

            _suppressSync = True
            Try
                If Object.ReferenceEquals(rad, _radPresetJpegOnly) Then
                    _chkEnableRaw.Checked = False
                    _chkEnableDevelop.Checked = False
                    _chkEnableArchive.Checked = False
                ElseIf Object.ReferenceEquals(rad, _radPresetRawDev) Then
                    _chkEnableRaw.Checked = True
                    _chkEnableDevelop.Checked = True
                    _chkEnableArchive.Checked = False
                ElseIf Object.ReferenceEquals(rad, _radPresetFull) Then
                    _chkEnableRaw.Checked = True
                    _chkEnableDevelop.Checked = True
                    _chkEnableArchive.Checked = True
                End If
            Finally
                _suppressSync = False
            End Try
            RefreshDynamicState()
        End Sub

        ''' <summary>
        ''' 機能ON/OFF・チェック状態・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnFeatureCheckChanged(sender As Object, e As EventArgs)
            If _suppressSync Then Return
            _suppressSync = True
            Try
                SyncPresetRadioFromChecks()
            Finally
                _suppressSync = False
            End Try
            RefreshDynamicState()
        End Sub

        ''' <summary>
        ''' プリセット・ラジオ選択・Checksについて関連データや画面状態を同期する。
        ''' </summary>
        Private Sub SyncPresetRadioFromChecks()
            Dim r As Boolean = _chkEnableRaw.Checked
            Dim d As Boolean = _chkEnableDevelop.Checked
            Dim a As Boolean = _chkEnableArchive.Checked
            If Not r AndAlso Not d AndAlso Not a Then
                _radPresetJpegOnly.Checked = True
            ElseIf r AndAlso d AndAlso Not a Then
                _radPresetRawDev.Checked = True
            ElseIf r AndAlso d AndAlso a Then
                _radPresetFull.Checked = True
            Else
                _radPresetCustom.Checked = True
            End If
        End Sub

        ''' <summary>
        ''' Dynamic・状態について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshDynamicState()
            Dim rawOn As Boolean = _chkEnableRaw.Checked
            Dim devOn As Boolean = _chkEnableDevelop.Checked
            Dim archOn As Boolean = _chkEnableArchive.Checked

            _txtRawSaveRoot.Enabled = rawOn
            _btnBrowseRaw.Enabled = rawOn
            _txtDevelopedRoot.Enabled = devOn
            _btnBrowseDev.Enabled = devOn
            _txtImportArchiveRoot.Enabled = archOn
            _btnBrowseArchive.Enabled = archOn

            Dim mainFolderText As String = If(devOn, "現像後フォルダ（未現像時は取込フォルダ補完）", "取込フォルダをそのまま管理・送付・台帳対象として使用")
            Dim disabledList As New List(Of String)()
            If Not rawOn Then disabledList.Add("RAW移動・複製 / RAW開く")
            If Not devOn Then disabledList.Add("Step4〜6現像系 / 現像後開く")
            If Not archOn Then disabledList.Add("Step7アーカイブ / 長期アーカイブ段階")
            ' 配布モード向けの表示制御サマリを追記する
            If _cfg.EffectiveThirdPartyMode Then
                disabledList.Add("Luminar / MEGA / Discord / AIキャラ検索 / 作業用2段階(非表示)")
            End If

            Dim disabledSummary As String = If(disabledList.Count = 0, "なし（全機能ON）", String.Join("、", disabledList))
            _lblImpactPreview.Text = String.Format("メイン対象: {0}{1}無効/制限される機能: {2}", mainFolderText, ControlChars.CrLf, disabledSummary)
        End Sub

        ''' <summary>
        ''' Browse・基準・フォルダ・Clickについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnBrowseBaseFolderClick(sender As Object, e As EventArgs)
            BrowseFolderInto(_txtBaseFolder, "写真管理の基準フォルダを選択")
        End Sub

        ''' <summary>
        ''' 自動・Suggest・Folders・Clickについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnAutoSuggestFoldersClick(sender As Object, e As EventArgs)
            Dim baseDir As String = ConfigService.NormalizeDirPath(_txtBaseFolder.Text)
            If String.IsNullOrWhiteSpace(baseDir) Then
                MessageBox.Show(Me, "先に基準フォルダを入力または選択してください。", "基準フォルダ未入力", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim tempCfg As New AppConfig() With {
                .EnableRawWorkflow = _chkEnableRaw.Checked,
                .EnableDevelopWorkflow = _chkEnableDevelop.Checked,
                .EnableArchiveWorkflow = _chkEnableArchive.Checked,
                .LedgerFileName = If(String.IsNullOrWhiteSpace(_cfg.LedgerFileName), "写真管理一覧.xlsx", _cfg.LedgerFileName)
            }
            ConfigService.ApplySuggestedBaseFolders(tempCfg, baseDir, overwriteExisting:=True)

            _txtImportRoot1.Text = tempCfg.ImportRoot1
            If _chkEnableRaw.Checked Then _txtRawSaveRoot.Text = tempCfg.RawSaveRoot
            If _chkEnableDevelop.Checked Then _txtDevelopedRoot.Text = tempCfg.DevelopedRoot
            If _chkEnableArchive.Checked Then _txtImportArchiveRoot.Text = tempCfg.ImportArchiveRoot
            _txtExcelPath.Text = tempCfg.ExcelPath
        End Sub

        ''' <summary>
        ''' Browse・フォルダ・Intoに関する処理を実行する（FolderBrowserDialog を開く）。
        ''' </summary>
        Private Sub BrowseFolderInto(targetBox As TextBox, description As String)
            Using dlg As New FolderBrowserDialog()
                dlg.Description = description
                If Not String.IsNullOrWhiteSpace(targetBox.Text) AndAlso Directory.Exists(targetBox.Text) Then
                    dlg.SelectedPath = targetBox.Text
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    targetBox.Text = dlg.SelectedPath
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Browse・Excel台帳・Clickについてイベント発生時の後続処理を実行する（SaveFileDialog を開く）。
        ''' </summary>
        Private Sub OnBrowseExcelClick(sender As Object, e As EventArgs)
            Using dlg As New SaveFileDialog()
                dlg.Title = "Excel管理台帳 (.xlsx) の保存先を選択"
                dlg.Filter = "Excel ブック (*.xlsx)|*.xlsx"
                dlg.OverwritePrompt = False
                dlg.FileName = If(String.IsNullOrWhiteSpace(_txtExcelPath.Text), "写真管理一覧.xlsx", Path.GetFileName(_txtExcelPath.Text))
                Dim curDir As String = If(String.IsNullOrWhiteSpace(_txtExcelPath.Text), "", Path.GetDirectoryName(_txtExcelPath.Text))
                If Not String.IsNullOrWhiteSpace(curDir) AndAlso Directory.Exists(curDir) Then
                    dlg.InitialDirectory = curDir
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    _txtExcelPath.Text = dlg.FileName
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Start・Clickについてイベント発生時の後続処理を実行する（settings.ini へ保存・エラー時はログ記録）。
        ''' </summary>
        Private Sub OnStartClick(sender As Object, e As EventArgs)
            ApplyToConfig(markInitialized:=True)
            If _saveImmediately Then
                Try
                    ConfigService.Save(_cfg)
                Catch ex As Exception
                    AppLogger.WriteError("FeatureSetupWizardDialog", ex, "Save")
                    MessageBox.Show(Me, "設定の保存に失敗しました:" & ControlChars.CrLf & ex.Message, "保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    Return
                End Try
            End If
            DialogResult = DialogResult.OK
            Close()
        End Sub

        ''' <summary>
        ''' Skip・Clickについてイベント発生時の後続処理を実行する（settings.ini へ保存）。
        ''' </summary>
        Private Sub OnSkipClick(sender As Object, e As EventArgs)
            If Not _isReopenFromSettings AndAlso _saveImmediately Then
                ' 初回起動でスキップした場合も、次回以降ループ表示しないよう現在設定のまま初期化済みとして保存
                _cfg.FeatureProfileInitialized = True
                Try
                    ConfigService.Save(_cfg)
                Catch
                End Try
            End If
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

        ''' <summary>
        ''' 設定について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyToConfig(markInitialized As Boolean)
            _cfg.EnableRawWorkflow = _chkEnableRaw.Checked
            _cfg.EnableDevelopWorkflow = _chkEnableDevelop.Checked
            _cfg.EnableArchiveWorkflow = _chkEnableArchive.Checked
            _cfg.PhotographerName = _txtPhotographerName.Text.Trim()

            ' 既存データの非破壊保護：有効な入力欄のみ上書きし、OFF機能の既存パスは消さずに保持する
            _cfg.ImportRoot1 = ConfigService.NormalizeDirPath(_txtImportRoot1.Text)
            If _chkEnableRaw.Checked Then
                _cfg.RawSaveRoot = ConfigService.NormalizeDirPath(_txtRawSaveRoot.Text)
            End If
            If _chkEnableDevelop.Checked Then
                _cfg.DevelopedRoot = ConfigService.NormalizeDirPath(_txtDevelopedRoot.Text)
            End If
            If _chkEnableArchive.Checked Then
                _cfg.ImportArchiveRoot = ConfigService.NormalizeDirPath(_txtImportArchiveRoot.Text)
                ' 新規環境で基準フォルダから自動提案された場合のサブアーカイブ先補完
                If Not _cfg.HasExistingIniFile AndAlso Not String.IsNullOrWhiteSpace(_txtBaseFolder.Text) Then
                    Dim normBase As String = ConfigService.NormalizeDirPath(_txtBaseFolder.Text)
                    If _chkEnableRaw.Checked AndAlso String.IsNullOrWhiteSpace(_cfg.RawArchiveRoot) Then
                        _cfg.RawArchiveRoot = Path.Combine(normBase, "アーカイブ", "RAW")
                    End If
                    If _chkEnableDevelop.Checked AndAlso String.IsNullOrWhiteSpace(_cfg.DevelopedArchiveRoot) Then
                        _cfg.DevelopedArchiveRoot = Path.Combine(normBase, "アーカイブ", "現像後")
                    End If
                End If
            End If

            Dim excelVal As String = _txtExcelPath.Text.Trim()
            If Not String.IsNullOrWhiteSpace(excelVal) Then
                _cfg.ExcelPath = excelVal
            ElseIf String.IsNullOrWhiteSpace(_cfg.ExcelPath) Then
                Dim primaryRoot As String = _cfg.GetPrimaryRootFolder()
                If Not String.IsNullOrWhiteSpace(primaryRoot) Then
                    _cfg.ExcelPath = Path.Combine(primaryRoot, If(String.IsNullOrWhiteSpace(_cfg.LedgerFileName), "写真管理一覧.xlsx", _cfg.LedgerFileName))
                End If
            End If

            If markInitialized Then
                _cfg.FeatureProfileInitialized = True
            End If
        End Sub
    End Class

End Namespace
