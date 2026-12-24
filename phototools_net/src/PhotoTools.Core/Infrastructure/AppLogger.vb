Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 AppLogger.vb
'   アプリ全体の処理ログ・エラーログを日別ファイルへ排他制御付きで記録し、古いログの自動削除を行うロガー基盤。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading.Tasks

Namespace Infrastructure

    ''' <summary>
    ''' PhotoTools 共通ログ出力基盤
    ''' - 既定出力先: D:\PhotoTools\data\logs
    ''' - process_YYYYMMDD.log            : 全レベルの動作ログ (INFO / WARN / ERROR)
    ''' - error_YYYYMMDD.log              : エラー専用の日別ログ
    ''' - debug_error_YYYYMMDD_HHmmss.log : 例外ごとの詳細デバッグダンプ
    ''' - 起動時に保持日数超過ログを自動クリーンアップ（既定30日）
    ''' </summary>
    Public NotInheritable Class AppLogger
        Private Shared ReadOnly _lockObj As New Object()
        Private Shared _logDir As String = ResolveDefaultLogDir()
        Private Shared _retentionDays As Integer = 30
        Private Shared _lastCleanupKey As String = ""
        Private Shared _lastDebugErrorFilePath As String = ""

        ''' <summary>
        ''' AppLogger のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 既定値・ログ・ディレクトリについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveDefaultLogDir() As String
            Try
                If Directory.Exists("D:\PhotoTools") OrElse Directory.Exists("D:\") Then
                    Return Path.Combine("D:\PhotoTools", "data", "logs")
                End If
            Catch
            End Try
            Dim localAppData As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            If Not String.IsNullOrWhiteSpace(localAppData) Then
                Return Path.Combine(localAppData, "PhotoTools_Net", "logs")
            End If
            Return Path.Combine("D:\PhotoTools", "data", "logs")
        End Function

        ''' <summary>
        ''' 設定値を構成・適用する。
        ''' </summary>
        Public Shared Sub Configure(logDir As String,
                                    Optional retentionDays As Integer = 30,
                                    Optional runCleanup As Boolean = True)
            Dim normalizedDir As String = ""
            Dim effectiveDays As Integer = Math.Max(0, Math.Min(3650, retentionDays))
            Dim shouldScheduleCleanup As Boolean = False

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lockObj
                If Not String.IsNullOrWhiteSpace(logDir) Then
                    _logDir = logDir.Trim().TrimEnd("\"c)
                End If
                _retentionDays = effectiveDays
                normalizedDir = _logDir

                If runCleanup AndAlso effectiveDays > 0 AndAlso Not String.IsNullOrWhiteSpace(normalizedDir) Then
                    Dim cleanupKey As String = normalizedDir.ToLowerInvariant() & "|" & DateTime.Now.ToString("yyyyMMdd")
                    If Not String.Equals(_lastCleanupKey, cleanupKey, StringComparison.Ordinal) Then
                        _lastCleanupKey = cleanupKey
                        shouldScheduleCleanup = True
                    End If
                End If
            End SyncLock

            If shouldScheduleCleanup Then
                Dim dirCopy As String = normalizedDir
                Dim daysCopy As Integer = effectiveDays
                Task.Run(Sub()
                             Try
                                 Dim removed As Integer = CleanupOldLogs(daysCopy, dirCopy)
                                 If removed > 0 Then
                                     Write("AppLogger", String.Format("古いログファイルを自動削除しました: {0}件 (保持期間={1}日)", removed, daysCopy), "INFO")
                                 End If
                             Catch
                             End Try
                         End Sub)
            End If
        End Sub

        ''' <summary>
        ''' ログ・ディレクトリについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetLogDirectory() As String
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lockObj
                Return _logDir
            End SyncLock
        End Function

        ''' <summary>
        ''' 保持期間・Daysについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetRetentionDays() As Integer
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lockObj
                Return _retentionDays
            End SyncLock
        End Function

        Public Shared ReadOnly Property LastDebugErrorFilePath As String
            Get
                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _lockObj
                    Return _lastDebugErrorFilePath
                End SyncLock
            End Get
        End Property

        ''' <summary>
        ''' 外部プロセス・ログ・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetProcessLogFilePath(Optional targetDate As DateTime? = Nothing) As String
            Dim dt As DateTime = If(targetDate.HasValue, targetDate.Value, DateTime.Now)
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lockObj
                Return Path.Combine(_logDir, "process_" & dt.ToString("yyyyMMdd") & ".log")
            End SyncLock
        End Function

        ''' <summary>
        ''' エラー・ログ・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetErrorLogFilePath(Optional targetDate As DateTime? = Nothing) As String
            Dim dt As DateTime = If(targetDate.HasValue, targetDate.Value, DateTime.Now)
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _lockObj
                Return Path.Combine(_logDir, "error_" & dt.ToString("yyyyMMdd") & ".log")
            End SyncLock
        End Function

        ''' <summary>
        ''' 現在選択中・ログ・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetCurrentLogFilePath() As String
            Return GetProcessLogFilePath()
        End Function

        ''' <summary>
        ''' Line・UTF-8・Bom・Newについて末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendLineUtf8BomIfNew(filePath As String, text As String)
            Dim parentDir As String = Path.GetDirectoryName(filePath)
            If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Not Directory.Exists(parentDir) Then
                Directory.CreateDirectory(parentDir)
            End If
            Dim isNew As Boolean = Not File.Exists(filePath)
            Dim enc As Encoding = If(isNew, EncodingHelper.Utf8Bom, EncodingHelper.Utf8NoBom)
            File.AppendAllText(filePath, text, enc)
        End Sub

        ''' <summary>
        ''' データを書き出す。
        ''' </summary>
        Public Shared Sub Write(moduleName As String, message As String, Optional level As String = "INFO")
            Try
                Dim lvl As String = If(String.IsNullOrWhiteSpace(level), "INFO", level.Trim().ToUpperInvariant())
                Dim modName As String = If(String.IsNullOrWhiteSpace(moduleName), "System", moduleName.Trim())
                Dim msg As String = If(message, "")
                Dim nowDt As DateTime = DateTime.Now
                Dim line As String = String.Format("[{0:yyyy/MM/dd HH:mm:ss.fff}] [{1}] [{2}] {3}{4}",
                                                   nowDt, lvl, modName, msg, ControlChars.CrLf)

                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _lockObj
                    If Not Directory.Exists(_logDir) Then
                        Directory.CreateDirectory(_logDir)
                    End If
                    Dim processPath As String = Path.Combine(_logDir, "process_" & nowDt.ToString("yyyyMMdd") & ".log")
                    AppendLineUtf8BomIfNew(processPath, line)
                    If String.Equals(lvl, "ERROR", StringComparison.OrdinalIgnoreCase) Then
                        Dim errPath As String = Path.Combine(_logDir, "error_" & nowDt.ToString("yyyyMMdd") & ".log")
                        AppendLineUtf8BomIfNew(errPath, line)
                    End If
                End SyncLock
            Catch
                ' ログ出力自体でアプリの主処理を落とさない
            End Try
        End Sub

        ''' <summary>
        ''' Warnについてデータを書き出す。
        ''' </summary>
        Public Shared Sub WriteWarn(moduleName As String, message As String)
            Write(moduleName, message, "WARN")
        End Sub

        ''' <summary>
        ''' アプリ・バージョン・Displayについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetAppVersionDisplay() As String
            Try
                Dim entry As Assembly = Assembly.GetEntryAssembly()
                If entry IsNot Nothing Then
                    Dim nm As AssemblyName = entry.GetName()
                    If nm IsNot Nothing Then
                        Dim v As String = ""
                        If nm.Version IsNot Nothing Then
                            v = String.Format("{0}.{1}.{2}.{3}",
                                              Math.Max(0, nm.Version.Major),
                                              Math.Max(0, nm.Version.Minor),
                                              Math.Max(0, nm.Version.Build),
                                              Math.Max(0, nm.Version.Revision))
                        End If
                        Return nm.Name & If(String.IsNullOrEmpty(v), "", " v" & v)
                    End If
                End If
            Catch
            End Try
            Return "PhotoTools.Net"
        End Function

        ''' <summary>
        ''' デバッグ・Dumpについてデータを書き出す。
        ''' </summary>
        Private Shared Function WriteDebugDumpInternal(moduleName As String,
                                                       context As String,
                                                       ex As Exception,
                                                       nowDt As DateTime) As String
            Try
                Dim targetDir As String
                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _lockObj
                    targetDir = _logDir
                End SyncLock

                Dim stamp As String = nowDt.ToString("yyyyMMdd_HHmmss_fff")
                Dim reportText As String = BuildDebugDumpContent(moduleName, context, ex, nowDt, targetDir)

                Dim writtenPath As String = ""
                Try
                    If Not Directory.Exists(targetDir) Then
                        Directory.CreateDirectory(targetDir)
                    End If
                    Dim candidate As String = Path.Combine(targetDir, "debug_error_" & stamp & ".log")
                    Dim seq As Integer = 1
                    While File.Exists(candidate)
                        candidate = Path.Combine(targetDir, String.Format("debug_error_{0}_{1}.log", stamp, seq))
                        seq += 1
                    End While
                    EncodingHelper.WriteAllTextUtf8BomCrlf(candidate, reportText)
                    If File.Exists(candidate) Then writtenPath = candidate
                Catch
                    writtenPath = ""
                End Try

                If String.IsNullOrWhiteSpace(writtenPath) Then
                    Dim tempDir As String = Path.Combine(Path.GetTempPath(), "PhotoTools_logs")
                    Directory.CreateDirectory(tempDir)
                    Dim tempPath As String = Path.Combine(tempDir, "debug_error_" & stamp & ".log")
                    EncodingHelper.WriteAllTextUtf8BomCrlf(tempPath, reportText)
                    If File.Exists(tempPath) Then writtenPath = tempPath
                End If

                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _lockObj
                    _lastDebugErrorFilePath = writtenPath
                End SyncLock
                Return writtenPath
            Catch
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' デバッグ・Dump・Contentについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildDebugDumpContent(moduleName As String,
                                                      context As String,
                                                      ex As Exception,
                                                      nowDt As DateTime,
                                                      logDir As String) As String
            Dim sb As New StringBuilder()
            sb.AppendLine("======================================================================")
            sb.AppendLine("PhotoTools Error Debug Report (.NET)")
            sb.AppendLine("======================================================================")
            sb.AppendLine("Timestamp   : " & nowDt.ToString("yyyy/MM/dd HH:mm:ss.fff"))
            sb.AppendLine("Application : " & GetAppVersionDisplay())
            sb.AppendLine("Runtime     : " & RuntimeInformation.FrameworkDescription)
            sb.AppendLine("OS          : " & Environment.OSVersion.VersionString)
            sb.AppendLine("PID         : " & Process.GetCurrentProcess().Id.ToString())
            sb.AppendLine("Module      : " & If(String.IsNullOrWhiteSpace(moduleName), "System", moduleName))
            If Not String.IsNullOrWhiteSpace(context) Then
                sb.AppendLine("Context     : " & context)
            End If
            sb.AppendLine("LogDir      : " & logDir)
            sb.AppendLine()

            If ex IsNot Nothing Then
                sb.AppendLine("[Exception]")
                sb.AppendLine("  ExceptionType : " & ex.GetType().FullName)
                sb.AppendLine("  ExceptionMsg  : " & ex.Message)
                sb.AppendLine(String.Format("  HResult       : 0x{0:X8}", ex.HResult))
                If Not String.IsNullOrWhiteSpace(ex.Source) Then
                    sb.AppendLine("  Source        : " & ex.Source)
                End If
                If Not String.IsNullOrWhiteSpace(ex.StackTrace) Then
                    sb.AppendLine()
                    sb.AppendLine("[StackTrace]")
                    sb.AppendLine(ex.StackTrace)
                End If

                Dim inner As Exception = ex.InnerException
                Dim depth As Integer = 1
                While inner IsNot Nothing
                    sb.AppendLine()
                    sb.AppendLine(String.Format("[InnerException #{0}]", depth))
                    sb.AppendLine("  Type    : " & inner.GetType().FullName)
                    sb.AppendLine("  Message : " & inner.Message)
                    sb.AppendLine(String.Format("  HResult : 0x{0:X8}", inner.HResult))
                    If Not String.IsNullOrWhiteSpace(inner.StackTrace) Then
                        sb.AppendLine(inner.StackTrace)
                    End If
                    inner = inner.InnerException
                    depth += 1
                End While
            End If
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' エラーについてデータを書き出す。
        ''' </summary>
        Public Shared Function WriteError(moduleName As String, ex As Exception, Optional context As String = "") As String
            If ex Is Nothing Then Return ""
            Dim nowDt As DateTime = DateTime.Now
            Dim debugPath As String = WriteDebugDumpInternal(moduleName, context, ex, nowDt)
            Dim headerMsg As String = If(String.IsNullOrWhiteSpace(context), ex.Message, context & " : " & ex.Message)
            Dim body As New StringBuilder()
            body.AppendLine(headerMsg)
            body.AppendLine("  例外: " & ex.GetType().FullName & " — " & ex.Message)
            If Not String.IsNullOrWhiteSpace(debugPath) Then
                body.AppendLine("  デバッグファイル: " & debugPath)
            End If
            body.Append(ex.ToString())
            Write(moduleName, body.ToString(), "ERROR")
            Return debugPath
        End Function

        ''' <summary>
        ''' Exception・サマリーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatExceptionSummary(ex As Exception) As String
            If ex Is Nothing Then Return "不明なエラーが発生しました。"
            Dim sb As New StringBuilder()
            sb.AppendLine("予期しないエラーが発生しました。")
            sb.AppendLine()
            sb.AppendLine("種類: " & ex.GetType().FullName)
            sb.AppendLine("内容: " & ex.Message)

            Dim stack As String = If(ex.StackTrace, "")
            If Not String.IsNullOrWhiteSpace(stack) Then
                Dim lines As String() = stack.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                If lines.Length > 0 Then
                    sb.AppendLine()
                    sb.AppendLine("発生箇所:")
                    Dim takeCount As Integer = Math.Min(4, lines.Length)
                    For i As Integer = 0 To takeCount - 1
                        sb.AppendLine(lines(i).Trim())
                    Next
                End If
            End If

            sb.AppendLine()
            Dim dbg As String = LastDebugErrorFilePath
            sb.AppendLine("エラーログ: " & GetErrorLogFilePath())
            If Not String.IsNullOrWhiteSpace(dbg) Then
                sb.Append("詳細ダンプ: " & dbg)
            End If
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' Exception・Copy・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatExceptionCopyText(moduleName As String,
                                                       ex As Exception,
                                                       Optional context As String = "",
                                                       Optional debugFilePath As String = "") As String
            Dim sb As New StringBuilder()
            sb.AppendLine("===== PhotoTools エラー報告 =====")
            sb.AppendLine("発生日時: " & DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"))
            sb.AppendLine("アプリ  : " & GetAppVersionDisplay())
            sb.AppendLine("環境    : " & RuntimeInformation.FrameworkDescription & " / " & Environment.OSVersion.VersionString)
            sb.AppendLine("箇所    : " & If(String.IsNullOrWhiteSpace(moduleName), "System", moduleName) & If(String.IsNullOrWhiteSpace(context), "", " (" & context & ")"))
            Dim dbg As String = If(String.IsNullOrWhiteSpace(debugFilePath), LastDebugErrorFilePath, debugFilePath)
            If Not String.IsNullOrWhiteSpace(dbg) Then
                sb.AppendLine("詳細ログ: " & dbg)
            End If
            sb.AppendLine("エラーログ: " & GetErrorLogFilePath())
            sb.AppendLine()
            If ex IsNot Nothing Then
                sb.AppendLine("例外種類: " & ex.GetType().FullName)
                sb.AppendLine("メッセージ: " & ex.Message)
                sb.AppendLine()
                sb.AppendLine("[詳細スタックトレース]")
                sb.AppendLine(ex.ToString())
            Else
                sb.AppendLine("メッセージ: 不明なエラーが発生しました。")
            End If
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' Today・エラー・件数について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetTodayErrorCount() As Integer
            Try
                Dim errFile As String = GetErrorLogFilePath()
                If Not File.Exists(errFile) Then Return 0
                Dim count As Integer = 0
                Using fs As New FileStream(errFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Using sr As New StreamReader(fs, Encoding.UTF8, True)
                        While Not sr.EndOfStream
                            Dim ln As String = sr.ReadLine()
                            If ln IsNot Nothing AndAlso ln.Contains("] [ERROR] [") Then
                                count += 1
                            End If
                        End While
                    End Using
                End Using
                Return count
            Catch
                Return 0
            End Try
        End Function

        ''' <summary>
        ''' Recent・ログ・ファイル群について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetRecentLogFiles(Optional maxCount As Integer = 80) As List(Of String)
            Dim result As New List(Of String)()
            Try
                Dim dir As String = GetLogDirectory()
                If String.IsNullOrWhiteSpace(dir) OrElse Not Directory.Exists(dir) Then Return result
                Dim files As List(Of FileInfo) = Directory.EnumerateFiles(dir, "*.log", SearchOption.TopDirectoryOnly).
                    Select(Function(p) New FileInfo(p)).
                    OrderByDescending(Function(fi) fi.LastWriteTimeUtc).
                    Take(Math.Max(1, maxCount)).
                    ToList()
                For Each fi In files
                    result.Add(fi.FullName)
                Next
            Catch
            End Try
            Return result
        End Function

        ''' <summary>
        ''' ログ・ファイル・安全処理についてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadLogFileSafe(filePath As String, Optional maxChars As Integer = 250000) As String
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return ""
            Try
                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Using sr As New StreamReader(fs, Encoding.UTF8, True)
                        Dim text As String = sr.ReadToEnd()
                        If text.Length > maxChars Then
                            Return "...(先頭を省略しました / 末尾 " & maxChars.ToString("N0") & " 文字を表示)..." &
                                   ControlChars.CrLf & ControlChars.CrLf &
                                   text.Substring(text.Length - maxChars)
                        End If
                        Return text
                    End Using
                End Using
            Catch ex As Exception
                Return "ログファイルの読み込みに失敗しました: " & ex.Message
            End Try
        End Function

        ''' <summary>
        ''' 保持日数を超えたログファイルを自動削除する（対象: process_*.log / error_*.log / debug_error_*.log / phototools_net_*.log）。
        ''' retentionDays &lt;= 0 の場合は削除を行わない。
        ''' </summary>
        Public Shared Function CleanupOldLogs(retentionDays As Integer,
                                              Optional targetDir As String = "",
                                              Optional referenceUtc As DateTime? = Nothing) As Integer
            If retentionDays <= 0 Then Return 0
            Dim dir As String = If(String.IsNullOrWhiteSpace(targetDir), GetLogDirectory(), targetDir)
            If String.IsNullOrWhiteSpace(dir) OrElse Not Directory.Exists(dir) Then Return 0

            Dim refUtc As DateTime = If(referenceUtc.HasValue, referenceUtc.Value, DateTime.UtcNow)
            Dim cutoffUtc As DateTime = refUtc.AddDays(-retentionDays)
            Dim patterns As String() = {"process_*.log", "error_*.log", "debug_error_*.log", "phototools_net_*.log"}
            Dim deletedCount As Integer = 0

            For Each pat In patterns
                Try
                    For Each filePath In Directory.EnumerateFiles(dir, pat, SearchOption.TopDirectoryOnly)
                        Try
                            Dim fi As New FileInfo(filePath)
                            If fi.LastWriteTimeUtc < cutoffUtc Then
                                fi.Delete()
                                deletedCount += 1
                            End If
                        Catch
                        End Try
                    Next
                Catch
                End Try
            Next

            Return deletedCount
        End Function
    End Class

End Namespace
