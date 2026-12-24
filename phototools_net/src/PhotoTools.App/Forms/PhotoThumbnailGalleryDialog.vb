Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoThumbnailGalleryDialog.vb
'   現像後／取込元（JPEG未存在時はRAW内蔵プレビュー）をサムネイルグリッドで一覧表示し、拡大表示・削除・フォルダ切替を行うギャラリーダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Reflection
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 現像後／取込元（JPEG未存在時はRAW内蔵プレビュー）をサムネイルグリッドで一覧表示し、拡大表示・削除・フォルダ切替を行うギャラリーダイアログ。
    ''' </summary>
    Public Class PhotoThumbnailGalleryDialog

        ''' <summary>
        ''' ギャラリー・フォルダ・対象（GalleryFolderTarget）を表すクラス。
        ''' </summary>
        Public Class GalleryFolderTarget
            Public Property DisplayLabel As String = ""
            Public Property Pair As FolderPair
            Public Property FallbackFolder As String = ""
            Public Property TitleSuffix As String = ""
        End Class

        ''' <summary>
        ''' サムネイル・バッチ処理・項目（ThumbBatchItem）を表すクラス。
        ''' </summary>
        Private Class ThumbBatchItem
            Public Property Index As Integer
            Public Property Bitmap As Bitmap
            Public Property OrigWidth As Integer
            Public Property OrigHeight As Integer
            Public Property FileSizeBytes As Long
        End Class

        Private _pair As FolderPair
        Private _fallbackFolder As String
        Private _titleSuffix As String
        Private ReadOnly _folderTargets As New List(Of GalleryFolderTarget)()
        Private _currentFolderIndex As Integer = 0
        Private _pnlFolderNav As Panel
        Private _lblFolderNav As Label
        Private _cmbFolderTarget As ComboBox
        Private _btnPrevFolder As Button
        Private _btnNextFolder As Button
        Private _suppressFolderChange As Boolean = False
        Private _dualSources As DualSampleSourceCollection
        Private _activeSourceKey As String
        Private _selectedIndex As Integer
        Private _thumbWidth As Integer = 176
        Private _thumbHeight As Integer = 132
        Private _imageList As ImageList
        Private _loadGeneration As Integer = 0
        Private _loadCts As CancellationTokenSource
        Private _suppressSizeChange As Boolean = False
        Private _cfg As AppConfig = Nothing

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _pair = Nothing
            _fallbackFolder = ""
            _titleSuffix = ""
            _activeSourceKey = ""
            _selectedIndex = 0
            InitializeComponent()
            InitCommon()
        End Sub

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog のインスタンスを初期化する（引数: pair、fallbackFolder、initialSourceKey、initialIndex）。
        ''' </summary>
        Public Sub New(pair As FolderPair, Optional fallbackFolder As String = "", Optional initialSourceKey As String = "", Optional initialIndex As Integer = 0, Optional titleSuffix As String = "")
            _pair = pair
            _fallbackFolder = If(fallbackFolder, "")
            _titleSuffix = If(titleSuffix, "")
            _activeSourceKey = If(initialSourceKey, "")
            _selectedIndex = Math.Max(0, initialIndex)
            InitializeComponent()
            InitCommon()
        End Sub

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog のインスタンスを初期化する（引数: folders、initialFolderIndex、initialSourceKey）。
        ''' </summary>
        Public Sub New(folders As IEnumerable(Of GalleryFolderTarget), Optional initialFolderIndex As Integer = 0, Optional initialSourceKey As String = "Dev")
            If folders IsNot Nothing Then
                For Each f In folders
                    If f IsNot Nothing Then _folderTargets.Add(f)
                Next
            End If
            _activeSourceKey = If(initialSourceKey, "Dev")
            _selectedIndex = 0
            If _folderTargets.Count > 0 Then
                _currentFolderIndex = Math.Max(0, Math.Min(_folderTargets.Count - 1, initialFolderIndex))
                ApplyFolderTarget(_folderTargets(_currentFolderIndex))
            Else
                _pair = Nothing
                _fallbackFolder = ""
                _titleSuffix = ""
            End If
            InitializeComponent()
            InitCommon()
        End Sub

        ''' <summary>
        ''' フォルダ・対象について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyFolderTarget(target As GalleryFolderTarget)
            If target Is Nothing Then Return
            _pair = target.Pair
            _fallbackFolder = If(target.FallbackFolder, "")
            _titleSuffix = If(Not String.IsNullOrWhiteSpace(target.TitleSuffix), target.TitleSuffix, If(target.DisplayLabel, ""))
        End Sub

        ''' <summary>
        ''' 共通について初期化する（settings.ini を読込）。
        ''' </summary>
        Private Sub InitCommon()
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try

            Try
                Dim prop As PropertyInfo = GetType(Control).GetProperty("DoubleBuffered", BindingFlags.Instance Or BindingFlags.NonPublic)
                If prop IsNot Nothing Then prop.SetValue(lvThumbs, True, Nothing)
            Catch
            End Try

            If _folderTargets.Count > 1 Then
                BuildMultiFolderNavBar()
            End If

            pnlBody.BringToFront()
            lblEmptyState.BringToFront()

            If _cfg Is Nothing Then
                Try
                    _cfg = ConfigService.Load()
                Catch
                    _cfg = New AppConfig()
                End Try
            End If
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If _cfg IsNot Nothing AndAlso Not _cfg.EnableDevelopWorkflow Then
                _activeSourceKey = "Import"
            End If

            _suppressSizeChange = True
            cmbThumbSize.Items.Clear()
            cmbThumbSize.Items.Add("小 (128×96)")
            cmbThumbSize.Items.Add("中 (176×132)")
            cmbThumbSize.Items.Add("大 (240×180)")
            cmbThumbSize.SelectedIndex = 1
            _suppressSizeChange = False
        End Sub

        ''' <summary>
        ''' 複数・フォルダ・Nav・Barについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Sub BuildMultiFolderNavBar()
            _pnlFolderNav = New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 38,
                .BackColor = Color.FromArgb(30, 41, 59),
                .Padding = New Padding(10, 6, 10, 4)
            }

            _lblFolderNav = New Label() With {
                .AutoSize = True,
                .ForeColor = Color.FromArgb(226, 232, 240),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .Location = New Point(12, 10),
                .Text = "確認フォルダ:"
            }

            _cmbFolderTarget = New ComboBox() With {
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .Font = New Font("Yu Gothic UI", 9.0F),
                .Location = New Point(142, 7),
                .Size = New Size(420, 24),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            }

            _btnPrevFolder = New Button() With {
                .Text = "◀ 前フォルダ",
                .FlatStyle = FlatStyle.Flat,
                .BackColor = Color.FromArgb(51, 65, 85),
                .ForeColor = Color.White,
                .Font = New Font("Yu Gothic UI", 8.5F),
                .Size = New Size(96, 25),
                .Location = New Point(572, 6),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
                .Cursor = Cursors.Hand
            }
            _btnPrevFolder.FlatAppearance.BorderColor = Color.FromArgb(100, 116, 139)

            _btnNextFolder = New Button() With {
                .Text = "次フォルダ ▶",
                .FlatStyle = FlatStyle.Flat,
                .BackColor = Color.FromArgb(51, 65, 85),
                .ForeColor = Color.White,
                .Font = New Font("Yu Gothic UI", 8.5F),
                .Size = New Size(96, 25),
                .Location = New Point(674, 6),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Right,
                .Cursor = Cursors.Hand
            }
            _btnNextFolder.FlatAppearance.BorderColor = Color.FromArgb(100, 116, 139)

            _suppressFolderChange = True
            For i As Integer = 0 To _folderTargets.Count - 1
                Dim lbl As String = If(String.IsNullOrWhiteSpace(_folderTargets(i).DisplayLabel),
                                       Path.GetFileName(If(_folderTargets(i).FallbackFolder, "").TrimEnd("\"c, "/"c)),
                                       _folderTargets(i).DisplayLabel)
                _cmbFolderTarget.Items.Add(String.Format("[{0}/{1}] {2}", i + 1, _folderTargets.Count, lbl))
            Next
            If _currentFolderIndex >= 0 AndAlso _currentFolderIndex < _cmbFolderTarget.Items.Count Then
                _cmbFolderTarget.SelectedIndex = _currentFolderIndex
            End If
            _suppressFolderChange = False

            AddHandler _cmbFolderTarget.SelectedIndexChanged, AddressOf OnFolderTargetSelectedChanged
            AddHandler _btnPrevFolder.Click, Sub(s, ev) SwitchToFolderIndex(_currentFolderIndex - 1)
            AddHandler _btnNextFolder.Click, Sub(s, ev) SwitchToFolderIndex(_currentFolderIndex + 1)

            _pnlFolderNav.Controls.Add(_lblFolderNav)
            _pnlFolderNav.Controls.Add(_cmbFolderTarget)
            _pnlFolderNav.Controls.Add(_btnPrevFolder)
            _pnlFolderNav.Controls.Add(_btnNextFolder)
            Me.Controls.Add(_pnlFolderNav)
            _pnlFolderNav.BringToFront()
            UpdateFolderNavState()
        End Sub

        ''' <summary>
        ''' フォルダ・Nav・状態について状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateFolderNavState()
            If _folderTargets.Count <= 1 OrElse _lblFolderNav Is Nothing Then Return
            _lblFolderNav.Text = String.Format("確認フォルダ ({0}/{1}):", _currentFolderIndex + 1, _folderTargets.Count)
            If _btnPrevFolder IsNot Nothing Then _btnPrevFolder.Enabled = (_currentFolderIndex > 0)
            If _btnNextFolder IsNot Nothing Then _btnNextFolder.Enabled = (_currentFolderIndex < _folderTargets.Count - 1)
        End Sub

        ''' <summary>
        ''' フォルダ・対象・選択中項目・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnFolderTargetSelectedChanged(sender As Object, e As EventArgs)
            If _suppressFolderChange OrElse _cmbFolderTarget Is Nothing Then Return
            SwitchToFolderIndex(_cmbFolderTarget.SelectedIndex)
        End Sub

        ''' <summary>
        ''' フォルダ・インデックスについて対象や表示モードを切り替える。
        ''' </summary>
        Private Sub SwitchToFolderIndex(newIndex As Integer)
            If _folderTargets.Count <= 1 Then Return
            If newIndex < 0 OrElse newIndex >= _folderTargets.Count OrElse newIndex = _currentFolderIndex Then Return
            _currentFolderIndex = newIndex
            ApplyFolderTarget(_folderTargets(_currentFolderIndex))
            _selectedIndex = 0
            If _cmbFolderTarget IsNot Nothing AndAlso _cmbFolderTarget.SelectedIndex <> _currentFolderIndex Then
                _suppressFolderChange = True
                _cmbFolderTarget.SelectedIndex = _currentFolderIndex
                _suppressFolderChange = False
            End If
            UpdateFolderNavState()
            ReloadSourcesAsync(preserveSource:=True)
        End Sub

        ''' <summary>
        ''' 選択中項目・取得元・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetSelectedSourceKey() As String
            Return If(_activeSourceKey, "")
        End Function

        ''' <summary>
        ''' 選択中項目・インデックスについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetSelectedIndex() As Integer
            Return _selectedIndex
        End Function

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub PhotoThumbnailGalleryDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            UiToolTipService.Attach(Me)
            ReloadSourcesAsync(preserveSource:=Not String.IsNullOrWhiteSpace(_activeSourceKey))
        End Sub

        ''' <summary>
        ''' 待機中・Loadについて実行中の処理にキャンセルを要求する。
        ''' </summary>
        Private Sub CancelPendingLoad()
            _loadGeneration += 1
            If _loadCts IsNot Nothing Then
                Try
                    _loadCts.Cancel()
                Catch
                End Try
                Try
                    _loadCts.Dispose()
                Catch
                End Try
                _loadCts = Nothing
            End If
        End Sub

        ''' <summary>
        ''' 現在選択中・画像・一覧について使用中のアンマネージリソースやタイマー等を解放する。
        ''' </summary>
        Private Sub DisposeCurrentImageList()
            lvThumbs.LargeImageList = Nothing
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
        ''' Sourcesについて非同期で最新の状態を再読み込みして更新する（エラー時はログ記録）。
        ''' </summary>
        Private Async Sub ReloadSourcesAsync(preserveSource As Boolean)
            CancelPendingLoad()
            Dim gen As Integer = _loadGeneration
            lblProgress.Text = "フォルダをスキャン中..."
            lblEmptyState.Text = "画像を検索しています..."
            lblEmptyState.Visible = True
            lvThumbs.Items.Clear()
            DisposeCurrentImageList()

            Dim scanned As DualSampleSourceCollection = Nothing
            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                scanned = Await Task.Run(Function() SampleImageService.ResolveBothSources(_pair, _fallbackFolder))
            Catch ex As Exception
                AppLogger.WriteError("PhotoThumbnailGalleryDialog", ex, "ResolveBothSources failed")
                scanned = New DualSampleSourceCollection()
            End Try

            If IsDisposed OrElse Disposing OrElse gen <> _loadGeneration Then Return

            _dualSources = scanned

            Dim devWorkflowOn As Boolean = (_cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow)
            If Not devWorkflowOn Then
                _activeSourceKey = "Import"
            ElseIf Not preserveSource OrElse String.IsNullOrWhiteSpace(_activeSourceKey) Then
                _activeSourceKey = _dualSources.DefaultSourceKey
            Else
                Dim chosen As SampleImageCollection = _dualSources.GetCollectionByKey(_activeSourceKey)
                If chosen Is Nothing OrElse (chosen.ImagePaths.Count = 0 AndAlso String.IsNullOrWhiteSpace(chosen.SourceDirectory)) Then
                    _activeSourceKey = _dualSources.DefaultSourceKey
                End If
            End If

            UpdateSourceButtons()
            RenderActiveSourceAsync()
        End Sub

        ''' <summary>
        ''' 取得元・Buttonsについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateSourceButtons()
            If _dualSources Is Nothing Then Return
            Dim devWorkflowOn As Boolean = (_cfg Is Nothing OrElse _cfg.EnableDevelopWorkflow)
            Dim devCount As Integer = _dualSources.DevCollection.ImagePaths.Count
            Dim impCount As Integer = _dualSources.ImportCollection.ImagePaths.Count

            btnSourceDev.Text = If(Not devWorkflowOn,
                                   "現像後 (OFF)",
                                   If(_dualSources.DevCollection.IsRawFallback,
                                      String.Format("現像後 (RAW {0}枚)", devCount),
                                      String.Format("現像後 ({0}枚)", devCount)))
            btnSourceImport.Text = If(_dualSources.ImportCollection.IsRawFallback,
                                      String.Format("取込元 (RAW {0}枚)", impCount),
                                      String.Format("取込元 ({0}枚)", impCount))

            Dim isDev As Boolean = devWorkflowOn AndAlso String.Equals(_activeSourceKey, "Dev", StringComparison.OrdinalIgnoreCase)
            Dim isImp As Boolean = String.Equals(_activeSourceKey, "Import", StringComparison.OrdinalIgnoreCase)

            Dim hideUnavailable As Boolean = (_cfg IsNot Nothing AndAlso _cfg.IsDistributionMode)
            Dim showDevBtn As Boolean = (Not hideUnavailable) OrElse devWorkflowOn
            btnSourceDev.Visible = showDevBtn
            btnSourceImport.Left = If(showDevBtn, btnSourceDev.Right + 6, btnSourceDev.Left)

            btnSourceDev.Enabled = devWorkflowOn AndAlso (_dualSources.DevExists OrElse devCount > 0 OrElse isDev)
            btnSourceImport.Enabled = _dualSources.ImportExists OrElse impCount > 0 OrElse isImp

            If isDev Then
                btnSourceDev.BackColor = Color.FromArgb(15, 118, 110)
                btnSourceDev.FlatAppearance.BorderColor = Color.FromArgb(45, 212, 191)
            Else
                btnSourceDev.BackColor = Color.FromArgb(51, 65, 85)
                btnSourceDev.FlatAppearance.BorderColor = Color.FromArgb(100, 116, 139)
            End If

            If isImp Then
                btnSourceImport.BackColor = Color.FromArgb(37, 99, 235)
                btnSourceImport.FlatAppearance.BorderColor = Color.FromArgb(96, 165, 250)
            Else
                btnSourceImport.BackColor = Color.FromArgb(51, 65, 85)
                btnSourceImport.FlatAppearance.BorderColor = Color.FromArgb(100, 116, 139)
            End If
        End Sub

        ''' <summary>
        ''' アクティブ・Collectionについて対象の値または情報を取得する。
        ''' </summary>
        Private Function GetActiveCollection() As SampleImageCollection
            If _dualSources Is Nothing Then Return New SampleImageCollection()
            Return _dualSources.GetCollectionByKey(_activeSourceKey)
        End Function

        ''' <summary>
        ''' アクティブ・取得元について非同期で画面要素やプレビューを描画する。
        ''' </summary>
        Private Async Sub RenderActiveSourceAsync()
            CancelPendingLoad()
            Dim gen As Integer = _loadGeneration
            _loadCts = New CancellationTokenSource()
            Dim token As CancellationToken = _loadCts.Token

            Dim col As SampleImageCollection = GetActiveCollection()
            Dim paths As List(Of String) = If(col IsNot Nothing AndAlso col.ImagePaths IsNot Nothing, col.ImagePaths, New List(Of String)())
            Dim srcLabel As String = If(col IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(col.SourceLabel), col.SourceLabel, "対象フォルダ")
            Dim isRawMode As Boolean = (col IsNot Nothing AndAlso col.IsRawFallback)
            Dim displaySrcLabel As String = If(isRawMode, srcLabel & " (RAW)", srcLabel)
            Dim srcDir As String = If(col IsNot Nothing, If(col.SourceDirectory, ""), "")

            Dim titleHead As String = If(String.IsNullOrWhiteSpace(_titleSuffix), "写真サムネイル一覧", "写真サムネイル一覧 - " & _titleSuffix)
            Dim rawTitle As String = String.Format("{0} [{1}: {2}枚]", titleHead, displaySrcLabel, paths.Count)
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle(rawTitle), rawTitle)
            lblFolderPath.Text = srcDir
            btnOpenFolder.Enabled = (Not String.IsNullOrWhiteSpace(srcDir) AndAlso Directory.Exists(srcDir))

            lvThumbs.BeginUpdate()
            lvThumbs.Items.Clear()
            DisposeCurrentImageList()

            If paths.Count = 0 Then
                lvThumbs.EndUpdate()
                _selectedIndex = 0

                Dim hintOther As String = ""
                If String.Equals(_activeSourceKey, "Dev", StringComparison.OrdinalIgnoreCase) AndAlso _dualSources IsNot Nothing AndAlso _dualSources.ImportCollection.ImagePaths.Count > 0 Then
                    hintOther = vbCrLf & String.Format("※「取込元」フォルダに {0} 枚の画像があります。上のボタンで切替できます。", _dualSources.ImportCollection.ImagePaths.Count)
                ElseIf String.Equals(_activeSourceKey, "Import", StringComparison.OrdinalIgnoreCase) AndAlso _dualSources IsNot Nothing AndAlso _dualSources.DevCollection.ImagePaths.Count > 0 Then
                    hintOther = vbCrLf & String.Format("※「現像後」フォルダに {0} 枚の画像があります。上のボタンで切替できます。", _dualSources.DevCollection.ImagePaths.Count)
                End If

                lblEmptyState.Text = String.Format("「{0}」に表示可能な画像がありません。{1}", srcLabel, hintOther)
                lblEmptyState.Visible = True
                lblProgress.Text = String.Format("{0}: 0 枚", srcLabel)
                Return
            End If

            lblEmptyState.Visible = False

            Dim imgList As New ImageList()
            imgList.ColorDepth = ColorDepth.Depth32Bit
            imgList.ImageSize = New Size(_thumbWidth, _thumbHeight)
            Dim ensureHandle As IntPtr = imgList.Handle
            Dim ph As Bitmap = SampleImageService.CreatePlaceholderThumbnail(_thumbWidth, _thumbHeight, "読込中...")
            Try
                imgList.Images.Add(ph)
            Finally
                If imgList.HandleCreated Then
                    ph.Dispose()
                End If
            End Try
            Dim phFail As Bitmap = SampleImageService.CreatePlaceholderThumbnail(_thumbWidth, _thumbHeight, If(isRawMode, "RAW" & vbCrLf & "表示不可", "読込不可"))
            Try
                imgList.Images.Add(phFail)
            Finally
                If imgList.HandleCreated Then
                    phFail.Dispose()
                End If
            End Try
            _imageList = imgList
            lvThumbs.LargeImageList = imgList

            For i As Integer = 0 To paths.Count - 1
                Dim fn As String = Path.GetFileName(paths(i))
                Dim item As New ListViewItem(fn, 0)
                item.Tag = paths(i)
                item.ToolTipText = fn
                lvThumbs.Items.Add(item)
            Next
            lvThumbs.EndUpdate()

            If _selectedIndex >= paths.Count Then _selectedIndex = 0
            If _selectedIndex >= 0 AndAlso _selectedIndex < lvThumbs.Items.Count Then
                lvThumbs.Items(_selectedIndex).Selected = True
                lvThumbs.Items(_selectedIndex).Focused = True
                lvThumbs.EnsureVisible(_selectedIndex)
            End If

            Dim total As Integer = paths.Count
            Dim loadedCount As Integer = 0
            Dim w As Integer = _thumbWidth
            Dim h As Integer = _thumbHeight
            lblProgress.Text = String.Format("サムネイル読込中... 0 / {0} 枚", total)

            Const BatchSize As Integer = 16
            Dim cursor As Integer = 0
            Dim maxWorkers As Integer = Math.Min(6, Math.Max(2, Environment.ProcessorCount))

            While cursor < total
                If token.IsCancellationRequested OrElse IsDisposed OrElse Disposing OrElse gen <> _loadGeneration Then Return

                Dim startIdx As Integer = cursor
                Dim endIdx As Integer = Math.Min(total - 1, cursor + BatchSize - 1)
                cursor = endIdx + 1

                Dim batchPaths As New List(Of KeyValuePair(Of Integer, String))(endIdx - startIdx + 1)
                For idx As Integer = startIdx To endIdx
                    batchPaths.Add(New KeyValuePair(Of Integer, String)(idx, paths(idx)))
                Next

                Dim batchResults As ThumbBatchItem() = Nothing
                Try
                    ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                    batchResults = Await Task.Run(Function() As ThumbBatchItem()
                                                      Dim arr(batchPaths.Count - 1) As ThumbBatchItem
                                                      Dim pOpts As New ParallelOptions() With {
                                                          .MaxDegreeOfParallelism = maxWorkers,
                                                          .CancellationToken = token
                                                      }
                                                      Try
                                                          Parallel.For(0, batchPaths.Count, pOpts,
                                                              Sub(localIdx As Integer)
                                                                  If token.IsCancellationRequested Then Return
                                                                  Dim kv As KeyValuePair(Of Integer, String) = batchPaths(localIdx)
                                                                  Dim entry As New ThumbBatchItem() With {.Index = kv.Key}
                                                                  Try
                                                                      Dim ow As Integer = 0
                                                                      Dim oh As Integer = 0
                                                                      Dim fsize As Long = 0
                                                                      entry.Bitmap = SampleImageService.CreateLetterboxedThumbnail(kv.Value, w, h, ow, oh, fsize)
                                                                      entry.OrigWidth = ow
                                                                      entry.OrigHeight = oh
                                                                      entry.FileSizeBytes = fsize
                                                                  Catch
                                                                      entry.Bitmap = Nothing
                                                                  End Try
                                                                  arr(localIdx) = entry
                                                              End Sub)
                                                      Catch
                                                          For Each partialItem In arr
                                                              If partialItem IsNot Nothing AndAlso partialItem.Bitmap IsNot Nothing Then
                                                                  Try
                                                                      partialItem.Bitmap.Dispose()
                                                                  Catch
                                                                  End Try
                                                              End If
                                                          Next
                                                          Throw
                                                      End Try
                                                      Return arr
                                                  End Function, token)
                Catch ex As OperationCanceledException
                    Return
                Catch
                    Return
                End Try

                If token.IsCancellationRequested OrElse IsDisposed OrElse Disposing OrElse gen <> _loadGeneration OrElse _imageList Is Nothing Then
                    If batchResults IsNot Nothing Then
                        For Each item In batchResults
                            If item IsNot Nothing AndAlso item.Bitmap IsNot Nothing Then item.Bitmap.Dispose()
                        Next
                    End If
                    Return
                End If

                If batchResults IsNot Nothing Then
                    lvThumbs.BeginUpdate()
                    Try
                        Dim ensureHandle2 As IntPtr = _imageList.Handle
                        For Each res In batchResults
                            If res Is Nothing Then Continue For
                            loadedCount += 1
                            If res.Bitmap IsNot Nothing Then
                                Try
                                    Dim imgIdx As Integer = _imageList.Images.Count
                                    _imageList.Images.Add(res.Bitmap)
                                    If res.Index >= 0 AndAlso res.Index < lvThumbs.Items.Count Then
                                        Dim lvi As ListViewItem = lvThumbs.Items(res.Index)
                                        lvi.ImageIndex = imgIdx
                                        Dim isRawFile As Boolean = SampleImageService.IsRawFile(paths(res.Index))
                                        If res.OrigWidth > 0 AndAlso res.OrigHeight > 0 Then
                                            lvi.ToolTipText = String.Format(If(isRawFile, "{0}{1}RAWプレビュー {2}×{3}  |  {4}", "{0}{1}{2}×{3}  |  {4}"),
                                                Path.GetFileName(paths(res.Index)),
                                                vbCrLf,
                                                res.OrigWidth,
                                                res.OrigHeight,
                                                SampleImageService.FormatFileSize(res.FileSizeBytes))
                                        Else
                                            lvi.ToolTipText = String.Format(If(isRawFile, "{0}{1}RAW  |  {2}", "{0}{1}{2}"),
                                                Path.GetFileName(paths(res.Index)),
                                                vbCrLf,
                                                SampleImageService.FormatFileSize(res.FileSizeBytes))
                                        End If
                                    End If
                                Finally
                                    If _imageList.HandleCreated Then
                                        res.Bitmap.Dispose()
                                    End If
                                End Try
                            ElseIf res.Index >= 0 AndAlso res.Index < lvThumbs.Items.Count Then
                                Dim lvi As ListViewItem = lvThumbs.Items(res.Index)
                                lvi.ImageIndex = 1
                                lvi.ToolTipText = String.Format("{0}{1}{2}",
                                    Path.GetFileName(paths(res.Index)),
                                    vbCrLf,
                                    SampleImageService.FormatFileSize(res.FileSizeBytes))
                            End If
                        Next
                    Finally
                        lvThumbs.EndUpdate()
                    End Try
                End If

                lblProgress.Text = String.Format("サムネイル読込中... {0} / {1} 枚", loadedCount, total)
            End While

            If Not token.IsCancellationRequested AndAlso Not IsDisposed AndAlso Not Disposing AndAlso gen = _loadGeneration Then
                lblProgress.Text = If(isRawMode,
                    String.Format("{0}: {1} 枚 （JPEGが無いためRAWを表示 / クリックで拡大）", displaySrcLabel, total),
                    String.Format("{0}: {1} 枚 （クリックで拡大 / ←→キーで前後送り）", srcLabel, total))
            End If
        End Sub

        ''' <summary>
        ''' Lightboxについて対象フォルダ・画面・外部ツールを開く（SampleImageViewerDialog を開く）。
        ''' </summary>
        Private Sub OpenLightboxAt(index As Integer)
            Dim col As SampleImageCollection = GetActiveCollection()
            If col Is Nothing OrElse col.ImagePaths.Count = 0 Then Return
            If index < 0 OrElse index >= col.ImagePaths.Count Then Return

            _selectedIndex = index
            Dim viewerBadge As String = If(col.IsRawFallback, col.SourceLabel & " (RAW)", col.SourceLabel)
            Using dlg As New SampleImageViewerDialog(col.ImagePaths, index, viewerBadge)
                dlg.ShowDialog(Me)
                Dim syncedIdx As Integer = dlg.GetSelectedIndex()
                If syncedIdx >= 0 AndAlso syncedIdx < lvThumbs.Items.Count Then
                    _selectedIndex = syncedIdx
                    lvThumbs.SelectedItems.Clear()
                    lvThumbs.Items(syncedIdx).Selected = True
                    lvThumbs.Items(syncedIdx).Focused = True
                    lvThumbs.EnsureVisible(syncedIdx)
                End If
            End Using
        End Sub

        ''' <summary>
        ''' 取得元・現像後（btnSourceDev）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSourceDev_Click(sender As Object, e As EventArgs) Handles btnSourceDev.Click
            If String.Equals(_activeSourceKey, "Dev", StringComparison.OrdinalIgnoreCase) Then Return
            _activeSourceKey = "Dev"
            _selectedIndex = 0
            UpdateSourceButtons()
            RenderActiveSourceAsync()
        End Sub

        ''' <summary>
        ''' 取得元・取込元（btnSourceImport）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSourceImport_Click(sender As Object, e As EventArgs) Handles btnSourceImport.Click
            If String.Equals(_activeSourceKey, "Import", StringComparison.OrdinalIgnoreCase) Then Return
            _activeSourceKey = "Import"
            _selectedIndex = 0
            UpdateSourceButtons()
            RenderActiveSourceAsync()
        End Sub

        ''' <summary>
        ''' サムネイル・サイズ（cmbThumbSize）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbThumbSize_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbThumbSize.SelectedIndexChanged
            If _suppressSizeChange Then Return
            Select Case cmbThumbSize.SelectedIndex
                Case 0
                    _thumbWidth = 128
                    _thumbHeight = 96
                Case 2
                    _thumbWidth = 240
                    _thumbHeight = 180
                Case Else
                    _thumbWidth = 176
                    _thumbHeight = 132
            End Select
            If _dualSources IsNot Nothing Then
                RenderActiveSourceAsync()
            End If
        End Sub

        ''' <summary>
        ''' Refresh（btnRefresh）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
            ReloadSourcesAsync(preserveSource:=True)
        End Sub

        ''' <summary>
        ''' Open・フォルダ（btnOpenFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenFolder_Click(sender As Object, e As EventArgs) Handles btnOpenFolder.Click
            Dim col As SampleImageCollection = GetActiveCollection()
            If col Is Nothing OrElse String.IsNullOrWhiteSpace(col.SourceDirectory) OrElse Not Directory.Exists(col.SourceDirectory) Then Return
            Try
                Process.Start(New ProcessStartInfo(col.SourceDirectory) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "フォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

        ''' <summary>
        ''' lv・サムネイル一覧・Mouse・Clickに関する処理を実行する。
        ''' </summary>
        Private Sub lvThumbs_MouseClick(sender As Object, e As MouseEventArgs) Handles lvThumbs.MouseClick
            If e.Button <> MouseButtons.Left Then Return
            Dim hit As ListViewHitTestInfo = lvThumbs.HitTest(e.Location)
            If hit IsNot Nothing AndAlso hit.Item IsNot Nothing Then
                OpenLightboxAt(hit.Item.Index)
            End If
        End Sub

        ''' <summary>
        ''' サムネイル一覧（lvThumbs）のキー押下時イベントを処理する。
        ''' </summary>
        Private Sub lvThumbs_KeyDown(sender As Object, e As KeyEventArgs) Handles lvThumbs.KeyDown
            If e.KeyCode = Keys.Enter AndAlso lvThumbs.SelectedIndices.Count > 0 Then
                OpenLightboxAt(lvThumbs.SelectedIndices(0))
                e.Handled = True
                e.SuppressKeyPress = True
            End If
        End Sub

        ''' <summary>
        ''' サムネイル一覧（lvThumbs）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub lvThumbs_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvThumbs.SelectedIndexChanged
            If lvThumbs.SelectedIndices.Count > 0 Then
                _selectedIndex = lvThumbs.SelectedIndices(0)
            End If
        End Sub

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog 画面でのキーボードショートカット操作を処理する。
        ''' </summary>
        Private Sub PhotoThumbnailGalleryDialog_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
            If e.KeyCode = Keys.Escape Then
                Close()
                e.Handled = True
            End If
        End Sub

        ''' <summary>
        ''' PhotoThumbnailGalleryDialog 画面を閉じた後にイベント購読解除とリソース解放を行う。
        ''' </summary>
        Private Sub PhotoThumbnailGalleryDialog_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
            CancelPendingLoad()
            DisposeCurrentImageList()
        End Sub

    End Class

End Namespace
