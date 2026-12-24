Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoStatsForm.vb
'   SQLite（photo_exif_records）へ蓄積された写真の EXIF / Canon MakerNotes データを、
'   期間・撮影区分・イベント・モデル・カメラ・レンズ・撮影モード・ストロボ・重複整理条件で絞り込み、
'   「項目別ランキング＆分布表（22軸）」「2軸クロス集計」「写真明細＆全タグ確認」「UTF-8 BOM CSV出力」を提供する分析画面。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 写真撮影データ（EXIF / Canon固有情報）の絞り込み・項目別ランキング＆分布・2軸クロス集計・明細＆全タグ確認・CSV出力画面。
    ''' </summary>
    Public Class PhotoStatsForm
        Inherits Form

        Private Class KeyLabelItem
            Public Property Key As String = ""
            Public Property Label As String = ""
            Public Overrides Function ToString() As String
                Return Label
            End Function
        End Class

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _initialShootDate As String
        Private ReadOnly _dimensions As List(Of PhotoExifRepository.ExifDimensionDef)

        ' ヘッダー
        Private _lblDbBadge As Label
        Private _btnBulkScan As Button
        Private _btnRefresh As Button
        Private _btnExportCsvHeader As Button
        Private _btnCloseHeader As Button

        ' 絞り込みバー
        Private _dtpFrom As DateTimePicker
        Private _dtpTo As DateTimePicker
        Private _cmbYear As ComboBox
        Private _cmbCategory As ComboBox
        Private _cmbEvent As ComboBox
        Private _txtModelQuery As TextBox
        Private _cmbCamera As ComboBox
        Private _cmbLens As ComboBox
        Private _cmbShootMode As ComboBox
        Private _cmbFlash As ComboBox
        Private _cmbDedupMode As ComboBox
        Private _txtKeyword As TextBox
        Private _btnApplyFilter As Button
        Private _btnResetFilter As Button

        ' サマリーバナー
        Private _lblSummaryLine1 As Label
        Private _lblSummaryLine2 As Label

        ' メインタブ
        Private _tabMain As TabControl

        ' Tab 1: 項目別ランキング＆分布
        Private _lstDimensions As ListBox
        Private _lblDistTitle As Label
        Private _btnExportDistCsv As Button
        Private _dgvDist As DataGridView

        ' Tab 2: 2軸クロス集計
        Private _cmbCrossRow As ComboBox
        Private _cmbCrossCol As ComboBox
        Private _btnRunCross As Button
        Private _btnExportCrossCsv As Button
        Private _dgvCross As DataGridView

        ' Tab 3: 写真明細＆全タグ確認
        Private _lblDetailCount As Label
        Private _btnOpenPhotoFolder As Button
        Private _btnExportDetailCsv As Button
        Private _dgvDetails As DataGridView
        Private _txtTagSearch As TextBox
        Private _lblTagInspectorHeader As Label
        Private _dgvRawTags As DataGridView

        ' 下部ステータスバー
        Private _lblStatusBar As Label

        ' 状態
        Private _currentRecords As List(Of PhotoExifRecord) = New List(Of PhotoExifRecord)()
        Private _currentDistRows As List(Of ExifDistributionRow) = New List(Of ExifDistributionRow)()
        Private _currentCrossResult As ExifCrossTabResult = Nothing
        Private _currentRawTagPairs As List(Of Tuple(Of String, String)) = New List(Of Tuple(Of String, String))()
        Private _isLoading As Boolean = False
        Private _isSuppressingEvents As Boolean = False

        ''' <summary>
        ''' PhotoStatsForm のインスタンスを初期化する。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional initialShootDate As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _initialShootDate = If(initialShootDate, "").Trim()
            _dimensions = PhotoExifRepository.GetAvailableDimensions()
            InitializeUi()
        End Sub

        Private Sub InitializeUi()
            Me.Name = "PhotoStatsForm"
            Me.Text = _cfg.FormatWindowTitle("撮影データ分析・EXIF集計（ExifTool）")
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.Size = New Size(1320, 840)
            Me.MinimumSize = New Size(1060, 680)
            Me.Font = New Font("Yu Gothic UI", 9.0F)
            Me.BackColor = Color.FromArgb(248, 250, 252)

            ' 1) ヘッダーバー（右寄せボタン群は DockStyle.Right の FlowLayoutPanel で確実に画面内へ収める）
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Size = New Size(Me.ClientSize.Width, 54),
                .BackColor = Color.FromArgb(30, 41, 59)
            }
            Dim pnlHeaderLeft As New Panel() With {
                .Dock = DockStyle.Fill,
                .BackColor = Color.Transparent
            }
            Dim lblTitle As New Label() With {
                .Text = "撮影データ分析・EXIF集計（ExifTool）",
                .Font = New Font("Yu Gothic UI", 11.0F, FontStyle.Bold),
                .ForeColor = Color.White,
                .AutoSize = True,
                .Location = New Point(14, 6)
            }
            _lblDbBadge = New Label() With {
                .Text = "DB登録済: - 件",
                .Font = New Font("Yu Gothic UI", 8.25F),
                .ForeColor = Color.FromArgb(203, 213, 225),
                .AutoSize = True,
                .Location = New Point(16, 31)
            }
            pnlHeaderLeft.Controls.Add(lblTitle)
            pnlHeaderLeft.Controls.Add(_lblDbBadge)

            Dim pnlHeaderRight As New FlowLayoutPanel() With {
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .BackColor = Color.Transparent,
                .Padding = New Padding(4, 11, 12, 0),
                .Margin = New Padding(0)
            }

            _btnBulkScan = New Button() With {
                .Name = "btnPhotoStatsBulkScan",
                .Text = "一括スキャン実行...",
                .Size = New Size(144, 30),
                .Margin = New Padding(0, 0, 6, 0),
                .BackColor = Color.FromArgb(37, 99, 235),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            AddHandler _btnBulkScan.Click, AddressOf OnBulkScanClick

            _btnRefresh = New Button() With {
                .Name = "btnPhotoStatsRefresh",
                .Text = "最新化",
                .Size = New Size(78, 30),
                .Margin = New Padding(0, 0, 6, 0),
                .BackColor = Color.FromArgb(15, 118, 110),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            AddHandler _btnRefresh.Click, AddressOf OnRefreshClick

            _btnExportCsvHeader = New Button() With {
                .Name = "btnPhotoStatsExportCsv",
                .Text = "CSV出力",
                .Size = New Size(94, 30),
                .Margin = New Padding(0, 0, 6, 0),
                .BackColor = Color.FromArgb(51, 65, 85),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            AddHandler _btnExportCsvHeader.Click, AddressOf OnHeaderExportCsvClick

            Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicPhotoStats, "? ヘルプ", 86, 30, darkTheme:=True)
            btnHelp.Name = "btnPhotoStatsHelp"
            btnHelp.Anchor = AnchorStyles.None
            btnHelp.Margin = New Padding(0, 0, 6, 0)

            _btnCloseHeader = New Button() With {
                .Name = "btnPhotoStatsClose",
                .Text = "閉じる",
                .Size = New Size(88, 30),
                .Margin = New Padding(0),
                .BackColor = Color.FromArgb(71, 85, 105),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnCloseHeader.Click, Sub(s, ev) Me.Close()

            pnlHeaderRight.Controls.AddRange(New Control() {
                _btnBulkScan, _btnRefresh, _btnExportCsvHeader, btnHelp, _btnCloseHeader
            })
            ' Dock順: Fillを先に追加し、Rightを後から追加する
            pnlHeader.Controls.Add(pnlHeaderLeft)
            pnlHeader.Controls.Add(pnlHeaderRight)

            ' 2) 共通絞り込みバー
            Dim pnlFilterHost As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 96,
                .Padding = New Padding(10, 6, 10, 4),
                .BackColor = Color.FromArgb(241, 245, 249)
            }
            Dim grpFilter As New GroupBox() With {
                .Text = "絞り込み条件（撮影日・イベント・機材・重複整理）",
                .Dock = DockStyle.Fill,
                .BackColor = Color.White
            }

            ' Row 1
            Dim lblDate As New Label() With {.Text = "期間:", .Location = New Point(10, 24), .AutoSize = True}
            _dtpFrom = New DateTimePicker() With {
                .Name = "dtpPhotoStatsFrom",
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "yyyy-MM-dd",
                .ShowCheckBox = True,
                .Checked = False,
                .Location = New Point(48, 20),
                .Size = New Size(112, 23)
            }
            Dim lblTilde As New Label() With {.Text = "〜", .Location = New Point(164, 24), .AutoSize = True}
            _dtpTo = New DateTimePicker() With {
                .Name = "dtpPhotoStatsTo",
                .Format = DateTimePickerFormat.Custom,
                .CustomFormat = "yyyy-MM-dd",
                .ShowCheckBox = True,
                .Checked = False,
                .Location = New Point(182, 20),
                .Size = New Size(112, 23)
            }

            Dim lblYear As New Label() With {.Text = "年:", .Location = New Point(304, 24), .AutoSize = True}
            _cmbYear = New ComboBox() With {.Name = "cmbPhotoStatsYear", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(326, 20), .Size = New Size(82, 23)}

            Dim lblCat As New Label() With {.Text = "区分:", .Location = New Point(416, 24), .AutoSize = True}
            _cmbCategory = New ComboBox() With {.Name = "cmbPhotoStatsCategory", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(454, 20), .Size = New Size(118, 23)}

            Dim lblEv As New Label() With {.Text = "イベント:", .Location = New Point(580, 24), .AutoSize = True}
            _cmbEvent = New ComboBox() With {.Name = "cmbPhotoStatsEvent", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(636, 20), .Size = New Size(176, 23)}

            Dim lblModel As New Label() With {.Text = "モデル/キャラ:", .Location = New Point(820, 24), .AutoSize = True}
            _txtModelQuery = New TextBox() With {.Name = "txtPhotoStatsModel", .Location = New Point(906, 20), .Size = New Size(154, 23), .PlaceholderText = "名前・X ID等"}

            _btnApplyFilter = New Button() With {
                .Name = "btnPhotoStatsApply",
                .Text = "集計更新",
                .Location = New Point(1070, 19),
                .Size = New Size(106, 26),
                .BackColor = Color.FromArgb(30, 64, 175),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            AddHandler _btnApplyFilter.Click, AddressOf OnApplyFilterClick

            _btnResetFilter = New Button() With {
                .Name = "btnPhotoStatsReset",
                .Text = "条件クリア",
                .Location = New Point(1182, 19),
                .Size = New Size(94, 26),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnResetFilter.Click, AddressOf OnResetFilterClick

            ' Row 2
            Dim lblCam As New Label() With {.Text = "カメラ:", .Location = New Point(10, 54), .AutoSize = True}
            _cmbCamera = New ComboBox() With {.Name = "cmbPhotoStatsCamera", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(56, 50), .Size = New Size(172, 23)}

            Dim lblLens As New Label() With {.Text = "レンズ:", .Location = New Point(236, 54), .AutoSize = True}
            _cmbLens = New ComboBox() With {.Name = "cmbPhotoStatsLens", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(282, 50), .Size = New Size(216, 23)}

            Dim lblMode As New Label() With {.Text = "撮影モード:", .Location = New Point(506, 54), .AutoSize = True}
            _cmbShootMode = New ComboBox() With {.Name = "cmbPhotoStatsShootMode", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(578, 50), .Size = New Size(102, 23)}

            Dim lblFlash As New Label() With {.Text = "ストロボ:", .Location = New Point(688, 54), .AutoSize = True}
            _cmbFlash = New ComboBox() With {.Name = "cmbPhotoStatsFlash", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(744, 50), .Size = New Size(84, 23)}
            _cmbFlash.Items.AddRange(New Object() {"すべて", "発光", "非発光"})
            _cmbFlash.SelectedIndex = 0

            Dim lblDedup As New Label() With {.Text = "集計単位:", .Location = New Point(836, 54), .AutoSize = True}
            _cmbDedupMode = New ComboBox() With {.Name = "cmbPhotoStatsDedupMode", .DropDownStyle = ComboBoxStyle.DropDownList, .DropDownWidth = 240, .Location = New Point(896, 50), .Size = New Size(178, 23)}
            _cmbDedupMode.Items.AddRange(New Object() {
                New KeyLabelItem() With {.Key = "DedupDevFirst", .Label = "1カット1件 (現像後優先・重複除外)"},
                New KeyLabelItem() With {.Key = "DedupImportFirst", .Label = "1カット1件 (取込元優先・重複除外)"},
                New KeyLabelItem() With {.Key = "DevOnly", .Label = "現像後フォルダのみ (重複除外)"},
                New KeyLabelItem() With {.Key = "ImportOnly", .Label = "取込元フォルダのみ (重複除外)"},
                New KeyLabelItem() With {.Key = "RawOnly", .Label = "RAWファイルのみ (重複除外)"},
                New KeyLabelItem() With {.Key = "All", .Label = "全登録ファイル (重複あり・確認用)"}
            })
            _cmbDedupMode.SelectedIndex = 0

            Dim lblKw As New Label() With {.Text = "検索:", .Location = New Point(1082, 54), .AutoSize = True}
            _txtKeyword = New TextBox() With {.Name = "txtPhotoStatsKeyword", .Location = New Point(1118, 50), .Size = New Size(158, 23), .PlaceholderText = "ファイル名・タグ等"}
            AddHandler _txtKeyword.KeyDown, Async Sub(s, ev)
                                                If ev.KeyCode = Keys.Enter Then
                                                    ev.SuppressKeyPress = True
                                                    Await RunQueryAndRenderAsync()
                                                End If
                                            End Sub
            AddHandler _txtModelQuery.KeyDown, Async Sub(s, ev)
                                                   If ev.KeyCode = Keys.Enter Then
                                                       ev.SuppressKeyPress = True
                                                       Await RunQueryAndRenderAsync()
                                                   End If
                                               End Sub

            grpFilter.Controls.AddRange(New Control() {
                lblDate, _dtpFrom, lblTilde, _dtpTo,
                lblYear, _cmbYear, lblCat, _cmbCategory, lblEv, _cmbEvent, lblModel, _txtModelQuery,
                _btnApplyFilter, _btnResetFilter,
                lblCam, _cmbCamera, lblLens, _cmbLens, lblMode, _cmbShootMode, lblFlash, _cmbFlash,
                lblDedup, _cmbDedupMode, lblKw, _txtKeyword
            })
            pnlFilterHost.Controls.Add(grpFilter)

            ' 3) サマリーバナー
            Dim pnlSummary As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 52,
                .BackColor = Color.White,
                .Padding = New Padding(14, 5, 14, 5)
            }
            _lblSummaryLine1 = New Label() With {
                .Dock = DockStyle.Top,
                .Height = 22,
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(15, 23, 42),
                .Text = "集計対象: - 枚"
            }
            _lblSummaryLine2 = New Label() With {
                .Dock = DockStyle.Fill,
                .Font = New Font("Yu Gothic UI", 8.75F),
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Text = "最頻傾向: -"
            }
            pnlSummary.Controls.Add(_lblSummaryLine2)
            pnlSummary.Controls.Add(_lblSummaryLine1)

            ' 4) メインタブ（分布 / クロス集計 / 明細＆全タグ）
            _tabMain = New TabControl() With {
                .Name = "tabPhotoStatsMain",
                .Dock = DockStyle.Fill,
                .Padding = New Point(12, 5)
            }

            BuildDistributionTab()
            BuildCrossTabTab()
            BuildDetailsTab()

            ' 5) 下部ステータスバー
            Dim pnlBottom As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Height = 26,
                .BackColor = Color.FromArgb(241, 245, 249),
                .Padding = New Padding(12, 0, 12, 0)
            }
            _lblStatusBar = New Label() With {
                .Dock = DockStyle.Fill,
                .TextAlign = ContentAlignment.MiddleLeft,
                .ForeColor = Color.FromArgb(71, 85, 105),
                .Font = New Font("Yu Gothic UI", 8.5F),
                .Text = "準備完了"
            }
            pnlBottom.Controls.Add(_lblStatusBar)

            ' Dock順序: Fillを先に追加し、Top/Bottomを後から追加
            Me.Controls.Add(_tabMain)
            Me.Controls.Add(pnlSummary)
            Me.Controls.Add(pnlFilterHost)
            Me.Controls.Add(pnlHeader)
            Me.Controls.Add(pnlBottom)

            AddHandler Me.Load, AddressOf OnFormLoad
        End Sub

        Private Sub BuildDistributionTab()
            Dim tp As New TabPage("項目別ランキング＆分布") With {
                .Name = "tpPhotoStatsDistribution",
                .BackColor = Color.White,
                .Padding = New Padding(8)
            }

            Dim split As New SplitContainer() With {
                .Dock = DockStyle.Fill,
                .SplitterDistance = 240,
                .FixedPanel = FixedPanel.Panel1
            }

            Dim lblLeft As New Label() With {
                .Text = "集計項目（22軸）",
                .Dock = DockStyle.Top,
                .Height = 26,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 41, 59),
                .TextAlign = ContentAlignment.MiddleLeft
            }
            _lstDimensions = New ListBox() With {
                .Name = "lstPhotoStatsDimensions",
                .Dock = DockStyle.Fill,
                .Font = New Font("Yu Gothic UI", 9.25F),
                .ItemHeight = 22,
                .IntegralHeight = False
            }
            For Each d In _dimensions
                _lstDimensions.Items.Add(New KeyLabelItem() With {.Key = d.Key, .Label = d.Label})
            Next
            If _lstDimensions.Items.Count > 0 Then _lstDimensions.SelectedIndex = 0
            AddHandler _lstDimensions.SelectedIndexChanged, AddressOf OnDimensionSelectionChanged

            split.Panel1.Controls.Add(_lstDimensions)
            split.Panel1.Controls.Add(lblLeft)

            Dim pnlRightTop As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 34,
                .Padding = New Padding(4, 3, 2, 3)
            }
            _lblDistTitle = New Label() With {
                .Text = "項目別ランキング＆分布",
                .Dock = DockStyle.Fill,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Font = New Font("Yu Gothic UI", 9.75F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 64, 175)
            }
            _btnExportDistCsv = New Button() With {
                .Name = "btnExportDistCsv",
                .Text = "この分布表をCSV出力",
                .Dock = DockStyle.Right,
                .Width = 164,
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnExportDistCsv.Click, AddressOf OnExportDistCsvClick
            pnlRightTop.Controls.Add(_lblDistTitle)
            pnlRightTop.Controls.Add(_btnExportDistCsv)

            _dgvDist = CreateReadOnlyGrid("dgvPhotoStatsDist")
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colRank", .HeaderText = "順位", .Width = 58, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colLabel", .HeaderText = "項目値", .Width = 260})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colCount", .HeaderText = "枚数", .Width = 84, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colRatio", .HeaderText = "構成比(%)", .Width = 92, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colBar", .HeaderText = "分布バー", .Width = 220, .DefaultCellStyle = New DataGridViewCellStyle() With {.ForeColor = Color.FromArgb(37, 99, 235), .Font = New Font("Consolas", 9.0F)}})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAvgIso", .HeaderText = "平均ISO", .Width = 88, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}})
            _dgvDist.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "colAvgF", .HeaderText = "平均F値", .Width = 84, .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}})

            split.Panel2.Controls.Add(_dgvDist)
            split.Panel2.Controls.Add(pnlRightTop)

            tp.Controls.Add(split)
            _tabMain.TabPages.Add(tp)
        End Sub

        Private Sub BuildCrossTabTab()
            Dim tp As New TabPage("クロス集計（2軸）") With {
                .Name = "tpPhotoStatsCrossTab",
                .BackColor = Color.White,
                .Padding = New Padding(8)
            }

            Dim pnlTop As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 68,
                .BackColor = Color.FromArgb(248, 250, 252)
            }

            Dim lblRow As New Label() With {.Text = "行軸:", .Location = New Point(8, 10), .AutoSize = True}
            _cmbCrossRow = New ComboBox() With {.Name = "cmbCrossRow", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(46, 6), .Size = New Size(200, 23)}
            Dim lblCol As New Label() With {.Text = "列軸:", .Location = New Point(256, 10), .AutoSize = True}
            _cmbCrossCol = New ComboBox() With {.Name = "cmbCrossCol", .DropDownStyle = ComboBoxStyle.DropDownList, .Location = New Point(294, 6), .Size = New Size(200, 23)}

            For Each d In _dimensions
                _cmbCrossRow.Items.Add(New KeyLabelItem() With {.Key = d.Key, .Label = d.Label})
                _cmbCrossCol.Items.Add(New KeyLabelItem() With {.Key = d.Key, .Label = d.Label})
            Next
            SelectComboByKey(_cmbCrossRow, "shooting_mode")
            SelectComboByKey(_cmbCrossCol, "iso_band")

            _btnRunCross = New Button() With {
                .Name = "btnRunCrossTab",
                .Text = "クロス集計を実行",
                .Location = New Point(504, 5),
                .Size = New Size(134, 26),
                .BackColor = Color.FromArgb(30, 64, 175),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            AddHandler _btnRunCross.Click, Sub(s, ev) RenderCrossTab()

            _btnExportCrossCsv = New Button() With {
                .Name = "btnExportCrossCsv",
                .Text = "クロス集計をCSV出力",
                .Location = New Point(646, 5),
                .Size = New Size(154, 26),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnExportCrossCsv.Click, AddressOf OnExportCrossCsvClick

            ' よく使うクロス集計プリセット
            Dim lblPreset As New Label() With {.Text = "定番プリセット:", .Location = New Point(8, 40), .AutoSize = True, .ForeColor = Color.FromArgb(71, 85, 105)}
            Dim btnP1 As Button = CreatePresetButton("撮影モード × ISO帯", 104, 36, 146, "shooting_mode", "iso_band")
            Dim btnP2 As Button = CreatePresetButton("レンズ × F値", 256, 36, 120, "lens_model", "f_number")
            Dim btnP3 As Button = CreatePresetButton("撮影区分 × ストロボ", 382, 36, 148, "scene_category", "flash_fired")
            Dim btnP4 As Button = CreatePresetButton("ピクチャースタイル × WB", 536, 36, 168, "picture_style", "white_balance")
            Dim btnP5 As Button = CreatePresetButton("年月 × 撮影モード", 710, 36, 140, "shoot_ym", "shooting_mode")

            pnlTop.Controls.AddRange(New Control() {
                lblRow, _cmbCrossRow, lblCol, _cmbCrossCol, _btnRunCross, _btnExportCrossCsv,
                lblPreset, btnP1, btnP2, btnP3, btnP4, btnP5
            })

            _dgvCross = CreateReadOnlyGrid("dgvPhotoStatsCross")

            tp.Controls.Add(_dgvCross)
            tp.Controls.Add(pnlTop)
            _tabMain.TabPages.Add(tp)
        End Sub

        Private Function CreatePresetButton(label As String, x As Integer, y As Integer, w As Integer, rowKey As String, colKey As String) As Button
            Dim btn As New Button() With {
                .Text = label,
                .Location = New Point(x, y),
                .Size = New Size(w, 25),
                .BackColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.25F)
            }
            AddHandler btn.Click, Sub(s, ev)
                                      SelectComboByKey(_cmbCrossRow, rowKey)
                                      SelectComboByKey(_cmbCrossCol, colKey)
                                      RenderCrossTab()
                                  End Sub
            Return btn
        End Function

        Private Sub BuildDetailsTab()
            Dim tp As New TabPage("写真明細＆全タグ確認") With {
                .Name = "tpPhotoStatsDetails",
                .BackColor = Color.White,
                .Padding = New Padding(8)
            }

            Dim split As New SplitContainer() With {
                .Dock = DockStyle.Fill,
                .SplitterDistance = 860
            }

            ' 左: 明細グリッド
            Dim pnlLeftTop As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 32,
                .Padding = New Padding(4, 3, 2, 3)
            }
            _lblDetailCount = New Label() With {
                .Text = "明細: 0 件",
                .Dock = DockStyle.Fill,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            }
            Dim pnlLeftBtns As New FlowLayoutPanel() With {
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .Margin = New Padding(0),
                .Padding = New Padding(0)
            }
            _btnOpenPhotoFolder = New Button() With {
                .Name = "btnOpenSelectedPhotoFolder",
                .Text = "フォルダを開く",
                .Size = New Size(116, 25),
                .Margin = New Padding(0, 0, 6, 0),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnOpenPhotoFolder.Click, AddressOf OnOpenSelectedPhotoFolderClick

            _btnExportDetailCsv = New Button() With {
                .Name = "btnExportDetailCsv",
                .Text = "明細をCSV出力",
                .Size = New Size(138, 25),
                .Margin = New Padding(0),
                .BackColor = Color.FromArgb(241, 245, 249),
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnExportDetailCsv.Click, AddressOf OnExportDetailCsvClick
            pnlLeftBtns.Controls.Add(_btnOpenPhotoFolder)
            pnlLeftBtns.Controls.Add(_btnExportDetailCsv)
            pnlLeftTop.Controls.Add(_lblDetailCount)
            pnlLeftTop.Controls.Add(pnlLeftBtns)

            _dgvDetails = CreateReadOnlyGrid("dgvPhotoStatsDetails")
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dShootDate", .HeaderText = "撮影日", .Width = 88})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dFileDate", .HeaderText = "ファイル名日付", .Width = 94})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dSource", .HeaderText = "種別", .Width = 54})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dFile", .HeaderText = "ファイル名", .Width = 175})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dMode", .HeaderText = "撮影モード", .Width = 72})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dF", .HeaderText = "F値", .Width = 58})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dSs", .HeaderText = "SS", .Width = 66})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dIso", .HeaderText = "ISO", .Width = 56})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dEv", .HeaderText = "露出補正", .Width = 66})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dMeter", .HeaderText = "測光", .Width = 100})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dDrive", .HeaderText = "ドライブ", .Width = 100})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dWb", .HeaderText = "WB", .Width = 90})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dWbShift", .HeaderText = "WB補正", .Width = 74})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dPicStyle", .HeaderText = "ピクチャースタイル", .Width = 110})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dFlash", .HeaderText = "ストロボ", .Width = 62})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dFec", .HeaderText = "調光補正", .Width = 68})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dCamera", .HeaderText = "カメラ", .Width = 130})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dLens", .HeaderText = "レンズ", .Width = 180})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dCategory", .HeaderText = "区分", .Width = 90})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dEvent", .HeaderText = "イベント", .Width = 120})
            _dgvDetails.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "dModels", .HeaderText = "モデル/キャラ", .Width = 140})
            AddHandler _dgvDetails.SelectionChanged, AddressOf OnDetailRowSelectionChanged

            split.Panel1.Controls.Add(_dgvDetails)
            split.Panel1.Controls.Add(pnlLeftTop)

            ' 右: 全 ExifTool タグインスペクタ（raw_tags_json）
            Dim pnlRightTop As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 56,
                .Padding = New Padding(4, 4, 4, 4)
            }
            _lblTagInspectorHeader = New Label() With {
                .Text = "全 ExifTool タグ（行を選択すると表示）",
                .Dock = DockStyle.Top,
                .Height = 20,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 64, 175)
            }
            _txtTagSearch = New TextBox() With {
                .Name = "txtPhotoStatsTagSearch",
                .Dock = DockStyle.Bottom,
                .Height = 23,
                .PlaceholderText = "タグ名・値で絞り込み（例: Canon / WB / Flash / PictureStyle）"
            }
            AddHandler _txtTagSearch.TextChanged, Sub(s, ev) RenderRawTagGrid()
            pnlRightTop.Controls.Add(_txtTagSearch)
            pnlRightTop.Controls.Add(_lblTagInspectorHeader)

            _dgvRawTags = CreateReadOnlyGrid("dgvPhotoStatsRawTags")
            _dgvRawTags.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "tKey", .HeaderText = "ExifTool タグ", .Width = 190})
            _dgvRawTags.Columns.Add(New DataGridViewTextBoxColumn() With {.Name = "tVal", .HeaderText = "値", .AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill})

            split.Panel2.Controls.Add(_dgvRawTags)
            split.Panel2.Controls.Add(pnlRightTop)

            tp.Controls.Add(split)
            _tabMain.TabPages.Add(tp)
        End Sub

        Private Shared Function CreateReadOnlyGrid(name As String) As DataGridView
            Dim g As New DataGridView() With {
                .Name = name,
                .Dock = DockStyle.Fill,
                .ReadOnly = True,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .AllowUserToResizeRows = False,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .MultiSelect = False,
                .RowHeadersVisible = False,
                .BackgroundColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .AlternatingRowsDefaultCellStyle = New DataGridViewCellStyle() With {.BackColor = Color.FromArgb(248, 250, 252)},
                .EnableHeadersVisualStyles = False
            }
            g.ColumnHeadersDefaultCellStyle = New DataGridViewCellStyle() With {
                .BackColor = Color.FromArgb(241, 245, 249),
                .ForeColor = Color.FromArgb(30, 41, 59),
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            }
            g.ColumnHeadersHeight = 28
            g.RowTemplate.Height = 24
            Return g
        End Function

        Private Async Sub OnFormLoad(sender As Object, e As EventArgs)
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicPhotoStats)
            UiToolTipService.Attach(Me)

            ' 初期撮影日フィルタの反映（日別画面から遷移した場合）
            If Not String.IsNullOrWhiteSpace(_initialShootDate) Then
                Dim normDate As String = _initialShootDate.Replace("_"c, "-"c).Replace("/"c, "-"c)
                Dim dt As DateTime
                If DateTime.TryParseExact(normDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, dt) Then
                    _dtpFrom.Value = dt
                    _dtpFrom.Checked = True
                    _dtpTo.Value = dt
                    _dtpTo.Checked = True
                End If
            End If

            Await ReloadFilterChoicesAndQueryAsync()
        End Sub

        Private Async Function ReloadFilterChoicesAndQueryAsync() As Task
            If _isLoading Then Return
            _isLoading = True
            SetBusyState(True, "DB から候補一覧と撮影データを読み込んでいます...")
            Try
                Dim dbSummary As Tuple(Of Integer, Integer, String) = Await Task.Run(Function() PhotoExifRepository.GetDatabaseRecordSummary(_cfg))
                Dim choices As ExifFilterChoices = Await Task.Run(Function() PhotoExifRepository.GetFilterChoices(_cfg))
                If IsDisposed OrElse Disposing Then Return

                UpdateDbBadge(dbSummary.Item1, dbSummary.Item2, dbSummary.Item3)
                PopulateFilterChoices(choices)
            Finally
                _isLoading = False
            End Try

            Await RunQueryAndRenderAsync()
        End Function

        Private Sub UpdateDbBadge(distinctCutCount As Integer, totalFileCount As Integer, lastScannedAt As String)
            If _lblDbBadge Is Nothing Then Return
            Dim ts As String = If(String.IsNullOrWhiteSpace(lastScannedAt), "-", lastScannedAt.Replace("T", " ").Replace("Z", ""))
            _lblDbBadge.Text = String.Format("DB登録済: {0:N0} カット（ファイル総数: {1:N0} 件）  /  最終スキャン: {2}", distinctCutCount, totalFileCount, ts)
        End Sub

        Private Sub PopulateFilterChoices(choices As ExifFilterChoices)
            _isSuppressingEvents = True
            Try
                FillChoiceCombo(_cmbYear, choices.Years)
                FillChoiceCombo(_cmbCategory, choices.Categories)
                FillChoiceCombo(_cmbEvent, choices.Events)
                FillChoiceCombo(_cmbCamera, choices.Cameras)
                FillChoiceCombo(_cmbLens, choices.Lenses)
                FillChoiceCombo(_cmbShootMode, choices.ShootingModes)
            Finally
                _isSuppressingEvents = False
            End Try
        End Sub

        Private Shared Sub FillChoiceCombo(cmb As ComboBox, items As IEnumerable(Of String))
            If cmb Is Nothing Then Return
            Dim prev As String = If(cmb.SelectedItem IsNot Nothing, cmb.SelectedItem.ToString(), "すべて")
            cmb.Items.Clear()
            cmb.Items.Add("すべて")
            If items IsNot Nothing Then
                For Each it In items
                    If Not String.IsNullOrWhiteSpace(it) Then
                        cmb.Items.Add(it)
                    End If
                Next
            End If
            Dim idx As Integer = cmb.FindStringExact(prev)
            cmb.SelectedIndex = If(idx >= 0, idx, 0)
        End Sub

        Private Function BuildCurrentFilter() As ExifFilterCriteria
            Dim f As New ExifFilterCriteria()
            If _dtpFrom.Checked Then f.DateFrom = _dtpFrom.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            If _dtpTo.Checked Then f.DateTo = _dtpTo.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            f.YearText = GetChoiceValue(_cmbYear)
            f.Category = GetChoiceValue(_cmbCategory)
            f.EventName = GetChoiceValue(_cmbEvent)
            f.ModelQuery = _txtModelQuery.Text.Trim()
            f.CameraModel = GetChoiceValue(_cmbCamera)
            f.LensModel = GetChoiceValue(_cmbLens)
            f.ShootingMode = GetChoiceValue(_cmbShootMode)
            f.FlashFilter = GetChoiceValue(_cmbFlash)
            Dim dedupItem As KeyLabelItem = TryCast(_cmbDedupMode.SelectedItem, KeyLabelItem)
            f.DedupMode = If(dedupItem IsNot Nothing, dedupItem.Key, "DedupDevFirst")
            f.Keyword = _txtKeyword.Text.Trim()
            Return f
        End Function

        Private Shared Function GetChoiceValue(cmb As ComboBox) As String
            If cmb Is Nothing OrElse cmb.SelectedIndex <= 0 OrElse cmb.SelectedItem Is Nothing Then Return ""
            Dim s As String = cmb.SelectedItem.ToString()
            Return If(String.Equals(s, "すべて", StringComparison.Ordinal), "", s)
        End Function

        Private Async Function RunQueryAndRenderAsync() As Task
            If _isLoading Then Return
            _isLoading = True
            SetBusyState(True, "撮影データを集計しています...")
            Try
                Dim filter As ExifFilterCriteria = BuildCurrentFilter()
                Dim records As List(Of PhotoExifRecord) = Await Task.Run(Function() PhotoExifRepository.QueryRecords(_cfg, filter, includeRawJson:=False))
                Dim summary As ExifSummaryStats = Await Task.Run(Function() PhotoExifRepository.BuildSummaryStats(records))
                If IsDisposed OrElse Disposing Then Return

                _currentRecords = records
                RenderSummaryBanner(summary, filter.DedupMode)
                RenderDistributionGrid()
                RenderCrossTab()
                RenderDetailGrid()

                If records.Count = 0 Then
                    SetBusyState(False, "該当する登録データがありません。右上の「一括スキャン実行...」から写真を DB へ登録してください。")
                Else
                    Dim unitLabel As String = If(String.Equals(filter.DedupMode, "All", StringComparison.OrdinalIgnoreCase), "ファイル（重複あり）", "カット（重複除外済）")
                    SetBusyState(False, String.Format("集計完了: {0:N0} {1}（撮影日数 {2:N0} 日）", summary.TotalPhotos, unitLabel, summary.DistinctDates))
                End If
            Catch ex As Exception
                AppLogger.WriteError("PhotoStatsForm", ex, "RunQueryAndRenderAsync")
                If Not IsDisposed AndAlso Not Disposing Then
                    SetBusyState(False, "集計エラー: " & ex.Message)
                    MessageBox.Show(Me, "集計処理でエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Finally
                _isLoading = False
            End Try
        End Function

        Private Sub RenderSummaryBanner(summary As ExifSummaryStats, dedupMode As String)
            If summary Is Nothing OrElse summary.TotalPhotos = 0 Then
                _lblSummaryLine1.Text = "対象枚数: 0 カット（まずは右上の「一括スキャン実行...」から写真をスキャンしてください）"
                _lblSummaryLine2.Text = "最頻傾向: -"
                Return
            End If
            Dim unitLabel As String = If(String.Equals(dedupMode, "All", StringComparison.OrdinalIgnoreCase), "ファイル（重複あり）", "カット（重複除外済）")
            _lblSummaryLine1.Text = String.Format(
                "集計対象: {0:N0} {1}  ｜  撮影日数: {2:N0} 日  ｜  カメラ: {3:N0} 台  ｜  レンズ: {4:N0} 本  ｜  ストロボ発光率: {5}",
                summary.TotalPhotos, unitLabel, summary.DistinctDates, summary.DistinctCameras, summary.DistinctLenses, summary.FlashFiredRateText)
            _lblSummaryLine2.Text = String.Format(
                "最頻傾向 — 撮影モード: {0}  ｜  F値: {1}  ｜  SS: {2}  ｜  ISO: {3}  ｜  WB: {4}  ｜  ピクチャースタイル: {5}",
                summary.TopShootingMode, summary.TopFNumber, summary.TopShutterSpeed, summary.TopIso, summary.TopWhiteBalance, summary.TopPictureStyle)
        End Sub

        Private Sub RenderDistributionGrid()
            Dim sel As KeyLabelItem = TryCast(_lstDimensions.SelectedItem, KeyLabelItem)
            Dim dimKey As String = If(sel IsNot Nothing, sel.Key, "f_number")
            Dim dimLabel As String = If(sel IsNot Nothing, sel.Label, "絞り数値（F値）")
            _lblDistTitle.Text = String.Format("{0} — ランキング＆分布（計 {1:N0} 枚）", dimLabel, _currentRecords.Count)

            _currentDistRows = PhotoExifRepository.BuildDistribution(_currentRecords, dimKey)
            Dim maxPct As Double = If(_currentDistRows.Count > 0, _currentDistRows.Max(Function(r) r.RatioPercent), 0.0)

            _dgvDist.SuspendLayout()
            Try
                _dgvDist.Rows.Clear()
                For Each r In _currentDistRows
                    Dim barLen As Integer = 0
                    If maxPct > 0.0 AndAlso r.RatioPercent > 0.0 Then
                        barLen = Math.Max(1, CInt(Math.Round((r.RatioPercent / maxPct) * 20.0)))
                    End If
                    Dim barStr As String = If(barLen > 0, New String("█"c, barLen), "")
                    Dim avgIsoStr As String = If(r.AvgIso.HasValue, Math.Round(r.AvgIso.Value).ToString("N0"), "-")
                    Dim avgFStr As String = If(r.AvgFNumber.HasValue, "F" & r.AvgFNumber.Value.ToString("0.0", CultureInfo.InvariantCulture), "-")
                    _dgvDist.Rows.Add(r.Rank, r.Label, r.Count.ToString("N0"), r.RatioPercent.ToString("0.0") & "%", barStr, avgIsoStr, avgFStr)
                Next
            Finally
                _dgvDist.ResumeLayout()
            End Try
        End Sub

        Private Sub RenderCrossTab()
            Dim rowItem As KeyLabelItem = TryCast(_cmbCrossRow.SelectedItem, KeyLabelItem)
            Dim colItem As KeyLabelItem = TryCast(_cmbCrossCol.SelectedItem, KeyLabelItem)
            Dim rowKey As String = If(rowItem IsNot Nothing, rowItem.Key, "shooting_mode")
            Dim colKey As String = If(colItem IsNot Nothing, colItem.Key, "iso_band")

            _currentCrossResult = PhotoExifRepository.BuildCrossTab(_currentRecords, rowKey, colKey, maxCols:=10)

            _dgvCross.SuspendLayout()
            Try
                _dgvCross.Rows.Clear()
                _dgvCross.Columns.Clear()

                _dgvCross.Columns.Add(New DataGridViewTextBoxColumn() With {
                    .Name = "cRowLabel",
                    .HeaderText = _currentCrossResult.RowDimensionLabel & " ＼ " & _currentCrossResult.ColDimensionLabel,
                    .Width = 220,
                    .Frozen = True
                })
                For i As Integer = 0 To _currentCrossResult.ColumnHeaders.Count - 1
                    _dgvCross.Columns.Add(New DataGridViewTextBoxColumn() With {
                        .Name = "cCol_" & i.ToString(),
                        .HeaderText = _currentCrossResult.ColumnHeaders(i),
                        .Width = 96,
                        .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}
                    })
                Next
                _dgvCross.Columns.Add(New DataGridViewTextBoxColumn() With {
                    .Name = "cRowTotal",
                    .HeaderText = "合計",
                    .Width = 78,
                    .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight, .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)}
                })
                _dgvCross.Columns.Add(New DataGridViewTextBoxColumn() With {
                    .Name = "cRowRatio",
                    .HeaderText = "構成比(%)",
                    .Width = 84,
                    .DefaultCellStyle = New DataGridViewCellStyle() With {.Alignment = DataGridViewContentAlignment.MiddleRight}
                })

                For Each row In _currentCrossResult.Rows
                    Dim vals As New List(Of Object)()
                    vals.Add(row.RowLabel)
                    For Each cnt In row.Counts
                        vals.Add(If(cnt > 0, cnt.ToString("N0"), "-"))
                    Next
                    vals.Add(row.RowTotal.ToString("N0"))
                    vals.Add(row.RowRatioPercent.ToString("0.0") & "%")
                    _dgvCross.Rows.Add(vals.ToArray())
                Next

                ' 合計行
                If _currentCrossResult.GrandTotal > 0 Then
                    Dim totVals As New List(Of Object)()
                    totVals.Add("【合計】")
                    For Each ct In _currentCrossResult.ColumnTotals
                        totVals.Add(ct.ToString("N0"))
                    Next
                    totVals.Add(_currentCrossResult.GrandTotal.ToString("N0"))
                    totVals.Add("100.0%")
                    Dim idx As Integer = _dgvCross.Rows.Add(totVals.ToArray())
                    _dgvCross.Rows(idx).DefaultCellStyle.BackColor = Color.FromArgb(226, 232, 240)
                    _dgvCross.Rows(idx).DefaultCellStyle.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
                End If
            Finally
                _dgvCross.ResumeLayout()
            End Try
        End Sub

        Private Sub RenderDetailGrid()
            Const MaxUiDetailRows As Integer = 5000
            _dgvDetails.SuspendLayout()
            Try
                _dgvDetails.Rows.Clear()
                Dim showCount As Integer = Math.Min(_currentRecords.Count, MaxUiDetailRows)
                For i As Integer = 0 To showCount - 1
                    Dim r As PhotoExifRecord = _currentRecords(i)
                    Dim idx As Integer = _dgvDetails.Rows.Add(
                        r.ShootDate,
                        r.FileNameDate,
                        r.SourceKind,
                        r.FileName,
                        r.ShootingMode,
                        r.FNumberText,
                        r.ShutterSpeedText,
                        If(r.Iso.HasValue, r.Iso.Value.ToString(), ""),
                        r.ExposureComp,
                        r.MeteringMode,
                        r.DriveMode,
                        r.WhiteBalance,
                        r.WbShiftText,
                        r.PictureStyle,
                        r.FlashFiredLabel,
                        r.FlashExposureComp,
                        r.CameraModel,
                        r.LensModel,
                        r.SceneCategory,
                        r.SceneEventName,
                        r.ModelNames)
                    _dgvDetails.Rows(idx).Tag = r
                Next
            Finally
                _dgvDetails.ResumeLayout()
            End Try

            If _currentRecords.Count > MaxUiDetailRows Then
                _lblDetailCount.Text = String.Format("明細: 全 {0:N0} 件中 先頭 {1:N0} 件を表示（CSV出力は全件対象）", _currentRecords.Count, MaxUiDetailRows)
            Else
                _lblDetailCount.Text = String.Format("明細: {0:N0} 件", _currentRecords.Count)
            End If

            _currentRawTagPairs.Clear()
            _dgvRawTags.Rows.Clear()
            _lblTagInspectorHeader.Text = "全 ExifTool タグ（左の明細行を選択すると表示）"
        End Sub

        Private Sub OnDetailRowSelectionChanged(sender As Object, e As EventArgs)
            If _dgvDetails.SelectedRows.Count = 0 Then Return
            Dim rec As PhotoExifRecord = TryCast(_dgvDetails.SelectedRows(0).Tag, PhotoExifRecord)
            If rec Is Nothing Then Return

            _currentRawTagPairs.Clear()
            Try
                Dim rawJson As String = PhotoExifRepository.GetRawTagsJsonById(_cfg, rec.Id)
                If Not String.IsNullOrWhiteSpace(rawJson) Then
                    Using doc As JsonDocument = JsonDocument.Parse(rawJson)
                        If doc.RootElement.ValueKind = JsonValueKind.Object Then
                            For Each prop In doc.RootElement.EnumerateObject()
                                _currentRawTagPairs.Add(Tuple.Create(prop.Name, prop.Value.ToString()))
                            Next
                        End If
                    End Using
                End If
                _currentRawTagPairs.Sort(Function(a, b) StringComparer.OrdinalIgnoreCase.Compare(a.Item1, b.Item1))
                _lblTagInspectorHeader.Text = String.Format("全 ExifTool タグ: {0} ({1:N0} タグ)", rec.FileName, _currentRawTagPairs.Count)
            Catch ex As Exception
                _lblTagInspectorHeader.Text = "タグ読込エラー: " & ex.Message
            End Try

            RenderRawTagGrid()
        End Sub

        Private Sub RenderRawTagGrid()
            Dim kw As String = If(_txtTagSearch IsNot Nothing, _txtTagSearch.Text.Trim(), "")
            _dgvRawTags.SuspendLayout()
            Try
                _dgvRawTags.Rows.Clear()
                For Each kv In _currentRawTagPairs
                    If Not String.IsNullOrWhiteSpace(kw) Then
                        If kv.Item1.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
                           kv.Item2.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0 Then
                            Continue For
                        End If
                    End If
                    _dgvRawTags.Rows.Add(kv.Item1, kv.Item2)
                Next
            Finally
                _dgvRawTags.ResumeLayout()
            End Try
        End Sub

        Private Sub OnDimensionSelectionChanged(sender As Object, e As EventArgs)
            If _isSuppressingEvents Then Return
            RenderDistributionGrid()
        End Sub

        Private Async Sub OnApplyFilterClick(sender As Object, e As EventArgs)
            Await RunQueryAndRenderAsync()
        End Sub

        Private Async Sub OnResetFilterClick(sender As Object, e As EventArgs)
            _isSuppressingEvents = True
            Try
                _dtpFrom.Checked = False
                _dtpTo.Checked = False
                If _cmbYear.Items.Count > 0 Then _cmbYear.SelectedIndex = 0
                If _cmbCategory.Items.Count > 0 Then _cmbCategory.SelectedIndex = 0
                If _cmbEvent.Items.Count > 0 Then _cmbEvent.SelectedIndex = 0
                _txtModelQuery.Text = ""
                If _cmbCamera.Items.Count > 0 Then _cmbCamera.SelectedIndex = 0
                If _cmbLens.Items.Count > 0 Then _cmbLens.SelectedIndex = 0
                If _cmbShootMode.Items.Count > 0 Then _cmbShootMode.SelectedIndex = 0
                If _cmbFlash.Items.Count > 0 Then _cmbFlash.SelectedIndex = 0
                If _cmbDedupMode.Items.Count > 0 Then _cmbDedupMode.SelectedIndex = 0
                _txtKeyword.Text = ""
            Finally
                _isSuppressingEvents = False
            End Try
            Await RunQueryAndRenderAsync()
        End Sub

        Private Async Sub OnRefreshClick(sender As Object, e As EventArgs)
            Await ReloadFilterChoicesAndQueryAsync()
        End Sub

        Private Async Sub OnBulkScanClick(sender As Object, e As EventArgs)
            Dim initDate As String = ""
            If _dtpFrom.Checked AndAlso _dtpTo.Checked AndAlso _dtpFrom.Value.Date = _dtpTo.Value.Date Then
                initDate = _dtpFrom.Value.ToString("yyyy_MM_dd", CultureInfo.InvariantCulture)
            End If
            Using dlg As New PhotoExifScanDialog(_cfg, initDate)
                dlg.ShowDialog(Me)
            End Using
            Await ReloadFilterChoicesAndQueryAsync()
        End Sub

        Private Sub OnHeaderExportCsvClick(sender As Object, e As EventArgs)
            Select Case _tabMain.SelectedIndex
                Case 0
                    OnExportDistCsvClick(sender, e)
                Case 1
                    OnExportCrossCsvClick(sender, e)
                Case Else
                    OnExportDetailCsvClick(sender, e)
            End Select
        End Sub

        Private Sub OnExportDistCsvClick(sender As Object, e As EventArgs)
            If _currentDistRows Is Nothing OrElse _currentDistRows.Count = 0 Then
                MessageBox.Show(Me, "出力対象の分布データがありません。", "CSV出力", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim sel As KeyLabelItem = TryCast(_lstDimensions.SelectedItem, KeyLabelItem)
            Dim dimLabel As String = If(sel IsNot Nothing, sel.Label, "分布")
            Dim defaultName As String = String.Format("PhotoStats_分布_{0}_{1:yyyyMMdd_HHmm}.csv", SanitizeFileName(dimLabel), DateTime.Now)
            Using sfd As New SaveFileDialog()
                sfd.Title = "項目別ランキング＆分布表を CSV 出力"
                sfd.Filter = "CSV ファイル (*.csv)|*.csv"
                sfd.FileName = defaultName
                If sfd.ShowDialog(Me) = DialogResult.OK Then
                    Try
                        PhotoExifRepository.ExportDistributionCsv(sfd.FileName, dimLabel, _currentDistRows)
                        _lblStatusBar.Text = "CSV 出力完了: " & sfd.FileName
                        MessageBox.Show(Me, "CSV を出力しました（Excel でそのまま開ける UTF-8 BOM 形式）。" & Environment.NewLine & sfd.FileName,
                                        "CSV出力完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Catch ex As Exception
                        MessageBox.Show(Me, "CSV 出力に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End If
            End Using
        End Sub

        Private Sub OnExportCrossCsvClick(sender As Object, e As EventArgs)
            If _currentCrossResult Is Nothing OrElse _currentCrossResult.Rows.Count = 0 Then
                MessageBox.Show(Me, "出力対象のクロス集計データがありません。", "CSV出力", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim defaultName As String = String.Format("PhotoStats_クロス集計_{0}x{1}_{2:yyyyMMdd_HHmm}.csv",
                                                      SanitizeFileName(_currentCrossResult.RowDimensionLabel),
                                                      SanitizeFileName(_currentCrossResult.ColDimensionLabel),
                                                      DateTime.Now)
            Using sfd As New SaveFileDialog()
                sfd.Title = "クロス集計表を CSV 出力"
                sfd.Filter = "CSV ファイル (*.csv)|*.csv"
                sfd.FileName = defaultName
                If sfd.ShowDialog(Me) = DialogResult.OK Then
                    Try
                        PhotoExifRepository.ExportCrossTabCsv(sfd.FileName, _currentCrossResult)
                        _lblStatusBar.Text = "CSV 出力完了: " & sfd.FileName
                        MessageBox.Show(Me, "クロス集計 CSV を出力しました。" & Environment.NewLine & sfd.FileName,
                                        "CSV出力完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Catch ex As Exception
                        MessageBox.Show(Me, "CSV 出力に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End If
            End Using
        End Sub

        Private Sub OnExportDetailCsvClick(sender As Object, e As EventArgs)
            If _currentRecords Is Nothing OrElse _currentRecords.Count = 0 Then
                MessageBox.Show(Me, "出力対象の写真明細データがありません。", "CSV出力", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            Dim defaultName As String = String.Format("PhotoStats_写真明細_{0:yyyyMMdd_HHmm}.csv", DateTime.Now)
            Using sfd As New SaveFileDialog()
                sfd.Title = "写真明細一覧を CSV 出力"
                sfd.Filter = "CSV ファイル (*.csv)|*.csv"
                sfd.FileName = defaultName
                If sfd.ShowDialog(Me) = DialogResult.OK Then
                    Try
                        PhotoExifRepository.ExportDetailRecordsCsv(sfd.FileName, _currentRecords)
                        _lblStatusBar.Text = "CSV 出力完了: " & sfd.FileName
                        MessageBox.Show(Me, String.Format("写真明細 {0:N0} 件を CSV 出力しました。", _currentRecords.Count) & Environment.NewLine & sfd.FileName,
                                        "CSV出力完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Catch ex As Exception
                        MessageBox.Show(Me, "CSV 出力に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End Try
                End If
            End Using
        End Sub

        Private Sub OnOpenSelectedPhotoFolderClick(sender As Object, e As EventArgs)
            If _dgvDetails.SelectedRows.Count = 0 Then Return
            Dim rec As PhotoExifRecord = TryCast(_dgvDetails.SelectedRows(0).Tag, PhotoExifRecord)
            If rec Is Nothing Then Return
            Try
                If Not String.IsNullOrWhiteSpace(rec.FilePath) AndAlso File.Exists(rec.FilePath) Then
                    Process.Start(New ProcessStartInfo() With {
                        .FileName = "explorer.exe",
                        .Arguments = "/select,""" & rec.FilePath & """",
                        .UseShellExecute = True
                    })
                ElseIf Not String.IsNullOrWhiteSpace(rec.FolderPath) AndAlso Directory.Exists(rec.FolderPath) Then
                    Process.Start(New ProcessStartInfo() With {.FileName = rec.FolderPath, .UseShellExecute = True})
                Else
                    MessageBox.Show(Me, "対象のファイルまたはフォルダがディスク上に存在しません。", "フォルダを開く", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If
            Catch ex As Exception
                MessageBox.Show(Me, "エクスプローラーを起動できませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub SetBusyState(busy As Boolean, statusText As String)
            If _btnApplyFilter IsNot Nothing Then _btnApplyFilter.Enabled = Not busy
            If _btnRefresh IsNot Nothing Then _btnRefresh.Enabled = Not busy
            If _btnBulkScan IsNot Nothing Then _btnBulkScan.Enabled = Not busy
            If _lblStatusBar IsNot Nothing Then _lblStatusBar.Text = statusText
            Me.Cursor = If(busy, Cursors.WaitCursor, Cursors.Default)
        End Sub

        Private Shared Sub SelectComboByKey(cmb As ComboBox, key As String)
            If cmb Is Nothing Then Return
            For i As Integer = 0 To cmb.Items.Count - 1
                Dim it As KeyLabelItem = TryCast(cmb.Items(i), KeyLabelItem)
                If it IsNot Nothing AndAlso String.Equals(it.Key, key, StringComparison.OrdinalIgnoreCase) Then
                    cmb.SelectedIndex = i
                    Return
                End If
            Next
            If cmb.Items.Count > 0 Then cmb.SelectedIndex = 0
        End Sub

        Private Shared Function SanitizeFileName(raw As String) As String
            Dim s As String = If(raw, "").Trim()
            For Each ch In Path.GetInvalidFileNameChars()
                s = s.Replace(ch, "_"c)
            Next
            Return If(String.IsNullOrWhiteSpace(s), "data", s)
        End Function

    End Class

End Namespace
