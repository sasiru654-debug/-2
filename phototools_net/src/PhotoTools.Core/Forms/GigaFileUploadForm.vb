Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GigaFileUploadForm.vb
'   ギガファイル便への ZIP 圧縮・自動分割アップロード・保持期限/パスワード設定・完了URLコピー・送付済み連動を行うアップローダー画面。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' ギガファイル便への ZIP 圧縮・自動分割アップロード・保持期限/パスワード設定・完了URLコピー・送付済み連動を行うアップローダー画面。
    ''' </summary>
    Partial Public Class GigaFileUploadForm
        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _initialPaths As List(Of String) = New List(Of String)()
        Private ReadOnly _defaultZipName As String = ""
        Private _cts As CancellationTokenSource
        Private _lastUploadResult As GigaFileUploadResult
        Private _lastUploadedFolders As List(Of String) = New List(Of String)()
        Private _lastDlPassword As String = ""
        Private _lastExpiryText As String = ""

        Private Shared ReadOnly _retentionValues As Integer() = {3, 5, 7, 14, 30, 60, 100}

        ''' <summary>
        ''' 呼び出し元（PhotoTools.App等）からメッセージ作成画面を直接開くためのコールバック。
        ''' 引数: (folderPaths, preferredLinkType, dlPassword, expiryText)
        ''' </summary>
        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property OnOpenMessageComposer As Action(Of List(Of String), String, String, String)

        Public ReadOnly Property LastUploadResult As GigaFileUploadResult
            Get
                Return _lastUploadResult
            End Get
        End Property

        Public ReadOnly Property LastUploadedFolders As List(Of String)
            Get
                Return _lastUploadedFolders
            End Get
        End Property

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property InitialMarkSentChecked As Boolean?

        Public ReadOnly Property MarkSentRequested As Boolean
            Get
                Return chkMarkSent IsNot Nothing AndAlso chkMarkSent.Checked
            End Get
        End Property

        ''' <summary>
        ''' GigaFileUploadForm のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = New AppConfig()
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' GigaFileUploadForm のインスタンスを初期化する（引数: cfg、initialPaths、defaultZipName）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, initialPaths As IEnumerable(Of String), Optional defaultZipName As String = "")
            _cfg = If(cfg, ConfigService.Load())
            If initialPaths IsNot Nothing Then
                _initialPaths.AddRange(initialPaths)
            End If
            _defaultZipName = If(defaultZipName, "").Trim()
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' GigaFileUploadForm 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub GigaFileUploadForm_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Me.Text = If(_cfg IsNot Nothing, _cfg.FormatWindowTitle("PhotoTools ギガファイル便アップローダー"), "PhotoTools ギガファイル便アップローダー")
            Try
                Dim gigaIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.GigaFileIconFileName)
                If gigaIcon IsNot Nothing Then Me.Icon = gigaIcon
            Catch
            End Try
            Dim defaultIdx As Integer = Array.IndexOf(_retentionValues, 100)
            cmbRetention.SelectedIndex = If(defaultIdx >= 0 AndAlso defaultIdx < cmbRetention.Items.Count, defaultIdx, cmbRetention.Items.Count - 1) ' 100日
            If InitialMarkSentChecked.HasValue AndAlso chkMarkSent IsNot Nothing Then
                chkMarkSent.Checked = InitialMarkSentChecked.Value
            End If
            For Each p In _initialPaths
                AddTargetPath(p)
            Next
            Me.KeyPreview = True
            AddHandler Me.KeyDown, Sub(s, ev)
                                       If ev.KeyCode = Keys.F1 AndAlso Not ev.Alt AndAlso Not ev.Control AndAlso Not ev.Shift Then
                                           ev.Handled = True
                                           ev.SuppressKeyPress = True
                                           Try
                                               Dim vText As String = GitHubUpdateService.FormatVersionShort(GitHubUpdateService.GetCurrentRunningVersion())
                                               HelpContentService.OpenFullManualInBrowser(vText)
                                           Catch
                                           End Try
                                       End If
                                   End Sub
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 対象・パスについて項目を追加する。
        ''' </summary>
        Private Sub AddTargetPath(pathStr As String)
            If String.IsNullOrWhiteSpace(pathStr) Then Return
            If Not Directory.Exists(pathStr) AndAlso Not File.Exists(pathStr) Then Return
            For Each existing In lstTargets.Items
                If String.Equals(existing.ToString(), pathStr, StringComparison.OrdinalIgnoreCase) Then Return
            Next
            lstTargets.Items.Add(pathStr)
            If lstTargets.Items.Count = 1 Then
                If Not String.IsNullOrWhiteSpace(_defaultZipName) Then
                    Dim defName As String = _defaultZipName
                    If Not defName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) AndAlso Directory.Exists(pathStr) Then
                        defName &= ".zip"
                    End If
                    txtZipName.Text = defName
                Else
                    txtZipName.Text = GigaFileService.BuildAutoZipFileName(pathStr)
                End If
            End If
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLog(message As String)
            If Me.IsDisposed Then Return
            If Me.InvokeRequired Then
                Me.BeginInvoke(Sub() AppendLog(message))
                Return
            End If
            txtLog.AppendText("[" & DateTime.Now.ToString("HH:mm:ss") & "] " & message & Environment.NewLine)
        End Sub

        ''' <summary>
        ''' 進捗・写真情報について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyProgressInfo(info As GigaFileService.GigaFileProgressInfo)
            If info Is Nothing OrElse Me.IsDisposed Then Return
            If Me.InvokeRequired Then
                Me.BeginInvoke(Sub() ApplyProgressInfo(info))
                Return
            End If

            If Not String.IsNullOrWhiteSpace(info.StatusText) Then
                lblStatus.Text = info.StatusText
            End If

            If info.Percent >= 0 AndAlso info.Percent <= 100 Then
                If prgUpload.Style <> ProgressBarStyle.Continuous Then
                    prgUpload.Style = ProgressBarStyle.Continuous
                End If
                prgUpload.Value = info.Percent
            Else
                If prgUpload.Style <> ProgressBarStyle.Marquee Then
                    prgUpload.Style = ProgressBarStyle.Marquee
                End If
            End If

            If Not String.IsNullOrWhiteSpace(info.LogMessage) Then
                txtLog.AppendText("[" & DateTime.Now.ToString("HH:mm:ss") & "] " & info.LogMessage & Environment.NewLine)
            End If
        End Sub

        ''' <summary>
        ''' ステータス・文字列について対象の値を設定する。
        ''' </summary>
        Private Sub SetStatusText(text As String)
            If Me.IsDisposed Then Return
            If Me.InvokeRequired Then
                Me.BeginInvoke(Sub() SetStatusText(text))
                Return
            End If
            lblStatus.Text = text
        End Sub

        ''' <summary>
        ''' GigaFileUploadForm 画面のドラッグ進入時処理を実行する。
        ''' </summary>
        Private Sub GigaFileUploadForm_DragEnter(sender As Object, e As DragEventArgs) Handles MyBase.DragEnter
            If e.Data IsNot Nothing AndAlso e.Data.GetDataPresent(DataFormats.FileDrop) Then
                e.Effect = DragDropEffects.Copy
            Else
                e.Effect = DragDropEffects.None
            End If
        End Sub

        ''' <summary>
        ''' GigaFileUploadForm 画面のファイル/項目ドロップ時処理を実行する。
        ''' </summary>
        Private Sub GigaFileUploadForm_DragDrop(sender As Object, e As DragEventArgs) Handles MyBase.DragDrop
            If e.Data Is Nothing OrElse Not e.Data.GetDataPresent(DataFormats.FileDrop) Then Return
            Dim dropped As String() = TryCast(e.Data.GetData(DataFormats.FileDrop), String())
            If dropped Is Nothing Then Return
            For Each p In dropped
                AddTargetPath(p)
            Next
        End Sub

        ''' <summary>
        ''' Add・フォルダ（btnAddFolder）のクリック時イベントを処理する（FolderBrowserDialog を開く）。
        ''' </summary>
        Private Sub btnAddFolder_Click(sender As Object, e As EventArgs) Handles btnAddFolder.Click
            Using dlg As New FolderBrowserDialog()
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    AddTargetPath(dlg.SelectedPath)
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Add・ファイル（btnAddFile）のクリック時イベントを処理する（OpenFileDialog を開く）。
        ''' </summary>
        Private Sub btnAddFile_Click(sender As Object, e As EventArgs) Handles btnAddFile.Click
            Using dlg As New OpenFileDialog()
                dlg.Multiselect = True
                If dlg.ShowDialog(Me) = DialogResult.OK Then
                    For Each f In dlg.FileNames
                        AddTargetPath(f)
                    Next
                End If
            End Using
        End Sub

        ''' <summary>
        ''' Clear・Targets（btnClearTargets）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearTargets_Click(sender As Object, e As EventArgs) Handles btnClearTargets.Click
            lstTargets.Items.Clear()
            txtZipName.Clear()
            txtResultUrl.Clear()
            txtDeleteKey.Clear()
            btnCopyUrl.Enabled = False
            btnOpenBrowser.Enabled = False
            btnCopyDeleteKey.Enabled = False
            btnOpenMessageComposer.Enabled = False
            _lastUploadedFolders.Clear()
            SetStatusText("待機中：「アップロード開始」を押してください。")
        End Sub

        ''' <summary>
        ''' Upload（btnUpload）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnUpload_Click(sender As Object, e As EventArgs) Handles btnUpload.Click
            If lstTargets.Items.Count = 0 Then
                MessageBox.Show(Me, "アップロード対象のフォルダまたはファイルを追加してください。", "対象未選択", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim retentionDays As Integer = 100
            If cmbRetention.SelectedIndex >= 0 AndAlso cmbRetention.SelectedIndex < _retentionValues.Length Then
                retentionDays = _retentionValues(cmbRetention.SelectedIndex)
            End If

            Dim password As String = txtPassword.Text.Trim()
            Dim customZip As String = txtZipName.Text.Trim()
            Dim recordToLedger As Boolean = chkAutoRecord.Checked
            Dim markSent As Boolean = chkMarkSent.Checked
            Dim batchSubFolders As Boolean = chkBatchSubFolders.Checked

            btnUpload.Enabled = False
            btnCancel.Enabled = True
            chkBatchSubFolders.Enabled = False
            chkAutoRecord.Enabled = False
            chkMarkSent.Enabled = False
            btnCopyUrl.Enabled = False
            btnOpenBrowser.Enabled = False
            btnCopyDeleteKey.Enabled = False
            btnOpenMessageComposer.Enabled = False
            txtResultUrl.Clear()
            txtDeleteKey.Clear()
            prgUpload.Style = ProgressBarStyle.Marquee
            SetStatusText("処理準備中...")
            _cts = New CancellationTokenSource()

            Dim completedSuccessfully As Boolean = False
            Dim busyScope As IDisposable = MegaBackgroundQueueService.BeginBusyScope()
            Try
                Dim rawTargets As New List(Of String)()
                For Each item In lstTargets.Items
                    rawTargets.Add(item.ToString())
                Next

                Dim targets As New List(Of String)()
                Dim expandedBatch As Boolean = False
                If batchSubFolders AndAlso rawTargets.Count = 1 AndAlso Directory.Exists(rawTargets(0)) Then
                    Dim subDirs As String() = Directory.GetDirectories(rawTargets(0))
                    Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase)
                    If subDirs.Length > 0 Then
                        targets.AddRange(subDirs)
                        expandedBatch = True
                        AppendLog(String.Format("子フォルダ一括モード: {0} 件の子フォルダを検出しました。", subDirs.Length))
                    End If
                End If
                If targets.Count = 0 Then
                    targets.AddRange(rawTargets)
                End If

                Dim uploadedList As New List(Of Tuple(Of String, GigaFileUploadResult, String))()
                _lastUploadedFolders = New List(Of String)()
                _lastDlPassword = password
                _lastExpiryText = GigaFileService.FormatExpiryText(retentionDays)

                For i As Integer = 0 To targets.Count - 1
                    Dim targetPath As String = targets(i)
                    Dim zipForThis As String = If(Not expandedBatch AndAlso targets.Count = 1 AndAlso Not String.IsNullOrWhiteSpace(customZip),
                                                  customZip,
                                                  GigaFileService.BuildAutoZipFileName(targetPath))
                    Dim prefix As String = If(targets.Count > 1, String.Format("({0}/{1}) ", i + 1, targets.Count), "")
                    AppendLog(String.Format("({0}/{1}) 処理開始: {2}", i + 1, targets.Count, targetPath))
                    AppLogger.Write("GigaFileUploadForm", String.Format("アップロード開始 ({0}/{1}): Target={2}, Zip={3}, Days={4}", i + 1, targets.Count, targetPath, zipForThis, retentionDays), "INFO")

                    Dim res As GigaFileUploadResult = Await GigaFileService.UploadPathDetailedAsync(
                        targetPath,
                        zipForThis,
                        retentionDays,
                        password,
                        Sub(info As GigaFileService.GigaFileProgressInfo)
                            If info IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(prefix) AndAlso Not String.IsNullOrWhiteSpace(info.StatusText) Then
                                info.StatusText = prefix & info.StatusText
                            End If
                            ApplyProgressInfo(info)
                        End Sub,
                        _cts.Token)

                    If res.Success Then
                        _lastUploadResult = res
                        If Not String.IsNullOrWhiteSpace(res.ExpiryText) Then _lastExpiryText = res.ExpiryText
                        Dim targetName As String = Path.GetFileName(targetPath.TrimEnd("\"c, "/"c))
                        uploadedList.Add(Tuple.Create(targetName, res, targetPath))

                        Dim folderForMsg As String = If(Directory.Exists(targetPath), targetPath, Path.GetDirectoryName(targetPath))
                        If Not String.IsNullOrWhiteSpace(folderForMsg) AndAlso Directory.Exists(folderForMsg) AndAlso
                           Not _lastUploadedFolders.Contains(folderForMsg, StringComparer.OrdinalIgnoreCase) Then
                            _lastUploadedFolders.Add(folderForMsg)
                        End If

                        Dim delInfo As String = If(Not String.IsNullOrWhiteSpace(res.DeleteKey), " / 削除キー: " & res.DeleteKey, "")
                        AppendLog("URL発行成功: " & res.DownloadUrl & "（期限: " & res.ExpiryText & delInfo & "）")
                        AppLogger.Write("GigaFileUploadForm", String.Format("アップロード成功: Target={0}, URL={1}, Expiry={2}", targetPath, res.DownloadUrl, res.ExpiryText), "INFO")
                        If recordToLedger AndAlso Directory.Exists(targetPath) Then
                            Try
                                GigaFileService.RecordResultToFolderAndLedger(targetPath, res, _cfg, markSent)
                                AppendLog(If(markSent, "写真情報.txt（ペア同期）・Excel管理台帳 へ記録し「送付済み」へ更新しました。", "写真情報.txt（ペア同期）および Excel管理台帳 へ自動記録しました。"))
                                AppLogger.Write("GigaFileUploadForm", "写真情報.txt/台帳へ自動記録完了: " & targetPath, "INFO")
                            Catch exRec As Exception
                                AppLogger.WriteError("GigaFileUploadForm", exRec, "RecordResultToFolderAndLedger")
                                AppendLog("警告: 写真情報.txt / 台帳の自動記録に失敗しました: " & exRec.Message)
                            End Try
                        End If
                    Else
                        SetStatusText("エラー: " & res.ErrorMessage)
                        AppendLog("エラー: " & res.ErrorMessage)
                        AppLogger.Write("GigaFileUploadForm", "アップロード失敗: " & res.ErrorMessage, "ERROR")
                        MessageBox.Show(Me, "アップロードに失敗しました:" & Environment.NewLine & res.ErrorMessage, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                    End If
                Next

                If uploadedList.Count > 0 Then
                    Dim clipText As String
                    If uploadedList.Count = 1 Then
                        Dim singleRes As GigaFileUploadResult = uploadedList(0).Item2
                        txtResultUrl.Text = singleRes.DownloadUrl
                        txtDeleteKey.Text = If(Not String.IsNullOrWhiteSpace(singleRes.DeleteKey), singleRes.DeleteKey, "（取得なし）")
                        clipText = singleRes.DownloadUrl
                    Else
                        txtResultUrl.Text = String.Format("（一括完了: {0}件のURLをクリップボードへコピー済み）", uploadedList.Count)
                        txtDeleteKey.Text = "一括出力完了（ログ参照）"
                        Dim sbUrls As New StringBuilder()
                        For Each u In uploadedList
                            sbUrls.AppendLine(String.Format("{0}: {1}", u.Item1, u.Item2.DownloadUrl))
                        Next
                        clipText = sbUrls.ToString().TrimEnd()
                    End If

                    btnCopyUrl.Enabled = (uploadedList.Count = 1)
                    btnOpenBrowser.Enabled = (uploadedList.Count = 1)
                    btnCopyDeleteKey.Enabled = (uploadedList.Count = 1 AndAlso Not String.IsNullOrWhiteSpace(uploadedList(0).Item2.DeleteKey))
                    btnOpenMessageComposer.Enabled = (_lastUploadedFolders.Count > 0)

                    Try
                        Clipboard.SetText(clipText)
                        AppendLog(If(uploadedList.Count = 1, "URLをクリップボードへコピーしました。", String.Format("全{0}件のURL一覧をクリップボードへコピーしました。", uploadedList.Count)))
                        SetStatusText("完了：URLをクリップボードへコピーしました。")
                    Catch exClip As Exception
                        AppLogger.WriteError("GigaFileUploadForm", exClip, "Clipboard.SetText")
                        AppendLog("完了：URL発行成功（クリップボードコピー失敗: " & exClip.Message & "）")
                        SetStatusText("完了：URLを発行しました。")
                    End Try
                    completedSuccessfully = True
                End If
            Catch ex As OperationCanceledException
                AppLogger.Write("GigaFileUploadForm", "アップロードがユーザーにより中止されました。", "WARN")
                SetStatusText("中止しました。")
                AppendLog("ユーザー操作により中止されました。")
            Catch ex As Exception
                SetStatusText("エラー: " & ex.Message)
                AppendLog("予期しないエラー: " & ex.Message)
                ErrorReportDialog.ShowError(Me, "アップロードエラー", "GigaFileUploadForm", ex, "Upload")
            Finally
                prgUpload.Style = ProgressBarStyle.Blocks
                prgUpload.Value = If(completedSuccessfully, 100, 0)
                btnUpload.Enabled = True
                btnCancel.Enabled = False
                chkBatchSubFolders.Enabled = True
                chkAutoRecord.Enabled = True
                chkMarkSent.Enabled = True
                If _cts IsNot Nothing Then
                    _cts.Dispose()
                    _cts = Nothing
                End If
                If busyScope IsNot Nothing Then
                    busyScope.Dispose()
                End If
            End Try
        End Sub

        ''' <summary>
        ''' Cancel（btnCancel）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
            If _cts IsNot Nothing Then
                _cts.Cancel()
            End If
        End Sub

        ''' <summary>
        ''' Copy・URL（btnCopyUrl）のクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub btnCopyUrl_Click(sender As Object, e As EventArgs) Handles btnCopyUrl.Click
            Dim url As String = txtResultUrl.Text.Trim()
            If Not String.IsNullOrWhiteSpace(url) Then
                Try
                    Clipboard.SetText(url)
                    AppendLog("URLをクリップボードへコピーしました。")
                Catch ex As Exception
                    MessageBox.Show(Me, "クリップボードへのコピーに失敗しました: " & ex.Message, "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Open・ブラウザ（btnOpenBrowser）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenBrowser_Click(sender As Object, e As EventArgs) Handles btnOpenBrowser.Click
            Dim url As String = txtResultUrl.Text.Trim()
            If String.IsNullOrWhiteSpace(url) Then Return
            Dim uriObj As Uri = Nothing
            If Uri.TryCreate(url, UriKind.Absolute, uriObj) AndAlso
               (String.Equals(uriObj.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) OrElse
                String.Equals(uriObj.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) Then
                Try
                    Process.Start(New ProcessStartInfo(uriObj.AbsoluteUri) With {.UseShellExecute = True})
                Catch ex As Exception
                    MessageBox.Show(Me, "ブラウザでURLを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Copy・Delete・キー（btnCopyDeleteKey）のクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub btnCopyDeleteKey_Click(sender As Object, e As EventArgs) Handles btnCopyDeleteKey.Click
            Dim delKey As String = txtDeleteKey.Text.Trim()
            If Not String.IsNullOrWhiteSpace(delKey) AndAlso Not delKey.StartsWith("（") Then
                Try
                    Clipboard.SetText(delKey)
                    AppendLog("削除キーをクリップボードへコピーしました。")
                Catch ex As Exception
                    MessageBox.Show(Me, "クリップボードへのコピーに失敗しました: " & ex.Message, "コピーエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Open・送付メッセージ・送付メッセージ作成（btnOpenMessageComposer）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
        ''' </summary>
        Private Sub btnOpenMessageComposer_Click(sender As Object, e As EventArgs) Handles btnOpenMessageComposer.Click
            Dim folders As New List(Of String)(_lastUploadedFolders)
            If folders.Count = 0 Then
                For Each item In lstTargets.Items
                    Dim p As String = item.ToString()
                    Dim dir As String = If(Directory.Exists(p), p, Path.GetDirectoryName(p))
                    If Not String.IsNullOrWhiteSpace(dir) AndAlso Directory.Exists(dir) AndAlso
                       Not folders.Contains(dir, StringComparer.OrdinalIgnoreCase) Then
                        folders.Add(dir)
                    End If
                Next
            End If
            If folders.Count = 0 Then
                MessageBox.Show(Me, "メッセージ作成対象のフォルダが見つかりません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            If OnOpenMessageComposer IsNot Nothing Then
                Try
                    OnOpenMessageComposer.Invoke(folders, "GigaFile", _lastDlPassword, _lastExpiryText)
                Catch ex As Exception
                    AppLogger.WriteError("GigaFileUploadForm", ex, "OnOpenMessageComposer")
                    MessageBox.Show(Me, "メッセージ作成画面の起動に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
                Return
            End If

            ' 単体起動（PhotoTools.GigaFile.exe）時：同ディレクトリの PhotoTools.exe --compose を呼び出す
            Dim exeCand As String = Path.Combine(AppContext.BaseDirectory, "PhotoTools.exe")
            If Not File.Exists(exeCand) Then
                Dim parentDir As String = Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd("\"c, "/"c))
                If Not String.IsNullOrWhiteSpace(parentDir) Then
                    Dim parentCand As String = Path.Combine(parentDir, "PhotoTools.exe")
                    If File.Exists(parentCand) Then exeCand = parentCand
                End If
            End If
            If Not File.Exists(exeCand) Then
                MessageBox.Show(Me, "PhotoTools.exe が同じフォルダに見つかりませんでした。" & Environment.NewLine & "PhotoTools 本体から起動すると直接メッセージ作成画面を開けます。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Try
                Dim argList As New List(Of String) From {"--compose", "--link-type", "GigaFile"}
                If Not String.IsNullOrWhiteSpace(_lastDlPassword) Then
                    argList.Add("--pw")
                    argList.Add("""" & _lastDlPassword.Replace("""", "\""") & """")
                End If
                If Not String.IsNullOrWhiteSpace(_lastExpiryText) Then
                    argList.Add("--expiry")
                    argList.Add("""" & _lastExpiryText.Replace("""", "\""") & """")
                End If
                For Each f As String In folders
                    argList.Add("""" & f & """")
                Next
                Process.Start(New ProcessStartInfo(exeCand, String.Join(" ", argList)) With {.UseShellExecute = True})
            Catch ex As Exception
                AppLogger.WriteError("GigaFileUploadForm", ex, "LaunchPhotoToolsCompose")
                MessageBox.Show(Me, "メッセージ作成画面の起動に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Os・初期設定（btnOsSetup）のクリック時イベントを処理する（GigaFileFirstRunSetupDialog を開く）。
        ''' </summary>
        Private Sub btnOsSetup_Click(sender As Object, e As EventArgs) Handles btnOsSetup.Click
            Using dlg As New GigaFileFirstRunSetupDialog()
                dlg.ShowDialog(Me)
            End Using
        End Sub
    End Class

End Namespace
