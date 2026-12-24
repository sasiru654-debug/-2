Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LedgerViewerForm.vb
'   Excel管理台帳および SQLite DB を横断検索・フィルタリングし、撮影日・被写体・送付状況・関連フォルダを一覧管理する管理台帳ビューア画面。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' Excel管理台帳および SQLite DB を横断検索・フィルタリングし、撮影日・被写体・送付状況・関連フォルダを一覧管理する管理台帳ビューア画面。
    ''' </summary>
    Public Class LedgerViewerForm

        ''' <summary>
        ''' フォルダツリー・行・Kind（TreeRowKind）を表す列挙型。
        ''' </summary>
        Private Enum TreeRowKind
            DateGroup = 0
            EventGroup = 1
            DataRow = 2
        End Enum

        ''' <summary>
        ''' フォルダツリー・表示・行（TreeDisplayRow）を表すクラス。
        ''' </summary>
        Private Class TreeDisplayRow
            Public Property Kind As TreeRowKind
            Public Property NodeKey As String = ""
            Public Property Depth As Integer = 0
            Public Property ChildCount As Integer = 0
            Public Property EventCount As Integer = 0
            Public Property SentCount As Integer = 0
            Public Property SummaryTitle As String = ""
            Public Property Cells As String() = New String(22) {}
            Public Property Data As LedgerRow
        End Class

        Private ReadOnly _cfg As AppConfig
        Private _excelPath As String = ""
        Private _useCustomExcel As Boolean = False
        Private _allRows As List(Of LedgerRow) = New List(Of LedgerRow)()
        Private _filteredRows As List(Of LedgerRow) = New List(Of LedgerRow)()
        Private _displayRows As List(Of TreeDisplayRow) = New List(Of TreeDisplayRow)()
        Private ReadOnly _collapsedKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _allGroupKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private _isLoading As Boolean = False
        Private _suppressFilterEvents As Boolean = False
        Private _boldFont As Font = Nothing

        Private Shared ReadOnly _viewerHeaders As String() = {
            "撮影日", "撮影区分", "催事・場所名", "衣装・キャラ名", "モデル名",
            "Xアカウント", "X_URL", "複数フォルダ", "データ送付状況", "コメント",
            "MEGAリンク", "ギガファイル便リンク", "Picolinリンク", "相対パス", "フォルダ名",
            "取込フォルダ", "現像後フォルダ", "RAWフォルダ", "人物連番",
            "最終更新日時", "取込リンク", "現像後リンク", "RAWリンク"
        }

        Private Shared ReadOnly _colWidths As Integer() = {
            245, 88, 175, 165, 130,
            120, 185, 76, 92, 180,
            195, 195, 195, 160, 125,
            150, 150, 150, 68,
            135, 220, 220, 220
        }

        ''' <summary>
        ''' LedgerViewerForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _excelPath = If(_cfg IsNot Nothing, _cfg.ExcelPath, "")
            _useCustomExcel = False
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' LedgerViewerForm のインスタンスを初期化する（引数: cfg、customExcelPath）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional customExcelPath As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _useCustomExcel = Not String.IsNullOrWhiteSpace(customExcelPath)
            _excelPath = If(_useCustomExcel, customExcelPath.Trim(), If(_cfg IsNot Nothing, _cfg.ExcelPath, ""))
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' LedgerViewerForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Async Sub LedgerViewerForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle("PhotoTools 管理台帳ツリービューア"), "PhotoTools 管理台帳ツリービューア")
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicLedgerModels)
            If pnlHeader IsNot Nothing AndAlso btnOpenModelManager IsNot Nothing AndAlso pnlHeader.Controls("btnContextHelp") Is Nothing Then
                If lblExcelPath IsNot Nothing Then
                    lblExcelPath.Width = Math.Max(280, lblExcelPath.Width - 92)
                End If
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicLedgerModels, "? ヘルプ", 84, 32, darkTheme:=True)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                btnHelp.Location = New System.Drawing.Point(btnOpenModelManager.Left - 92, btnOpenModelManager.Top)
                pnlHeader.Controls.Add(btnHelp)
            End If
            ConfigureMainGrid()
            ConfigureDetailGrid(dgvDetailLeft)
            ConfigureDetailGrid(dgvDetailRight)
            InitializeFilterCombos()
            UiToolTipService.Attach(Me)
            Await ReloadLedgerAsync()
        End Sub

        ''' <summary>
        ''' Main・一覧グリッドについて設定値を構成・適用する（Excel台帳と連携）。
        ''' </summary>
        Private Sub ConfigureMainGrid()
            EnableDoubleBuffering(dgvLedger)
            dgvLedger.Columns.Clear()

            dgvLedger.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 41, 59)
            dgvLedger.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            dgvLedger.ColumnHeadersDefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!, FontStyle.Bold)
            dgvLedger.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
            dgvLedger.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            dgvLedger.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254)
            dgvLedger.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42)
            dgvLedger.GridColor = Color.FromArgb(226, 232, 240)
            dgvLedger.RowTemplate.Height = 25

            For c As Integer = 0 To _viewerHeaders.Length - 1
                Dim col As New DataGridViewTextBoxColumn() With {
                    .Name = "col" & c.ToString(),
                    .HeaderText = If(c = 0, "撮影日 / フォルダ（ツリー階層）", _viewerHeaders(c)),
                    .Width = If(c < _colWidths.Length, _colWidths(c), 130),
                    .SortMode = DataGridViewColumnSortMode.NotSortable,
                    .ReadOnly = True
                }
                dgvLedger.Columns.Add(col)
            Next
            If dgvLedger.Columns.Count > 0 Then
                dgvLedger.Columns(0).Frozen = True
            End If
        End Sub

        ''' <summary>
        ''' 詳細・一覧グリッドについて設定値を構成・適用する。
        ''' </summary>
        Private Sub ConfigureDetailGrid(grid As DataGridView)
            EnableDoubleBuffering(grid)
            grid.Columns.Clear()
            grid.GridColor = Color.FromArgb(226, 232, 240)
            grid.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.75!)
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 242, 254)
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42)
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells

            Dim colKey As New DataGridViewTextBoxColumn() With {
                .Name = "colKey",
                .Width = 132,
                .ReadOnly = True,
                .SortMode = DataGridViewColumnSortMode.NotSortable
            }
            colKey.DefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249)
            colKey.DefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85)
            colKey.DefaultCellStyle.Font = New Font("Yu Gothic UI", 8.5!, FontStyle.Bold)

            Dim colVal As New DataGridViewTextBoxColumn() With {
                .Name = "colVal",
                .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                .ReadOnly = True,
                .SortMode = DataGridViewColumnSortMode.NotSortable
            }
            grid.Columns.Add(colKey)
            grid.Columns.Add(colVal)
        End Sub

        ''' <summary>
        ''' Double・Bufferingについて機能またはコントロールを有効化する。
        ''' </summary>
        Private Shared Sub EnableDoubleBuffering(dgv As DataGridView)
            Try
                Dim pi As PropertyInfo = GetType(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic)
                If pi IsNot Nothing Then
                    pi.SetValue(dgv, True, Nothing)
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' フィルタ・Combosについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeFilterCombos()
            _suppressFilterEvents = True
            Try
                cmbYear.Items.Clear()
                cmbYear.Items.Add("すべて")
                cmbYear.SelectedIndex = 0

                cmbCategory.Items.Clear()
                cmbCategory.Items.Add("すべて")
                cmbCategory.SelectedIndex = 0

                cmbSent.Items.Clear()
                cmbSent.Items.AddRange(New Object() {"すべて", "未送付", "送付済み"})
                cmbSent.SelectedIndex = 0

                cmbLinkFilter.Items.Clear()
                cmbLinkFilter.Items.AddRange(New Object() {"すべて", "リンクあり", "MEGAあり", "GigaFileあり", "Picolinあり", "リンクなし"})
                cmbLinkFilter.SelectedIndex = 0
            Finally
                _suppressFilterEvents = False
            End Try
        End Sub

        ''' <summary>
        ''' 管理台帳について非同期で最新の状態を再読み込みして更新する（SQLite DB へアクセス）。
        ''' </summary>
        Private Async Function ReloadLedgerAsync(Optional preserveKey As String = "") As Task
            If _isLoading Then Return
            _isLoading = True
            Me.Cursor = Cursors.WaitCursor
            btnReload.Enabled = False
            btnSelectExcel.Enabled = False
            UpdateSourceModeHeader()

            Try
                Dim cfgRef As AppConfig = _cfg
                If Not _useCustomExcel Then
                    lblStatus.Text = "SQLite データベースから台帳を読み込み中..."
                    ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                    Dim loadedDb As List(Of LedgerRow) = Await Task.Run(Function()
                                                                            DbMigrationService.EnsureInitializedAndMigrated(cfgRef)
                                                                            Return SqliteDbService.QueryLedgerRows(cfgRef, Nothing)
                                                                        End Function)
                    _allRows = If(loadedDb, New List(Of LedgerRow)())
                    PopulateDynamicFilters()
                    ApplyFilterAndRebuildTree(preserveKey)
                    lblStatus.Text = String.Format("SQLite DB 読込完了: {0}件（{1:HH:mm:ss} 更新 / 名寄せ・旧名義横断検索対応）", _allRows.Count, DateTime.Now)
                Else
                    lblStatus.Text = "外部Excel管理台帳を読み込み中（読み取り専用コピー経由）..."
                    If String.IsNullOrWhiteSpace(_excelPath) OrElse Not File.Exists(_excelPath) Then
                        _allRows = New List(Of LedgerRow)()
                        PopulateDynamicFilters()
                        ApplyFilterAndRebuildTree(preserveKey)
                        lblStatus.Text = "指定されたExcel台帳が見つかりません。「DBへ戻す」または別のExcelファイルを選択してください。"
                        Return
                    End If

                    Dim targetPath As String = _excelPath
                    ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                    Dim loaded As List(Of LedgerRow) = Await Task.Run(Function() ExcelLedgerService.ReadRows(targetPath, cfgRef))
                    _allRows = If(loaded, New List(Of LedgerRow)())

                    PopulateDynamicFilters()
                    ApplyFilterAndRebuildTree(preserveKey)
                    lblStatus.Text = String.Format("Excel読込完了: {0}（{1:HH:mm:ss} 更新）", Path.GetFileName(_excelPath), DateTime.Now)
                End If
            Catch ex As Exception
                AppLogger.WriteError("LedgerViewerForm", ex, "ReloadLedgerAsync")
                lblStatus.Text = "読込エラー: " & ex.Message
                MessageBox.Show(Me, "台帳データの読み込みに失敗しました:" & Environment.NewLine & ex.Message, "読込エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                _isLoading = False
                btnReload.Enabled = True
                btnSelectExcel.Enabled = True
                UpdateSourceModeHeader()
                Me.Cursor = Cursors.Default
            End Try
        End Function

        ''' <summary>
        ''' 取得元・モード・ヘッダーについて状態を最新の内容へ更新する（SQLite DB へアクセス）。
        ''' </summary>
        Private Sub UpdateSourceModeHeader()
            If Not _useCustomExcel Then
                lblExcelPath.Text = "参照対象: SQLite DB (" & SqliteDbService.ResolveDbPath(_cfg) & ") [高速横断検索・名寄せ対応]"
                btnUseDbMode.Enabled = False
                btnUseDbMode.Text = "DBモード表示中"
                btnUseDbMode.BackColor = Color.FromArgb(51, 65, 85)
                lblSearchModeHint.Text = "※SQLiteモードでは名寄せ済みの旧名義・旧Xアカウントでも検索ヒットします"
            Else
                lblExcelPath.Text = "参照対象(外部Excel): " & If(String.IsNullOrWhiteSpace(_excelPath), "（未設定）", _excelPath)
                btnUseDbMode.Enabled = True
                btnUseDbMode.Text = "DBモードへ戻す"
                btnUseDbMode.BackColor = Color.FromArgb(14, 116, 144)
                lblSearchModeHint.Text = "※外部Excel参照中（名寄せ旧名義検索を行う場合は「DBモードへ戻す」をクリック）"
            End If
        End Sub

        ''' <summary>
        ''' Dynamic・Filtersについて一覧・辞書・コンボボックスへ初期項目を投入する。
        ''' </summary>
        Private Sub PopulateDynamicFilters()
            _suppressFilterEvents = True
            Try
                Dim prevYear As String = If(cmbYear.SelectedItem IsNot Nothing, cmbYear.SelectedItem.ToString(), "すべて")
                Dim prevCat As String = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "すべて")

                Dim years As List(Of String) = _allRows.
                    Select(Function(r) ExtractYear(r.ShootDate)).
                    Where(Function(y) Not String.IsNullOrWhiteSpace(y)).
                    Distinct(StringComparer.OrdinalIgnoreCase).
                    OrderByDescending(Function(y) y).
                    ToList()

                cmbYear.Items.Clear()
                cmbYear.Items.Add("すべて")
                For Each y In years
                    cmbYear.Items.Add(y)
                Next
                Dim yIdx As Integer = cmbYear.Items.IndexOf(prevYear)
                cmbYear.SelectedIndex = If(yIdx >= 0, yIdx, 0)

                Dim cats As List(Of String) = _allRows.
                    Select(Function(r) If(r.Category, "").Trim()).
                    Where(Function(c) Not String.IsNullOrWhiteSpace(c)).
                    Distinct(StringComparer.OrdinalIgnoreCase).
                    OrderBy(Function(c) c, StringComparer.OrdinalIgnoreCase).
                    ToList()

                cmbCategory.Items.Clear()
                cmbCategory.Items.Add("すべて")
                For Each c In cats
                    cmbCategory.Items.Add(c)
                Next
                Dim cIdx As Integer = cmbCategory.Items.IndexOf(prevCat)
                cmbCategory.SelectedIndex = If(cIdx >= 0, cIdx, 0)
            Finally
                _suppressFilterEvents = False
            End Try
        End Sub

        ''' <summary>
        ''' 年について対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractYear(shootDate As String) As String
            If String.IsNullOrWhiteSpace(shootDate) Then Return ""
            Dim m As Match = Regex.Match(shootDate, "(\d{4})")
            Return If(m.Success, m.Groups(1).Value, "")
        End Function

        ''' <summary>
        ''' 撮影日・Sort・キーについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildDateSortKey(shootDate As String) As String
            If String.IsNullOrWhiteSpace(shootDate) Then Return "00000000"
            Dim m As Match = Regex.Match(shootDate, "(\d{4})[^\d]?(\d{1,2})[^\d]?(\d{1,2})")
            If m.Success Then
                Dim mo As Integer
                Dim dy As Integer
                If Integer.TryParse(m.Groups(2).Value, mo) AndAlso Integer.TryParse(m.Groups(3).Value, dy) Then
                    Return String.Format("{0}{1:00}{2:00}", m.Groups(1).Value, mo, dy)
                End If
            End If
            Return shootDate.Trim()
        End Function

        ''' <summary>
        ''' 行・Values・23（Picolinリンク含む）について必要なデータ構造または文字列を組み立てる（Excel台帳と連携）。
        ''' </summary>
        Private Shared Function BuildRowValues22(r As LedgerRow) As String()
            Dim base22 As String() = r.ToArray22()
            Dim arr(22) As String
            For i As Integer = 0 To 11
                arr(i) = base22(i)
            Next
            arr(12) = If(r.PicolinLink, "")
            For i As Integer = 12 To 18
                arr(i + 1) = base22(i)
            Next
            arr(20) = ExcelLedgerService.JoinBaseAndRel(r.ImportBaseFolder, r.RelativePath)
            arr(21) = ExcelLedgerService.JoinBaseAndRel(r.DevBaseFolder, r.RelativePath)
            arr(22) = ExcelLedgerService.JoinBaseAndRel(r.RawBaseFolder, r.RelativePath)
            Return arr
        End Function

        ''' <summary>
        ''' フィルタ・Rebuild・フォルダツリーについて設定や変更内容を反映・適用する（SQLite DB へアクセス・エラー時はログ記録）。
        ''' </summary>
        Private Sub ApplyFilterAndRebuildTree(Optional preserveKey As String = "")
            Dim kwRaw As String = If(txtSearch.Text, "").Trim()
            Dim kwTokens As String() = If(String.IsNullOrWhiteSpace(kwRaw),
                                          Array.Empty(Of String)(),
                                          kwRaw.Split(New Char() {" "c, "　"c}, StringSplitOptions.RemoveEmptyEntries))
            Dim selYear As String = If(cmbYear.SelectedItem IsNot Nothing, cmbYear.SelectedItem.ToString(), "すべて")
            Dim selCat As String = If(cmbCategory.SelectedItem IsNot Nothing, cmbCategory.SelectedItem.ToString(), "すべて")
            Dim selSent As String = If(cmbSent.SelectedItem IsNot Nothing, cmbSent.SelectedItem.ToString(), "すべて")
            Dim selLink As String = If(cmbLinkFilter.SelectedItem IsNot Nothing, cmbLinkFilter.SelectedItem.ToString(), "すべて")
            Dim dateFromKey As String = If(dtpDateFrom.Checked, dtpDateFrom.Value.ToString("yyyy_MM_dd"), "")
            Dim dateToKey As String = If(dtpDateTo.Checked, dtpDateTo.Value.ToString("yyyy_MM_dd"), "")

            Dim matched As List(Of LedgerRow) = Nothing
            If Not _useCustomExcel Then
                Try
                    Dim dbFilter As New DbLedgerSearchFilter() With {
                        .Keyword = kwRaw,
                        .Year = selYear,
                        .Category = selCat,
                        .SentStatus = selSent,
                        .LinkFilter = selLink,
                        .DateFrom = dateFromKey,
                        .DateTo = dateToKey
                    }
                    matched = SqliteDbService.QueryLedgerRows(_cfg, dbFilter)
                Catch ex As Exception
                    AppLogger.WriteError("LedgerViewerForm", ex, "QueryLedgerRows fallback")
                    matched = Nothing
                End Try
            End If

            If matched Is Nothing Then
                matched = New List(Of LedgerRow)()
                Dim fromSort As String = If(Not String.IsNullOrWhiteSpace(dateFromKey), BuildDateSortKey(dateFromKey), "")
                Dim toSort As String = If(Not String.IsNullOrWhiteSpace(dateToKey), BuildDateSortKey(dateToKey), "")

                For Each r In _allRows
                    If selYear <> "すべて" AndAlso Not String.Equals(ExtractYear(r.ShootDate), selYear, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    If selCat <> "すべて" AndAlso Not String.Equals(If(r.Category, "").Trim(), selCat, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    Dim sentText As String = If(String.IsNullOrWhiteSpace(r.SentStatus), "未送付", r.SentStatus.Trim())
                    If selSent <> "すべて" AndAlso Not String.Equals(sentText, selSent, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If

                    Dim rowSort As String = BuildDateSortKey(r.ShootDate)
                    If Not String.IsNullOrWhiteSpace(fromSort) AndAlso String.CompareOrdinal(rowSort, fromSort) < 0 Then
                        Continue For
                    End If
                    If Not String.IsNullOrWhiteSpace(toSort) AndAlso String.CompareOrdinal(rowSort, toSort) > 0 Then
                        Continue For
                    End If

                    Dim hasMega As Boolean = Not String.IsNullOrWhiteSpace(r.MegaLink)
                    Dim hasGiga As Boolean = Not String.IsNullOrWhiteSpace(r.GigaFileLink)
                    Dim hasPicolin As Boolean = Not String.IsNullOrWhiteSpace(r.PicolinLink)
                    Select Case selLink
                        Case "リンクあり"
                            If Not hasMega AndAlso Not hasGiga AndAlso Not hasPicolin Then Continue For
                        Case "MEGAあり"
                            If Not hasMega Then Continue For
                        Case "GigaFileあり"
                            If Not hasGiga Then Continue For
                        Case "Picolinあり"
                            If Not hasPicolin Then Continue For
                        Case "リンクなし"
                            If hasMega OrElse hasGiga OrElse hasPicolin Then Continue For
                    End Select

                    If kwTokens.Length > 0 Then
                        Dim vals As String() = BuildRowValues22(r)
                        Dim joined As String = String.Join(" ", vals)
                        Dim allHit As Boolean = True
                        For Each tk In kwTokens
                            If joined.IndexOf(tk, StringComparison.OrdinalIgnoreCase) < 0 Then
                                allHit = False
                                Exit For
                            End If
                        Next
                        If Not allHit Then Continue For
                    End If

                    matched.Add(r)
                Next
            End If

            _filteredRows = matched
            Dim forceExpand As Boolean = (kwTokens.Length > 0)
            BuildTreeDisplayRows(forceExpand)
            RenderGrid(preserveKey)
        End Sub

        ''' <summary>
        ''' フォルダツリー・表示・Rowsについて必要なデータ構造または文字列を組み立てる（Excel台帳と連携）。
        ''' </summary>
        Private Sub BuildTreeDisplayRows(forceExpand As Boolean)
            _displayRows.Clear()
            _allGroupKeys.Clear()

            Dim sorted As List(Of LedgerRow) = _filteredRows.
                OrderByDescending(Function(r) BuildDateSortKey(r.ShootDate), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.EventName, "").Trim(), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) If(r.RelativePath, "").Trim(), StringComparer.OrdinalIgnoreCase).
                ThenBy(Function(r) ParseIntSafe(r.PersonIndex)).
                ThenBy(Function(r) If(r.ModelName, "").Trim(), StringComparer.OrdinalIgnoreCase).
                ToList()

            Dim dateGroups = sorted.GroupBy(Function(r) If(String.IsNullOrWhiteSpace(r.ShootDate), "（撮影日未設定）", r.ShootDate.Trim()), StringComparer.OrdinalIgnoreCase)

            For Each dg In dateGroups
                Dim dateLabel As String = dg.Key
                Dim dateRows As List(Of LedgerRow) = dg.ToList()

                ' 単一レコードの日付は親ノードを作らずフラット表示
                If dateRows.Count = 1 Then
                    Dim singleRow As LedgerRow = dateRows(0)
                    Dim cells As String() = BuildRowValues22(singleRow)
                    cells(0) = dateLabel
                    _displayRows.Add(New TreeDisplayRow() With {
                        .Kind = TreeRowKind.DataRow,
                        .NodeKey = "R|" & singleRow.GetUniqueKey(),
                        .Depth = 0,
                        .Cells = cells,
                        .Data = singleRow
                    })
                    Continue For
                End If

                Dim eventGroups = dateRows.
                    GroupBy(Function(r) If(String.IsNullOrWhiteSpace(r.EventName), "（イベント未設定）", r.EventName.Trim()), StringComparer.OrdinalIgnoreCase).
                    ToList()

                Dim dateNodeKey As String = "D|" & dateLabel
                _allGroupKeys.Add(dateNodeKey)
                Dim isDateExpanded As Boolean = forceExpand OrElse Not _collapsedKeys.Contains(dateNodeKey)
                Dim dateToggle As String = If(isDateExpanded, "▼", "▶")
                Dim dateSentCount As Integer = Enumerable.Count(dateRows, Function(x) String.Equals(If(x.SentStatus, "").Trim(), "送付済み", StringComparison.OrdinalIgnoreCase))

                If eventGroups.Count = 1 Then
                    ' 同日・単一イベント・複数人 → 日付＋イベントを1段の親行として表示
                    Dim singleEvName As String = eventGroups(0).Key
                    Dim uniformCat As String = ResolveUniformText(dateRows.Select(Function(x) x.Category))
                    Dim grpCells As String() = CreateEmpty22()
                    grpCells(0) = String.Format("{0} {1} ({2}名)", dateToggle, dateLabel, dateRows.Count)
                    grpCells(1) = uniformCat
                    grpCells(2) = singleEvName
                    grpCells(4) = String.Format("計 {0}名", dateRows.Count)
                    grpCells(8) = String.Format("送付済 {0}/{1}", dateSentCount, dateRows.Count)

                    _displayRows.Add(New TreeDisplayRow() With {
                        .Kind = TreeRowKind.DateGroup,
                        .NodeKey = dateNodeKey,
                        .Depth = 0,
                        .ChildCount = dateRows.Count,
                        .EventCount = 1,
                        .SentCount = dateSentCount,
                        .SummaryTitle = String.Format("{0} — {1}（{2}名 / 送付済 {3}件）", dateLabel, singleEvName, dateRows.Count, dateSentCount),
                        .Cells = grpCells
                    })

                    If isDateExpanded Then
                        For idx As Integer = 0 To dateRows.Count - 1
                            Dim pr As LedgerRow = dateRows(idx)
                            Dim branch As String = If(idx = dateRows.Count - 1, "  └─ ", "  ├─ ")
                            Dim cells As String() = BuildRowValues22(pr)
                            cells(0) = branch & ExcelLedgerService.ResolveTreeFolderLabel(pr, dateLabel)
                            _displayRows.Add(New TreeDisplayRow() With {
                                .Kind = TreeRowKind.DataRow,
                                .NodeKey = "R|" & pr.GetUniqueKey() & "|" & idx.ToString(),
                                .Depth = 1,
                                .Cells = cells,
                                .Data = pr
                            })
                        Next
                    End If
                Else
                    ' 同日・複数イベント → 日付親行 → 各イベント行（複数人ならさらに人物行を展開）
                    Dim uniformCat As String = ResolveUniformText(dateRows.Select(Function(x) x.Category))
                    Dim dateCells As String() = CreateEmpty22()
                    dateCells(0) = String.Format("{0} {1} ({2}イベント / {3}名)", dateToggle, dateLabel, eventGroups.Count, dateRows.Count)
                    dateCells(1) = uniformCat
                    dateCells(2) = String.Format("複数イベント ({0}件)", eventGroups.Count)
                    dateCells(4) = String.Format("計 {0}名", dateRows.Count)
                    dateCells(8) = String.Format("送付済 {0}/{1}", dateSentCount, dateRows.Count)

                    _displayRows.Add(New TreeDisplayRow() With {
                        .Kind = TreeRowKind.DateGroup,
                        .NodeKey = dateNodeKey,
                        .Depth = 0,
                        .ChildCount = dateRows.Count,
                        .EventCount = eventGroups.Count,
                        .SentCount = dateSentCount,
                        .SummaryTitle = String.Format("{0}（{1}イベント / 計{2}名 / 送付済 {3}件）", dateLabel, eventGroups.Count, dateRows.Count, dateSentCount),
                        .Cells = dateCells
                    })

                    If isDateExpanded Then
                        For evIdx As Integer = 0 To eventGroups.Count - 1
                            Dim evGrp = eventGroups(evIdx)
                            Dim evName As String = evGrp.Key
                            Dim evRows As List(Of LedgerRow) = evGrp.ToList()
                            Dim isLastEv As Boolean = (evIdx = eventGroups.Count - 1)
                            Dim evBranch As String = If(isLastEv, "  └─ ", "  ├─ ")

                            If evRows.Count = 1 Then
                                ' 1名のみのイベントはイベント階層を1段に統合し全22列を直接表示
                                Dim onlyRow As LedgerRow = evRows(0)
                                Dim cells As String() = BuildRowValues22(onlyRow)
                                cells(0) = evBranch & ExcelLedgerService.ResolveTreeFolderLabel(onlyRow, dateLabel)
                                _displayRows.Add(New TreeDisplayRow() With {
                                    .Kind = TreeRowKind.DataRow,
                                    .NodeKey = "R|" & onlyRow.GetUniqueKey() & "|e" & evIdx.ToString(),
                                    .Depth = 1,
                                    .Cells = cells,
                                    .Data = onlyRow
                                })
                            Else
                                Dim evNodeKey As String = "E|" & dateLabel & "|" & evName
                                _allGroupKeys.Add(evNodeKey)
                                Dim isEvExpanded As Boolean = forceExpand OrElse Not _collapsedKeys.Contains(evNodeKey)
                                Dim evToggle As String = If(isEvExpanded, "▼", "▶")
                                Dim evSentCount As Integer = Enumerable.Count(evRows, Function(x) String.Equals(If(x.SentStatus, "").Trim(), "送付済み", StringComparison.OrdinalIgnoreCase))

                                Dim evCells As String() = CreateEmpty22()
                                evCells(0) = String.Format("{0}{1} {2} ({3}名)", evBranch, evToggle, evName, evRows.Count)
                                evCells(1) = ResolveUniformText(evRows.Select(Function(x) x.Category))
                                evCells(2) = evName
                                evCells(4) = String.Format("計 {0}名", evRows.Count)
                                evCells(8) = String.Format("送付済 {0}/{1}", evSentCount, evRows.Count)

                                _displayRows.Add(New TreeDisplayRow() With {
                                    .Kind = TreeRowKind.EventGroup,
                                    .NodeKey = evNodeKey,
                                    .Depth = 1,
                                    .ChildCount = evRows.Count,
                                    .EventCount = 1,
                                    .SentCount = evSentCount,
                                    .SummaryTitle = String.Format("{0} / {1}（{2}名 / 送付済 {3}件）", dateLabel, evName, evRows.Count, evSentCount),
                                    .Cells = evCells
                                })

                                If isEvExpanded Then
                                    Dim pipePrefix As String = If(isLastEv, "      ", "  │   ")
                                    For pIdx As Integer = 0 To evRows.Count - 1
                                        Dim pr As LedgerRow = evRows(pIdx)
                                        Dim pBranch As String = If(pIdx = evRows.Count - 1, "└─ ", "├─ ")
                                        Dim cells As String() = BuildRowValues22(pr)
                                        cells(0) = pipePrefix & pBranch & ExcelLedgerService.ResolveTreeFolderLabel(pr, dateLabel)
                                        _displayRows.Add(New TreeDisplayRow() With {
                                            .Kind = TreeRowKind.DataRow,
                                            .NodeKey = "R|" & pr.GetUniqueKey() & "|e" & evIdx.ToString() & "|p" & pIdx.ToString(),
                                            .Depth = 2,
                                            .Cells = cells,
                                            .Data = pr
                                        })
                                    Next
                                End If
                            End If
                        Next
                    End If
                End If
            Next
        End Sub

        ''' <summary>
        ''' 一覧グリッドについて画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderGrid(Optional preserveKey As String = "")
            Dim firstVisibleRow As Integer = If(dgvLedger.FirstDisplayedScrollingRowIndex >= 0, dgvLedger.FirstDisplayedScrollingRowIndex, 0)
            Dim firstVisibleCol As Integer = If(dgvLedger.FirstDisplayedScrollingColumnIndex >= 0, dgvLedger.FirstDisplayedScrollingColumnIndex, 0)

            dgvLedger.SuspendLayout()
            Try
                dgvLedger.Rows.Clear()
                Dim targetSelectIdx As Integer = -1

                If _boldFont Is Nothing Then
                    Try
                        _boldFont = New Font("Yu Gothic UI", 8.75!, FontStyle.Bold, GraphicsUnit.Point)
                    Catch
                        _boldFont = Nothing
                    End Try
                End If
                Dim dateGroupBg As Color = Color.FromArgb(226, 232, 240)
                Dim eventGroupBg As Color = Color.FromArgb(241, 245, 249)
                Dim altDataBg As Color = Color.FromArgb(250, 252, 255)

                For i As Integer = 0 To _displayRows.Count - 1
                    Dim dr As TreeDisplayRow = _displayRows(i)
                    Dim rowIdx As Integer = dgvLedger.Rows.Add(dr.Cells)
                    Dim gridRow As DataGridViewRow = dgvLedger.Rows(rowIdx)
                    gridRow.Tag = dr

                    If dr.Kind = TreeRowKind.DateGroup Then
                        gridRow.DefaultCellStyle.BackColor = dateGroupBg
                        gridRow.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42)
                        If _boldFont IsNot Nothing Then gridRow.DefaultCellStyle.Font = _boldFont
                    ElseIf dr.Kind = TreeRowKind.EventGroup Then
                        gridRow.DefaultCellStyle.BackColor = eventGroupBg
                        gridRow.DefaultCellStyle.ForeColor = Color.FromArgb(30, 64, 175)
                        If _boldFont IsNot Nothing Then gridRow.DefaultCellStyle.Font = _boldFont
                    Else
                        If (i Mod 2) = 1 Then
                            gridRow.DefaultCellStyle.BackColor = altDataBg
                        End If
                        Dim sentVal As String = If(dr.Cells(8), "").Trim()
                        If String.Equals(sentVal, "送付済み", StringComparison.OrdinalIgnoreCase) Then
                            gridRow.Cells(8).Style.ForeColor = Color.FromArgb(15, 118, 110)
                            If _boldFont IsNot Nothing Then gridRow.Cells(8).Style.Font = _boldFont
                        Else
                            gridRow.Cells(8).Style.ForeColor = Color.FromArgb(180, 83, 9)
                        End If
                    End If

                    If Not String.IsNullOrWhiteSpace(preserveKey) AndAlso String.Equals(dr.NodeKey, preserveKey, StringComparison.OrdinalIgnoreCase) Then
                        targetSelectIdx = rowIdx
                    End If
                Next

                If dgvLedger.Rows.Count > 0 Then
                    Dim selIdx As Integer = If(targetSelectIdx >= 0, targetSelectIdx, 0)
                    dgvLedger.ClearSelection()
                    dgvLedger.Rows(selIdx).Selected = True
                    dgvLedger.CurrentCell = dgvLedger.Rows(selIdx).Cells(0)
                    If firstVisibleRow < dgvLedger.Rows.Count Then
                        Try
                            dgvLedger.FirstDisplayedScrollingRowIndex = firstVisibleRow
                        Catch
                        End Try
                    End If
                    If firstVisibleCol > 0 AndAlso firstVisibleCol < dgvLedger.Columns.Count Then
                        Try
                            dgvLedger.FirstDisplayedScrollingColumnIndex = firstVisibleCol
                        Catch
                        End Try
                    End If
                End If
            Finally
                dgvLedger.ResumeLayout()
            End Try

            Dim totalDates As Integer = _allRows.Select(Function(r) If(r.ShootDate, "").Trim()).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            Dim shownDates As Integer = _filteredRows.Select(Function(r) If(r.ShootDate, "").Trim()).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            lblCountSummary.Text = String.Format("表示: {0}件（{1}日付） / 全{2}件（{3}日付）", _filteredRows.Count, shownDates, _allRows.Count, totalDates)
            UpdateDetailAndActions()
        End Sub

        ''' <summary>
        ''' 空・22について新規に生成する。
        ''' </summary>
        Private Shared Function CreateEmpty22() As String()
            Dim arr(22) As String
            For i As Integer = 0 To 22
                arr(i) = ""
            Next
            Return arr
        End Function

        ''' <summary>
        ''' Uniform・文字列について対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveUniformText(values As IEnumerable(Of String)) As String
            Dim nonEmpty As List(Of String) = values.
                Select(Function(v) If(v, "").Trim()).
                Where(Function(v) Not String.IsNullOrWhiteSpace(v)).
                Distinct(StringComparer.OrdinalIgnoreCase).
                ToList()
            If nonEmpty.Count = 1 Then Return nonEmpty(0)
            If nonEmpty.Count > 1 Then Return String.Join(" / ", nonEmpty.Take(3))
            Return ""
        End Function

        ''' <summary>
        ''' 整数・安全について文字列やデータを解析して構造化する。
        ''' </summary>
        Private Shared Function ParseIntSafe(raw As String) As Integer
            Dim v As Integer
            If Integer.TryParse(If(raw, "").Trim(), v) Then Return v
            Return 9999
        End Function

        ''' <summary>
        ''' 選択中項目・表示・行について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedDisplayRow() As TreeDisplayRow
            If dgvLedger.CurrentRow Is Nothing Then Return Nothing
            Return TryCast(dgvLedger.CurrentRow.Tag, TreeDisplayRow)
        End Function

        ''' <summary>
        ''' ツリーノードについて有効/無効または表示状態を反転切替する。
        ''' </summary>
        Private Sub ToggleNode(dr As TreeDisplayRow)
            If dr Is Nothing OrElse dr.Kind = TreeRowKind.DataRow Then Return
            If _collapsedKeys.Contains(dr.NodeKey) Then
                _collapsedKeys.Remove(dr.NodeKey)
            Else
                _collapsedKeys.Add(dr.NodeKey)
            End If
            Dim forceExpand As Boolean = Not String.IsNullOrWhiteSpace(txtSearch.Text)
            If forceExpand Then
                lblStatus.Text = "キーワード検索中はヒット行を自動展開表示しています（条件クリアで折りたたみ可能）。"
                Return
            End If
            BuildTreeDisplayRows(False)
            RenderGrid(dr.NodeKey)
        End Sub

        ''' <summary>
        ''' 詳細・Actionsについて状態を最新の内容へ更新する（Excel台帳と連携）。
        ''' </summary>
        Private Sub UpdateDetailAndActions()
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            dgvDetailLeft.Rows.Clear()
            dgvDetailRight.Rows.Clear()

            If dr Is Nothing Then
                lblDetailHeader.Text = "選択行の全23項目詳細（データ行を選択すると詳細と操作が表示されます）"
                SetDataActionButtons(Nothing)
                Return
            End If

            If dr.Kind <> TreeRowKind.DataRow OrElse dr.Data Is Nothing Then
                lblDetailHeader.Text = "グループサマリー: " & dr.SummaryTitle & "（ダブルクリックまたは先頭列クリックで展開/折りたたみ）"
                dgvDetailLeft.Rows.Add("種別", If(dr.Kind = TreeRowKind.DateGroup, "日付グループ", "イベントグループ"))
                dgvDetailLeft.Rows.Add("サマリー", dr.SummaryTitle)
                dgvDetailLeft.Rows.Add("配下レコード数", dr.ChildCount.ToString() & " 件")
                dgvDetailLeft.Rows.Add("イベント数", dr.EventCount.ToString() & " 件")
                dgvDetailLeft.Rows.Add("送付済み件数", String.Format("{0} / {1} 件", dr.SentCount, dr.ChildCount))
                SetDataActionButtons(Nothing)
                btnCopyCell.Enabled = (dgvLedger.CurrentCell IsNot Nothing)
                btnCopyRow.Enabled = True
                Return
            End If

            Dim row As LedgerRow = dr.Data
            Dim vals As String() = BuildRowValues22(row)
            lblDetailHeader.Text = String.Format("選択行の全23項目詳細: {0} / {1} / {2}（項目ダブルクリックで値コピー）",
                                                 If(String.IsNullOrWhiteSpace(row.ShootDate), "日付なし", row.ShootDate),
                                                 If(String.IsNullOrWhiteSpace(row.EventName), "イベントなし", row.EventName),
                                                 If(String.IsNullOrWhiteSpace(row.ModelName), "モデル名なし", row.ModelName))

            ' 左側: 項目 1〜12（撮影日〜ギガファイル便リンク）
            For idx As Integer = 0 To 11
                dgvDetailLeft.Rows.Add(_viewerHeaders(idx), vals(idx))
            Next
            ' 右側: 項目 13〜23（Picolinリンク〜RAWリンク）
            For idx As Integer = 12 To 22
                dgvDetailRight.Rows.Add(_viewerHeaders(idx), vals(idx))
            Next

            SetDataActionButtons(row)
        End Sub

        ''' <summary>
        ''' Data・アクション・Buttonsについて対象の値を設定する（Excel台帳と連携）。
        ''' </summary>
        Private Sub SetDataActionButtons(row As LedgerRow)
            Dim hasRow As Boolean = (row IsNot Nothing)
            Dim devFull As String = If(hasRow, ExcelLedgerService.JoinBaseAndRel(row.DevBaseFolder, row.RelativePath), "")
            Dim impFull As String = If(hasRow, ExcelLedgerService.JoinBaseAndRel(row.ImportBaseFolder, row.RelativePath), "")
            Dim rawFull As String = If(hasRow, ExcelLedgerService.JoinBaseAndRel(row.RawBaseFolder, row.RelativePath), "")

            Dim hasDev As Boolean = Not String.IsNullOrWhiteSpace(devFull) AndAlso Directory.Exists(devFull)
            Dim hasImp As Boolean = Not String.IsNullOrWhiteSpace(impFull) AndAlso Directory.Exists(impFull)
            Dim hasRaw As Boolean = Not String.IsNullOrWhiteSpace(rawFull) AndAlso Directory.Exists(rawFull)

            Dim xUrl As String = If(hasRow, ResolveXUrl(row), "")
            Dim megaUrl As String = If(hasRow, If(row.MegaLink, "").Trim(), "")
            Dim gigaUrl As String = If(hasRow, If(row.GigaFileLink, "").Trim(), "")
            Dim picolinUrl As String = If(hasRow, If(row.PicolinLink, "").Trim(), "")

            Dim hasXUrl As Boolean = IsSafeWebUrl(xUrl)
            Dim hasMegaUrl As Boolean = IsSafeWebUrl(ResolveFirstSafeWebUrl(megaUrl))
            Dim hasGigaUrl As Boolean = IsSafeWebUrl(ResolveFirstSafeWebUrl(gigaUrl))
            Dim hasPicolinUrl As Boolean = IsSafeWebUrl(ResolveFirstSafeWebUrl(picolinUrl))
            Dim hasAnyFolder As Boolean = (hasDev OrElse hasImp OrElse hasRaw)

            btnOpenDev.Enabled = hasDev
            btnOpenImport.Enabled = hasImp
            btnOpenRaw.Enabled = hasRaw
            btnOpenX.Enabled = hasXUrl
            btnCopyX.Enabled = (hasRow AndAlso (Not String.IsNullOrWhiteSpace(xUrl) OrElse Not String.IsNullOrWhiteSpace(row.XAccount)))
            btnOpenMega.Enabled = hasMegaUrl
            btnCopyMega.Enabled = (hasRow AndAlso Not String.IsNullOrWhiteSpace(megaUrl))
            btnOpenGiga.Enabled = hasGigaUrl
            btnCopyGiga.Enabled = (hasRow AndAlso Not String.IsNullOrWhiteSpace(gigaUrl))
            btnOpenPicolin.Enabled = hasPicolinUrl
            btnCopyPicolin.Enabled = (hasRow AndAlso Not String.IsNullOrWhiteSpace(picolinUrl))
            btnLaunchEditor.Enabled = hasAnyFolder
            btnLaunchComposer.Enabled = hasAnyFolder
            btnLaunchWorkflow.Enabled = hasAnyFolder
            btnCopyCell.Enabled = (dgvLedger.CurrentCell IsNot Nothing)
            btnCopyRow.Enabled = hasRow

            mnuOpenDev.Enabled = hasDev
            mnuOpenImport.Enabled = hasImp
            mnuOpenRaw.Enabled = hasRaw
            mnuOpenX.Enabled = hasXUrl
            mnuOpenMega.Enabled = hasMegaUrl
            mnuOpenGiga.Enabled = hasGigaUrl
            mnuOpenPicolin.Enabled = hasPicolinUrl
            mnuLaunchEditor.Enabled = hasAnyFolder
            mnuLaunchComposer.Enabled = hasAnyFolder
            mnuLaunchWorkflow.Enabled = hasAnyFolder
        End Sub

        ''' <summary>
        ''' 複数行・スペース区切りで複数URLが入っている場合でも先頭の有効な http/https URL を抽出する。
        ''' </summary>
        Private Shared Function ResolveFirstSafeWebUrl(rawText As String) As String
            If String.IsNullOrWhiteSpace(rawText) Then Return ""
            Dim trimmed As String = rawText.Trim()
            If IsSafeWebUrl(trimmed) Then Return trimmed
            Dim parts As String() = trimmed.Split(New Char() {ControlChars.Cr, ControlChars.Lf, " "c, ControlChars.Tab, "　"c}, StringSplitOptions.RemoveEmptyEntries)
            For Each p In parts
                Dim cand As String = p.Trim()
                If IsSafeWebUrl(cand) Then Return cand
            Next
            Return trimmed
        End Function

        ''' <summary>
        ''' X（旧Twitter）・URLについて対象パスや設定値を解決する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function ResolveXUrl(row As LedgerRow) As String
            If row Is Nothing Then Return ""
            If Not String.IsNullOrWhiteSpace(row.XUrl) Then Return row.XUrl.Trim()
            If Not String.IsNullOrWhiteSpace(row.XAccount) Then Return PhotoInfoService.BuildXUrl(row.XAccount)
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
                MessageBox.Show(Me, label & " の起動に失敗しました:" & Environment.NewLine & ex.Message, "起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' フォルダについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub OpenFolder(folderPath As String, label As String)
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then
                MessageBox.Show(Me, label & " が見つかりません:" & Environment.NewLine & folderPath, "フォルダ未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & folderPath & """") With {.UseShellExecute = True})
                lblStatus.Text = label & " を開きました: " & folderPath
            Catch ex As Exception
                MessageBox.Show(Me, label & " を開けませんでした:" & Environment.NewLine & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' 文字列・Feedbackについてデータまたはファイルをコピーする（クリップボード操作を行う）。
        ''' </summary>
        Private Sub CopyTextWithFeedback(text As String, label As String)
            If String.IsNullOrEmpty(text) Then
                lblStatus.Text = label & " は空のためコピーしませんでした。"
                Return
            End If
            Try
                Clipboard.SetText(text)
                lblStatus.Text = "コピーしました: " & label
            Catch ex As Exception
                lblStatus.Text = "クリップボードへのコピーに失敗しました: " & ex.Message
            End Try
        End Sub

        ''' <summary>
        ''' Preferred・フォルダについて対象パスや設定値を解決する（Excel台帳と連携）。
        ''' </summary>
        Private Function ResolvePreferredFolder(row As LedgerRow) As String
            If row Is Nothing Then Return ""
            Dim devFull As String = ExcelLedgerService.JoinBaseAndRel(row.DevBaseFolder, row.RelativePath)
            If Not String.IsNullOrWhiteSpace(devFull) AndAlso Directory.Exists(devFull) Then Return devFull
            Dim impFull As String = ExcelLedgerService.JoinBaseAndRel(row.ImportBaseFolder, row.RelativePath)
            If Not String.IsNullOrWhiteSpace(impFull) AndAlso Directory.Exists(impFull) Then Return impFull
            Dim rawFull As String = ExcelLedgerService.JoinBaseAndRel(row.RawBaseFolder, row.RelativePath)
            If Not String.IsNullOrWhiteSpace(rawFull) AndAlso Directory.Exists(rawFull) Then Return rawFull
            Return ""
        End Function

        ''' <summary>
        ''' 撮影日・フォルダ・ワークフローについて対象パスや設定値を解決する。
        ''' </summary>
        Private Function ResolveDateFolderForWorkflow(row As LedgerRow) As String
            Dim preferred As String = ResolvePreferredFolder(row)
            If String.IsNullOrWhiteSpace(preferred) Then Return ""
            Dim leaf As String = Path.GetFileName(preferred.TrimEnd("\"c, "/"c))
            If ConfigService.IsDateFolderName(leaf) Then Return preferred
            Dim parentDir As String = Path.GetDirectoryName(preferred.TrimEnd("\"c, "/"c))
            If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Directory.Exists(parentDir) Then
                Dim parentLeaf As String = Path.GetFileName(parentDir)
                If ConfigService.IsDateFolderName(parentLeaf) Then Return parentDir
            End If
            Return preferred
        End Function

        ' ====================================================================
        ' UI イベントハンドラ
        ' ====================================================================
        ''' <summary>
        ''' 検索（txtSearch）の入力テキスト変更時イベントを処理する。
        ''' </summary>
        Private Sub FilterControl_Changed(sender As Object, e As EventArgs) Handles txtSearch.TextChanged, cmbYear.SelectedIndexChanged, cmbCategory.SelectedIndexChanged, cmbSent.SelectedIndexChanged, cmbLinkFilter.SelectedIndexChanged, dtpDateFrom.ValueChanged, dtpDateTo.ValueChanged
            If _suppressFilterEvents Then Return
            ApplyFilterAndRebuildTree()
        End Sub

        ''' <summary>
        ''' Clear・フィルタ（btnClearFilter）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearFilter_Click(sender As Object, e As EventArgs) Handles btnClearFilter.Click
            _suppressFilterEvents = True
            Try
                txtSearch.Text = ""
                If cmbYear.Items.Count > 0 Then cmbYear.SelectedIndex = 0
                If cmbCategory.Items.Count > 0 Then cmbCategory.SelectedIndex = 0
                If cmbSent.Items.Count > 0 Then cmbSent.SelectedIndex = 0
                If cmbLinkFilter.Items.Count > 0 Then cmbLinkFilter.SelectedIndex = 0
                dtpDateFrom.Checked = False
                dtpDateTo.Checked = False
            Finally
                _suppressFilterEvents = False
            End Try
            ApplyFilterAndRebuildTree()
        End Sub

        ''' <summary>
        ''' Expand・全体（btnExpandAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnExpandAll_Click(sender As Object, e As EventArgs) Handles btnExpandAll.Click
            Dim cur As TreeDisplayRow = GetSelectedDisplayRow()
            _collapsedKeys.Clear()
            BuildTreeDisplayRows(False)
            RenderGrid(If(cur IsNot Nothing, cur.NodeKey, ""))
            lblStatus.Text = "すべてのツリーノードを展開しました。"
        End Sub

        ''' <summary>
        ''' Collapse・全体（btnCollapseAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCollapseAll_Click(sender As Object, e As EventArgs) Handles btnCollapseAll.Click
            If Not String.IsNullOrWhiteSpace(txtSearch.Text) Then
                lblStatus.Text = "キーワード検索中はヒット行表示のため折りたたみを無効にしています。"
                Return
            End If
            Dim cur As TreeDisplayRow = GetSelectedDisplayRow()
            _collapsedKeys.Clear()
            For Each k In _allGroupKeys
                _collapsedKeys.Add(k)
            Next
            BuildTreeDisplayRows(False)
            RenderGrid(If(cur IsNot Nothing, cur.NodeKey, ""))
            lblStatus.Text = "すべての複数日付・イベントノードを折りたたみました。"
        End Sub

        ''' <summary>
        ''' Reload（btnReload）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnReload_Click(sender As Object, e As EventArgs) Handles btnReload.Click
            Dim cur As TreeDisplayRow = GetSelectedDisplayRow()
            Await ReloadLedgerAsync(If(cur IsNot Nothing, cur.NodeKey, ""))
        End Sub

        ''' <summary>
        ''' Open・モデル（被写体）・管理（btnOpenModelManager）のクリック時イベントを処理する（ModelManagerForm を開く）。
        ''' </summary>
        Private Async Sub btnOpenModelManager_Click(sender As Object, e As EventArgs) Handles btnOpenModelManager.Click
            Using dlg As New ModelManagerForm(_cfg)
                dlg.ShowDialog(Me)
            End Using
            Dim cur As TreeDisplayRow = GetSelectedDisplayRow()
            Await ReloadLedgerAsync(If(cur IsNot Nothing, cur.NodeKey, ""))
        End Sub

        ''' <summary>
        ''' Use・SQLite DB・モード（btnUseDbMode）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnUseDbMode_Click(sender As Object, e As EventArgs) Handles btnUseDbMode.Click
            If Not _useCustomExcel Then Return
            _useCustomExcel = False
            _excelPath = If(_cfg IsNot Nothing, _cfg.ExcelPath, "")
            _collapsedKeys.Clear()
            Await ReloadLedgerAsync()
        End Sub

        ''' <summary>
        ''' Select・Excel台帳（btnSelectExcel）のクリック時イベントを処理する（OpenFileDialog を開く）。
        ''' </summary>
        Private Async Sub btnSelectExcel_Click(sender As Object, e As EventArgs) Handles btnSelectExcel.Click
            Using dlg As New OpenFileDialog()
                dlg.Title = "参照するExcel管理台帳 (.xlsx) を選択"
                dlg.Filter = "Excel ブック (*.xlsx)|*.xlsx|すべてのファイル (*.*)|*.*"
                If Not String.IsNullOrWhiteSpace(_excelPath) Then
                    Dim dir As String = Path.GetDirectoryName(_excelPath)
                    If Not String.IsNullOrWhiteSpace(dir) AndAlso Directory.Exists(dir) Then
                        dlg.InitialDirectory = dir
                    End If
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    _excelPath = dlg.FileName
                    _useCustomExcel = True
                    _collapsedKeys.Clear()
                    Await ReloadLedgerAsync()
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Open・Excel台帳・外部アプリ（btnOpenExcelExternal）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動・Excel台帳と連携）。
        ''' </summary>
        Private Sub btnOpenExcelExternal_Click(sender As Object, e As EventArgs) Handles btnOpenExcelExternal.Click
            If String.IsNullOrWhiteSpace(_excelPath) OrElse Not File.Exists(_excelPath) Then
                MessageBox.Show(Me, "Excel台帳ファイルが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim viewerPath As String = ExcelLedgerService.GetViewerCopyPath(_excelPath)
            If Not String.IsNullOrWhiteSpace(viewerPath) Then
                ExcelLedgerService.SyncViewerCopy(_excelPath)
            End If
            Dim openTarget As String = If(Not String.IsNullOrWhiteSpace(viewerPath) AndAlso File.Exists(viewerPath), viewerPath, _excelPath)
            Process.Start(New ProcessStartInfo(openTarget) With {.UseShellExecute = True})
            lblStatus.Text = "閲覧用Excelを開きました: " & Path.GetFileName(openTarget)
        End Sub

        ''' <summary>
        ''' 管理台帳（dgvLedger）の選択行変更時イベントを処理する。
        ''' </summary>
        Private Sub dgvLedger_SelectionChanged(sender As Object, e As EventArgs) Handles dgvLedger.SelectionChanged
            UpdateDetailAndActions()
        End Sub

        ''' <summary>
        ''' 管理台帳（dgvLedger）のセルクリック時イベントを処理する。
        ''' </summary>
        Private Sub dgvLedger_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvLedger.CellClick
            If e.RowIndex < 0 OrElse e.ColumnIndex <> 0 Then Return
            Dim dr As TreeDisplayRow = TryCast(dgvLedger.Rows(e.RowIndex).Tag, TreeDisplayRow)
            If dr IsNot Nothing AndAlso dr.Kind <> TreeRowKind.DataRow Then
                ToggleNode(dr)
            End If
        End Sub

        ''' <summary>
        ''' 管理台帳（dgvLedger）のセルのダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub dgvLedger_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvLedger.CellDoubleClick
            If e.RowIndex < 0 Then Return
            Dim dr As TreeDisplayRow = TryCast(dgvLedger.Rows(e.RowIndex).Tag, TreeDisplayRow)
            If dr Is Nothing Then Return
            If dr.Kind <> TreeRowKind.DataRow Then
                ToggleNode(dr)
            ElseIf e.ColumnIndex >= 0 Then
                Dim val As String = GetCopyableCellText(dgvLedger.Rows(e.RowIndex), e.ColumnIndex)
                CopyTextWithFeedback(val, dgvLedger.Columns(e.ColumnIndex).HeaderText)
            End If
        End Sub

        ''' <summary>
        ''' dgv・管理台帳・セル・Mouse・下へに関する処理を実行する。
        ''' </summary>
        Private Sub dgvLedger_CellMouseDown(sender As Object, e As DataGridViewCellMouseEventArgs) Handles dgvLedger.CellMouseDown
            If e.Button = MouseButtons.Right AndAlso e.RowIndex >= 0 AndAlso e.ColumnIndex >= 0 Then
                dgvLedger.ClearSelection()
                dgvLedger.Rows(e.RowIndex).Selected = True
                dgvLedger.CurrentCell = dgvLedger.Rows(e.RowIndex).Cells(e.ColumnIndex)
                Dim dr As TreeDisplayRow = TryCast(dgvLedger.Rows(e.RowIndex).Tag, TreeDisplayRow)
                mnuToggleNode.Enabled = (dr IsNot Nothing AndAlso dr.Kind <> TreeRowKind.DataRow)
            End If
        End Sub

        ''' <summary>
        ''' 管理台帳（dgvLedger）のキー押下時イベントを処理する。
        ''' </summary>
        Private Sub dgvLedger_KeyDown(sender As Object, e As KeyEventArgs) Handles dgvLedger.KeyDown
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing Then Return
            If (e.KeyCode = Keys.Space OrElse e.KeyCode = Keys.Enter) AndAlso dr.Kind <> TreeRowKind.DataRow Then
                e.Handled = True
                ToggleNode(dr)
            ElseIf e.KeyCode = Keys.Left AndAlso dr.Kind <> TreeRowKind.DataRow AndAlso Not _collapsedKeys.Contains(dr.NodeKey) Then
                e.Handled = True
                ToggleNode(dr)
            ElseIf e.KeyCode = Keys.Right AndAlso dr.Kind <> TreeRowKind.DataRow AndAlso _collapsedKeys.Contains(dr.NodeKey) Then
                e.Handled = True
                ToggleNode(dr)
            End If
        End Sub

        ''' <summary>
        ''' LedgerViewerForm 画面でのキーボードショートカット操作を処理する。
        ''' </summary>
        Private Async Sub LedgerViewerForm_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.F5 Then
                e.Handled = True
                Dim cur As TreeDisplayRow = GetSelectedDisplayRow()
                Await ReloadLedgerAsync(If(cur IsNot Nothing, cur.NodeKey, ""))
            End If
        End Sub

        ''' <summary>
        ''' 詳細・左（dgvDetailLeft）のセルのダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub DetailGrid_CellDoubleClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvDetailLeft.CellDoubleClick, dgvDetailRight.CellDoubleClick
            If e.RowIndex < 0 Then Return
            Dim grid As DataGridView = TryCast(sender, DataGridView)
            If grid Is Nothing Then Return
            Dim keyName As String = If(grid.Rows(e.RowIndex).Cells(0).Value, "").ToString()
            Dim valText As String = If(grid.Rows(e.RowIndex).Cells(1).Value, "").ToString()
            CopyTextWithFeedback(valText, keyName)
        End Sub

        ''' <summary>
        ''' Toggle・ツリーノード（mnuToggleNode）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuToggleNode_Click(sender As Object, e As EventArgs) Handles mnuToggleNode.Click
            ToggleNode(GetSelectedDisplayRow())
        End Sub

        ''' <summary>
        ''' Open・現像後（btnOpenDev）のクリック時イベントを処理する（Excel台帳と連携）。
        ''' </summary>
        Private Sub btnOpenDev_Click(sender As Object, e As EventArgs) Handles btnOpenDev.Click, mnuOpenDev.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenFolder(ExcelLedgerService.JoinBaseAndRel(dr.Data.DevBaseFolder, dr.Data.RelativePath), "現像後フォルダ")
        End Sub

        ''' <summary>
        ''' Open・取込元（btnOpenImport）のクリック時イベントを処理する（Excel台帳と連携）。
        ''' </summary>
        Private Sub btnOpenImport_Click(sender As Object, e As EventArgs) Handles btnOpenImport.Click, mnuOpenImport.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenFolder(ExcelLedgerService.JoinBaseAndRel(dr.Data.ImportBaseFolder, dr.Data.RelativePath), "取込フォルダ")
        End Sub

        ''' <summary>
        ''' Open・RAW（btnOpenRaw）のクリック時イベントを処理する（Excel台帳と連携）。
        ''' </summary>
        Private Sub btnOpenRaw_Click(sender As Object, e As EventArgs) Handles btnOpenRaw.Click, mnuOpenRaw.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenFolder(ExcelLedgerService.JoinBaseAndRel(dr.Data.RawBaseFolder, dr.Data.RelativePath), "RAWフォルダ")
        End Sub

        ''' <summary>
        ''' Open・X（旧Twitter）（btnOpenX）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenX_Click(sender As Object, e As EventArgs) Handles btnOpenX.Click, mnuOpenX.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenWebUrl(ResolveXUrl(dr.Data), "X_URL")
        End Sub

        ''' <summary>
        ''' Copy・X（旧Twitter）（btnCopyX）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyX_Click(sender As Object, e As EventArgs) Handles btnCopyX.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            Dim url As String = ResolveXUrl(dr.Data)
            CopyTextWithFeedback(If(Not String.IsNullOrWhiteSpace(url), url, dr.Data.XAccount), "X情報")
        End Sub

        ''' <summary>
        ''' Open・MEGA（btnOpenMega）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenMega_Click(sender As Object, e As EventArgs) Handles btnOpenMega.Click, mnuOpenMega.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenWebUrl(ResolveFirstSafeWebUrl(dr.Data.MegaLink), "MEGAリンク")
        End Sub

        ''' <summary>
        ''' Copy・MEGA（btnCopyMega）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyMega_Click(sender As Object, e As EventArgs) Handles btnCopyMega.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            CopyTextWithFeedback(dr.Data.MegaLink, "MEGAリンク")
        End Sub

        ''' <summary>
        ''' Open・ギガファイル便（btnOpenGiga）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenGiga_Click(sender As Object, e As EventArgs) Handles btnOpenGiga.Click, mnuOpenGiga.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenWebUrl(ResolveFirstSafeWebUrl(dr.Data.GigaFileLink), "ギガファイル便リンク")
        End Sub

        ''' <summary>
        ''' Copy・ギガファイル便（btnCopyGiga）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyGiga_Click(sender As Object, e As EventArgs) Handles btnCopyGiga.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            CopyTextWithFeedback(dr.Data.GigaFileLink, "ギガファイル便リンク")
        End Sub

        ''' <summary>
        ''' Open・Picolin（btnOpenPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenPicolin_Click(sender As Object, e As EventArgs) Handles btnOpenPicolin.Click, mnuOpenPicolin.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            OpenWebUrl(ResolveFirstSafeWebUrl(dr.Data.PicolinLink), "Picolinリンク")
        End Sub

        ''' <summary>
        ''' Copy・Picolin（btnCopyPicolin）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyPicolin_Click(sender As Object, e As EventArgs) Handles btnCopyPicolin.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            CopyTextWithFeedback(dr.Data.PicolinLink, "Picolinリンク")
        End Sub

        ''' <summary>
        ''' Launch・エディタ（btnLaunchEditor）のクリック時イベントを処理する（PhotoInfoEditorForm を開く）。
        ''' </summary>
        Private Async Sub btnLaunchEditor_Click(sender As Object, e As EventArgs) Handles btnLaunchEditor.Click, mnuLaunchEditor.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            Dim targetDir As String = ResolvePreferredFolder(dr.Data)
            If String.IsNullOrWhiteSpace(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが存在しないため被写体プロパティ編集を開けません。", "フォルダ未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim personZeroIdx As Integer = Math.Max(0, ParseIntSafe(dr.Data.PersonIndex) - 1)
            If personZeroIdx > 50 Then personZeroIdx = 0
            Using dlg As New PhotoInfoEditorForm(targetDir, _cfg, personZeroIdx)
                dlg.ShowDialog(Me)
            End Using
            Await ReloadLedgerAsync(dr.NodeKey)
        End Sub

        ''' <summary>
        ''' Launch・送付メッセージ作成（btnLaunchComposer）のクリック時イベントを処理する（MessageComposerForm を開く）。
        ''' </summary>
        Private Async Sub btnLaunchComposer_Click(sender As Object, e As EventArgs) Handles btnLaunchComposer.Click, mnuLaunchComposer.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            Dim targetDir As String = ResolvePreferredFolder(dr.Data)
            If String.IsNullOrWhiteSpace(targetDir) Then
                MessageBox.Show(Me, "対象フォルダが存在しないため送付メッセージ作成を開けません。", "フォルダ未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim folders As New List(Of String)() From {targetDir}
            Using dlg As New MessageComposerForm(folders, _cfg)
                dlg.ShowDialog(Me)
            End Using
            Await ReloadLedgerAsync(dr.NodeKey)
        End Sub

        ''' <summary>
        ''' Launch・ワークフロー（btnLaunchWorkflow）のクリック時イベントを処理する（DailyWorkflowForm を開く）。
        ''' </summary>
        Private Async Sub btnLaunchWorkflow_Click(sender As Object, e As EventArgs) Handles btnLaunchWorkflow.Click, mnuLaunchWorkflow.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing OrElse dr.Data Is Nothing Then Return
            Dim dateDir As String = ResolveDateFolderForWorkflow(dr.Data)
            If String.IsNullOrWhiteSpace(dateDir) Then
                MessageBox.Show(Me, "対象の日付フォルダが見つからないため日次ワークフローを開けません。", "フォルダ未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Using dlg As New DailyWorkflowForm(dateDir, _cfg)
                dlg.ShowDialog(Me)
            End Using
            Await ReloadLedgerAsync(dr.NodeKey)
        End Sub

        ''' <summary>
        ''' Copyable・セル・文字列について対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetCopyableCellText(gridRow As DataGridViewRow, colIndex As Integer) As String
            If gridRow Is Nothing OrElse colIndex < 0 OrElse colIndex >= gridRow.Cells.Count Then Return ""
            Dim raw As String = If(gridRow.Cells(colIndex).Value, "").ToString()
            If colIndex = 0 Then
                Dim dr As TreeDisplayRow = TryCast(gridRow.Tag, TreeDisplayRow)
                If dr IsNot Nothing AndAlso dr.Kind = TreeRowKind.DataRow Then
                    Return Regex.Replace(raw, "^[\s│├└─]+", "")
                End If
            End If
            Return raw
        End Function

        ''' <summary>
        ''' Copy・セル（btnCopyCell）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCopyCell_Click(sender As Object, e As EventArgs) Handles btnCopyCell.Click, mnuCopyCell.Click
            If dgvLedger.CurrentCell Is Nothing Then Return
            Dim val As String = GetCopyableCellText(dgvLedger.CurrentRow, dgvLedger.CurrentCell.ColumnIndex)
            Dim colTitle As String = dgvLedger.Columns(dgvLedger.CurrentCell.ColumnIndex).HeaderText
            CopyTextWithFeedback(val, colTitle)
        End Sub

        ''' <summary>
        ''' Copy・行（btnCopyRow）のクリック時イベントを処理する（Excel台帳と連携）。
        ''' </summary>
        Private Sub btnCopyRow_Click(sender As Object, e As EventArgs) Handles btnCopyRow.Click, mnuCopyRow.Click
            Dim dr As TreeDisplayRow = GetSelectedDisplayRow()
            If dr Is Nothing Then Return
            Dim vals As String() = If(dr.Data IsNot Nothing, BuildRowValues22(dr.Data), dr.Cells)
            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(ControlChars.Tab, _viewerHeaders))
            sb.Append(String.Join(ControlChars.Tab, vals.Select(Function(v) If(v, "").Replace(ControlChars.Cr, " ").Replace(ControlChars.Lf, " ").Replace(ControlChars.Tab, " "))))
            CopyTextWithFeedback(sb.ToString(), "選択行（全23項目・TSV）")
        End Sub

        ''' <summary>
        ''' Copy・Filtered（btnCopyFiltered）のクリック時イベントを処理する（Excel台帳と連携）。
        ''' </summary>
        Private Sub btnCopyFiltered_Click(sender As Object, e As EventArgs) Handles btnCopyFiltered.Click, mnuCopyAllVisible.Click
            If _filteredRows.Count = 0 Then
                lblStatus.Text = "コピー対象の表示レコードがありません。"
                Return
            End If
            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(ControlChars.Tab, _viewerHeaders))
            For Each r In _filteredRows
                Dim vals As String() = BuildRowValues22(r)
                sb.AppendLine(String.Join(ControlChars.Tab, vals.Select(Function(v) If(v, "").Replace(ControlChars.Cr, " ").Replace(ControlChars.Lf, " ").Replace(ControlChars.Tab, " "))))
            Next
            CopyTextWithFeedback(sb.ToString(), String.Format("表示中一覧（{0}件・全23項目TSV）", _filteredRows.Count))
        End Sub

    End Class

End Namespace
