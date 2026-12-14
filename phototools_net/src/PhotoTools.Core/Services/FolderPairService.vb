Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Models

Namespace Services

    Public NotInheritable Class FolderPairService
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
            Dim detectedStage As String = "Working"

            Dim rootChecks As New List(Of Tuple(Of String, String, String))() From {
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportRoot2), "Import", "Working"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawSaveRoot2), "Raw", "Working"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.DevelopedRoot), "Dev", "Completed"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportRoot1), "Import", "Completed"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawSaveRoot), "Raw", "Completed"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.DevelopedArchiveRoot), "Dev", "Archive"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.ImportArchiveRoot), "Import", "Archive"),
                Tuple.Create(ConfigService.NormalizeDirPath(cfg.RawArchiveRoot), "Raw", "Archive")
            }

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

        Private Shared Sub ResolveStagePaths(pair As FolderPair, cfg As AppConfig)
            Dim rel As String = pair.RelativePath
            If String.IsNullOrWhiteSpace(rel) Then Return

            Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(pair.DateFolderName)
            Dim periodSub As String = If(dt.HasValue, ConfigService.GetArchiveSubPathForDate(dt.Value, cfg), "")

            ' Developed
            Dim devCands As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then devCands.Add(cfg.DevelopedRoot)
            If Not String.IsNullOrWhiteSpace(cfg.DevelopedArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                devCands.Add(Path.Combine(cfg.DevelopedArchiveRoot, periodSub))
            End If
            PickBestExistingOrDefault(devCands, rel, pair.DevBaseRoot, pair.DevFolder)

            ' Import
            Dim impCands As New List(Of String)()
            If pair.StageName = "Working" Then
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then impCands.Add(cfg.ImportRoot2)
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then impCands.Add(cfg.ImportRoot1)
            Else
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then impCands.Add(cfg.ImportRoot1)
                If Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then impCands.Add(cfg.ImportRoot2)
            End If
            If Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                impCands.Add(Path.Combine(cfg.ImportArchiveRoot, periodSub))
            End If
            PickBestExistingOrDefault(impCands, rel, pair.ImportBaseRoot, pair.ImportFolder)

            ' RAW
            Dim rawCands As New List(Of String)()
            If pair.StageName = "Working" Then
                If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2) Then rawCands.Add(cfg.RawSaveRoot2)
                If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot) Then rawCands.Add(cfg.RawSaveRoot)
            Else
                If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot) Then rawCands.Add(cfg.RawSaveRoot)
                If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2) Then rawCands.Add(cfg.RawSaveRoot2)
            End If
            If Not String.IsNullOrWhiteSpace(cfg.RawArchiveRoot) AndAlso Not String.IsNullOrWhiteSpace(periodSub) Then
                rawCands.Add(Path.Combine(cfg.RawArchiveRoot, periodSub))
            End If
            PickBestExistingOrDefault(rawCands, rel, pair.RawBaseRoot, pair.RawFolder)
        End Sub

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
            If Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder) Then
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

            ' 履歴更新（PS版互換の衣装・モデル候補を保持）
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

            ' 22列 Excel 台帳更新
            ExcelLedgerService.UpsertPhotoInfoRows(doc, pair, cfg)
        End Sub
    End Class

End Namespace
