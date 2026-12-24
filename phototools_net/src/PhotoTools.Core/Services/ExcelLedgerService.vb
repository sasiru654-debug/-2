Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ExcelLedgerService.vb
'   撮影データ管理用の Excel 台帳（.xlsx）の生成・増分更新・セル書式整備・全ルート再スキャン同期を行う台帳サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Xml
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' Excel COM 非依存・外部 NuGet ゼロの OpenXML 22列高速台帳エンジン（REV-66/67 100% 互換）。
    ''' ・A〜V列（O/P/Q ベースパス分離 + T/U/V HYPERLINK数式列）
    ''' ・旧18列フルパス台帳の自動移行
    ''' ・readOnlyRecommended + OS名前付きMutex + 指数バックオフ10回リトライ + 閲覧用コピー自動出力
    ''' ・全8ルート横断スキャンによる未現像補完・空欄補完・リンク切れ自動修復（セルフヒーリング）
    ''' </summary>
    Public NotInheritable Class ExcelLedgerService
        ''' <summary>
        ''' 静的ユーティリティクラス ExcelLedgerService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Shared ReadOnly Headers22 As String() = {
            "撮影日", "撮影区分", "催事・場所名", "衣装・キャラ名", "モデル名",
            "Xアカウント", "X_URL", "複数フォルダ", "データ送付状況", "コメント",
            "MEGAリンク", "ギガファイル便リンク", "相対パス", "フォルダ名",
            "取込フォルダ", "現像後フォルダ", "RAWフォルダ", "人物連番",
            "最終更新日時", "取込リンク", "現像後リンク", "RAWリンク"
        }

        Private Shared ReadOnly _colWidths As Double() = {
            13, 11, 24, 24, 18,
            18, 28, 12, 13, 28,
            30, 30, 26, 18,
            24, 24, 24, 10,
            20, 36, 36, 36
        }

        ''' <summary>
        ''' ビューア・Copy・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetViewerCopyPath(xlsxPath As String) As String
            If String.IsNullOrWhiteSpace(xlsxPath) Then Return String.Empty
            Dim dir As String = Path.GetDirectoryName(xlsxPath)
            Dim baseName As String = Path.GetFileNameWithoutExtension(xlsxPath)
            Dim ext As String = Path.GetExtension(xlsxPath)
            If String.IsNullOrWhiteSpace(ext) Then ext = ".xlsx"
            If baseName.EndsWith("_閲覧用", StringComparison.OrdinalIgnoreCase) Then Return String.Empty
            Dim viewerFile As String = baseName & "_閲覧用" & ext
            Return If(String.IsNullOrWhiteSpace(dir), viewerFile, Path.Combine(dir, viewerFile))
        End Function

        ''' <summary>
        ''' Mutex・名称について計算値を算出する。
        ''' </summary>
        Public Shared Function ComputeMutexName(xlsxPath As String) As String
            Dim normKey As String = xlsxPath
            Try
                normKey = Path.GetFullPath(xlsxPath).ToLowerInvariant()
            Catch
                normKey = xlsxPath.ToLowerInvariant()
            End Try
            Using sha As SHA256 = SHA256.Create()
                Dim hashBytes As Byte() = sha.ComputeHash(Encoding.UTF8.GetBytes(normKey))
                Dim hex As String = BitConverter.ToString(hashBytes).Replace("-", "").Substring(0, 16)
                Return "Local\PhotoToolsLedger_" & hex
            End Using
        End Function

        ''' <summary>
        ''' 管理台帳・Lockについてメイン処理を実行する。
        ''' </summary>
        Public Shared Function ExecuteWithLedgerLock(Of T)(xlsxPath As String, action As Func(Of T), Optional timeoutMs As Integer = 15000) As T
            Dim mutexName As String = ComputeMutexName(xlsxPath)
            Dim acquired As Boolean = False
            Using mtx As New Mutex(False, mutexName)
                Try
                    Try
                        acquired = mtx.WaitOne(timeoutMs)
                    Catch ex As AbandonedMutexException
                        acquired = True
                    End Try
                    If Not acquired Then
                        Throw New TimeoutException("別の PhotoTools 処理がExcel台帳を更新中のため待機タイムアウトしました: " & xlsxPath)
                    End If
                    Return action()
                Finally
                    If acquired Then
                        Try
                            mtx.ReleaseMutex()
                        Catch
                        End Try
                    End If
                End Try
            End Using
        End Function

        ''' <summary>
        ''' Rowsについてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadRows(xlsxPath As String, Optional cfg As AppConfig = Nothing) As List(Of LedgerRow)
            Dim rows As New List(Of LedgerRow)()
            If String.IsNullOrWhiteSpace(xlsxPath) OrElse Not File.Exists(xlsxPath) Then Return rows

            Dim tempRead As String = Path.Combine(Path.GetTempPath(), "pt_read_" & Guid.NewGuid().ToString("N") & ".xlsx")
            Try
                Using src As New FileStream(xlsxPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    Using dst As New FileStream(tempRead, FileMode.Create, FileAccess.Write, FileShare.None)
                        src.CopyTo(dst)
                    End Using
                End Using

                Dim sharedStrings As New List(Of String)()
                Dim rawMatrix As New List(Of String())()

                Using zip As ZipArchive = ZipFile.OpenRead(tempRead)
                    Dim sstEntry As ZipArchiveEntry = zip.GetEntry("xl/sharedStrings.xml")
                    If sstEntry IsNot Nothing Then
                        Using sr As Stream = sstEntry.Open()
                            Dim xdoc As New XmlDocument()
                            xdoc.Load(sr)
                            Dim nsm As New XmlNamespaceManager(xdoc.NameTable)
                            nsm.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")
                            For Each si As XmlNode In xdoc.SelectNodes("//x:si", nsm)
                                Dim sb As New StringBuilder()
                                For Each tNode As XmlNode In si.SelectNodes(".//x:t", nsm)
                                    sb.Append(tNode.InnerText)
                                Next
                                sharedStrings.Add(sb.ToString())
                            Next
                        End Using
                    End If

                    Dim sheetEntry As ZipArchiveEntry = zip.GetEntry("xl/worksheets/sheet1.xml")
                    If sheetEntry IsNot Nothing Then
                        Using sr As Stream = sheetEntry.Open()
                            Dim xdoc As New XmlDocument()
                            xdoc.Load(sr)
                            Dim nsm As New XmlNamespaceManager(xdoc.NameTable)
                            nsm.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")
                            For Each rowNode As XmlNode In xdoc.SelectNodes("//x:sheetData/x:row", nsm)
                                Dim cells(21) As String
                                For i As Integer = 0 To 21
                                    cells(i) = ""
                                Next
                                For Each cNode As XmlNode In rowNode.SelectNodes("./x:c", nsm)
                                    Dim rAttr As XmlAttribute = cNode.Attributes("r")
                                    If rAttr Is Nothing Then Continue For
                                    Dim colIdx As Integer = ParseColIndex(rAttr.Value)
                                    If colIdx < 1 OrElse colIdx > 22 Then Continue For
                                    Dim tAttr As XmlAttribute = cNode.Attributes("t")
                                    Dim cellType As String = If(tAttr IsNot Nothing, tAttr.Value, "")
                                    Dim val As String = ""
                                    If cellType = "inlineStr" Then
                                        Dim tNode As XmlNode = cNode.SelectSingleNode("./x:is/x:t", nsm)
                                        If tNode IsNot Nothing Then val = tNode.InnerText
                                    Else
                                        Dim vNode As XmlNode = cNode.SelectSingleNode("./x:v", nsm)
                                        If vNode IsNot Nothing Then
                                            val = vNode.InnerText
                                            Dim sIdx As Integer
                                            If cellType = "s" AndAlso Integer.TryParse(val, sIdx) AndAlso sIdx >= 0 AndAlso sIdx < sharedStrings.Count Then
                                                val = sharedStrings(sIdx)
                                            End If
                                        End If
                                    End If
                                    cells(colIdx - 1) = val
                                Next
                                rawMatrix.Add(cells)
                            Next
                        End Using
                    End If
                End Using

                If rawMatrix.Count <= 1 Then Return rows
                Dim header As String() = rawMatrix(0)
                Dim isLegacy18 As Boolean = (String.IsNullOrWhiteSpace(header(16)) OrElse header(16) = "人物連番")

                For r As Integer = 1 To rawMatrix.Count - 1
                    Dim c As String() = rawMatrix(r)
                    If c.All(Function(x) String.IsNullOrWhiteSpace(x)) Then Continue For
                    Dim item As New LedgerRow() With {
                        .ShootDate = c(0),
                        .Category = c(1),
                        .EventName = c(2),
                        .CostumeOrChar = c(3),
                        .ModelName = c(4),
                        .XAccount = c(5),
                        .XUrl = c(6),
                        .MultiFolder = c(7),
                        .SentStatus = If(String.IsNullOrWhiteSpace(c(8)), "未送付", c(8)),
                        .Comment = c(9),
                        .MegaLink = c(10),
                        .GigaFileLink = c(11),
                        .RelativePath = c(12),
                        .FolderName = c(13)
                    }
                    If isLegacy18 Then
                        item.ImportBaseFolder = StripRelativeSuffix(c(14), item.RelativePath)
                        item.DevBaseFolder = StripRelativeSuffix(c(15), item.RelativePath)
                        item.RawBaseFolder = ""
                        item.PersonIndex = If(String.IsNullOrWhiteSpace(c(16)), "1", c(16))
                        item.UpdatedAt = c(17)
                    Else
                        item.ImportBaseFolder = StripRelativeSuffix(c(14), item.RelativePath)
                        item.DevBaseFolder = StripRelativeSuffix(c(15), item.RelativePath)
                        item.RawBaseFolder = StripRelativeSuffix(c(16), item.RelativePath)
                        item.PersonIndex = If(String.IsNullOrWhiteSpace(c(17)), "1", c(17))
                        item.UpdatedAt = c(18)
                    End If
                    rows.Add(item)
                Next
            Finally
                Try
                    If File.Exists(tempRead) Then File.Delete(tempRead)
                Catch
                End Try
            End Try
            Return rows
        End Function

        ''' <summary>
        ''' Rowsについてデータを書き出す。
        ''' </summary>
        Public Shared Function WriteRows(xlsxPath As String, rows As List(Of LedgerRow)) As Boolean
            If String.IsNullOrWhiteSpace(xlsxPath) Then Throw New ArgumentException("ExcelPath が空です。", NameOf(xlsxPath))
            Dim dir As String = Path.GetDirectoryName(xlsxPath)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If

            Return ExecuteWithLedgerLock(xlsxPath, Function()
                                                       Dim tempOut As String = Path.Combine(If(dir, Path.GetTempPath()), ".tmp_" & Guid.NewGuid().ToString("N") & ".xlsx")
                                                       Try
                                                           BuildOpenXmlXlsx(tempOut, rows)

                                                           ' 最大10回 指数バックオフリトライ（Excel 閲覧ロック対策）
                                                           Dim maxAttempts As Integer = 10
                                                           Dim lastErr As Exception = Nothing
                                                           For attempt As Integer = 1 To maxAttempts
                                                               Try
                                                                   File.Copy(tempOut, xlsxPath, True)
                                                                   lastErr = Nothing
                                                                   Exit For
                                                               Catch ex As IOException
                                                                   lastErr = ex
                                                                   If attempt < maxAttempts Then
                                                                       Dim waitMs As Integer = Math.Min(3000, 200 * attempt)
                                                                       Thread.Sleep(waitMs)
                                                                   End If
                                                               End Try
                                                           Next

                                                           If lastErr IsNot Nothing Then
                                                               Throw New IOException("写真管理一覧.xlsx が他アプリ（Excel等）でロックされているため書き込みできませんでした。Excelを閉じてから再実行してください。", lastErr)
                                                           End If

                                                           Return SyncViewerCopy(xlsxPath)
                                                       Finally
                                                           Try
                                                               If File.Exists(tempOut) Then File.Delete(tempOut)
                                                           Catch
                                                           End Try
                                                       End Try
                                                   End Function)
        End Function

        ''' <summary>
        ''' ビューア・Copyについて関連データや画面状態を同期する（Excel台帳と連携）。
        ''' </summary>
        Public Shared Function SyncViewerCopy(xlsxPath As String) As Boolean
            Dim viewerPath As String = GetViewerCopyPath(xlsxPath)
            If String.IsNullOrWhiteSpace(viewerPath) OrElse Not File.Exists(xlsxPath) Then Return False
            Try
                File.Copy(xlsxPath, viewerPath, True)
                Return True
            Catch ex As Exception
                AppLogger.Write("ExcelLedgerService", "閲覧用コピー更新スキップ（閲覧中の可能性）: " & ex.Message, "WARN")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Upsert・写真・写真情報・Rowsに関する処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Sub UpsertPhotoInfoRows(doc As PhotoInfoDocument, pair As FolderPair, cfg As AppConfig)
            If doc Is Nothing OrElse pair Is Nothing OrElse cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) Then Return
            Dim rows As List(Of LedgerRow) = ReadRows(cfg.ExcelPath, cfg)

            Dim relNorm As String = If(pair.RelativePath, "").Trim().Trim("\"c)
            rows.RemoveAll(Function(r) String.Equals(r.RelativePath.Trim().Trim("\"c), relNorm, StringComparison.OrdinalIgnoreCase))

            Dim resolvedDate As String = If(doc.ShootDate, "").Trim()
            If Not IsValidShootDateText(resolvedDate) Then
                Dim fromRel As String = ResolveShootDateFromRelPath(relNorm)
                If String.IsNullOrWhiteSpace(fromRel) Then
                    fromRel = ResolveShootDateFromAnyPath(pair.ImportFolder, pair.DevFolder, pair.RawFolder)
                End If
                If Not String.IsNullOrWhiteSpace(fromRel) Then resolvedDate = fromRel
            End If

            Dim persons As List(Of PersonEntry) = If(doc.Persons IsNot Nothing AndAlso doc.Persons.Count > 0, doc.Persons, New List(Of PersonEntry) From {New PersonEntry()})
            Dim idx As Integer = 1
            For Each p In persons
                Dim normX As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                Dim row As New LedgerRow() With {
                    .ShootDate = resolvedDate,
                    .Category = If(doc.Category, ""),
                    .EventName = If(doc.EventName, ""),
                    .CostumeOrChar = If(p.CostumeOrChar, ""),
                    .ModelName = PhotoInfoService.CleanModelName(p.Name),
                    .XAccount = normX,
                    .XUrl = If(Not String.IsNullOrWhiteSpace(normX), PhotoInfoService.BuildXUrl(normX), If(p.XUrl, "")),
                    .MultiFolder = If(persons.Count > 1, "複数", ""),
                    .SentStatus = If(doc.IsSent, "送付済み", "未送付"),
                    .Comment = If(p.Comment, ""),
                    .MegaLink = If(doc.MegaLink, ""),
                    .GigaFileLink = If(doc.GigaFileLink, ""),
                    .RelativePath = relNorm,
                    .FolderName = Path.GetFileName(relNorm),
                    .ImportBaseFolder = If(Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder), pair.ImportBaseRoot, ""),
                    .DevBaseFolder = If(Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder), pair.DevBaseRoot, ""),
                    .RawBaseFolder = If(Not String.IsNullOrWhiteSpace(pair.RawFolder) AndAlso Directory.Exists(pair.RawFolder), pair.RawBaseRoot, ""),
                    .PersonIndex = idx.ToString(),
                    .UpdatedAt = If(String.IsNullOrWhiteSpace(doc.UpdatedAt), DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"), doc.UpdatedAt)
                }
                rows.Add(row)
                idx += 1
            Next

            WriteRows(cfg.ExcelPath, rows)
        End Sub

        ''' <summary>
        ''' Paths・After・Moveについて状態を最新の内容へ更新する。
        ''' </summary>
        Public Shared Sub UpdatePathsAfterMove(oldDateRel As String, newImportBase As String, newDevBase As String, newRawBase As String, cfg As AppConfig)
            If String.IsNullOrWhiteSpace(oldDateRel) OrElse cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) OrElse Not File.Exists(cfg.ExcelPath) Then Return
            Dim rows As List(Of LedgerRow) = ReadRows(cfg.ExcelPath, cfg)
            Dim prefix As String = oldDateRel.Trim().Trim("\"c)
            Dim changed As Boolean = False
            For Each r In rows
                Dim rel As String = r.RelativePath.Trim().Trim("\"c)
                If String.Equals(rel, prefix, StringComparison.OrdinalIgnoreCase) OrElse rel.StartsWith(prefix & "\", StringComparison.OrdinalIgnoreCase) Then
                    If Not String.IsNullOrWhiteSpace(newImportBase) Then r.ImportBaseFolder = ConfigService.NormalizeDirPath(newImportBase)
                    If Not String.IsNullOrWhiteSpace(newDevBase) Then r.DevBaseFolder = ConfigService.NormalizeDirPath(newDevBase)
                    If Not String.IsNullOrWhiteSpace(newRawBase) Then r.RawBaseFolder = ConfigService.NormalizeDirPath(newRawBase)
                    r.UpdatedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")
                    changed = True
                End If
            Next
            If changed Then
                WriteRows(cfg.ExcelPath, rows)
            End If
        End Sub

        ''' <summary>
        ''' 現像後(2)・取込元(3)・RAW(3)の全8ルートを横断スキャンし、未登録フォルダ補完・空欄補完・リンク切れ修復を一括実行
        ''' </summary>
        Public Shared Function BuildAllRootsIndex(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As AllRootsIndex
            Dim index As New AllRootsIndex()
            If cfg Is Nothing Then Return index

            Dim rootSpecs As New List(Of Tuple(Of String, String, Boolean, Integer))()
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If cfg.EnableDevelopWorkflow Then
                rootSpecs.Add(Tuple.Create(cfg.DevelopedRoot, "Dev", False, 10))
                ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableArchiveWorkflow Then
                    rootSpecs.Add(Tuple.Create(cfg.DevelopedArchiveRoot, "Dev", True, 20))
                End If
            End If
            If cfg.IsWorkingStageEnabled Then
                rootSpecs.Add(Tuple.Create(cfg.ImportRoot2, "Import", False, 10))
            End If
            rootSpecs.Add(Tuple.Create(cfg.ImportRoot1, "Import", False, 20))
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableArchiveWorkflow Then
                rootSpecs.Add(Tuple.Create(cfg.ImportArchiveRoot, "Import", True, 30))
            End If
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableRawWorkflow Then
                If cfg.IsWorkingStageEnabled Then
                    rootSpecs.Add(Tuple.Create(cfg.RawSaveRoot2, "Raw", False, 10))
                End If
                rootSpecs.Add(Tuple.Create(cfg.RawSaveRoot, "Raw", False, 20))
                ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableArchiveWorkflow Then
                    rootSpecs.Add(Tuple.Create(cfg.RawArchiveRoot, "Raw", True, 30))
                End If
            End If

            For Each spec In rootSpecs
                Dim rootPath As String = ConfigService.NormalizeDirPath(spec.Item1)
                Dim kind As String = spec.Item2
                Dim isArchive As Boolean = spec.Item3
                Dim prio As Integer = spec.Item4

                If String.IsNullOrWhiteSpace(rootPath) OrElse Not Directory.Exists(rootPath) Then
                    If Not String.IsNullOrWhiteSpace(rootPath) Then
                        index.OfflineRoots.Add(rootPath)
                    End If
                    Continue For
                End If

                index.OnlineRootsCount += 1
                If progressLog IsNot Nothing Then
                    progressLog(String.Format("スキャン中 [{0}]: {1}", kind, rootPath))
                End If

                Dim targetDict As Dictionary(Of String, RootResolvedEntry) = If(kind = "Dev", index.DevByRel, If(kind = "Import", index.ImportByRel, index.RawByRel))
                ScanRootIntoIndex(rootPath, isArchive, prio, targetDict, index.AllRelativePaths)
            Next

            Return index
        End Function

        ''' <summary>
        ''' 完全・Backfill・HealについてUIスレッド同期またはコールバック呼び出しを行う。
        ''' </summary>
        Public Shared Function InvokeFullBackfillAndHeal(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As BackfillHealResult
            Dim result As New BackfillHealResult()
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) Then Return result

            Dim index As AllRootsIndex = BuildAllRootsIndex(cfg, progressLog)
            result.ScannedRelativeCount = index.AllRelativePaths.Count

            Dim rows As List(Of LedgerRow) = ReadRows(cfg.ExcelPath, cfg)
            Dim nowStr As String = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")

            ' 1. 既存行の相対パス異常修復・撮影日誤記修復・空データ区分クリア＆リンク切れセルフヒーリング
            Dim repairedFromBrokenRel As New HashSet(Of Integer)()
            For i As Integer = 0 To rows.Count - 1
                Dim r As LedgerRow = rows(i)
                Dim rowTouched As Boolean = False
                Dim rel As String = If(r.RelativePath, "").Trim().Trim("\"c)

                ' 相対パスに日付が含まれない異常行（例: ベース列側に日付＋フォルダ名が混入した行）をO/P/Q列から修復
                If String.IsNullOrWhiteSpace(ResolveShootDateFromRelPath(rel)) Then
                    Dim extractedBase As String = ""
                    Dim extractedRel As String = ""
                    If TryExtractBaseAndRelFromBaseColumns(r, extractedBase, extractedRel) Then
                        r.RelativePath = extractedRel
                        r.FolderName = Path.GetFileName(extractedRel)
                        r.ImportBaseFolder = CleanBaseAfterRelRepair(r.ImportBaseFolder, extractedRel)
                        r.DevBaseFolder = CleanBaseAfterRelRepair(r.DevBaseFolder, extractedRel)
                        r.RawBaseFolder = CleanBaseAfterRelRepair(r.RawBaseFolder, extractedRel)
                        rel = extractedRel
                        repairedFromBrokenRel.Add(i)
                        result.HealedBrokenLinkCount += 1
                        rowTouched = True
                    End If
                End If

                ' 撮影日が空欄または不正（フォルダ名誤混入など）の場合は相対パス／ベースパスから自動修復
                If Not IsValidShootDateText(r.ShootDate) Then
                    Dim fixedDate As String = ResolveShootDateFromRelPath(rel)
                    If String.IsNullOrWhiteSpace(fixedDate) Then
                        fixedDate = ResolveShootDateFromAnyPath(r.ImportBaseFolder, r.DevBaseFolder, r.RawBaseFolder)
                    End If
                    If Not String.IsNullOrWhiteSpace(fixedDate) Then
                        If String.IsNullOrWhiteSpace(r.ShootDate) Then
                            result.FilledBlankCellCount += 1
                        Else
                            result.HealedBrokenLinkCount += 1
                        End If
                        r.ShootDate = fixedDate
                        result.DateRepairedCount += 1
                        rowTouched = True
                    End If
                End If

                ' メタデータ未登録なのに撮影区分だけ「イベント」が仮入りしている既存行を空白へクリア
                If String.Equals(If(r.Category, "").Trim(), "イベント", StringComparison.Ordinal) AndAlso IsEmptyMetadataRow(r) Then
                    r.Category = ""
                    result.CategoryClearedCount += 1
                    rowTouched = True
                End If

                If Not String.IsNullOrWhiteSpace(rel) Then
                    Dim prevImp As String = r.ImportBaseFolder
                    Dim prevDev As String = r.DevBaseFolder
                    Dim prevRaw As String = r.RawBaseFolder
                    HealSingleBaseColumn(r.ImportBaseFolder, rel, index.ImportByRel, result)
                    HealSingleBaseColumn(r.DevBaseFolder, rel, index.DevByRel, result)
                    HealSingleBaseColumn(r.RawBaseFolder, rel, index.RawByRel, result)
                    If Not String.Equals(prevImp, r.ImportBaseFolder, StringComparison.Ordinal) OrElse
                       Not String.Equals(prevDev, r.DevBaseFolder, StringComparison.Ordinal) OrElse
                       Not String.Equals(prevRaw, r.RawBaseFolder, StringComparison.Ordinal) Then
                        rowTouched = True
                    End If
                End If

                If rowTouched Then
                    r.UpdatedAt = nowStr
                End If
            Next

            ' 相対パス異常修復によって既存正規行と同一(RelativePath, PersonIndex)で重複した空メタデータ行を安全統合
            If repairedFromBrokenRel.Count > 0 Then
                Dim canonicalByKey As New Dictionary(Of String, LedgerRow)(StringComparer.OrdinalIgnoreCase)
                For i As Integer = 0 To rows.Count - 1
                    If repairedFromBrokenRel.Contains(i) Then Continue For
                    Dim k As String = BuildRelPersonKey(rows(i))
                    If Not String.IsNullOrWhiteSpace(k) AndAlso Not canonicalByKey.ContainsKey(k) Then
                        canonicalByKey(k) = rows(i)
                    End If
                Next
                Dim removeSet As New HashSet(Of Integer)()
                For Each idx In repairedFromBrokenRel
                    Dim repRow As LedgerRow = rows(idx)
                    Dim k As String = BuildRelPersonKey(repRow)
                    Dim targetRow As LedgerRow = Nothing
                    If Not String.IsNullOrWhiteSpace(k) AndAlso canonicalByKey.TryGetValue(k, targetRow) AndAlso IsEmptyMetadataRow(repRow) Then
                        If String.IsNullOrWhiteSpace(targetRow.ImportBaseFolder) AndAlso Not String.IsNullOrWhiteSpace(repRow.ImportBaseFolder) Then
                            targetRow.ImportBaseFolder = repRow.ImportBaseFolder
                            targetRow.UpdatedAt = nowStr
                        End If
                        If String.IsNullOrWhiteSpace(targetRow.DevBaseFolder) AndAlso Not String.IsNullOrWhiteSpace(repRow.DevBaseFolder) Then
                            targetRow.DevBaseFolder = repRow.DevBaseFolder
                            targetRow.UpdatedAt = nowStr
                        End If
                        If String.IsNullOrWhiteSpace(targetRow.RawBaseFolder) AndAlso Not String.IsNullOrWhiteSpace(repRow.RawBaseFolder) Then
                            targetRow.RawBaseFolder = repRow.RawBaseFolder
                            targetRow.UpdatedAt = nowStr
                        End If
                        removeSet.Add(idx)
                    End If
                Next
                If removeSet.Count > 0 Then
                    Dim filtered As New List(Of LedgerRow)(rows.Count - removeSet.Count)
                    For i As Integer = 0 To rows.Count - 1
                        If Not removeSet.Contains(i) Then filtered.Add(rows(i))
                    Next
                    rows = filtered
                End If
            End If

            Dim existingRels As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each r In rows
                Dim rel As String = If(r.RelativePath, "").Trim().Trim("\"c)
                If Not String.IsNullOrWhiteSpace(rel) Then existingRels.Add(rel)
            Next

            ' 2. 未登録フォルダ（現像後・取込元・RAW 全ルート）の補完登録
            For Each rel In index.AllRelativePaths.OrderBy(Function(x) x, StringComparer.OrdinalIgnoreCase)
                If existingRels.Contains(rel) Then Continue For

                Dim devEntry As RootResolvedEntry = Nothing
                Dim impEntry As RootResolvedEntry = Nothing
                Dim rawEntry As RootResolvedEntry = Nothing
                index.DevByRel.TryGetValue(rel, devEntry)
                index.ImportByRel.TryGetValue(rel, impEntry)
                index.RawByRel.TryGetValue(rel, rawEntry)

                Dim primaryFolder As String
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If cfg.EnableDevelopWorkflow Then
                    primaryFolder = If(devEntry IsNot Nothing, devEntry.FullFolderPath, If(impEntry IsNot Nothing, impEntry.FullFolderPath, rawEntry.FullFolderPath))
                Else
                    primaryFolder = If(impEntry IsNot Nothing, impEntry.FullFolderPath, If(devEntry IsNot Nothing, devEntry.FullFolderPath, rawEntry.FullFolderPath))
                End If
                Dim doc As PhotoInfoDocument = PhotoInfoService.Read(primaryFolder)
                If String.IsNullOrWhiteSpace(doc.EventName) Then
                    Dim sc As SceneDocument = SceneService.ResolveForFolder(primaryFolder)
                    If Not String.IsNullOrWhiteSpace(sc.EventName) Then
                        doc.EventName = sc.EventName
                        If Not String.IsNullOrWhiteSpace(sc.Category) Then
                            doc.Category = sc.Category
                        End If
                    End If
                End If

                Dim safeShootDate As String = If(doc.ShootDate, "").Trim()
                If Not IsValidShootDateText(safeShootDate) Then
                    Dim fromRel As String = ResolveShootDateFromRelPath(rel)
                    If String.IsNullOrWhiteSpace(fromRel) Then
                        fromRel = ResolveShootDateFromAnyPath(primaryFolder)
                    End If
                    If Not String.IsNullOrWhiteSpace(fromRel) Then safeShootDate = fromRel
                End If

                Dim persons As List(Of PersonEntry) = If(doc.Persons IsNot Nothing AndAlso doc.Persons.Count > 0, doc.Persons, New List(Of PersonEntry) From {New PersonEntry()})
                Dim pIdx As Integer = 1
                For Each p In persons
                    rows.Add(New LedgerRow() With {
                        .ShootDate = safeShootDate,
                        .Category = If(doc.Category, "").Trim(),
                        .EventName = doc.EventName,
                        .CostumeOrChar = p.CostumeOrChar,
                        .ModelName = PhotoInfoService.CleanModelName(p.Name),
                        .XAccount = PhotoInfoService.NormalizeXAccount(p.XAccount),
                        .XUrl = If(Not String.IsNullOrWhiteSpace(p.XAccount), PhotoInfoService.BuildXUrl(p.XAccount), p.XUrl),
                        .MultiFolder = If(persons.Count > 1, "複数", ""),
                        .SentStatus = If(doc.IsSent, "送付済み", "未送付"),
                        .Comment = p.Comment,
                        .MegaLink = doc.MegaLink,
                        .GigaFileLink = doc.GigaFileLink,
                        .RelativePath = rel,
                        .FolderName = Path.GetFileName(rel),
                        .ImportBaseFolder = If(impEntry IsNot Nothing, impEntry.BaseFolder, ""),
                        .DevBaseFolder = If(devEntry IsNot Nothing, devEntry.BaseFolder, ""),
                        .RawBaseFolder = If(rawEntry IsNot Nothing, rawEntry.BaseFolder, ""),
                        .PersonIndex = pIdx.ToString(),
                        .UpdatedAt = nowStr
                    })
                    result.AddedNewRowCount += 1
                    pIdx += 1
                Next
            Next

            result.ViewerCopySynced = WriteRows(cfg.ExcelPath, rows)
            result.TotalRowsAfter = rows.Count
            If progressLog IsNot Nothing Then
                progressLog(String.Format("補完完了: 新規 {0}件 / 空欄補完 {1}件 / 修復 {2}件（うち撮影日誤記修復 {3}件 / 空データ区分クリア {4}件） / 未接続保全 {5}件 / 合計 {6}行",
                                          result.AddedNewRowCount, result.FilledBlankCellCount, result.HealedBrokenLinkCount, result.DateRepairedCount, result.CategoryClearedCount, result.PreservedOfflineCount, result.TotalRowsAfter))
            End If
            Return result
        End Function

        ''' <summary>
        ''' 有効・Shoot・撮影日・文字列が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsValidShootDateText(rawDate As String) As Boolean
            If String.IsNullOrWhiteSpace(rawDate) Then Return False
            Dim s As String = rawDate.Trim()
            Dim m As Match = Regex.Match(s, "^(\d{4})[-_/.年](\d{1,2})[-_/.月](\d{1,2})日?$")
            If Not m.Success Then
                m = Regex.Match(s, "^(\d{4})(\d{2})(\d{2})$")
            End If
            If Not m.Success Then Return False
            Dim yy As Integer
            Dim mo As Integer
            Dim dy As Integer
            If Not Integer.TryParse(m.Groups(1).Value, yy) OrElse Not Integer.TryParse(m.Groups(2).Value, mo) OrElse Not Integer.TryParse(m.Groups(3).Value, dy) Then
                Return False
            End If
            If yy < 1990 OrElse yy > 2100 OrElse mo < 1 OrElse mo > 12 OrElse dy < 1 OrElse dy > 31 Then Return False
            Try
                Dim dummy As New DateTime(yy, mo, dy)
                Return True
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Shoot・撮影日・Rel・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveShootDateFromRelPath(relPath As String) As String
            If String.IsNullOrWhiteSpace(relPath) Then Return String.Empty
            Dim parts As String() = relPath.Trim().Trim("\"c, "/"c).Split(New Char() {"\"c, "/"c}, StringSplitOptions.RemoveEmptyEntries)
            For Each seg In parts
                Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(seg)
                If dt.HasValue Then
                    Return dt.Value.ToString("yyyy_MM_dd")
                End If
            Next
            Return String.Empty
        End Function

        ''' <summary>
        ''' Shoot・撮影日・Any・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveShootDateFromAnyPath(ParamArray paths As String()) As String
            If paths Is Nothing Then Return String.Empty
            For Each p In paths
                If String.IsNullOrWhiteSpace(p) Then Continue For
                Dim found As String = ResolveShootDateFromRelPath(p)
                If Not String.IsNullOrWhiteSpace(found) Then Return found
            Next
            Return String.Empty
        End Function

        ''' <summary>
        ''' 空・Metadata・行が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsEmptyMetadataRow(r As LedgerRow) As Boolean
            If r Is Nothing Then Return False
            If String.Equals(If(r.SentStatus, "").Trim(), "送付済み", StringComparison.Ordinal) OrElse
               String.Equals(If(r.SentStatus, "").Trim(), "送付済", StringComparison.Ordinal) Then
                Return False
            End If
            Return String.IsNullOrWhiteSpace(r.EventName) AndAlso
                   String.IsNullOrWhiteSpace(r.CostumeOrChar) AndAlso
                   String.IsNullOrWhiteSpace(r.ModelName) AndAlso
                   String.IsNullOrWhiteSpace(r.XAccount) AndAlso
                   String.IsNullOrWhiteSpace(r.XUrl) AndAlso
                   String.IsNullOrWhiteSpace(r.Comment) AndAlso
                   String.IsNullOrWhiteSpace(r.MegaLink) AndAlso
                   String.IsNullOrWhiteSpace(r.GigaFileLink)
        End Function

        ''' <summary>
        ''' Rel・被写体（人物）・キーについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildRelPersonKey(r As LedgerRow) As String
            If r Is Nothing Then Return String.Empty
            Dim rel As String = If(r.RelativePath, "").Trim().Trim("\"c, "/"c)
            If String.IsNullOrWhiteSpace(rel) Then Return String.Empty
            Dim pIdx As String = If(String.IsNullOrWhiteSpace(r.PersonIndex), "1", r.PersonIndex.Trim())
            Return rel.ToLowerInvariant() & "|" & pIdx
        End Function

        ''' <summary>
        ''' Extract・基準・Rel・基準・Columnsについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryExtractBaseAndRelFromBaseColumns(r As LedgerRow, ByRef extractedBase As String, ByRef extractedRel As String) As Boolean
            extractedBase = ""
            extractedRel = ""
            If r Is Nothing Then Return False
            For Each cand In New String() {r.DevBaseFolder, r.ImportBaseFolder, r.RawBaseFolder}
                If TryExtractBaseAndRelFromPath(cand, extractedBase, extractedRel) Then
                    Return True
                End If
            Next
            Return False
        End Function

        ''' <summary>
        ''' Extract・基準・Rel・パスについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryExtractBaseAndRelFromPath(fullPath As String, ByRef extractedBase As String, ByRef extractedRel As String) As Boolean
            extractedBase = ""
            extractedRel = ""
            If String.IsNullOrWhiteSpace(fullPath) Then Return False
            Dim norm As String = ConfigService.NormalizeDirPath(fullPath)
            If String.IsNullOrWhiteSpace(norm) Then Return False
            Dim isUnc As Boolean = norm.StartsWith("\\")
            Dim trimmed As String = If(isUnc, norm.TrimStart("\"c), norm)
            Dim segs As String() = trimmed.Split(New Char() {"\"c}, StringSplitOptions.RemoveEmptyEntries)
            Dim startIdx As Integer = If(isUnc, 2, 1)
            For i As Integer = startIdx To segs.Length - 1
                If ConfigService.IsDateFolderName(segs(i)) Then
                    Dim baseParts As New List(Of String)()
                    For j As Integer = 0 To i - 1
                        baseParts.Add(segs(j))
                    Next
                    Dim relParts As New List(Of String)()
                    For j As Integer = i To segs.Length - 1
                        relParts.Add(segs(j))
                    Next
                    If baseParts.Count > 0 AndAlso relParts.Count > 0 Then
                        Dim joinedBase As String = String.Join("\", baseParts)
                        If isUnc Then joinedBase = "\\" & joinedBase
                        extractedBase = ConfigService.NormalizeDirPath(joinedBase)
                        extractedRel = String.Join("\", relParts)
                        Return True
                    End If
                End If
            Next
            Return False
        End Function

        ''' <summary>
        ''' 基準・After・Rel・Repairについて不要データや文字列をクレンジングする。
        ''' </summary>
        Private Shared Function CleanBaseAfterRelRepair(rawBase As String, repairedRel As String) As String
            If String.IsNullOrWhiteSpace(rawBase) Then Return String.Empty
            Dim norm As String = ConfigService.NormalizeDirPath(rawBase)
            Dim stripped As String = StripRelativeSuffix(norm, repairedRel)
            If Not String.Equals(stripped, norm, StringComparison.OrdinalIgnoreCase) Then
                Return stripped
            End If
            Dim bOut As String = ""
            Dim rOut As String = ""
            If TryExtractBaseAndRelFromPath(norm, bOut, rOut) AndAlso String.Equals(rOut, repairedRel, StringComparison.OrdinalIgnoreCase) Then
                Return bOut
            End If
            Return norm
        End Function

        ''' <summary>
        ''' 単体・基準・列について欠損・不整合データを自動修復する。
        ''' </summary>
        Private Shared Sub HealSingleBaseColumn(ByRef currentBase As String, relPath As String, map As Dictionary(Of String, RootResolvedEntry), res As BackfillHealResult)
            Dim resolved As RootResolvedEntry = Nothing
            Dim found As Boolean = map.TryGetValue(relPath, resolved)

            If String.IsNullOrWhiteSpace(currentBase) Then
                If found Then
                    currentBase = resolved.BaseFolder
                    res.FilledBlankCellCount += 1
                End If
                Return
            End If

            Dim combined As String = JoinBaseAndRel(currentBase, relPath)
            If Directory.Exists(combined) Then Return

            If found Then
                currentBase = resolved.BaseFolder
                res.HealedBrokenLinkCount += 1
            Else
                ' 外付けドライブ未接続等の可能性が高いため既存パスは消去せず保全
                res.PreservedOfflineCount += 1
            End If
        End Sub

        ''' <summary>
        ''' ルート・Into・インデックスについてフォルダやデータを走査・スキャンする（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Sub ScanRootIntoIndex(rootPath As String, isArchive As Boolean, priority As Integer, targetDict As Dictionary(Of String, RootResolvedEntry), allRels As HashSet(Of String))
            Dim baseDirs As New List(Of String)()
            If isArchive Then
                For Each yearDir In SafeGetDirectories(rootPath)
                    Dim yn As String = Path.GetFileName(yearDir)
                    If Regex.IsMatch(yn, "^\d{4}年$") Then
                        For Each periodDir In SafeGetDirectories(yearDir)
                            Dim pn As String = Path.GetFileName(periodDir)
                            If Regex.IsMatch(pn, "^\d+期$") Then
                                baseDirs.Add(periodDir)
                            End If
                        Next
                    ElseIf ConfigService.IsDateFolderName(yn) Then
                        baseDirs.Add(rootPath)
                        Exit For
                    End If
                Next
            Else
                baseDirs.Add(rootPath)
            End If

            For Each bDir In baseDirs
                Dim normBase As String = ConfigService.NormalizeDirPath(bDir)
                For Each dateDir In SafeGetDirectories(normBase)
                    Dim dateName As String = Path.GetFileName(dateDir)
                    If Not ConfigService.IsDateFolderName(dateName) Then Continue For

                    Dim subDirs As String() = SafeGetDirectories(dateDir)
                    If subDirs.Length = 0 OrElse File.Exists(Path.Combine(dateDir, PhotoInfoService.PhotoInfoFileName)) Then
                        RegisterEntry(dateName, normBase, dateDir, priority, targetDict, allRels)
                    End If

                    For Each subDir In subDirs
                        Dim subRel As String = dateName & "\" & Path.GetFileName(subDir)
                        RegisterEntry(subRel, normBase, subDir, priority, targetDict, allRels)
                    Next
                Next
            Next
        End Sub

        ''' <summary>
        ''' エントリについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Private Shared Sub RegisterEntry(relPath As String, baseDir As String, fullPath As String, priority As Integer, dict As Dictionary(Of String, RootResolvedEntry), allRels As HashSet(Of String))
            allRels.Add(relPath)
            Dim existing As RootResolvedEntry = Nothing
            If Not dict.TryGetValue(relPath, existing) OrElse priority < existing.StagePriority Then
                dict(relPath) = New RootResolvedEntry() With {
                    .RelativePath = relPath,
                    .BaseFolder = baseDir,
                    .FullFolderPath = fullPath,
                    .StagePriority = priority
                }
            End If
        End Sub

        ''' <summary>
        ''' 安全・Get・Directoriesに関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetDirectories(pathDir As String) As String()
            Try
                Return Directory.GetDirectories(pathDir)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function

        ''' <summary>
        ''' 相対・Suffixについて不要な接頭辞・記号を取り除く。
        ''' </summary>
        Private Shared Function StripRelativeSuffix(rawPath As String, relPath As String) As String
            If String.IsNullOrWhiteSpace(rawPath) Then Return String.Empty
            Dim norm As String = ConfigService.NormalizeDirPath(rawPath)
            If String.IsNullOrWhiteSpace(relPath) Then Return norm
            Dim suffix As String = "\" & relPath.Trim().Trim("\"c)
            If norm.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) Then
                Dim basePart As String = norm.Substring(0, norm.Length - suffix.Length)
                Return ConfigService.NormalizeDirPath(basePart)
            End If
            Return norm
        End Function

        ''' <summary>
        ''' 基準・Relについて複数要素を結合する。
        ''' </summary>
        Public Shared Function JoinBaseAndRel(basePath As String, relPath As String) As String
            Dim b As String = If(basePath, "").Trim()
            Dim r As String = If(relPath, "").Trim().TrimStart("\"c, "/"c)
            If String.IsNullOrWhiteSpace(b) OrElse String.IsNullOrWhiteSpace(r) Then Return String.Empty
            Return If(b.EndsWith("\"), b & r, b & "\" & r)
        End Function

        ''' <summary>
        ''' Hyperlink・数式について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildHyperlinkFormula(baseCol As String, relCol As String, rowNum As Integer) As String
            Dim bRef As String = baseCol & rowNum.ToString()
            Dim rRef As String = relCol & rowNum.ToString()
            Dim combinedExpr As String = "IF(RIGHT(" & bRef & ",1)=""\""," & bRef & "," & bRef & "&""\"")&" & rRef
            Return "IF(AND(" & bRef & "<>""""," & rRef & "<>""""),HYPERLINK(" & combinedExpr & "," & combinedExpr & "),"""")"
        End Function

        ''' <summary>
        ''' Open・XML・Xlsxについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Sub BuildOpenXmlXlsx(destPath As String, rows As List(Of LedgerRow))
            If File.Exists(destPath) Then File.Delete(destPath)
            Using zip As ZipArchive = ZipFile.Open(destPath, ZipArchiveMode.Create)
                WriteZipEntry(zip, "[Content_Types].xml",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">" &
                    "<Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>" &
                    "<Default Extension=""xml"" ContentType=""application/xml""/>" &
                    "<Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>" &
                    "<Override PartName=""/xl/worksheets/sheet1.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>" &
                    "<Override PartName=""/xl/styles.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml""/>" &
                    "</Types>")

                WriteZipEntry(zip, "_rels/.rels",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">" &
                    "<Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/>" &
                    "</Relationships>")

                WriteZipEntry(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">" &
                    "<Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet1.xml""/>" &
                    "<Relationship Id=""rId2"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"" Target=""styles.xml""/>" &
                    "</Relationships>")

                ' readOnlyRecommended="1" を標準出力（Excel 誤ロック防止）
                WriteZipEntry(zip, "xl/workbook.xml",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships"">" &
                    "<fileSharing readOnlyRecommended=""1""/>" &
                    "<sheets><sheet name=""写真管理一覧"" sheetId=""1"" r:id=""rId1""/></sheets>" &
                    "</workbook>")

                ' Style 0: default, 1: header bold fill, 2: normal wrapped, 3: hyperlink blue underline
                WriteZipEntry(zip, "xl/styles.xml",
                    "<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>" &
                    "<styleSheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"">" &
                    "<fonts count=""3"">" &
                    "<font><sz val=""10""/><name val=""Yu Gothic UI""/></font>" &
                    "<font><b/><sz val=""10""/><color rgb=""FFFFFFFF""/><name val=""Yu Gothic UI""/></font>" &
                    "<font><u/><sz val=""10""/><color rgb=""FF0563C1""/><name val=""Yu Gothic UI""/></font>" &
                    "</fonts>" &
                    "<fills count=""3"">" &
                    "<fill><patternFill patternType=""none""/></fill>" &
                    "<fill><patternFill patternType=""gray125""/></fill>" &
                    "<fill><patternFill patternType=""solid""><fgColor rgb=""FF1E293B""/></patternFill></fill>" &
                    "</fills>" &
                    "<borders count=""2"">" &
                    "<border><left/><right/><top/><bottom/><diagonal/></border>" &
                    "<border><left style=""thin""><color rgb=""FFD9E1EC""/></left><right style=""thin""><color rgb=""FFD9E1EC""/></right><top style=""thin""><color rgb=""FFD9E1EC""/></top><bottom style=""thin""><color rgb=""FFD9E1EC""/></bottom><diagonal/></border>" &
                    "</borders>" &
                    "<cellStyleXfs count=""1""><xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0""/></cellStyleXfs>" &
                    "<cellXfs count=""4"">" &
                    "<xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""0"" xfId=""0""/>" &
                    "<xf numFmtId=""0"" fontId=""1"" fillId=""2"" borderId=""1"" xfId=""0"" applyFont=""1"" applyFill=""1"" applyBorder=""1""/>" &
                    "<xf numFmtId=""0"" fontId=""0"" fillId=""0"" borderId=""1"" xfId=""0"" applyBorder=""1""/>" &
                    "<xf numFmtId=""0"" fontId=""2"" fillId=""0"" borderId=""1"" xfId=""0"" applyFont=""1"" applyBorder=""1""/>" &
                    "</cellXfs>" &
                    "</styleSheet>")

                Dim sheetEntry As ZipArchiveEntry = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest)
                Using stream As Stream = sheetEntry.Open()
                    Dim settings As New XmlWriterSettings() With {
                        .Encoding = EncodingHelper.Utf8NoBom,
                        .Indent = False
                    }
                    Using xw As XmlWriter = XmlWriter.Create(stream, settings)
                        xw.WriteStartDocument(True)
                        xw.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")
                        xw.WriteStartElement("sheetViews")
                        xw.WriteStartElement("sheetView")
                        xw.WriteAttributeString("workbookViewId", "0")
                        xw.WriteStartElement("pane")
                        xw.WriteAttributeString("ySplit", "1")
                        xw.WriteAttributeString("topLeftCell", "A2")
                        xw.WriteAttributeString("activePane", "bottomLeft")
                        xw.WriteAttributeString("state", "frozen")
                        xw.WriteEndElement()
                        xw.WriteEndElement()
                        xw.WriteEndElement()

                        xw.WriteStartElement("cols")
                        For c As Integer = 1 To 22
                            xw.WriteStartElement("col")
                            xw.WriteAttributeString("min", c.ToString())
                            xw.WriteAttributeString("max", c.ToString())
                            xw.WriteAttributeString("width", _colWidths(c - 1).ToString(Globalization.CultureInfo.InvariantCulture))
                            xw.WriteAttributeString("customWidth", "1")
                            xw.WriteEndElement()
                        Next
                        xw.WriteEndElement()

                        xw.WriteStartElement("sheetData")

                        ' Header row (Row 1)
                        xw.WriteStartElement("row")
                        xw.WriteAttributeString("r", "1")
                        For c As Integer = 1 To 22
                            WriteInlineStrCell(xw, GetColName(c) & "1", Headers22(c - 1), "1")
                        Next
                        xw.WriteEndElement()

                        ' Data rows (Row 2..N)
                        Dim rowNum As Integer = 2
                        If rows IsNot Nothing Then
                            For Each item In rows
                                xw.WriteStartElement("row")
                                xw.WriteAttributeString("r", rowNum.ToString())
                                Dim vals As String() = item.ToArray22()
                                For c As Integer = 1 To 19
                                    WriteInlineStrCell(xw, GetColName(c) & rowNum.ToString(), vals(c - 1), "2")
                                Next
                                ' T(20)=取込リンク(O+M), U(21)=現像後リンク(P+M), V(22)=RAWリンク(Q+M)
                                WriteFormulaCell(xw, "T" & rowNum.ToString(), BuildHyperlinkFormula("O", "M", rowNum), JoinBaseAndRel(item.ImportBaseFolder, item.RelativePath), "3")
                                WriteFormulaCell(xw, "U" & rowNum.ToString(), BuildHyperlinkFormula("P", "M", rowNum), JoinBaseAndRel(item.DevBaseFolder, item.RelativePath), "3")
                                WriteFormulaCell(xw, "V" & rowNum.ToString(), BuildHyperlinkFormula("Q", "M", rowNum), JoinBaseAndRel(item.RawBaseFolder, item.RelativePath), "3")
                                xw.WriteEndElement()
                                rowNum += 1
                            Next
                        End If

                        xw.WriteEndElement() ' sheetData
                        xw.WriteStartElement("autoFilter")
                        xw.WriteAttributeString("ref", "A1:V" & Math.Max(1, rowNum - 1).ToString())
                        xw.WriteEndElement()
                        xw.WriteEndElement() ' worksheet
                        xw.WriteEndDocument()
                    End Using
                End Using
            End Using
        End Sub

        ''' <summary>
        ''' ZIP書庫・エントリについてデータを書き出す。
        ''' </summary>
        Private Shared Sub WriteZipEntry(zip As ZipArchive, entryName As String, xmlText As String)
            Dim entry As ZipArchiveEntry = zip.CreateEntry(entryName, CompressionLevel.Fastest)
            Using sw As New StreamWriter(entry.Open(), EncodingHelper.Utf8NoBom)
                sw.Write(xmlText)
            End Using
        End Sub

        ''' <summary>
        ''' Inline・Str・セルについてデータを書き出す。
        ''' </summary>
        Private Shared Sub WriteInlineStrCell(xw As XmlWriter, cellRef As String, value As String, styleIdx As String)
            xw.WriteStartElement("c")
            xw.WriteAttributeString("r", cellRef)
            xw.WriteAttributeString("s", styleIdx)
            xw.WriteAttributeString("t", "inlineStr")
            xw.WriteStartElement("is")
            xw.WriteStartElement("t")
            Dim safe As String = CleanXmlText(value)
            If safe.StartsWith(" ") OrElse safe.EndsWith(" ") Then
                xw.WriteAttributeString("xml", "space", Nothing, "preserve")
            End If
            xw.WriteString(safe)
            xw.WriteEndElement()
            xw.WriteEndElement()
            xw.WriteEndElement()
        End Sub

        ''' <summary>
        ''' 数式・セルについてデータを書き出す。
        ''' </summary>
        Private Shared Sub WriteFormulaCell(xw As XmlWriter, cellRef As String, formula As String, cachedValue As String, styleIdx As String)
            xw.WriteStartElement("c")
            xw.WriteAttributeString("r", cellRef)
            xw.WriteAttributeString("s", styleIdx)
            xw.WriteAttributeString("t", "str")
            xw.WriteElementString("f", CleanXmlText(formula))
            xw.WriteElementString("v", CleanXmlText(cachedValue))
            xw.WriteEndElement()
        End Sub

        ''' <summary>
        ''' XML・文字列について不要データや文字列をクレンジングする。
        ''' </summary>
        Public Shared Function CleanXmlText(text As String) As String
            If String.IsNullOrEmpty(text) Then Return String.Empty
            Dim sb As New StringBuilder(text.Length)
            Dim i As Integer = 0
            While i < text.Length
                Dim c As Char = text(i)
                Dim code As Integer = AscW(c)
                If (code < &H20 AndAlso c <> ControlChars.Tab AndAlso c <> ControlChars.Lf AndAlso c <> ControlChars.Cr) OrElse code = &HFFFE OrElse code = &HFFFF Then
                    i += 1
                    Continue While
                End If
                If Char.IsHighSurrogate(c) Then
                    If i + 1 < text.Length AndAlso Char.IsLowSurrogate(text(i + 1)) Then
                        sb.Append(c)
                        sb.Append(text(i + 1))
                        i += 2
                        Continue While
                    End If
                    i += 1
                    Continue While
                End If
                If Char.IsLowSurrogate(c) Then
                    i += 1
                    Continue While
                End If
                sb.Append(c)
                i += 1
            End While
            Return sb.ToString()
        End Function

        ''' <summary>
        ''' Col・名称について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetColName(colIndex1Based As Integer) As String
            Dim name As String = ""
            Dim n As Integer = colIndex1Based
            While n > 0
                Dim m As Integer = (n - 1) Mod 26
                name = ChrW(65 + m) & name
                n = (n - 1) \ 26
            End While
            Return name
        End Function

        ''' <summary>
        ''' Col・インデックスについて文字列やデータを解析して構造化する。
        ''' </summary>
        Public Shared Function ParseColIndex(cellRef As String) As Integer
            If String.IsNullOrWhiteSpace(cellRef) Then Return 0
            Dim sum As Integer = 0
            For Each ch In cellRef
                If ch >= "A"c AndAlso ch <= "Z"c Then
                    sum = sum * 26 + (AscW(ch) - 64)
                ElseIf ch >= "a"c AndAlso ch <= "z"c Then
                    sum = sum * 26 + (AscW(ch) - 96)
                Else
                    Exit For
                End If
            Next
            Return sum
        End Function

        ''' <summary>
        ''' 台帳ツリービューアの末端行（データ行）に表示するフォルダ名ラベルを解決します。
        ''' 日付フォルダ配下に子・孫フォルダがある場合は日付以降の相対フォルダ名（例: "01_モデルA" / "01_モデルA\衣装2"）、
        ''' 日付直下や相対パス未設定時は FolderName 列・相対パス末尾・フォールバック値の順で返します。
        ''' </summary>
        Public Shared Function ResolveTreeFolderLabel(row As LedgerRow, Optional fallbackLabel As String = "") As String
            Dim fb As String = If(fallbackLabel, "")
            If row Is Nothing Then Return fb

            Dim rel As String = If(row.RelativePath, "").Trim().Trim("\"c, "/"c)
            If Not String.IsNullOrWhiteSpace(rel) Then
                Dim segs As String() = rel.Split(New Char() {"\"c, "/"c}, StringSplitOptions.RemoveEmptyEntries)
                If segs.Length > 0 Then
                    Dim dateIdx As Integer = -1
                    For i As Integer = 0 To segs.Length - 1
                        If ConfigService.IsDateFolderName(segs(i)) Then
                            dateIdx = i
                            Exit For
                        End If
                    Next
                    If dateIdx >= 0 AndAlso dateIdx < segs.Length - 1 Then
                        Return String.Join("\", segs.Skip(dateIdx + 1))
                    End If
                End If
            End If

            Dim folderName As String = If(row.FolderName, "").Trim()
            If Not String.IsNullOrWhiteSpace(folderName) Then
                Return folderName
            End If

            If Not String.IsNullOrWhiteSpace(rel) Then
                Dim leaf As String = Path.GetFileName(rel)
                If Not String.IsNullOrWhiteSpace(leaf) Then Return leaf
                Return rel
            End If

            Return fb
        End Function
    End Class

End Namespace
