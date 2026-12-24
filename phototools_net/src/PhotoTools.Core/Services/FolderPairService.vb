Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FolderPairService.vb
'   任意フォルダから取込元・RAW・現像後の3ルート対パス（FolderPair）および管理段階（作業用/完了後/長期アーカイブ）を解決する中核サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 任意フォルダから取込元・RAW・現像後の3ルート対パス（FolderPair）および管理段階（作業用/完了後/長期アーカイブ）を解決する中核サービス。
    ''' </summary>
    Public NotInheritable Class FolderPairService
        ''' <summary>
        ''' 静的ユーティリティクラス FolderPairService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _archivePeriodPrefix As New Regex("^(\d{4}年\\\d+期)\\(.+)$", RegexOptions.Compiled)

        ''' <summary>
        ''' 任意フォルダパスから Import / Developed / RAW の3ルートペアと相対パス（日付フォルダ起点）を解決
        ''' </summary>
        Public Shared Function ResolvePairedFolders(targetFolder As String, cfg As AppConfig) As FolderPair
            Dim pair As New FolderPair() With {
                .TargetFolder = ConfigService.NormalizeDirPath(targetFolder)
            }
            If String.IsNullOrWhiteSpace(pair.TargetFolder) OrElse cfg Is Nothing Then Return pair

            Dim relPath As String = ""
            Dim detectedStage As String = If(cfg.IsWorkingStageEnabled, "Working", "Completed")

            Dim rootChecks As New List(Of Tuple(Of String, String, String))()
            If cfg.IsWorkingStageEnabled Then
                rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportRoot2), "Import", "Working"))
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableRawWorkflow Then
                    rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawSaveRoot2), "Raw", "Working"))
                End If
            End If
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If cfg.EnableDevelopWorkflow Then
                rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.DevelopedRoot), "Dev", "Completed"))
            End If
            rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportRoot1), "Import", "Completed"))
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableRawWorkflow Then
                rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawSaveRoot), "Raw", "Completed"))
            End If
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableArchiveWorkflow Then
                ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                If cfg.EnableDevelopWorkflow Then
                    rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.DevelopedArchiveRoot), "Dev", "Archive"))
                End If
                rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportArchiveRoot), "Import", "Archive"))
                ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableRawWorkflow Then
                    rootChecks.Add(Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawArchiveRoot), "Raw", "Archive"))
                End If
            End If

            For Each rc In rootChecks
                Dim baseRoot As String = rc.Item1
                If String.IsNullOrWhiteSpace(baseRoot) Then Continue For
                Dim prefix As String = If(baseRoot.EndsWith("\"), baseRoot, baseRoot & "\")
                If pair.TargetFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then
                    Dim rawRel As String = pair.TargetFolder.Substring(prefix.Length).Trim("\"c)
                    detectedStage = rc.Item3
                    If detectedStage = "Archive" Then
                        Dim m As Match = _archivePeriodPrefix.Match(rawRel)
                        If m.Success Then
                            rawRel = m.Groups(2).Value
                        End If
                    End If
                    relPath = rawRel
                    Exit For
                End If
            Next

            If String.IsNullOrWhiteSpace(relPath) Then
                relPath = ExtractRelativeFromDateFolder(pair.TargetFolder)
            End If

            pair.RelativePath = relPath
            pair.StageName = detectedStage

            If Not String.IsNullOrWhiteSpace(relPath) Then
                Dim parts As String() = relPath.Split("\"c)
                pair.DateFolderName = parts(0)
                pair.IsDateRootMode = (parts.Length = 1 AndAlso ConfigService.IsDateFolderName(parts(0)))
                If parts.Length > 1 Then
                    pair.SubFolderRelative = String.Join("\", parts, 1, parts.Length - 1)
                End If
            End If

            ResolveStagePaths(pair, cfg)
            Return pair
        End Function

        ''' <summary>
        ''' 管理段階・Pathsについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Sub ResolveStagePaths(pair As FolderPair, cfg As AppConfig)
            Dim rel As String = pair.RelativePath
            If String.IsNullOrWhiteSpace(rel) Then Return

            Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(pair.DateFolderName)
            Dim periodSub As String = If(dt.HasValue, ConfigService.GetArchiveSubPathForDate(dt.Value, cfg), "")

            ' Developed
            If cfg.EnableDevelopWorkflow Then
                Dim devCands As New List(Of String)()
                If Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then devCands.Add(cfg.DevelopedRoot)
                ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableArchiveWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.DevelopedArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                    devCands.Add(Path.Combine(cfg.DevelopedArchiveRoot, periodSub))
                End If
                PickBestExistingOrDefault(devCands, rel, pair.DevBaseRoot, pair.DevFolder)
            Else
                pair.DevBaseRoot = ""
                pair.DevFolder = ""
            End If

            ' Import
            Dim impCands As New List(Of String)()
            If cfg.IsWorkingStageEnabled AndAlso pair.StageName = "Working" Then
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then impCands.Add(cfg.ImportRoot2)
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then impCands.Add(cfg.ImportRoot1)
            Else
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then impCands.Add(cfg.ImportRoot1)
                If cfg.IsWorkingStageEnabled AndAlso Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then impCands.Add(cfg.ImportRoot2)
            End If
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If cfg.EnableArchiveWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                impCands.Add(Path.Combine(cfg.ImportArchiveRoot, periodSub))
            End If
            PickBestExistingOrDefault(impCands, rel, pair.ImportBaseRoot, pair.ImportFolder)

            ' RAW
            If cfg.EnableRawWorkflow Then
                Dim rawCands As New List(Of String)()
                If cfg.IsWorkingStageEnabled AndAlso pair.StageName = "Working" Then
                    If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2) Then rawCands.Add(cfg.RawSaveRoot2)
                    If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot) Then rawCands.Add(cfg.RawSaveRoot)
                Else
                    If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot) Then rawCands.Add(cfg.RawSaveRoot)
                    If cfg.IsWorkingStageEnabled AndAlso Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2) Then rawCands.Add(cfg.RawSaveRoot2)
                End If
                ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
                If cfg.EnableArchiveWorkflow AndAlso Not String.IsNullOrWhiteSpace(cfg.RawArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                    rawCands.Add(Path.Combine(cfg.RawArchiveRoot, periodSub))
                End If
                PickBestExistingOrDefault(rawCands, rel, pair.RawBaseRoot, pair.RawFolder)
            Else
                pair.RawBaseRoot = ""
                pair.RawFolder = ""
            End If
        End Sub

        ''' <summary>
        ''' Pick・Best・既存・既定値に関する処理を実行する。
        ''' </summary>
        Private Shared Sub PickBestExistingOrDefault(baseCandidates As List(Of String), relPath As String, ByRef outBase As String, ByRef outFull As String)
            outBase = ""
            outFull = ""
            For Each b In baseCandidates
                Dim normB As String = ConfigService.NormalizeDirPath(b)
                Dim full As String = Path.Combine(normB, relPath)
                If Directory.Exists(full) Then
                    outBase = normB
                    outFull = full
                    Return
                End If
            Next
            If baseCandidates.Count > 0 Then
                Dim firstB As String = ConfigService.NormalizeDirPath(baseCandidates(0))
                outBase = firstB
                outFull = Path.Combine(firstB, relPath)
            End If
        End Sub

        ''' <summary>
        ''' 相対・撮影日・フォルダについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractRelativeFromDateFolder(fullPath As String) As String
            Dim segments As New List(Of String)()
            Dim curr As String = fullPath.TrimEnd("\"c)
            For i As Integer = 0 To 6
                If String.IsNullOrWhiteSpace(curr) Then Exit For
                Dim leaf As String = Path.GetFileName(curr)
                segments.Insert(0, leaf)
                If ConfigService.IsDateFolderName(leaf) Then
                    Return String.Join("\", segments)
                End If
                Dim p As String = Path.GetDirectoryName(curr)
                If String.IsNullOrWhiteSpace(p) OrElse p = curr Then Exit For
                curr = p
            Next
            Return Path.GetFileName(fullPath.TrimEnd("\"c))
        End Function

        ''' <summary>
        ''' 写真情報.txt をペア解決された実在フォルダへ同時保存し、22列 Excel 台帳および各種履歴を更新
        ''' </summary>
        Public Shared Sub SavePhotoInfoAndSyncLedger(doc As PhotoInfoDocument, pair As FolderPair, cfg As AppConfig)
            If doc Is Nothing OrElse pair Is Nothing OrElse cfg Is Nothing Then Return

            Dim targets As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrWhiteSpace(pair.TargetFolder) AndAlso Directory.Exists(pair.TargetFolder) Then
                targets.Add(pair.TargetFolder)
            End If
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If cfg.EnableDevelopWorkflow AndAlso Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder) Then
                targets.Add(pair.DevFolder)
            End If
            If Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder) Then
                targets.Add(pair.ImportFolder)
            End If
            If targets.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(pair.TargetFolder) Then
                Directory.CreateDirectory(pair.TargetFolder)
                targets.Add(pair.TargetFolder)
            End If

            For Each folder In targets
                PhotoInfoService.Write(doc, Path.Combine(folder, PhotoInfoService.PhotoInfoFileName))
                If cfg.EnableFolderInfoTip Then
                    FolderInfoTipService.ApplyFromPhotoInfo(folder, doc, cfg)
                End If
            Next

            ' 履歴更新（衣装・モデル候補を保持）
            Dim savedSceneWithPerson As Boolean = False
            For Each p In doc.Persons
                If Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                    SceneService.UpsertSceneHistoryEntry(cfg.SceneHistoryPath, doc.Category, doc.EventName, p.Name, p.CostumeOrChar, doc.ShootDate)
                    savedSceneWithPerson = True
                End If
                If Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) Then
                    XHistoryService.UpsertHistory(cfg.XHistoryPath, p.Name, p.XAccount, doc.ShootDate, p.CostumeOrChar)
                End If
            Next
            If Not savedSceneWithPerson AndAlso Not String.IsNullOrWhiteSpace(doc.EventName) Then
                SceneService.UpsertSceneHistoryEntry(cfg.SceneHistoryPath, doc.Category, doc.EventName, "", "", doc.ShootDate)
            End If

            ' SQLite即時保存 ＋ Excel 台帳はバックグラウンドでデバウンス自動同期
            HybridSyncService.SyncPhotoInfoToDbAndExcel(doc, pair, cfg)
        End Sub

        ''' <summary>
        ''' MEGAリンクのみ更新する際の軽量保存（写真情報.txt と SQLite のみ即時更新し、
        ''' 重い Excel 全行再書込・desktop.ini・履歴更新を省略してバックグラウンド一括同期へ委ねます）。
        ''' </summary>
        Public Shared Sub SaveMegaLinkQuietly(doc As PhotoInfoDocument, pair As FolderPair, cfg As AppConfig)
            If doc Is Nothing OrElse pair Is Nothing OrElse cfg Is Nothing Then Return

            Dim targets As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrWhiteSpace(pair.TargetFolder) AndAlso Directory.Exists(pair.TargetFolder) Then
                targets.Add(pair.TargetFolder)
            End If
            If Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder) Then
                targets.Add(pair.DevFolder)
            End If
            If Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder) Then
                targets.Add(pair.ImportFolder)
            End If

            For Each folder In targets
                Dim infoPath As String = Path.Combine(folder, PhotoInfoService.PhotoInfoFileName)
                MegaBackgroundQueueService.RegisterSelfWrittenFile(infoPath)
                PhotoInfoService.Write(doc, infoPath)
            Next

            Try
                SqliteDbService.UpsertPhotoInfoToDb(doc, pair, cfg)
            Catch ex As Exception
                AppLogger.WriteError("FolderPairService", ex, "SaveMegaLinkQuietly.UpsertPhotoInfoToDb")
            End Try

            ' Excel 全行再書込は1件ごとに行わず、保留フラグを立ててバックグラウンドで自動統合反映する
            HybridSyncService.MarkExcelSyncPending(cfg, True)
            HybridSyncService.ScheduleBackgroundExcelSync(cfg, delayMs:=8000)
        End Sub

        ''' <summary>
        ''' 同じ撮影日フォルダ配下（Dev / Import 統合・重複排除）の編集対象フォルダを自然順・階層順で列挙
        ''' </summary>
        Public Shared Function EnumerateSameDayFolders(pair As FolderPair, cfg As AppConfig) As List(Of SameDayFolderItem)
            Dim result As New List(Of SameDayFolderItem)()
            If pair Is Nothing Then Return result

            Dim dateName As String = If(pair.DateFolderName, "").Trim()
            Dim targetNorm As String = ConfigService.NormalizeDirPath(pair.TargetFolder)

            If String.IsNullOrWhiteSpace(dateName) OrElse Not ConfigService.IsDateFolderName(dateName) Then
                If Not String.IsNullOrWhiteSpace(targetNorm) AndAlso Directory.Exists(targetNorm) Then
                    result.Add(BuildSameDayFolderItem("", targetNorm, "", Path.GetFileName(targetNorm), 0, True))
                End If
                Return result
            End If

            Dim useDev As Boolean = (cfg Is Nothing OrElse cfg.EnableDevelopWorkflow)
            Dim devDateDir As String = If(useDev, ResolveDateRootDirFromPair(pair.DevBaseRoot, pair.DevFolder, pair.SubFolderRelative, dateName), "")
            Dim impDateDir As String = ResolveDateRootDirFromPair(pair.ImportBaseRoot, pair.ImportFolder, pair.SubFolderRelative, dateName)
            Dim fallbackDateDir As String = ResolveDateRootDirFromPair("", targetNorm, pair.SubFolderRelative, dateName)

            Dim scanRoots As New List(Of String)()
            If useDev Then
                AddUniqueExistingDir(scanRoots, devDateDir)
                AddUniqueExistingDir(scanRoots, impDateDir)
            Else
                AddUniqueExistingDir(scanRoots, impDateDir)
            End If
            AddUniqueExistingDir(scanRoots, fallbackDateDir)

            If scanRoots.Count = 0 Then
                If Not String.IsNullOrWhiteSpace(targetNorm) AndAlso Directory.Exists(targetNorm) Then
                    result.Add(BuildSameDayFolderItem(If(pair.SubFolderRelative, ""), targetNorm, "", Path.GetFileName(targetNorm), If(pair.IsDateRootMode, 0, 1), pair.IsDateRootMode))
                End If
                Return result
            End If

            Dim childPaths As New Dictionary(Of String, Tuple(Of String, String))(StringComparer.OrdinalIgnoreCase)
            Dim grandMap As New Dictionary(Of String, Dictionary(Of String, Tuple(Of String, String)))(StringComparer.OrdinalIgnoreCase)

            For Each rootDir In scanRoots
                Dim isDevRoot As Boolean = (Not String.IsNullOrWhiteSpace(devDateDir) AndAlso String.Equals(rootDir, devDateDir, StringComparison.OrdinalIgnoreCase))
                For Each childDir In SafeGetSubDirectories(rootDir)
                    Dim childName As String = Path.GetFileName(childDir)
                    If IsIgnoredSubFolder(childDir, childName) Then Continue For

                    Dim existingChild As Tuple(Of String, String) = Nothing
                    If Not childPaths.TryGetValue(childName, existingChild) Then
                        childPaths(childName) = Tuple.Create(childDir, If(isDevRoot, "", childDir))
                    ElseIf isDevRoot Then
                        childPaths(childName) = Tuple.Create(childDir, existingChild.Item2)
                    ElseIf String.IsNullOrWhiteSpace(existingChild.Item2) Then
                        childPaths(childName) = Tuple.Create(existingChild.Item1, childDir)
                    End If

                    Dim gDict As Dictionary(Of String, Tuple(Of String, String)) = Nothing
                    If Not grandMap.TryGetValue(childName, gDict) Then
                        gDict = New Dictionary(Of String, Tuple(Of String, String))(StringComparer.OrdinalIgnoreCase)
                        grandMap(childName) = gDict
                    End If

                    For Each grandDir In SafeGetSubDirectories(childDir)
                        Dim grandName As String = Path.GetFileName(grandDir)
                        If IsIgnoredSubFolder(grandDir, grandName) Then Continue For

                        Dim existingGrand As Tuple(Of String, String) = Nothing
                        If Not gDict.TryGetValue(grandName, existingGrand) Then
                            gDict(grandName) = Tuple.Create(grandDir, If(isDevRoot, "", grandDir))
                        ElseIf isDevRoot Then
                            gDict(grandName) = Tuple.Create(grandDir, existingGrand.Item2)
                        ElseIf String.IsNullOrWhiteSpace(existingGrand.Item2) Then
                            gDict(grandName) = Tuple.Create(existingGrand.Item1, grandDir)
                        End If
                    Next
                Next
            Next

            Dim dateRootPreferred As String = scanRoots(0)
            Dim dateRootAlt As String = If(scanRoots.Count > 1, scanRoots(1), "")
            Dim dateRootHasInfo As Boolean = scanRoots.Any(Function(r) File.Exists(Path.Combine(r, PhotoInfoService.PhotoInfoFileName)))
            If pair.IsDateRootMode OrElse dateRootHasInfo OrElse childPaths.Count = 0 Then
                result.Add(BuildSameDayFolderItem("", dateRootPreferred, dateRootAlt, dateName, 0, True))
            End If

            Dim sortedChildren As New List(Of String)(childPaths.Keys)
            sortedChildren.Sort(AddressOf CompareNaturalFolderName)

            For Each childName In sortedChildren
                Dim chPaths As Tuple(Of String, String) = childPaths(childName)
                result.Add(BuildSameDayFolderItem(childName, chPaths.Item1, chPaths.Item2, childName, 1, False))

                Dim gDict As Dictionary(Of String, Tuple(Of String, String)) = Nothing
                If grandMap.TryGetValue(childName, gDict) AndAlso gDict.Count > 0 Then
                    Dim sortedGrands As New List(Of String)(gDict.Keys)
                    sortedGrands.Sort(AddressOf CompareNaturalFolderName)
                    For Each grandName In sortedGrands
                        Dim grPaths As Tuple(Of String, String) = gDict(grandName)
                        Dim relSub As String = childName & "\" & grandName
                        result.Add(BuildSameDayFolderItem(relSub, grPaths.Item1, grPaths.Item2, grandName, 2, False))
                    Next
                End If
            Next

            Return result
        End Function

        ''' <summary>
        ''' 同日フォルダ一覧から現在表示中フォルダのインデックスを解決する
        ''' </summary>
        Public Shared Function FindSameDayFolderIndex(items As IList(Of SameDayFolderItem), pair As FolderPair, Optional fallbackFolderPath As String = "") As Integer
            If items Is Nothing OrElse items.Count = 0 Then Return -1

            Dim curRel As String = ""
            Dim isDateRoot As Boolean = False
            If pair IsNot Nothing Then
                isDateRoot = pair.IsDateRootMode
                curRel = If(pair.SubFolderRelative, "").Trim("\"c, "/"c)
            End If

            If isDateRoot OrElse String.IsNullOrWhiteSpace(curRel) Then
                For i As Integer = 0 To items.Count - 1
                    If items(i).IsDateRoot Then Return i
                Next
            End If

            If Not String.IsNullOrWhiteSpace(curRel) Then
                For i As Integer = 0 To items.Count - 1
                    If String.Equals(items(i).RelativeSubPath, curRel, StringComparison.OrdinalIgnoreCase) Then
                        Return i
                    End If
                Next
            End If

            Dim normFallback As String = ConfigService.NormalizeDirPath(fallbackFolderPath)
            If Not String.IsNullOrWhiteSpace(normFallback) Then
                For i As Integer = 0 To items.Count - 1
                    If String.Equals(ConfigService.NormalizeDirPath(items(i).FullPath), normFallback, StringComparison.OrdinalIgnoreCase) Then
                        Return i
                    End If
                Next
            End If

            Return -1
        End Function

        ''' <summary>
        ''' プロパティ画面のフォルダ切替ドロップダウン用表示ラベルを生成
        ''' </summary>
        Public Shared Function FormatSameDayFolderLabel(item As SameDayFolderItem, index As Integer, totalCount As Integer) As String
            If item Is Nothing Then Return ""
            Dim pos As String = String.Format("[{0}/{1}] ", index + 1, Math.Max(1, totalCount))
            Dim namePart As String
            If item.IsDateRoot Then
                namePart = "[日付フォルダ] " & item.LeafName
            ElseIf item.Depth >= 2 Then
                namePart = "  └ " & item.RelativeSubPath
            Else
                namePart = item.LeafName
            End If

            Dim badge As String
            If item.IsSent Then
                badge = " [送付済]"
            ElseIf item.HasModelName Then
                badge = " [入力済]"
            ElseIf item.HasPhotoInfo Then
                badge = " [作成済]"
            Else
                badge = " [未入力]"
            End If

            Return pos & namePart & badge
        End Function

        ''' <summary>
        ''' 撮影日・ルート・ディレクトリ・3ルート対について対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveDateRootDirFromPair(baseRoot As String, fullFolder As String, subFolderRelative As String, dateName As String) As String
            If Not String.IsNullOrWhiteSpace(baseRoot) AndAlso Not String.IsNullOrWhiteSpace(dateName) Then
                Dim cand As String = ConfigService.NormalizeDirPath(Path.Combine(baseRoot, dateName))
                If Directory.Exists(cand) Then Return cand
            End If
            If Not String.IsNullOrWhiteSpace(fullFolder) AndAlso Not String.IsNullOrWhiteSpace(dateName) Then
                Dim curr As String = ConfigService.NormalizeDirPath(fullFolder)
                If Not String.IsNullOrWhiteSpace(subFolderRelative) Then
                    Dim subNorm As String = subFolderRelative.Trim("\"c, "/"c)
                    Dim depth As Integer = subNorm.Split("\"c).Length
                    For i As Integer = 1 To depth
                        If String.IsNullOrWhiteSpace(curr) Then Exit For
                        curr = Path.GetDirectoryName(curr)
                    Next
                End If
                If Not String.IsNullOrWhiteSpace(curr) AndAlso Directory.Exists(curr) AndAlso
                   String.Equals(Path.GetFileName(curr), dateName, StringComparison.OrdinalIgnoreCase) Then
                    Return curr
                End If
            End If
            Return ""
        End Function

        ''' <summary>
        ''' 一意・既存・ディレクトリについて項目を追加する。
        ''' </summary>
        Private Shared Sub AddUniqueExistingDir(targetList As List(Of String), dirPath As String)
            Dim norm As String = ConfigService.NormalizeDirPath(dirPath)
            If String.IsNullOrWhiteSpace(norm) OrElse Not Directory.Exists(norm) Then Return
            For Each existing In targetList
                If String.Equals(existing, norm, StringComparison.OrdinalIgnoreCase) Then Return
            Next
            targetList.Add(norm)
        End Sub

        ''' <summary>
        ''' 安全・Get・サブ・Directoriesに関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetSubDirectories(dirPath As String) As String()
            Try
                If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return Array.Empty(Of String)()
                Return Directory.GetDirectories(dirPath)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function

        ''' <summary>
        ''' Ignored・サブ・フォルダが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsIgnoredSubFolder(fullPath As String, leafName As String) As Boolean
            If String.IsNullOrWhiteSpace(leafName) Then Return True
            If leafName.StartsWith(".", StringComparison.Ordinal) Then Return True
            If String.Equals(leafName, "backup", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(leafName, "_backup", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(leafName, "$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(leafName, "System Volume Information", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
            Try
                Dim attr As FileAttributes = File.GetAttributes(fullPath)
                ' 注意: desktop.ini による InfoTip カスタマイズフォルダは ReadOnly/System 属性が付くため Hidden のみ除外する
                If (attr And FileAttributes.Hidden) = FileAttributes.Hidden Then
                    Return True
                End If
            Catch
            End Try
            Return False
        End Function

        ''' <summary>
        ''' Same・Day・フォルダ・項目について必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function BuildSameDayFolderItem(relSubPath As String,
                                                       primaryPath As String,
                                                       secondaryPath As String,
                                                       leafName As String,
                                                       depth As Integer,
                                                       isDateRoot As Boolean) As SameDayFolderItem
            Dim item As New SameDayFolderItem() With {
                .RelativeSubPath = If(relSubPath, ""),
                .FullPath = ConfigService.NormalizeDirPath(primaryPath),
                .LeafName = If(leafName, ""),
                .Depth = depth,
                .IsDateRoot = isDateRoot
            }

            Dim infoDir As String = ""
            If Not String.IsNullOrWhiteSpace(primaryPath) AndAlso File.Exists(Path.Combine(primaryPath, PhotoInfoService.PhotoInfoFileName)) Then
                infoDir = primaryPath
            ElseIf Not String.IsNullOrWhiteSpace(secondaryPath) AndAlso File.Exists(Path.Combine(secondaryPath, PhotoInfoService.PhotoInfoFileName)) Then
                infoDir = secondaryPath
            End If

            If Not String.IsNullOrWhiteSpace(infoDir) Then
                item.HasPhotoInfo = True
                Try
                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(infoDir)
                    If doc IsNot Nothing Then
                        item.IsSent = doc.IsSent
                        If doc.Persons IsNot Nothing Then
                            Dim names As New List(Of String)()
                            For Each p In doc.Persons
                                Dim nm As String = PhotoInfoService.CleanModelName(p.Name)
                                If Not String.IsNullOrWhiteSpace(nm) Then names.Add(nm)
                            Next
                            If names.Count > 0 Then
                                item.HasModelName = True
                                item.ModelSummary = If(names.Count = 1, names(0), String.Format("{0} 他{1}名", names(0), names.Count - 1))
                            End If
                        End If
                    End If
                Catch
                End Try
            End If

            Return item
        End Function

        ''' <summary>
        ''' Natural・フォルダ・名称について対象同士の差分を比較する。
        ''' </summary>
        Public Shared Function CompareNaturalFolderName(a As String, b As String) As Integer
            Dim sa As String = If(a, "")
            Dim sb As String = If(b, "")
            Dim ia As Integer = 0
            Dim ib As Integer = 0

            While ia < sa.Length AndAlso ib < sb.Length
                Dim ca As Char = sa(ia)
                Dim cb As Char = sb(ib)
                If Char.IsDigit(ca) AndAlso Char.IsDigit(cb) Then
                    Dim saStart As Integer = ia
                    While ia < sa.Length AndAlso Char.IsDigit(sa(ia))
                        ia += 1
                    End While
                    Dim sbStart As Integer = ib
                    While ib < sb.Length AndAlso Char.IsDigit(sb(ib))
                        ib += 1
                    End While

                    Dim naStr As String = sa.Substring(saStart, ia - saStart).TrimStart("0"c)
                    Dim nbStr As String = sb.Substring(sbStart, ib - sbStart).TrimStart("0"c)
                    Dim cmpLen As Integer = naStr.Length.CompareTo(nbStr.Length)
                    If cmpLen <> 0 Then Return cmpLen
                    Dim cmpVal As Integer = String.Compare(naStr, nbStr, StringComparison.Ordinal)
                    If cmpVal <> 0 Then Return cmpVal
                Else
                    Dim cmpChar As Integer = String.Compare(ca.ToString(), cb.ToString(), StringComparison.OrdinalIgnoreCase)
                    If cmpChar <> 0 Then Return cmpChar
                    ia += 1
                    ib += 1
                End If
            End While

            Return sa.Length.CompareTo(sb.Length)
        End Function
    End Class

End Namespace
