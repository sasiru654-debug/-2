Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GigaFileService.vb
'   ギガファイル便サーバーへの接続・ZIP自動圧縮（大容量分割対応）・進捗付きアップロード・URL/削除キー抽出を行う通信サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.IO.Compression
Imports System.Net
Imports System.Net.Http
Imports System.Text
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' ギガファイル便 自動命名ZIP生成・アップロード・写真情報.txt＆台帳自動記録サービス
    ''' </summary>
    Public NotInheritable Class GigaFileService
        ''' <summary>
        ''' 静的ユーティリティクラス GigaFileService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 自動・ZIP書庫・ファイル・名称について必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function BuildAutoZipFileName(targetPath As String) As String
            If String.IsNullOrWhiteSpace(targetPath) Then Return "PhotoArchive.zip"
            If Directory.Exists(targetPath) Then
                Dim doc As PhotoInfoDocument = PhotoInfoService.Read(targetPath)
                Return BuildAutoZipFileName(doc, targetPath)
            End If
            Dim parentDir As String = Path.GetDirectoryName(targetPath)
            If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Directory.Exists(parentDir) Then
                Dim txtPath As String = Path.Combine(parentDir, PhotoInfoService.PhotoInfoFileName)
                If File.Exists(txtPath) Then
                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(parentDir, txtPath)
                    Return BuildAutoZipFileName(doc, targetPath)
                End If
            End If
            Return SanitizeFileName(Path.GetFileNameWithoutExtension(targetPath)) & ".zip"
        End Function

        ''' <summary>
        ''' 自動・ZIP書庫・ファイル・名称について必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function BuildAutoZipFileName(doc As PhotoInfoDocument, Optional fallbackPath As String = "") As String
            Dim folderPath As String = ""
            If Not String.IsNullOrWhiteSpace(fallbackPath) Then
                If Directory.Exists(fallbackPath) Then
                    folderPath = fallbackPath.TrimEnd("\"c, "/"c)
                Else
                    Dim d As String = Path.GetDirectoryName(fallbackPath)
                    If Not String.IsNullOrWhiteSpace(d) Then folderPath = d.TrimEnd("\"c, "/"c)
                End If
            End If
            If String.IsNullOrWhiteSpace(folderPath) AndAlso doc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(doc.FolderPath) Then
                folderPath = doc.FolderPath.TrimEnd("\"c, "/"c)
            End If

            ' 1. 撮影日を yyyy_MM_dd に正規化（doc -> フォルダ階層 -> 当日）
            Dim dateStr As String = NormalizeShootDateForZip(If(doc IsNot Nothing, doc.ShootDate, ""))
            If String.IsNullOrWhiteSpace(dateStr) AndAlso Not String.IsNullOrWhiteSpace(folderPath) Then
                Dim probe As String = folderPath
                For i As Integer = 0 To 4
                    If String.IsNullOrWhiteSpace(probe) Then Exit For
                    Dim leaf As String = Path.GetFileName(probe)
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                    If dt.HasValue Then
                        dateStr = dt.Value.ToString("yyyy_MM_dd")
                        Exit For
                    End If
                    Dim p As String = Path.GetDirectoryName(probe)
                    If String.IsNullOrWhiteSpace(p) OrElse String.Equals(p, probe, StringComparison.OrdinalIgnoreCase) Then Exit For
                    probe = p
                Next
            End If
            If String.IsNullOrWhiteSpace(dateStr) Then
                dateStr = DateTime.Now.ToString("yyyy_MM_dd")
            End If

            ' 2. イベント・場所名（doc 優先、空欄なら scene.txt から自動補完）
            Dim eventName As String = If(doc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(doc.EventName), doc.EventName.Trim(), "")
            If String.IsNullOrWhiteSpace(eventName) AndAlso Not String.IsNullOrWhiteSpace(folderPath) Then
                Dim sc As SceneDocument = SceneService.ResolveForFolder(folderPath)
                If sc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                    eventName = sc.EventName.Trim()
                End If
            End If

            ' 3. 有効な名前を持つ被写体リストを抽出
            Dim namedPersons As New List(Of PersonEntry)()
            If doc IsNot Nothing AndAlso doc.Persons IsNot Nothing Then
                For Each p In doc.Persons
                    If p Is Nothing Then Continue For
                    Dim cleanNm As String = SanitizeZipSegment(PhotoInfoService.CleanModelName(p.Name))
                    If Not String.IsNullOrWhiteSpace(cleanNm) Then
                        namedPersons.Add(New PersonEntry() With {
                            .Name = cleanNm,
                            .CostumeOrChar = SanitizeZipSegment(p.CostumeOrChar)
                        })
                    End If
                Next
            End If

            ' 4. パーツ連結（1名: 日付_イベント名_モデル名_キャラ名 / 2名以上: 日付_イベント名_（モデル名1、モデル名2））
            Dim parts As New List(Of String)()
            Dim safeDate As String = SanitizeZipSegment(dateStr)
            If Not String.IsNullOrWhiteSpace(safeDate) Then parts.Add(safeDate)

            Dim safeEvent As String = SanitizeZipSegment(eventName)
            If Not String.IsNullOrWhiteSpace(safeEvent) Then parts.Add(safeEvent)

            If namedPersons.Count >= 2 Then
                Dim names As New List(Of String)()
                For Each np In namedPersons
                    names.Add(np.Name)
                Next
                parts.Add("（" & String.Join("、", names) & "）")
            ElseIf namedPersons.Count = 1 Then
                parts.Add(namedPersons(0).Name)
                If Not String.IsNullOrWhiteSpace(namedPersons(0).CostumeOrChar) Then
                    parts.Add(namedPersons(0).CostumeOrChar)
                End If
            ElseIf Not String.IsNullOrWhiteSpace(fallbackPath) Then
                If Directory.Exists(fallbackPath) Then
                    Dim leafClean As String = SanitizeZipSegment(Path.GetFileName(fallbackPath.TrimEnd("\"c, "/"c)))
                    If Not String.IsNullOrWhiteSpace(leafClean) AndAlso Not String.Equals(leafClean.Replace("-"c, "_"c), safeDate.Replace("-"c, "_"c), StringComparison.OrdinalIgnoreCase) Then
                        parts.Add(leafClean)
                    End If
                Else
                    Dim fileBase As String = SanitizeZipSegment(Path.GetFileNameWithoutExtension(fallbackPath))
                    If Not String.IsNullOrWhiteSpace(fileBase) Then parts.Add(fileBase)
                End If
            End If

            If parts.Count = 0 Then Return "PhotoArchive.zip"
            Return SanitizeFileName(String.Join("_", parts)) & ".zip"
        End Function

        ''' <summary>
        ''' Shoot・撮影日・ZIP書庫について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Private Shared Function NormalizeShootDateForZip(rawDate As String) As String
            If String.IsNullOrWhiteSpace(rawDate) Then Return String.Empty
            Dim s As String = rawDate.Trim()
            Dim m As Match = Regex.Match(s, "(\d{4})[-_./年](\d{1,2})[-_./月](\d{1,2})")
            If m.Success Then
                Dim mo As Integer
                Dim dy As Integer
                If Integer.TryParse(m.Groups(2).Value, mo) AndAlso Integer.TryParse(m.Groups(3).Value, dy) Then
                    Return String.Format("{0}_{1:00}_{2:00}", m.Groups(1).Value, mo, dy)
                End If
            End If
            Dim m8 As Match = Regex.Match(s, "(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)")
            If m8.Success Then
                Return String.Format("{0}_{1}_{2}", m8.Groups(1).Value, m8.Groups(2).Value, m8.Groups(3).Value)
            End If
            Return s.Replace("-"c, "_"c).Replace("/"c, "_"c).Replace("."c, "_"c)
        End Function

        ''' <summary>
        ''' ZIP書庫・Segmentについて禁止文字や不正文字を安全な文字列へ変換する。
        ''' </summary>
        Private Shared Function SanitizeZipSegment(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
            Dim invalidChars As Char() = Path.GetInvalidFileNameChars()
            Dim sb As New StringBuilder()
            For Each ch In raw.Trim()
                If Array.IndexOf(invalidChars, ch) >= 0 Then
                    sb.Append("_"c)
                Else
                    sb.Append(ch)
                End If
            Next
            Return sb.ToString().Trim()
        End Function

        ''' <summary>
        ''' 有効期限・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatExpiryText(retentionDays As Integer) As String
            Dim expiryDate As DateTime = DateTime.Now.AddDays(Math.Max(1, retentionDays))
            Return expiryDate.ToString("yyyy/MM/dd") & "まで"
        End Function

        ''' <summary>
        ''' ギガファイル便・進捗・写真情報（GigaFileProgressInfo）を表すクラス。
        ''' </summary>
        Public Class GigaFileProgressInfo
            Public Property Stage As String = ""
            Public Property StatusText As String = ""
            Public Property LogMessage As String = ""
            Public Property Percent As Integer = -1
            Public Property ProcessedFiles As Integer
            Public Property TotalFiles As Integer
            Public Property ProcessedBytes As Long
            Public Property TotalBytes As Long
            Public Property CurrentFileName As String = ""
        End Class

        ''' <summary>
        ''' バイト・サイズについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatByteSize(bytes As Long) As String
            If bytes >= 1024L * 1024L * 1024L Then
                Return String.Format("{0:N2} GB", bytes / (1024.0 * 1024.0 * 1024.0))
            ElseIf bytes >= 1024L * 1024L Then
                Return String.Format("{0:N2} MB", bytes / (1024.0 * 1024.0))
            ElseIf bytes >= 1024L Then
                Return String.Format("{0:N1} KB", bytes / 1024.0)
            End If
            Return bytes.ToString() & " B"
        End Function

        ''' <summary>
        ''' Elapsedについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatElapsed(ts As TimeSpan) As String
            If ts.TotalHours >= 1.0 Then
                Return String.Format("{0:00}:{1:00}:{2:00}", CInt(Math.Floor(ts.TotalHours)), ts.Minutes, ts.Seconds)
            End If
            Return String.Format("{0:00}:{1:00}", ts.Minutes, ts.Seconds)
        End Function

        ''' <summary>
        ''' ディレクトリ・ZIP書庫・進捗について新規に生成する。
        ''' </summary>
        Private Shared Sub CreateDirectoryZipWithProgress(sourceDir As String,
                                                          destZipPath As String,
                                                          displayZipName As String,
                                                          onProgress As Action(Of GigaFileProgressInfo),
                                                          ct As CancellationToken)
            Dim normalizedRoot As String = Path.GetFullPath(sourceDir).TrimEnd("\"c, "/"c)
            If onProgress IsNot Nothing Then
                onProgress(New GigaFileProgressInfo() With {
                    .Stage = "Scan",
                    .StatusText = "対象フォルダをスキャン中: " & displayZipName,
                    .Percent = -1
                })
            End If

            Dim fileEntries As New List(Of Tuple(Of String, String, Long))()
            Dim emptyDirs As New List(Of String)()
            Dim totalBytes As Long = 0

            Dim scanStack As New Stack(Of String)()
            scanStack.Push(normalizedRoot)
            While scanStack.Count > 0
                ct.ThrowIfCancellationRequested()
                Dim curDir As String = scanStack.Pop()
                Dim subDirs As String() = Array.Empty(Of String)()
                Dim files As String() = Array.Empty(Of String)()
                Try
                    subDirs = Directory.GetDirectories(curDir)
                    files = Directory.GetFiles(curDir)
                Catch
                    Continue While
                End Try
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase)
                Array.Sort(files, StringComparer.OrdinalIgnoreCase)

                If files.Length = 0 AndAlso subDirs.Length = 0 AndAlso Not String.Equals(curDir, normalizedRoot, StringComparison.OrdinalIgnoreCase) Then
                    Dim relEmpty As String = curDir.Substring(normalizedRoot.Length).TrimStart("\"c, "/"c).Replace("\"c, "/"c) & "/"
                    emptyDirs.Add(relEmpty)
                End If

                For Each fPath As String In files
                    ct.ThrowIfCancellationRequested()
                    If FolderInfoTipService.IsSystemMetadataFile(fPath) Then Continue For
                    Dim fLen As Long = 0
                    Try
                        fLen = New FileInfo(fPath).Length
                    Catch
                    End Try
                    Dim relPath As String = fPath.Substring(normalizedRoot.Length).TrimStart("\"c, "/"c).Replace("\"c, "/"c)
                    fileEntries.Add(Tuple.Create(fPath, relPath, fLen))
                    totalBytes += fLen
                Next

                For idx As Integer = subDirs.Length - 1 To 0 Step -1
                    scanStack.Push(subDirs(idx))
                Next
            End While

            Dim totalFiles As Integer = fileEntries.Count
            If onProgress IsNot Nothing Then
                onProgress(New GigaFileProgressInfo() With {
                    .Stage = "Zip",
                    .StatusText = String.Format("ZIP作成開始: 0/{0} 件 (0%) | 0 B / {1}", totalFiles, FormatByteSize(totalBytes)),
                    .LogMessage = String.Format("ZIPファイルを作成中: {0}（対象 {1}ファイル / 合計 {2}）", displayZipName, totalFiles, FormatByteSize(totalBytes)),
                    .Percent = 0,
                    .ProcessedFiles = 0,
                    .TotalFiles = totalFiles,
                    .ProcessedBytes = 0,
                    .TotalBytes = totalBytes
                })
            End If

            If File.Exists(destZipPath) Then
                File.Delete(destZipPath)
            End If

            Dim sw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
            Dim processedBytes As Long = 0
            Dim processedFiles As Integer = 0
            Dim lastUiMs As Long = -1000
            Dim lastLogBucket As Integer = 0
            Dim buffer As Byte() = New Byte(262143) {} ' 256 KB

            Using fs As New FileStream(destZipPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None)
                Using archive As New ZipArchive(fs, ZipArchiveMode.Create, False, Encoding.UTF8)
                    For Each emp As String In emptyDirs
                        ct.ThrowIfCancellationRequested()
                        archive.CreateEntry(emp)
                    Next

                    For i As Integer = 0 To totalFiles - 1
                        ct.ThrowIfCancellationRequested()
                        Dim item As Tuple(Of String, String, Long) = fileEntries(i)
                        Dim srcPath As String = item.Item1
                        Dim entryName As String = item.Item2
                        Dim shortName As String = Path.GetFileName(srcPath)

                        Dim entry As ZipArchiveEntry = archive.CreateEntry(entryName, CompressionLevel.Optimal)
                        Try
                            entry.LastWriteTime = File.GetLastWriteTime(srcPath)
                        Catch
                        End Try

                        Using entryStream As Stream = entry.Open()
                            Using srcStream As New FileStream(srcPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                                While True
                                    ct.ThrowIfCancellationRequested()
                                    Dim readCount As Integer = srcStream.Read(buffer, 0, buffer.Length)
                                    If readCount <= 0 Then Exit While
                                    entryStream.Write(buffer, 0, readCount)
                                    processedBytes += readCount

                                    Dim nowMs As Long = sw.ElapsedMilliseconds
                                    If nowMs - lastUiMs >= 90 Then
                                        lastUiMs = nowMs
                                        Dim pct As Integer = If(totalBytes > 0, CInt(Math.Min(99, (processedBytes * 100L) \ totalBytes)), CInt(((i + 1) * 100) \ Math.Max(1, totalFiles)))
                                        Dim speedStr As String = If(sw.Elapsed.TotalSeconds >= 0.3, String.Format("{0:N1} MB/s", (processedBytes / (1024.0 * 1024.0)) / sw.Elapsed.TotalSeconds), "-- MB/s")
                                        Dim statusLine As String = String.Format("ZIP作成中: {0}/{1} 件 ({2}%) | {3} / {4} ({5}) | 経過 {6} | {7}",
                                                                                 i + 1, totalFiles, pct,
                                                                                 FormatByteSize(processedBytes), FormatByteSize(totalBytes),
                                                                                 speedStr, FormatElapsed(sw.Elapsed), shortName)
                                        Dim logLine As String = ""
                                        Dim bucket As Integer = pct \ 20
                                        If bucket > lastLogBucket AndAlso bucket >= 1 AndAlso bucket <= 4 Then
                                            lastLogBucket = bucket
                                            logLine = String.Format("ZIP圧縮進捗: {0}%（{1}/{2}件 / {3} / {4} / 経過 {5}）",
                                                                    pct, i + 1, totalFiles,
                                                                    FormatByteSize(processedBytes), FormatByteSize(totalBytes),
                                                                    FormatElapsed(sw.Elapsed))
                                        End If
                                        If onProgress IsNot Nothing Then
                                            onProgress(New GigaFileProgressInfo() With {
                                                .Stage = "Zip",
                                                .StatusText = statusLine,
                                                .LogMessage = logLine,
                                                .Percent = pct,
                                                .ProcessedFiles = i + 1,
                                                .TotalFiles = totalFiles,
                                                .ProcessedBytes = processedBytes,
                                                .TotalBytes = totalBytes,
                                                .CurrentFileName = shortName
                                            })
                                        End If
                                    End If
                                End While
                            End Using
                        End Using

                        processedFiles = i + 1
                        Dim afterMs As Long = sw.ElapsedMilliseconds
                        If afterMs - lastUiMs >= 90 OrElse processedFiles = totalFiles Then
                            lastUiMs = afterMs
                            Dim pctDone As Integer = If(totalBytes > 0, CInt(Math.Min(100, (processedBytes * 100L) \ totalBytes)), CInt((processedFiles * 100) \ Math.Max(1, totalFiles)))
                            Dim speedStr As String = If(sw.Elapsed.TotalSeconds >= 0.3, String.Format("{0:N1} MB/s", (processedBytes / (1024.0 * 1024.0)) / sw.Elapsed.TotalSeconds), "-- MB/s")
                            If onProgress IsNot Nothing Then
                                onProgress(New GigaFileProgressInfo() With {
                                    .Stage = "Zip",
                                    .StatusText = String.Format("ZIP作成中: {0}/{1} 件 ({2}%) | {3} / {4} ({5}) | 経過 {6} | {7}",
                                                                processedFiles, totalFiles, pctDone,
                                                                FormatByteSize(processedBytes), FormatByteSize(totalBytes),
                                                                speedStr, FormatElapsed(sw.Elapsed), shortName),
                                    .Percent = pctDone,
                                    .ProcessedFiles = processedFiles,
                                    .TotalFiles = totalFiles,
                                    .ProcessedBytes = processedBytes,
                                    .TotalBytes = totalBytes,
                                    .CurrentFileName = shortName
                                })
                            End If
                        End If
                    Next
                End Using
            End Using

            sw.Stop()
            Dim finalZipBytes As Long = 0
            Try
                finalZipBytes = New FileInfo(destZipPath).Length
            Catch
            End Try

            If onProgress IsNot Nothing Then
                Dim summary As String = String.Format("ZIP作成完了: {0}（{1}ファイル / 元 {2} → ZIP {3} / 所要 {4}）",
                                                      displayZipName, totalFiles,
                                                      FormatByteSize(totalBytes), FormatByteSize(finalZipBytes),
                                                      FormatElapsed(sw.Elapsed))
                onProgress(New GigaFileProgressInfo() With {
                    .Stage = "ZipDone",
                    .StatusText = summary,
                    .LogMessage = summary,
                    .Percent = 100,
                    .ProcessedFiles = totalFiles,
                    .TotalFiles = totalFiles,
                    .ProcessedBytes = totalBytes,
                    .TotalBytes = totalBytes
                })
            End If
        End Sub

        ''' <summary>
        ''' パスについて非同期でファイルをアップロードする。
        ''' </summary>
        Public Shared Function UploadPathAsync(targetPath As String, customZipName As String, retentionDays As Integer, dlPassword As String, onProgress As Action(Of String), ct As CancellationToken) As Task(Of GigaFileUploadResult)
            Dim adapter As Action(Of GigaFileProgressInfo) = Nothing
            If onProgress IsNot Nothing Then
                adapter = Sub(info As GigaFileProgressInfo)
                              If info IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(info.LogMessage) Then
                                  onProgress(info.LogMessage)
                              End If
                          End Sub
            End If
            Return UploadPathDetailedAsync(targetPath, customZipName, retentionDays, dlPassword, adapter, ct)
        End Function

        ''' <summary>
        ''' パス・Detailedについて非同期でファイルをアップロードする。
        ''' </summary>
        Public Shared Async Function UploadPathDetailedAsync(targetPath As String, customZipName As String, retentionDays As Integer, dlPassword As String, onProgress As Action(Of GigaFileProgressInfo), ct As CancellationToken) As Task(Of GigaFileUploadResult)
            Dim res As New GigaFileUploadResult() With {
                .Password = If(dlPassword, "").Trim(),
                .ExpiryText = FormatExpiryText(retentionDays)
            }

            Dim tempZip As String = ""
            Try
                Dim fileToUpload As String = targetPath
                Dim displayZipName As String = If(String.IsNullOrWhiteSpace(customZipName), BuildAutoZipFileName(targetPath), SanitizeFileName(customZipName))
                If Not displayZipName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) AndAlso Directory.Exists(targetPath) Then
                    displayZipName &= ".zip"
                End If
                res.ZipFileName = displayZipName

                If Directory.Exists(targetPath) Then
                    tempZip = Path.Combine(Path.GetTempPath(), "pt_giga_" & Guid.NewGuid().ToString("N") & "_" & displayZipName)
                    ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                    Await Task.Run(Sub()
                                       CreateDirectoryZipWithProgress(targetPath, tempZip, displayZipName, onProgress, ct)
                                   End Sub, ct).ConfigureAwait(False)
                    fileToUpload = tempZip
                End If

                Dim uploadSizeBytes As Long = 0
                Try
                    uploadSizeBytes = New FileInfo(fileToUpload).Length
                Catch
                End Try
                If uploadSizeBytes <= 0 Then
                    res.ErrorMessage = "ファイルサイズが 0 バイトのためアップロードできません: " & displayZipName
                    Return res
                End If

                If onProgress IsNot Nothing Then
                    onProgress(New GigaFileProgressInfo() With {
                        .Stage = "Connect",
                        .StatusText = "ギガファイル便サーバーを取得中...",
                        .LogMessage = "ギガファイル便サーバーを取得中...",
                        .Percent = -1
                    })
                End If

                Const browserUa As String = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
                Dim cookies As New CookieContainer()
                Using handler As New HttpClientHandler() With {
                    .UseCookies = True,
                    .CookieContainer = cookies,
                    .AllowAutoRedirect = True
                }
                    Using client As New HttpClient(handler) With {.Timeout = TimeSpan.FromMinutes(30)}
                        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", browserUa)

                        Dim topHtml As String = Await client.GetStringAsync("https://gigafile.nu/", ct).ConfigureAwait(False)
                        Dim srvMatch As Match = Regex.Match(topHtml, "var\s+server\s*=\s*""([^""]+)""")
                        If Not srvMatch.Success Then
                            srvMatch = Regex.Match(topHtml, "([0-9]+\.gigafile\.nu)")
                        End If
                        Dim serverHost As String = If(srvMatch.Success, srvMatch.Groups(1).Value.Trim(), "51.gigafile.nu")

                        ' サブドメイン側のセッションCookie確立
                        Try
                            Await client.GetStringAsync("https://" & serverHost & "/", ct).ConfigureAwait(False)
                        Catch
                        End Try

                        Dim uploadEndpoint As String = "https://" & serverHost & "/upload_chunk.php"
                        Const chunkSize As Integer = 50 * 1024 * 1024 ' 50 MB チャンク（2GB超ZIP対応）
                        Dim totalChunks As Integer = CInt((uploadSizeBytes + chunkSize - 1L) \ chunkSize)
                        Dim uploadId As String = Guid.NewGuid().ToString("N")
                        Dim safeFieldName As String = Regex.Replace(displayZipName, "[""\r\n;]", "_")

                        Dim startUpMsg As String = String.Format("アップロード開始: {0}（合計 {1} / {2}チャンク）", displayZipName, FormatByteSize(uploadSizeBytes), totalChunks)
                        If onProgress IsNot Nothing Then
                            onProgress(New GigaFileProgressInfo() With {
                                .Stage = "Upload",
                                .StatusText = startUpMsg,
                                .LogMessage = startUpMsg,
                                .Percent = 0
                            })
                        End If

                        Dim uploadSw As System.Diagnostics.Stopwatch = System.Diagnostics.Stopwatch.StartNew()
                        Dim sentBytes As Long = 0
                        Dim chunkBuf As Byte() = New Byte(chunkSize - 1) {}
                        Dim lastUpLogBucket As Integer = 0

                        Using fs As New FileStream(fileToUpload, FileMode.Open, FileAccess.Read, FileShare.Read)
                            For chunkIdx As Integer = 0 To totalChunks - 1
                                ct.ThrowIfCancellationRequested()

                                Dim remaining As Long = uploadSizeBytes - sentBytes
                                Dim toRead As Integer = CInt(Math.Min(CLng(chunkSize), remaining))
                                Dim bytesRead As Integer = 0
                                While bytesRead < toRead
                                    Dim n As Integer = Await fs.ReadAsync(chunkBuf, bytesRead, toRead - bytesRead, ct).ConfigureAwait(False)
                                    If n <= 0 Then Exit While
                                    bytesRead += n
                                End While
                                If bytesRead <= 0 Then Exit For

                                Dim pctBefore As Integer = CInt((sentBytes * 100L) \ Math.Max(1L, uploadSizeBytes))
                                Dim speedBefore As String = If(uploadSw.Elapsed.TotalSeconds >= 0.5 AndAlso sentBytes > 0,
                                                               String.Format("{0:N1} MB/s", (sentBytes / (1024.0 * 1024.0)) / uploadSw.Elapsed.TotalSeconds),
                                                               "-- MB/s")
                                If onProgress IsNot Nothing Then
                                    onProgress(New GigaFileProgressInfo() With {
                                        .Stage = "Upload",
                                        .StatusText = String.Format("アップロード中: チャンク {0}/{1} ({2}%) | {3} / {4} ({5}) | 経過 {6}",
                                                                    chunkIdx + 1, totalChunks, pctBefore,
                                                                    FormatByteSize(sentBytes), FormatByteSize(uploadSizeBytes),
                                                                    speedBefore, FormatElapsed(uploadSw.Elapsed)),
                                        .Percent = pctBefore
                                    })
                                End If

                                Using form As New MultipartFormDataContent()
                                    form.Add(New StringContent(uploadId), "id")
                                    form.Add(New StringContent(safeFieldName), "name")
                                    form.Add(New StringContent(chunkIdx.ToString()), "chunk")
                                    form.Add(New StringContent(totalChunks.ToString()), "chunks")
                                    form.Add(New StringContent(retentionDays.ToString()), "lifetime")

                                    Dim fileContent As New ByteArrayContent(chunkBuf, 0, bytesRead)
                                    form.Add(fileContent, "file", safeFieldName)

                                    Using req As New HttpRequestMessage(HttpMethod.Post, uploadEndpoint)
                                        req.Content = form
                                        req.Headers.TryAddWithoutValidation("Referer", "https://" & serverHost & "/")
                                        req.Headers.TryAddWithoutValidation("Origin", "https://" & serverHost)

                                        Using resp As HttpResponseMessage = Await client.SendAsync(req, ct).ConfigureAwait(False)
                                            Dim body As String = Await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                                            If Not resp.IsSuccessStatusCode Then
                                                res.ErrorMessage = String.Format("アップロードに失敗しました (チャンク {0}/{1}): HTTP {2}", chunkIdx + 1, totalChunks, CInt(resp.StatusCode))
                                                Return res
                                            End If

                                            If String.IsNullOrWhiteSpace(body) Then
                                                res.ErrorMessage = String.Format("チャンク {0}/{1} のサーバー応答が空でした。", chunkIdx + 1, totalChunks)
                                                Return res
                                            End If

                                            Try
                                                Using doc As JsonDocument = JsonDocument.Parse(body)
                                                    Dim root As JsonElement = doc.RootElement
                                                    Dim statusEl As JsonElement
                                                    If root.TryGetProperty("status", statusEl) Then
                                                        If statusEl.ValueKind = JsonValueKind.Number AndAlso statusEl.GetInt32() <> 0 Then
                                                            res.ErrorMessage = String.Format("サーバーエラー (status={0}): {1}", statusEl.GetInt32(), body)
                                                            Return res
                                                        ElseIf statusEl.ValueKind = JsonValueKind.String AndAlso Not String.Equals(statusEl.GetString(), "0", StringComparison.Ordinal) Then
                                                            res.ErrorMessage = String.Format("サーバーエラー (status={0}): {1}", statusEl.GetString(), body)
                                                            Return res
                                                        End If
                                                    End If
                                                    If chunkIdx = totalChunks - 1 Then
                                                        Dim urlEl As JsonElement
                                                        Dim delEl As JsonElement
                                                        If root.TryGetProperty("url", urlEl) Then res.DownloadUrl = If(urlEl.GetString(), "").Trim()
                                                        If root.TryGetProperty("delkey", delEl) Then res.DeleteKey = If(delEl.GetString(), "").Trim()
                                                    End If
                                                End Using
                                            Catch exJson As JsonException
                                                Dim snippet As String = If(body.Length > 200, body.Substring(0, 200), body)
                                                res.ErrorMessage = String.Format("チャンク {0}/{1} の応答JSON解析に失敗しました: {2}", chunkIdx + 1, totalChunks, snippet)
                                                Return res
                                            End Try
                                        End Using
                                    End Using
                                End Using

                                sentBytes += bytesRead
                                Dim pctAfter As Integer = CInt(Math.Min(100L, (sentBytes * 100L) \ Math.Max(1L, uploadSizeBytes)))
                                Dim speedAfter As String = If(uploadSw.Elapsed.TotalSeconds >= 0.3,
                                                              String.Format("{0:N1} MB/s", (sentBytes / (1024.0 * 1024.0)) / uploadSw.Elapsed.TotalSeconds),
                                                              "-- MB/s")
                                Dim upLog As String = ""
                                Dim upBucket As Integer = pctAfter \ 20
                                If (upBucket > lastUpLogBucket AndAlso upBucket >= 1 AndAlso upBucket <= 4) OrElse chunkIdx = totalChunks - 1 Then
                                    lastUpLogBucket = Math.Max(lastUpLogBucket, upBucket)
                                    upLog = String.Format("アップロード進捗: {0}%（チャンク {1}/{2} / {3} / {4} / {5} / 経過 {6}）",
                                                          pctAfter, chunkIdx + 1, totalChunks,
                                                          FormatByteSize(sentBytes), FormatByteSize(uploadSizeBytes),
                                                          speedAfter, FormatElapsed(uploadSw.Elapsed))
                                End If
                                If onProgress IsNot Nothing Then
                                    onProgress(New GigaFileProgressInfo() With {
                                        .Stage = "Upload",
                                        .StatusText = String.Format("アップロード中: チャンク {0}/{1} ({2}%) | {3} / {4} ({5}) | 経過 {6}",
                                                                    chunkIdx + 1, totalChunks, pctAfter,
                                                                    FormatByteSize(sentBytes), FormatByteSize(uploadSizeBytes),
                                                                    speedAfter, FormatElapsed(uploadSw.Elapsed)),
                                        .LogMessage = upLog,
                                        .Percent = pctAfter
                                    })
                                End If
                            Next
                        End Using

                        ' パスワード設定が指定されていれば適用リクエスト（set_password.php POST）
                        If Not String.IsNullOrWhiteSpace(res.DownloadUrl) AndAlso Not String.IsNullOrWhiteSpace(res.Password) Then
                            Try
                                If onProgress IsNot Nothing Then
                                    onProgress(New GigaFileProgressInfo() With {
                                        .Stage = "Password",
                                        .StatusText = "DLパスワードを設定中...",
                                        .Percent = -1
                                    })
                                End If
                                Dim urlParts As String() = res.DownloadUrl.TrimEnd("/"c).Split("/"c)
                                Dim fileId As String = urlParts(urlParts.Length - 1)
                                Dim setPassUrl As String = "https://" & serverHost & "/set_password.php"
                                Using passReq As New HttpRequestMessage(HttpMethod.Post, setPassUrl)
                                    passReq.Headers.TryAddWithoutValidation("Referer", "https://" & serverHost & "/")
                                    passReq.Headers.TryAddWithoutValidation("Origin", "https://" & serverHost)
                                    passReq.Content = New FormUrlEncodedContent(New Dictionary(Of String, String)() From {
                                        {"file", fileId},
                                        {"password", res.Password}
                                    })
                                    Using passResp As HttpResponseMessage = Await client.SendAsync(passReq, ct).ConfigureAwait(False)
                                        Await passResp.Content.ReadAsStringAsync(ct).ConfigureAwait(False)
                                    End Using
                                End Using
                            Catch ex As Exception
                                AppLogger.WriteError("GigaFileService", ex, "SetDlKey")
                            End Try
                        End If
                    End Using
                End Using

                res.Success = Not String.IsNullOrWhiteSpace(res.DownloadUrl)
                If res.Success Then
                    If onProgress IsNot Nothing Then
                        onProgress(New GigaFileProgressInfo() With {
                            .Stage = "Done",
                            .StatusText = "アップロード完了: " & res.DownloadUrl,
                            .LogMessage = "アップロード完了: " & res.DownloadUrl,
                            .Percent = 100
                        })
                    End If
                Else
                    res.ErrorMessage = "アップロード応答からURLを取得できませんでした。"
                End If
            Catch ex As OperationCanceledException
                Throw
            Catch ex As Exception
                res.Success = False
                res.ErrorMessage = ex.Message
                AppLogger.WriteError("GigaFileService", ex, "UploadPathAsync")
            Finally
                Try
                    If Not String.IsNullOrWhiteSpace(tempZip) AndAlso File.Exists(tempZip) Then File.Delete(tempZip)
                Catch
                End Try
            End Try
            Return res
        End Function

        ''' <summary>
        ''' 結果・フォルダ・管理台帳について履歴や状態を記録する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Sub RecordResultToFolderAndLedger(targetFolder As String, result As GigaFileUploadResult, cfg As AppConfig, Optional markSent As Boolean = False)
            If String.IsNullOrWhiteSpace(targetFolder) OrElse Not Directory.Exists(targetFolder) OrElse result Is Nothing OrElse Not result.Success Then Return
            Dim doc As PhotoInfoDocument = PhotoInfoService.Read(targetFolder)
            doc.GigaFileLink = result.DownloadUrl
            If Not String.IsNullOrWhiteSpace(result.Password) Then doc.DlPassword = result.Password
            If Not String.IsNullOrWhiteSpace(result.ExpiryText) Then doc.GigaFileExpiry = result.ExpiryText
            If markSent Then
                doc.IsSent = True
            End If

            Dim passNote As String = If(Not String.IsNullOrWhiteSpace(result.Password), " / PW: " & result.Password, "")
            Dim expNote As String = If(Not String.IsNullOrWhiteSpace(result.ExpiryText), " / 期限: " & result.ExpiryText, "")
            Dim delNote As String = If(Not String.IsNullOrWhiteSpace(result.DeleteKey), " / 削除キー: " & result.DeleteKey, "")
            Dim memoLine As String = "【ギガファイル便】" & result.DownloadUrl & passNote & expNote & delNote
            Dim curNotes As String = If(doc.Notes, "").Trim()
            If String.IsNullOrWhiteSpace(curNotes) Then
                doc.Notes = memoLine
            ElseIf curNotes.IndexOf(result.DownloadUrl, StringComparison.OrdinalIgnoreCase) < 0 Then
                doc.Notes = curNotes & Environment.NewLine & memoLine
            End If

            If cfg IsNot Nothing Then
                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(targetFolder, cfg)
                FolderPairService.SavePhotoInfoAndSyncLedger(doc, pair, cfg)
                DeliveryLogRepository.RecordDelivery(
                    cfg,
                    targetFolder,
                    "ギガファイル便",
                    result.DownloadUrl,
                    result.Password,
                    result.ExpiryText,
                    If(Not String.IsNullOrWhiteSpace(result.DeleteKey), "削除キー: " & result.DeleteKey, ""))
            Else
                PhotoInfoService.Write(doc, Path.Combine(targetFolder, PhotoInfoService.PhotoInfoFileName))
                FolderInfoTipService.ApplyFromPhotoInfo(targetFolder, doc)
            End If
        End Sub

        ''' <summary>
        ''' ファイル・名称について禁止文字や不正文字を安全な文字列へ変換する。
        ''' </summary>
        Private Shared Function SanitizeFileName(raw As String) As String
            Dim invalidChars As Char() = Path.GetInvalidFileNameChars()
            Dim sb As New StringBuilder()
            For Each ch In If(raw, "upload")
                If Array.IndexOf(invalidChars, ch) >= 0 Then
                    sb.Append("_"c)
                Else
                    sb.Append(ch)
                End If
            Next
            Dim cleaned As String = sb.ToString().Trim()
            Return If(String.IsNullOrWhiteSpace(cleaned), "upload", cleaned)
        End Function
    End Class

End Namespace
