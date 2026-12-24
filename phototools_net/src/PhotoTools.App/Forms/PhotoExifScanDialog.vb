Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoExifScanDialog.vb
'   ExifTool を用いて管理フォルダ・指定撮影日・任意フォルダの写真メタデータ（EXIF / Canon MakerNotes）を一括スキャンし、
'   SQLite データベースへ登録するための進捗・ログ表示付きダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 写真メタデータ（EXIF / Canon固有タグ）の手動一括スキャン＆SQLite登録ダイアログ。
    ''' </summary>
    Public Class PhotoExifScanDialog
        Inherits Form

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _initialShootDate As String

        Private _rdoManagedAll As RadioButton
        Private _rdoManagedPlusArchive As RadioButton
        Private _rdoSpecificDate As RadioButton
        Private _txtSpecificDate As TextBox
        Private _rdoCustomFolder As RadioButton
        Private _txtCustomFolder As TextBox
        Private _btnBrowseCustom As Button

        Private _chkIncludeImages As CheckBox
        Private _chkIncludeRaw As CheckBox
        Private _chkForceRescan As CheckBox

        Private _lblProgress As Label
        Private _prgScan As ProgressBar
        Private _txtLog As TextBox

        Private _btnStart As Button
        Private _btnCancel As Button
        Private _btnClose As Button

        Private _cts As CancellationTokenSource = Nothing
        Private _isRunning As Boolean = False
        Private _lastResult As ExifScanResult = Nothing

        ''' <summary>
        ''' 直近のスキャン実行結果を取得する。
        ''' </summary>
        Public ReadOnly Property LastResult As ExifScanResult
            Get
                Return _lastResult
            End Get
        End Property

        ''' <summary>
        ''' PhotoExifScanDialog のインスタンスを初期化する。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional initialShootDate As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _initialShootDate = If(initialShootDate, "").Trim()
            InitializeUi()
        End Sub

        Private Sub InitializeUi()
            Me.Name = "PhotoExifScanDialog"
            Me.Text = "写真 EXIF 一括スキャン＆DB登録（ExifTool）"
            Me.StartPosition = FormStartPosition.CenterParent
            Me.Size = New Size(780, 580)
            Me.MinimumSize = New Size(720, 520)
            Me.Font = New Font("Yu Gothic UI", 9.0F)
            Me.BackColor = Color.FromArgb(248, 250, 252)

            Dim contentWidth As Integer = Math.Max(680, Me.ClientSize.Width - 28)

            ' ヘッダー（右寄せボタンは DockStyle.Right の FlowLayoutPanel で確実に画面内へ収める）
            Dim pnlHeader As New Panel() With {
                .Dock = DockStyle.Top,
                .Size = New Size(Me.ClientSize.Width, 46),
                .BackColor = Color.FromArgb(30, 41, 59)
            }
            Dim lblTitle As New Label() With {
                .Text = "写真 EXIF 一括スキャン＆SQLite 登録（ExifTool）",
                .Font = New Font("Yu Gothic UI", 11.0F, FontStyle.Bold),
                .ForeColor = Color.White,
                .Dock = DockStyle.Fill,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Padding = New Padding(14, 0, 0, 0)
            }
            Dim pnlHeaderRight As New FlowLayoutPanel() With {
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .BackColor = Color.Transparent,
                .Padding = New Padding(4, 9, 12, 0),
                .Margin = New Padding(0)
            }
            Dim btnHelp As Button = HelpCenterForm.CreateContextHelpButton(Me, HelpContentService.TopicPhotoStats, "? ヘルプ", 84, 28, darkTheme:=True)
            btnHelp.Name = "btnPhotoExifScanHelp"
            btnHelp.Anchor = AnchorStyles.None
            btnHelp.Margin = New Padding(0)
            pnlHeaderRight.Controls.Add(btnHelp)
            pnlHeader.Controls.Add(lblTitle)
            pnlHeader.Controls.Add(pnlHeaderRight)

            ' スキャン対象設定グループ
            Dim grpTarget As New GroupBox() With {
                .Text = "スキャン対象範囲",
                .Location = New Point(14, 56),
                .Size = New Size(contentWidth, 152),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .BackColor = Color.White
            }

            _rdoManagedAll = New RadioButton() With {
                .Name = "rdoScanManagedAll",
                .Text = "全管理フォルダ一括（現像後 / 取込元 / RAW の全撮影日）",
                .Location = New Point(14, 24),
                .AutoSize = True,
                .Checked = String.IsNullOrWhiteSpace(_initialShootDate)
            }
            AddHandler _rdoManagedAll.CheckedChanged, AddressOf OnTargetModeChanged

            _rdoManagedPlusArchive = New RadioButton() With {
                .Name = "rdoScanManagedPlusArchive",
                .Text = "全管理フォルダ ＋ 長期アーカイブも含めて一括スキャン",
                .Location = New Point(14, 50),
                .AutoSize = True
            }
            AddHandler _rdoManagedPlusArchive.CheckedChanged, AddressOf OnTargetModeChanged

            _rdoSpecificDate = New RadioButton() With {
                .Name = "rdoScanSpecificDate",
                .Text = "指定撮影日フォルダのみ（例: 2026_05_01）",
                .Location = New Point(14, 78),
                .AutoSize = True,
                .Checked = Not String.IsNullOrWhiteSpace(_initialShootDate)
            }
            AddHandler _rdoSpecificDate.CheckedChanged, AddressOf OnTargetModeChanged

            _txtSpecificDate = New TextBox() With {
                .Name = "txtScanSpecificDate",
                .Location = New Point(316, 76),
                .Size = New Size(168, 23),
                .Text = _initialShootDate,
                .PlaceholderText = "YYYY_MM_DD"
            }

            _rdoCustomFolder = New RadioButton() With {
                .Name = "rdoScanCustomFolder",
                .Text = "任意のフォルダを指定",
                .Location = New Point(14, 110),
                .AutoSize = True
            }
            AddHandler _rdoCustomFolder.CheckedChanged, AddressOf OnTargetModeChanged

            _txtCustomFolder = New TextBox() With {
                .Name = "txtScanCustomFolder",
                .Location = New Point(190, 108),
                .Size = New Size(Math.Max(200, contentWidth - 292), 23),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right
            }
            _btnBrowseCustom = New Button() With {
                .Name = "btnBrowseScanCustomFolder",
                .Text = "参照...",
                .Location = New Point(contentWidth - 94, 106),
                .Size = New Size(78, 26),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Right
            }
            AddHandler _btnBrowseCustom.Click, AddressOf OnBrowseCustomClick

            grpTarget.Controls.AddRange(New Control() {
                _rdoManagedAll, _rdoManagedPlusArchive,
                _rdoSpecificDate, _txtSpecificDate,
                _rdoCustomFolder, _txtCustomFolder, _btnBrowseCustom
            })

            ' 読み取りオプション
            Dim grpOpt As New GroupBox() With {
                .Text = "読み取りオプション",
                .Location = New Point(14, 214),
                .Size = New Size(contentWidth, 72),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .BackColor = Color.White
            }

            _chkIncludeImages = New CheckBox() With {
                .Name = "chkScanIncludeImages",
                .Text = "画像ファイル（JPG / PNG / WebP 等）",
                .Location = New Point(14, 22),
                .AutoSize = True,
                .Checked = True
            }
            _chkIncludeRaw = New CheckBox() With {
                .Name = "chkScanIncludeRaw",
                .Text = "RAW ファイル（CR3 / CR2 等 / Canon固有タグ完全取得）",
                .Location = New Point(268, 22),
                .AutoSize = True,
                .Checked = _cfg.PhotoStatsIncludeRaw
            }
            _chkForceRescan = New CheckBox() With {
                .Name = "chkScanForceRescan",
                .Text = "更新のない登録済みファイルも強制再スキャンする（通常はOFFで差分スキップ）",
                .Location = New Point(14, 46),
                .AutoSize = True,
                .Checked = False
            }
            grpOpt.Controls.AddRange(New Control() {_chkIncludeImages, _chkIncludeRaw, _chkForceRescan})

            ' 進捗バー
            _lblProgress = New Label() With {
                .Location = New Point(14, 294),
                .Size = New Size(contentWidth, 22),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .Text = "待機中: スキャン対象を選んで「スキャン開始」を押してください。",
                .ForeColor = Color.FromArgb(30, 41, 59),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            }
            _prgScan = New ProgressBar() With {
                .Location = New Point(14, 318),
                .Size = New Size(contentWidth, 20),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .Minimum = 0,
                .Maximum = 100,
                .Value = 0
            }

            ' 実行ログ
            _txtLog = New TextBox() With {
                .Name = "txtScanLog",
                .Location = New Point(14, 346),
                .Size = New Size(contentWidth, Math.Max(120, Me.ClientSize.Height - 404)),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right,
                .Multiline = True,
                .ReadOnly = True,
                .ScrollBars = ScrollBars.Vertical,
                .BackColor = Color.FromArgb(15, 23, 42),
                .ForeColor = Color.FromArgb(226, 232, 240),
                .Font = New Font("Consolas", 8.75F)
            }

            ' 下部ボタン
            Dim pnlBottom As New Panel() With {
                .Dock = DockStyle.Bottom,
                .Size = New Size(Me.ClientSize.Width, 48),
                .BackColor = Color.FromArgb(241, 245, 249)
            }
            Dim pnlBottomLeft As New FlowLayoutPanel() With {
                .Dock = DockStyle.Left,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .BackColor = Color.Transparent,
                .Padding = New Padding(14, 9, 0, 0),
                .Margin = New Padding(0)
            }
            Dim pnlBottomRight As New FlowLayoutPanel() With {
                .Dock = DockStyle.Right,
                .AutoSize = True,
                .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                .WrapContents = False,
                .FlowDirection = FlowDirection.LeftToRight,
                .BackColor = Color.Transparent,
                .Padding = New Padding(0, 9, 14, 0),
                .Margin = New Padding(0)
            }

            _btnStart = New Button() With {
                .Name = "btnStartPhotoExifScan",
                .Text = "スキャン開始",
                .Size = New Size(148, 30),
                .Margin = New Padding(0, 0, 8, 0),
                .BackColor = Color.FromArgb(30, 64, 175),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            }
            AddHandler _btnStart.Click, AddressOf OnStartClick

            _btnCancel = New Button() With {
                .Name = "btnCancelPhotoExifScan",
                .Text = "中断",
                .Size = New Size(96, 30),
                .Margin = New Padding(0),
                .BackColor = Color.FromArgb(220, 38, 38),
                .ForeColor = Color.White,
                .FlatStyle = FlatStyle.Flat,
                .Enabled = False
            }
            AddHandler _btnCancel.Click, AddressOf OnCancelClick

            _btnClose = New Button() With {
                .Name = "btnClosePhotoExifScan",
                .Text = "閉じる",
                .Size = New Size(96, 30),
                .Margin = New Padding(0),
                .BackColor = Color.White,
                .FlatStyle = FlatStyle.Flat
            }
            AddHandler _btnClose.Click, Sub(s, ev) Me.Close()

            pnlBottomLeft.Controls.Add(_btnStart)
            pnlBottomLeft.Controls.Add(_btnCancel)
            pnlBottomRight.Controls.Add(_btnClose)
            pnlBottom.Controls.Add(pnlBottomLeft)
            pnlBottom.Controls.Add(pnlBottomRight)

            Me.Controls.Add(_txtLog)
            Me.Controls.Add(_prgScan)
            Me.Controls.Add(_lblProgress)
            Me.Controls.Add(grpOpt)
            Me.Controls.Add(grpTarget)
            Me.Controls.Add(pnlBottom)
            Me.Controls.Add(pnlHeader)

            AddHandler Me.Load, AddressOf OnDialogLoad
            AddHandler Me.FormClosing, AddressOf OnDialogFormClosing
            UpdateTargetControlStates()
        End Sub

        Private Sub OnDialogLoad(sender As Object, e As EventArgs)
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicPhotoStats)
            UiToolTipService.Attach(Me)
            Dim resolvedExe As String = PhotoExifToolService.ResolveExifToolExePath(_cfg.ExifToolExePath)
            If String.IsNullOrWhiteSpace(resolvedExe) Then
                AppendLog("[WARN] exiftool.exe が未検出です。設定画面「撮影データ分析」タブで exiftool.exe パスを設定してください。")
            ElseIf PhotoExifToolService.IsPauseKVariantPath(resolvedExe) Then
                AppendLog("[WARN] exiftool(-k).exe が指定されています。exiftool.exe へリネームしてご利用ください: " & resolvedExe)
            Else
                AppendLog("[INFO] ExifTool 検出済み: " & resolvedExe)
            End If
        End Sub

        Private Sub OnTargetModeChanged(sender As Object, e As EventArgs)
            UpdateTargetControlStates()
        End Sub

        Private Sub UpdateTargetControlStates()
            If _txtSpecificDate IsNot Nothing Then
                _txtSpecificDate.Enabled = (_rdoSpecificDate IsNot Nothing AndAlso _rdoSpecificDate.Checked) AndAlso Not _isRunning
            End If
            Dim isCustom As Boolean = (_rdoCustomFolder IsNot Nothing AndAlso _rdoCustomFolder.Checked) AndAlso Not _isRunning
            If _txtCustomFolder IsNot Nothing Then _txtCustomFolder.Enabled = isCustom
            If _btnBrowseCustom IsNot Nothing Then _btnBrowseCustom.Enabled = isCustom
        End Sub

        Private Sub OnBrowseCustomClick(sender As Object, e As EventArgs)
            Using dlg As New FolderBrowserDialog()
                dlg.Description = "EXIF スキャン対象のフォルダを選択してください"
                Dim cur As String = If(_txtCustomFolder IsNot Nothing, _txtCustomFolder.Text.Trim(), "")
                If Not String.IsNullOrWhiteSpace(cur) AndAlso Directory.Exists(cur) Then
                    dlg.SelectedPath = cur
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    _txtCustomFolder.Text = dlg.SelectedPath
                End If
            End Using
        End Sub

        Private Function BuildScanOptions(ByRef errMsg As String) As ExifScanOptions
            errMsg = ""
            If Not _chkIncludeImages.Checked AndAlso Not _chkIncludeRaw.Checked Then
                errMsg = "画像ファイルまたは RAW ファイルのいずれか1つ以上をチェックしてください。"
                Return Nothing
            End If

            Dim opts As New ExifScanOptions() With {
                .IncludeImages = _chkIncludeImages.Checked,
                .IncludeRaw = _chkIncludeRaw.Checked,
                .ForceRescan = _chkForceRescan.Checked,
                .BatchSize = 120
            }

            If _rdoManagedAll.Checked Then
                opts.Targets = PhotoExifRepository.BuildDefaultScanTargets(_cfg, includeArchive:=False)
                If opts.Targets.Count = 0 Then
                    errMsg = "有効な管理フォルダ（現像後・取込元・RAW）が見つかりません。設定画面のフォルダパスをご確認ください。"
                    Return Nothing
                End If
            ElseIf _rdoManagedPlusArchive.Checked Then
                opts.Targets = PhotoExifRepository.BuildDefaultScanTargets(_cfg, includeArchive:=True)
                If opts.Targets.Count = 0 Then
                    errMsg = "有効な管理フォルダ・アーカイブフォルダが見つかりません。"
                    Return Nothing
                End If
            ElseIf _rdoSpecificDate.Checked Then
                Dim dateKey As String = _txtSpecificDate.Text.Trim().Replace("-"c, "_"c).Replace("/"c, "_"c)
                If String.IsNullOrWhiteSpace(dateKey) Then
                    errMsg = "撮影日（例: 2026_05_01）を入力してください。"
                    Return Nothing
                End If
                Dim roots As List(Of ExifScanTargetDir) = PhotoExifRepository.BuildDefaultScanTargets(_cfg, includeArchive:=True)
                Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                For Each r In roots
                    If String.IsNullOrWhiteSpace(r.DirectoryPath) OrElse Not Directory.Exists(r.DirectoryPath) Then Continue For
                    Dim direct As String = Path.Combine(r.DirectoryPath, dateKey)
                    If Directory.Exists(direct) AndAlso seen.Add(direct) Then
                        opts.Targets.Add(New ExifScanTargetDir() With {
                            .DirectoryPath = direct,
                            .SourceKind = r.SourceKind,
                            .Label = r.Label & " (" & dateKey & ")"
                        })
                    End If
                    ' アーカイブ階層（YYYY\Qn\YYYY_MM_DD 等）にも対応
                    If dateKey.Length >= 4 Then
                        Dim yearDir As String = Path.Combine(r.DirectoryPath, dateKey.Substring(0, 4))
                        If Directory.Exists(yearDir) Then
                            Try
                                For Each subDir In Directory.GetDirectories(yearDir, dateKey, SearchOption.AllDirectories)
                                    If seen.Add(subDir) Then
                                        opts.Targets.Add(New ExifScanTargetDir() With {
                                            .DirectoryPath = subDir,
                                            .SourceKind = r.SourceKind,
                                            .Label = r.Label & " (" & dateKey & ")"
                                        })
                                    End If
                                Next
                            Catch
                            End Try
                        End If
                    End If
                Next
                If opts.Targets.Count = 0 Then
                    errMsg = String.Format("指定撮影日「{0}」に一致する管理フォルダが見つかりませんでした。", dateKey)
                    Return Nothing
                End If
            ElseIf _rdoCustomFolder.Checked Then
                Dim customDir As String = _txtCustomFolder.Text.Trim().Trim(""""c)
                If String.IsNullOrWhiteSpace(customDir) OrElse Not Directory.Exists(customDir) Then
                    errMsg = "存在するフォルダを指定してください。"
                    Return Nothing
                End If
                opts.Targets.Add(New ExifScanTargetDir() With {
                    .DirectoryPath = customDir,
                    .SourceKind = PhotoExifRepository.InferSourceKind(customDir, _cfg),
                    .Label = "任意フォルダ"
                })
            End If

            Return opts
        End Function

        Private Async Sub OnStartClick(sender As Object, e As EventArgs)
            If _isRunning Then Return

            Dim errMsg As String = ""
            Dim opts As ExifScanOptions = BuildScanOptions(errMsg)
            If opts Is Nothing Then
                MessageBox.Show(Me, errMsg, "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            _isRunning = True
            _lastResult = Nothing
            _cts = New CancellationTokenSource()
            SetBusyUi(True)
            _txtLog.Clear()
            AppendLog(String.Format("[INFO] スキャン開始: 対象ルート {0} 件 / 画像={1} / RAW={2} / 強制再スキャン={3}",
                                    opts.Targets.Count, opts.IncludeImages, opts.IncludeRaw, opts.ForceRescan))

            Dim progCallback As Action(Of ExifScanProgress) =
                Sub(p As ExifScanProgress)
                    If IsDisposed OrElse Disposing OrElse Not IsHandleCreated Then Return
                    Try
                        BeginInvoke(New Action(Sub()
                                                   If IsDisposed OrElse Disposing Then Return
                                                   _lblProgress.Text = If(p.CurrentMessage, "")
                                                   If p.TotalFiles > 0 Then
                                                       Dim pct As Integer = CInt(Math.Min(100, Math.Max(0, Math.Floor((CDbl(p.ProcessedFiles) * 100.0) / CDbl(p.TotalFiles)))))
                                                       _prgScan.Style = ProgressBarStyle.Continuous
                                                       _prgScan.Value = pct
                                                   Else
                                                       _prgScan.Style = ProgressBarStyle.Marquee
                                                   End If
                                               End Sub))
                    Catch
                    End Try
                End Sub

            Dim logCallback As Action(Of String) =
                Sub(line As String)
                    AppendLog(line)
                End Sub

            Try
                Dim res As ExifScanResult = Await Task.Run(Function() PhotoExifRepository.ScanTargetsAsync(_cfg, opts, progCallback, logCallback, _cts.Token))
                _lastResult = res
                If Not IsDisposed AndAlso Not Disposing Then
                    _prgScan.Style = ProgressBarStyle.Continuous
                    _prgScan.Value = If(res.Success AndAlso Not res.Cancelled, 100, _prgScan.Value)
                    _lblProgress.Text = res.Message
                    AppendLog("[DONE] " & res.Message)
                    If res.Success AndAlso Not res.Cancelled Then
                        Me.DialogResult = DialogResult.OK
                    End If
                    MessageBox.Show(Me, res.Message,
                                    If(res.Cancelled, "スキャン中断", If(res.Success, "スキャン完了", "スキャンエラー")),
                                    MessageBoxButtons.OK,
                                    If(res.Cancelled, MessageBoxIcon.Information, If(res.Success, MessageBoxIcon.Information, MessageBoxIcon.Warning)))
                End If
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifScanDialog", ex, "OnStartClick")
                AppendLog("[ERR] " & ex.Message)
                If Not IsDisposed AndAlso Not Disposing Then
                    MessageBox.Show(Me, "スキャン中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Finally
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
                _isRunning = False
                If Not IsDisposed AndAlso Not Disposing Then
                    SetBusyUi(False)
                End If
            End Try
        End Sub

        Private Sub OnCancelClick(sender As Object, e As EventArgs)
            If _cts IsNot Nothing AndAlso Not _cts.IsCancellationRequested Then
                _cts.Cancel()
                _btnCancel.Enabled = False
                AppendLog("[INFO] 中断要求を送信しました。現在のバッチ完了後に停止します...")
            End If
        End Sub

        Private Sub OnDialogFormClosing(sender As Object, e As FormClosingEventArgs)
            If _isRunning Then
                Dim ans As DialogResult = MessageBox.Show(Me, "スキャン処理が実行中です。中断して閉じますか？", "実行中の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                If ans <> DialogResult.Yes Then
                    e.Cancel = True
                    Return
                End If
                If _cts IsNot Nothing Then
                    Try
                        _cts.Cancel()
                    Catch
                    End Try
                End If
            End If
        End Sub

        Private Sub SetBusyUi(busy As Boolean)
            _btnStart.Enabled = Not busy
            _btnCancel.Enabled = busy
            _btnClose.Enabled = Not busy
            _rdoManagedAll.Enabled = Not busy
            _rdoManagedPlusArchive.Enabled = Not busy
            _rdoSpecificDate.Enabled = Not busy
            _rdoCustomFolder.Enabled = Not busy
            _chkIncludeImages.Enabled = Not busy
            _chkIncludeRaw.Enabled = Not busy
            _chkForceRescan.Enabled = Not busy
            UpdateTargetControlStates()
        End Sub

        Private Sub AppendLog(line As String)
            If String.IsNullOrEmpty(line) OrElse IsDisposed OrElse Disposing Then Return
            Dim textLine As String = String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, line, Environment.NewLine)
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(Sub()
                                               If Not IsDisposed AndAlso Not Disposing AndAlso _txtLog IsNot Nothing Then
                                                   _txtLog.AppendText(textLine)
                                               End If
                                           End Sub))
                Catch
                End Try
            Else
                _txtLog.AppendText(textLine)
            End If
        End Sub

    End Class

End Namespace
