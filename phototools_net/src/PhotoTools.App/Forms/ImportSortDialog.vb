Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ImportSortDialog.vb
'   取込直後の写真をサムネイル・拡大プレビュー・連写グループ単位で目視確認し、ドラッグやショートカットで被写体別フォルダへ高速仕分けする専用画面。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 取込直後の写真をサムネイル・拡大プレビュー・連写グループ単位で目視確認し、ドラッグやショートカットで被写体別フォルダへ高速仕分けする専用画面。
    ''' </summary>
    Public Class ImportSortDialog

        ''' <summary>
        ''' Staging・元に戻す（Undo）履歴・ステップ（StagingUndoStep）を表すクラス。
        ''' </summary>
        Private Class StagingUndoStep
            Public Property Description As String = ""
            Public Property Changes As List(Of Tuple(Of ImportSortShot, String)) = New List(Of Tuple(Of ImportSortShot, String))()
        End Class

        ''' <summary>
        ''' サムネイル・バッチ処理・結果（ThumbBatchResult）を表すクラス。
        ''' </summary>
        Private Class ThumbBatchResult
            Public Property ShotId As String = ""
            Public Property CacheKey As String = ""
            Public Property Bitmap As Bitmap
        End Class

        ''' <summary>
        ''' フォルダ・件数・統計情報（FolderCountStats）を表すクラス。
        ''' </summary>
        Private Class FolderCountStats
            Public CurrentCount As Integer
            Public OriginalCount As Integer
            Public IncomingCount As Integer
        End Class

        Private ReadOnly _rootFolder As String
        Private ReadOnly _rawRootFolder As String
        Private ReadOnly _cfg As AppConfig
        Private _workspace As ImportSortWorkspace
        Private _currentFolderRel As String = ""
        Private _displayedShots As List(Of ImportSortShot) = New List(Of ImportSortShot)()
        Private ReadOnly _shotItemMap As Dictionary(Of String, ListViewItem) = New Dictionary(Of String, ListViewItem)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _uncachedShotIds As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _cutShotIds As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _stagingUndoStack As Stack(Of StagingUndoStep) = New Stack(Of StagingUndoStep)()

        Private _thumbWidth As Integer = 168
        Private _thumbHeight As Integer = 126
        Private _imageList As ImageList
        Private ReadOnly _thumbCache As Dictionary(Of String, Bitmap) = New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private Const MaxThumbCacheCount As Integer = 1200
        Private _thumbLoadGen As Integer = 0
        Private _thumbLoadCts As CancellationTokenSource

        Private _previewGen As Integer = 0
        Private _previewBitmap As Bitmap
        Private _previewBitmapOwned As Boolean = False
        Private _previewDecodeTimer As System.Windows.Forms.Timer
        Private _pendingPreviewShot As ImportSortShot = Nothing
        Private _previewCts As CancellationTokenSource = Nothing
        Private ReadOnly _previewCache As Dictionary(Of String, Bitmap) = New Dictionary(Of String, Bitmap)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly _previewCacheOrder As LinkedList(Of String) = New LinkedList(Of String)()
        Private Const MaxPreviewCacheCount As Integer = 40

        Private _cachedLatestUndoBatch As ImportSortUndoBatch = Nothing

        Private _isUpdatingUi As Boolean = False
        Private _isUpdatingSelection As Boolean = False
        Private _isBusyExecuting As Boolean = False
        Private _hasCommittedChanges As Boolean = False

        Private _dropHighlightNode As TreeNode = Nothing
        Private _dropHighlightPrevBack As Color = Color.Empty
        Private _dropHighlightPrevFore As Color = Color.Empty
        Private _dragHoverExpandNode As TreeNode = Nothing

        Private _pnlProgressOverlay As Panel = Nothing
        Private _lblOverlayTitle As Label = Nothing
        Private _lblOverlayCount As Label = Nothing
        Private _prgOverlay As ProgressBar = Nothing
        Private _lblOverlayDetail As Label = Nothing
        Private _lblOverlaySubInfo As Label = Nothing
        Private _progressElapsedTimer As System.Windows.Forms.Timer = Nothing
        Private _progressStartedUtc As DateTime = DateTime.UtcNow
        Private _overlayBaseSubInfo As String = ""

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property HasCommittedFileChanges As Boolean
            Get
                Return _hasCommittedChanges
            End Get
            Private Set(value As Boolean)
                _hasCommittedChanges = value
            End Set
        End Property

        ''' <summary>
        ''' ImportSortDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _rootFolder = ""
            _rawRootFolder = ""
            _cfg = New AppConfig()
            InitializeComponent()
            InitCommon()
        End Sub

        ''' <summary>
        ''' ImportSortDialog のインスタンスを初期化する（引数: importDateFolder、cfg、rawDateFolder）。
        ''' </summary>
        Public Sub New(importDateFolder As String, cfg As AppConfig, Optional rawDateFolder As String = "")
            _rootFolder = ConfigService.NormalizeDirPath(importDateFolder)
            _rawRootFolder = ConfigService.NormalizeDirPath(rawDateFolder)
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
            InitCommon()
        End Sub

        ''' <summary>
        ''' 共通について初期化する。
        ''' </summary>
        Private Sub InitCommon()
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicImportSort)
            If pnlHeader IsNot Nothing AndAlso btnReload IsNot Nothing AndAlso pnlHeader.Controls("btnContextHelp") Is Nothing Then
                If lblHeaderStats IsNot Nothing Then
                    lblHeaderStats.Width = Math.Max(260, lblHeaderStats.Width - 92)
                End If
                Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicImportSort, "? ヘルプ", 84, 30, darkTheme:=True)
                btnHelp.Name = "btnContextHelp"
                btnHelp.Anchor = AnchorStyles.Top Or AnchorStyles.Right
                btnHelp.Location = New System.Drawing.Point(btnReload.Left - 92, btnReload.Top)
                pnlHeader.Controls.Add(btnHelp)
            End If
            Try
                Dim appIcon As Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try

            Try
                Dim prop As PropertyInfo = GetType(Control).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic)
                If prop IsNot Nothing Then
                    prop.SetValue(lvShots, True, Nothing)
                    prop.SetValue(tvFolders, True, Nothing)
                End If
            Catch
            End Try

            Me.KeyPreview = True
            txtPairedFiles.TabStop = False

            _previewDecodeTimer = New System.Windows.Forms.Timer() With {.Interval = 65}
            AddHandler _previewDecodeTimer.Tick, AddressOf PreviewDecodeTimer_Tick

            InitProgressOverlay()

            _isUpdatingUi = True
            Try
                cmbThumbSize.Items.Clear()
                cmbThumbSize.Items.Add("小 (128×96)")
                cmbThumbSize.Items.Add("中 (168×126)")
                cmbThumbSize.Items.Add("大 (224×168)")
                cmbThumbSize.SelectedIndex = 1
            Finally
                _isUpdatingUi = False
            End Try
        End Sub

        ''' <summary>
        ''' 進捗・Overlayについて初期化する。
        ''' </summary>
        Private Sub InitProgressOverlay()
            _pnlProgressOverlay = New Panel() With {
                .Size = New Size(560, 178),
                .BackColor = Color.White,
                .BorderStyle = BorderStyle.FixedSingle,
                .Visible = False
            }

            Dim pnlAccent As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 5,
                .BackColor = Color.FromArgb(37, 99, 235)
            }

            _lblOverlayTitle = New Label() With {
                .Location = New Point(20, 18),
                .Size = New Size(518, 26),
                .Font = New Font("Yu Gothic UI", 11.0F, FontStyle.Bold, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(15, 23, 42),
                .Text = "処理中..."
            }

            _lblOverlayCount = New Label() With {
                .Location = New Point(20, 48),
                .Size = New Size(518, 22),
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(37, 99, 235),
                .Text = ""
            }

            _prgOverlay = New ProgressBar() With {
                .Location = New Point(20, 76),
                .Size = New Size(518, 24),
                .Style = ProgressBarStyle.Continuous,
                .Minimum = 0,
                .Maximum = 100,
                .Value = 0
            }

            _lblOverlayDetail = New Label() With {
                .Location = New Point(20, 110),
                .Size = New Size(518, 22),
                .AutoEllipsis = True,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(30, 41, 59),
                .Text = ""
            }

            _lblOverlaySubInfo = New Label() With {
                .Location = New Point(20, 138),
                .Size = New Size(518, 20),
                .AutoEllipsis = True,
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point),
                .ForeColor = Color.FromArgb(100, 116, 139),
                .Text = ""
            }

            _pnlProgressOverlay.Controls.Add(_lblOverlaySubInfo)
            _pnlProgressOverlay.Controls.Add(_lblOverlayDetail)
            _pnlProgressOverlay.Controls.Add(_prgOverlay)
            _pnlProgressOverlay.Controls.Add(_lblOverlayCount)
            _pnlProgressOverlay.Controls.Add(_lblOverlayTitle)
            _pnlProgressOverlay.Controls.Add(pnlAccent)
            Me.Controls.Add(_pnlProgressOverlay)

            _progressElapsedTimer = New System.Windows.Forms.Timer() With {.Interval = 250}
            AddHandler _progressElapsedTimer.Tick, AddressOf ProgressElapsedTimer_Tick
        End Sub

        ''' <summary>
        ''' Center・進捗・Overlayに関する処理を実行する。
        ''' </summary>
        Private Sub CenterProgressOverlay()
            If _pnlProgressOverlay Is Nothing OrElse _pnlProgressOverlay.IsDisposed Then Return
            Dim x As Integer = Math.Max(12, (Me.ClientSize.Width - _pnlProgressOverlay.Width) \ 2)
            Dim y As Integer = Math.Max(48, (Me.ClientSize.Height - _pnlProgressOverlay.Height) \ 2)
            _pnlProgressOverlay.Location = New Point(x, y)
        End Sub

        ''' <summary>
        ''' Resizeについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            CenterProgressOverlay()
        End Sub

        ''' <summary>
        ''' Overlay・サブ・写真情報について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshOverlaySubInfo()
            If _lblOverlaySubInfo Is Nothing OrElse _lblOverlaySubInfo.IsDisposed Then Return
            Dim elapsed As TimeSpan = DateTime.UtcNow - _progressStartedUtc
            Dim elapsedText As String = String.Format("経過時間: {0:00}:{1:00}", CInt(Math.Floor(elapsed.TotalMinutes)), elapsed.Seconds)
            If String.IsNullOrWhiteSpace(_overlayBaseSubInfo) Then
                _lblOverlaySubInfo.Text = elapsedText
            Else
                _lblOverlaySubInfo.Text = _overlayBaseSubInfo & "  |  " & elapsedText
            End If
        End Sub

        ''' <summary>
        ''' 進捗・Elapsed・タイマー（ProgressElapsedTimer）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Sub ProgressElapsedTimer_Tick(sender As Object, e As EventArgs)
            If IsDisposed OrElse Disposing Then Return
            RefreshOverlaySubInfo()
        End Sub

        ''' <summary>
        ''' 進捗・Overlayについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Sub ShowProgressOverlay(title As String,
                                        countText As String,
                                        detailText As String,
                                        isMarquee As Boolean,
                                        Optional maxVal As Integer = 100,
                                        Optional baseSubInfo As String = "")
            If IsDisposed OrElse Disposing OrElse _pnlProgressOverlay Is Nothing Then Return
            _progressStartedUtc = DateTime.UtcNow
            _overlayBaseSubInfo = If(baseSubInfo, "")
            _lblOverlayTitle.Text = title
            _lblOverlayCount.Text = countText
            _lblOverlayDetail.Text = detailText

            If isMarquee Then
                _prgOverlay.Style = ProgressBarStyle.Marquee
                _prgOverlay.MarqueeAnimationSpeed = 30
                prgMove.Style = ProgressBarStyle.Marquee
                prgMove.MarqueeAnimationSpeed = 30
            Else
                _prgOverlay.Style = ProgressBarStyle.Continuous
                _prgOverlay.Minimum = 0
                _prgOverlay.Maximum = Math.Max(1, maxVal)
                _prgOverlay.Value = 0
                prgMove.Style = ProgressBarStyle.Continuous
                prgMove.Minimum = 0
                prgMove.Maximum = Math.Max(1, maxVal)
                prgMove.Value = 0
            End If
            prgMove.Visible = True

            RefreshOverlaySubInfo()
            CenterProgressOverlay()
            _pnlProgressOverlay.Visible = True
            _pnlProgressOverlay.BringToFront()
            _pnlProgressOverlay.Refresh()
            If _progressElapsedTimer IsNot Nothing Then _progressElapsedTimer.Start()
        End Sub

        ''' <summary>
        ''' 進捗・Overlayについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateProgressOverlay(completed As Integer,
                                          total As Integer,
                                          countText As String,
                                          detailText As String,
                                          Optional baseSubInfo As String = Nothing)
            If IsDisposed OrElse Disposing OrElse _pnlProgressOverlay Is Nothing Then Return
            Dim safeMax As Integer = Math.Max(1, total)
            Dim safeVal As Integer = Math.Max(0, Math.Min(safeMax, completed))

            If _prgOverlay.Style <> ProgressBarStyle.Continuous Then
                _prgOverlay.Style = ProgressBarStyle.Continuous
            End If
            _prgOverlay.Maximum = safeMax
            _prgOverlay.Value = safeVal

            If prgMove.Style <> ProgressBarStyle.Continuous Then
                prgMove.Style = ProgressBarStyle.Continuous
            End If
            prgMove.Maximum = safeMax
            prgMove.Value = safeVal

            _lblOverlayCount.Text = countText
            _lblOverlayDetail.Text = detailText
            If baseSubInfo IsNot Nothing Then
                _overlayBaseSubInfo = baseSubInfo
            End If
            RefreshOverlaySubInfo()
        End Sub

        ''' <summary>
        ''' 進捗・Overlayについて表示要素を非表示にする。
        ''' </summary>
        Private Sub HideProgressOverlay()
            If _progressElapsedTimer IsNot Nothing Then
                _progressElapsedTimer.Stop()
            End If
            If _pnlProgressOverlay IsNot Nothing AndAlso Not _pnlProgressOverlay.IsDisposed Then
                _pnlProgressOverlay.Visible = False
            End If
            If prgMove IsNot Nothing AndAlso Not prgMove.IsDisposed Then
                prgMove.Visible = False
            End If
        End Sub

        ''' <summary>
        ''' フォームの初回読み込み時に初期データ設定と表示準備を行う。
        ''' </summary>
        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            UiToolTipService.Attach(Me)
            LoadWorkspaceAsync(preserveFolderRel:=False)
        End Sub

        ''' <summary>
        ''' 作業領域について非同期で読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Private Async Sub LoadWorkspaceAsync(preserveFolderRel As Boolean)
            CancelThumbnailLoading()
            CancelPreviewLoading()
            Dim prevRel As String = If(preserveFolderRel, _currentFolderRel, "")

            _stagingUndoStack.Clear()
            _cutShotIds.Clear()
            lblStatusMessage.Text = "取込元フォルダとサブフォルダをスキャン中..."
            lblEmptyState.Text = "フォルダをスキャンしています..."
            lblEmptyState.Visible = True
            lblEmptyState.BringToFront()
            SetWorkingBusy(True)
            ShowProgressOverlay(
                "フォルダ構成を読み込んでいます...",
                "取込元・サブフォルダ・RAW連動をスキャン中",
                If(_rootFolder, ""),
                isMarquee:=True,
                baseSubInfo:="しばらくお待ちください")

            Dim ws As ImportSortWorkspace = Nothing
            Dim latestUndo As ImportSortUndoBatch = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim scanTuple As Tuple(Of ImportSortWorkspace, ImportSortUndoBatch) = Await Task.Run(
                    Function()
                        Dim scanned As ImportSortWorkspace = ImportSortService.ScanWorkspace(_rootFolder, _cfg, _rawRootFolder)
                        Dim undoBatch As ImportSortUndoBatch = ImportSortService.GetLatestUndoBatchForRoot(_rootFolder, _cfg)
                        Return Tuple.Create(scanned, undoBatch)
                    End Function)
                ws = scanTuple.Item1
                latestUndo = scanTuple.Item2
            Catch ex As Exception
                AppLogger.WriteError("ImportSortDialog", ex, "ScanWorkspace")
                ws = New ImportSortWorkspace() With {.RootFolder = _rootFolder, .RawRootFolder = _rawRootFolder, .RootDisplayName = Path.GetFileName(_rootFolder)}
                latestUndo = Nothing
            Finally
                HideProgressOverlay()
                SetWorkingBusy(False)
            End Try

            If IsDisposed OrElse Disposing Then Return

            _workspace = ws
            _cachedLatestUndoBatch = latestUndo
            lblRootBadge.Text = If(_workspace.HasRawRoot,
                                   String.Format("対象: {0}  [+ RAW連動: {1}]", _workspace.RootFolder, _workspace.RawRootFolder),
                                   String.Format("対象: {0}", _workspace.RootFolder))
            Me.Text = String.Format("Step 2: 取込後ファイル仕分け支援 - {0}", _workspace.RootDisplayName)

            If preserveFolderRel AndAlso ImportSortService.FindFolderNode(_workspace, prevRel) IsNot Nothing Then
                _currentFolderRel = prevRel
            Else
                _currentFolderRel = ""
            End If

            RebuildFolderTree()
            RefreshShotsViewAsync(preferredFocusShotId:="")
            UpdateAllSummariesAndButtons()
            If lvShots.CanFocus Then lvShots.Focus()
            SetStatusMessage("左ツリーへドラッグ＆ドロップ、Ctrl+X/Ctrl+V、1〜9キーで仕分け、Delキーで削除予定にできます。")
        End Sub

        ''' <summary>
        ''' 作業用段階・処理中状態について対象の値を設定する。
        ''' </summary>
        Private Sub SetWorkingBusy(busy As Boolean)
            _isBusyExecuting = busy
            Me.UseWaitCursor = busy
            btnReload.Enabled = Not busy
            btnAddSeqFolder.Enabled = Not busy
            btnAddNamedFolder.Enabled = Not busy
            btnRenameFolder.Enabled = Not busy
            btnDeleteVirtualFolder.Enabled = Not busy
            btnDeleteSelected.Enabled = Not busy
            tvFolders.Enabled = Not busy
            lvShots.Enabled = Not busy
            If busy Then
                btnExecuteMove.Enabled = False
                btnRealFileUndo.Enabled = False
                btnStagingUndo.Enabled = False
            Else
                UpdateAllSummariesAndButtons()
            End If
        End Sub

        ''' <summary>
        ''' ステータス・送付メッセージについて対象の値を設定する。
        ''' </summary>
        Private Sub SetStatusMessage(msg As String)
            If lblStatusMessage IsNot Nothing AndAlso Not lblStatusMessage.IsDisposed Then
                lblStatusMessage.Text = msg
            End If
        End Sub

        ' ====================================================================
        ' フォルダツリー構築・件数更新
        ' ====================================================================
        ''' <summary>
        ''' Rebuild・フォルダ・フォルダツリーに関する処理を実行する。
        ''' </summary>
        Private Sub RebuildFolderTree()
            If _workspace Is Nothing Then Return
            _isUpdatingUi = True
            tvFolders.BeginUpdate()
            Try
                ' 展開状態を記憶
                Dim collapsedRels As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                CollectCollapsedRelPaths(tvFolders.Nodes, collapsedRels)

                tvFolders.Nodes.Clear()
                Dim treeMap As New Dictionary(Of String, TreeNode)(StringComparer.OrdinalIgnoreCase)

                Dim rootInfo As ImportSortFolderNode = ImportSortService.FindFolderNode(_workspace, "")
                If rootInfo Is Nothing Then
                    rootInfo = New ImportSortFolderNode() With {
                        .RelPath = "",
                        .Name = _workspace.RootDisplayName,
                        .ExistsOnDisk = Directory.Exists(_workspace.RootFolder)
                    }
                    _workspace.Folders.Insert(0, rootInfo)
                End If

                Dim statsMap As Dictionary(Of String, FolderCountStats) = BuildFolderCountStatsMap()

                Dim rootNode As New TreeNode(FormatTreeNodeLabel(rootInfo, statsMap)) With {
                    .Tag = rootInfo.RelPath,
                    .ForeColor = Color.FromArgb(15, 23, 42)
                }
                tvFolders.Nodes.Add(rootNode)
                treeMap("") = rootNode

                Dim trashInfo As ImportSortFolderNode = Nothing
                For Each f In _workspace.Folders
                    If f.IsRoot Then Continue For
                    If f.IsTrash Then
                        trashInfo = f
                        Continue For
                    End If
                    Dim parentRel As String = ImportSortService.GetParentRelPath(f.RelPath)
                    Dim parentTn As TreeNode = Nothing
                    If Not treeMap.TryGetValue(parentRel, parentTn) Then
                        parentTn = rootNode
                    End If

                    Dim tn As New TreeNode(FormatTreeNodeLabel(f, statsMap)) With {
                        .Tag = f.RelPath,
                        .ForeColor = If(f.ExistsOnDisk, Color.FromArgb(30, 41, 59), Color.FromArgb(37, 99, 235))
                    }
                    parentTn.Nodes.Add(tn)
                    treeMap(f.RelPath) = tn
                Next

                If trashInfo IsNot Nothing Then
                    Dim trashNode As New TreeNode(FormatTreeNodeLabel(trashInfo, statsMap)) With {
                        .Tag = trashInfo.RelPath,
                        .ForeColor = Color.FromArgb(185, 28, 28)
                    }
                    tvFolders.Nodes.Add(trashNode)
                    treeMap(trashInfo.RelPath) = trashNode
                End If

                tvFolders.ExpandAll()
                For Each kv In treeMap
                    If collapsedRels.Contains(kv.Key) AndAlso Not String.IsNullOrWhiteSpace(kv.Key) Then
                        kv.Value.Collapse()
                    End If
                Next

                Dim selectNode As TreeNode = Nothing
                If treeMap.TryGetValue(_currentFolderRel, selectNode) Then
                    tvFolders.SelectedNode = selectNode
                Else
                    _currentFolderRel = ""
                    tvFolders.SelectedNode = rootNode
                End If
            Finally
                tvFolders.EndUpdate()
                _isUpdatingUi = False
            End Try
        End Sub

        ''' <summary>
        ''' Collapsed・Rel・Pathsについて対象データを収集する。
        ''' </summary>
        Private Sub CollectCollapsedRelPaths(nodes As TreeNodeCollection, collapsedSet As HashSet(Of String))
            For Each tn As TreeNode In nodes
                Dim rel As String = TryCast(tn.Tag, String)
                If rel IsNot Nothing AndAlso tn.Nodes.Count > 0 AndAlso Not tn.IsExpanded Then
                    collapsedSet.Add(rel)
                End If
                If tn.Nodes.Count > 0 Then
                    CollectCollapsedRelPaths(tn.Nodes, collapsedSet)
                End If
            Next
        End Sub

        ''' <summary>
        ''' フォルダ・件数・統計情報・マップについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Function BuildFolderCountStatsMap() As Dictionary(Of String, FolderCountStats)
            Dim statsMap As New Dictionary(Of String, FolderCountStats)(StringComparer.OrdinalIgnoreCase)
            If _workspace Is Nothing OrElse _workspace.Shots Is Nothing Then Return statsMap

            For Each s In _workspace.Shots
                Dim curRel As String = If(s.CurrentFolderRel, "")
                Dim origRel As String = If(s.OriginalFolderRel, "")

                Dim curStat As FolderCountStats = Nothing
                If Not statsMap.TryGetValue(curRel, curStat) Then
                    curStat = New FolderCountStats()
                    statsMap(curRel) = curStat
                End If
                curStat.CurrentCount += 1

                If String.Equals(curRel, origRel, StringComparison.OrdinalIgnoreCase) Then
                    curStat.OriginalCount += 1
                Else
                    curStat.IncomingCount += 1
                    Dim origStat As FolderCountStats = Nothing
                    If Not statsMap.TryGetValue(origRel, origStat) Then
                        origStat = New FolderCountStats()
                        statsMap(origRel) = origStat
                    End If
                    origStat.OriginalCount += 1
                End If
            Next
            Return statsMap
        End Function

        ''' <summary>
        ''' フォルダ・ツリーノード・マップについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Function BuildFolderNodeMap() As Dictionary(Of String, ImportSortFolderNode)
            Dim map As New Dictionary(Of String, ImportSortFolderNode)(StringComparer.OrdinalIgnoreCase)
            If _workspace Is Nothing OrElse _workspace.Folders Is Nothing Then Return map
            For Each f In _workspace.Folders
                If f IsNot Nothing Then
                    map(If(f.RelPath, "")) = f
                End If
            Next
            Return map
        End Function

        ''' <summary>
        ''' フォルダツリー・ツリーノード・Labels・Placeについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshTreeNodeLabelsInPlace()
            If _workspace Is Nothing Then Return
            Dim statsMap As Dictionary(Of String, FolderCountStats) = BuildFolderCountStatsMap()
            Dim folderMap As Dictionary(Of String, ImportSortFolderNode) = BuildFolderNodeMap()
            tvFolders.BeginUpdate()
            Try
                UpdateTreeNodeLabelsRecursive(tvFolders.Nodes, folderMap, statsMap)
            Finally
                tvFolders.EndUpdate()
            End Try
        End Sub

        ''' <summary>
        ''' フォルダツリー・ツリーノード・Labels・Recursiveについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateTreeNodeLabelsRecursive(nodes As TreeNodeCollection,
                                                  folderMap As Dictionary(Of String, ImportSortFolderNode),
                                                  statsMap As Dictionary(Of String, FolderCountStats))
            For Each tn As TreeNode In nodes
                Dim rel As String = If(TryCast(tn.Tag, String), "")
                Dim info As ImportSortFolderNode = Nothing
                If folderMap.TryGetValue(rel, info) AndAlso info IsNot Nothing Then
                    Dim newText As String = FormatTreeNodeLabel(info, statsMap)
                    If Not String.Equals(tn.Text, newText, StringComparison.Ordinal) Then
                        tn.Text = newText
                    End If
                End If
                If tn.Nodes.Count > 0 Then
                    UpdateTreeNodeLabelsRecursive(tn.Nodes, folderMap, statsMap)
                End If
            Next
        End Sub

        ''' <summary>
        ''' フォルダツリー・ツリーノード・ラベルについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Function FormatTreeNodeLabel(folderInfo As ImportSortFolderNode,
                                             statsMap As Dictionary(Of String, FolderCountStats)) As String
            Dim rel As String = If(folderInfo.RelPath, "")
            Dim curCnt As Integer = 0
            Dim origCnt As Integer = 0
            Dim incomingCnt As Integer = 0

            Dim st As FolderCountStats = Nothing
            If statsMap IsNot Nothing AndAlso statsMap.TryGetValue(rel, st) AndAlso st IsNot Nothing Then
                curCnt = st.CurrentCount
                origCnt = st.OriginalCount
                incomingCnt = st.IncomingCount
            End If

            If folderInfo.IsTrash Then
                Return String.Format("🗑 {0}  ({1}件)", folderInfo.Name, curCnt)
            End If

            Dim prefix As String = If(folderInfo.ShortcutIndex >= 1 AndAlso folderInfo.ShortcutIndex <= 9,
                                      String.Format("[{0}] ", folderInfo.ShortcutIndex),
                                      "")
            Dim newTag As String = If(Not folderInfo.ExistsOnDisk AndAlso Not folderInfo.IsRoot, " [新規]", "")
            Dim delta As Integer = curCnt - origCnt

            If delta > 0 Then
                Return String.Format("{0}{1}{2}  ({3}件 / +{4})", prefix, folderInfo.Name, newTag, curCnt, delta)
            ElseIf delta < 0 Then
                Return String.Format("{0}{1}{2}  ({3}件 / {4})", prefix, folderInfo.Name, newTag, curCnt, delta)
            ElseIf incomingCnt > 0 Then
                Return String.Format("{0}{1}{2}  ({3}件 / 入+{4})", prefix, folderInfo.Name, newTag, curCnt, incomingCnt)
            End If
            Return String.Format("{0}{1}{2}  ({3}件)", prefix, folderInfo.Name, newTag, curCnt)
        End Function

        ' ====================================================================
        ' サムネイル一覧表示・高速非ロック並列生成
        ' ====================================================================
        ''' <summary>
        ''' サムネイル・Loadingについて実行中の処理にキャンセルを要求する。
        ''' </summary>
        Private Sub CancelThumbnailLoading()
            _thumbLoadGen += 1
            If _thumbLoadCts IsNot Nothing Then
                Try
                    _thumbLoadCts.Cancel()
                Catch
                End Try
                Try
                    _thumbLoadCts.Dispose()
                Catch
                End Try
                _thumbLoadCts = Nothing
            End If
        End Sub

        ''' <summary>
        ''' 画像・一覧について使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeImageList()
            lvShots.LargeImageList = Nothing
            If _imageList IsNot Nothing Then
                Try
                    _imageList.Images.Clear()
                Catch
                End Try
                Try
                    _imageList.Dispose()
                Catch
                End Try
                _imageList = Nothing
            End If
        End Sub

        ''' <summary>
        ''' サムネイル・キャッシュについて内容や選択状態をクリアする。
        ''' </summary>
        Private Sub ClearThumbCache()
            If Not _previewBitmapOwned Then
                ReplacePreviewBitmap(Nothing, False)
            End If
            For Each kv In _thumbCache
                If kv.Value IsNot Nothing Then
                    Try
                        kv.Value.Dispose()
                    Catch
                    End Try
                End If
            Next
            _thumbCache.Clear()
            ClearPreviewCache()
        End Sub

        ''' <summary>
        ''' プレビュー・キャッシュについて内容や選択状態をクリアする。
        ''' </summary>
        Private Sub ClearPreviewCache()
            If Not _previewBitmapOwned Then
                ReplacePreviewBitmap(Nothing, False)
            End If
            For Each kv In _previewCache
                If kv.Value IsNot Nothing Then
                    Try
                        kv.Value.Dispose()
                    Catch
                    End Try
                End If
            Next
            _previewCache.Clear()
            _previewCacheOrder.Clear()
        End Sub

        ''' <summary>
        ''' プレビュー・Loadingについて実行中の処理にキャンセルを要求する。
        ''' </summary>
        Private Sub CancelPreviewLoading()
            _previewGen += 1
            _pendingPreviewShot = Nothing
            If _previewDecodeTimer IsNot Nothing Then
                _previewDecodeTimer.Stop()
            End If
            If _previewCts IsNot Nothing Then
                Try
                    _previewCts.Cancel()
                Catch
                End Try
                Try
                    _previewCts.Dispose()
                Catch
                End Try
                _previewCts = Nothing
            End If
        End Sub

        ''' <summary>
        ''' 現在選択中・パス・ヘッダーについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateCurrentPathHeader()
            If _workspace Is Nothing Then Return
            Dim isTrashView As Boolean = String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            Dim displayPathLabel As String
            If isTrashView Then
                displayPathLabel = "🗑 削除予定（確定時に Windows ごみ箱へ移動）"
            ElseIf String.IsNullOrWhiteSpace(_currentFolderRel) Then
                displayPathLabel = _workspace.RootDisplayName & " (日付ルート直下)"
            Else
                displayPathLabel = _workspace.RootDisplayName & "\" & _currentFolderRel
            End If
            Dim displayedFiles As Integer = 0
            For Each s In _displayedShots
                displayedFiles += s.FileCount
            Next
            lblCurrentPath.Text = String.Format("{0}  —  {1}ショット ({2}ファイル)", displayPathLabel, _displayedShots.Count, displayedFiles)
            btnGoUp.Enabled = (Not isTrashView AndAlso Not String.IsNullOrWhiteSpace(_currentFolderRel))
        End Sub

        ''' <summary>
        ''' 空・状態・現在選択中・フォルダについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Sub ShowEmptyStateForCurrentFolder()
            Dim isTrashView As Boolean = String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            If isTrashView Then
                lblEmptyState.Text = "削除予定のショットはありません。" & Environment.NewLine &
                                     "（不要な写真を選んで Del キー、またはここへドラッグ＆ドロップすると削除予定に入ります）"
            ElseIf String.IsNullOrWhiteSpace(_currentFolderRel) AndAlso Not chkShowOriginalView.Checked AndAlso
               _workspace IsNot Nothing AndAlso _workspace.Shots.Any(Function(s) s.IsPendingChange) Then
                lblEmptyState.Text = "日付ルート直下の写真はすべて仕分け・削除予定済みです。" & Environment.NewLine &
                                     "左ツリーで各フォルダを確認するか、「仕分け確定・一括実行」を実行してください。"
            Else
                lblEmptyState.Text = "このフォルダに表示する写真がありません。" & Environment.NewLine &
                                     "（他のフォルダから写真をドラッグ＆ドロップまたは Ctrl+V で移動できます）"
            End If
            lblEmptyState.Visible = True
            lblEmptyState.BringToFront()
        End Sub

        ''' <summary>
        ''' Displayed・ショット群・現在選択中・フォルダについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetDisplayedShotsForCurrentFolder() As List(Of ImportSortShot)
            If _workspace Is Nothing Then Return New List(Of ImportSortShot)()
            Dim isTrashView As Boolean = String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            Dim showOriginal As Boolean = chkShowOriginalView.Checked AndAlso Not isTrashView
            Dim list As New List(Of ImportSortShot)()
            For Each s In _workspace.Shots
                Dim matchRel As String = If(showOriginal, s.OriginalFolderRel, s.CurrentFolderRel)
                If String.Equals(matchRel, _currentFolderRel, StringComparison.OrdinalIgnoreCase) Then
                    list.Add(s)
                End If
            Next
            list.Sort(Function(a, b) ImportSortService.NaturalCompareStrings(a.BaseName, b.BaseName))
            Return list
        End Function

        ''' <summary>
        ''' Viewport・Anchor・インデックスについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetViewportAnchorIndex() As Integer
            If lvShots.Items.Count = 0 Then Return 0
            Try
                Dim probeYs As Integer() = New Integer() {32, 80, Math.Max(32, lvShots.ClientSize.Height \ 3)}
                Dim probeXs As Integer() = New Integer() {48, Math.Max(48, lvShots.ClientSize.Width \ 3), Math.Max(48, lvShots.ClientSize.Width \ 2)}
                For Each py In probeYs
                    For Each px In probeXs
                        Dim hit As ListViewItem = lvShots.GetItemAt(px, py)
                        If hit IsNot Nothing AndAlso hit.Index >= 0 Then
                            Return hit.Index
                        End If
                    Next
                Next
            Catch
            End Try
            If lvShots.FocusedItem IsNot Nothing AndAlso lvShots.FocusedItem.Index >= 0 Then
                Return Math.Max(0, lvShots.FocusedItem.Index - 8)
            End If
            Return 0
        End Function

        ''' <summary>
        ''' Pick・次・Uncached・バッチ処理に関する処理を実行する。
        ''' </summary>
        Private Function PickNextUncachedBatch(maxBatch As Integer) As List(Of ImportSortShot)
            Dim batch As New List(Of ImportSortShot)(maxBatch)
            If _uncachedShotIds.Count = 0 OrElse _displayedShots.Count = 0 Then Return batch

            Dim total As Integer = _displayedShots.Count
            Dim anchor As Integer = Math.Max(0, Math.Min(total - 1, GetViewportAnchorIndex()))

            ' 1) 現在見えている付近（anchor〜末尾）を最優先
            For i As Integer = anchor To total - 1
                Dim s As ImportSortShot = _displayedShots(i)
                If _uncachedShotIds.Remove(s.ShotId) Then
                    batch.Add(s)
                    If batch.Count >= maxBatch Then Return batch
                End If
            Next

            ' 2) 残りの先頭側（anchor-1 から上方向、または 0〜anchor-1）
            For i As Integer = anchor - 1 To 0 Step -1
                Dim s As ImportSortShot = _displayedShots(i)
                If _uncachedShotIds.Remove(s.ShotId) Then
                    batch.Add(s)
                    If batch.Count >= maxBatch Then Return batch
                End If
            Next

            Return batch
        End Function

        ''' <summary>
        ''' ショット群・表示について非同期で表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Async Sub RefreshShotsViewAsync(Optional preferredFocusShotId As String = "", Optional preferredIndex As Integer = -1)
            CancelThumbnailLoading()
            Dim gen As Integer = _thumbLoadGen
            _thumbLoadCts = New CancellationTokenSource()
            Dim token As CancellationToken = _thumbLoadCts.Token

            _displayedShots = GetDisplayedShotsForCurrentFolder()
            _shotItemMap.Clear()
            _uncachedShotIds.Clear()
            UpdateCurrentPathHeader()

            _isUpdatingSelection = True
            lvShots.BeginUpdate()
            Try
                lvShots.Items.Clear()
                DisposeImageList()

                If _displayedShots.Count = 0 Then
                    ShowEmptyStateForCurrentFolder()
                Else
                    lblEmptyState.Visible = False

                    Dim imgList As New ImageList()
                    imgList.ColorDepth = ColorDepth.Depth32Bit
                    imgList.ImageSize = New Size(_thumbWidth, _thumbHeight)
                    Dim ensureH As IntPtr = imgList.Handle

                    Dim placeholder As Bitmap = SampleImageService.CreatePlaceholderThumbnail(_thumbWidth, _thumbHeight, "読込中...")
                    Try
                        imgList.Images.Add(placeholder)
                    Finally
                        If imgList.HandleCreated Then placeholder.Dispose()
                    End Try

                    _imageList = imgList
                    lvShots.LargeImageList = imgList

                    Dim folderMap As Dictionary(Of String, ImportSortFolderNode) = BuildFolderNodeMap()
                    Dim itemsToAdd(_displayedShots.Count - 1) As ListViewItem
                    For i As Integer = 0 To _displayedShots.Count - 1
                        Dim shot As ImportSortShot = _displayedShots(i)
                        Dim imgIdx As Integer = 0
                        Dim cacheKey As String = BuildThumbCacheKey(shot.PreviewImagePath)
                        Dim cachedBmp As Bitmap = Nothing
                        If _thumbCache.TryGetValue(cacheKey, cachedBmp) AndAlso cachedBmp IsNot Nothing Then
                            imgIdx = imgList.Images.Count
                            imgList.Images.Add(cachedBmp)
                        Else
                            _uncachedShotIds.Add(shot.ShotId)
                        End If

                        Dim lvi As New ListViewItem(FormatShotTileText(shot), imgIdx) With {
                            .Tag = shot,
                            .ToolTipText = FormatShotTooltip(shot)
                        }
                        ApplyShotItemStyle(lvi, shot, folderMap)
                        itemsToAdd(i) = lvi
                        _shotItemMap(shot.ShotId) = lvi
                    Next
                    lvShots.Items.AddRange(itemsToAdd)
                End If
            Finally
                lvShots.EndUpdate()
            End Try

            Try
                If _displayedShots.Count > 0 Then
                    Dim focusIdx As Integer = -1
                    If Not String.IsNullOrWhiteSpace(preferredFocusShotId) Then
                        focusIdx = _displayedShots.FindIndex(Function(s) String.Equals(s.ShotId, preferredFocusShotId, StringComparison.OrdinalIgnoreCase))
                    ElseIf preferredIndex >= 0 Then
                        focusIdx = Math.Min(preferredIndex, _displayedShots.Count - 1)
                    Else
                        focusIdx = 0
                    End If

                    If focusIdx >= 0 AndAlso focusIdx < lvShots.Items.Count Then
                        lvShots.Items(focusIdx).Selected = True
                        lvShots.Items(focusIdx).Focused = True
                        lvShots.EnsureVisible(focusIdx)
                    End If
                End If
            Finally
                _isUpdatingSelection = False
            End Try

            UpdateRightPreviewForSelection()

            If _uncachedShotIds.Count = 0 Then Return

            Dim w As Integer = _thumbWidth
            Dim h As Integer = _thumbHeight
            Const BatchSize As Integer = 16
            Dim maxWorkers As Integer = Math.Min(6, Math.Max(2, Environment.ProcessorCount))

            While _uncachedShotIds.Count > 0
                If token.IsCancellationRequested OrElse IsDisposed OrElse Disposing OrElse gen <> _thumbLoadGen Then Return

                Dim batchSlice As List(Of ImportSortShot) = PickNextUncachedBatch(BatchSize)
                If batchSlice.Count = 0 Then Exit While

                Dim results As ThumbBatchResult() = Nothing
                Try
                    ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                    results = Await Task.Run(Function() As ThumbBatchResult()
                                                 Dim arr(batchSlice.Count - 1) As ThumbBatchResult
                                                 Dim pOpts As New ParallelOptions() With {
                                                     .MaxDegreeOfParallelism = maxWorkers,
                                                     .CancellationToken = token
                                                 }
                                                 Try
                                                     Parallel.For(0, batchSlice.Count, pOpts,
                                                         Sub(localIdx As Integer)
                                                             If token.IsCancellationRequested Then Return
                                                             Dim s As ImportSortShot = batchSlice(localIdx)
                                                             Dim bmp As Bitmap = Nothing
                                                             Try
                                                                 If Not String.IsNullOrWhiteSpace(s.PreviewImagePath) Then
                                                                     bmp = SampleImageService.CreateFastThumbnailForSort(s.PreviewImagePath, w, h)
                                                                 End If
                                                             Catch
                                                                 bmp = Nothing
                                                             End Try
                                                             If bmp Is Nothing Then
                                                                 bmp = SampleImageService.CreatePlaceholderThumbnail(w, h, s.GetPairBadgeText())
                                                             End If
                                                             arr(localIdx) = New ThumbBatchResult() With {
                                                                 .ShotId = s.ShotId,
                                                                 .CacheKey = w.ToString() & "|" & If(s.PreviewImagePath, "").ToUpperInvariant(),
                                                                 .Bitmap = bmp
                                                             }
                                                         End Sub)
                                                 Catch
                                                     For Each r In arr
                                                         If r IsNot Nothing AndAlso r.Bitmap IsNot Nothing Then
                                                             Try
                                                                 r.Bitmap.Dispose()
                                                             Catch
                                                             End Try
                                                         End If
                                                     Next
                                                     Throw
                                                 End Try
                                                 Return arr
                                             End Function, token)
                Catch
                    Return
                End Try

                If token.IsCancellationRequested OrElse IsDisposed OrElse Disposing OrElse gen <> _thumbLoadGen OrElse _imageList Is Nothing Then
                    If results IsNot Nothing Then
                        For Each r In results
                            If r IsNot Nothing AndAlso r.Bitmap IsNot Nothing Then r.Bitmap.Dispose()
                        Next
                    End If
                    Return
                End If

                If results IsNot Nothing Then
                    lvShots.BeginUpdate()
                    Try
                        Dim ensureH2 As IntPtr = _imageList.Handle
                        For Each r In results
                            If r Is Nothing OrElse r.Bitmap Is Nothing Then Continue For
                            Try
                                Dim targetLvi As ListViewItem = Nothing
                                If _shotItemMap.TryGetValue(r.ShotId, targetLvi) AndAlso targetLvi IsNot Nothing AndAlso targetLvi.ListView Is lvShots Then
                                    Dim imgIdx As Integer = _imageList.Images.Count
                                    _imageList.Images.Add(r.Bitmap)
                                    targetLvi.ImageIndex = imgIdx
                                End If

                                ' フォルダ切替高速化のため上限付きでサムネキャッシュ保持
                                If _thumbCache.Count < MaxThumbCacheCount AndAlso Not _thumbCache.ContainsKey(r.CacheKey) Then
                                    _thumbCache(r.CacheKey) = r.Bitmap
                                ElseIf _imageList.HandleCreated Then
                                    r.Bitmap.Dispose()
                                End If
                            Catch
                                If _imageList.HandleCreated Then
                                    Try
                                        r.Bitmap.Dispose()
                                    Catch
                                    End Try
                                End If
                            End Try
                        Next
                    Finally
                        lvShots.EndUpdate()
                    End Try
                End If
            End While
        End Sub

        ''' <summary>
        ''' 仮想移動ビューで現在のフォルダから外れたショットだけを ListView からインプレース除去する。
        ''' ImageList や進行中のサムネイル読込を一切破棄しないため、1〜9・Del・D&D が瞬時に反応する。
        ''' </summary>
        Private Sub RemoveShotsFromViewInPlace(removedShotIds As HashSet(Of String), preferredFocusIdx As Integer)
            If removedShotIds Is Nothing OrElse removedShotIds.Count = 0 Then Return

            _isUpdatingSelection = True
            lvShots.BeginUpdate()
            Try
                For Each id In removedShotIds
                    _uncachedShotIds.Remove(id)
                    Dim lvi As ListViewItem = Nothing
                    If _shotItemMap.TryGetValue(id, lvi) Then
                        _shotItemMap.Remove(id)
                        If lvi IsNot Nothing AndAlso lvi.ListView Is lvShots Then
                            lvShots.Items.Remove(lvi)
                        End If
                    End If
                Next
                _displayedShots.RemoveAll(Function(s) removedShotIds.Contains(s.ShotId))

                UpdateCurrentPathHeader()

                If _displayedShots.Count = 0 Then
                    ShowEmptyStateForCurrentFolder()
                Else
                    lvShots.SelectedItems.Clear()
                    Dim nextIdx As Integer = Math.Max(0, Math.Min(preferredFocusIdx, lvShots.Items.Count - 1))
                    lvShots.Items(nextIdx).Selected = True
                    lvShots.Items(nextIdx).Focused = True
                    lvShots.EnsureVisible(nextIdx)
                End If
            Finally
                lvShots.EndUpdate()
                _isUpdatingSelection = False
            End Try

            UpdateRightPreviewForSelection()
        End Sub

        ''' <summary>
        ''' サムネイル・キャッシュ・キーについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Function BuildThumbCacheKey(previewPath As String) As String
            Return _thumbWidth.ToString() & "|" & If(previewPath, "").ToUpperInvariant()
        End Function

        ''' <summary>
        ''' ショット・Tile・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Function FormatShotTileText(shot As ImportSortShot) As String
            Dim cutPrefix As String = If(_cutShotIds.Contains(shot.ShotId), "[切取] ", "")
            Dim pairTag As String = "[" & shot.GetPairBadgeText() & "]"
            If shot.IsMarkedForDelete Then
                Return String.Format("{0}[削除予定] {1} {2}", cutPrefix, shot.BaseName, pairTag)
            ElseIf shot.IsPendingMove Then
                Dim destLabel As String = If(String.IsNullOrWhiteSpace(shot.CurrentFolderRel), "ルート", shot.CurrentFolderRel)
                Return String.Format("{0}{1} →{2} {3}", cutPrefix, shot.BaseName, destLabel, pairTag)
            End If
            Return String.Format("{0}{1} {2}", cutPrefix, shot.BaseName, pairTag)
        End Function

        ''' <summary>
        ''' ショット・ツールチップについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Function FormatShotTooltip(shot As ImportSortShot) As String
            Dim origLabel As String = If(String.IsNullOrWhiteSpace(shot.OriginalFolderRel), "(日付ルート)", shot.OriginalFolderRel)
            Dim curLabel As String = If(shot.IsMarkedForDelete, "削除予定（確定時に Windows ごみ箱へ）", If(String.IsNullOrWhiteSpace(shot.CurrentFolderRel), "(日付ルート)", shot.CurrentFolderRel))
            Dim filesText As String = String.Join(", ", shot.PairedFilePaths.Select(Function(p)
                                                                                        Dim isRawRootFile As Boolean = (_workspace IsNot Nothing AndAlso _workspace.HasRawRoot AndAlso ImportSortService.IsPathUnderRoot(p, _workspace.RawRootFolder))
                                                                                        Return If(isRawRootFile, "[RAW]" & Path.GetFileName(p), Path.GetFileName(p))
                                                                                    End Function))
            Return String.Format("{0} ({1}){2}ファイル: {3}{4}現在地: {5} → 予定: {6}",
                                 shot.BaseName,
                                 SampleImageService.FormatFileSize(shot.TotalBytes),
                                 Environment.NewLine,
                                 filesText,
                                 Environment.NewLine,
                                 origLabel,
                                 curLabel)
        End Function

        ''' <summary>
        ''' ショット・項目・書式スタイルについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyShotItemStyle(lvi As ListViewItem, shot As ImportSortShot, Optional folderMap As Dictionary(Of String, ImportSortFolderNode) = Nothing)
            If _cutShotIds.Contains(shot.ShotId) Then
                lvi.ForeColor = Color.Gray
                lvi.BackColor = Color.FromArgb(241, 245, 249)
            ElseIf shot.IsMarkedForDelete Then
                lvi.ForeColor = Color.FromArgb(153, 27, 27)
                lvi.BackColor = Color.FromArgb(254, 226, 226)
            ElseIf shot.IsPendingMove Then
                Dim folderInfo As ImportSortFolderNode = Nothing
                If folderMap IsNot Nothing Then
                    folderMap.TryGetValue(If(shot.CurrentFolderRel, ""), folderInfo)
                Else
                    folderInfo = ImportSortService.FindFolderNode(_workspace, shot.CurrentFolderRel)
                End If
                Dim accent As Color = If(folderInfo IsNot Nothing, folderInfo.GetAccentColor(), Color.FromArgb(37, 99, 235))
                lvi.ForeColor = Color.FromArgb(15, 23, 42)
                lvi.BackColor = Color.FromArgb(
                    Math.Min(255, CInt(accent.R * 0.14 + 255 * 0.86)),
                    Math.Min(255, CInt(accent.G * 0.14 + 255 * 0.86)),
                    Math.Min(255, CInt(accent.B * 0.14 + 255 * 0.86)))
            Else
                lvi.ForeColor = Color.FromArgb(15, 23, 42)
                lvi.BackColor = Color.White
            End If
        End Sub

        ''' <summary>
        ''' Visible・ショット・項目・Stylesについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshVisibleShotItemStyles()
            Dim folderMap As Dictionary(Of String, ImportSortFolderNode) = BuildFolderNodeMap()
            lvShots.BeginUpdate()
            Try
                For Each lvi As ListViewItem In lvShots.Items
                    Dim shot As ImportSortShot = TryCast(lvi.Tag, ImportSortShot)
                    If shot Is Nothing Then Continue For
                    lvi.Text = FormatShotTileText(shot)
                    lvi.ToolTipText = FormatShotTooltip(shot)
                    ApplyShotItemStyle(lvi, shot, folderMap)
                Next
            Finally
                lvShots.EndUpdate()
            End Try
        End Sub

        ' ====================================================================
        ' 右プレビューペイン更新（ゼロディスクI/O + LRUキャッシュ + デバウンス非同期デコード）
        ' ====================================================================
        ''' <summary>
        ''' 主対象・Focused・ショットについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetPrimaryFocusedShot() As ImportSortShot
            If lvShots.FocusedItem IsNot Nothing Then
                Dim fs As ImportSortShot = TryCast(lvShots.FocusedItem.Tag, ImportSortShot)
                If fs IsNot Nothing AndAlso lvShots.FocusedItem.Selected Then Return fs
            End If
            If lvShots.SelectedItems.Count > 0 Then
                Return TryCast(lvShots.SelectedItems(0).Tag, ImportSortShot)
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' 選択中項目・ショット群について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetSelectedShots() As List(Of ImportSortShot)
            Dim list As New List(Of ImportSortShot)(lvShots.SelectedItems.Count)
            For Each lvi As ListViewItem In lvShots.SelectedItems
                Dim s As ImportSortShot = TryCast(lvi.Tag, ImportSortShot)
                If s IsNot Nothing Then list.Add(s)
            Next
            Return list
        End Function

        ''' <summary>
        ''' Get・Cached・プレビューについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Function TryGetCachedPreview(previewPath As String) As Bitmap
            If String.IsNullOrWhiteSpace(previewPath) Then Return Nothing
            Dim bmp As Bitmap = Nothing
            If _previewCache.TryGetValue(previewPath, bmp) AndAlso bmp IsNot Nothing Then
                _previewCacheOrder.Remove(previewPath)
                _previewCacheOrder.AddLast(previewPath)
                Return bmp
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' ストア・Cached・プレビューに関する処理を実行する。
        ''' </summary>
        Private Sub StoreCachedPreview(previewPath As String, bmp As Bitmap)
            If String.IsNullOrWhiteSpace(previewPath) OrElse bmp Is Nothing Then Return
            Dim existing As Bitmap = Nothing
            If _previewCache.TryGetValue(previewPath, existing) Then
                _previewCacheOrder.Remove(previewPath)
                If existing IsNot Nothing AndAlso Not Object.ReferenceEquals(existing, bmp) AndAlso Not Object.ReferenceEquals(existing, _previewBitmap) Then
                    Try
                        existing.Dispose()
                    Catch
                    End Try
                End If
            End If

            _previewCache(previewPath) = bmp
            _previewCacheOrder.AddLast(previewPath)

            While _previewCache.Count > MaxPreviewCacheCount AndAlso _previewCacheOrder.First IsNot Nothing
                Dim oldestKey As String = _previewCacheOrder.First.Value
                _previewCacheOrder.RemoveFirst()
                Dim evicted As Bitmap = Nothing
                If _previewCache.TryGetValue(oldestKey, evicted) Then
                    _previewCache.Remove(oldestKey)
                    If evicted IsNot Nothing AndAlso Not Object.ReferenceEquals(evicted, _previewBitmap) Then
                        Try
                            evicted.Dispose()
                        Catch
                        End Try
                    End If
                End If
            End While
        End Sub

        ''' <summary>
        ''' 右・プレビュー・選択状態について状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateRightPreviewForSelection()
            CancelPreviewLoading()

            Dim selCount As Integer = lvShots.SelectedItems.Count
            Dim shot As ImportSortShot = GetPrimaryFocusedShot()

            If shot Is Nothing Then
                ReplacePreviewBitmap(Nothing, False)
                lblPreviewTitle.Text = "(写真を選択してください)"
                lblMoveStatus.Text = "移動予定: なし"
                lblMoveStatus.ForeColor = Color.FromArgb(100, 116, 139)
                lblPreviewMeta.Text = "ペア構成ファイル:"
                txtPairedFiles.Text = ""
                btnOpenLightbox.Enabled = False
                Return
            End If

            Dim multiNote As String = If(selCount > 1, String.Format(" （他 {0}ショット選択中）", selCount - 1), "")
            lblPreviewTitle.Text = shot.BaseName & multiNote

            Dim origLabel As String = If(String.IsNullOrWhiteSpace(shot.OriginalFolderRel), "(日付ルート)", shot.OriginalFolderRel)
            Dim curLabel As String = If(String.IsNullOrWhiteSpace(shot.CurrentFolderRel), "(日付ルート)", shot.CurrentFolderRel)
            If shot.IsMarkedForDelete Then
                lblMoveStatus.Text = String.Format("削除予定: 確定時にごみ箱へ移動 (元: {0})", origLabel)
                lblMoveStatus.ForeColor = Color.FromArgb(185, 28, 28)
            ElseIf shot.IsPendingMove Then
                lblMoveStatus.Text = String.Format("移動予定: {0}  →  {1}", origLabel, curLabel)
                lblMoveStatus.ForeColor = Color.FromArgb(37, 99, 235)
            Else
                lblMoveStatus.Text = String.Format("現在地: {0}（未移動）", curLabel)
                lblMoveStatus.ForeColor = Color.FromArgb(71, 85, 105)
            End If

            Dim timeStr As String = If(shot.CaptureTime > DateTime.MinValue, shot.CaptureTime.ToString("yyyy/MM/dd HH:mm:ss"), "-")
            lblPreviewMeta.Text = String.Format("日時: {0}  |  計 {1}ファイル ({2})", timeStr, shot.FileCount, SampleImageService.FormatFileSize(shot.TotalBytes))

            Dim hasRawRoot As Boolean = (_workspace IsNot Nothing AndAlso _workspace.HasRawRoot)
            Dim fileLines As New List(Of String)(shot.PairedFilePaths.Count)
            For Each fp In shot.PairedFilePaths
                Dim sz As String = ""
                Dim cachedBytes As Long = 0
                If shot.PairedFileSizes IsNot Nothing AndAlso shot.PairedFileSizes.TryGetValue(fp, cachedBytes) Then
                    sz = " (" & SampleImageService.FormatFileSize(cachedBytes) & ")"
                End If
                Dim isRawRootFile As Boolean = (hasRawRoot AndAlso ImportSortService.IsPathUnderRoot(fp, _workspace.RawRootFolder))
                Dim prefix As String = If(isRawRootFile, "・[RAW] ", "・")
                fileLines.Add(prefix & Path.GetFileName(fp) & sz)
            Next
            txtPairedFiles.Text = String.Join(Environment.NewLine, fileLines)
            btnOpenLightbox.Enabled = (shot.HasImage AndAlso Not String.IsNullOrWhiteSpace(shot.PreviewImagePath))

            Dim previewPath As String = shot.PreviewImagePath
            If String.IsNullOrWhiteSpace(previewPath) Then
                ReplacePreviewBitmap(SampleImageService.CreatePlaceholderThumbnail(320, 240, shot.GetPairBadgeText()), True)
                Return
            End If

            ' 1) 高解像度プレビューキャッシュ命中なら 0ms 即時表示
            Dim cachedHiRes As Bitmap = TryGetCachedPreview(previewPath)
            If cachedHiRes IsNot Nothing Then
                ReplacePreviewBitmap(cachedHiRes, False)
                Return
            End If

            ' 2) サムネイルキャッシュがあれば即座に仮表示し、キー連打中のチラつきと待ち感を解消
            Dim thumbKey As String = BuildThumbCacheKey(previewPath)
            Dim cachedThumb As Bitmap = Nothing
            If _thumbCache.TryGetValue(thumbKey, cachedThumb) AndAlso cachedThumb IsNot Nothing Then
                ReplacePreviewBitmap(cachedThumb, False)
            End If

            ' 3) 65ms デバウンス後に高精細プレビューをバックグラウンドデコード
            _pendingPreviewShot = shot
            If _previewDecodeTimer IsNot Nothing Then
                _previewDecodeTimer.Stop()
                _previewDecodeTimer.Start()
            End If
        End Sub

        ''' <summary>
        ''' プレビュー・Decode・タイマー（PreviewDecodeTimer）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Async Sub PreviewDecodeTimer_Tick(sender As Object, e As EventArgs)
            If _previewDecodeTimer IsNot Nothing Then
                _previewDecodeTimer.Stop()
            End If
            Dim shot As ImportSortShot = _pendingPreviewShot
            If shot Is Nothing OrElse IsDisposed OrElse Disposing Then Return

            Dim previewPath As String = shot.PreviewImagePath
            If String.IsNullOrWhiteSpace(previewPath) Then Return

            Dim cachedHiRes As Bitmap = TryGetCachedPreview(previewPath)
            If cachedHiRes IsNot Nothing Then
                ReplacePreviewBitmap(cachedHiRes, False)
                Return
            End If

            Dim gen As Integer = _previewGen
            Dim cts As New CancellationTokenSource()
            _previewCts = cts
            Dim token As CancellationToken = cts.Token

            Dim loaded As Bitmap = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                loaded = Await Task.Run(Function() As Bitmap
                                            If token.IsCancellationRequested Then Return Nothing
                                            Try
                                                Dim res As SampleImageLoadResult = SampleImageService.LoadOrientedPreviewBitmap(previewPath, 760, fastMode:=True)
                                                If res IsNot Nothing AndAlso res.Bitmap IsNot Nothing Then
                                                    Dim bmp As Bitmap = res.Bitmap
                                                    res.Bitmap = Nothing
                                                    res.Dispose()
                                                    Return bmp
                                                End If
                                                If res IsNot Nothing Then res.Dispose()
                                            Catch
                                            End Try
                                            If token.IsCancellationRequested Then Return Nothing
                                            Try
                                                Return SampleImageService.CreateFastThumbnailForSort(previewPath, 360, 270)
                                            Catch
                                                Return Nothing
                                            End Try
                                        End Function, token)
            Catch
                loaded = Nothing
            End Try

            If IsDisposed OrElse Disposing OrElse token.IsCancellationRequested OrElse gen <> _previewGen Then
                If loaded IsNot Nothing Then
                    Try
                        loaded.Dispose()
                    Catch
                    End Try
                End If
                Return
            End If

            If loaded IsNot Nothing Then
                StoreCachedPreview(previewPath, loaded)
                ReplacePreviewBitmap(loaded, False)
            Else
                ReplacePreviewBitmap(SampleImageService.CreatePlaceholderThumbnail(320, 240, shot.GetPairBadgeText()), True)
            End If
        End Sub

        ''' <summary>
        ''' Replace・プレビュー・ビットマップ画像に関する処理を実行する。
        ''' </summary>
        Private Sub ReplacePreviewBitmap(newBmp As Bitmap, Optional takeOwnership As Boolean = True)
            Dim oldBmp As Bitmap = _previewBitmap
            Dim wasOwned As Boolean = _previewBitmapOwned
            _previewBitmap = newBmp
            _previewBitmapOwned = (newBmp IsNot Nothing AndAlso takeOwnership)
            picPreview.Image = newBmp
            If wasOwned AndAlso oldBmp IsNot Nothing AndAlso Not Object.ReferenceEquals(oldBmp, newBmp) Then
                Try
                    oldBmp.Dispose()
                Catch
                End Try
            End If
        End Sub

        ' ====================================================================
        ' コア移動ステージング操作（D&D・Cut/Paste・1〜9・Shift一括・Undo）
        ' ====================================================================
        ''' <summary>
        ''' 管理段階・Move・ショット群・フォルダに関する処理を実行する。
        ''' </summary>
        Private Sub StageMoveShotsToFolder(shots As IList(Of ImportSortShot), targetRel As String, actionLabel As String, Optional autoAdvanceSingle As Boolean = False)
            If _workspace Is Nothing OrElse shots Is Nothing OrElse shots.Count = 0 Then Return
            Dim normTarget As String = ImportSortService.NormalizeRelPath(targetRel)
            If ImportSortService.FindFolderNode(_workspace, normTarget) Is Nothing Then
                ImportSortService.EnsureVirtualFolderPath(_workspace, normTarget)
                RebuildFolderTree()
            End If

            Dim focusedIdxBefore As Integer = If(lvShots.FocusedItem IsNot Nothing, lvShots.FocusedItem.Index, -1)
            Dim stepChanges As New List(Of Tuple(Of ImportSortShot, String))()
            For Each s In shots
                If s Is Nothing Then Continue For
                If Not String.Equals(s.CurrentFolderRel, normTarget, StringComparison.OrdinalIgnoreCase) Then
                    stepChanges.Add(Tuple.Create(s, s.CurrentFolderRel))
                    s.CurrentFolderRel = normTarget
                End If
                _cutShotIds.Remove(s.ShotId)
            Next

            If stepChanges.Count = 0 Then
                SetStatusMessage("選択した写真はすでに指定フォルダに割り当てられています。")
                Return
            End If

            Dim targetDisp As String = If(String.Equals(normTarget, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase),
                                          "削除予定（ごみ箱へ）",
                                          If(String.IsNullOrWhiteSpace(normTarget), "(日付ルート)", normTarget))
            Dim movedFiles As Integer = stepChanges.Sum(Function(c) c.Item1.FileCount)
            _stagingUndoStack.Push(New StagingUndoStep() With {
                .Description = String.Format("{0}: {1}ショット → {2}", actionLabel, stepChanges.Count, targetDisp),
                .Changes = stepChanges
            })

            RefreshTreeNodeLabelsInPlace()

            Dim isTrashView As Boolean = String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            If chkShowOriginalView.Checked AndAlso Not isTrashView Then
                RefreshVisibleShotItemStyles()
                If autoAdvanceSingle AndAlso shots.Count = 1 AndAlso focusedIdxBefore >= 0 AndAlso focusedIdxBefore + 1 < lvShots.Items.Count Then
                    SelectOnlyIndex(focusedIdxBefore + 1)
                Else
                    UpdateRightPreviewForSelection()
                End If
            ElseIf Not String.Equals(normTarget, _currentFolderRel, StringComparison.OrdinalIgnoreCase) Then
                ' 仮想移動ビュー: 現在フォルダから他フォルダへ移ったショットだけをインプレース除去（サムネ再構築なし）
                Dim removedIds As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                For Each ch In stepChanges
                    removedIds.Add(ch.Item1.ShotId)
                Next
                RemoveShotsFromViewInPlace(removedIds, Math.Max(0, focusedIdxBefore))
            Else
                ' 現在表示中フォルダへ新たに移動してきた場合（Ctrl+V貼付など）
                Dim nextIdx As Integer = Math.Max(0, focusedIdxBefore)
                RefreshShotsViewAsync(preferredFocusShotId:="", preferredIndex:=nextIdx)
            End If

            UpdateAllSummariesAndButtons()
            If String.Equals(normTarget, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase) Then
                SetStatusMessage(String.Format("{0}: {1}ショット ({2}ファイル) を削除予定（確定時にごみ箱へ）に追加しました。", actionLabel, stepChanges.Count, movedFiles))
            Else
                SetStatusMessage(String.Format("{0}: {1}ショット ({2}ファイル) を「{3}」へ移動予定に追加しました。", actionLabel, stepChanges.Count, movedFiles, targetDisp))
            End If
        End Sub

        ''' <summary>
        ''' 管理段階・Reset・ショット群・Originalに関する処理を実行する。
        ''' </summary>
        Private Sub StageResetShotsToOriginal(shots As IList(Of ImportSortShot))
            If _workspace Is Nothing OrElse shots Is Nothing OrElse shots.Count = 0 Then Return
            Dim focusedIdxBefore As Integer = If(lvShots.FocusedItem IsNot Nothing, lvShots.FocusedItem.Index, -1)
            Dim stepChanges As New List(Of Tuple(Of ImportSortShot, String))()

            For Each s In shots
                If s Is Nothing Then Continue For
                If s.IsPendingChange Then
                    stepChanges.Add(Tuple.Create(s, s.CurrentFolderRel))
                    s.CurrentFolderRel = s.OriginalFolderRel
                End If
                _cutShotIds.Remove(s.ShotId)
            Next

            If stepChanges.Count = 0 Then
                SetStatusMessage("元のフォルダへ戻す対象（移動・削除予定）がありません。")
                Return
            End If

            _stagingUndoStack.Push(New StagingUndoStep() With {
                .Description = String.Format("元フォルダへ戻す ({0}ショット)", stepChanges.Count),
                .Changes = stepChanges
            })

            RefreshTreeNodeLabelsInPlace()
            Dim isTrashView As Boolean = String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            If chkShowOriginalView.Checked AndAlso Not isTrashView Then
                RefreshVisibleShotItemStyles()
                UpdateRightPreviewForSelection()
            Else
                Dim anyStayInCurrent As Boolean = stepChanges.Any(Function(c) String.Equals(c.Item1.CurrentFolderRel, _currentFolderRel, StringComparison.OrdinalIgnoreCase))
                If Not anyStayInCurrent Then
                    Dim removedIds As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For Each ch In stepChanges
                        removedIds.Add(ch.Item1.ShotId)
                    Next
                    RemoveShotsFromViewInPlace(removedIds, Math.Max(0, focusedIdxBefore))
                Else
                    RefreshShotsViewAsync(preferredFocusShotId:="", preferredIndex:=Math.Max(0, focusedIdxBefore))
                End If
            End If

            UpdateAllSummariesAndButtons()
            SetStatusMessage(String.Format("{0}ショットを元のフォルダへ戻しました。", stepChanges.Count))
        End Sub

        ''' <summary>
        ''' Perform・Staging・元に戻す（Undo）履歴に関する処理を実行する。
        ''' </summary>
        Private Sub PerformStagingUndo()
            If _stagingUndoStack.Count = 0 Then Return
            Dim lastStep As StagingUndoStep = _stagingUndoStack.Pop()
            For Each ch In lastStep.Changes
                ch.Item1.CurrentFolderRel = ch.Item2
            Next
            RefreshTreeNodeLabelsInPlace()
            RefreshShotsViewAsync(preferredFocusShotId:=If(lastStep.Changes.Count > 0, lastStep.Changes(0).Item1.ShotId, ""))
            UpdateAllSummariesAndButtons()
            SetStatusMessage("直前の割当を取り消しました: " & lastStep.Description)
        End Sub

        ''' <summary>
        ''' 管理段階・範囲・Fill・上へ・Focusedに関する処理を実行する。
        ''' </summary>
        Private Sub StageRangeFillUpToFocused(targetRel As String)
            If _displayedShots.Count = 0 Then Return
            Dim endIdx As Integer = -1
            If lvShots.FocusedItem IsNot Nothing Then
                endIdx = lvShots.FocusedItem.Index
            ElseIf lvShots.SelectedIndices.Count > 0 Then
                endIdx = lvShots.SelectedIndices(lvShots.SelectedIndices.Count - 1)
            End If
            If endIdx < 0 OrElse endIdx >= _displayedShots.Count Then Return

            ' 後ろ向きに探索し、直前の「移動予定済み」ショットの次から endIdx までを一括対象とする
            Dim startIdx As Integer = 0
            If chkShowOriginalView.Checked Then
                For i As Integer = endIdx - 1 To 0 Step -1
                    If _displayedShots(i).IsPendingMove Then
                        startIdx = i + 1
                        Exit For
                    End If
                Next
            End If

            Dim targets As New List(Of ImportSortShot)()
            For i As Integer = startIdx To endIdx
                targets.Add(_displayedShots(i))
            Next
            StageMoveShotsToFolder(targets, targetRel, "範囲一括割当", autoAdvanceSingle:=False)
        End Sub

        ''' <summary>
        ''' Only・インデックスについて項目を選択状態にする。
        ''' </summary>
        Private Sub SelectOnlyIndex(idx As Integer)
            If idx < 0 OrElse idx >= lvShots.Items.Count Then Return
            _isUpdatingSelection = True
            Try
                lvShots.SelectedItems.Clear()
                lvShots.Items(idx).Selected = True
                lvShots.Items(idx).Focused = True
                lvShots.EnsureVisible(idx)
            Finally
                _isUpdatingSelection = False
            End Try
            UpdateRightPreviewForSelection()
        End Sub

        ''' <summary>
        ''' Cut・選択中項目・ショット群に関する処理を実行する。
        ''' </summary>
        Private Sub CutSelectedShots()
            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            If sel.Count = 0 Then Return
            _cutShotIds.Clear()
            For Each s In sel
                _cutShotIds.Add(s.ShotId)
            Next
            RefreshVisibleShotItemStyles()
            UpdateAllSummariesAndButtons()
            SetStatusMessage(String.Format("{0}ショット ({1}ファイル) を切り取りました。左ツリーで移動先フォルダを選び Ctrl+V で移動指定できます。",
                                           sel.Count, sel.Sum(Function(x) x.FileCount)))
        End Sub

        ''' <summary>
        ''' 貼り付け・Cut・ショット群・現在選択中・フォルダに関する処理を実行する。
        ''' </summary>
        Private Sub PasteCutShotsToCurrentFolder()
            If _workspace Is Nothing OrElse _cutShotIds.Count = 0 Then Return
            Dim targets As List(Of ImportSortShot) = _workspace.Shots.Where(Function(s) _cutShotIds.Contains(s.ShotId)).ToList()
            _cutShotIds.Clear()
            If targets.Count = 0 Then
                UpdateAllSummariesAndButtons()
                Return
            End If
            StageMoveShotsToFolder(targets, _currentFolderRel, "貼付移動(Ctrl+V)", autoAdvanceSingle:=False)
        End Sub

        ''' <summary>
        ''' 全体・Summaries・Buttonsについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateAllSummariesAndButtons()
            If _workspace Is Nothing Then Return
            Dim totalShots As Integer = _workspace.Shots.Count
            Dim totalFiles As Integer = 0
            Dim pendingMoveCount As Integer = 0
            Dim pendingMoveFiles As Integer = 0
            Dim pendingDeleteCount As Integer = 0
            Dim pendingDeleteFiles As Integer = 0

            For Each s In _workspace.Shots
                Dim fc As Integer = s.FileCount
                totalFiles += fc
                If s.IsMarkedForDelete Then
                    pendingDeleteCount += 1
                    pendingDeleteFiles += fc
                ElseIf s.IsPendingMove Then
                    pendingMoveCount += 1
                    pendingMoveFiles += fc
                End If
            Next

            Dim totalPendingShots As Integer = pendingMoveCount + pendingDeleteCount

            If pendingDeleteCount > 0 Then
                lblHeaderStats.Text = String.Format("全 {0}ショット ({1}ファイル)  |  移動予定: {2}  |  削除予定: {3} ({4}ファイル)",
                                                    totalShots, totalFiles, pendingMoveCount, pendingDeleteCount, pendingDeleteFiles)
            Else
                lblHeaderStats.Text = String.Format("全 {0}ショット ({1}ファイル)  |  移動予定: {2}ショット ({3}ファイル)",
                                                    totalShots, totalFiles, pendingMoveCount, pendingMoveFiles)
            End If

            If pendingMoveCount > 0 AndAlso pendingDeleteCount > 0 Then
                btnExecuteMove.Text = String.Format("確定実行 (移動{0} / 削除{1})", pendingMoveCount, pendingDeleteCount)
            ElseIf pendingDeleteCount > 0 Then
                btnExecuteMove.Text = String.Format("削除を実行・ごみ箱へ ({0}ショット / {1}件)", pendingDeleteCount, pendingDeleteFiles)
            Else
                btnExecuteMove.Text = String.Format("仕分け確定・一括実行 ({0}ショット / {1}件)", pendingMoveCount, pendingMoveFiles)
            End If
            btnExecuteMove.Enabled = (Not _isBusyExecuting AndAlso totalPendingShots > 0)

            btnStagingUndo.Enabled = (Not _isBusyExecuting AndAlso _stagingUndoStack.Count > 0)
            btnPasteHere.Enabled = (Not _isBusyExecuting AndAlso _cutShotIds.Count > 0)
            btnPasteHere.Text = If(_cutShotIds.Count > 0, String.Format("貼付 ({0}件)", _cutShotIds.Count), "貼付 Ctrl+V")
            mnuTreePaste.Enabled = (_cutShotIds.Count > 0)

            Dim latestUndo As ImportSortUndoBatch = _cachedLatestUndoBatch
            If latestUndo IsNot Nothing Then
                btnRealFileUndo.Enabled = Not _isBusyExecuting
                btnRealFileUndo.Text = String.Format("直前の移動を元に戻す ({0}ファイル)", latestUndo.MovedEntries.Count)
            Else
                btnRealFileUndo.Enabled = False
                btnRealFileUndo.Text = "直前の移動を元に戻す (履歴なし)"
            End If

            Dim selFolder As ImportSortFolderNode = ImportSortService.FindFolderNode(_workspace, _currentFolderRel)
            Dim isNormalSubFolder As Boolean = (selFolder IsNot Nothing AndAlso Not selFolder.IsRoot AndAlso Not selFolder.IsTrash)
            btnRenameFolder.Enabled = (Not _isBusyExecuting AndAlso isNormalSubFolder)
            btnDeleteVirtualFolder.Enabled = (Not _isBusyExecuting AndAlso isNormalSubFolder)
            btnAddSeqFolder.Enabled = (Not _isBusyExecuting AndAlso (selFolder Is Nothing OrElse Not selFolder.IsTrash))
            btnAddNamedFolder.Enabled = (Not _isBusyExecuting AndAlso (selFolder Is Nothing OrElse Not selFolder.IsTrash))
        End Sub

        ' ====================================================================
        ' フォルダ追加・リネーム・削除
        ' ====================================================================
        ''' <summary>
        ''' Sequential・サブ・フォルダについて項目を追加する。
        ''' </summary>
        Private Sub AddSequentialSubFolder(parentRel As String)
            If _workspace Is Nothing Then Return
            Dim nextName As String = ImportSortService.SuggestNextSequentialName(_workspace, parentRel)
            Dim newRel As String = ImportSortService.CombineRelPath(parentRel, nextName)
            ImportSortService.EnsureVirtualFolderPath(_workspace, newRel)
            RebuildFolderTree()
            UpdateAllSummariesAndButtons()
            SetStatusMessage(String.Format("仕分け先フォルダ「{0}」を追加しました（確定時に自動作成されます）。", newRel))
        End Sub

        ''' <summary>
        ''' Named・サブ・フォルダについて項目を追加する。
        ''' </summary>
        Private Sub AddNamedSubFolder(parentRel As String)
            If _workspace Is Nothing Then Return
            Dim parentDisp As String = If(String.IsNullOrWhiteSpace(parentRel), _workspace.RootDisplayName, parentRel)
            Dim suggested As String = ImportSortService.SuggestNextSequentialName(_workspace, parentRel)
            Dim rawName As String = PromptTextInput(String.Format("「{0}」配下に作成するフォルダ名を入力してください:", parentDisp), "新規フォルダ追加", suggested)
            If rawName Is Nothing Then Return
            Dim clean As String = rawName.Trim()
            If String.IsNullOrWhiteSpace(clean) Then Return
            If clean.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse clean.Contains("\") OrElse clean.Contains("/") Then
                MessageBox.Show(Me, "フォルダ名に使用できない文字が含まれています。", "入力エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim newRel As String = ImportSortService.CombineRelPath(parentRel, clean)
            If ImportSortService.FindFolderNode(_workspace, newRel) IsNot Nothing Then
                MessageBox.Show(Me, String.Format("「{0}」は既に存在します。", newRel), "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            ImportSortService.EnsureVirtualFolderPath(_workspace, newRel)
            RebuildFolderTree()
            UpdateAllSummariesAndButtons()
            SetStatusMessage(String.Format("仕分け先フォルダ「{0}」を追加しました。", newRel))
        End Sub

        ''' <summary>
        ''' 現在選択中・フォルダについてファイルまたはフォルダ名を変更する。
        ''' </summary>
        Private Sub RenameCurrentFolder()
            If _workspace Is Nothing OrElse String.IsNullOrWhiteSpace(_currentFolderRel) Then Return
            Dim oldLeaf As String = ImportSortService.GetLeafName(_currentFolderRel)
            Dim rawName As String = PromptTextInput("新しいフォルダ名を入力してください:", "フォルダ名変更", oldLeaf)
            If rawName Is Nothing Then Return

            Dim errMsg As String = ""
            Dim renamedRel As String = ImportSortService.RenameFolder(_workspace, _currentFolderRel, rawName, errMsg)
            If String.IsNullOrWhiteSpace(renamedRel) Then
                If Not String.IsNullOrWhiteSpace(errMsg) Then
                    MessageBox.Show(Me, errMsg, "フォルダ名変更", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
                Return
            End If

            _currentFolderRel = renamedRel
            RebuildFolderTree()
            RefreshShotsViewAsync()
            UpdateAllSummariesAndButtons()
            SetStatusMessage(String.Format("フォルダ名を「{0}」へ変更しました。", renamedRel))
        End Sub

        ''' <summary>
        ''' 現在選択中・Virtual・フォルダについて対象を削除する。
        ''' </summary>
        Private Sub DeleteCurrentVirtualFolder()
            If _workspace Is Nothing OrElse String.IsNullOrWhiteSpace(_currentFolderRel) Then Return
            Dim selNode As ImportSortFolderNode = ImportSortService.FindFolderNode(_workspace, _currentFolderRel)
            If selNode Is Nothing OrElse selNode.IsRoot OrElse selNode.IsTrash Then Return

            Dim parentRel As String = ImportSortService.GetParentRelPath(_currentFolderRel)
            Dim errMsg As String = ""
            If Not selNode.ExistsOnDisk Then
                If Not ImportSortService.DeleteEmptyVirtualFolder(_workspace, _currentFolderRel, errMsg) Then
                    MessageBox.Show(Me, errMsg, "削除できません", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
                _currentFolderRel = parentRel
                RebuildFolderTree()
                RefreshShotsViewAsync()
                UpdateAllSummariesAndButtons()
                SetStatusMessage("空の新規予定フォルダを削除しました。")
                Return
            End If

            ' ディスク上の実フォルダを Windows ごみ箱へ削除
            Dim confirm As DialogResult = MessageBox.Show(
                Me,
                String.Format("フォルダ「{0}」とその中身を Windows の「ごみ箱」へ移動して削除します。よろしいですか？{1}（ごみ箱から復元できます）",
                              _currentFolderRel, Environment.NewLine),
                "フォルダをごみ箱へ削除",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning)
            If confirm <> DialogResult.Yes Then Return

            CancelThumbnailLoading()
            CancelPreviewLoading()
            ReplacePreviewBitmap(Nothing, False)
            If Not ImportSortService.DeleteDiskFolderToRecycleBin(_workspace, _currentFolderRel, errMsg) Then
                MessageBox.Show(Me, errMsg, "フォルダ削除エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End If

            _hasCommittedChanges = True
            _currentFolderRel = parentRel
            ClearThumbCache()
            LoadWorkspaceAsync(preserveFolderRel:=True)
            SetStatusMessage("フォルダを Windows ごみ箱へ削除しました。")
        End Sub

        ''' <summary>
        ''' 文字列・Inputについてユーザーへ確認・選択プロンプトを表示する。
        ''' </summary>
        Private Function PromptTextInput(promptText As String, title As String, defaultValue As String) As String
            Using dlg As New Form()
                dlg.Text = title
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.ShowInTaskbar = False
                dlg.ClientSize = New Size(420, 134)
                dlg.Font = New Font("Yu Gothic UI", 9.0!)

                Dim lbl As New Label() With {.Text = promptText, .Location = New Point(14, 14), .Size = New Size(392, 34)}
                Dim txt As New TextBox() With {.Text = If(defaultValue, ""), .Location = New Point(14, 52), .Size = New Size(392, 24)}
                Dim btnOk As New Button() With {.Text = "OK", .DialogResult = DialogResult.OK, .Location = New Point(236, 90), .Size = New Size(82, 30)}
                Dim btnCancel As New Button() With {.Text = "キャンセル", .DialogResult = DialogResult.Cancel, .Location = New Point(324, 90), .Size = New Size(82, 30)}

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
        ''' Choose・対象・フォルダについてユーザーへ確認・選択プロンプトを表示する。
        ''' </summary>
        Private Function PromptChooseTargetFolder(title As String) As String
            If _workspace Is Nothing Then Return Nothing
            Using dlg As New Form()
                dlg.Text = title
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.ShowInTaskbar = False
                dlg.ClientSize = New Size(380, 320)
                dlg.Font = New Font("Yu Gothic UI", 9.0!)

                Dim lbl As New Label() With {.Text = "割当先フォルダを選択してください:", .Location = New Point(12, 10), .Size = New Size(356, 20)}
                Dim lb As New ListBox() With {.Location = New Point(12, 34), .Size = New Size(356, 232)}
                Dim relList As New List(Of String)()

                For Each f In _workspace.Folders
                    Dim disp As String
                    If f.IsRoot Then
                        disp = "(日付ルート直下)"
                    ElseIf f.IsTrash Then
                        disp = "🗑 削除予定（ごみ箱へ）"
                    ElseIf f.ShortcutIndex > 0 Then
                        disp = String.Format("[{0}] {1}", f.ShortcutIndex, f.RelPath)
                    Else
                        disp = f.RelPath
                    End If
                    lb.Items.Add(disp)
                    relList.Add(f.RelPath)
                Next
                If lb.Items.Count > 1 Then
                    lb.SelectedIndex = 1
                ElseIf lb.Items.Count = 1 Then
                    lb.SelectedIndex = 0
                End If

                Dim btnOk As New Button() With {.Text = "決定", .DialogResult = DialogResult.OK, .Location = New Point(196, 276), .Size = New Size(82, 30)}
                Dim btnCancel As New Button() With {.Text = "キャンセル", .DialogResult = DialogResult.Cancel, .Location = New Point(286, 276), .Size = New Size(82, 30)}
                AddHandler lb.DoubleClick, Sub()
                                               If lb.SelectedIndex >= 0 Then
                                                   dlg.DialogResult = DialogResult.OK
                                                   dlg.Close()
                                               End If
                                           End Sub

                dlg.Controls.Add(lbl)
                dlg.Controls.Add(lb)
                dlg.Controls.Add(btnOk)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso lb.SelectedIndex >= 0 AndAlso lb.SelectedIndex < relList.Count Then
                    Return relList(lb.SelectedIndex)
                End If
                Return Nothing
            End Using
        End Function

        ' ====================================================================
        ' 確定一括移動 & 実ファイル Undo
        ' ====================================================================
        ''' <summary>
        ''' バッチ処理・Moveについて非同期でメイン処理を実行する。
        ''' </summary>
        Private Async Sub ExecuteBatchMoveAsync()
            If _workspace Is Nothing OrElse _isBusyExecuting Then Return
            Dim pendingMoves As List(Of ImportSortShot) = _workspace.Shots.Where(Function(s) s.IsPendingMove).ToList()
            Dim pendingDeletes As List(Of ImportSortShot) = _workspace.Shots.Where(Function(s) s.IsMarkedForDelete).ToList()
            Dim totalPendingShots As Integer = pendingMoves.Count + pendingDeletes.Count
            If totalPendingShots = 0 Then Return

            Dim summaryLines As List(Of String) = ImportSortService.BuildMoveSummaryLines(_workspace)
            Dim totalFiles As Integer = pendingMoves.Sum(Function(s) s.FileCount) + pendingDeletes.Sum(Function(s) s.FileCount)
            Dim noteLines As New List(Of String)()
            If pendingMoves.Count > 0 Then noteLines.Add("・移動ファイルは「直前の移動を元に戻す」で復元可能です。")
            If pendingDeletes.Count > 0 Then noteLines.Add("・削除予定ファイルは Windows の「ごみ箱」へ移動されます（ごみ箱から復元可能）。")

            Dim confirmMsg As String = String.Format(
                "以下の内容で計 {0}ショット（{1}ファイル、JPG+RAW連動）を一括実行します。よろしいですか？{2}{3}{2}{2}{4}",
                totalPendingShots,
                totalFiles,
                Environment.NewLine,
                String.Join(Environment.NewLine, noteLines),
                String.Join(Environment.NewLine, summaryLines.Take(18)))
            If summaryLines.Count > 18 Then
                confirmMsg &= Environment.NewLine & String.Format("…ほか {0}件", summaryLines.Count - 18)
            End If

            If MessageBox.Show(Me, confirmMsg, "仕分け確定・一括実行の確認", MessageBoxButtons.YesNo, If(pendingDeletes.Count > 0, MessageBoxIcon.Warning, MessageBoxIcon.Question)) <> DialogResult.Yes Then
                Return
            End If

            CancelThumbnailLoading()
            CancelPreviewLoading()
            ReplacePreviewBitmap(Nothing, False)
            SetWorkingBusy(True)
            ShowProgressOverlay(
                "仕分け一括実行中...",
                String.Format("0 / {0} ショット (0%)  ・  0 / {1} ファイル", totalPendingShots, totalFiles),
                "処理を開始しています...",
                isMarquee:=False,
                maxVal:=Math.Max(1, totalFiles),
                baseSubInfo:=String.Format("移動済: 0 / ごみ箱: 0（計 {0}ショット）", totalPendingShots))

            Dim prog As New Progress(Of ImportSortMoveProgress)(
                Sub(p)
                    If IsDisposed OrElse Disposing Then Return
                    Dim denom As Integer = If(p.TotalFiles > 0, p.TotalFiles, Math.Max(1, p.TotalShots))
                    Dim numer As Integer = If(p.TotalFiles > 0, p.CompletedFiles, p.CompletedShots)
                    Dim pct As Integer = CInt(Math.Min(100, Math.Floor((numer * 100.0) / Math.Max(1, denom))))
                    Dim countLine As String = String.Format("{0} / {1} ショット ({2}%)  ・  {3} / {4} ファイル",
                                                            p.CompletedShots, p.TotalShots, pct, p.CompletedFiles, p.TotalFiles)
                    Dim phasePrefix As String = If(String.IsNullOrWhiteSpace(p.PhaseText), "", "【" & p.PhaseText & "】 ")
                    Dim detailLine As String = phasePrefix & If(p.CurrentLabel, "")
                    Dim subLine As String = String.Format("移動済: {0}ショット / ごみ箱: {1}ショット", p.MovedShots, p.DeletedShots)

                    UpdateProgressOverlay(numer, denom, countLine, detailLine, subLine)
                    SetStatusMessage(String.Format("一括実行中 ({0}/{1}ショット / {2}%): {3}", p.CompletedShots, p.TotalShots, pct, p.CurrentLabel))
                End Sub)

            Dim execRes As ImportSortExecutionResult = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                execRes = Await Task.Run(Function() ImportSortService.ExecuteStagedMoves(_workspace, _cfg, prog, CancellationToken.None))
            Catch ex As Exception
                AppLogger.WriteError("ImportSortDialog", ex, "ExecuteBatchMoveAsync")
                MessageBox.Show(Me, "一括実行中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                HideProgressOverlay()
                SetWorkingBusy(False)
            End Try

            If IsDisposed OrElse Disposing Then Return

            If execRes IsNot Nothing Then
                If execRes.MovedFileCount > 0 OrElse execRes.DeletedFileCount > 0 Then
                    _hasCommittedChanges = True
                End If

                ' 撮影データ分析の自動登録（取込仕分け確定時）をバックグラウンドキューへ投入（画面操作をブロックしない）
                If execRes.MovedFileCount > 0 AndAlso _cfg IsNot Nothing AndAlso _cfg.IsPhotoStatsEnabled AndAlso _cfg.PhotoStatsAutoScanOnImport Then
                    Try
                        If execRes.UndoBatch IsNot Nothing AndAlso execRes.UndoBatch.MovedEntries IsNot Nothing AndAlso execRes.UndoBatch.MovedEntries.Count > 0 Then
                            Dim destFiles As New List(Of String)(execRes.UndoBatch.MovedEntries.Count)
                            For Each ent In execRes.UndoBatch.MovedEntries
                                If ent IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(ent.DestinationPath) Then
                                    destFiles.Add(ent.DestinationPath)
                                End If
                            Next
                            If destFiles.Count > 0 Then
                                PhotoExifBackgroundService.EnqueueFiles(_cfg, destFiles, "Import")
                            End If
                        ElseIf _workspace IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_workspace.RootFolder) Then
                            PhotoExifBackgroundService.EnqueueFolder(_cfg, _workspace.RootFolder, "Import", True)
                        End If
                    Catch exAuto As Exception
                        AppLogger.WriteError("ImportSortDialog", exAuto, "EnqueuePhotoExifAutoScan")
                    End Try
                End If

                Dim resultLines As New List(Of String)()
                If execRes.MovedShotCount > 0 OrElse execRes.MovedFileCount > 0 Then
                    resultLines.Add(String.Format("移動完了: {0}ショット ({1}ファイル)", execRes.MovedShotCount, execRes.MovedFileCount))
                End If
                If execRes.DeletedShotCount > 0 OrElse execRes.DeletedFileCount > 0 Then
                    resultLines.Add(String.Format("ごみ箱へ削除完了: {0}ショット ({1}ファイル)", execRes.DeletedShotCount, execRes.DeletedFileCount))
                End If
                If execRes.CreatedFolderCount > 0 Then
                    resultLines.Add(String.Format("新規作成フォルダ: {0}件", execRes.CreatedFolderCount))
                End If
                If execRes.SkippedCount > 0 Then
                    resultLines.Add(String.Format("スキップ: {0}ショット", execRes.SkippedCount))
                End If
                If execRes.FailedCount > 0 Then
                    resultLines.Add(String.Format("失敗: {0}ショット", execRes.FailedCount))
                End If
                If execRes.Errors.Count > 0 Then
                    resultLines.Add("")
                    resultLines.Add("詳細:")
                    For Each errLine In execRes.Errors.Take(10)
                        resultLines.Add("・" & errLine)
                    Next
                End If

                MessageBox.Show(Me,
                                String.Join(Environment.NewLine, resultLines),
                                "仕分け一括実行 完了",
                                MessageBoxButtons.OK,
                                If(execRes.FailedCount > 0 OrElse execRes.SkippedCount > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))

                ClearThumbCache()
                LoadWorkspaceAsync(preserveFolderRel:=True)
            End If
        End Sub

        ''' <summary>
        ''' Immediate・Delete・選択中項目について非同期でメイン処理を実行する。
        ''' </summary>
        Private Async Sub ExecuteImmediateDeleteSelectedAsync()
            If _workspace Is Nothing OrElse _isBusyExecuting Then Return
            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            If sel.Count = 0 Then Return

            Dim fileCnt As Integer = sel.Sum(Function(s) s.FileCount)
            Dim sampleNames As String = String.Join(Environment.NewLine, sel.Take(8).Select(Function(s) "・" & s.BaseName & " [" & s.GetPairBadgeText() & "]"))
            If sel.Count > 8 Then
                sampleNames &= Environment.NewLine & String.Format("…ほか {0}ショット", sel.Count - 8)
            End If
            Dim confirmMsg As String = String.Format(
                "選択中の {0}ショット（計 {1}ファイル、JPG+RAW連動）を今すぐ Windows の「ごみ箱」へ移動します。よろしいですか？{2}（ごみ箱から復元できます）{2}{2}{3}",
                sel.Count, fileCnt, Environment.NewLine, sampleNames)
            If MessageBox.Show(Me, confirmMsg, "今すぐごみ箱へ削除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
                Return
            End If

            CancelThumbnailLoading()
            CancelPreviewLoading()
            ReplacePreviewBitmap(Nothing, False)
            SetWorkingBusy(True)
            ShowProgressOverlay(
                "ごみ箱へ移動中...",
                String.Format("0 / {0} ショット (0%)  ・  0 / {1} ファイル", sel.Count, fileCnt),
                "ごみ箱への移動を開始しています...",
                isMarquee:=False,
                maxVal:=Math.Max(1, fileCnt),
                baseSubInfo:=String.Format("削除済: 0 / {0}ショット", sel.Count))

            Dim prog As New Progress(Of ImportSortMoveProgress)(
                Sub(p)
                    If IsDisposed OrElse Disposing Then Return
                    Dim denom As Integer = If(p.TotalFiles > 0, p.TotalFiles, Math.Max(1, p.TotalShots))
                    Dim numer As Integer = If(p.TotalFiles > 0, p.CompletedFiles, p.CompletedShots)
                    Dim pct As Integer = CInt(Math.Min(100, Math.Floor((numer * 100.0) / Math.Max(1, denom))))
                    Dim countLine As String = String.Format("{0} / {1} ショット ({2}%)  ・  {3} / {4} ファイル",
                                                            p.CompletedShots, p.TotalShots, pct, p.CompletedFiles, p.TotalFiles)
                    Dim subLine As String = String.Format("削除済: {0} / {1}ショット", p.DeletedShots, p.TotalShots)

                    UpdateProgressOverlay(numer, denom, countLine, If(p.CurrentLabel, ""), subLine)
                    SetStatusMessage(String.Format("ごみ箱へ移動中 ({0}/{1}ショット / {2}%): {3}", p.CompletedShots, p.TotalShots, pct, p.CurrentLabel))
                End Sub)

            Dim delRes As ImportSortExecutionResult = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                delRes = Await Task.Run(Function() ImportSortService.DeleteShotsImmediatelyToRecycleBin(sel, prog, CancellationToken.None))
            Catch ex As Exception
                AppLogger.WriteError("ImportSortDialog", ex, "ExecuteImmediateDeleteSelectedAsync")
                MessageBox.Show(Me, "ごみ箱への移動中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                HideProgressOverlay()
                SetWorkingBusy(False)
            End Try

            If IsDisposed OrElse Disposing Then Return

            If delRes IsNot Nothing AndAlso delRes.DeletedFileCount > 0 Then
                _hasCommittedChanges = True
                ' 画面上の未確定仕分けを失わないよう、削除済みショットのみワークスペースから除外
                Dim deletedIds As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                For Each s In sel
                    If Not s.PairedFilePaths.Any(Function(fp) File.Exists(fp)) Then
                        deletedIds.Add(s.ShotId)
                    End If
                Next
                _workspace.Shots.RemoveAll(Function(s) deletedIds.Contains(s.ShotId))
                For Each id In deletedIds
                    _cutShotIds.Remove(id)
                Next
                RefreshTreeNodeLabelsInPlace()
                RefreshShotsViewAsync()
                UpdateAllSummariesAndButtons()
                SetStatusMessage(String.Format("{0}ショット ({1}ファイル) を Windows ごみ箱へ削除しました。", delRes.DeletedShotCount, delRes.DeletedFileCount))
            End If

            If delRes IsNot Nothing AndAlso delRes.Errors.Count > 0 Then
                MessageBox.Show(Me,
                                "一部ファイルの削除に失敗しました:" & Environment.NewLine & String.Join(Environment.NewLine, delRes.Errors.Take(10)),
                                "削除警告",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning)
            End If
        End Sub

        ''' <summary>
        ''' Real・ファイル・元に戻す（Undo）履歴について非同期でメイン処理を実行する。
        ''' </summary>
        Private Async Sub ExecuteRealFileUndoAsync()
            If _isBusyExecuting Then Return
            Dim latest As ImportSortUndoBatch = ImportSortService.GetLatestUndoBatchForRoot(_rootFolder, _cfg)
            If latest Is Nothing Then
                MessageBox.Show(Me, "このフォルダで元に戻せる移動履歴がありません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Dim warnPending As String = If(_workspace IsNot Nothing AndAlso _workspace.Shots.Any(Function(s) s.IsPendingChange),
                                           Environment.NewLine & "※現在画面上で指定中の未確定仕分け・削除予定はリセットされます。",
                                           "")
            Dim msg As String = String.Format(
                "直前の確定移動（{0} 実行 / {1}ショット・{2}ファイル）を元のフォルダへ戻します。よろしいですか？{3}",
                latest.ExecutedAtIso, latest.ShotCount, latest.MovedEntries.Count, warnPending)
            If MessageBox.Show(Me, msg, "直前の移動を元に戻す (Undo)", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If

            CancelThumbnailLoading()
            CancelPreviewLoading()
            ReplacePreviewBitmap(Nothing, False)
            SetWorkingBusy(True)
            ShowProgressOverlay(
                "直前の移動を元に戻しています...",
                String.Format("0 / {0} ファイル (0%)", latest.MovedEntries.Count),
                "復元処理を開始しています...",
                isMarquee:=False,
                maxVal:=Math.Max(1, latest.MovedEntries.Count),
                baseSubInfo:="元のフォルダへ復元中")

            Dim prog As New Progress(Of ImportSortMoveProgress)(
                Sub(p)
                    If IsDisposed OrElse Disposing Then Return
                    Dim denom As Integer = Math.Max(1, p.TotalFiles)
                    Dim pct As Integer = CInt(Math.Min(100, Math.Floor((p.CompletedFiles * 100.0) / denom)))
                    Dim countLine As String = String.Format("{0} / {1} ファイル ({2}%)", p.CompletedFiles, p.TotalFiles, pct)
                    UpdateProgressOverlay(p.CompletedFiles, denom, countLine, If(p.CurrentLabel, ""))
                    SetStatusMessage(String.Format("元に戻しています ({0}/{1}ファイル / {2}%): {3}", p.CompletedFiles, p.TotalFiles, pct, p.CurrentLabel))
                End Sub)

            Dim undoRes As ImportSortUndoResult = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                undoRes = Await Task.Run(Function() ImportSortService.ExecuteUndoLatestBatch(_rootFolder, _cfg, prog))
            Catch ex As Exception
                AppLogger.WriteError("ImportSortDialog", ex, "ExecuteRealFileUndoAsync")
                MessageBox.Show(Me, "元に戻す処理中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                HideProgressOverlay()
                SetWorkingBusy(False)
            End Try

            If IsDisposed OrElse Disposing Then Return

            If undoRes IsNot Nothing Then
                If undoRes.RestoredFileCount > 0 Then
                    _hasCommittedChanges = True
                End If
                Dim lines As New List(Of String)()
                lines.Add(String.Format("復元完了: {0}ファイル", undoRes.RestoredFileCount))
                If undoRes.RemovedEmptyFolderCount > 0 Then
                    lines.Add(String.Format("空になった新規フォルダ削除: {0}件", undoRes.RemovedEmptyFolderCount))
                End If
                If undoRes.SkippedCount > 0 OrElse undoRes.FailedCount > 0 Then
                    lines.Add(String.Format("スキップ: {0}件 / 失敗: {1}件", undoRes.SkippedCount, undoRes.FailedCount))
                End If
                If undoRes.Errors.Count > 0 Then
                    lines.Add("")
                    For Each errLine In undoRes.Errors.Take(10)
                        lines.Add("・" & errLine)
                    Next
                End If
                MessageBox.Show(Me, String.Join(Environment.NewLine, lines), "元に戻す (Undo) 結果", MessageBoxButtons.OK,
                                If(undoRes.FailedCount > 0 OrElse undoRes.SkippedCount > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))

                ClearThumbCache()
                LoadWorkspaceAsync(preserveFolderRel:=False)
            End If
        End Sub

        ' ====================================================================
        ' 拡大ライトボックス連携
        ' ====================================================================
        ''' <summary>
        ''' Lightbox・Focused・ショットについて対象フォルダ・画面・外部ツールを開く（SampleImageViewerDialog を開く）。
        ''' </summary>
        Private Sub OpenLightboxForFocusedShot()
            Dim shot As ImportSortShot = GetPrimaryFocusedShot()
            If shot Is Nothing OrElse Not shot.HasImage Then Return

            Dim imagePaths As New List(Of String)()
            Dim lightboxShots As New List(Of ImportSortShot)()
            Dim initImgIdx As Integer = 0

            For i As Integer = 0 To _displayedShots.Count - 1
                Dim s As ImportSortShot = _displayedShots(i)
                If s.HasImage AndAlso Not String.IsNullOrWhiteSpace(s.PreviewImagePath) AndAlso File.Exists(s.PreviewImagePath) Then
                    If Object.ReferenceEquals(s, shot) Then
                        initImgIdx = imagePaths.Count
                    End If
                    imagePaths.Add(s.PreviewImagePath)
                    lightboxShots.Add(s)
                End If
            Next

            If imagePaths.Count = 0 Then Return

            Dim onLightboxDelete As Func(Of Integer, Boolean) =
                Function(imgIdx As Integer) As Boolean
                    If imgIdx < 0 OrElse imgIdx >= lightboxShots.Count Then Return False
                    Dim targetShot As ImportSortShot = lightboxShots(imgIdx)
                    If targetShot Is Nothing Then Return False
                    If targetShot.IsMarkedForDelete Then
                        SetStatusMessage(String.Format("{0} はすでに削除予定に入っています。", targetShot.BaseName))
                        Return False
                    End If
                    StageMoveShotsToFolder(New List(Of ImportSortShot) From {targetShot}, ImportSortShot.TrashRelPath, "削除予定(Del)", autoAdvanceSingle:=False)
                    Dim removedFromView As Boolean = Not (chkShowOriginalView.Checked AndAlso Not String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase))
                    If removedFromView Then
                        lightboxShots.RemoveAt(imgIdx)
                    End If
                    Return removedFromView
                End Function

            Using dlg As New SampleImageViewerDialog(imagePaths, initImgIdx, "取込元", onLightboxDelete)
                dlg.ShowDialog(Me)
                Dim syncedImgIdx As Integer = dlg.GetSelectedIndex()
                If syncedImgIdx >= 0 AndAlso syncedImgIdx < lightboxShots.Count Then
                    Dim targetId As String = lightboxShots(syncedImgIdx).ShotId
                    Dim dispIdx As Integer = _displayedShots.FindIndex(Function(s) String.Equals(s.ShotId, targetId, StringComparison.OrdinalIgnoreCase))
                    If dispIdx >= 0 Then
                        SelectOnlyIndex(dispIdx)
                    End If
                End If
            End Using
            If lvShots.CanFocus Then lvShots.Focus()
        End Sub

        ' ====================================================================
        ' エクスプローラー風 ドラッグ＆ドロップ (lvShots -> tvFolders)
        ' ====================================================================
        ''' <summary>
        ''' ドロップ・Highlightについて内容や選択状態をクリアする。
        ''' </summary>
        Private Sub ClearDropHighlight()
            dragExpandTimer.Stop()
            _dragHoverExpandNode = Nothing
            If _dropHighlightNode IsNot Nothing Then
                Try
                    _dropHighlightNode.BackColor = _dropHighlightPrevBack
                    _dropHighlightNode.ForeColor = _dropHighlightPrevFore
                Catch
                End Try
                _dropHighlightNode = Nothing
            End If
        End Sub

        ''' <summary>
        ''' ドロップ・Highlightについて対象の値を設定する。
        ''' </summary>
        Private Sub SetDropHighlight(node As TreeNode)
            If Object.ReferenceEquals(_dropHighlightNode, node) Then Return
            ClearDropHighlight()
            If node Is Nothing Then Return
            _dropHighlightNode = node
            _dropHighlightPrevBack = node.BackColor
            _dropHighlightPrevFore = node.ForeColor
            node.BackColor = Color.FromArgb(37, 99, 235)
            node.ForeColor = Color.White

            If node.Nodes.Count > 0 AndAlso Not node.IsExpanded Then
                _dragHoverExpandNode = node
                dragExpandTimer.Start()
            End If
        End Sub

        ''' <summary>
        ''' ドラッグ・Expand・タイマー（dragExpandTimer）のタイマー定期発火時イベントを処理する。
        ''' </summary>
        Private Sub dragExpandTimer_Tick(sender As Object, e As EventArgs) Handles dragExpandTimer.Tick
            dragExpandTimer.Stop()
            If _dragHoverExpandNode IsNot Nothing AndAlso Not _dragHoverExpandNode.IsExpanded Then
                _dragHoverExpandNode.Expand()
            End If
        End Sub

        ''' <summary>
        ''' lv・ショット群・項目・ドラッグに関する処理を実行する。
        ''' </summary>
        Private Sub lvShots_ItemDrag(sender As Object, e As ItemDragEventArgs) Handles lvShots.ItemDrag
            If _isBusyExecuting Then Return
            Dim draggedItem As ListViewItem = TryCast(e.Item, ListViewItem)
            If draggedItem IsNot Nothing AndAlso Not draggedItem.Selected Then
                lvShots.SelectedItems.Clear()
                draggedItem.Selected = True
            End If

            Dim selectedShots As List(Of ImportSortShot) = GetSelectedShots()
            If selectedShots.Count = 0 Then Return

            Dim dataObj As New DataObject()
            dataObj.SetData("PhotoTools.ImportSortShots", selectedShots)
            lvShots.DoDragDrop(dataObj, DragDropEffects.Move)
            ClearDropHighlight()
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のドラッグ進入時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_DragEnter(sender As Object, e As DragEventArgs) Handles tvFolders.DragEnter
            If e.Data IsNot Nothing AndAlso e.Data.GetDataPresent("PhotoTools.ImportSortShots") Then
                e.Effect = DragDropEffects.Move
            Else
                e.Effect = DragDropEffects.None
            End If
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のドラッグ移動時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_DragOver(sender As Object, e As DragEventArgs) Handles tvFolders.DragOver
            If e.Data Is Nothing OrElse Not e.Data.GetDataPresent("PhotoTools.ImportSortShots") Then
                e.Effect = DragDropEffects.None
                ClearDropHighlight()
                Return
            End If

            Dim pt As Point = tvFolders.PointToClient(New Point(e.X, e.Y))
            Dim targetNode As TreeNode = tvFolders.GetNodeAt(pt)
            If targetNode Is Nothing Then
                e.Effect = DragDropEffects.None
                ClearDropHighlight()
                Return
            End If

            Dim targetRel As String = If(TryCast(targetNode.Tag, String), "")
            Dim draggedShots As List(Of ImportSortShot) = TryCast(e.Data.GetData("PhotoTools.ImportSortShots"), List(Of ImportSortShot))
            If draggedShots Is Nothing OrElse draggedShots.Count = 0 Then
                e.Effect = DragDropEffects.None
                ClearDropHighlight()
                Return
            End If

            Dim anyDifferent As Boolean = draggedShots.Any(Function(s) Not String.Equals(s.CurrentFolderRel, targetRel, StringComparison.OrdinalIgnoreCase))
            If Not anyDifferent Then
                e.Effect = DragDropEffects.None
                ClearDropHighlight()
                Return
            End If

            e.Effect = DragDropEffects.Move
            SetDropHighlight(targetNode)
            Dim targetDisp As String = If(String.Equals(targetRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase),
                                          "削除予定（ごみ箱へ）",
                                          If(String.IsNullOrWhiteSpace(targetRel), "(日付ルート)", targetRel))
            SetStatusMessage(String.Format("ドロップで {0}ショット ({1}ファイル) を「{2}」へ指定",
                                           draggedShots.Count, draggedShots.Sum(Function(s) s.FileCount), targetDisp))
        End Sub

        ''' <summary>
        ''' tv・Folders・ドラッグ・Leaveに関する処理を実行する。
        ''' </summary>
        Private Sub tvFolders_DragLeave(sender As Object, e As EventArgs) Handles tvFolders.DragLeave
            ClearDropHighlight()
        End Sub

        ''' <summary>
        ''' Folders（tvFolders）のファイル/項目ドロップ時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_DragDrop(sender As Object, e As DragEventArgs) Handles tvFolders.DragDrop
            Try
                If e.Data Is Nothing OrElse Not e.Data.GetDataPresent("PhotoTools.ImportSortShots") Then Return
                Dim pt As Point = tvFolders.PointToClient(New Point(e.X, e.Y))
                Dim targetNode As TreeNode = tvFolders.GetNodeAt(pt)
                If targetNode Is Nothing Then Return

                Dim targetRel As String = If(TryCast(targetNode.Tag, String), "")
                Dim draggedShots As List(Of ImportSortShot) = TryCast(e.Data.GetData("PhotoTools.ImportSortShots"), List(Of ImportSortShot))
                If draggedShots Is Nothing OrElse draggedShots.Count = 0 Then Return

                StageMoveShotsToFolder(draggedShots, targetRel, "ドラッグ移動", autoAdvanceSingle:=False)
            Finally
                ClearDropHighlight()
            End Try
        End Sub

        ' ====================================================================
        ' キーボードショートカット (ProcessCmdKey)
        ' ====================================================================
        ''' <summary>
        ''' フォーム全体のショートカットキー入力を先取りして処理する。
        ''' </summary>
        Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
            If _isBusyExecuting Then Return MyBase.ProcessCmdKey(msg, keyData)

            Dim keyCode As Keys = keyData And Keys.KeyCode
            Dim isCtrl As Boolean = ((keyData And Keys.Control) = Keys.Control)
            Dim isShift As Boolean = ((keyData And Keys.Shift) = Keys.Shift)
            Dim isAlt As Boolean = ((keyData And Keys.Alt) = Keys.Alt)

            If isAlt Then Return MyBase.ProcessCmdKey(msg, keyData)

            If isCtrl AndAlso Not isShift Then
                Select Case keyCode
                    Case Keys.X
                        CutSelectedShots()
                        Return True
                    Case Keys.V
                        PasteCutShotsToCurrentFolder()
                        Return True
                    Case Keys.Z
                        PerformStagingUndo()
                        Return True
                    Case Keys.A
                        If lvShots.Items.Count > 0 Then
                            _isUpdatingSelection = True
                            lvShots.BeginUpdate()
                            Try
                                For Each lvi As ListViewItem In lvShots.Items
                                    lvi.Selected = True
                                Next
                            Finally
                                lvShots.EndUpdate()
                                _isUpdatingSelection = False
                            End Try
                            UpdateRightPreviewForSelection()
                        End If
                        Return True
                End Select
            End If

            Dim focusedCtrl As Control = GetFocusedLeafControl()
            Dim isTextInput As Boolean = (TypeOf focusedCtrl Is TextBoxBase AndAlso Not DirectCast(focusedCtrl, TextBoxBase).ReadOnly) OrElse
                                         (TypeOf focusedCtrl Is ComboBox AndAlso DirectCast(focusedCtrl, ComboBox).DropDownStyle <> ComboBoxStyle.DropDownList)
            If isTextInput Then Return MyBase.ProcessCmdKey(msg, keyData)

            If Not isCtrl Then
                ' 数字キー 1〜9 / NumPad1〜9
                Dim digit As Integer = GetDigitFromKey(keyCode)
                If digit >= 1 AndAlso digit <= 9 Then
                    Dim targetFolder As ImportSortFolderNode = ImportSortService.FindFolderByShortcut(_workspace, digit)
                    If targetFolder Is Nothing Then
                        SetStatusMessage(String.Format("ショートカット [{0}] に対応する直下フォルダがありません（N キーまたは「＋連番」で追加できます）。", digit))
                        Return True
                    End If
                    If isShift Then
                        StageRangeFillUpToFocused(targetFolder.RelPath)
                    Else
                        Dim sel As List(Of ImportSortShot) = GetSelectedShots()
                        If sel.Count > 0 Then
                            StageMoveShotsToFolder(sel, targetFolder.RelPath, String.Format("キー[{0}]割当", digit), autoAdvanceSingle:=chkAutoAdvance.Checked)
                        End If
                    End If
                    Return True
                ElseIf digit = 0 AndAlso Not isShift Then
                    Dim sel As List(Of ImportSortShot) = GetSelectedShots()
                    If sel.Count > 0 Then
                        StageResetShotsToOriginal(sel)
                        Return True
                    End If
                End If

                Select Case keyCode
                    Case Keys.Delete
                        If HandleDeleteKeyAction(isShift, focusedCtrl) Then
                            Return True
                        End If
                    Case Keys.Back
                        If Not isShift Then
                            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
                            If sel.Count > 0 Then
                                StageResetShotsToOriginal(sel)
                                Return True
                            End If
                        End If
                    Case Keys.N
                        If Not isShift Then
                            Dim baseParent As String = If(String.Equals(_currentFolderRel, ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase), "", _currentFolderRel)
                            AddSequentialSubFolder(baseParent)
                            Return True
                        End If
                    Case Keys.F2
                        If focusedCtrl Is tvFolders AndAlso Not String.IsNullOrWhiteSpace(_currentFolderRel) Then
                            RenameCurrentFolder()
                            Return True
                        End If
                    Case Keys.Space, Keys.Enter
                        If focusedCtrl Is lvShots AndAlso lvShots.SelectedItems.Count > 0 Then
                            OpenLightboxForFocusedShot()
                            Return True
                        End If
                    Case Keys.Escape
                        If _cutShotIds.Count > 0 Then
                            _cutShotIds.Clear()
                            RefreshVisibleShotItemStyles()
                            UpdateAllSummariesAndButtons()
                            SetStatusMessage("切り取りをキャンセルしました。")
                            Return True
                        End If
                End Select
            End If

            Return MyBase.ProcessCmdKey(msg, keyData)
        End Function

        ''' <summary>
        ''' Delete・キー・アクションについてイベントまたは要求を処理する。
        ''' </summary>
        Private Function HandleDeleteKeyAction(isShift As Boolean, focusedCtrl As Control) As Boolean
            If _isBusyExecuting OrElse _workspace Is Nothing Then Return False

            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            If sel.Count = 0 AndAlso lvShots.FocusedItem IsNot Nothing Then
                Dim focusedShot As ImportSortShot = TryCast(lvShots.FocusedItem.Tag, ImportSortShot)
                If focusedShot IsNot Nothing Then
                    sel.Add(focusedShot)
                End If
            End If

            If sel.Count > 0 Then
                If isShift OrElse sel.All(Function(s) s.IsMarkedForDelete) Then
                    ExecuteImmediateDeleteSelectedAsync()
                Else
                    StageMoveShotsToFolder(sel, ImportSortShot.TrashRelPath, "削除予定(Del)", autoAdvanceSingle:=chkAutoAdvance.Checked)
                End If
                Return True
            End If

            If focusedCtrl Is tvFolders AndAlso Not isShift Then
                Dim selNode As ImportSortFolderNode = ImportSortService.FindFolderNode(_workspace, _currentFolderRel)
                If selNode IsNot Nothing AndAlso Not selNode.IsRoot AndAlso Not selNode.IsTrash Then
                    DeleteCurrentVirtualFolder()
                    Return True
                End If
            End If

            SetStatusMessage("削除する写真を選択してください（写真をクリックしてから Del キー）。")
            Return True
        End Function

        ''' <summary>
        ''' ショット群（lvShots）のキー押下時イベントを処理する。
        ''' </summary>
        Private Sub lvShots_KeyDown(sender As Object, e As KeyEventArgs) Handles lvShots.KeyDown
            If _isBusyExecuting Then Return
            If e.KeyCode = Keys.Delete AndAlso Not e.Control AndAlso Not e.Alt Then
                If HandleDeleteKeyAction(e.Shift, lvShots) Then
                    e.Handled = True
                    e.SuppressKeyPress = True
                End If
            End If
        End Sub

        ''' <summary>
        ''' Focused・末端・コントロールについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetFocusedLeafControl() As Control
            Dim ctrl As Control = Me.ActiveControl
            While TypeOf ctrl Is ContainerControl
                Dim child As Control = DirectCast(ctrl, ContainerControl).ActiveControl
                If child Is Nothing OrElse child Is ctrl Then Exit While
                ctrl = child
            End While
            Return ctrl
        End Function

        ''' <summary>
        ''' Digit・キーについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetDigitFromKey(k As Keys) As Integer
            If k >= Keys.D0 AndAlso k <= Keys.D9 Then Return CInt(k - Keys.D0)
            If k >= Keys.NumPad0 AndAlso k <= Keys.NumPad9 Then Return CInt(k - Keys.NumPad0)
            Return -1
        End Function

        ' ====================================================================
        ' イベントハンドラ
        ' ====================================================================
        ''' <summary>
        ''' Folders（tvFolders）のツリーノード選択確定時イベントを処理する。
        ''' </summary>
        Private Sub tvFolders_AfterSelect(sender As Object, e As TreeViewEventArgs) Handles tvFolders.AfterSelect
            If _isUpdatingUi OrElse e Is Nothing OrElse e.Node Is Nothing Then Return
            Dim rel As String = If(TryCast(e.Node.Tag, String), "")
            If String.Equals(rel, _currentFolderRel, StringComparison.OrdinalIgnoreCase) Then Return
            _currentFolderRel = rel
            RefreshShotsViewAsync()
            UpdateAllSummariesAndButtons()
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
        ''' フォルダツリー・メニュー（ctxTreeMenu）のメニュー展開直前イベントを処理する。
        ''' </summary>
        Private Sub ctxTreeMenu_Opening(sender As Object, e As CancelEventArgs) Handles ctxTreeMenu.Opening
            Dim selFolder As ImportSortFolderNode = ImportSortService.FindFolderNode(_workspace, _currentFolderRel)
            Dim isNormalSub As Boolean = (selFolder IsNot Nothing AndAlso Not selFolder.IsRoot AndAlso Not selFolder.IsTrash)
            Dim isNotTrash As Boolean = (selFolder Is Nothing OrElse Not selFolder.IsTrash)
            mnuTreePaste.Enabled = (_cutShotIds.Count > 0)
            mnuTreeAddSeq.Enabled = isNotTrash
            mnuTreeAddNamed.Enabled = isNotTrash
            mnuTreeRename.Enabled = isNormalSub
            mnuTreeDeleteVirtual.Enabled = isNormalSub
            mnuTreeDeleteVirtual.Text = If(selFolder IsNot Nothing AndAlso selFolder.ExistsOnDisk, "フォルダをごみ箱へ削除...", "空の新規予定フォルダを削除")
            mnuTreeOpenExplorer.Enabled = (selFolder IsNot Nothing AndAlso selFolder.ExistsOnDisk)
        End Sub

        ''' <summary>
        ''' ショット・メニュー（ctxShotMenu）のメニュー展開直前イベントを処理する。
        ''' </summary>
        Private Sub ctxShotMenu_Opening(sender As Object, e As CancelEventArgs) Handles ctxShotMenu.Opening
            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            Dim hasSel As Boolean = (sel.Count > 0)
            mnuShotMoveTo.Enabled = hasSel
            mnuShotCut.Enabled = hasSel
            mnuShotMarkDelete.Enabled = (hasSel AndAlso sel.Any(Function(s) Not s.IsMarkedForDelete))
            mnuShotDeleteNow.Enabled = hasSel
            mnuShotReset.Enabled = (hasSel AndAlso sel.Any(Function(s) s.IsPendingChange))
            mnuShotLightbox.Enabled = (hasSel AndAlso sel(0).HasImage)
            mnuShotRevealExplorer.Enabled = hasSel

            mnuShotMoveTo.DropDownItems.Clear()
            If _workspace IsNot Nothing AndAlso hasSel Then
                For Each f In _workspace.Folders
                    Dim targetRel As String = f.RelPath
                    Dim label As String
                    If f.IsRoot Then
                        label = "(日付ルート直下)"
                    ElseIf f.IsTrash Then
                        label = "🗑 削除予定（ごみ箱へ）"
                    ElseIf f.ShortcutIndex > 0 Then
                        label = String.Format("[{0}] {1}", f.ShortcutIndex, f.RelPath)
                    Else
                        label = f.RelPath
                    End If
                    Dim mi As New ToolStripMenuItem(label)
                    If f.IsTrash Then
                        mi.ForeColor = Color.FromArgb(185, 28, 28)
                    End If
                    AddHandler mi.Click, Sub()
                                             StageMoveShotsToFolder(GetSelectedShots(), targetRel, If(f.IsTrash, "削除予定指定", "右クリック移動"), autoAdvanceSingle:=False)
                                         End Sub
                    mnuShotMoveTo.DropDownItems.Add(mi)
                Next
            End If
        End Sub

        ''' <summary>
        ''' ショット群（lvShots）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvShots_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvShots.SelectedIndexChanged
            If _isUpdatingUi OrElse _isUpdatingSelection Then Return
            UpdateRightPreviewForSelection()
        End Sub

        ''' <summary>
        ''' ショット群（lvShots）のダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub lvShots_DoubleClick(sender As Object, e As EventArgs) Handles lvShots.DoubleClick
            OpenLightboxForFocusedShot()
        End Sub

        ''' <summary>
        ''' プレビュー（picPreview）のダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub picPreview_DoubleClick(sender As Object, e As EventArgs) Handles picPreview.DoubleClick
            OpenLightboxForFocusedShot()
        End Sub

        ''' <summary>
        ''' Open・Lightbox（btnOpenLightbox）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenLightbox_Click(sender As Object, e As EventArgs) Handles btnOpenLightbox.Click
            OpenLightboxForFocusedShot()
        End Sub

        ''' <summary>
        ''' Go・上へ（btnGoUp）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnGoUp_Click(sender As Object, e As EventArgs) Handles btnGoUp.Click
            If String.IsNullOrWhiteSpace(_currentFolderRel) Then Return
            _currentFolderRel = ImportSortService.GetParentRelPath(_currentFolderRel)
            RebuildFolderTree()
            RefreshShotsViewAsync()
            UpdateAllSummariesAndButtons()
        End Sub

        ''' <summary>
        ''' Show・Original・表示（chkShowOriginalView）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkShowOriginalView_CheckedChanged(sender As Object, e As EventArgs) Handles chkShowOriginalView.CheckedChanged
            If _isUpdatingUi Then Return
            RefreshShotsViewAsync()
        End Sub

        ''' <summary>
        ''' サムネイル・サイズ（cmbThumbSize）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbThumbSize_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbThumbSize.SelectedIndexChanged
            If _isUpdatingUi Then Return
            Select Case cmbThumbSize.SelectedIndex
                Case 0
                    _thumbWidth = 128
                    _thumbHeight = 96
                Case 2
                    _thumbWidth = 224
                    _thumbHeight = 168
                Case Else
                    _thumbWidth = 168
                    _thumbHeight = 126
            End Select
            RefreshShotsViewAsync()
        End Sub

        ''' <summary>
        ''' Add・Seq・フォルダ（btnAddSeqFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnAddSeqFolder_Click(sender As Object, e As EventArgs) Handles btnAddSeqFolder.Click
            AddSequentialSubFolder(_currentFolderRel)
        End Sub

        ''' <summary>
        ''' Add・Named・フォルダ（btnAddNamedFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnAddNamedFolder_Click(sender As Object, e As EventArgs) Handles btnAddNamedFolder.Click
            AddNamedSubFolder(_currentFolderRel)
        End Sub

        ''' <summary>
        ''' リネーム・フォルダ（btnRenameFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRenameFolder_Click(sender As Object, e As EventArgs) Handles btnRenameFolder.Click
            RenameCurrentFolder()
        End Sub

        ''' <summary>
        ''' Delete・Virtual・フォルダ（btnDeleteVirtualFolder）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnDeleteVirtualFolder_Click(sender As Object, e As EventArgs) Handles btnDeleteVirtualFolder.Click
            DeleteCurrentVirtualFolder()
        End Sub

        ''' <summary>
        ''' フォルダツリー・貼り付け（mnuTreePaste）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuTreePaste_Click(sender As Object, e As EventArgs) Handles mnuTreePaste.Click
            PasteCutShotsToCurrentFolder()
        End Sub

        ''' <summary>
        ''' フォルダツリー・Add・Seq（mnuTreeAddSeq）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuTreeAddSeq_Click(sender As Object, e As EventArgs) Handles mnuTreeAddSeq.Click
            AddSequentialSubFolder(_currentFolderRel)
        End Sub

        ''' <summary>
        ''' フォルダツリー・Add・Named（mnuTreeAddNamed）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuTreeAddNamed_Click(sender As Object, e As EventArgs) Handles mnuTreeAddNamed.Click
            AddNamedSubFolder(_currentFolderRel)
        End Sub

        ''' <summary>
        ''' フォルダツリー・リネーム（mnuTreeRename）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuTreeRename_Click(sender As Object, e As EventArgs) Handles mnuTreeRename.Click
            RenameCurrentFolder()
        End Sub

        ''' <summary>
        ''' フォルダツリー・Delete・Virtual（mnuTreeDeleteVirtual）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuTreeDeleteVirtual_Click(sender As Object, e As EventArgs) Handles mnuTreeDeleteVirtual.Click
            DeleteCurrentVirtualFolder()
        End Sub

        ''' <summary>
        ''' フォルダツリー・Open・エクスプローラー（mnuTreeOpenExplorer）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub mnuTreeOpenExplorer_Click(sender As Object, e As EventArgs) Handles mnuTreeOpenExplorer.Click
            If _workspace Is Nothing Then Return
            Dim fullPath As String = If(String.IsNullOrWhiteSpace(_currentFolderRel), _workspace.RootFolder, Path.Combine(_workspace.RootFolder, _currentFolderRel))
            If Directory.Exists(fullPath) Then
                Try
                    Process.Start(New ProcessStartInfo("explorer.exe", """" & fullPath & """") With {.UseShellExecute = True})
                Catch
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Cut・選択中項目（btnCutSelected）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCutSelected_Click(sender As Object, e As EventArgs) Handles btnCutSelected.Click
            CutSelectedShots()
        End Sub

        ''' <summary>
        ''' 貼り付け・Here（btnPasteHere）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnPasteHere_Click(sender As Object, e As EventArgs) Handles btnPasteHere.Click
            PasteCutShotsToCurrentFolder()
        End Sub

        ''' <summary>
        ''' 範囲・Assign（btnRangeAssign）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRangeAssign_Click(sender As Object, e As EventArgs) Handles btnRangeAssign.Click
            If _displayedShots.Count = 0 Then Return
            Dim chosenRel As String = PromptChooseTargetFolder("ここまで一括割当の移動先フォルダ選択")
            If chosenRel Is Nothing Then Return
            StageRangeFillUpToFocused(chosenRel)
        End Sub

        ''' <summary>
        ''' Delete・選択中項目（btnDeleteSelected）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnDeleteSelected_Click(sender As Object, e As EventArgs) Handles btnDeleteSelected.Click
            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            If sel.Count = 0 Then Return
            If sel.All(Function(s) s.IsMarkedForDelete) Then
                ExecuteImmediateDeleteSelectedAsync()
            Else
                StageMoveShotsToFolder(sel, ImportSortShot.TrashRelPath, "削除予定指定", autoAdvanceSingle:=chkAutoAdvance.Checked)
            End If
        End Sub

        ''' <summary>
        ''' Reset・選択中項目（btnResetSelected）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnResetSelected_Click(sender As Object, e As EventArgs) Handles btnResetSelected.Click
            StageResetShotsToOriginal(GetSelectedShots())
        End Sub

        ''' <summary>
        ''' ショット・Cut（mnuShotCut）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuShotCut_Click(sender As Object, e As EventArgs) Handles mnuShotCut.Click
            CutSelectedShots()
        End Sub

        ''' <summary>
        ''' ショット・Mark・Delete（mnuShotMarkDelete）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuShotMarkDelete_Click(sender As Object, e As EventArgs) Handles mnuShotMarkDelete.Click
            Dim sel As List(Of ImportSortShot) = GetSelectedShots()
            If sel.Count = 0 Then Return
            StageMoveShotsToFolder(sel, ImportSortShot.TrashRelPath, "削除予定指定", autoAdvanceSingle:=False)
        End Sub

        ''' <summary>
        ''' ショット・Delete・Now（mnuShotDeleteNow）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuShotDeleteNow_Click(sender As Object, e As EventArgs) Handles mnuShotDeleteNow.Click
            ExecuteImmediateDeleteSelectedAsync()
        End Sub

        ''' <summary>
        ''' ショット・Reset（mnuShotReset）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuShotReset_Click(sender As Object, e As EventArgs) Handles mnuShotReset.Click
            StageResetShotsToOriginal(GetSelectedShots())
        End Sub

        ''' <summary>
        ''' ショット・Lightbox（mnuShotLightbox）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub mnuShotLightbox_Click(sender As Object, e As EventArgs) Handles mnuShotLightbox.Click
            OpenLightboxForFocusedShot()
        End Sub

        ''' <summary>
        ''' ショット・Reveal・エクスプローラー（mnuShotRevealExplorer）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub mnuShotRevealExplorer_Click(sender As Object, e As EventArgs) Handles mnuShotRevealExplorer.Click
            Dim s As ImportSortShot = GetPrimaryFocusedShot()
            If s Is Nothing OrElse String.IsNullOrWhiteSpace(s.PreviewImagePath) OrElse Not File.Exists(s.PreviewImagePath) Then Return
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", "/select,""" & s.PreviewImagePath & """") With {.UseShellExecute = True})
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Staging・元に戻す（Undo）履歴（btnStagingUndo）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnStagingUndo_Click(sender As Object, e As EventArgs) Handles btnStagingUndo.Click
            PerformStagingUndo()
        End Sub

        ''' <summary>
        ''' Real・ファイル・元に戻す（Undo）履歴（btnRealFileUndo）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRealFileUndo_Click(sender As Object, e As EventArgs) Handles btnRealFileUndo.Click
            ExecuteRealFileUndoAsync()
        End Sub

        ''' <summary>
        ''' Execute・Move（btnExecuteMove）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnExecuteMove_Click(sender As Object, e As EventArgs) Handles btnExecuteMove.Click
            ExecuteBatchMoveAsync()
        End Sub

        ''' <summary>
        ''' Reload（btnReload）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnReload_Click(sender As Object, e As EventArgs) Handles btnReload.Click
            If _workspace IsNot Nothing AndAlso _workspace.Shots.Any(Function(s) s.IsPendingChange) Then
                Dim ans As DialogResult = MessageBox.Show(
                    Me,
                    "未確定の移動・削除予定が破棄されます。フォルダを再読込してもよろしいですか？",
                    "再読込の確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If ans <> DialogResult.Yes Then Return
            End If
            ClearThumbCache()
            LoadWorkspaceAsync(preserveFolderRel:=True)
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        ''' <summary>
        ''' ImportSortDialog 画面を閉じる直前に未保存確認やバックグラウンド処理の停止を行う。
        ''' </summary>
        Private Sub ImportSortDialog_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
            If _isBusyExecuting Then
                e.Cancel = True
                Return
            End If
            If _workspace IsNot Nothing AndAlso _workspace.Shots.Any(Function(s) s.IsPendingChange) Then
                Dim pendingCnt As Integer = _workspace.Shots.Where(Function(s) s.IsPendingChange).Count()
                Dim ans As DialogResult = MessageBox.Show(
                    Me,
                    String.Format("まだ実ファイルへ反映されていない移動・削除予定が {0}ショット あります。{1}実行せずに画面を閉じますか？", pendingCnt, Environment.NewLine),
                    "未確定の仕分け・削除があります",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)
                If ans <> DialogResult.Yes Then
                    e.Cancel = True
                    Return
                End If
            End If
        End Sub

        ''' <summary>
        ''' ImportSortDialog 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub ImportSortDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            ClearDropHighlight()
            CancelThumbnailLoading()
            CancelPreviewLoading()
            If _previewDecodeTimer IsNot Nothing Then
                Try
                    RemoveHandler _previewDecodeTimer.Tick, AddressOf PreviewDecodeTimer_Tick
                    _previewDecodeTimer.Dispose()
                Catch
                End Try
                _previewDecodeTimer = Nothing
            End If
            If _progressElapsedTimer IsNot Nothing Then
                Try
                    RemoveHandler _progressElapsedTimer.Tick, AddressOf ProgressElapsedTimer_Tick
                    _progressElapsedTimer.Dispose()
                Catch
                End Try
                _progressElapsedTimer = Nothing
            End If
            ReplacePreviewBitmap(Nothing, False)
            DisposeImageList()
            ClearThumbCache()
        End Sub

    End Class

End Namespace
