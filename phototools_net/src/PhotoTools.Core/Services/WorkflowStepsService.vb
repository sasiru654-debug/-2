Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 WorkflowStepsService.vb
'   日次ワークフローの各ステップ（SD取込・RAW分離＆フォルダ構成複製・現像後仕分け・枚数比較・削除・段階移動）の実処理を担うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' DailyWorkflow Step 1〜5 および 3ルート子フォルダ一括リネーム同期ロジック
    ''' </summary>
    Public NotInheritable Class WorkflowStepsService
        ''' <summary>
        ''' 静的ユーティリティクラス WorkflowStepsService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>Step 1: 連番仕分けフォルダ（01, 02, ...）を作成</summary>
        Public Shared Function ExecuteStep1CreateFolders(importDateFolder As String, count As Integer, Optional startNumber As Integer = 1) As List(Of String)
            Dim created As New List(Of String)()
            If String.IsNullOrWhiteSpace(importDateFolder) OrElse count <= 0 Then Return created
            If Not Directory.Exists(importDateFolder) Then Directory.CreateDirectory(importDateFolder)

            For i As Integer = 0 To count - 1
                Dim name As String = (startNumber + i).ToString("00")
                Dim full As String = Path.Combine(importDateFolder, name)
                If Not Directory.Exists(full) Then
                    Directory.CreateDirectory(full)
                    created.Add(full)
                End If
            Next
            Return created
        End Function

        ''' <summary>Step 2/3: 取込元から RAW ファイルを RAW 保存先へ移動し、フォルダ構成を RAW・現像後へ複製</summary>
        Public Shared Function ExecuteStep2DistributeRawAndCloneStructure(importDateFolder As String, rawDateFolder As String, devDateFolder As String, cfg As AppConfig) As Tuple(Of Integer, Integer)
            Dim movedRawCount As Integer = 0
            Dim createdDirs As Integer = 0
            If String.IsNullOrWhiteSpace(importDateFolder) OrElse Not Directory.Exists(importDateFolder) Then
                Return Tuple.Create(0, 0)
            End If
            Dim hasRawRoot As Boolean = (cfg Is Nothing OrElse cfg.EnableRawWorkflow) AndAlso Not String.IsNullOrWhiteSpace(rawDateFolder)
            Dim hasDevRoot As Boolean = (cfg Is Nothing OrElse cfg.EnableDevelopWorkflow) AndAlso Not String.IsNullOrWhiteSpace(devDateFolder)
            If hasRawRoot AndAlso Not Directory.Exists(rawDateFolder) Then Directory.CreateDirectory(rawDateFolder)
            If hasDevRoot AndAlso Not Directory.Exists(devDateFolder) Then Directory.CreateDirectory(devDateFolder)

            Dim allDirs As New List(Of String)() From {importDateFolder}
            allDirs.AddRange(Directory.GetDirectories(importDateFolder, "*", SearchOption.AllDirectories))

            For Each srcDir In allDirs
                Dim rel As String = If(srcDir.Length > importDateFolder.Length, srcDir.Substring(importDateFolder.Length).TrimStart("\"c), "")
                Dim dstRawDir As String = If(hasRawRoot, If(String.IsNullOrWhiteSpace(rel), rawDateFolder, Path.Combine(rawDateFolder, rel)), "")
                Dim dstDevDir As String = If(hasDevRoot, If(String.IsNullOrWhiteSpace(rel), devDateFolder, Path.Combine(devDateFolder, rel)), "")

                If hasRawRoot AndAlso Not Directory.Exists(dstRawDir) Then
                    Directory.CreateDirectory(dstRawDir)
                    createdDirs += 1
                End If
                If hasDevRoot AndAlso Not Directory.Exists(dstDevDir) Then
                    Directory.CreateDirectory(dstDevDir)
                    createdDirs += 1
                End If

                If hasRawRoot Then
                    For Each f In Directory.GetFiles(srcDir)
                        Dim ext As String = Path.GetExtension(f)
                        If cfg.IsRawExtension(ext) Then
                            Dim dstFile As String = Path.Combine(dstRawDir, Path.GetFileName(f))
                            If File.Exists(dstFile) Then File.Delete(dstFile)
                            File.Move(f, dstFile)
                            movedRawCount += 1
                        End If
                    Next
                End If
            Next

            Return Tuple.Create(movedRawCount, createdDirs)
        End Function

        ''' <summary>
        ''' RAW移動・複製前に、取込元配下でファイルが1件も含まれない空サブフォルダ一覧（相対パス）を検出する。
        ''' 既にRAW側または現像後側にファイルが存在するフォルダは誤削除防止のため除外する。
        ''' </summary>
        Public Shared Function FindEmptySubFoldersForStep2(importDateFolder As String,
                                                           rawDateFolder As String,
                                                           devDateFolder As String) As List(Of String)
            Dim result As New List(Of String)()
            If String.IsNullOrWhiteSpace(importDateFolder) OrElse Not Directory.Exists(importDateFolder) Then
                Return result
            End If

            Dim normImp As String = ConfigService.NormalizeDirPath(importDateFolder)
            Dim normRaw As String = ConfigService.NormalizeDirPath(rawDateFolder)
            Dim normDev As String = ConfigService.NormalizeDirPath(devDateFolder)

            Dim subDirs As String()
            Try
                subDirs = Directory.GetDirectories(normImp, "*", SearchOption.AllDirectories)
            Catch
                Return result
            End Try

            For Each subDir In subDirs
                Try
                    Dim di As New DirectoryInfo(subDir)
                    If (di.Attributes And FileAttributes.Hidden) = FileAttributes.Hidden Then Continue For
                    If (di.Attributes And FileAttributes.System) = FileAttributes.System Then Continue For
                Catch
                    Continue For
                End Try

                Dim rel As String = If(subDir.Length > normImp.Length, subDir.Substring(normImp.Length).TrimStart("\"c, "/"c), "")
                If String.IsNullOrWhiteSpace(rel) Then Continue For

                If Not IsDirectoryTreeEmptyOfFiles(subDir) Then Continue For

                If Not String.IsNullOrWhiteSpace(normRaw) Then
                    Dim rawSub As String = Path.Combine(normRaw, rel)
                    If Directory.Exists(rawSub) AndAlso Not IsDirectoryTreeEmptyOfFiles(rawSub) Then Continue For
                End If

                If Not String.IsNullOrWhiteSpace(normDev) Then
                    Dim devSub As String = Path.Combine(normDev, rel)
                    If Directory.Exists(devSub) AndAlso Not IsDirectoryTreeEmptyOfFiles(devSub) Then Continue For
                End If

                result.Add(rel)
            Next

            result.Sort(AddressOf ImportSortService.NaturalCompareStrings)
            Return result
        End Function

        ''' <summary>
        ''' ディレクトリ・フォルダツリー・空・ファイル群が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsDirectoryTreeEmptyOfFiles(dirPath As String) As Boolean
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return True
            Try
                Return Not Directory.EnumerateFiles(dirPath, "*", SearchOption.AllDirectories).Any()
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' 確認済みの空サブフォルダを深い階層から安全に削除する（取込元に加え、RAW・現像後に同名の空フォルダがあれば併せて整理）。
        ''' ファイルまたは未選択の子フォルダが残っている場合は安全のため削除しない。
        ''' </summary>
        Public Shared Function DeleteEmptySubFoldersForStep2(importDateFolder As String,
                                                             rawDateFolder As String,
                                                             devDateFolder As String,
                                                             emptyRelPaths As IEnumerable(Of String),
                                                             Optional ByRef errors As List(Of String) = Nothing) As Integer
            If errors Is Nothing Then errors = New List(Of String)()
            If String.IsNullOrWhiteSpace(importDateFolder) OrElse emptyRelPaths Is Nothing Then Return 0

            Dim normImp As String = ConfigService.NormalizeDirPath(importDateFolder)
            Dim normRaw As String = ConfigService.NormalizeDirPath(rawDateFolder)
            Dim normDev As String = ConfigService.NormalizeDirPath(devDateFolder)

            Dim uniqueRels As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each rawRel In emptyRelPaths
                Dim cleanRel As String = If(rawRel, "").Trim().Trim("\"c, "/"c)
                If Not String.IsNullOrWhiteSpace(cleanRel) Then
                    uniqueRels.Add(cleanRel)
                End If
            Next

            Dim sortedDeepFirst As List(Of String) = uniqueRels.
                OrderByDescending(Function(r) r.Length).
                ThenBy(Function(r) r, StringComparer.OrdinalIgnoreCase).
                ToList()

            Dim deletedCount As Integer = 0
            For Each rel In sortedDeepFirst
                Dim impDir As String = Path.Combine(normImp, rel)
                If Directory.Exists(impDir) Then
                    Try
                        If Not Directory.EnumerateFileSystemEntries(impDir).Any() Then
                            Directory.Delete(impDir, False)
                            deletedCount += 1
                        End If
                    Catch ex As Exception
                        errors.Add(String.Format("{0}: {1}", rel, ex.Message))
                        Continue For
                    End Try
                End If

                ' RAW・現像後側に既に同名の完全空フォルダが存在していれば併せて整理
                For Each otherRoot In New String() {normRaw, normDev}
                    If String.IsNullOrWhiteSpace(otherRoot) OrElse Not Directory.Exists(otherRoot) Then Continue For
                    Dim otherDir As String = Path.Combine(otherRoot, rel)
                    If Directory.Exists(otherDir) Then
                        Try
                            If Not Directory.EnumerateFileSystemEntries(otherDir).Any() Then
                                Directory.Delete(otherDir, False)
                            End If
                        Catch
                        End Try
                    End If
                Next
            Next

            Return deletedCount
        End Function

        ''' <summary>Step 3: 現像後直下に出力された画像を RAW フォルダ構成に照合して自動振分（メタデータTXT除外・上書き制御・保留理由記録）</summary>
        Public Shared Function ExecuteStep3SweepOnce(devDateFolder As String, rawDateFolder As String, cfg As AppConfig, allowOverwrite As Boolean, fileCache As Dictionary(Of String, String)) As Step3SweepResult
            Dim res As New Step3SweepResult()
            If String.IsNullOrWhiteSpace(devDateFolder) OrElse Not Directory.Exists(devDateFolder) Then Return res

            ' RAW ベース名 → 相対サブフォルダ のマップを構築
            Dim rawMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            If Not String.IsNullOrWhiteSpace(rawDateFolder) AndAlso Directory.Exists(rawDateFolder) Then
                For Each rf In Directory.GetFiles(rawDateFolder, "*", SearchOption.AllDirectories)
                    If Not cfg.IsRawExtension(Path.GetExtension(rf)) Then Continue For
                    Dim dirOfRaw As String = Path.GetDirectoryName(rf)
                    Dim relSub As String = If(dirOfRaw.Length > rawDateFolder.Length, dirOfRaw.Substring(rawDateFolder.Length).TrimStart("\"c), "")
                    If String.IsNullOrWhiteSpace(relSub) Then Continue For
                    Dim core As String = CanonNameNormalizer.GetCoreImageName(rf)
                    If Not String.IsNullOrWhiteSpace(core) AndAlso Not rawMap.ContainsKey(core) Then
                        rawMap(core) = relSub
                    End If
                Next
            End If

            For Each imgFile In Directory.GetFiles(devDateFolder)
                Dim fileName As String = Path.GetFileName(imgFile)
                Dim ext As String = Path.GetExtension(imgFile)
                ' 写真情報.txt / scene.txt などメタデータTXTは自動除外
                If String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase) Then Continue For
                If Not cfg.IsImageExtension(ext) Then Continue For

                Dim ticks As Long = File.GetLastWriteTimeUtc(imgFile).Ticks

                ' 現像ソフト書き出し中（ロック中）のファイルは破損防止のため保留し、書き込み完了後に再処理
                If IsFileWriteLocked(imgFile) Then
                    AddHoldWithDedup(res, imgFile, fileName, "書き出し中・使用中のため待機（書き込み完了後に再試行）", ticks, fileCache)
                    Continue For
                End If

                Dim core As String = CanonNameNormalizer.GetCoreImageName(fileName)
                Dim targetRelSub As String = Nothing

                If Not rawMap.TryGetValue(core, targetRelSub) Then
                    Dim reason As String = "RAW参照なし"
                    AddHoldWithDedup(res, imgFile, fileName, reason, ticks, fileCache)
                    Continue For
                End If

                Dim dstDir As String = Path.Combine(devDateFolder, targetRelSub)
                If Not Directory.Exists(dstDir) Then Directory.CreateDirectory(dstDir)
                Dim dstFile As String = Path.Combine(dstDir, fileName)

                If File.Exists(dstFile) AndAlso Not allowOverwrite Then
                    Dim reason As String = "移送先に同名ファイルが存在するためスキップ（上書きオフ）"
                    AddHoldWithDedup(res, imgFile, fileName, reason, ticks, fileCache)
                    Continue For
                End If

                Try
                    If File.Exists(dstFile) Then File.Delete(dstFile)
                    File.Move(imgFile, dstFile)
                    res.MovedCount += 1
                    res.ProcessedItems.Add(New Step3ProcessedItem() With {
                        .FileName = fileName,
                        .SourceStage = Step3FlowStage.DevRoot,
                        .TargetStage = Step3FlowStage.SortedSubFolder,
                        .TargetSubFolder = targetRelSub,
                        .ProcessedAt = DateTime.Now
                    })
                    res.Logs.Add(String.Format("[振分完了] {0} -> {1}", fileName, targetRelSub))
                    If fileCache IsNot Nothing Then fileCache.Remove(imgFile)
                Catch ex As IOException
                    AddHoldWithDedup(res, imgFile, fileName, "書き出し中またはロック中のため待機: " & ex.Message, ticks, fileCache, Step3FlowStage.DevRoot)
                Catch ex As Exception
                    AddHoldWithDedup(res, imgFile, fileName, "移動エラー: " & ex.Message, ticks, fileCache, Step3FlowStage.DevRoot)
                End Try
            Next

            Return res
        End Function

        ''' <summary>Step 3 Phase 1: 固定現像出力先フォルダ直下の対象画像をすべて選択中日付の現像後フォルダ直下へ移動（書き出し中ロック検査・同一フォルダガード・上書き制御付）</summary>
        Public Shared Function ExecuteStep3MoveFromOutputFolder(outputFolder As String,
                                                                devDateFolder As String,
                                                                cfg As AppConfig,
                                                                allowOverwrite As Boolean,
                                                                fileCache As Dictionary(Of String, String)) As Step3SweepResult
            Dim res As New Step3SweepResult()
            If cfg Is Nothing Then Return res
            If String.IsNullOrWhiteSpace(outputFolder) OrElse Not Directory.Exists(outputFolder) Then Return res
            If String.IsNullOrWhiteSpace(devDateFolder) Then Return res

            Dim normOut As String = Path.GetFullPath(outputFolder).TrimEnd("\"c, "/"c)
            Dim normDev As String = Path.GetFullPath(devDateFolder).TrimEnd("\"c, "/"c)
            If String.Equals(normOut, normDev, StringComparison.OrdinalIgnoreCase) Then
                Dim key As String = "__SAME_OUTPUT_DEV_DIR__"
                Dim msg As String = "固定現像出力先と現像後フォルダが同一パスのため移動をスキップしました"
                If fileCache Is Nothing OrElse Not fileCache.ContainsKey(key) Then
                    If fileCache IsNot Nothing Then fileCache(key) = msg
                    res.Logs.Add("[移動スキップ] " & msg)
                End If
                Return res
            End If

            If Not Directory.Exists(devDateFolder) Then
                Directory.CreateDirectory(devDateFolder)
            End If

            For Each imgFile In Directory.GetFiles(outputFolder)
                Dim fileName As String = Path.GetFileName(imgFile)
                Dim ext As String = Path.GetExtension(imgFile)
                If String.Equals(ext, ".txt", StringComparison.OrdinalIgnoreCase) Then Continue For
                If Not cfg.IsImageExtension(ext) Then Continue For

                Dim ticks As Long = File.GetLastWriteTimeUtc(imgFile).Ticks

                ' 現像ソフト書き出し中（ロック中）のファイルは破損防止のため次回サイクルへ先送り
                If IsFileWriteLocked(imgFile) Then
                    AddHoldWithDedup(res, imgFile, fileName, "[出力先移動] 書き出し中・使用中のため待機（次回再試行）", ticks, fileCache, Step3FlowStage.FixedOutput)
                    Continue For
                End If

                Dim dstFile As String = Path.Combine(devDateFolder, fileName)
                If File.Exists(dstFile) AndAlso Not allowOverwrite Then
                    AddHoldWithDedup(res, imgFile, fileName, "[出力先移動] 現像後フォルダ直下に同名ファイルが存在するためスキップ（上書きオフ）", ticks, fileCache, Step3FlowStage.FixedOutput)
                    Continue For
                End If

                Try
                    File.Move(imgFile, dstFile, overwrite:=True)
                    res.MovedToDevCount += 1
                    res.ProcessedItems.Add(New Step3ProcessedItem() With {
                        .FileName = fileName,
                        .SourceStage = Step3FlowStage.FixedOutput,
                        .TargetStage = Step3FlowStage.DevRoot,
                        .TargetSubFolder = "",
                        .ProcessedAt = DateTime.Now
                    })
                    res.Logs.Add(String.Format("[出力先移動] {0} -> 現像後直下", fileName))
                    If fileCache IsNot Nothing Then fileCache.Remove(imgFile)
                Catch ex As IOException
                    AddHoldWithDedup(res, imgFile, fileName, "[出力先移動] 書き出し中またはロック中のため待機: " & ex.Message, ticks, fileCache, Step3FlowStage.FixedOutput)
                Catch ex As Exception
                    AddHoldWithDedup(res, imgFile, fileName, "[出力先移動] 移動エラー: " & ex.Message, ticks, fileCache, Step3FlowStage.FixedOutput)
                End Try
            Next

            Return res
        End Function

        ''' <summary>Step 3 統合パイプライン: 必要に応じて固定現像出力先→現像後直下へ移動した直後に、既存のRAW照合フォルダ仕分けを直列実行</summary>
        Public Shared Function ExecuteStep3PipelineOnce(devDateFolder As String,
                                                        rawDateFolder As String,
                                                        cfg As AppConfig,
                                                        allowOverwrite As Boolean,
                                                        moveFromOutputFolder As Boolean,
                                                        fileCache As Dictionary(Of String, String)) As Step3SweepResult
            Dim combined As New Step3SweepResult()
            If cfg Is Nothing Then Return combined

            If moveFromOutputFolder AndAlso Not String.IsNullOrWhiteSpace(cfg.DevelopOutputFolder) Then
                Dim moveRes As Step3SweepResult = ExecuteStep3MoveFromOutputFolder(cfg.DevelopOutputFolder, devDateFolder, cfg, allowOverwrite, fileCache)
                combined.MovedToDevCount += moveRes.MovedToDevCount
                combined.HoldItems.AddRange(moveRes.HoldItems)
                combined.ProcessedItems.AddRange(moveRes.ProcessedItems)
                combined.Logs.AddRange(moveRes.Logs)
            End If

            Dim sortRes As Step3SweepResult = ExecuteStep3SweepOnce(devDateFolder, rawDateFolder, cfg, allowOverwrite, fileCache)
            combined.MovedCount += sortRes.MovedCount
            combined.HoldItems.AddRange(sortRes.HoldItems)
            combined.ProcessedItems.AddRange(sortRes.ProcessedItems)
            combined.Logs.AddRange(sortRes.Logs)
            Return combined
        End Function

        ''' <summary>
        ''' ファイル・Write・Lockedが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsFileWriteLocked(filePath As String) As Boolean
            Try
                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                    Return False
                End Using
            Catch ex As IOException
                Return True
            Catch ex As UnauthorizedAccessException
                Return True
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Hold・Dedupについて項目を追加する。
        ''' </summary>
        Private Shared Sub AddHoldWithDedup(res As Step3SweepResult,
                                            fullPath As String,
                                            fileName As String,
                                            reason As String,
                                            ticks As Long,
                                            fileCache As Dictionary(Of String, String),
                                            Optional sourceStage As Step3FlowStage = Step3FlowStage.DevRoot)
            res.HoldItems.Add(New Step3HoldItem() With {
                .FilePath = fullPath,
                .FileName = fileName,
                .Reason = reason,
                .SourceStage = sourceStage,
                .LastWriteTicks = ticks,
                .DetectedAt = DateTime.Now
            })
            Dim sig As String = ticks.ToString() & "|" & reason
            If fileCache Is Nothing Then
                res.Logs.Add(String.Format("[保留] {0} : {1}", fileName, reason))
            Else
                Dim prev As String = Nothing
                If Not fileCache.TryGetValue(fullPath, prev) OrElse prev <> sig Then
                    fileCache(fullPath) = sig
                    res.Logs.Add(String.Format("[保留] {0} : {1}", fileName, reason))
                End If
            End If
        End Sub

        ''' <summary>Step 4: 現像済み vs 取込元の Canon 8文字コア名比較</summary>
        Public Shared Function ExecuteStep4Compare(importDateFolder As String, devDateFolder As String, cfg As AppConfig) As List(Of Step4CompareRow)
            Dim rows As New List(Of Step4CompareRow)()
            Dim devByCore As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

            If Not String.IsNullOrWhiteSpace(devDateFolder) AndAlso Directory.Exists(devDateFolder) Then
                For Each f In Directory.GetFiles(devDateFolder, "*", SearchOption.AllDirectories)
                    If Not cfg.IsImageExtension(Path.GetExtension(f)) Then Continue For
                    Dim core As String = CanonNameNormalizer.GetCoreImageName(f)
                    If Not String.IsNullOrWhiteSpace(core) AndAlso Not devByCore.ContainsKey(core) Then
                        devByCore(core) = f
                    End If
                Next
            End If

            If Not String.IsNullOrWhiteSpace(importDateFolder) AndAlso Directory.Exists(importDateFolder) Then
                For Each f In Directory.GetFiles(importDateFolder, "*", SearchOption.AllDirectories)
                    If Not cfg.IsImageExtension(Path.GetExtension(f)) Then Continue For
                    Dim core As String = CanonNameNormalizer.GetCoreImageName(f)
                    Dim devMatch As String = Nothing
                    If devByCore.TryGetValue(core, devMatch) Then
                        rows.Add(New Step4CompareRow() With {
                            .CoreName = core,
                            .DevFileName = Path.GetFileName(devMatch),
                            .DevFullPath = devMatch,
                            .ImportFileName = Path.GetFileName(f),
                            .ImportFullPath = f,
                            .MatchType = If(String.Equals(Path.GetFileNameWithoutExtension(devMatch), Path.GetFileNameWithoutExtension(f), StringComparison.OrdinalIgnoreCase), "完全一致", "Canon 8文字一致"),
                            .IsRemovableCameraJpeg = True
                        })
                    End If
                Next
            End If

            Return rows.OrderBy(Function(x) x.CoreName, StringComparer.OrdinalIgnoreCase).ToList()
        End Function

        ''' <summary>Step 4: フォルダ別統合比較（重複・現像済み・取込のみの全状態をツリー構造で返却）</summary>
        Public Shared Function ExecuteStep4FolderTreeCompare(importDateFolder As String, devDateFolder As String, cfg As AppConfig) As Step4CompareTreeResult
            Dim result As New Step4CompareTreeResult()
            Dim hasImpRoot As Boolean = Not String.IsNullOrWhiteSpace(importDateFolder) AndAlso Directory.Exists(importDateFolder)
            Dim hasDevRoot As Boolean = Not String.IsNullOrWhiteSpace(devDateFolder) AndAlso Directory.Exists(devDateFolder)
            If Not hasImpRoot AndAlso Not hasDevRoot Then Return result

            Dim relSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            relSet.Add("")
            If hasImpRoot Then
                Try
                    For Each d In Directory.GetDirectories(importDateFolder, "*", SearchOption.AllDirectories)
                        Dim rel As String = If(d.Length > importDateFolder.Length, d.Substring(importDateFolder.Length).TrimStart("\"c, "/"c), "")
                        relSet.Add(rel)
                    Next
                Catch
                End Try
            End If
            If hasDevRoot Then
                Try
                    For Each d In Directory.GetDirectories(devDateFolder, "*", SearchOption.AllDirectories)
                        Dim rel As String = If(d.Length > devDateFolder.Length, d.Substring(devDateFolder.Length).TrimStart("\"c, "/"c), "")
                        relSet.Add(rel)
                    Next
                Catch
                End Try
            End If

            Dim sortedRels As New List(Of String)(relSet)
            sortedRels.Sort(StringComparer.OrdinalIgnoreCase)

            For Each rel In sortedRels
                Dim impSubDir As String = If(String.IsNullOrWhiteSpace(importDateFolder), "", If(String.IsNullOrWhiteSpace(rel), importDateFolder, Path.Combine(importDateFolder, rel)))
                Dim devSubDir As String = If(String.IsNullOrWhiteSpace(devDateFolder), "", If(String.IsNullOrWhiteSpace(rel), devDateFolder, Path.Combine(devDateFolder, rel)))

                Dim impFiles As New List(Of String)()
                If Not String.IsNullOrWhiteSpace(impSubDir) AndAlso Directory.Exists(impSubDir) Then
                    Try
                        For Each f In Directory.GetFiles(impSubDir)
                            If cfg.IsImageExtension(Path.GetExtension(f)) Then impFiles.Add(f)
                        Next
                    Catch
                    End Try
                    impFiles.Sort(StringComparer.OrdinalIgnoreCase)
                End If

                Dim devFiles As New List(Of String)()
                If Not String.IsNullOrWhiteSpace(devSubDir) AndAlso Directory.Exists(devSubDir) Then
                    Try
                        For Each f In Directory.GetFiles(devSubDir)
                            If cfg.IsImageExtension(Path.GetExtension(f)) Then devFiles.Add(f)
                        Next
                    Catch
                    End Try
                    devFiles.Sort(StringComparer.OrdinalIgnoreCase)
                End If

                If impFiles.Count = 0 AndAlso devFiles.Count = 0 Then Continue For

                Dim group As New Step4FolderCompareGroup() With {
                    .RelativeFolder = rel,
                    .DisplayLabel = If(String.IsNullOrWhiteSpace(rel), "(日付ルート直下)", rel),
                    .ImportFolderPath = impSubDir,
                    .DevFolderPath = devSubDir,
                    .DevCount = devFiles.Count,
                    .ImportCount = impFiles.Count
                }

                result.TotalDevCount += devFiles.Count
                result.TotalImportCount += impFiles.Count

                Dim devCoreMap As New Dictionary(Of String, List(Of String))(StringComparer.OrdinalIgnoreCase)
                For Each df In devFiles
                    Dim coreKey As String = CanonNameNormalizer.GetCoreImageName(df)
                    If Not devCoreMap.ContainsKey(coreKey) Then devCoreMap(coreKey) = New List(Of String)()
                    devCoreMap(coreKey).Add(df)
                Next

                Dim impCoreMap As New Dictionary(Of String, List(Of String))(StringComparer.OrdinalIgnoreCase)
                For Each ifile In impFiles
                    Dim coreKey As String = CanonNameNormalizer.GetCoreImageName(ifile)
                    If Not impCoreMap.ContainsKey(coreKey) Then impCoreMap(coreKey) = New List(Of String)()
                    impCoreMap(coreKey).Add(ifile)
                Next

                Dim allCoresSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                For Each k In devCoreMap.Keys
                    allCoresSet.Add(k)
                Next
                For Each k In impCoreMap.Keys
                    allCoresSet.Add(k)
                Next

                Dim allCores As New List(Of String)(allCoresSet)
                allCores.Sort(StringComparer.OrdinalIgnoreCase)

                For Each coreKey As String In allCores
                    Dim devList As List(Of String) = Nothing
                    devCoreMap.TryGetValue(coreKey, devList)
                    Dim impList As List(Of String) = Nothing
                    impCoreMap.TryGetValue(coreKey, impList)

                    Dim devCnt As Integer = If(devList IsNot Nothing, devList.Count, 0)
                    Dim impCnt As Integer = If(impList IsNot Nothing, impList.Count, 0)
                    Dim maxLen As Integer = Math.Max(devCnt, impCnt)

                    For i As Integer = 0 To maxLen - 1
                        Dim df As String = If(i < devCnt, devList(i), Nothing)
                        Dim ifile As String = If(i < impCnt, impList(i), Nothing)

                        ' 同一コア名で現像側が存在し取込元が複数ある場合も重複削除対象として扱う
                        If df Is Nothing AndAlso devCnt > 0 AndAlso ifile IsNot Nothing Then
                            df = devList(0)
                        End If

                        If df IsNot Nothing AndAlso ifile IsNot Nothing Then
                            group.DuplicateCount += 1
                            result.TotalDuplicateCount += 1
                            group.Entries.Add(New Step4CompareEntry() With {
                                .Status = Step4EntryStatus.Duplicate,
                                .CoreName = coreKey,
                                .DevFileName = Path.GetFileName(df),
                                .DevFullPath = df,
                                .ImportFileName = Path.GetFileName(ifile),
                                .ImportFullPath = ifile,
                                .IsRemovable = True
                            })
                        ElseIf df IsNot Nothing Then
                            group.Entries.Add(New Step4CompareEntry() With {
                                .Status = Step4EntryStatus.DevOnly,
                                .CoreName = coreKey,
                                .DevFileName = Path.GetFileName(df),
                                .DevFullPath = df,
                                .IsRemovable = False
                            })
                        ElseIf ifile IsNot Nothing Then
                            group.Entries.Add(New Step4CompareEntry() With {
                                .Status = Step4EntryStatus.ImportOnly,
                                .CoreName = coreKey,
                                .ImportFileName = Path.GetFileName(ifile),
                                .ImportFullPath = ifile,
                                .IsRemovable = False
                            })
                        End If
                    Next
                Next

                result.Groups.Add(group)
            Next

            Return result
        End Function

        ''' <summary>Step 4: 選択された取込元重複ファイルを属性解除して安全削除し、成功・失敗・エラー詳細を返却</summary>
        Public Shared Function DeleteStep4Files(filePaths As IEnumerable(Of String)) As Step4DeleteResult
            Dim res As New Step4DeleteResult()
            If filePaths Is Nothing Then Return res

            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each rawPath In filePaths
                If String.IsNullOrWhiteSpace(rawPath) Then Continue For
                Dim p As String = rawPath.Trim()
                If Not seen.Add(p) Then Continue For

                If Not File.Exists(p) Then
                    res.SkippedMissingCount += 1
                    Continue For
                End If

                Try
                    Dim attrs As FileAttributes = File.GetAttributes(p)
                    If (attrs And (FileAttributes.ReadOnly Or FileAttributes.Hidden Or FileAttributes.System)) <> 0 Then
                        File.SetAttributes(p, FileAttributes.Normal)
                    End If
                    File.Delete(p)
                    res.DeletedCount += 1
                Catch ex As Exception
                    res.FailedCount += 1
                    If res.Errors.Count < 10 Then
                        res.Errors.Add(Path.GetFileName(p) & " : " & ex.Message)
                    End If
                End Try
            Next

            Return res
        End Function

        ''' <summary>Step 5: 作業用→作業完了後→長期アーカイブの2段階移動（既アーカイブ時はブロック）</summary>
        Public Shared Function ExecuteStep5AdvanceStage(dateKey As String,
                                                        currentStage As PhotoStage,
                                                        importDateFolder As String,
                                                        rawDateFolder As String,
                                                        devDateFolder As String,
                                                        cfg As AppConfig,
                                                        Optional progressLog As Action(Of String) = Nothing,
                                                        Optional progressCallback As Action(Of ArchiveMoveProgressInfo) = Nothing,
                                                        Optional cancelCheck As Func(Of Boolean) = Nothing) As Integer
            If currentStage = PhotoStage.Archive Then
                Throw New InvalidOperationException("既に長期アーカイブ段階のため、これ以上のアーカイブ移動はできません。")
            End If
            Dim nextStage As PhotoStage = If(currentStage = PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive)
            ' アーカイブ機能のON/OFF設定に応じて処理を分岐する
            If nextStage = PhotoStage.Archive AndAlso cfg IsNot Nothing AndAlso Not cfg.EnableArchiveWorkflow Then
                Throw New InvalidOperationException("アーカイブフォルダ機能が無効のため、長期アーカイブへ移動できません。")
            End If
            Dim rec As New StageDateRecord() With {
                .DateKey = dateKey,
                .Stage = currentStage,
                .ImportPath = importDateFolder,
                .RawPath = If(cfg Is Nothing OrElse cfg.EnableRawWorkflow, rawDateFolder, ""),
                .DevPath = If(cfg Is Nothing OrElse cfg.EnableDevelopWorkflow, devDateFolder, "")
            }
            Return MasterStageService.MoveDateRecord(rec, nextStage, cfg, progressLog, progressCallback, cancelCheck)
        End Function

        ''' <summary>子フォルダ名の3ルート一括リネーム同期＆台帳追従</summary>
        Public Shared Function RenameSubFolderAcrossRoots(dateKey As String, oldSubName As String, newSubName As String, importDateFolder As String, rawDateFolder As String, devDateFolder As String, cfg As AppConfig) As Integer
            Dim cleanOldRel As String = If(oldSubName, "").Trim().Trim("\"c, "/"c)
            Dim cleanNewRel As String = If(newSubName, "").Trim().Trim("\"c, "/"c)
            If String.IsNullOrWhiteSpace(cleanOldRel) OrElse String.IsNullOrWhiteSpace(cleanNewRel) OrElse String.Equals(cleanOldRel, cleanNewRel, StringComparison.OrdinalIgnoreCase) Then Return 0
            Dim renamed As Integer = 0
            For Each root In New String() {importDateFolder, rawDateFolder, devDateFolder}
                If String.IsNullOrWhiteSpace(root) OrElse Not Directory.Exists(root) Then Continue For
                Dim src As String = Path.Combine(root, cleanOldRel)
                Dim dst As String = Path.Combine(root, cleanNewRel)
                If Directory.Exists(src) AndAlso Not Directory.Exists(dst) Then
                    Directory.Move(src, dst)
                    renamed += 1
                End If
            Next

            If renamed > 0 AndAlso cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.ExcelPath) AndAlso File.Exists(cfg.ExcelPath) Then
                Dim rows As List(Of LedgerRow) = ExcelLedgerService.ReadRows(cfg.ExcelPath, cfg)
                Dim oldRel As String = dateKey & "\" & cleanOldRel
                Dim newRel As String = dateKey & "\" & cleanNewRel
                Dim newLeafName As String = Path.GetFileName(cleanNewRel)
                Dim changed As Boolean = False
                For Each r In rows
                    Dim curRel As String = If(r.RelativePath, "").Trim("\"c)
                    If String.Equals(curRel, oldRel, StringComparison.OrdinalIgnoreCase) Then
                        r.RelativePath = newRel
                        r.FolderName = newLeafName
                        r.UpdatedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")
                        changed = True
                    ElseIf curRel.StartsWith(oldRel & "\", StringComparison.OrdinalIgnoreCase) Then
                        r.RelativePath = newRel & curRel.Substring(oldRel.Length)
                        r.UpdatedAt = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")
                        changed = True
                    End If
                Next
                If changed Then ExcelLedgerService.WriteRows(cfg.ExcelPath, rows)
            End If
            Return renamed
        End Function
    End Class

End Namespace
