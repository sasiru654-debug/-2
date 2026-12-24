Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ModelManagerForm.vb
'   SQLite 上の被写体（モデル）マスタ・別名統合・Xアカウント・撮影履歴・送付履歴を管理・編集する被写体管理画面。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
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

    ''' <summary>
    ''' SQLite 上の被写体（モデル）マスタ・別名統合・Xアカウント・撮影履歴・送付履歴を管理・編集する被写体管理画面。
    ''' </summary>
    Public Class ModelManagerForm

        Private ReadOnly _cfg As AppConfig
        Private _models As List(Of DbModelRecord) = New List(Of DbModelRecord)()
        Private _selectedModel As DbModelRecord = Nothing
        Private _isLoading As Boolean = False

        ''' <summary>
        ''' ModelManagerForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' ModelManagerForm のインスタンスを初期化する（引数: cfg）。
        ''' </summary>
        Public Sub New(cfg As AppConfig)
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' ModelManagerForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Async Sub ModelManagerForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle("PhotoTools モデル管理・名寄せ"), "PhotoTools モデル管理・名寄せ")
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicLedgerModels)
            If pnlHeader IsNot Nothing AndAlso btnNewModel IsNot Nothing AndAlso pnlHeader.Controls("btnContextHelp") Is Nothing Then
                If lblSubtitle IsNot Nothing Then
                    lblSubtitle.Width = Math.Max(320, lblSubtitle.Width - 92)
                End If
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicLedgerModels, "? ヘルプ", 84, 32, darkTheme:=True)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                btnHelp.Location = New System.Drawing.Point(btnNewModel.Left - 92, btnNewModel.Top)
                pnlHeader.Controls.Add(btnHelp)
            End If
            ConfigureGrids()
            UiToolTipService.Attach(Me)
            Await ReloadModelsAsync()
        End Sub

        ''' <summary>
        ''' Gridsについて設定値を構成・適用する。
        ''' </summary>
        Private Sub ConfigureGrids()
            ' モデル一覧グリッド
            dgvModels.Columns.Clear()
            dgvModels.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59)
            dgvModels.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            dgvModels.ColumnHeadersDefaultCellStyle.Font = New Font("Yu Gothic UI", 8.5!, FontStyle.Bold)
            dgvModels.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            dgvModels.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254)
            dgvModels.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42)
            dgvModels.RowTemplate.Height = 25

            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colName", .HeaderText = "モデル名", .Width = 128})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colX", .HeaderText = "Xアカウント", .Width = 115})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colShoots", .HeaderText = "撮影", .Width = 48})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colFolders", .HeaderText = "フォルダ", .Width = 56})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colUnsent", .HeaderText = "未送付", .Width = 52})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colLast", .HeaderText = "最新撮影", .Width = 86})
            dgvModels.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAliases", .HeaderText = "別名義", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})

            ' 別名義グリッド
            dgvAliases.Columns.Clear()
            dgvAliases.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            dgvAliases.RowTemplate.Height = 24
            dgvAliases.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAliasName", .HeaderText = "旧名義・別名義", .Width = 200})
            dgvAliases.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAliasX", .HeaderText = "旧Xアカウント", .Width = 180})
            dgvAliases.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAliasAt", .HeaderText = "登録日時", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})

            ' 過去撮影・衣装履歴グリッド
            dgvHistory.Columns.Clear()
            dgvHistory.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            dgvHistory.RowTemplate.Height = 24
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHDate", .HeaderText = "撮影日", .Width = 86})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHEvent", .HeaderText = "イベント", .Width = 135})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHFolder", .HeaderText = "フォルダ", .Width = 125})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHName", .HeaderText = "当時名義", .Width = 96})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHCostume", .HeaderText = "衣装・キャラ", .Width = 130})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHSent", .HeaderText = "送付", .Width = 64})
            dgvHistory.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colHCount", .HeaderText = "取込/RAW/現像", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})

            ' 送付履歴ロググリッド
            dgvDeliveryLogs.Columns.Clear()
            dgvDeliveryLogs.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            dgvDeliveryLogs.RowTemplate.Height = 24
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDAt", .HeaderText = "送付日時", .Width = 128})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDDate", .HeaderText = "撮影日", .Width = 82})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDEvent", .HeaderText = "イベント", .Width = 110})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDCh", .HeaderText = "経路", .Width = 92})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDUrl", .HeaderText = "URL", .Width = 185})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDPw", .HeaderText = "PW", .Width = 68})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDExp", .HeaderText = "期限", .Width = 62})
            dgvDeliveryLogs.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colDMemo", .HeaderText = "メモ", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})
        End Sub

        ''' <summary>
        ''' モデル一覧について非同期で最新の状態を再読み込みして更新する。
        ''' </summary>
        Private Async Function ReloadModelsAsync(Optional selectModelId As Long = 0L) As Task
            If _isLoading Then Return
            _isLoading = True
            Me.Cursor = Cursors.WaitCursor
            lblStatus.Text = "SQLite モデル一覧を読み込み中..."

            Try
                Dim kw As String = If(txtSearch.Text, "").Trim()
                Dim cfgRef As AppConfig = _cfg
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim loaded As List(Of DbModelRecord) = Await Task.Run(Function()
                                                                         DbMigrationService.EnsureInitializedAndMigrated(cfgRef)
                                                                         Return ModelRepository.GetAllModels(cfgRef, kw)
                                                                     End Function)
                _models = If(loaded, New List(Of DbModelRecord)())
                RenderModelGrid(selectModelId)
                lblStatus.Text = String.Format("読込完了: {0} 名のモデルを表示中（{1:HH:mm:ss} 更新）", _models.Count, DateTime.Now)
            Catch ex As Exception
                AppLogger.WriteError("ModelManagerForm", ex, "ReloadModelsAsync")
                lblStatus.Text = "読込エラー: " & ex.Message
                MessageBox.Show(Me, "モデル一覧の読み込みに失敗しました:" & Environment.NewLine & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                _isLoading = False
                Me.Cursor = Cursors.Default
            End Try
        End Function

        ''' <summary>
        ''' モデル（被写体）・一覧グリッドについて画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderModelGrid(Optional selectModelId As Long = 0L)
            dgvModels.SuspendLayout()
            Try
                dgvModels.Rows.Clear()
                Dim targetIdx As Integer = -1
                For i As Integer = 0 To _models.Count - 1
                    Dim m As DbModelRecord = _models(i)
                    Dim rIdx As Integer = dgvModels.Rows.Add(
                        m.DisplayName,
                        m.XHandle,
                        m.ShootCount.ToString() & "回",
                        m.FolderCount.ToString(),
                        If(m.UnsentCount > 0, m.UnsentCount.ToString(), "-"),
                        m.LastShootDate,
                        m.AliasesSummary)
                    dgvModels.Rows(rIdx).Tag = m
                    If m.UnsentCount > 0 Then
                        dgvModels.Rows(rIdx).Cells(4).Style.ForeColor = Color.FromArgb(180, 83, 9)
                    End If
                    If selectModelId > 0L AndAlso m.Id = selectModelId Then
                        targetIdx = rIdx
                    End If
                Next

                lblModelCount.Text = String.Format("表示モデル数: {0} 名（総撮影フォルダ: {1} 件）",
                                                   _models.Count,
                                                   _models.Sum(Function(x) x.FolderCount))

                If dgvModels.Rows.Count > 0 Then
                    Dim idx As Integer = If(targetIdx >= 0, targetIdx, 0)
                    dgvModels.ClearSelection()
                    dgvModels.Rows(idx).Selected = True
                    dgvModels.CurrentCell = dgvModels.Rows(idx).Cells(0)
                Else
                    _selectedModel = Nothing
                    ClearDetailView()
                End If
            Finally
                dgvModels.ResumeLayout()
            End Try

            LoadSelectedModelDetails()
        End Sub

        ''' <summary>
        ''' 詳細・表示について内容や選択状態をクリアする。
        ''' </summary>
        Private Sub ClearDetailView()
            lblSelectedModelName.Text = "（モデルが選択されていません）"
            lblSelectedModelStats.Text = ""
            txtEditName.Text = ""
            txtEditX.Text = ""
            txtEditNotes.Text = ""
            dgvAliases.Rows.Clear()
            dgvHistory.Rows.Clear()
            dgvDeliveryLogs.Rows.Clear()
            btnSaveProfile.Enabled = False
            btnAddAlias.Enabled = False
            btnDeleteAlias.Enabled = False
            btnOpenModelX.Enabled = False
            UpdateHistoryButtons()
            UpdateDeliveryLogButtons()
        End Sub

        ''' <summary>
        ''' 選択中項目・モデル（被写体）・Detailsについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadSelectedModelDetails()
            If dgvModels.CurrentRow Is Nothing Then
                _selectedModel = Nothing
                ClearDetailView()
                Return
            End If
            Dim m As DbModelRecord = TryCast(dgvModels.CurrentRow.Tag, DbModelRecord)
            _selectedModel = m
            If m Is Nothing Then
                ClearDetailView()
                Return
            End If

            lblSelectedModelName.Text = m.DisplayName & If(Not String.IsNullOrWhiteSpace(m.XHandle), " (" & m.XHandle & ")", "")
            lblSelectedModelStats.Text = String.Format("撮影 {0}回 / フォルダ {1}件 / 送付済 {2} / 未送付 {3} / 初回 {4} 〜 最新 {5}",
                                                       m.ShootCount, m.FolderCount, m.SentCount, m.UnsentCount,
                                                       If(String.IsNullOrWhiteSpace(m.FirstShootDate), "-", m.FirstShootDate),
                                                       If(String.IsNullOrWhiteSpace(m.LastShootDate), "-", m.LastShootDate))

            txtEditName.Text = m.DisplayName
            txtEditX.Text = m.XHandle
            txtEditNotes.Text = m.Notes
            btnSaveProfile.Enabled = True
            btnAddAlias.Enabled = True
            btnOpenModelX.Enabled = IsSafeWebUrl(ResolveModelXUrl(m))

            ' 別名義一覧
            dgvAliases.Rows.Clear()
            Dim aliases As List(Of DbModelAliasRecord) = ModelRepository.GetModelAliases(_cfg, m.Id)
            For Each al In aliases
                Dim rIdx As Integer = dgvAliases.Rows.Add(al.AliasName, al.AliasXHandle, al.CreatedAt)
                dgvAliases.Rows(rIdx).Tag = al
            Next
            btnDeleteAlias.Enabled = (dgvAliases.Rows.Count > 0)

            ' 過去撮影・衣装履歴
            dgvHistory.Rows.Clear()
            Dim hist As List(Of DbModelHistoryItem) = ModelRepository.GetModelHistory(_cfg, m.Id)
            For Each h In hist
                Dim leaf As String = Path.GetFileName(If(h.FolderKey, "").TrimEnd("\"c, "/"c))
                Dim countStr As String = String.Format("取:{0} / R:{1} / 現:{2}", h.ImportPhotoCount, h.RawPhotoCount, h.DevPhotoCount)
                Dim rIdx As Integer = dgvHistory.Rows.Add(
                    h.ShootDate,
                    h.EventName,
                    leaf,
                    h.NameSnapshot,
                    h.CostumeOrChar,
                    h.SendStatus,
                    countStr)
                dgvHistory.Rows(rIdx).Tag = h
                If String.Equals(h.SendStatus, "送付済み", StringComparison.OrdinalIgnoreCase) Then
                    dgvHistory.Rows(rIdx).Cells(5).Style.ForeColor = Color.FromArgb(15, 118, 110)
                Else
                    dgvHistory.Rows(rIdx).Cells(5).Style.ForeColor = Color.FromArgb(180, 83, 9)
                End If
            Next
            UpdateHistoryButtons()

            ' 送付履歴ログ
            dgvDeliveryLogs.Rows.Clear()
            Dim logs As List(Of DbDeliveryLogRecord) = DeliveryLogRepository.GetDeliveryLogs(_cfg, modelId:=m.Id)
            For Each dl In logs
                Dim rIdx As Integer = dgvDeliveryLogs.Rows.Add(
                    dl.SentAt,
                    dl.ShootDate,
                    dl.EventName,
                    dl.Channel,
                    dl.Url,
                    dl.Password,
                    dl.ExpiryText,
                    dl.Memo)
                dgvDeliveryLogs.Rows(rIdx).Tag = dl
            Next
            UpdateDeliveryLogButtons()
        End Sub

        ''' <summary>
        ''' モデル（被写体）・X（旧Twitter）・URLについて対象パスや設定値を解決する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function ResolveModelXUrl(m As DbModelRecord) As String
            If m Is Nothing Then Return ""
            If Not String.IsNullOrWhiteSpace(m.XUrl) Then Return m.XUrl.Trim()
            If Not String.IsNullOrWhiteSpace(m.XHandle) Then Return PhotoInfoService.BuildXUrl(m.XHandle)
            Return ""
        End Function

        ''' <summary>
        ''' 安全・Web・URLが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsSafeWebUrl(urlText As String) As Boolean
            If String.IsNullOrWhiteSpace(urlText) Then Return False
            Dim uriObj As Uri = Nothing
            If Not Uri.TryCreate(urlText.Trim(), UriKind.Absolute, uriObj) Then Return False
            Return String.Equals(uriObj.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(uriObj.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' Web・URLについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub OpenWebUrl(urlText As String, label As String)
            If Not IsSafeWebUrl(urlText) Then
                MessageBox.Show(Me, label & " が有効なURL（http/https）ではありません。", "URL確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo(urlText.Trim()) With {.UseShellExecute = True})
                lblStatus.Text = label & " をブラウザで開きました。"
            Catch ex As Exception
                MessageBox.Show(Me, label & " を開けませんでした:" & Environment.NewLine & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 選択中項目・履歴・項目について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedHistoryItem() As DbModelHistoryItem
            If dgvHistory.CurrentRow Is Nothing Then Return Nothing
            Return TryCast(dgvHistory.CurrentRow.Tag, DbModelHistoryItem)
        End Function

        ''' <summary>
        ''' 選択中項目・送付履歴・ログについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedDeliveryLog() As DbDeliveryLogRecord
            If dgvDeliveryLogs.CurrentRow Is Nothing Then Return Nothing
            Return TryCast(dgvDeliveryLogs.CurrentRow.Tag, DbDeliveryLogRecord)
        End Function

        ''' <summary>
        ''' 履歴・Buttonsについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateHistoryButtons()
            Dim h As DbModelHistoryItem = GetSelectedHistoryItem()
            Dim hasDev As Boolean = (h IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(h.DevPath) AndAlso Directory.Exists(h.DevPath))
            Dim hasImp As Boolean = (h IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(h.ImportPath) AndAlso Directory.Exists(h.ImportPath))
            Dim hasRaw As Boolean = (h IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(h.RawPath) AndAlso Directory.Exists(h.RawPath))
            btnHistOpenDev.Enabled = hasDev
            btnHistOpenImport.Enabled = hasImp
            btnHistLaunchEditor.Enabled = (hasDev OrElse hasImp OrElse hasRaw)
            btnHistLaunchComposer.Enabled = (hasDev OrElse hasImp OrElse hasRaw)
        End Sub

        ''' <summary>
        ''' 送付履歴・ログ・Buttonsについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateDeliveryLogButtons()
            Dim dl As DbDeliveryLogRecord = GetSelectedDeliveryLog()
            Dim hasUrl As Boolean = (dl IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dl.Url))
            btnLogCopyUrl.Enabled = hasUrl
            btnLogOpenUrl.Enabled = (hasUrl AndAlso IsSafeWebUrl(dl.Url))
        End Sub

        ''' <summary>
        ''' Preferred・履歴・フォルダについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolvePreferredHistoryFolder(h As DbModelHistoryItem) As String
            If h Is Nothing Then Return ""
            If Not String.IsNullOrWhiteSpace(h.DevPath) AndAlso Directory.Exists(h.DevPath) Then Return h.DevPath
            If Not String.IsNullOrWhiteSpace(h.ImportPath) AndAlso Directory.Exists(h.ImportPath) Then Return h.ImportPath
            If Not String.IsNullOrWhiteSpace(h.RawPath) AndAlso Directory.Exists(h.RawPath) Then Return h.RawPath
            Return ""
        End Function

        ' ====================================================================
        ' イベントハンドラ
        ' ====================================================================
        ''' <summary>
        ''' 検索（txtSearch）の入力テキスト変更時イベントを処理する。
        ''' </summary>
        Private Async Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
            Dim keepId As Long = If(_selectedModel IsNot Nothing, _selectedModel.Id, 0L)
            Await ReloadModelsAsync(keepId)
        End Sub

        ''' <summary>
        ''' Clear・検索（btnClearSearch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearSearch_Click(sender As Object, e As EventArgs) Handles btnClearSearch.Click
            txtSearch.Text = ""
        End Sub

        ''' <summary>
        ''' Reload（btnReload）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnReload_Click(sender As Object, e As EventArgs) Handles btnReload.Click
            Dim keepId As Long = If(_selectedModel IsNot Nothing, _selectedModel.Id, 0L)
            Await ReloadModelsAsync(keepId)
        End Sub

        ''' <summary>
        ''' ModelManagerForm 画面でのキーボードショートカット操作を処理する。
        ''' </summary>
        Private Async Sub ModelManagerForm_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.F5 Then
                e.Handled = True
                Dim keepId As Long = If(_selectedModel IsNot Nothing, _selectedModel.Id, 0L)
                Await ReloadModelsAsync(keepId)
            End If
        End Sub

        ''' <summary>
        ''' モデル一覧（dgvModels）の選択行変更時イベントを処理する。
        ''' </summary>
        Private Sub dgvModels_SelectionChanged(sender As Object, e As EventArgs) Handles dgvModels.SelectionChanged
            If _isLoading Then Return
            LoadSelectedModelDetails()
        End Sub

        ''' <summary>
        ''' 履歴（dgvHistory）の選択行変更時イベントを処理する。
        ''' </summary>
        Private Sub dgvHistory_SelectionChanged(sender As Object, e As EventArgs) Handles dgvHistory.SelectionChanged
            UpdateHistoryButtons()
        End Sub

        ''' <summary>
        ''' 送付履歴・Logs（dgvDeliveryLogs）の選択行変更時イベントを処理する。
        ''' </summary>
        Private Sub dgvDeliveryLogs_SelectionChanged(sender As Object, e As EventArgs) Handles dgvDeliveryLogs.SelectionChanged
            UpdateDeliveryLogButtons()
        End Sub

        ''' <summary>
        ''' Open・モデル（被写体）・X（旧Twitter）（btnOpenModelX）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenModelX_Click(sender As Object, e As EventArgs) Handles btnOpenModelX.Click
            If _selectedModel Is Nothing Then Return
            OpenWebUrl(ResolveModelXUrl(_selectedModel), "Xプロフィール")
        End Sub

        ''' <summary>
        ''' Save・プロファイル（btnSaveProfile）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnSaveProfile_Click(sender As Object, e As EventArgs) Handles btnSaveProfile.Click
            If _selectedModel Is Nothing Then Return
            Dim nm As String = txtEditName.Text.Trim()
            Dim xh As String = txtEditX.Text.Trim()
            If String.IsNullOrWhiteSpace(nm) AndAlso String.IsNullOrWhiteSpace(xh) Then
                MessageBox.Show(Me, "標準表示名またはXアカウントのいずれかを入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim ok As Boolean = ModelRepository.UpdateModelProfile(_cfg, _selectedModel.Id, nm, xh, txtEditNotes.Text, chkAutoRecordAlias.Checked)
            If ok Then
                lblStatus.Text = "モデルプロフィールを保存しました。"
                Await ReloadModelsAsync(_selectedModel.Id)
            Else
                MessageBox.Show(Me, "プロフィールの保存に失敗しました。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        End Sub

        ''' <summary>
        ''' Add・別名（btnAddAlias）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnAddAlias_Click(sender As Object, e As EventArgs) Handles btnAddAlias.Click
            If _selectedModel Is Nothing Then Return
            Dim an As String = txtAliasName.Text.Trim()
            Dim ax As String = txtAliasX.Text.Trim()
            If String.IsNullOrWhiteSpace(an) AndAlso String.IsNullOrWhiteSpace(ax) Then
                MessageBox.Show(Me, "追加する旧名義または旧Xアカウントを入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim newId As Long = ModelRepository.AddAlias(_cfg, _selectedModel.Id, an, ax)
            If newId > 0L Then
                txtAliasName.Text = ""
                txtAliasX.Text = ""
                lblStatus.Text = "別名義・旧Xアカウントを追加しました。"
                Await ReloadModelsAsync(_selectedModel.Id)
            End If
        End Sub

        ''' <summary>
        ''' Delete・別名（btnDeleteAlias）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnDeleteAlias_Click(sender As Object, e As EventArgs) Handles btnDeleteAlias.Click
            If _selectedModel Is Nothing OrElse dgvAliases.CurrentRow Is Nothing Then Return
            Dim al As DbModelAliasRecord = TryCast(dgvAliases.CurrentRow.Tag, DbModelAliasRecord)
            If al Is Nothing Then Return
            If MessageBox.Show(Me, "選択した別名義エイリアスを削除しますか？", "削除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            If ModelRepository.DeleteAlias(_cfg, al.Id) Then
                lblStatus.Text = "別名義を削除しました。"
                Await ReloadModelsAsync(_selectedModel.Id)
            End If
        End Sub

        ''' <summary>
        ''' 新規・モデル（被写体）（btnNewModel）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnNewModel_Click(sender As Object, e As EventArgs) Handles btnNewModel.Click
            Using dlg As New Form()
                dlg.Text = "新規モデル登録"
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.ClientSize = New Size(420, 215)
                dlg.Font = New Font("Yu Gothic UI", 9.0!)

                Dim l1 As New Label() With {.Text = "モデル名:", .Location = New Point(16, 18), .AutoSize = True}
                Dim tName As New TextBox() With {.Location = New Point(110, 15), .Size = New Size(290, 23)}
                Dim l2 As New Label() With {.Text = "Xアカウント:", .Location = New Point(16, 52), .AutoSize = True}
                Dim tX As New TextBox() With {.Location = New Point(110, 49), .Size = New Size(290, 23), .PlaceholderText = "@account"}
                Dim l3 As New Label() With {.Text = "個別メモ:", .Location = New Point(16, 86), .AutoSize = True}
                Dim tNote As New TextBox() With {.Location = New Point(110, 83), .Size = New Size(290, 74), .Multiline = True}
                Dim btnOk As New Button() With {.Text = "登録", .DialogResult = DialogResult.OK, .Location = New Point(230, 172), .Size = New Size(80, 28)}
                Dim btnCancel As New Button() With {.Text = "キャンセル", .DialogResult = DialogResult.Cancel, .Location = New Point(318, 172), .Size = New Size(82, 28)}

                dlg.Controls.AddRange(New Control() {l1, tName, l2, tX, l3, tNote, btnOk, btnCancel})
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    Dim newId As Long = ModelRepository.CreateModel(_cfg, tName.Text, tX.Text, tNote.Text)
                    If newId > 0L Then
                        lblStatus.Text = "新規モデルを登録しました。"
                        Await ReloadModelsAsync(newId)
                    Else
                        MessageBox.Show(Me, "モデル名またはXアカウントを入力してください。", "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    End If
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Merge・モデル一覧（btnMergeModels）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnMergeModels_Click(sender As Object, e As EventArgs) Handles btnMergeModels.Click
            Dim allModels As List(Of DbModelRecord) = ModelRepository.GetAllModels(_cfg)
            If allModels.Count < 2 Then
                MessageBox.Show(Me, "名寄せ統合するには2名以上のモデルが必要です。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Using dlg As New Form()
                dlg.Text = "モデル名寄せ統合（改名・旧Xアカウント統合）"
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.ClientSize = New Size(520, 235)
                dlg.Font = New Font("Yu Gothic UI", 9.0!)

                Dim lblDesc As New Label() With {
                    .Text = "統合元モデルの撮影履歴・送付ログ・メモ・別名義を統合先モデルへ安全に統合し、統合元の名前・Xアカウントを統合先の別名義へ自動登録します。",
                    .Location = New Point(16, 12),
                    .Size = New Size(488, 42)
                }
                Dim lTgt As New Label() With {.Text = "統合先（残すモデル）:", .Location = New Point(16, 68), .AutoSize = True}
                Dim cmbTgt As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(168, 64), .Size = New Size(334, 24)}
                Dim lSrc As New Label() With {.Text = "統合元（吸収される側）:", .Location = New Point(16, 108), .AutoSize = True}
                Dim cmbSrc As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(168, 104), .Size = New Size(334, 24)}

                Dim labels As New List(Of String)()
                For Each m In allModels
                    labels.Add(String.Format("{0} ({1}) [撮影{2}回 / ID:{3}]", m.DisplayName, If(String.IsNullOrWhiteSpace(m.XHandle), "-", m.XHandle), m.ShootCount, m.Id))
                Next
                cmbTgt.Items.AddRange(labels.Cast(Of Object)().ToArray())
                cmbSrc.Items.AddRange(labels.Cast(Of Object)().ToArray())

                Dim preIdx As Integer = If(_selectedModel IsNot Nothing, allModels.FindIndex(Function(x) x.Id = _selectedModel.Id), 0)
                If preIdx < 0 Then preIdx = 0
                cmbTgt.SelectedIndex = preIdx
                cmbSrc.SelectedIndex = If(preIdx = 0, 1, 0)

                Dim lblWarn As New Label() With {
                    .Text = "※実行前にSQLite上の履歴が統合されます（元の撮影フォルダや写真情報.txtは変更されません）。",
                    .ForeColor = Color.FromArgb(180, 83, 9),
                    .Location = New Point(16, 145),
                    .Size = New Size(488, 32)
                }
                Dim btnOk As New Button() With {.Text = "名寄せ統合を実行", .DialogResult = DialogResult.OK, .Location = New Point(268, 188), .Size = New Size(140, 30), .BackColor = Color.FromArgb(124, 58, 237), .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat}
                Dim btnCancel As New Button() With {.Text = "キャンセル", .DialogResult = DialogResult.Cancel, .Location = New Point(416, 188), .Size = New Size(86, 30)}

                dlg.Controls.AddRange(New Control() {lblDesc, lTgt, cmbTgt, lSrc, cmbSrc, lblWarn, btnOk, btnCancel})
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    Dim tIdx As Integer = cmbTgt.SelectedIndex
                    Dim sIdx As Integer = cmbSrc.SelectedIndex
                    If tIdx < 0 OrElse sIdx < 0 OrElse tIdx = sIdx Then
                        MessageBox.Show(Me, "統合先と統合元には異なるモデルを選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Return
                    End If
                    Dim targetM As DbModelRecord = allModels(tIdx)
                    Dim sourceM As DbModelRecord = allModels(sIdx)
                    Dim confirmMsg As String = String.Format("「{0}」を「{1}」へ名寄せ統合しますか？" & Environment.NewLine & "統合元の撮影履歴・送付履歴はすべて統合先へ引き継がれます。", sourceM.DisplayName, targetM.DisplayName)
                    If MessageBox.Show(Me, confirmMsg, "名寄せ統合の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                        Return
                    End If
                    If ModelRepository.MergeModels(_cfg, targetM.Id, sourceM.Id) Then
                        lblStatus.Text = String.Format("名寄せ統合完了: {0} → {1}", sourceM.DisplayName, targetM.DisplayName)
                        Await ReloadModelsAsync(targetM.Id)
                    Else
                        MessageBox.Show(Me, "名寄せ統合に失敗しました。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End If
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Hist・Open・現像後（btnHistOpenDev）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnHistOpenDev_Click(sender As Object, e As EventArgs) Handles btnHistOpenDev.Click
            Dim h As DbModelHistoryItem = GetSelectedHistoryItem()
            If h Is Nothing OrElse String.IsNullOrWhiteSpace(h.DevPath) OrElse Not Directory.Exists(h.DevPath) Then Return
            Process.Start(New ProcessStartInfo("explorer.exe", """" & h.DevPath & """") With {.UseShellExecute = True})
        End Sub

        ''' <summary>
        ''' Hist・Open・取込元（btnHistOpenImport）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnHistOpenImport_Click(sender As Object, e As EventArgs) Handles btnHistOpenImport.Click
            Dim h As DbModelHistoryItem = GetSelectedHistoryItem()
            If h Is Nothing OrElse String.IsNullOrWhiteSpace(h.ImportPath) OrElse Not Directory.Exists(h.ImportPath) Then Return
            Process.Start(New ProcessStartInfo("explorer.exe", """" & h.ImportPath & """") With {.UseShellExecute = True})
        End Sub

        ''' <summary>
        ''' Hist・Launch・エディタ（btnHistLaunchEditor）のクリック時イベントを処理する（PhotoInfoEditorForm を開く）。
        ''' </summary>
        Private Async Sub btnHistLaunchEditor_Click(sender As Object, e As EventArgs) Handles btnHistLaunchEditor.Click
            Dim h As DbModelHistoryItem = GetSelectedHistoryItem()
            Dim folder As String = ResolvePreferredHistoryFolder(h)
            If String.IsNullOrWhiteSpace(folder) Then Return
            Using dlg As New PhotoInfoEditorForm(folder, _cfg)
                dlg.ShowDialog(Me)
            End Using
            Dim keepId As Long = If(_selectedModel IsNot Nothing, _selectedModel.Id, 0L)
            Await ReloadModelsAsync(keepId)
        End Sub

        ''' <summary>
        ''' Hist・Launch・送付メッセージ作成（btnHistLaunchComposer）のクリック時イベントを処理する（MessageComposerForm を開く）。
        ''' </summary>
        Private Async Sub btnHistLaunchComposer_Click(sender As Object, e As EventArgs) Handles btnHistLaunchComposer.Click
            Dim h As DbModelHistoryItem = GetSelectedHistoryItem()
            Dim folder As String = ResolvePreferredHistoryFolder(h)
            If String.IsNullOrWhiteSpace(folder) Then Return
            Using dlg As New MessageComposerForm(New List(Of String)() From {folder}, _cfg)
                dlg.ShowDialog(Me)
            End Using
            Dim keepId As Long = If(_selectedModel IsNot Nothing, _selectedModel.Id, 0L)
            Await ReloadModelsAsync(keepId)
        End Sub

        ''' <summary>
        ''' ログ・Copy・URL（btnLogCopyUrl）のクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub btnLogCopyUrl_Click(sender As Object, e As EventArgs) Handles btnLogCopyUrl.Click
            Dim dl As DbDeliveryLogRecord = GetSelectedDeliveryLog()
            If dl Is Nothing OrElse String.IsNullOrWhiteSpace(dl.Url) Then Return
            Try
                Clipboard.SetText(dl.Url)
                lblStatus.Text = "送付URLをクリップボードへコピーしました。"
            Catch ex As Exception
                lblStatus.Text = "コピー失敗: " & ex.Message
            End Try
        End Sub

        ''' <summary>
        ''' ログ・Open・URL（btnLogOpenUrl）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnLogOpenUrl_Click(sender As Object, e As EventArgs) Handles btnLogOpenUrl.Click
            Dim dl As DbDeliveryLogRecord = GetSelectedDeliveryLog()
            If dl Is Nothing Then Return
            OpenWebUrl(dl.Url, "送付URL")
        End Sub

        ''' <summary>
        ''' 送付履歴・Logs（dgvDeliveryLogs）のセルのダブルクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub dgvDeliveryLogs_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvDeliveryLogs.CellDoubleClick
            If e.RowIndex < 0 Then Return
            Dim dl As DbDeliveryLogRecord = GetSelectedDeliveryLog()
            If dl Is Nothing OrElse String.IsNullOrWhiteSpace(dl.Url) Then Return
            Try
                Clipboard.SetText(dl.Url)
                lblStatus.Text = "送付URLをコピーしました: " & dl.Url
            Catch
            End Try
        End Sub

    End Class

End Namespace
