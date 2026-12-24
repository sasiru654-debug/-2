Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LegacyDbApplyService.vb
'   確定済みの過去フォルダ発掘結果を SQLite 被写体マスタ・エイリアス・写真情報.txt へ安全に反映（ドライラン／本適用）するサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Models

Namespace Services

    ''' <summary>
    ''' 確定した過去アカウント発掘結果を phototools.db (SQLite) ＋ x_history.json ＋ 対象フォルダの写真情報.txt へ安全に反映するサービス。
    ''' </summary>
    Public NotInheritable Class LegacyDbApplyService
        ''' <summary>
        ''' 静的ユーティリティクラス LegacyDbApplyService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Apply・プレビューについて必要なデータ構造または文字列を組み立てる（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function BuildApplyPreview(session As LegacyScanSession) As List(Of ApplyPreviewItem)
            Dim list As New List(Of ApplyPreviewItem)()
            If session Is Nothing Then Return list

            For Each f In session.FolderFindings.OrderBy(Function(x) x.FolderKey, StringComparer.OrdinalIgnoreCase)
                If f.Status <> LegacyFindingStatus.AutoReady Then Continue For
                If f.ConflictResolution = ConflictResolutionMode.KeepExisting Then Continue For

                Dim activeCands As List(Of DetectedAccountCandidate) = f.Candidates.Where(Function(c) c.Selected AndAlso Not String.IsNullOrWhiteSpace(c.Handle)).ToList()
                If activeCands.Count = 0 Then Continue For

                Dim targetDir As String = ResolvePrimaryPhotoInfoTargetDir(f)
                Dim targetTxt As String = If(Not String.IsNullOrWhiteSpace(targetDir), Path.Combine(targetDir, PhotoInfoService.PhotoInfoFileName), "(実フォルダ未接続・DBのみ)")

                Dim existingSummary As String = If(f.ExistingDbAccounts.Count > 0 OrElse f.ExistingDbNames.Count > 0,
                                                   String.Join(" / ", f.ExistingDbNames.Concat(f.ExistingDbAccounts).Distinct()),
                                                   "(未登録)")
                Dim newSummary As String = FormatCandidatesPreviewSummary(activeCands)
                Dim effectivePersonCount As Integer = EstimateResultPersonCount(f, activeCands)
                Dim actionText As String = GetResolutionLabel(f.ConflictResolution, f.ExistingDbAccounts.Count > 0, effectivePersonCount)

                list.Add(New ApplyPreviewItem() With {
                    .Selected = True,
                    .FolderKey = f.FolderKey,
                    .TargetTxtPath = targetTxt,
                    .ExistingSummary = existingSummary,
                    .NewSummary = newSummary,
                    .ActionSummary = actionText,
                    .Finding = f
                })
            Next

            Return list
        End Function

        ''' <summary>
        ''' Applyについてメイン処理を実行する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function ExecuteApply(cfg As AppConfig,
                                            session As LegacyScanSession,
                                            items As List(Of ApplyPreviewItem),
                                            Optional writePhotoInfoTxt As Boolean = True,
                                            Optional syncAllStageFolders As Boolean = False,
                                            Optional progressLog As Action(Of String) = Nothing) As ApplyExecutionResult
            Dim res As New ApplyExecutionResult()
            If cfg Is Nothing OrElse session Is Nothing OrElse items Is Nothing Then Return res

            Dim selectedItems As List(Of ApplyPreviewItem) = items.Where(Function(x) x IsNot Nothing AndAlso x.Selected AndAlso x.Finding IsNot Nothing).ToList()
            If selectedItems.Count = 0 Then
                res.Logs.Add("反映対象として選択されたフォルダがありません。")
                Return res
            End If

            ' 1. 反映前に自動バックアップを必ず取得
            SqliteDbService.EnsureDatabaseReady(cfg)
            Dim backupRes As DbBackupResult = SqliteBackupService.CreateManualBackup(cfg)
            If backupRes.Success Then
                res.BackupPath = backupRes.BackupFilePath
                Dim msg As String = "反映前DBバックアップ作成完了: " & backupRes.BackupFilePath
                res.Logs.Add(msg)
                If progressLog IsNot Nothing Then progressLog(msg)
            Else
                Dim warn As String = "[警告] DBバックアップ作成に失敗しましたが処理を確認してください: " & backupRes.ErrorMessage
                res.Logs.Add(warn)
                If progressLog IsNot Nothing Then progressLog(warn)
            End If

            Dim allModels As List(Of DbModelRecord) = SafeGetModels(cfg)

            For Each item In selectedItems
                Dim f As FolderFindingRecord = item.Finding
                Try
                    Dim activeCands As List(Of DetectedAccountCandidate) = f.Candidates.Where(Function(c) c.Selected AndAlso Not String.IsNullOrWhiteSpace(c.Handle)).ToList()
                    If activeCands.Count = 0 Then
                        res.SkippedCount += 1
                        Continue For
                    End If

                    ' 既存モデルへのエイリアス登録のみモードの場合
                    If f.ConflictResolution = ConflictResolutionMode.AddAsAlias Then
                        Dim linked As Boolean = TryLinkCandidatesAsAliases(cfg, f, activeCands, allModels)
                        f.Status = LegacyFindingStatus.Applied
                        f.AppliedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                        res.AppliedCount += 1
                        Dim msg As String = String.Format("[エイリアス紐付け完了] {0}: {1}", f.FolderKey, If(linked, "既存モデルの別IDとして登録", "モデル履歴へ追記"))
                        res.Logs.Add(msg)
                        If progressLog IsNot Nothing Then progressLog(msg)
                        Continue For
                    End If

                    Dim primaryDir As String = ResolvePrimaryPhotoInfoTargetDir(f)
                    Dim doc As PhotoInfoDocument = ReadBestExistingPhotoInfo(f, primaryDir)
                    If String.IsNullOrWhiteSpace(doc.ShootDate) Then
                        doc.ShootDate = If(Not String.IsNullOrWhiteSpace(f.ShootDate), f.ShootDate, ExtractDatePrefixFromKey(f.FolderKey))
                    End If

                    ' scene.txt からイベント名・撮影区分を補完（未設定時のみ）
                    TryComplementSceneInfo(doc, primaryDir)

                    ' Persons リストへ安全にマージ
                    MergeCandidatesIntoDocument(doc, activeCands, f.ConflictResolution)

                    ' 2. 写真情報.txt へ書き戻し
                    Dim writtenTxtPaths As New List(Of String)()
                    If writePhotoInfoTxt Then
                        Dim targetDirs As List(Of String) = CollectTargetDirsForPhotoInfoWrite(f, primaryDir, syncAllStageFolders)
                        For Each d In targetDirs
                            If Directory.Exists(d) Then
                                Dim txtPath As String = Path.Combine(d, PhotoInfoService.PhotoInfoFileName)
                                PhotoInfoService.Write(doc, txtPath)
                                writtenTxtPaths.Add(txtPath)
                            End If
                        Next
                    End If

                    ' 3. SQLite DB (shoots / folders / models / folder_persons) へ反映
                    Dim pair As FolderPair = BuildFolderPairForDb(f, primaryDir)
                    SqliteDbService.UpsertPhotoInfoToDb(doc, pair, cfg)

                    ' 4. X履歴 (x_history.json) も最新化
                    For Each p In doc.Persons
                        If Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) Then
                            Try
                                XHistoryService.UpsertHistory(cfg.XHistoryPath, p.Name, p.XAccount, doc.ShootDate, p.CostumeOrChar)
                            Catch
                            End Try
                        End If
                    Next

                    ' セッション内の状態を更新
                    f.Status = LegacyFindingStatus.Applied
                    f.AppliedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    For Each c In activeCands
                        If Not f.ExistingDbAccounts.Contains(c.Handle, StringComparer.OrdinalIgnoreCase) Then
                            f.ExistingDbAccounts.Add(c.Handle)
                        End If
                    Next

                    ' 該当フォルダの非写真ファイル状態も反映済へ更新
                    For Each nf In session.NonPhotoFiles
                        If String.Equals(nf.FolderKey, f.FolderKey, StringComparison.OrdinalIgnoreCase) AndAlso nf.Status = NonPhotoFileStatus.AccountExtracted Then
                            nf.Status = NonPhotoFileStatus.Applied
                        End If
                    Next

                    res.AppliedCount += 1
                    Dim okMsg As String = String.Format("[反映完了] {0} -> {1} (写真情報.txt更新={2}件)",
                                                        f.FolderKey,
                                                        String.Join(", ", activeCands.Select(Function(c) FormatCandidateSummary(c))),
                                                        writtenTxtPaths.Count)
                    res.Logs.Add(okMsg)
                    If progressLog IsNot Nothing Then progressLog(okMsg)
                Catch ex As Exception
                    res.FailedCount += 1
                    Dim errMsg As String = String.Format("[反映エラー] {0}: {1}", f.FolderKey, ex.Message)
                    res.Logs.Add(errMsg)
                    If progressLog IsNot Nothing Then progressLog(errMsg)
                    AppLogger.WriteError("LegacyDbApplyService", ex, "ExecuteApply:" & f.FolderKey)
                End Try
            Next

            LegacySessionService.Save(cfg, session)
            Return res
        End Function

        ''' <summary>
        ''' 主対象・写真・写真情報・対象・ディレクトリについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolvePrimaryPhotoInfoTargetDir(f As FolderFindingRecord) As String
            If f Is Nothing Then Return ""
            If Not String.IsNullOrWhiteSpace(f.DevFolder) AndAlso Directory.Exists(f.DevFolder) Then Return f.DevFolder
            If Not String.IsNullOrWhiteSpace(f.ImportFolder) AndAlso Directory.Exists(f.ImportFolder) Then Return f.ImportFolder
            For Each d In f.AllMatchedFolders
                If Not String.IsNullOrWhiteSpace(d) AndAlso Directory.Exists(d) Then
                    ' RAWフォルダしか存在しない場合はそのまま返す
                    If Not String.Equals(d, f.RawFolder, StringComparison.OrdinalIgnoreCase) Then Return d
                End If
            Next
            If Not String.IsNullOrWhiteSpace(f.RawFolder) AndAlso Directory.Exists(f.RawFolder) Then Return f.RawFolder
            Return ""
        End Function

        ''' <summary>
        ''' 対象・Dirs・写真・写真情報・Writeについて対象データを収集する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function CollectTargetDirsForPhotoInfoWrite(f As FolderFindingRecord, primaryDir As String, syncAllStageFolders As Boolean) As List(Of String)
            Dim dirs As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            If Not String.IsNullOrWhiteSpace(primaryDir) AndAlso Directory.Exists(primaryDir) Then
                If seen.Add(primaryDir) Then dirs.Add(primaryDir)
            End If

            ' 既に写真情報.txtが存在する別ルート（例：取込後と現像後の両方にある場合）にも整合性を保つため同期
            For Each d In New String() {f.DevFolder, f.ImportFolder}
                If String.IsNullOrWhiteSpace(d) OrElse Not Directory.Exists(d) Then Continue For
                If syncAllStageFolders OrElse File.Exists(Path.Combine(d, PhotoInfoService.PhotoInfoFileName)) Then
                    If seen.Add(d) Then dirs.Add(d)
                End If
            Next

            Return dirs
        End Function

        ''' <summary>
        ''' Best・既存・写真・写真情報についてデータを読み取る（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function ReadBestExistingPhotoInfo(f As FolderFindingRecord, primaryDir As String) As PhotoInfoDocument
            For Each d In New String() {f.DevFolder, f.ImportFolder, primaryDir}
                If Not String.IsNullOrWhiteSpace(d) AndAlso File.Exists(Path.Combine(d, PhotoInfoService.PhotoInfoFileName)) Then
                    Return PhotoInfoService.Read(d)
                End If
            Next
            Return PhotoInfoService.CreateEmpty(primaryDir)
        End Function

        ''' <summary>
        ''' Complement・撮影シーン・写真情報について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Sub TryComplementSceneInfo(doc As PhotoInfoDocument, folderDir As String)
            If doc Is Nothing OrElse String.IsNullOrWhiteSpace(folderDir) Then Return
            Try
                Dim sc As SceneDocument = SceneService.ResolveForFolder(folderDir)
                If sc IsNot Nothing Then
                    If String.IsNullOrWhiteSpace(doc.Category) AndAlso Not String.IsNullOrWhiteSpace(sc.Category) Then
                        doc.Category = sc.Category
                    End If
                    If String.IsNullOrWhiteSpace(doc.EventName) AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                        doc.EventName = sc.EventName
                    End If
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' 候補一覧・Into・ドキュメントについて複数データを統合・マージする（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Sub MergeCandidatesIntoDocument(doc As PhotoInfoDocument,
                                                       activeCands As List(Of DetectedAccountCandidate),
                                                       mode As ConflictResolutionMode)
            If doc.Persons Is Nothing Then doc.Persons = New List(Of PersonEntry)()

            ' 候補を正規化Xアカウント単位で重複排除（順番保持）
            Dim dedupCands As New List(Of Tuple(Of String, String))()
            Dim seenHandles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In activeCands
                Dim normX As String = PhotoInfoService.NormalizeXAccount(c.Handle)
                If String.IsNullOrWhiteSpace(normX) Then Continue For
                If seenHandles.Add(normX) Then
                    dedupCands.Add(Tuple.Create(normX, PhotoInfoService.CleanModelName(c.EffectiveDisplayName())))
                End If
            Next

            ' 空プレースホルダー行を除去
            Dim validExisting As List(Of PersonEntry) = doc.Persons.Where(
                Function(p) p IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.XAccount) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar))).ToList()

            If mode = ConflictResolutionMode.OverwriteExisting Then
                doc.Persons.Clear()
                For Each item In dedupCands
                    doc.Persons.Add(New PersonEntry() With {
                        .Name = item.Item2,
                        .XAccount = item.Item1,
                        .XUrl = PhotoInfoService.BuildXUrl(item.Item1)
                    })
                Next
                If doc.Persons.Count = 0 Then doc.Persons.Add(New PersonEntry())
                doc.CostumeOrChar = doc.Persons(0).CostumeOrChar
                Return
            End If

            ' MergeAppend (既定): 被写体プロパティと同様に複数人 (doc.Persons) として安全にマージ・追記
            doc.Persons = validExisting
            Dim unmatched As New List(Of Tuple(Of String, String))()

            ' パス1: 既存行とXアカウント完全一致するものを更新
            For Each item In dedupCands
                Dim normX As String = item.Item1
                Dim effName As String = item.Item2
                Dim sameAcc As PersonEntry = doc.Persons.FirstOrDefault(
                    Function(p) String.Equals(PhotoInfoService.NormalizeXAccount(p.XAccount), normX, StringComparison.OrdinalIgnoreCase))
                If sameAcc IsNot Nothing Then
                    If String.IsNullOrWhiteSpace(sameAcc.Name) AndAlso Not String.IsNullOrWhiteSpace(effName) Then
                        sameAcc.Name = effName
                    End If
                    sameAcc.XAccount = normX
                    sameAcc.XUrl = PhotoInfoService.BuildXUrl(normX)
                Else
                    unmatched.Add(item)
                End If
            Next

            ' パス2: Xアカウント空欄かつ名前一致の既存行へ補完
            Dim stillUnmatched As New List(Of Tuple(Of String, String))()
            For Each item In unmatched
                Dim normX As String = item.Item1
                Dim effName As String = item.Item2
                Dim nameSlot As PersonEntry = Nothing
                If Not String.IsNullOrWhiteSpace(effName) Then
                    nameSlot = doc.Persons.FirstOrDefault(
                        Function(p) String.IsNullOrWhiteSpace(PhotoInfoService.NormalizeXAccount(p.XAccount)) AndAlso
                                    String.Equals(PhotoInfoService.CleanModelName(p.Name), effName, StringComparison.OrdinalIgnoreCase))
                End If
                If nameSlot IsNot Nothing Then
                    nameSlot.XAccount = normX
                    nameSlot.XUrl = PhotoInfoService.BuildXUrl(normX)
                Else
                    stillUnmatched.Add(item)
                End If
            Next

            ' パス3: 完全空スロットへの補完（または既存1名・未一致候補1名でX空欄の場合のみ補完）、残りはすべて複数人として新規 PersonEntry を追加
            For Each item In stillUnmatched
                Dim normX As String = item.Item1
                Dim effName As String = item.Item2
                Dim emptySlot As PersonEntry = doc.Persons.FirstOrDefault(
                    Function(p) String.IsNullOrWhiteSpace(PhotoInfoService.NormalizeXAccount(p.XAccount)) AndAlso String.IsNullOrWhiteSpace(p.Name))
                If emptySlot Is Nothing AndAlso doc.Persons.Count = 1 AndAlso stillUnmatched.Count = 1 AndAlso
                   String.IsNullOrWhiteSpace(PhotoInfoService.NormalizeXAccount(doc.Persons(0).XAccount)) Then
                    emptySlot = doc.Persons(0)
                End If

                If emptySlot IsNot Nothing Then
                    emptySlot.XAccount = normX
                    emptySlot.XUrl = PhotoInfoService.BuildXUrl(normX)
                    If String.IsNullOrWhiteSpace(emptySlot.Name) AndAlso Not String.IsNullOrWhiteSpace(effName) Then
                        emptySlot.Name = effName
                    End If
                Else
                    doc.Persons.Add(New PersonEntry() With {
                        .Name = effName,
                        .XAccount = normX,
                        .XUrl = PhotoInfoService.BuildXUrl(normX)
                    })
                End If
            Next

            If doc.Persons.Count = 0 Then doc.Persons.Add(New PersonEntry())
            doc.CostumeOrChar = doc.Persons(0).CostumeOrChar
        End Sub

        ''' <summary>
        ''' 共有リンク・候補一覧・As・別名一覧について例外を抑止しつつ安全に取得・実行を試みる（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function TryLinkCandidatesAsAliases(cfg As AppConfig,
                                                           f As FolderFindingRecord,
                                                           activeCands As List(Of DetectedAccountCandidate),
                                                           allModels As List(Of DbModelRecord)) As Boolean
            Dim targetModel As DbModelRecord = Nothing
            For Each exAcc In f.ExistingDbAccounts
                targetModel = allModels.FirstOrDefault(Function(m) String.Equals(m.XHandle, exAcc, StringComparison.OrdinalIgnoreCase))
                If targetModel IsNot Nothing Then Exit For
            Next
            If targetModel Is Nothing Then
                For Each exNm In f.ExistingDbNames
                    targetModel = allModels.FirstOrDefault(Function(m) String.Equals(m.DisplayName, exNm, StringComparison.OrdinalIgnoreCase))
                    If targetModel IsNot Nothing Then Exit For
                Next
            End If
            If targetModel Is Nothing Then Return False

            Dim addedAny As Boolean = False
            For Each c In activeCands
                Dim normX As String = PhotoInfoService.NormalizeXAccount(c.Handle)
                If String.IsNullOrWhiteSpace(normX) Then Continue For
                If String.Equals(normX, targetModel.XHandle, StringComparison.OrdinalIgnoreCase) Then Continue For
                ModelRepository.AddAlias(cfg, targetModel.Id, c.EffectiveDisplayName(), normX)
                addedAny = True
            Next
            Return addedAny
        End Function

        ''' <summary>
        ''' フォルダ・3ルート対・SQLite DBについて必要なデータ構造または文字列を組み立てる（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function BuildFolderPairForDb(f As FolderFindingRecord, primaryDir As String) As FolderPair
            Dim relKey As String = SqliteDbService.NormalizeFolderKey(f.FolderKey)
            Dim parts As String() = relKey.Split("\"c)
            Dim dateFolderName As String = If(parts.Length > 0 AndAlso Not String.IsNullOrWhiteSpace(parts(0)), parts(0), f.ShootDate)
            Dim subRel As String = If(parts.Length > 1, String.Join("\", parts.Skip(1)), "")

            Return New FolderPair() With {
                .TargetFolder = primaryDir,
                .RelativePath = relKey,
                .DateFolderName = dateFolderName,
                .SubFolderRelative = subRel,
                .IsDateRootMode = String.IsNullOrWhiteSpace(subRel),
                .DevFolder = If(f.DevFolder, ""),
                .DevBaseRoot = If(f.DevBaseRoot, ""),
                .ImportFolder = If(f.ImportFolder, ""),
                .ImportBaseRoot = If(f.ImportBaseRoot, ""),
                .RawFolder = If(f.RawFolder, ""),
                .RawBaseRoot = If(f.RawBaseRoot, ""),
                .StageName = If(String.IsNullOrWhiteSpace(f.StageName), "Archive", f.StageName)
            }
        End Function

        ''' <summary>
        ''' 候補・サマリーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatCandidateSummary(c As DetectedAccountCandidate) As String
            Dim nm As String = c.EffectiveDisplayName()
            If Not String.IsNullOrWhiteSpace(nm) Then
                Return nm & " (" & c.Handle & ")"
            End If
            Return c.Handle
        End Function

        ''' <summary>
        ''' 候補一覧・プレビュー・サマリーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Private Shared Function FormatCandidatesPreviewSummary(activeCands As List(Of DetectedAccountCandidate)) As String
            If activeCands Is Nothing OrElse activeCands.Count = 0 Then Return ""
            If activeCands.Count = 1 Then Return FormatCandidateSummary(activeCands(0))
            Dim parts As New List(Of String)()
            For i As Integer = 0 To activeCands.Count - 1
                parts.Add(String.Format("{0}人目:{1}", i + 1, FormatCandidateSummary(activeCands(i))))
            Next
            Return String.Format("複数人({0}名) ", activeCands.Count) & String.Join(" / ", parts)
        End Function

        ''' <summary>
        ''' Estimate・結果・被写体（人物）・件数に関する処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function EstimateResultPersonCount(f As FolderFindingRecord, activeCands As List(Of DetectedAccountCandidate)) As Integer
            If activeCands Is Nothing Then Return 0
            If f Is Nothing OrElse f.ConflictResolution = ConflictResolutionMode.OverwriteExisting Then
                Return activeCands.Select(Function(c) PhotoInfoService.NormalizeXAccount(c.Handle)).
                    Where(Function(h) Not String.IsNullOrWhiteSpace(h)).
                    Distinct(StringComparer.OrdinalIgnoreCase).Count()
            End If
            Dim unionSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each ex In f.ExistingDbAccounts
                Dim nx As String = PhotoInfoService.NormalizeXAccount(ex)
                If Not String.IsNullOrWhiteSpace(nx) Then unionSet.Add(nx)
            Next
            For Each c In activeCands
                Dim nx As String = PhotoInfoService.NormalizeXAccount(c.Handle)
                If Not String.IsNullOrWhiteSpace(nx) Then unionSet.Add(nx)
            Next
            Return unionSet.Count
        End Function

        ''' <summary>
        ''' Resolution・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetResolutionLabel(mode As ConflictResolutionMode, hasExisting As Boolean, personCount As Integer) As String
            Dim multiTag As String = If(personCount > 1, String.Format(" (複数人 {0}名)", personCount), "")
            Select Case mode
                Case ConflictResolutionMode.OverwriteExisting : Return "既存を上書き" & multiTag
                Case ConflictResolutionMode.AddAsAlias : Return "既存モデルの旧ID(エイリアス)へ紐付け"
                Case ConflictResolutionMode.KeepExisting : Return "既存を維持（スキップ）"
                Case Else : Return If(hasExisting, "既存へ追記マージ" & multiTag, "新規登録" & multiTag)
            End Select
        End Function

        ''' <summary>
        ''' 撮影日・Prefix・キーについて対象から必要な情報を抽出する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function ExtractDatePrefixFromKey(folderKey As String) As String
            If String.IsNullOrWhiteSpace(folderKey) Then Return ""
            Dim first As String = folderKey.Split("\"c, "/"c)(0)
            Return SqliteDbService.NormalizeShootDateKey(first)
        End Function

        ''' <summary>
        ''' 安全・Get・モデル一覧に関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetModels(cfg As AppConfig) As List(Of DbModelRecord)
            Try
                Return ModelRepository.GetAllModels(cfg)
            Catch
                Return New List(Of DbModelRecord)()
            End Try
        End Function

    End Class

End Namespace
