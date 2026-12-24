Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LogViewerDialog.vb
'   処理ログ・エラーログのファイル一覧表示、レベル絞り込み、キーワード検索、クリップボードコピー、ログフォルダ表示を行うログビューアダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Forms

    ''' <summary>
    ''' 処理ログ・エラーログのファイル一覧表示、レベル絞り込み、キーワード検索、クリップボードコピー、ログフォルダ表示を行うログビューアダイアログ。
    ''' </summary>
    Partial Public Class LogViewerDialog

        ''' <summary>
        ''' ログ・ファイル・エントリ（LogFileEntry）を表すクラス。
        ''' </summary>
        Private Class LogFileEntry
            Public Property FullPath As String = ""
            Public Property DisplayText As String = ""
            ''' <summary>
            ''' デバッグや一覧表示向けの文字列表現を返す。
            ''' </summary>
            Public Overrides Function ToString() As String
                Return DisplayText
            End Function
        End Class

        Private _suppressSelectionEvent As Boolean = False
        Private _rawContent As String = ""
        Private _currentFilePath As String = ""

        ''' <summary>
        ''' LogViewerDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            InitializeComponent()
            cmbLevel.Items.AddRange(New Object() {"すべて", "ERROR", "WARN", "INFO"})
            cmbLevel.SelectedIndex = 0
        End Sub

        ''' <summary>
        ''' LogViewerDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub LogViewerDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Dim logDir As String = AppLogger.GetLogDirectory()
            Dim retDays As Integer = AppLogger.GetRetentionDays()
            Dim retText As String = If(retDays > 0, String.Format("自動クリーンアップ: {0}日保持", retDays), "自動クリーンアップ: 無効")
            lblLogDirInfo.Text = String.Format("保存先: {0}  （{1}）", logDir, retText)

            ReloadLogFileList(preferTodayError:=True)
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' ログ・ファイル・一覧について最新の状態を再読み込みして更新する。
        ''' </summary>
        Private Sub ReloadLogFileList(Optional preferTodayError As Boolean = False, Optional selectPath As String = "")
            _suppressSelectionEvent = True
            Try
                cmbLogFiles.Items.Clear()
                Dim files As List(Of String) = AppLogger.GetRecentLogFiles(120)
                For Each f In files
                    Try
                        Dim fi As New FileInfo(f)
                        Dim kb As Long = Math.Max(1L, CLng(Math.Ceiling(fi.Length / 1024.0)))
                        cmbLogFiles.Items.Add(New LogFileEntry() With {
                            .FullPath = f,
                            .DisplayText = String.Format("{0}  ({1:yyyy/MM/dd HH:mm}, {2} KB)", fi.Name, fi.LastWriteTime, kb)
                        })
                    Catch
                    End Try
                Next

                Dim chosenIdx As Integer = -1
                If Not String.IsNullOrWhiteSpace(selectPath) Then
                    chosenIdx = FindComboIndexByPath(selectPath)
                End If
                If chosenIdx < 0 AndAlso preferTodayError Then
                    Dim todayErr As String = AppLogger.GetErrorLogFilePath()
                    If File.Exists(todayErr) Then
                        chosenIdx = FindComboIndexByPath(todayErr)
                    End If
                End If
                If chosenIdx < 0 Then
                    Dim todayProc As String = AppLogger.GetProcessLogFilePath()
                    If File.Exists(todayProc) Then
                        chosenIdx = FindComboIndexByPath(todayProc)
                    End If
                End If
                If chosenIdx < 0 AndAlso cmbLogFiles.Items.Count > 0 Then
                    chosenIdx = 0
                End If

                If chosenIdx >= 0 Then
                    cmbLogFiles.SelectedIndex = chosenIdx
                End If
            Finally
                _suppressSelectionEvent = False
            End Try

            LoadSelectedComboFile()
        End Sub

        ''' <summary>
        ''' コンボボックス・インデックス・パスが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Function FindComboIndexByPath(filePath As String) As Integer
            For i As Integer = 0 To cmbLogFiles.Items.Count - 1
                Dim entry As LogFileEntry = TryCast(cmbLogFiles.Items(i), LogFileEntry)
                If entry IsNot Nothing AndAlso String.Equals(entry.FullPath, filePath, StringComparison.OrdinalIgnoreCase) Then
                    Return i
                End If
            Next
            Return -1
        End Function

        ''' <summary>
        ''' 選択中項目・コンボボックス・ファイルについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadSelectedComboFile()
            Dim entry As LogFileEntry = TryCast(cmbLogFiles.SelectedItem, LogFileEntry)
            If entry Is Nothing Then
                _currentFilePath = ""
                _rawContent = ""
                txtLogContent.Text = "ログファイルはまだ生成されていません。" & ControlChars.CrLf &
                                     "保存先フォルダ: " & AppLogger.GetLogDirectory()
                lblFooterStatus.Text = "ログファイルなし"
                Return
            End If
            LoadFile(entry.FullPath)
        End Sub

        ''' <summary>
        ''' ファイルについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadFile(filePath As String)
            _currentFilePath = If(filePath, "")
            If String.IsNullOrWhiteSpace(_currentFilePath) OrElse Not File.Exists(_currentFilePath) Then
                _rawContent = ""
                txtLogContent.Text = "指定されたログファイルは存在しません:" & ControlChars.CrLf & _currentFilePath
                lblFooterStatus.Text = "ファイル未検出"
                Return
            End If
            _rawContent = AppLogger.ReadLogFileSafe(_currentFilePath)
            ApplyFilterAndRender(scrollToEnd:=True)
        End Sub

        ''' <summary>
        ''' フィルタ・Renderについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyFilterAndRender(Optional scrollToEnd As Boolean = False)
            If String.IsNullOrEmpty(_rawContent) Then
                txtLogContent.Text = "(内容は空です)"
                lblFooterStatus.Text = Path.GetFileName(_currentFilePath) & " — 0行"
                Return
            End If

            Dim levelFilter As String = If(cmbLevel.SelectedItem IsNot Nothing, cmbLevel.SelectedItem.ToString(), "すべて")
            Dim keyword As String = If(txtKeyword.Text, "").Trim()
            Dim useLevel As Boolean = Not String.Equals(levelFilter, "すべて", StringComparison.OrdinalIgnoreCase)
            Dim useKeyword As Boolean = Not String.IsNullOrWhiteSpace(keyword)

            Dim outputText As String
            Dim shownLines As Integer = 0
            Dim totalLines As Integer = 0

            If Not useLevel AndAlso Not useKeyword Then
                outputText = _rawContent
                totalLines = _rawContent.Split(New Char() {ControlChars.Lf}).Length
                shownLines = totalLines
            Else
                Dim lines As String() = _rawContent.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.None)
                totalLines = lines.Length
                Dim sb As New StringBuilder()
                Dim levelTag As String = "[" & levelFilter & "]"
                Dim inMatchedBlock As Boolean = False

                For Each ln In lines
                    Dim isNewLogEntry As Boolean = ln.StartsWith("[20", StringComparison.Ordinal) AndAlso ln.Contains("] [")
                    If isNewLogEntry Then
                        Dim levelOk As Boolean = (Not useLevel) OrElse (ln.IndexOf(levelTag, StringComparison.OrdinalIgnoreCase) >= 0)
                        Dim kwOk As Boolean = (Not useKeyword) OrElse (ln.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                        inMatchedBlock = levelOk AndAlso kwOk
                        If inMatchedBlock Then
                            sb.AppendLine(ln)
                            shownLines += 1
                        End If
                    Else
                        If inMatchedBlock Then
                            sb.AppendLine(ln)
                            shownLines += 1
                        ElseIf Not useLevel AndAlso useKeyword AndAlso ln.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 Then
                            sb.AppendLine(ln)
                            shownLines += 1
                        End If
                    End If
                Next
                outputText = sb.ToString()
            End If

            txtLogContent.Text = outputText
            If scrollToEnd AndAlso txtLogContent.TextLength > 0 Then
                txtLogContent.SelectionStart = txtLogContent.TextLength
                txtLogContent.ScrollToCaret()
            End If
            lblFooterStatus.Text = String.Format("{0}  ({1:N0} / {2:N0} 行)", Path.GetFileName(_currentFilePath), shownLines, totalLines)
        End Sub

        ''' <summary>
        ''' 当日・エラー（btnTodayError）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnTodayError_Click(sender As Object, e As EventArgs) Handles btnTodayError.Click
            Dim errFile As String = AppLogger.GetErrorLogFilePath()
            If Not File.Exists(errFile) Then
                _currentFilePath = errFile
                _rawContent = ""
                txtLogContent.Text = "本日のエラーログはまだ発生していません。" & ControlChars.CrLf &
                                     "（エラー発生時に " & errFile & " へ自動記録されます）"
                lblFooterStatus.Text = "本日のエラー: 0件"
                Return
            End If
            ReloadLogFileList(preferTodayError:=False, selectPath:=errFile)
        End Sub

        ''' <summary>
        ''' Latest・デバッグ（btnLatestDebug）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnLatestDebug_Click(sender As Object, e As EventArgs) Handles btnLatestDebug.Click
            Dim files As List(Of String) = AppLogger.GetRecentLogFiles(120)
            Dim latestDump As String = files.FirstOrDefault(Function(p) Path.GetFileName(p).StartsWith("debug_error_", StringComparison.OrdinalIgnoreCase))
            If String.IsNullOrWhiteSpace(latestDump) Then
                txtLogContent.Text = "詳細エラーダンプ (debug_error_*.log) はまだありません。"
                lblFooterStatus.Text = "エラーダンプなし"
                Return
            End If
            ReloadLogFileList(preferTodayError:=False, selectPath:=latestDump)
        End Sub

        ''' <summary>
        ''' 当日・プロセス（btnTodayProcess）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnTodayProcess_Click(sender As Object, e As EventArgs) Handles btnTodayProcess.Click
            Dim procFile As String = AppLogger.GetProcessLogFilePath()
            If Not File.Exists(procFile) Then
                txtLogContent.Text = "本日の動作ログはまだ生成されていません。"
                lblFooterStatus.Text = "動作ログなし"
                Return
            End If
            ReloadLogFileList(preferTodayError:=False, selectPath:=procFile)
        End Sub

        ''' <summary>
        ''' ログ・ファイル群（cmbLogFiles）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbLogFiles_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbLogFiles.SelectedIndexChanged
            If _suppressSelectionEvent Then Return
            LoadSelectedComboFile()
        End Sub

        ''' <summary>
        ''' Level（cmbLevel）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub cmbLevel_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbLevel.SelectedIndexChanged
            ApplyFilterAndRender(scrollToEnd:=False)
        End Sub

        ''' <summary>
        ''' キーワード（txtKeyword）の入力テキスト変更時イベントを処理する。
        ''' </summary>
        Private Sub txtKeyword_TextChanged(sender As Object, e As EventArgs) Handles txtKeyword.TextChanged
            ApplyFilterAndRender(scrollToEnd:=False)
        End Sub

        ''' <summary>
        ''' Refresh（btnRefresh）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRefresh_Click(sender As Object, e As EventArgs) Handles btnRefresh.Click
            ReloadLogFileList(preferTodayError:=False, selectPath:=_currentFilePath)
        End Sub

        ''' <summary>
        ''' Copy・ログ（btnCopyLog）のクリック時イベントを処理する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub btnCopyLog_Click(sender As Object, e As EventArgs) Handles btnCopyLog.Click
            Try
                Dim textToCopy As String = txtLogContent.Text
                If String.IsNullOrEmpty(textToCopy) Then Return
                Clipboard.SetText(textToCopy)
                lblFooterStatus.Text = "表示中のログをクリップボードへコピーしました。"
            Catch ex As Exception
                MessageBox.Show(Me, "コピーに失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Open・ログ・フォルダ（btnOpenLogFolder）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenLogFolder_Click(sender As Object, e As EventArgs) Handles btnOpenLogFolder.Click
            Try
                Dim dirToOpen As String = AppLogger.GetLogDirectory()
                If Not Directory.Exists(dirToOpen) Then Directory.CreateDirectory(dirToOpen)
                Process.Start(New ProcessStartInfo("explorer.exe", """" & dirToOpen & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, "ログフォルダを開けませんでした: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Me.Close()
        End Sub

    End Class

End Namespace
