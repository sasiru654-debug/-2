Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Models
Imports PhotoTools.LegacyScanner.Services

Namespace Forms

    Public Class DecisionPromptDialog

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _session As LegacyScanSession
        Private ReadOnly _queue As List(Of FolderFindingRecord)
        Private _currentIndex As Integer = 0
        Private _currentSourcePath As String = ""
        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property ResolvedCount As Integer = 0

        Public Sub New(cfg As AppConfig, session As LegacyScanSession, queue As List(Of FolderFindingRecord))
            _cfg = cfg
            _session = session
            _queue = If(queue, New List(Of FolderFindingRecord)())
            InitializeComponent()
            LoadCurrentItem()
        End Sub

        Private Function CurrentFinding() As FolderFindingRecord
            If _currentIndex < 0 OrElse _currentIndex >= _queue.Count Then Return Nothing
            Return _queue(_currentIndex)
        End Function

        Private Sub LoadCurrentItem()
            DisposePreviewImage()
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then
                DialogResult = DialogResult.OK
                Close()
                Return
            End If

            lblStepBadge.Text = String.Format("要判断 {0} / {1}", _currentIndex + 1, _queue.Count)
            lblFolderKey.Text = f.FolderKey & If(Not String.IsNullOrWhiteSpace(f.ShootDate), "  (" & f.ShootDate & ")", "")
            lblReason.Text = If(Not String.IsNullOrWhiteSpace(f.DecisionReason), f.DecisionReason, "確認が必要なフォルダです。処理方法を選択してください。")

            Dim hasDb As Boolean = (f.ExistingDbAccounts.Count > 0 OrElse f.ExistingDbNames.Count > 0)
            If hasDb Then
                lblExistingDb.Text = String.Format("既存DB登録: 名前=[{0}] / X=[{1}]",
                                                   String.Join(", ", f.ExistingDbNames),
                                                   String.Join(", ", f.ExistingDbAccounts))
            Else
                lblExistingDb.Text = "既存DB登録: (未登録)"
            End If

            btnOverwriteApprove.Enabled = hasDb
            btnAliasApprove.Enabled = hasDb
            btnKeepExisting.Enabled = hasDb

            RefreshCandidateChecklist(f)

            ' 手がかりプレビュー（画像優先、なければ非写真ファイル内容）
            _currentSourcePath = ""
            Dim previewLines As New List(Of String)()

            Dim folderImages As List(Of CandidateImageRecord) = _session.CandidateImages.
                Where(Function(ci) String.Equals(ci.FolderKey, f.FolderKey, StringComparison.OrdinalIgnoreCase) AndAlso Not ci.IsExcluded).
                ToList()
            Dim folderNonPhotos As List(Of NonPhotoFileRecord) = _session.NonPhotoFiles.
                Where(Function(nf) String.Equals(nf.FolderKey, f.FolderKey, StringComparison.OrdinalIgnoreCase) AndAlso Not nf.IsExcluded).
                ToList()

            Dim firstImg As CandidateImageRecord = folderImages.FirstOrDefault(Function(ci) File.Exists(ci.FullPath))
            If firstImg IsNot Nothing Then
                _currentSourcePath = firstImg.FullPath
                Dim bmp As Bitmap = OfflineImageAnalyzerService.CreatePreviewBitmap(firstImg.FullPath, _cfg, 0, False, 760)
                If bmp IsNot Nothing Then
                    picPreview.Image = bmp
                    picPreview.Visible = True
                Else
                    picPreview.Visible = False
                End If
                previewLines.Add(String.Format("[画像手がかり] {0} ({1} / スコア={2})", firstImg.FileName, LegacyRootScannerService.GetPhotoKindLabel(firstImg.Kind), firstImg.HeuristicScore))
                If Not String.IsNullOrWhiteSpace(firstImg.QrText) Then previewLines.Add("[QR] " & firstImg.QrText)
                If Not String.IsNullOrWhiteSpace(firstImg.RawOcrText) Then previewLines.Add(firstImg.RawOcrText)
            Else
                picPreview.Visible = False
            End If

            For Each nf In folderNonPhotos
                If String.IsNullOrWhiteSpace(_currentSourcePath) Then _currentSourcePath = nf.FullPath
                previewLines.Add(String.Format("[非写真ファイル] {0} ({1})", nf.FileName, nf.RootLabel))
                If Not String.IsNullOrWhiteSpace(nf.ContentSnippet) Then
                    previewLines.Add("  抜粋: " & nf.ContentSnippet)
                End If
            Next

            For Each c In f.Candidates
                If String.IsNullOrWhiteSpace(_currentSourcePath) AndAlso Not String.IsNullOrWhiteSpace(c.SourcePath) Then
                    _currentSourcePath = c.SourcePath
                End If
                previewLines.Add(String.Format("[候補ソース] {0} | {1} ({2}) | 状態={3}", c.Handle, c.EffectiveDisplayName(), c.SourceKind, c.OnlineStatusNote))
            Next

            txtSnippet.Text = If(previewLines.Count > 0, String.Join(Environment.NewLine, previewLines), "(プレビュー情報なし)")

            Dim firstCand As DetectedAccountCandidate = f.Candidates.FirstOrDefault()
            txtManualHandle.Text = If(firstCand IsNot Nothing, firstCand.Handle, "")
            txtManualName.Text = If(firstCand IsNot Nothing, firstCand.EffectiveDisplayName(), "")
        End Sub

        Private Sub RefreshCandidateChecklist(f As FolderFindingRecord)
            clbCandidates.Items.Clear()
            For i As Integer = 0 To f.Candidates.Count - 1
                Dim c As DetectedAccountCandidate = f.Candidates(i)
                Dim label As String = String.Format("{0}人目: {1}  |  名前: {2}  |  出典: {3}  [{4}]",
                                                    i + 1,
                                                    c.Handle,
                                                    If(String.IsNullOrWhiteSpace(c.EffectiveDisplayName()), "(未取得)", c.EffectiveDisplayName()),
                                                    c.SourceKind,
                                                    c.OnlineStatusNote)
                clbCandidates.Items.Add(label, c.Selected)
            Next
            UpdateApproveButtonLabel()
        End Sub

        Private Sub UpdateApproveButtonLabel(Optional overrideCheckedCount As Integer = -1)
            Dim cnt As Integer = If(overrideCheckedCount >= 0, overrideCheckedCount, clbCandidates.CheckedItems.Count)
            If cnt > 1 Then
                btnMergeApprove.Text = String.Format("複数人 ({0}名) として確定", cnt)
            Else
                btnMergeApprove.Text = "選択アカウントで確定(追記)"
            End If
        End Sub

        Private Sub clbCandidates_SelectedIndexChanged(sender As Object, e As EventArgs) Handles clbCandidates.SelectedIndexChanged
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            Dim idx As Integer = clbCandidates.SelectedIndex
            If idx >= 0 AndAlso idx < f.Candidates.Count Then
                txtManualHandle.Text = f.Candidates(idx).Handle
                txtManualName.Text = f.Candidates(idx).EffectiveDisplayName()
            End If
        End Sub

        Private Sub clbCandidates_ItemCheck(sender As Object, e As ItemCheckEventArgs) Handles clbCandidates.ItemCheck
            Dim delta As Integer = 0
            If e.NewValue = CheckState.Checked AndAlso e.CurrentValue <> CheckState.Checked Then
                delta = 1
            ElseIf e.NewValue <> CheckState.Checked AndAlso e.CurrentValue = CheckState.Checked Then
                delta = -1
            End If
            UpdateApproveButtonLabel(Math.Max(0, clbCandidates.CheckedItems.Count + delta))
        End Sub

        Private Sub SyncChecklistBackToFinding(f As FolderFindingRecord)
            For i As Integer = 0 To Math.Min(clbCandidates.Items.Count, f.Candidates.Count) - 1
                f.Candidates(i).Selected = clbCandidates.GetItemChecked(i)
            Next
        End Sub

        Private Sub AdvanceNext()
            _currentIndex += 1
            If _currentIndex >= _queue.Count Then
                DialogResult = DialogResult.OK
                Close()
            Else
                LoadCurrentItem()
            End If
        End Sub

        Private Sub DisposePreviewImage()
            If picPreview.Image IsNot Nothing Then
                Dim oldImg As Image = picPreview.Image
                picPreview.Image = Nothing
                oldImg.Dispose()
            End If
        End Sub

        Private Async Sub btnFetchOnlineName_Click(sender As Object, e As EventArgs) Handles btnFetchOnlineName.Click
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(txtManualHandle.Text)
            If String.IsNullOrWhiteSpace(norm) Then
                MessageBox.Show(Me, "有効なXアカウント (@英数字とアンダースコア) を入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            btnFetchOnlineName.Enabled = False
            Try
                Dim entry As OnlineProfileCacheEntry = Await OnlineXNameResolverService.ResolveSingleHandleOnlineAsync(norm, _session, forceRefresh:=True, CancellationToken.None)
                If Not String.IsNullOrWhiteSpace(entry.DisplayName) Then
                    txtManualName.Text = entry.DisplayName
                Else
                    MessageBox.Show(Me, "オンラインから表示名を取得できませんでした: " & entry.DetailMessage, "取得結果", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Finally
                btnFetchOnlineName.Enabled = True
            End Try
        End Sub

        Private Sub btnAddManualCand_Click(sender As Object, e As EventArgs) Handles btnAddManualCand.Click
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            Dim norm As String = XAccountTextExtractor.NormalizeStrictHandle(txtManualHandle.Text)
            If String.IsNullOrWhiteSpace(norm) Then
                MessageBox.Show(Me, "有効なXアカウント (@...) を入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            SyncChecklistBackToFinding(f)
            Dim existing As DetectedAccountCandidate = f.Candidates.FirstOrDefault(Function(c) String.Equals(c.Handle, norm, StringComparison.OrdinalIgnoreCase))
            If existing Is Nothing Then
                f.Candidates.Add(New DetectedAccountCandidate() With {
                    .Handle = norm,
                    .DisplayName = txtManualName.Text.Trim(),
                    .OnlineLookupState = If(Not String.IsNullOrWhiteSpace(txtManualName.Text), OnlineNameLookupState.FetchedOnline, OnlineNameLookupState.NotFetched),
                    .OnlineStatusNote = "手動入力",
                    .SourceKind = "手動入力",
                    .Confidence = 100,
                    .Selected = True
                })
            Else
                existing.DisplayName = txtManualName.Text.Trim()
                existing.Selected = True
                existing.OnlineStatusNote = "手動確認済"
            End If
            RefreshCandidateChecklist(f)
        End Sub

        Private Sub btnMergeApprove_Click(sender As Object, e As EventArgs) Handles btnMergeApprove.Click
            Dim cnt As Integer = clbCandidates.CheckedItems.Count
            Dim note As String = If(cnt > 1,
                                    String.Format("手動判断: 複数人 ({0}名) として追記マージ", cnt),
                                    "手動判断: 選択アカウントで追記マージ")
            ApproveWithMode(ConflictResolutionMode.MergeAppend, note)
        End Sub

        Private Sub btnOverwriteApprove_Click(sender As Object, e As EventArgs) Handles btnOverwriteApprove.Click
            Dim cnt As Integer = clbCandidates.CheckedItems.Count
            Dim note As String = If(cnt > 1,
                                    String.Format("手動判断: 複数人 ({0}名) で既存を上書き", cnt),
                                    "手動判断: 選択アカウントで既存を上書き")
            ApproveWithMode(ConflictResolutionMode.OverwriteExisting, note)
        End Sub

        Private Sub btnAliasApprove_Click(sender As Object, e As EventArgs) Handles btnAliasApprove.Click
            ApproveWithMode(ConflictResolutionMode.AddAsAlias, "手動判断: 既存モデルの旧ID(エイリアス)へ紐付け")
        End Sub

        Private Sub ApproveWithMode(mode As ConflictResolutionMode, note As String)
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            SyncChecklistBackToFinding(f)

            If Not f.Candidates.Any(Function(c) c.Selected) Then
                MessageBox.Show(Me, "反映するXアカウント候補を1つ以上チェックするか、手動追加してください。", "選択確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            f.ConflictResolution = mode
            f.DecisionResolutionNote = note
            f.Status = LegacyFindingStatus.AutoReady
            f.DecisionKind = DecisionPromptKind.None
            f.DecisionReason = note
            ResolvedCount += 1
            LegacySessionService.Save(_cfg, _session)
            AdvanceNext()
        End Sub

        Private Sub btnKeepExisting_Click(sender As Object, e As EventArgs) Handles btnKeepExisting.Click
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            f.ConflictResolution = ConflictResolutionMode.KeepExisting
            f.DecisionResolutionNote = "手動判断: 既存DBを維持してスキップ"
            f.Status = LegacyFindingStatus.Excluded
            f.DecisionKind = DecisionPromptKind.None
            f.DecisionReason = f.DecisionResolutionNote
            ResolvedCount += 1
            LegacySessionService.Save(_cfg, _session)
            AdvanceNext()
        End Sub

        Private Sub btnExcludeItem_Click(sender As Object, e As EventArgs) Handles btnExcludeItem.Click
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            f.Status = LegacyFindingStatus.Excluded
            f.DecisionKind = DecisionPromptKind.None
            f.DecisionResolutionNote = "手動判断: 対象外として除外"
            f.DecisionReason = f.DecisionResolutionNote

            ' 関連する未読取候補画像も誤検知として除外学習
            For Each ci In _session.CandidateImages
                If String.Equals(ci.FolderKey, f.FolderKey, StringComparison.OrdinalIgnoreCase) AndAlso Not ci.IsReadableSuccess Then
                    ci.IsExcluded = True
                    LegacySessionService.AddIgnoredImage(_session, ci.FullPath)
                End If
            Next

            ResolvedCount += 1
            LegacySessionService.Save(_cfg, _session)
            AdvanceNext()
        End Sub

        Private Sub btnSkipNext_Click(sender As Object, e As EventArgs) Handles btnSkipNext.Click
            AdvanceNext()
        End Sub

        Private Sub btnCloseWizard_Click(sender As Object, e As EventArgs) Handles btnCloseWizard.Click
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Sub btnOpenFolder_Click(sender As Object, e As EventArgs) Handles btnOpenFolder.Click
            Dim f As FolderFindingRecord = CurrentFinding()
            If f Is Nothing Then Return
            Dim targetDir As String = LegacyDbApplyService.ResolvePrimaryPhotoInfoTargetDir(f)
            If String.IsNullOrWhiteSpace(targetDir) OrElse Not Directory.Exists(targetDir) Then
                MessageBox.Show(Me, "実フォルダが見つかりません（外付けHDD未接続の可能性があります）。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & targetDir & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnOpenSourceFile_Click(sender As Object, e As EventArgs) Handles btnOpenSourceFile.Click
            If String.IsNullOrWhiteSpace(_currentSourcePath) OrElse Not File.Exists(_currentSourcePath) Then
                MessageBox.Show(Me, "元ファイルが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(_currentSourcePath) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ファイルを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnOpenXBrowser_Click(sender As Object, e As EventArgs) Handles btnOpenXBrowser.Click
            Dim handle As String = txtManualHandle.Text.Trim()
            If String.IsNullOrWhiteSpace(handle) Then
                Dim f As FolderFindingRecord = CurrentFinding()
                If f IsNot Nothing AndAlso f.Candidates.Count > 0 Then handle = f.Candidates(0).Handle
            End If
            Dim url As String = PhotoInfoService.BuildXUrl(handle)
            If String.IsNullOrWhiteSpace(url) Then
                MessageBox.Show(Me, "開くXアカウントが指定されていません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(url) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ブラウザを起動できませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub DecisionPromptDialog_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            DisposePreviewImage()
        End Sub

    End Class

End Namespace
