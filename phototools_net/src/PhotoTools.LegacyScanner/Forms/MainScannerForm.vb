Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 MainScannerForm.vb
'   過去フォルダ発掘ツールのメイン画面。スキャン対象ルート設定、オフライン画像解析、オンライン名前照合、判定キュー処理、DB一括反映を統括する。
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
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Models
Imports PhotoTools.LegacyScanner.Services

Namespace Forms

    ''' <summary>
    ''' 過去フォルダ発掘ツールのメイン画面。スキャン対象ルート設定、オフライン画像解析、オンライン名前照合、判定キュー処理、DB一括反映を統括する。
    ''' </summary>
    Public Class MainScannerForm

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _session As LegacyScanSession
        Private _cts As CancellationTokenSource = Nothing
        Private _isBusy As Boolean = False

        ' 現在インスペクタで表示中のコンテキスト
        Private _selectedFolderKey As String = ""
        Private _selectedFilePath As String = ""
        Private _selectedImageRec As CandidateImageRecord = Nothing
        Private _selectedNonPhotoRec As NonPhotoFileRecord = Nothing
        Private _previewRotateDeg As Integer = 0

        ''' <summary>
        ''' MainScannerForm のインスタンスを初期化する（引数: cfg）。
        ''' </summary>
        Public Sub New(cfg As AppConfig)
            _cfg = If(cfg, ConfigService.Load())
            _session = LegacySessionService.Load(_cfg)
            InitializeComponent()
            InitializeCombosAndOptions()
            RunStartupDiagnostics()
            RefreshAllViews()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Combos・オプション設定について初期化して構築する。
        ''' </summary>
        Private Sub InitializeCombosAndOptions()
            cboScanDepth.Items.Clear()
            cboScanDepth.Items.Add("高速 (先頭・末尾＋スクショ優先)")
            cboScanDepth.Items.Add("標準バランス (全画像を特徴分類→OCR)")
            cboScanDepth.Items.Add("徹底再試行 (候補＋多段総当たりOCR)")

            Dim presetLabels As String() = {
                "標準 (通常＋ダーク自動反転)",
                "ダークモード強調反転 (スマホX黒画面)",
                "名刺・細字 2倍拡大＋コントラスト",
                "スケッチブック 高コントラスト二値化",
                "4方向回転 総当たり (0/90/180/270°)",
                "徹底 全パターン総当たり"
            }
            cboSingleOcrPreset.Items.Clear()
            cboBatchReOcrPreset.Items.Clear()
            For Each lbl In presetLabels
                cboSingleOcrPreset.Items.Add(lbl)
                cboBatchReOcrPreset.Items.Add(lbl)
            Next
            cboSingleOcrPreset.SelectedIndex = 5 ' ExhaustiveAll を単体再試行の既定に
            cboBatchReOcrPreset.SelectedIndex = 5

            Dim opt As ScanOptionsConfig = _session.Options
            chkRootImp1.Checked = opt.IncludeImportRoot1
            chkRootImp2.Checked = opt.IncludeImportRoot2
            chkRootImpArc.Checked = opt.IncludeImportArchiveRoot
            chkRootDev.Checked = opt.IncludeDevelopedRoot
            chkRootDevArc.Checked = opt.IncludeDevelopedArchiveRoot
            chkRootRaw1.Checked = opt.IncludeRawSaveRoot
            chkRootRaw2.Checked = opt.IncludeRawSaveRoot2
            chkRootRawArc.Checked = opt.IncludeRawArchiveRoot
            cboScanDepth.SelectedIndex = Math.Max(0, Math.Min(2, CInt(opt.ScanDepth)))
            nudSensitivity.Value = Math.Max(0, Math.Min(100, opt.ImageSensitivity))
            txtDateFrom.Text = If(opt.DateFromFilter, "")
            txtDateTo.Text = If(opt.DateToFilter, "")
            chkOnlyMissingDb.Checked = opt.OnlyMissingDbAccounts
            chkOnlyUnresolved.Checked = opt.OnlyUnresolvedFolders
            chkScanImages.Checked = opt.ScanImagesEnabled
            chkAutoFetchOnline.Checked = opt.AutoFetchOnlineNamesAfterScan
            chkIncludePhotoInfo.Checked = opt.IncludePhotoInfoTxtInNonPhoto
        End Sub

        ''' <summary>
        ''' Pull・オプション設定・UIに関する処理を実行する。
        ''' </summary>
        Private Sub PullOptionsFromUi()
            Dim opt As ScanOptionsConfig = _session.Options
            opt.IncludeImportRoot1 = chkRootImp1.Checked
            opt.IncludeImportRoot2 = chkRootImp2.Checked
            opt.IncludeImportArchiveRoot = chkRootImpArc.Checked
            opt.IncludeDevelopedRoot = chkRootDev.Checked
            opt.IncludeDevelopedArchiveRoot = chkRootDevArc.Checked
            opt.IncludeRawSaveRoot = chkRootRaw1.Checked
            opt.IncludeRawSaveRoot2 = chkRootRaw2.Checked
            opt.IncludeRawArchiveRoot = chkRootRawArc.Checked
            opt.ScanDepth = CType(Math.Max(0, cboScanDepth.SelectedIndex), ScanDepthMode)
            opt.ImageSensitivity = CInt(nudSensitivity.Value)
            opt.DateFromFilter = txtDateFrom.Text.Trim()
            opt.DateToFilter = txtDateTo.Text.Trim()
            opt.OnlyMissingDbAccounts = chkOnlyMissingDb.Checked
            opt.OnlyUnresolvedFolders = chkOnlyUnresolved.Checked
            opt.ScanImagesEnabled = chkScanImages.Checked
            opt.AutoFetchOnlineNamesAfterScan = chkAutoFetchOnline.Checked
            opt.IncludePhotoInfoTxtInNonPhoto = chkIncludePhotoInfo.Checked
        End Sub

        ''' <summary>
        ''' Startup・Diagnosticsについて処理を実行する。
        ''' </summary>
        Private Sub RunStartupDiagnostics()
            Dim diag As WindowsOcrDiagnostic = OfflineImageAnalyzerService.CheckWindowsOcrStatus()
            Dim roots As List(Of RootScanDescriptor) = LegacyRootScannerService.BuildTargetRoots(_cfg, _session.Options)
            lblOcrStatus.Text = String.Format("{0}  |  接続中ルート: {1}/8  |  セッション保存先: {2}",
                                              diag.SummaryMessage, roots.Count, LegacySessionService.GetSessionPath(_cfg))
            AppendLog(diag.SummaryMessage)
            If _session.TotalRunCount > 0 Then
                AppendLog(String.Format("前回の作業セッションを復元しました（累計実行={0}回 / フォルダ={1}件 / 非写真={2}件 / 候補画像={3}件）。",
                                        _session.TotalRunCount, _session.FolderFindings.Count, _session.NonPhotoFiles.Count, _session.CandidateImages.Count))
            End If
        End Sub

        ''' <summary>
        ''' 処理中状態・状態について対象の値を設定する。
        ''' </summary>
        Private Sub SetBusyState(busy As Boolean)
            _isBusy = busy
            btnStartScan.Enabled = Not busy
            btnCancelWork.Enabled = busy
            btnFetchAllOnlineNames.Enabled = Not busy
            btnOpenDecisionWizard.Enabled = Not busy
            btnOpenApplyDialog.Enabled = Not busy
            btnBatchReOcrUnreadable.Enabled = Not busy
            btnRunSingleReOcr.Enabled = Not busy
            pnlOptions.Enabled = Not busy
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLog(msg As String)
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of String)(AddressOf AppendLog), msg)
                Return
            End If
            txtMainLog.AppendText(String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, msg, ControlChars.CrLf))
        End Sub

        ''' <summary>
        ''' 進捗・UIについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateProgressUi(info As ScanProgressInfo)
            If IsDisposed OrElse Disposing OrElse info Is Nothing Then Return
            If info.TotalCount > 0 Then
                pbScan.Style = ProgressBarStyle.Blocks
                pbScan.Maximum = info.TotalCount
                pbScan.Value = Math.Max(0, Math.Min(info.TotalCount, info.ProcessedCount))
            Else
                pbScan.Style = ProgressBarStyle.Marquee
            End If
            lblProgress.Text = String.Format("{0} | {1} (非写真:{2} / 候補画像:{3} / 読取不可:{4})",
                                             info.PhaseLabel,
                                             If(String.IsNullOrWhiteSpace(info.CurrentPath), "", info.CurrentPath),
                                             info.FoundNonPhotoCount,
                                             info.FoundCandidateImageCount,
                                             info.UnreadableImageCount)
        End Sub

        ''' <summary>
        ''' 全体・Viewsについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshAllViews()
            LegacyRootScannerService.RecalculateAllFolderStatuses(_session)
            Dim kw As String = txtSearch.Text.Trim()

            BindFoldersList(kw)
            BindNonPhotosList(kw)
            BindImagesList(kw)
            BindDecisionsList(kw)

            Dim readyCnt As Integer = LegacyDbApplyService.BuildApplyPreview(_session).Count
            Dim decisionCnt As Integer = GetPendingDecisionFolders().Count
            Dim unreadCnt As Integer = _session.CandidateImages.Where(Function(c) Not c.IsExcluded AndAlso Not c.IsReadableSuccess AndAlso String.IsNullOrWhiteSpace(c.ManualHandle)).Count()

            tpFolders.Text = String.Format("① フォルダ別候補 ({0})", _session.FolderFindings.Where(Function(f) f.Candidates.Count > 0 OrElse f.UnreadableImageCount > 0 OrElse f.NonPhotoFileCount > 0).Count())
            tpNonPhotos.Text = String.Format("② 非写真ファイル全件 ({0})", _session.NonPhotoFiles.Count)
            tpImages.Text = String.Format("③ 候補画像・読取不可 ({0} / 不可:{1})", _session.CandidateImages.Count, unreadCnt)
            tpDecisions.Text = String.Format("④ 要判断キュー ({0})", lvDecisions.Items.Count)

            btnOpenDecisionWizard.Text = String.Format("要判断を対話処理 ({0}件)", decisionCnt)
            btnOpenApplyDialog.Text = String.Format("DB・写真情報.txtへ反映 ({0}件)", readyCnt)
        End Sub

        ''' <summary>
        ''' Folders・一覧についてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindFoldersList(kw As String)
            lvFolders.BeginUpdate()
            Try
                lvFolders.Items.Clear()
                Dim rows = _session.FolderFindings.
                    Where(Function(f) f.Candidates.Count > 0 OrElse f.UnreadableImageCount > 0 OrElse f.NonPhotoFileCount > 0).
                    OrderByDescending(Function(f) f.Status = LegacyFindingStatus.NeedsDecision).
                    ThenByDescending(Function(f) f.Status = LegacyFindingStatus.AutoReady).
                    ThenByDescending(Function(f) f.FolderKey, StringComparer.OrdinalIgnoreCase)

                For Each f In rows
                    Dim selectedCands As List(Of DetectedAccountCandidate) = f.Candidates.Where(Function(c) c.Selected).ToList()
                    Dim handlesStr As String = String.Join(" / ", selectedCands.Select(Function(c) c.Handle))
                    Dim namesStr As String = String.Join(" / ", selectedCands.Select(Function(c) c.EffectiveDisplayName()).Where(Function(s) Not String.IsNullOrWhiteSpace(s)))
                    Dim dbStr As String = String.Join(" / ", f.ExistingDbAccounts)
                    Dim srcStr As String = String.Join(", ", f.Candidates.Select(Function(c) c.SourceKind).Distinct())

                    If Not MatchesKeyword(kw, f.FolderKey, handlesStr, namesStr, dbStr, f.DecisionReason) Then Continue For

                    Dim statusText As String = GetFindingStatusLabel(f.Status)
                    If selectedCands.Count > 1 AndAlso (f.Status = LegacyFindingStatus.AutoReady OrElse f.Status = LegacyFindingStatus.Applied) Then
                        statusText = String.Format("{0} (複数人 {1}名)", statusText, selectedCands.Count)
                    End If

                    Dim lvi As New ListViewItem(f.FolderKey) With {.Tag = f}
                    lvi.SubItems.Add(statusText)
                    lvi.SubItems.Add(If(String.IsNullOrWhiteSpace(dbStr), "(未登録)", dbStr))
                    lvi.SubItems.Add(handlesStr)
                    lvi.SubItems.Add(namesStr)
                    lvi.SubItems.Add(srcStr)
                    lvi.SubItems.Add(If(f.UnreadableImageCount > 0, f.UnreadableImageCount.ToString() & "枚", "-"))
                    lvi.SubItems.Add(f.DecisionReason)

                    Select Case f.Status
                        Case LegacyFindingStatus.NeedsDecision
                            lvi.BackColor = Color.FromArgb(254, 243, 199)
                        Case LegacyFindingStatus.UnreadableOnly
                            lvi.BackColor = Color.FromArgb(254, 226, 226)
                        Case LegacyFindingStatus.AutoReady
                            lvi.BackColor = Color.FromArgb(236, 253, 245)
                        Case LegacyFindingStatus.Applied
                            lvi.ForeColor = Color.DimGray
                        Case LegacyFindingStatus.Excluded
                            lvi.ForeColor = Color.Gray
                    End Select
                    lvFolders.Items.Add(lvi)
                Next
            Finally
                lvFolders.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' Non・Photos・一覧についてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindNonPhotosList(kw As String)
            lvNonPhotos.BeginUpdate()
            Try
                lvNonPhotos.Items.Clear()
                Dim rows = _session.NonPhotoFiles.
                    OrderByDescending(Function(n) n.Status = NonPhotoFileStatus.AccountExtracted).
                    ThenByDescending(Function(n) n.Status = NonPhotoFileStatus.NeedsDecision).
                    ThenBy(Function(n) n.FolderKey, StringComparer.OrdinalIgnoreCase)

                For Each n In rows
                    Dim handlesStr As String = String.Join(" / ", n.ExtractedHandles)
                    Dim snippet As String = If(Not String.IsNullOrWhiteSpace(n.ContentSnippet), n.ContentSnippet, n.DecisionNote)
                    If Not MatchesKeyword(kw, n.FileName, n.Extension, n.FolderKey, n.RootLabel, handlesStr, snippet) Then Continue For

                    Dim lvi As New ListViewItem(n.FileName) With {.Tag = n}
                    lvi.SubItems.Add(n.Extension)
                    lvi.SubItems.Add(GetNonPhotoStatusLabel(n.Status))
                    lvi.SubItems.Add(n.RootLabel)
                    lvi.SubItems.Add(n.FolderKey)
                    lvi.SubItems.Add(handlesStr)
                    lvi.SubItems.Add(snippet)

                    Select Case n.Status
                        Case NonPhotoFileStatus.AccountExtracted
                            lvi.BackColor = Color.FromArgb(236, 253, 245)
                        Case NonPhotoFileStatus.NeedsDecision
                            lvi.BackColor = Color.FromArgb(254, 243, 199)
                        Case NonPhotoFileStatus.Excluded, NonPhotoFileStatus.Applied
                            lvi.ForeColor = Color.Gray
                    End Select
                    lvNonPhotos.Items.Add(lvi)
                Next
            Finally
                lvNonPhotos.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' 画像群・一覧についてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindImagesList(kw As String)
            lvImages.BeginUpdate()
            Try
                lvImages.Items.Clear()
                Dim onlyUnread As Boolean = chkOnlyUnreadableImages.Checked
                Dim rows = _session.CandidateImages.
                    Where(Function(c) Not onlyUnread OrElse (Not c.IsReadableSuccess AndAlso Not c.IsExcluded AndAlso String.IsNullOrWhiteSpace(c.ManualHandle))).
                    OrderByDescending(Function(c) Not c.IsReadableSuccess AndAlso Not c.IsExcluded AndAlso String.IsNullOrWhiteSpace(c.ManualHandle)).
                    ThenByDescending(Function(c) c.HeuristicScore)

                For Each c In rows
                    Dim handlesStr As String = If(Not String.IsNullOrWhiteSpace(c.ManualHandle), c.ManualHandle & " (手動)", String.Join(" / ", c.ExtractedHandles))
                    Dim kindStr As String = LegacyRootScannerService.GetPhotoKindLabel(c.Kind)
                    If Not MatchesKeyword(kw, c.FileName, c.FolderKey, kindStr, handlesStr, c.RawOcrText, c.Note) Then Continue For

                    Dim statusLabel As String
                    If c.IsExcluded Then
                        statusLabel = "除外済"
                    ElseIf Not String.IsNullOrWhiteSpace(c.ManualHandle) Then
                        statusLabel = "手動入力済"
                    ElseIf c.IsReadableSuccess Then
                        statusLabel = "読取成功"
                    Else
                        statusLabel = "読取不可"
                    End If

                    Dim lvi As New ListViewItem(statusLabel) With {.Tag = c}
                    lvi.SubItems.Add(kindStr)
                    lvi.SubItems.Add(c.HeuristicScore.ToString())
                    lvi.SubItems.Add(c.FileName)
                    lvi.SubItems.Add(c.FolderKey)
                    lvi.SubItems.Add(handlesStr)
                    lvi.SubItems.Add(String.Join(", ", c.TriedPresets))
                    lvi.SubItems.Add(If(Not String.IsNullOrWhiteSpace(c.QrText), "[QR] " & c.QrText, c.Note))

                    If c.IsExcluded Then
                        lvi.ForeColor = Color.Gray
                    ElseIf statusLabel = "読取不可" Then
                        lvi.BackColor = Color.FromArgb(254, 226, 226)
                    Else
                        lvi.BackColor = Color.FromArgb(236, 253, 245)
                    End If
                    lvImages.Items.Add(lvi)
                Next
            Finally
                lvImages.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' Decisions・一覧についてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindDecisionsList(kw As String)
            lvDecisions.BeginUpdate()
            Try
                lvDecisions.Items.Clear()

                ' 1. フォルダ単位の要判断（DB競合・複数アカウント・名前取得失敗・読取不可画像あり）
                For Each f In GetPendingDecisionFolders()
                    Dim kindLbl As String = GetDecisionKindLabel(f.DecisionKind)
                    Dim hint As String = String.Join(" / ", f.Candidates.Select(Function(c) c.Handle))
                    If Not MatchesKeyword(kw, kindLbl, f.FolderKey, f.DecisionReason, hint) Then Continue For

                    Dim lvi As New ListViewItem(kindLbl) With {.Tag = f}
                    lvi.SubItems.Add(f.FolderKey)
                    lvi.SubItems.Add(f.DecisionReason)
                    lvi.SubItems.Add(hint)
                    lvi.BackColor = If(f.DecisionKind = DecisionPromptKind.UnreadableImage, Color.FromArgb(254, 226, 226), Color.FromArgb(254, 243, 199))
                    lvDecisions.Items.Add(lvi)
                Next

                ' 2. 内容不明・未抽出の非写真ファイル
                For Each nf In _session.NonPhotoFiles.Where(Function(n) n.Status = NonPhotoFileStatus.NeedsDecision AndAlso Not n.IsExcluded)
                    If Not MatchesKeyword(kw, nf.FileName, nf.FolderKey, nf.DecisionNote, nf.ContentSnippet) Then Continue For
                    Dim lvi As New ListViewItem("非写真ファイル要確認") With {.Tag = nf}
                    lvi.SubItems.Add(nf.FolderKey & " \ " & nf.FileName)
                    lvi.SubItems.Add(nf.DecisionNote)
                    lvi.SubItems.Add(nf.ContentSnippet)
                    lvi.BackColor = Color.FromArgb(255, 247, 237)
                    lvDecisions.Items.Add(lvi)
                Next
            Finally
                lvDecisions.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' 待機中・Decision・Foldersについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetPendingDecisionFolders() As List(Of FolderFindingRecord)
            Return _session.FolderFindings.
                Where(Function(f) f.Status = LegacyFindingStatus.NeedsDecision OrElse f.Status = LegacyFindingStatus.UnreadableOnly).
                OrderByDescending(Function(f) f.Status = LegacyFindingStatus.NeedsDecision).
                ThenBy(Function(f) f.FolderKey, StringComparer.OrdinalIgnoreCase).
                ToList()
        End Function

        ''' <summary>
        ''' Matches・キーワードに関する処理を実行する。
        ''' </summary>
        Private Shared Function MatchesKeyword(kw As String, ParamArray fields As String()) As Boolean
            If String.IsNullOrWhiteSpace(kw) Then Return True
            For Each f In fields
                If Not String.IsNullOrWhiteSpace(f) AndAlso f.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    Return True
                End If
            Next
            Return False
        End Function

        ''' <summary>
        ''' 検出レコード・ステータス・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetFindingStatusLabel(st As LegacyFindingStatus) As String
            Select Case st
                Case LegacyFindingStatus.AutoReady : Return "反映候補"
                Case LegacyFindingStatus.NeedsDecision : Return "要判断"
                Case LegacyFindingStatus.UnreadableOnly : Return "画像読取不可"
                Case LegacyFindingStatus.Applied : Return "DB反映済"
                Case LegacyFindingStatus.Excluded : Return "除外済"
                Case Else : Return "未検出"
            End Select
        End Function

        ''' <summary>
        ''' Non・写真・ステータス・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetNonPhotoStatusLabel(st As NonPhotoFileStatus) As String
            Select Case st
                Case NonPhotoFileStatus.AccountExtracted : Return "ID抽出済"
                Case NonPhotoFileStatus.NeedsDecision : Return "要確認"
                Case NonPhotoFileStatus.Applied : Return "反映済"
                Case NonPhotoFileStatus.Excluded : Return "除外済"
                Case Else : Return "IDなし"
            End Select
        End Function

        ''' <summary>
        ''' Decision・Kind・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetDecisionKindLabel(k As DecisionPromptKind) As String
            Select Case k
                Case DecisionPromptKind.DbConflict : Return "既存DB競合"
                Case DecisionPromptKind.MultipleAccounts : Return "複数アカウント"
                Case DecisionPromptKind.OnlineNameFailed : Return "名前取得失敗"
                Case DecisionPromptKind.UnreadableImage : Return "画像読取不可"
                Case DecisionPromptKind.UnknownNonPhoto : Return "非写真ファイル不明"
                Case Else : Return "要確認"
            End Select
        End Function

        ' ====================================================================
        ' インスペクタ更新
        ' ====================================================================
        ''' <summary>
        ''' フォルダ・Inspectorについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Sub ShowFolderInInspector(f As FolderFindingRecord)
            If f Is Nothing Then Return
            _selectedFolderKey = f.FolderKey
            _selectedNonPhotoRec = Nothing
            _selectedImageRec = _session.CandidateImages.FirstOrDefault(Function(c) String.Equals(c.FolderKey, f.FolderKey, StringComparison.OrdinalIgnoreCase) AndAlso Not c.IsExcluded)
            _selectedFilePath = If(_selectedImageRec IsNot Nothing, _selectedImageRec.FullPath, LegacyDbApplyService.ResolvePrimaryPhotoInfoTargetDir(f))
            _previewRotateDeg = 0

            lblInspectorHeader.Text = "フォルダ詳細: " & f.FolderKey
            RenderInspectorPreview()

            Dim lines As New List(Of String)()
            lines.Add("論理キー: " & f.FolderKey & " / 撮影日: " & f.ShootDate)
            lines.Add("既存DB: " & If(f.ExistingDbAccounts.Count > 0, String.Join(", ", f.ExistingDbAccounts) & " / " & String.Join(", ", f.ExistingDbNames), "(未登録)"))
            lines.Add("対応フォルダ:")
            For Each d In f.AllMatchedFolders
                lines.Add("  - " & d)
            Next
            Dim selCnt As Integer = f.Candidates.Where(Function(c) c.Selected).Count()
            lines.Add(If(selCnt > 1, String.Format("--- 検出候補（複数人: {0}名として登録） ---", selCnt), "--- 検出候補 ---"))
            For i As Integer = 0 To f.Candidates.Count - 1
                Dim c As DetectedAccountCandidate = f.Candidates(i)
                lines.Add(String.Format("  {0}人目 [{1}] {2} | 名前={3} | 出典={4} | 状態={5}",
                                        i + 1, If(c.Selected, "✓", " "), c.Handle, c.EffectiveDisplayName(), c.SourceKind, c.OnlineStatusNote))
                If Not String.IsNullOrWhiteSpace(c.RawSnippet) Then
                    lines.Add("      抜粋: " & c.RawSnippet)
                End If
            Next
            If Not String.IsNullOrWhiteSpace(f.DecisionReason) Then
                lines.Add("--- 備考 / 要判断 ---")
                lines.Add(f.DecisionReason)
            End If
            txtInspectorDetail.Text = String.Join(Environment.NewLine, lines)

            Dim firstCand As DetectedAccountCandidate = f.Candidates.FirstOrDefault()
            txtEditHandle.Text = If(firstCand IsNot Nothing, firstCand.Handle, "")
            txtEditName.Text = If(firstCand IsNot Nothing, firstCand.EffectiveDisplayName(), "")
        End Sub

        ''' <summary>
        ''' Non・写真・Inspectorについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Sub ShowNonPhotoInInspector(nf As NonPhotoFileRecord)
            If nf Is Nothing Then Return
            _selectedFolderKey = nf.FolderKey
            _selectedFilePath = nf.FullPath
            _selectedNonPhotoRec = nf
            _selectedImageRec = Nothing
            _previewRotateDeg = 0

            lblInspectorHeader.Text = "非写真ファイル: " & nf.FileName
            DisposeInspectorImage()

            Dim lines As New List(Of String)()
            lines.Add("フルパス: " & nf.FullPath)
            lines.Add("ルート: " & nf.RootLabel & " / 論理フォルダ: " & nf.FolderKey)
            lines.Add(String.Format("サイズ: {0:N0} bytes / 更新: {1}", nf.FileSizeBytes, nf.LastWriteTimeIso))
            lines.Add("抽出アカウント: " & If(nf.ExtractedHandles.Count > 0, String.Join(", ", nf.ExtractedHandles), "(未抽出)"))
            If Not String.IsNullOrWhiteSpace(nf.DecisionNote) Then lines.Add("判定メモ: " & nf.DecisionNote)
            lines.Add("--- ファイル内容 ---")
            If nf.IsTextReadable AndAlso File.Exists(nf.FullPath) Then
                Dim raw As String = XAccountTextExtractor.ReadTextWithAutoEncoding(nf.FullPath, maxBytes:=16384)
                lines.Add(If(String.IsNullOrWhiteSpace(raw), "(空ファイル)", raw))
            Else
                lines.Add(If(String.IsNullOrWhiteSpace(nf.ContentSnippet), "(非テキスト形式。「ファイルを開く」で確認してください)", nf.ContentSnippet))
            End If
            txtInspectorDetail.Text = String.Join(Environment.NewLine, lines)

            txtEditHandle.Text = If(nf.ExtractedHandles.Count > 0, nf.ExtractedHandles(0), "")
            txtEditName.Text = If(nf.EstimatedName, "")
        End Sub

        ''' <summary>
        ''' 画像・Inspectorについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Sub ShowImageInInspector(ci As CandidateImageRecord)
            If ci Is Nothing Then Return
            _selectedFolderKey = ci.FolderKey
            _selectedFilePath = ci.FullPath
            _selectedImageRec = ci
            _selectedNonPhotoRec = Nothing
            _previewRotateDeg = 0

            lblInspectorHeader.Text = String.Format("候補画像: {0} ({1} / スコア={2})", ci.FileName, LegacyRootScannerService.GetPhotoKindLabel(ci.Kind), ci.HeuristicScore)
            RenderInspectorPreview()

            Dim lines As New List(Of String)()
            lines.Add("フルパス: " & ci.FullPath)
            lines.Add("論理フォルダ: " & ci.FolderKey & " / ルート: " & ci.RootLabel)
            lines.Add("分類詳細: " & ci.ScoreBreakdown)
            lines.Add("試行済プリセット: " & String.Join(", ", ci.TriedPresets))
            lines.Add("抽出アカウント: " & If(ci.ExtractedHandles.Count > 0, String.Join(", ", ci.ExtractedHandles), "(読取不可)"))
            If Not String.IsNullOrWhiteSpace(ci.QrText) Then lines.Add("[QR結果] " & ci.QrText)
            If Not String.IsNullOrWhiteSpace(ci.Note) Then lines.Add("備考: " & ci.Note)
            lines.Add("--- OCR生テキスト ---")
            lines.Add(If(String.IsNullOrWhiteSpace(ci.RawOcrText), "(OCRテキストなし — 回転・反転プリセットを変えて再OCRするか、上プレビューを目視して手動入力してください)", ci.RawOcrText))
            txtInspectorDetail.Text = String.Join(Environment.NewLine, lines)

            txtEditHandle.Text = If(Not String.IsNullOrWhiteSpace(ci.ManualHandle), ci.ManualHandle, If(ci.ExtractedHandles.Count > 0, ci.ExtractedHandles(0), ""))
            txtEditName.Text = If(Not String.IsNullOrWhiteSpace(ci.ManualName), ci.ManualName, If(ci.EstimatedName, ""))
        End Sub

        ''' <summary>
        ''' Inspector・プレビューについて画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderInspectorPreview()
            DisposeInspectorImage()
            If _selectedImageRec Is Nothing OrElse Not File.Exists(_selectedImageRec.FullPath) Then Return
            Dim bmp As Bitmap = OfflineImageAnalyzerService.CreatePreviewBitmap(_selectedImageRec.FullPath, _cfg, _previewRotateDeg, chkInvertPreview.Checked, 820)
            If bmp IsNot Nothing Then
                picInspector.Image = bmp
            End If
        End Sub

        ''' <summary>
        ''' Inspector・画像について使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeInspectorImage()
            If picInspector.Image IsNot Nothing Then
                Dim old As Image = picInspector.Image
                picInspector.Image = Nothing
                old.Dispose()
            End If
        End Sub

        ' ====================================================================
        ' イベントハンドラ
        ' ====================================================================
        ''' <summary>
        ''' Start・Scan（btnStartScan）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Async Sub btnStartScan_Click(sender As Object, e As EventArgs) Handles btnStartScan.Click
            If _isBusy Then Return
            PullOptionsFromUi()
            SetBusyState(True)
            _cts = New CancellationTokenSource()
            Dim ct As CancellationToken = _cts.Token
            Dim prog As New Progress(Of ScanProgressInfo)(AddressOf UpdateProgressUi)

            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Await Task.Run(Async Function()
                                   Await LegacyRootScannerService.RunScanAsync(_cfg, _session, prog, AddressOf AppendLog, ct)
                                   If _session.Options.AutoFetchOnlineNamesAfterScan Then
                                       Await OnlineXNameResolverService.ResolveAllSessionHandlesAsync(_cfg, _session, forceRefresh:=False, prog, AddressOf AppendLog, ct)
                                   End If
                               End Function, ct)
                RefreshAllViews()
                pbScan.Style = ProgressBarStyle.Blocks
                pbScan.Value = pbScan.Maximum
                lblProgress.Text = "スキャン完了"
            Catch ex As OperationCanceledException
                AppendLog("ユーザー操作によりスキャンを中断しました（途中経過を保存済み）。")
                LegacySessionService.Save(_cfg, _session)
                RefreshAllViews()
                lblProgress.Text = "中断しました"
            Catch ex As Exception
                AppLogger.WriteError("MainScannerForm", ex, "btnStartScan_Click")
                AppendLog("[エラー] " & ex.Message)
                MessageBox.Show(Me, "スキャン中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
                SetBusyState(False)
            End Try
        End Sub

        ''' <summary>
        ''' Cancel・作品名（btnCancelWork）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCancelWork_Click(sender As Object, e As EventArgs) Handles btnCancelWork.Click
            If _cts IsNot Nothing AndAlso Not _cts.IsCancellationRequested Then
                _cts.Cancel()
                AppendLog("中断リクエストを送信しました...")
            End If
        End Sub

        ''' <summary>
        ''' Fetch・全体・オンライン照合・名称群（btnFetchAllOnlineNames）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnFetchAllOnlineNames_Click(sender As Object, e As EventArgs) Handles btnFetchAllOnlineNames.Click
            If _isBusy Then Return
            SetBusyState(True)
            _cts = New CancellationTokenSource()
            Dim ct As CancellationToken = _cts.Token
            Dim prog As New Progress(Of ScanProgressInfo)(AddressOf UpdateProgressUi)
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim cnt As Integer = Await Task.Run(Function() OnlineXNameResolverService.ResolveAllSessionHandlesAsync(_cfg, _session, forceRefresh:=False, prog, AddressOf AppendLog, ct), ct)
                RefreshAllViews()
                lblProgress.Text = String.Format("オンライン名前取得完了 ({0}件成功)", cnt)
            Catch ex As OperationCanceledException
                AppendLog("オンライン名前取得を中断しました。")
                LegacySessionService.Save(_cfg, _session)
                RefreshAllViews()
            Catch ex As Exception
                AppendLog("[エラー] " & ex.Message)
            Finally
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
                SetBusyState(False)
            End Try
        End Sub

        ''' <summary>
        ''' Open・Decision・ウィザード（btnOpenDecisionWizard）のクリック時イベントを処理する（DecisionPromptDialog を開く）。
        ''' </summary>
        Private Sub btnOpenDecisionWizard_Click(sender As Object, e As EventArgs) Handles btnOpenDecisionWizard.Click
            Dim queue As List(Of FolderFindingRecord) = GetPendingDecisionFolders()
            If queue.Count = 0 Then
                MessageBox.Show(Me, "現在、判断待ちのフォルダはありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Using dlg As New DecisionPromptDialog(_cfg, _session, queue)
                dlg.ShowDialog(Me)
                If dlg.ResolvedCount > 0 Then
                    AppendLog(String.Format("要判断ウィザードで {0}件 の処理方針を確定しました。", dlg.ResolvedCount))
                    RefreshAllViews()
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Open・Apply・ダイアログ（btnOpenApplyDialog）のクリック時イベントを処理する（ApplyPreviewDialog を開く）。
        ''' </summary>
        Private Sub btnOpenApplyDialog_Click(sender As Object, e As EventArgs) Handles btnOpenApplyDialog.Click
            Dim preview As List(Of ApplyPreviewItem) = LegacyDbApplyService.BuildApplyPreview(_session)
            If preview.Count = 0 Then
                MessageBox.Show(Me, "反映候補となる確定済みフォルダがありません。先にスキャンまたは要判断アイテムの確定を行ってください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Using dlg As New ApplyPreviewDialog(_cfg, _session, preview)
                dlg.ShowDialog(Me)
                If dlg.AppliedCount > 0 Then
                    AppendLog(String.Format("DB・写真情報.txt へ {0}件 を反映しました。", dlg.AppliedCount))
                    RefreshAllViews()
                End If
            End Using
        End Sub

        ''' <summary>
        ''' 書き出し・CSV（btnExportCsv）のクリック時イベントを処理する（SaveFileDialog を開く）。
        ''' </summary>
        Private Sub btnExportCsv_Click(sender As Object, e As EventArgs) Handles btnExportCsv.Click
            Using sfd As New SaveFileDialog() With {
                .Filter = "CSVファイル (*.csv)|*.csv",
                .FileName = String.Format("legacy_account_findings_{0:yyyyMMdd_HHmm}.csv", DateTime.Now),
                .Title = "抽出リストをCSV出力"
            }
                If sfd.ShowDialog(Me) <> DialogResult.OK Then Return
                Dim cnt As Integer = LegacySessionService.ExportCsvReport(_session, sfd.FileName)
                AppendLog(String.Format("CSVリスト出力完了: {0} ({1}行)", sfd.FileName, cnt))
                MessageBox.Show(Me, String.Format("{0}件の抽出リストをCSV出力しました。", cnt), "出力完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End Using
        End Sub

        ''' <summary>
        ''' Save・セッション（btnSaveSession）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSaveSession_Click(sender As Object, e As EventArgs) Handles btnSaveSession.Click
            PullOptionsFromUi()
            LegacySessionService.Save(_cfg, _session)
            AppendLog("作業セッションを保存しました: " & LegacySessionService.GetSessionPath(_cfg))
        End Sub

        ''' <summary>
        ''' Run・単体・Re・Ocr（btnRunSingleReOcr）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnRunSingleReOcr_Click(sender As Object, e As EventArgs) Handles btnRunSingleReOcr.Click
            If _isBusy OrElse _selectedImageRec Is Nothing Then Return
            If Not File.Exists(_selectedImageRec.FullPath) Then
                MessageBox.Show(Me, "対象画像ファイルが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim preset As OcrPresetKind = CType(Math.Max(0, cboSingleOcrPreset.SelectedIndex), OcrPresetKind)
            SetBusyState(True)
            Try
                Dim targetRec As CandidateImageRecord = _selectedImageRec
                AppendLog(String.Format("個別再OCR開始: {0} (プリセット={1})", targetRec.FileName, cboSingleOcrPreset.Text))
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim ocrRes As ImageAnalysisResult = Await Task.Run(Function() OfflineImageAnalyzerService.AnalyzeImageAsync(targetRec.FullPath, _cfg, preset, CancellationToken.None))

                For Each tp In ocrRes.TriedPresets
                    If Not targetRec.TriedPresets.Contains(tp) Then targetRec.TriedPresets.Add(tp)
                Next
                If Not String.IsNullOrWhiteSpace(ocrRes.QrText) Then targetRec.QrText = ocrRes.QrText
                If Not String.IsNullOrWhiteSpace(ocrRes.RawOcrText) Then targetRec.RawOcrText = ocrRes.RawOcrText
                If Not String.IsNullOrWhiteSpace(ocrRes.EstimatedName) Then targetRec.EstimatedName = ocrRes.EstimatedName

                Dim validHandles As List(Of String) = ocrRes.ExtractedHandles.Where(Function(h) Not LegacySessionService.IsHandleIgnored(_session, h)).ToList()
                If validHandles.Count > 0 Then
                    targetRec.ExtractedHandles = validHandles
                    targetRec.IsReadableSuccess = True
                    targetRec.Note = "再OCRで読取成功"

                    Dim finding As FolderFindingRecord = LegacySessionService.FindOrCreateFolderFinding(_session, targetRec.FolderKey)
                    For Each h In validHandles
                        Dim entry As OnlineProfileCacheEntry = Await OnlineXNameResolverService.ResolveSingleHandleOnlineAsync(h, _session, forceRefresh:=False, CancellationToken.None)
                        LegacySessionService.UpsertCandidateOnFolder(finding, New DetectedAccountCandidate() With {
                            .Handle = h,
                            .DisplayName = If(Not String.IsNullOrWhiteSpace(entry.DisplayName), entry.DisplayName, targetRec.EstimatedName),
                            .OnlineLookupState = entry.State,
                            .OnlineStatusNote = entry.DetailMessage,
                            .SourceKind = "再OCR(" & LegacyRootScannerService.GetPhotoKindLabel(targetRec.Kind) & ")",
                            .SourcePath = targetRec.FullPath,
                            .Confidence = 88,
                            .Selected = True,
                            .RawSnippet = XAccountTextExtractor.TruncateSnippet(targetRec.RawOcrText, 160)
                        })
                    Next
                    AppendLog(String.Format("再OCR成功: {0} -> {1}", targetRec.FileName, String.Join(", ", validHandles)))
                Else
                    AppendLog(String.Format("再OCRで @ID を抽出できませんでした: {0}（生テキストを確認し目視入力できます）", targetRec.FileName))
                End If

                LegacySessionService.Save(_cfg, _session)
                RefreshAllViews()
                ShowImageInInspector(targetRec)
            Finally
                SetBusyState(False)
            End Try
        End Sub

        ''' <summary>
        ''' バッチ処理・Re・Ocr・Unreadable（btnBatchReOcrUnreadable）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnBatchReOcrUnreadable_Click(sender As Object, e As EventArgs) Handles btnBatchReOcrUnreadable.Click
            If _isBusy Then Return
            Dim targets As List(Of CandidateImageRecord) = _session.CandidateImages.
                Where(Function(c) Not c.IsExcluded AndAlso Not c.IsReadableSuccess AndAlso String.IsNullOrWhiteSpace(c.ManualHandle) AndAlso File.Exists(c.FullPath)).
                ToList()
            If targets.Count = 0 Then
                MessageBox.Show(Me, "再OCR対象となる読取不可画像がありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim preset As OcrPresetKind = CType(Math.Max(0, cboBatchReOcrPreset.SelectedIndex), OcrPresetKind)
            SetBusyState(True)
            _cts = New CancellationTokenSource()
            Dim ct As CancellationToken = _cts.Token
            Dim prog As New Progress(Of ScanProgressInfo)(AddressOf UpdateProgressUi)
            Dim recovered As Integer = 0

            Try
                AppendLog(String.Format("読取不可画像の一括再OCR開始: {0}枚 (プリセット={1})", targets.Count, cboBatchReOcrPreset.Text))
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Await Task.Run(Async Function()
                                   Dim i As Integer = 0
                                   For Each rec In targets
                                       ct.ThrowIfCancellationRequested()
                                       i += 1
                                       DirectCast(prog, IProgress(Of ScanProgressInfo)).Report(New ScanProgressInfo() With {
                                           .PhaseLabel = String.Format("再OCR中 ({0}/{1})", i, targets.Count),
                                           .CurrentPath = rec.FullPath,
                                           .ProcessedCount = i,
                                           .TotalCount = targets.Count
                                       })
                                       Dim ocrRes As ImageAnalysisResult = Await OfflineImageAnalyzerService.AnalyzeImageAsync(rec.FullPath, _cfg, preset, ct)
                                       For Each tp In ocrRes.TriedPresets
                                           If Not rec.TriedPresets.Contains(tp) Then rec.TriedPresets.Add(tp)
                                       Next
                                       If Not String.IsNullOrWhiteSpace(ocrRes.QrText) Then rec.QrText = ocrRes.QrText
                                       If Not String.IsNullOrWhiteSpace(ocrRes.RawOcrText) Then rec.RawOcrText = ocrRes.RawOcrText
                                       If Not String.IsNullOrWhiteSpace(ocrRes.EstimatedName) Then rec.EstimatedName = ocrRes.EstimatedName

                                       Dim validHandles As List(Of String) = ocrRes.ExtractedHandles.Where(Function(h) Not LegacySessionService.IsHandleIgnored(_session, h)).ToList()
                                       If validHandles.Count > 0 Then
                                           rec.ExtractedHandles = validHandles
                                           rec.IsReadableSuccess = True
                                           rec.Note = "一括再OCRで読取成功"
                                           recovered += 1
                                           Dim finding As FolderFindingRecord = LegacySessionService.FindOrCreateFolderFinding(_session, rec.FolderKey)
                                           For Each h In validHandles
                                               LegacySessionService.UpsertCandidateOnFolder(finding, New DetectedAccountCandidate() With {
                                                   .Handle = h,
                                                   .DisplayName = rec.EstimatedName,
                                                   .SourceKind = "一括再OCR(" & LegacyRootScannerService.GetPhotoKindLabel(rec.Kind) & ")",
                                                   .SourcePath = rec.FullPath,
                                                   .Confidence = 86,
                                                   .Selected = True,
                                                   .RawSnippet = XAccountTextExtractor.TruncateSnippet(rec.RawOcrText, 160)
                                               })
                                           Next
                                       End If
                                   Next

                                   If recovered > 0 AndAlso _session.Options.AutoFetchOnlineNamesAfterScan Then
                                       Await OnlineXNameResolverService.ResolveAllSessionHandlesAsync(_cfg, _session, forceRefresh:=False, prog, AddressOf AppendLog, ct)
                                   End If
                               End Function, ct)

                LegacySessionService.Save(_cfg, _session)
                RefreshAllViews()
                AppendLog(String.Format("一括再OCR完了: {0} / {1}枚 から新たにXアカウントを救出しました。", recovered, targets.Count))
            Catch ex As OperationCanceledException
                AppendLog("一括再OCRを中断しました。")
                LegacySessionService.Save(_cfg, _session)
                RefreshAllViews()
            Finally
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
                SetBusyState(False)
            End Try
        End Sub

        ''' <summary>
        ''' 単体・オンライン照合・名称（btnSingleOnlineName）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnSingleOnlineName_Click(sender As Object, e As EventArgs) Handles btnSingleOnlineName.Click
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(txtEditHandle.Text)
            If String.IsNullOrWhiteSpace(norm) Then
                MessageBox.Show(Me, "有効なXアカウント (@英数字と_) を入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            btnSingleOnlineName.Enabled = False
            Try
                Dim entry As OnlineProfileCacheEntry = Await OnlineXNameResolverService.ResolveSingleHandleOnlineAsync(norm, _session, forceRefresh:=True, CancellationToken.None)
                If Not String.IsNullOrWhiteSpace(entry.DisplayName) Then
                    txtEditName.Text = entry.DisplayName
                    AppendLog(String.Format("オンライン名前取得成功: {0} -> {1}", norm, entry.DisplayName))
                Else
                    AppendLog(String.Format("オンライン名前取得失敗: {0} ({1})", norm, entry.DetailMessage))
                    MessageBox.Show(Me, entry.DetailMessage, "取得結果", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Finally
                btnSingleOnlineName.Enabled = True
            End Try
        End Sub

        ''' <summary>
        ''' Assign・フォルダ（btnAssignToFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnAssignToFolder_Click(sender As Object, e As EventArgs) Handles btnAssignToFolder.Click
            If String.IsNullOrWhiteSpace(_selectedFolderKey) Then
                MessageBox.Show(Me, "先に左の一覧から対象フォルダ・ファイル・画像を選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(txtEditHandle.Text)
            If String.IsNullOrWhiteSpace(norm) Then
                MessageBox.Show(Me, "有効なXアカウント (@...) を入力してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim finding As FolderFindingRecord = LegacySessionService.FindOrCreateFolderFinding(_session, _selectedFolderKey)
            Dim nm As String = txtEditName.Text.Trim()
            LegacySessionService.UpsertCandidateOnFolder(finding, New DetectedAccountCandidate() With {
                .Handle = norm,
                .DisplayName = nm,
                .OnlineLookupState = If(Not String.IsNullOrWhiteSpace(nm), OnlineNameLookupState.FetchedOnline, OnlineNameLookupState.NotFetched),
                .OnlineStatusNote = "目視・手動確定",
                .SourceKind = "目視手動入力",
                .SourcePath = _selectedFilePath,
                .Confidence = 100,
                .Selected = True
            })

            If _selectedImageRec IsNot Nothing Then
                _selectedImageRec.ManualHandle = norm
                _selectedImageRec.ManualName = nm
                _selectedImageRec.IsReadableSuccess = True
                _selectedImageRec.Note = "目視入力で確定"
            End If
            If _selectedNonPhotoRec IsNot Nothing Then
                If Not _selectedNonPhotoRec.ExtractedHandles.Contains(norm, StringComparer.OrdinalIgnoreCase) Then
                    _selectedNonPhotoRec.ExtractedHandles.Add(norm)
                End If
                _selectedNonPhotoRec.Status = NonPhotoFileStatus.AccountExtracted
                _selectedNonPhotoRec.DecisionNote = "目視入力で確定"
            End If

            Dim activeCnt As Integer = finding.Candidates.Where(Function(c) c.Selected).Count()
            finding.DecisionResolutionNote = If(activeCnt > 1, String.Format("インスペクタから目視確定（複数人 {0}名）", activeCnt), "インスペクタから目視確定")
            finding.Status = LegacyFindingStatus.AutoReady
            finding.DecisionKind = DecisionPromptKind.None
            finding.DecisionReason = If(activeCnt > 1, String.Format("手動確定済（複数人 {0}名・DB反映待ち）", activeCnt), "手動確定済（DB反映待ち）")

            LegacySessionService.Save(_cfg, _session)
            AppendLog(String.Format("手動確定: {0} -> {1} ({2})", _selectedFolderKey, norm, nm))
            RefreshAllViews()
        End Sub

        ''' <summary>
        ''' Exclude・選択中項目（btnExcludeSelected）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnExcludeSelected_Click(sender As Object, e As EventArgs) Handles btnExcludeSelected.Click
            If _selectedImageRec IsNot Nothing Then
                _selectedImageRec.IsExcluded = True
                _selectedImageRec.Note = "誤検知として除外(次回スキップ)"
                LegacySessionService.AddIgnoredImage(_session, _selectedImageRec.FullPath)
                AppendLog("誤検知画像として除外学習しました: " & _selectedImageRec.FileName)
            ElseIf _selectedNonPhotoRec IsNot Nothing Then
                _selectedNonPhotoRec.IsExcluded = True
                _selectedNonPhotoRec.Status = NonPhotoFileStatus.Excluded
                LegacySessionService.AddIgnoredNonPhoto(_session, _selectedNonPhotoRec.FullPath)
                AppendLog("非写真ファイルを除外学習しました: " & _selectedNonPhotoRec.FileName)
            ElseIf Not String.IsNullOrWhiteSpace(_selectedFolderKey) Then
                Dim f As FolderFindingRecord = _session.FolderFindings.FirstOrDefault(Function(x) String.Equals(x.FolderKey, _selectedFolderKey, StringComparison.OrdinalIgnoreCase))
                If f IsNot Nothing Then
                    f.Status = LegacyFindingStatus.Excluded
                    f.DecisionKind = DecisionPromptKind.None
                    f.DecisionReason = "手動除外"
                    AppendLog("フォルダを対象外に設定しました: " & f.FolderKey)
                End If
            End If
            LegacySessionService.Save(_cfg, _session)
            RefreshAllViews()
        End Sub

        ''' <summary>
        ''' Ignore・ハンドル（btnIgnoreHandle）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnIgnoreHandle_Click(sender As Object, e As EventArgs) Handles btnIgnoreHandle.Click
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(txtEditHandle.Text)
            If String.IsNullOrWhiteSpace(norm) Then Return
            LegacySessionService.AddIgnoredHandle(_session, norm)
            For Each f In _session.FolderFindings
                f.Candidates.RemoveAll(Function(c) String.Equals(c.Handle, norm, StringComparison.OrdinalIgnoreCase))
            Next
            LegacySessionService.Save(_cfg, _session)
            AppendLog("ノイズIDとして除外学習し、全候補から削除しました: " & norm)
            RefreshAllViews()
        End Sub

        ''' <summary>
        ''' Open・X（旧Twitter）・プロファイル（btnOpenXProfile）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動・写真情報.txt を操作）。
        ''' </summary>
        Private Sub btnOpenXProfile_Click(sender As Object, e As EventArgs) Handles btnOpenXProfile.Click
            Dim url As String = PhotoInfoService.BuildXUrl(txtEditHandle.Text)
            If String.IsNullOrWhiteSpace(url) Then Return
            Try
                Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Rot・左（btnRotLeft）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRotLeft_Click(sender As Object, e As EventArgs) Handles btnRotLeft.Click
            _previewRotateDeg = (_previewRotateDeg + 270) Mod 360
            RenderInspectorPreview()
        End Sub

        ''' <summary>
        ''' Rot・右（btnRotRight）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRotRight_Click(sender As Object, e As EventArgs) Handles btnRotRight.Click
            _previewRotateDeg = (_previewRotateDeg + 90) Mod 360
            RenderInspectorPreview()
        End Sub

        ''' <summary>
        ''' Invert・プレビュー（chkInvertPreview）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkInvertPreview_CheckedChanged(sender As Object, e As EventArgs) Handles chkInvertPreview.CheckedChanged
            RenderInspectorPreview()
        End Sub

        ''' <summary>
        ''' Open・Sel・ファイル（btnOpenSelFile）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenSelFile_Click(sender As Object, e As EventArgs) Handles btnOpenSelFile.Click
            If String.IsNullOrWhiteSpace(_selectedFilePath) OrElse Not File.Exists(_selectedFilePath) Then Return
            Try
                Process.Start(New ProcessStartInfo(_selectedFilePath) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ファイルを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Open・Sel・フォルダ（btnOpenSelFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenSelFolder_Click(sender As Object, e As EventArgs) Handles btnOpenSelFolder.Click
            Dim dirPath As String = ""
            If Not String.IsNullOrWhiteSpace(_selectedFilePath) Then
                dirPath = If(Directory.Exists(_selectedFilePath), _selectedFilePath, Path.GetDirectoryName(_selectedFilePath))
            End If
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dirPath & """") With {.UseShellExecute = True})
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Folders（lvFolders）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvFolders_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvFolders.SelectedIndexChanged
            If lvFolders.SelectedItems.Count = 0 Then Return
            ShowFolderInInspector(TryCast(lvFolders.SelectedItems(0).Tag, FolderFindingRecord))
        End Sub

        ''' <summary>
        ''' Folders（lvFolders）のダブルクリック時イベントを処理する（DecisionPromptDialog を開く）。
        ''' </summary>
        Private Sub lvFolders_DoubleClick(sender As Object, e As EventArgs) Handles lvFolders.DoubleClick
            If lvFolders.SelectedItems.Count = 0 Then Return
            Dim f As FolderFindingRecord = TryCast(lvFolders.SelectedItems(0).Tag, FolderFindingRecord)
            If f Is Nothing Then Return
            Using dlg As New DecisionPromptDialog(_cfg, _session, New List(Of FolderFindingRecord) From {f})
                dlg.ShowDialog(Me)
                RefreshAllViews()
            End Using
        End Sub

        ''' <summary>
        ''' Non・Photos（lvNonPhotos）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvNonPhotos_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvNonPhotos.SelectedIndexChanged
            If lvNonPhotos.SelectedItems.Count = 0 Then Return
            ShowNonPhotoInInspector(TryCast(lvNonPhotos.SelectedItems(0).Tag, NonPhotoFileRecord))
        End Sub

        ''' <summary>
        ''' Non・Photos（lvNonPhotos）のダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub lvNonPhotos_DoubleClick(sender As Object, e As EventArgs) Handles lvNonPhotos.DoubleClick
            btnOpenSelFile.PerformClick()
        End Sub

        ''' <summary>
        ''' 画像群（lvImages）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvImages_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvImages.SelectedIndexChanged
            If lvImages.SelectedItems.Count = 0 Then Return
            ShowImageInInspector(TryCast(lvImages.SelectedItems(0).Tag, CandidateImageRecord))
        End Sub

        ''' <summary>
        ''' Decisions（lvDecisions）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvDecisions_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvDecisions.SelectedIndexChanged
            If lvDecisions.SelectedItems.Count = 0 Then Return
            Dim tagObj As Object = lvDecisions.SelectedItems(0).Tag
            Dim f As FolderFindingRecord = TryCast(tagObj, FolderFindingRecord)
            If f IsNot Nothing Then
                ShowFolderInInspector(f)
                Return
            End If
            Dim nf As NonPhotoFileRecord = TryCast(tagObj, NonPhotoFileRecord)
            If nf IsNot Nothing Then
                ShowNonPhotoInInspector(nf)
            End If
        End Sub

        ''' <summary>
        ''' Decisions（lvDecisions）のダブルクリック時イベントを処理する（DecisionPromptDialog を開く）。
        ''' </summary>
        Private Sub lvDecisions_DoubleClick(sender As Object, e As EventArgs) Handles lvDecisions.DoubleClick
            If lvDecisions.SelectedItems.Count = 0 Then Return
            Dim tagObj As Object = lvDecisions.SelectedItems(0).Tag
            Dim f As FolderFindingRecord = TryCast(tagObj, FolderFindingRecord)
            If f IsNot Nothing Then
                Using dlg As New DecisionPromptDialog(_cfg, _session, New List(Of FolderFindingRecord) From {f})
                    dlg.ShowDialog(Me)
                    RefreshAllViews()
                End Using
                Return
            End If
            Dim nf As NonPhotoFileRecord = TryCast(tagObj, NonPhotoFileRecord)
            If nf IsNot Nothing Then
                Dim folderRec As FolderFindingRecord = LegacySessionService.FindOrCreateFolderFinding(_session, nf.FolderKey)
                Using dlg As New DecisionPromptDialog(_cfg, _session, New List(Of FolderFindingRecord) From {folderRec})
                    dlg.ShowDialog(Me)
                    RefreshAllViews()
                End Using
            End If
        End Sub

        ''' <summary>
        ''' Only・Unreadable・画像群（chkOnlyUnreadableImages）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkOnlyUnreadableImages_CheckedChanged(sender As Object, e As EventArgs) Handles chkOnlyUnreadableImages.CheckedChanged
            BindImagesList(txtSearch.Text.Trim())
        End Sub

        ''' <summary>
        ''' 検索（txtSearch）の入力テキスト変更時イベントを処理する。
        ''' </summary>
        Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
            Dim kw As String = txtSearch.Text.Trim()
            BindFoldersList(kw)
            BindNonPhotosList(kw)
            BindImagesList(kw)
            BindDecisionsList(kw)
        End Sub

        ''' <summary>
        ''' Clear・検索（btnClearSearch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearSearch_Click(sender As Object, e As EventArgs) Handles btnClearSearch.Click
            txtSearch.Clear()
        End Sub

        ''' <summary>
        ''' MainScannerForm 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub MainScannerForm_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            If _cts IsNot Nothing Then
                Try
                    _cts.Cancel()
                Catch
                End Try
            End If
            PullOptionsFromUi()
            Try
                LegacySessionService.Save(_cfg, _session)
            Catch
            End Try
            DisposeInspectorImage()
        End Sub

    End Class

End Namespace
