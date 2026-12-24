Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 DbMigrationService.vb
'   既存のフォルダ内テキスト（写真情報.txt / scene.txt）や履歴ファイルから SQLite データベースへ初回移行・同期を行うマイグレーションサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.Json
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 初回起動時の非破壊自動移行および「全ルート再スキャン＆DB同期」サービス。
    ''' ・写真管理一覧.xlsx / 全8ルートの写真情報.txt・scene.txt / x_history.json / message_templates.json を統合取込
    ''' ・元ファイルは一切削除・改変しない非破壊設計
    ''' ・外付けHDD未接続時の既存レコードは is_missing = 1 で保全（削除しない）
    ''' </summary>
    Public NotInheritable Class DbMigrationService
        ''' <summary>
        ''' 静的ユーティリティクラス DbMigrationService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' DB未初期化または初回移行未完了の場合に、既存資産（Excel / txt / JSON）を非破壊で自動インポートします。
        ''' </summary>
        Public Shared Function EnsureInitializedAndMigrated(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As DbMigrationResult
            Dim res As New DbMigrationResult()
            If cfg Is Nothing Then Return res

            SqliteDbService.EnsureDatabaseReady(cfg)
            Dim doneFlag As String = SqliteDbService.GetMetaValue(cfg, "initial_migration_done")
            If String.Equals(doneFlag, "1", StringComparison.Ordinal) Then
                Return res
            End If

            res = RescanAllRootsAndSyncDb(cfg, includeExcelAndJson:=True, progressLog:=progressLog)
            SqliteDbService.SetMetaValue(cfg, "initial_migration_done", "1")
            res.Executed = True
            Return res
        End Function

        ''' <summary>
        ''' 全8ルート（作業用 / 作業完了後 / 長期アーカイブ）＋既存Excel・JSONを横断スキャンし、
        ''' SQLite DB（shoots / folders / models / folder_persons / message_templates）を最新化します。
        ''' </summary>
        Public Shared Function RescanAllRootsAndSyncDb(cfg As AppConfig,
                                                      Optional includeExcelAndJson As Boolean = True,
                                                      Optional progressLog As Action(Of String) = Nothing) As DbMigrationResult
            Dim res As New DbMigrationResult() With {.Executed = True}
            If cfg Is Nothing Then Return res

            SqliteDbService.EnsureDatabaseReady(cfg)
            If progressLog IsNot Nothing Then progressLog("SQLite DB 全ルートスキャン同期を開始します...")

            ' 1) message_templates.json の初回・補完移行
            If includeExcelAndJson Then
                Try
                    res.ImportedTemplates = MigrateTemplatesFromJsonToDb(cfg)
                    If res.ImportedTemplates > 0 AndAlso progressLog IsNot Nothing Then
                        progressLog(String.Format("定型文テンプレートを DB へ移行: {0} 件", res.ImportedTemplates))
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("DbMigrationService", ex, "MigrateTemplates")
                End Try
            End If

            ' 2) x_history.json のモデルマスタ補完取込
            If includeExcelAndJson Then
                Try
                    Dim histModels As Integer = ImportXHistoryIntoModels(cfg)
                    res.ImportedModels += histModels
                    If histModels > 0 AndAlso progressLog IsNot Nothing Then
                        progressLog(String.Format("X履歴からモデル候補を補完取込: {0} 件", histModels))
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("DbMigrationService", ex, "ImportXHistory")
                End Try
            End If

            ' 3) 既存 Excel 台帳（写真管理一覧.xlsx）の非破壊取込（未接続外付けドライブ履歴も先にDBへ保全）
            If includeExcelAndJson AndAlso Not String.IsNullOrWhiteSpace(cfg.ExcelPath) AndAlso File.Exists(cfg.ExcelPath) Then
                Try
                    Dim excelCount As Integer = ImportExistingExcelLedger(cfg)
                    res.ImportedFolders += excelCount
                    If progressLog IsNot Nothing Then
                        progressLog(String.Format("既存Excel台帳から非破壊取込: {0} フォルダ", excelCount))
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("DbMigrationService", ex, "ImportExistingExcelLedger")
                End Try
            End If

            ' 4) 全3ステージ（作業用 / 完了後 / 長期アーカイブ）の実フォルダをスキャンして shoots / folders / folder_persons / 写真枚数を同期
            Dim seenOnlineKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim onlineRootPrefixes As New List(Of String)()
            For Each r In New String() {
                cfg.ImportRoot1, cfg.ImportRoot2, cfg.RawSaveRoot, cfg.RawSaveRoot2,
                cfg.DevelopedRoot, cfg.DevelopedArchiveRoot, cfg.ImportArchiveRoot, cfg.RawArchiveRoot
            }
                Dim normR As String = ConfigService.NormalizeDirPath(r)
                If Not String.IsNullOrWhiteSpace(normR) AndAlso Directory.Exists(normR) Then
                    onlineRootPrefixes.Add(normR)
                End If
            Next

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    For Each st In New PhotoStage() {PhotoStage.Working, PhotoStage.Completed, PhotoStage.Archive}
                        Dim stageJp As String = SqliteDbService.StageEnumToJapanese(st)
                        Dim stageRecs As List(Of StageDateRecord) = MasterStageService.ScanStage(st, cfg)

                        For Each rec In stageRecs
                            Dim dk As String = SqliteDbService.NormalizeShootDateKey(rec.DateKey)
                            If String.IsNullOrWhiteSpace(dk) Then Continue For

                            Dim rootScene As SceneDocument = ResolveBestDateScene(rec)
                            Dim shootCat As String = If(rootScene IsNot Nothing, rootScene.Category, "")
                            Dim shootEv As String = If(rootScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rootScene.EventName), rootScene.EventName, rec.EventSummary)

                            SqliteDbService.UpsertShoot(conn, tx, dk, shootCat, shootEv, stageJp, rec.DevPath, rec.RawPath, rec.ImportPath)
                            res.ImportedShoots += 1

                            ' 日付配下の子・孫フォルダ（および日付直下に写真情報.txt がある場合）を列挙して同期
                            Dim relTargets As Dictionary(Of String, Tuple(Of String, String, String)) = CollectFolderTriplesForDate(rec)
                            For Each kv In relTargets
                                Dim relKey As String = SqliteDbService.NormalizeFolderKey(kv.Key)
                                Dim devDir As String = kv.Value.Item1
                                Dim impDir As String = kv.Value.Item2
                                Dim rawDir As String = kv.Value.Item3

                                Dim bestInfoDir As String = PickBestPhotoInfoDir(devDir, impDir)
                                Dim doc As PhotoInfoDocument = If(Not String.IsNullOrWhiteSpace(bestInfoDir), PhotoInfoService.Read(bestInfoDir), New PhotoInfoDocument())
                                If String.IsNullOrWhiteSpace(doc.ShootDate) Then doc.ShootDate = dk

                                Dim sc As SceneDocument = ResolveBestFolderScene(devDir, impDir, rootScene)
                                If String.IsNullOrWhiteSpace(doc.Category) AndAlso sc IsNot Nothing Then doc.Category = sc.Category
                                If String.IsNullOrWhiteSpace(doc.EventName) AndAlso sc IsNot Nothing Then doc.EventName = sc.EventName

                                Dim impCnt As Integer = FolderCountCacheService.CountImportFilesInFolder(impDir, cfg)
                                Dim rawCnt As Integer = FolderCountCacheService.CountRawFilesInFolder(rawDir, cfg)
                                Dim devCnt As Integer = FolderCountCacheService.CountImageFilesInFolder(devDir, cfg)
                                If impCnt > 0 OrElse rawCnt > 0 OrElse devCnt > 0 Then res.UpdatedPhotoCounts += 1

                                Dim arcPath As String = If(st = PhotoStage.Archive, If(Not String.IsNullOrWhiteSpace(devDir), devDir, If(Not String.IsNullOrWhiteSpace(impDir), impDir, rawDir)), "")
                                Dim fid As Long = SqliteDbService.UpsertFolderCore(
                                    conn, tx, dk, relKey, devDir, rawDir, impDir, arcPath,
                                    If(doc.Category, "").Trim(),
                                    If(doc.EventName, "").Trim(),
                                    If(doc.MegaLink, "").Trim(),
                                    If(doc.GigaFileLink, "").Trim(),
                                    If(doc.DlPassword, "").Trim(),
                                    If(doc.GigaFileExpiry, "").Trim(),
                                    rawCnt, devCnt,
                                    If(doc.Notes, "").Trim(),
                                    isMissing:=0,
                                    importPhotoCount:=impCnt,
                                    picolinUrl:=If(doc.PicolinLink, "").Trim(),
                                    picolinPassword:=If(doc.PicolinPassword, "").Trim(),
                                    picolinExpiry:=If(doc.PicolinExpiry, "").Trim(),
                                    googleDriveUrl:=If(doc.GoogleDriveLink, "").Trim())

                                SqliteDbService.ReplaceFolderPersons(conn, tx, fid, dk, doc)
                                seenOnlineKeys.Add(relKey)
                                res.ImportedFolders += 1
                                res.ImportedPersons += Math.Max(1, If(doc.Persons IsNot Nothing, doc.Persons.Count, 0))
                            Next
                        Next
                    Next

                    ' 5) 未検出フォルダの is_missing 保護フラグ更新（外付けHDD未接続時でもレコードを削除せず保持）
                    Dim allDbFolders As New List(Of Tuple(Of Long, String, String, String, String))()
                    Using cmdSel As SqliteCommand = conn.CreateCommand()
                        cmdSel.Transaction = tx
                        cmdSel.CommandText = "SELECT id, folder_key, dev_path, import_path, raw_path FROM folders;"
                        Using r As SqliteDataReader = cmdSel.ExecuteReader()
                            While r.Read()
                                allDbFolders.Add(Tuple.Create(
                                    SqliteDbService.ReadLong(r, 0),
                                    SqliteDbService.ReadStr(r, 1),
                                    SqliteDbService.ReadStr(r, 2),
                                    SqliteDbService.ReadStr(r, 3),
                                    SqliteDbService.ReadStr(r, 4)))
                            End While
                        End Using
                    End Using

                    For Each f In allDbFolders
                        If seenOnlineKeys.Contains(f.Item2) Then Continue For
                        Dim existsAny As Boolean =
                            (Not String.IsNullOrWhiteSpace(f.Item3) AndAlso Directory.Exists(f.Item3)) OrElse
                            (Not String.IsNullOrWhiteSpace(f.Item4) AndAlso Directory.Exists(f.Item4)) OrElse
                            (Not String.IsNullOrWhiteSpace(f.Item5) AndAlso Directory.Exists(f.Item5))

                        Using cmdFlag As SqliteCommand = conn.CreateCommand()
                            cmdFlag.Transaction = tx
                            cmdFlag.CommandText = "UPDATE folders SET is_missing = @m WHERE id = @id;"
                            cmdFlag.Parameters.AddWithValue("@m", If(existsAny, 0, 1))
                            cmdFlag.Parameters.AddWithValue("@id", f.Item1)
                            cmdFlag.ExecuteNonQuery()
                        End Using
                        If Not existsAny Then
                            res.MarkedMissingFolders += 1
                        End If
                    Next

                    SqliteDbService.SetMetaValue(conn, "last_rescan_utc", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), tx)
                    tx.Commit()
                End Using
            End Using

            If progressLog IsNot Nothing Then
                progressLog(String.Format("SQLite DB 同期完了: 撮影日 {0}件 / フォルダ {1}件 / 未接続保護 {2}件", res.ImportedShoots, res.ImportedFolders, res.MarkedMissingFolders))
            End If
            Return res
        End Function

        ''' <summary>
        ''' MasterForm の単一ステージ実スキャン結果（作業用 / 作業完了後 / 長期アーカイブ）を
        ''' SQLite（shoots / folders / folder_persons / 写真枚数）へ即座に同期します。
        ''' 移動済み・削除済み撮影日もオンラインドライブ確認のうえ安全に整合させます（外付け未接続時は既存レコードを保護）。
        ''' </summary>
        Public Shared Function SyncScannedStageToDb(stage As PhotoStage,
                                                    stageRecs As List(Of StageDateRecord),
                                                    cfg As AppConfig,
                                                    Optional progressLog As Action(Of String) = Nothing) As DbMigrationResult
            Dim res As New DbMigrationResult()
            If cfg Is Nothing Then Return res

            SqliteDbService.EnsureDatabaseReady(cfg)
            Dim stageJp As String = SqliteDbService.StageEnumToJapanese(stage)
            Dim safeRecs As List(Of StageDateRecord) = If(stageRecs, New List(Of StageDateRecord)())

            ' 対象ステージのルート接続状況を確認（全ルート未接続ならオフラインとみなし削除/未検出化しない）
            Dim stageRoots As List(Of String) = GetStageRootPaths(stage, cfg)
            Dim onlineStageRoots As List(Of String) = stageRoots.Where(Function(r) Not String.IsNullOrWhiteSpace(r) AndAlso Directory.Exists(r)).ToList()
            Dim hasAnyOnlineRoot As Boolean = (onlineStageRoots.Count > 0)

            Dim seenShootDates As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    For Each rec In safeRecs
                        If rec Is Nothing Then Continue For
                        Dim dk As String = SqliteDbService.NormalizeShootDateKey(rec.DateKey)
                        If String.IsNullOrWhiteSpace(dk) Then Continue For
                        seenShootDates.Add(dk)

                        Dim rootScene As SceneDocument = ResolveBestDateScene(rec)
                        Dim shootCat As String = If(rootScene IsNot Nothing, rootScene.Category, "")
                        Dim shootEv As String = If(rootScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(rootScene.EventName), rootScene.EventName, rec.EventSummary)

                        SqliteDbService.UpsertShoot(conn, tx, dk, shootCat, shootEv, stageJp, rec.DevPath, rec.RawPath, rec.ImportPath)

                        ' オンライン確認できたルートで実際に存在しなくなった旧パスはクリアして表示ズレを防ぐ
                        Using cmdClearPaths As SqliteCommand = conn.CreateCommand()
                            cmdClearPaths.Transaction = tx
                            cmdClearPaths.CommandText =
                                "UPDATE shoots SET " &
                                "  dev_date_dir = CASE WHEN @dev <> '' THEN @dev WHEN @devOnline = 1 THEN '' ELSE dev_date_dir END, " &
                                "  raw_date_dir = CASE WHEN @raw <> '' THEN @raw WHEN @rawOnline = 1 THEN '' ELSE raw_date_dir END, " &
                                "  import_date_dir = CASE WHEN @imp <> '' THEN @imp WHEN @impOnline = 1 THEN '' ELSE import_date_dir END, " &
                                "  stage = @st, updated_at = @ua " &
                                "WHERE shoot_date = @sd;"
                            cmdClearPaths.Parameters.AddWithValue("@dev", If(rec.DevPath, "").Trim())
                            cmdClearPaths.Parameters.AddWithValue("@raw", If(rec.RawPath, "").Trim())
                            cmdClearPaths.Parameters.AddWithValue("@imp", If(rec.ImportPath, "").Trim())
                            cmdClearPaths.Parameters.AddWithValue("@devOnline", If(IsStageRootKindOnline(stage, "Dev", cfg), 1, 0))
                            cmdClearPaths.Parameters.AddWithValue("@rawOnline", If(IsStageRootKindOnline(stage, "Raw", cfg), 1, 0))
                            cmdClearPaths.Parameters.AddWithValue("@impOnline", If(IsStageRootKindOnline(stage, "Import", cfg), 1, 0))
                            cmdClearPaths.Parameters.AddWithValue("@st", stageJp)
                            cmdClearPaths.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                            cmdClearPaths.Parameters.AddWithValue("@sd", dk)
                            cmdClearPaths.ExecuteNonQuery()
                        End Using
                        res.ImportedShoots += 1

                        ' 日付配下の子・孫フォルダ（および日付直下構成）を SQLite へ同期
                        Dim relTargets As Dictionary(Of String, Tuple(Of String, String, String)) = CollectFolderTriplesForDate(rec)
                        Dim seenFolderKeysForDate As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                        For Each kv In relTargets
                            Dim relKey As String = SqliteDbService.NormalizeFolderKey(kv.Key)
                            Dim devDir As String = kv.Value.Item1
                            Dim impDir As String = kv.Value.Item2
                            Dim rawDir As String = kv.Value.Item3

                            Dim bestInfoDir As String = PickBestPhotoInfoDir(devDir, impDir)
                            Dim doc As PhotoInfoDocument = If(Not String.IsNullOrWhiteSpace(bestInfoDir), PhotoInfoService.Read(bestInfoDir), New PhotoInfoDocument())
                            If String.IsNullOrWhiteSpace(doc.ShootDate) Then doc.ShootDate = dk

                            Dim sc As SceneDocument = ResolveBestFolderScene(devDir, impDir, rootScene)
                            If String.IsNullOrWhiteSpace(doc.Category) AndAlso sc IsNot Nothing Then doc.Category = sc.Category
                            If String.IsNullOrWhiteSpace(doc.EventName) AndAlso sc IsNot Nothing Then doc.EventName = sc.EventName

                            Dim impCnt As Integer = FolderCountCacheService.CountImportFilesInFolder(impDir, cfg)
                            Dim rawCnt As Integer = FolderCountCacheService.CountRawFilesInFolder(rawDir, cfg)
                            Dim devCnt As Integer = FolderCountCacheService.CountImageFilesInFolder(devDir, cfg)
                            If impCnt > 0 OrElse rawCnt > 0 OrElse devCnt > 0 Then res.UpdatedPhotoCounts += 1

                            Dim arcPath As String = If(stage = PhotoStage.Archive, If(Not String.IsNullOrWhiteSpace(devDir), devDir, If(Not String.IsNullOrWhiteSpace(impDir), impDir, rawDir)), "")
                            Dim fid As Long = SqliteDbService.UpsertFolderCore(
                                conn, tx, dk, relKey, devDir, rawDir, impDir, arcPath,
                                If(doc.Category, "").Trim(),
                                If(doc.EventName, "").Trim(),
                                If(doc.MegaLink, "").Trim(),
                                If(doc.GigaFileLink, "").Trim(),
                                If(doc.DlPassword, "").Trim(),
                                If(doc.GigaFileExpiry, "").Trim(),
                                rawCnt, devCnt,
                                If(doc.Notes, "").Trim(),
                                isMissing:=0,
                                importPhotoCount:=impCnt,
                                picolinUrl:=If(doc.PicolinLink, "").Trim(),
                                picolinPassword:=If(doc.PicolinPassword, "").Trim(),
                                picolinExpiry:=If(doc.PicolinExpiry, "").Trim(),
                                googleDriveUrl:=If(doc.GoogleDriveLink, "").Trim())

                            SqliteDbService.ReplaceFolderPersons(conn, tx, fid, dk, doc)
                            seenFolderKeysForDate.Add(relKey)
                            res.ImportedFolders += 1
                            res.ImportedPersons += Math.Max(1, If(doc.Persons IsNot Nothing, doc.Persons.Count, 0))
                        Next

                        ' 同日付内でリネーム・削除された旧サブフォルダ行を is_missing = 1 にして件数ズレを防ぐ
                        Dim existingSubRows As New List(Of Tuple(Of Long, String, String, String, String))()
                        Using cmdSubs As SqliteCommand = conn.CreateCommand()
                            cmdSubs.Transaction = tx
                            cmdSubs.CommandText = "SELECT id, folder_key, dev_path, import_path, raw_path FROM folders WHERE shoot_date = @sd AND is_missing = 0;"
                            cmdSubs.Parameters.AddWithValue("@sd", dk)
                            Using r As SqliteDataReader = cmdSubs.ExecuteReader()
                                While r.Read()
                                    existingSubRows.Add(Tuple.Create(
                                        SqliteDbService.ReadLong(r, 0),
                                        SqliteDbService.NormalizeFolderKey(SqliteDbService.ReadStr(r, 1)),
                                        SqliteDbService.ReadStr(r, 2),
                                        SqliteDbService.ReadStr(r, 3),
                                        SqliteDbService.ReadStr(r, 4)))
                                End While
                            End Using
                        End Using

                        For Each subRow In existingSubRows
                            If seenFolderKeysForDate.Contains(subRow.Item2) Then Continue For
                            Dim existsAny As Boolean =
                                (Not String.IsNullOrWhiteSpace(subRow.Item3) AndAlso Directory.Exists(subRow.Item3)) OrElse
                                (Not String.IsNullOrWhiteSpace(subRow.Item4) AndAlso Directory.Exists(subRow.Item4)) OrElse
                                (Not String.IsNullOrWhiteSpace(subRow.Item5) AndAlso Directory.Exists(subRow.Item5))
                            If Not existsAny Then
                                Using cmdMiss As SqliteCommand = conn.CreateCommand()
                                    cmdMiss.Transaction = tx
                                    cmdMiss.CommandText = "UPDATE folders SET is_missing = 1, updated_at = @ua WHERE id = @id;"
                                    cmdMiss.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdMiss.Parameters.AddWithValue("@id", subRow.Item1)
                                    cmdMiss.ExecuteNonQuery()
                                End Using
                                res.MarkedMissingFolders += 1
                            End If
                        Next
                    Next

                    ' 現ステージに以前登録されていたが今回の実スキャンで見つからなかった撮影日を整合（オンライン時のみ）
                    If hasAnyOnlineRoot Then
                        Dim staleShoots As New List(Of Tuple(Of String, String, String, String))()
                        Using cmdStale As SqliteCommand = conn.CreateCommand()
                            cmdStale.Transaction = tx
                            cmdStale.CommandText = "SELECT shoot_date, dev_date_dir, raw_date_dir, import_date_dir FROM shoots WHERE stage = @st;"
                            cmdStale.Parameters.AddWithValue("@st", stageJp)
                            Using r As SqliteDataReader = cmdStale.ExecuteReader()
                                While r.Read()
                                    Dim oldDk As String = SqliteDbService.NormalizeShootDateKey(SqliteDbService.ReadStr(r, 0))
                                    If Not String.IsNullOrWhiteSpace(oldDk) AndAlso Not seenShootDates.Contains(oldDk) Then
                                        staleShoots.Add(Tuple.Create(oldDk, SqliteDbService.ReadStr(r, 1), SqliteDbService.ReadStr(r, 2), SqliteDbService.ReadStr(r, 3)))
                                    End If
                                End While
                            End Using
                        End Using

                        For Each stale In staleShoots
                            Dim oldDk As String = stale.Item1
                            Dim oldDev As String = stale.Item2
                            Dim oldRaw As String = stale.Item3
                            Dim oldImp As String = stale.Item4

                            ' 1) 他ステージへ移動済みかチェック（作業用 / 作業完了後 / 長期アーカイブ）
                            Dim movedStageJp As String = ""
                            Dim newDev As String = ""
                            Dim newRaw As String = ""
                            Dim newImp As String = ""
                            If TryLocateShootInOtherStage(oldDk, stage, cfg, movedStageJp, newDev, newRaw, newImp) Then
                                Using cmdMove As SqliteCommand = conn.CreateCommand()
                                    cmdMove.Transaction = tx
                                    cmdMove.CommandText =
                                        "UPDATE shoots SET stage = @st, " &
                                        "  dev_date_dir = CASE WHEN @dev <> '' THEN @dev ELSE dev_date_dir END, " &
                                        "  raw_date_dir = CASE WHEN @raw <> '' THEN @raw ELSE raw_date_dir END, " &
                                        "  import_date_dir = CASE WHEN @imp <> '' THEN @imp ELSE import_date_dir END, " &
                                        "  updated_at = @ua " &
                                        "WHERE shoot_date = @sd;"
                                    cmdMove.Parameters.AddWithValue("@st", movedStageJp)
                                    cmdMove.Parameters.AddWithValue("@dev", newDev)
                                    cmdMove.Parameters.AddWithValue("@raw", newRaw)
                                    cmdMove.Parameters.AddWithValue("@imp", newImp)
                                    cmdMove.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdMove.Parameters.AddWithValue("@sd", oldDk)
                                    cmdMove.ExecuteNonQuery()
                                End Using
                                Continue For
                            End If

                            ' 2) 以前記録されていたパスのドライブ（または対象ステージルート）がオンラインで、実フォルダが存在しない場合のみ「未検出」へ非破壊退避
                            Dim canConfirmMissing As Boolean = IsOldShootMissingConfirmed(stage, oldDev, oldRaw, oldImp, cfg)
                            If canConfirmMissing Then
                                Using cmdHideShoot As SqliteCommand = conn.CreateCommand()
                                    cmdHideShoot.Transaction = tx
                                    cmdHideShoot.CommandText = "UPDATE shoots SET stage = '未検出', updated_at = @ua WHERE shoot_date = @sd;"
                                    cmdHideShoot.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdHideShoot.Parameters.AddWithValue("@sd", oldDk)
                                    cmdHideShoot.ExecuteNonQuery()
                                End Using
                                Using cmdHideFolders As SqliteCommand = conn.CreateCommand()
                                    cmdHideFolders.Transaction = tx
                                    cmdHideFolders.CommandText = "UPDATE folders SET is_missing = 1, updated_at = @ua WHERE shoot_date = @sd;"
                                    cmdHideFolders.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdHideFolders.Parameters.AddWithValue("@sd", oldDk)
                                    cmdHideFolders.ExecuteNonQuery()
                                End Using
                                res.MarkedMissingFolders += 1
                            End If
                        Next
                    End If

                    SqliteDbService.SetMetaValue(conn, "last_rescan_utc", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), tx)
                    tx.Commit()
                End Using
            End Using

            If progressLog IsNot Nothing Then
                progressLog(String.Format("SQLite DB を最新化しました [{0}]: 撮影日 {1}件 / フォルダ {2}件", stageJp, res.ImportedShoots, res.ImportedFolders))
            End If
            Return res
        End Function

        ''' <summary>
        ''' 管理段階・ルート・Pathsについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetStageRootPaths(stage As PhotoStage, cfg As AppConfig) As List(Of String)
            Dim list As New List(Of String)()
            If cfg Is Nothing Then Return list
            Select Case stage
                Case PhotoStage.Working
                    If Not String.IsNullOrWhiteSpace(cfg.ImportRoot2) Then list.Add(ConfigService.NormalizeDirPath(cfg.ImportRoot2))
                    If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2) Then list.Add(ConfigService.NormalizeDirPath(cfg.RawSaveRoot2))
                Case PhotoStage.Completed
                    If Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot) Then list.Add(ConfigService.NormalizeDirPath(cfg.DevelopedRoot))
                    If Not String.IsNullOrWhiteSpace(cfg.ImportRoot1) Then list.Add(ConfigService.NormalizeDirPath(cfg.ImportRoot1))
                    If Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot) Then list.Add(ConfigService.NormalizeDirPath(cfg.RawSaveRoot))
                Case PhotoStage.Archive
                    If Not String.IsNullOrWhiteSpace(cfg.DevelopedArchiveRoot) Then list.Add(ConfigService.NormalizeDirPath(cfg.DevelopedArchiveRoot))
                    If Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot) Then list.Add(ConfigService.NormalizeDirPath(cfg.ImportArchiveRoot))
                    If Not String.IsNullOrWhiteSpace(cfg.RawArchiveRoot) Then list.Add(ConfigService.NormalizeDirPath(cfg.RawArchiveRoot))
            End Select
            Return list
        End Function

        ''' <summary>
        ''' 管理段階・ルート・Kind・オンライン照合が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsStageRootKindOnline(stage As PhotoStage, kind As String, cfg As AppConfig) As Boolean
            If cfg Is Nothing Then Return False
            Dim rootPath As String = ""
            Select Case stage
                Case PhotoStage.Working
                    If kind = "Import" Then rootPath = cfg.ImportRoot2
                    If kind = "Raw" Then rootPath = cfg.RawSaveRoot2
                    If kind = "Dev" Then rootPath = cfg.DevelopedRoot
                Case PhotoStage.Completed
                    If kind = "Import" Then rootPath = cfg.ImportRoot1
                    If kind = "Raw" Then rootPath = cfg.RawSaveRoot
                    If kind = "Dev" Then rootPath = cfg.DevelopedRoot
                Case PhotoStage.Archive
                    If kind = "Import" Then rootPath = cfg.ImportArchiveRoot
                    If kind = "Raw" Then rootPath = cfg.RawArchiveRoot
                    If kind = "Dev" Then rootPath = cfg.DevelopedArchiveRoot
            End Select
            Return Not String.IsNullOrWhiteSpace(rootPath) AndAlso Directory.Exists(rootPath)
        End Function

        ''' <summary>
        ''' Locate・Shoot・Other・管理段階について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryLocateShootInOtherStage(dateKey As String,
                                                           excludeStage As PhotoStage,
                                                           cfg As AppConfig,
                                                           ByRef outStageJp As String,
                                                           ByRef outDev As String,
                                                           ByRef outRaw As String,
                                                           ByRef outImp As String) As Boolean
            outStageJp = ""
            outDev = ""
            outRaw = ""
            outImp = ""
            If String.IsNullOrWhiteSpace(dateKey) OrElse cfg Is Nothing Then Return False

            ' 1) Working チェック
            If excludeStage <> PhotoStage.Working Then
                Dim wImp As String = If(Not String.IsNullOrWhiteSpace(cfg.ImportRoot2), Path.Combine(cfg.ImportRoot2, dateKey), "")
                Dim wRaw As String = If(Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot2), Path.Combine(cfg.RawSaveRoot2, dateKey), "")
                Dim hasWImp As Boolean = Not String.IsNullOrWhiteSpace(wImp) AndAlso Directory.Exists(wImp)
                Dim hasWRaw As Boolean = Not String.IsNullOrWhiteSpace(wRaw) AndAlso Directory.Exists(wRaw)
                If hasWImp OrElse hasWRaw Then
                    Dim wDev As String = If(Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot), Path.Combine(cfg.DevelopedRoot, dateKey), "")
                    outStageJp = "作業用"
                    outImp = If(hasWImp, wImp, "")
                    outRaw = If(hasWRaw, wRaw, "")
                    outDev = If(Not String.IsNullOrWhiteSpace(wDev) AndAlso Directory.Exists(wDev), wDev, "")
                    Return True
                End If
            End If

            ' 2) Completed チェック
            If excludeStage <> PhotoStage.Completed Then
                Dim cDev As String = If(Not String.IsNullOrWhiteSpace(cfg.DevelopedRoot), Path.Combine(cfg.DevelopedRoot, dateKey), "")
                Dim cImp As String = If(Not String.IsNullOrWhiteSpace(cfg.ImportRoot1), Path.Combine(cfg.ImportRoot1, dateKey), "")
                Dim cRaw As String = If(Not String.IsNullOrWhiteSpace(cfg.RawSaveRoot), Path.Combine(cfg.RawSaveRoot, dateKey), "")
                Dim hasCDev As Boolean = Not String.IsNullOrWhiteSpace(cDev) AndAlso Directory.Exists(cDev)
                Dim hasCImp As Boolean = Not String.IsNullOrWhiteSpace(cImp) AndAlso Directory.Exists(cImp)
                Dim hasCRaw As Boolean = Not String.IsNullOrWhiteSpace(cRaw) AndAlso Directory.Exists(cRaw)
                If hasCDev OrElse hasCImp OrElse hasCRaw Then
                    outStageJp = "作業完了後"
                    outDev = If(hasCDev, cDev, "")
                    outImp = If(hasCImp, cImp, "")
                    outRaw = If(hasCRaw, cRaw, "")
                    Return True
                End If
            End If

            ' 3) Archive チェック（年\期 配下）
            If excludeStage <> PhotoStage.Archive Then
                Dim dtArc As DateTime? = ConfigService.ResolveDateFromFolderName(dateKey)
                Dim periodSub As String = If(dtArc.HasValue, ConfigService.GetArchiveSubPathForDate(dtArc.Value, cfg), "")
                If Not String.IsNullOrWhiteSpace(periodSub) Then
                    Dim aDev As String = If(Not String.IsNullOrWhiteSpace(cfg.DevelopedArchiveRoot), Path.Combine(cfg.DevelopedArchiveRoot, periodSub, dateKey), "")
                    Dim aImp As String = If(Not String.IsNullOrWhiteSpace(cfg.ImportArchiveRoot), Path.Combine(cfg.ImportArchiveRoot, periodSub, dateKey), "")
                    Dim aRaw As String = If(Not String.IsNullOrWhiteSpace(cfg.RawArchiveRoot), Path.Combine(cfg.RawArchiveRoot, periodSub, dateKey), "")
                    Dim hasADev As Boolean = Not String.IsNullOrWhiteSpace(aDev) AndAlso Directory.Exists(aDev)
                    Dim hasAImp As Boolean = Not String.IsNullOrWhiteSpace(aImp) AndAlso Directory.Exists(aImp)
                    Dim hasARaw As Boolean = Not String.IsNullOrWhiteSpace(aRaw) AndAlso Directory.Exists(aRaw)
                    If hasADev OrElse hasAImp OrElse hasARaw Then
                        outStageJp = "長期アーカイブ"
                        outDev = If(hasADev, aDev, "")
                        outImp = If(hasAImp, aImp, "")
                        outRaw = If(hasARaw, aRaw, "")
                        Return True
                    End If
                End If
            End If

            Return False
        End Function

        ''' <summary>
        ''' 古い・Shoot・欠損・Confirmedが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsOldShootMissingConfirmed(stage As PhotoStage, oldDev As String, oldRaw As String, oldImp As String, cfg As AppConfig) As Boolean
            Dim recordedPaths As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(oldDev) Then recordedPaths.Add(oldDev.Trim())
            If Not String.IsNullOrWhiteSpace(oldRaw) Then recordedPaths.Add(oldRaw.Trim())
            If Not String.IsNullOrWhiteSpace(oldImp) Then recordedPaths.Add(oldImp.Trim())

            ' パス未記録なら現ステージの全オンラインルート上で見つからなかったので未検出確定
            If recordedPaths.Count = 0 Then Return True

            Dim checkedAtLeastOneOnlineDrive As Boolean = False
            For Each p In recordedPaths
                Try
                    If Directory.Exists(p) Then
                        ' Working のみ例外：Import/RAW が消えて現像後(G:)だけ残っている場合は Working からは卒業済み
                        If stage = PhotoStage.Working AndAlso StartsWithBase(p, cfg.DevelopedRoot) Then
                            Continue For
                        End If
                        Return False
                    End If
                    Dim rootDrive As String = Path.GetPathRoot(p)
                    If Not String.IsNullOrWhiteSpace(rootDrive) AndAlso Directory.Exists(rootDrive) Then
                        checkedAtLeastOneOnlineDrive = True
                    Else
                        ' 外付けドライブ未接続の可能性が高いため保護する
                        Return False
                    End If
                Catch
                    Return False
                End Try
            Next
            Return checkedAtLeastOneOnlineDrive
        End Function

        ''' <summary>
        ''' 既存の message_templates.json から message_templates テーブルへ非破壊インポートします（元の JSON は保持）。
        ''' </summary>
        Public Shared Function MigrateTemplatesFromJsonToDb(cfg As AppConfig) As Integer
            If cfg Is Nothing Then Return 0
            SqliteDbService.EnsureDatabaseReady(cfg)

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Using cmdCnt As SqliteCommand = conn.CreateCommand()
                    cmdCnt.CommandText = "SELECT COUNT(*) FROM message_templates;"
                    Dim existing As Integer = Convert.ToInt32(cmdCnt.ExecuteScalar())
                    If existing > 0 Then Return 0
                End Using
            End Using

            Dim store As MessageTemplateStore = MessageTemplateService.LoadStoreFromJsonOnly(cfg.MessageTemplatesPath)
            If store Is Nothing Then Return 0
            MessageTemplateService.SaveStoreToDb(cfg, store)
            Return If(store.Templates IsNot Nothing, store.Templates.Count, 0)
        End Function

        ''' <summary>
        ''' X（旧Twitter）・履歴・Into・モデル一覧について外部データを取り込む（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function ImportXHistoryIntoModels(cfg As AppConfig) As Integer
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.XHistoryPath) OrElse Not File.Exists(cfg.XHistoryPath) Then Return 0
            Dim entries As List(Of XHistoryEntry) = XHistoryService.LoadHistory(cfg.XHistoryPath)
            If entries Is Nothing OrElse entries.Count = 0 Then Return 0

            Dim count As Integer = 0
            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    For Each e In entries
                        If e Is Nothing Then Continue For
                        Dim modelId As Long? = SqliteDbService.FindOrCreateModel(conn, tx, e.Name, e.XAccount, e.LastDate)
                        If modelId.HasValue Then count += 1
                    Next
                    tx.Commit()
                End Using
            End Using
            Return count
        End Function

        ''' <summary>
        ''' 既存・Excel台帳・管理台帳について外部データを取り込む（SQLite DB へアクセス・Excel台帳と連携）。
        ''' </summary>
        Private Shared Function ImportExistingExcelLedger(cfg As AppConfig) As Integer
            Dim rows As List(Of LedgerRow) = ExcelLedgerService.ReadRows(cfg.ExcelPath, cfg)
            If rows Is Nothing OrElse rows.Count = 0 Then Return 0

            Dim grouped = rows.GroupBy(Function(r) SqliteDbService.NormalizeFolderKey(r.RelativePath), StringComparer.OrdinalIgnoreCase)
            Dim importedFolders As Integer = 0

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    For Each grp In grouped
                        Dim fk As String = grp.Key
                        If String.IsNullOrWhiteSpace(fk) Then Continue For
                        Dim list As List(Of LedgerRow) = grp.ToList()
                        Dim first As LedgerRow = list(0)

                        Dim dk As String = SqliteDbService.NormalizeShootDateKey(first.ShootDate)
                        If String.IsNullOrWhiteSpace(dk) Then
                            Dim seg0 As String = fk.Split("\"c)(0)
                            dk = SqliteDbService.NormalizeShootDateKey(seg0)
                        End If
                        If String.IsNullOrWhiteSpace(dk) Then Continue For

                        Dim devFull As String = ExcelLedgerService.JoinBaseAndRel(first.DevBaseFolder, fk)
                        Dim impFull As String = ExcelLedgerService.JoinBaseAndRel(first.ImportBaseFolder, fk)
                        Dim rawFull As String = ExcelLedgerService.JoinBaseAndRel(first.RawBaseFolder, fk)

                        Dim stageJp As String = DetectStageFromPaths(devFull, impFull, rawFull, cfg)
                        Dim devDateDir As String = If(Not String.IsNullOrWhiteSpace(first.DevBaseFolder), Path.Combine(first.DevBaseFolder, fk.Split("\"c)(0)), "")
                        Dim impDateDir As String = If(Not String.IsNullOrWhiteSpace(first.ImportBaseFolder), Path.Combine(first.ImportBaseFolder, fk.Split("\"c)(0)), "")
                        Dim rawDateDir As String = If(Not String.IsNullOrWhiteSpace(first.RawBaseFolder), Path.Combine(first.RawBaseFolder, fk.Split("\"c)(0)), "")
                        Dim arcPath As String = If(String.Equals(stageJp, "長期アーカイブ", StringComparison.Ordinal), If(Not String.IsNullOrWhiteSpace(devFull), devFull, If(Not String.IsNullOrWhiteSpace(impFull), impFull, rawFull)), "")

                        SqliteDbService.UpsertShoot(conn, tx, dk, first.Category, first.EventName, stageJp, devDateDir, rawDateDir, impDateDir)

                        Dim existsAny As Boolean =
                            (Not String.IsNullOrWhiteSpace(devFull) AndAlso Directory.Exists(devFull)) OrElse
                            (Not String.IsNullOrWhiteSpace(impFull) AndAlso Directory.Exists(impFull)) OrElse
                            (Not String.IsNullOrWhiteSpace(rawFull) AndAlso Directory.Exists(rawFull))

                        Dim doc As New PhotoInfoDocument() With {
                            .ShootDate = dk,
                            .Category = If(first.Category, "").Trim(),
                            .EventName = If(first.EventName, "").Trim(),
                            .MegaLink = If(first.MegaLink, "").Trim(),
                            .GigaFileLink = If(first.GigaFileLink, "").Trim(),
                            .Notes = If(first.Comment, "").Trim(),
                            .IsSent = String.Equals(If(first.SentStatus, "").Trim(), "送付済み", StringComparison.OrdinalIgnoreCase),
                            .SentStatus = If(first.SentStatus, "未送付").Trim()
                        }
                        For Each r In list.OrderBy(Function(x) ParseOrderSafe(x.PersonIndex))
                            doc.Persons.Add(New PersonEntry() With {
                                .Name = If(r.ModelName, "").Trim(),
                                .XAccount = If(r.XAccount, "").Trim(),
                                .CostumeOrChar = If(r.CostumeOrChar, "").Trim()
                            })
                        Next

                        Dim fid As Long = SqliteDbService.UpsertFolderCore(
                            conn, tx, dk, fk, devFull, rawFull, impFull, arcPath,
                            doc.Category, doc.EventName, doc.MegaLink, doc.GigaFileLink,
                            "", "", -1, -1, doc.Notes, If(existsAny, 0, 1))

                        SqliteDbService.ReplaceFolderPersons(conn, tx, fid, dk, doc)
                        importedFolders += 1
                    Next
                    tx.Commit()
                End Using
            End Using
            Return importedFolders
        End Function

        ''' <summary>
        ''' フォルダ・Triples・撮影日について対象データを収集する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function CollectFolderTriplesForDate(rec As StageDateRecord) As Dictionary(Of String, Tuple(Of String, String, String))
            Dim map As New Dictionary(Of String, Tuple(Of String, String, String))(StringComparer.OrdinalIgnoreCase)
            If rec Is Nothing OrElse String.IsNullOrWhiteSpace(rec.DateKey) Then Return map

            Dim subKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            CollectSubRelativeKeys(rec.DevPath, rec.DateKey, subKeys)
            CollectSubRelativeKeys(rec.ImportPath, rec.DateKey, subKeys)
            CollectSubRelativeKeys(rec.RawPath, rec.DateKey, subKeys)

            ' 日付直下に写真情報.txt がある場合、またはサブフォルダが0件の1日1人構成の場合は日付ルート自体を登録
            Dim dateRootHasTxt As Boolean =
                (Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso File.Exists(Path.Combine(rec.DevPath, PhotoInfoService.PhotoInfoFileName))) OrElse
                (Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso File.Exists(Path.Combine(rec.ImportPath, PhotoInfoService.PhotoInfoFileName)))

            If dateRootHasTxt OrElse subKeys.Count = 0 Then
                map(rec.DateKey) = Tuple.Create(If(rec.DevPath, ""), If(rec.ImportPath, ""), If(rec.RawPath, ""))
            End If

            For Each rel In subKeys
                Dim subPart As String = rel.Substring(rec.DateKey.Length).TrimStart("\"c)
                Dim d As String = If(Not String.IsNullOrWhiteSpace(rec.DevPath), Path.Combine(rec.DevPath, subPart), "")
                Dim im As String = If(Not String.IsNullOrWhiteSpace(rec.ImportPath), Path.Combine(rec.ImportPath, subPart), "")
                Dim rw As String = If(Not String.IsNullOrWhiteSpace(rec.RawPath), Path.Combine(rec.RawPath, subPart), "")
                map(rel) = Tuple.Create(
                    If(Not String.IsNullOrWhiteSpace(d) AndAlso Directory.Exists(d), d, ""),
                    If(Not String.IsNullOrWhiteSpace(im) AndAlso Directory.Exists(im), im, ""),
                    If(Not String.IsNullOrWhiteSpace(rw) AndAlso Directory.Exists(rw), rw, ""))
            Next

            Return map
        End Function

        ''' <summary>
        ''' サブ・相対・Keysについて対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectSubRelativeKeys(dateRootDir As String, dateKey As String, targetSet As HashSet(Of String))
            If String.IsNullOrWhiteSpace(dateRootDir) OrElse Not Directory.Exists(dateRootDir) Then Return
            Try
                For Each childDir In Directory.GetDirectories(dateRootDir)
                    Dim childName As String = Path.GetFileName(childDir)
                    If IsIgnoredDirName(childName) Then Continue For
                    Dim childRel As String = dateKey & "\" & childName
                    targetSet.Add(childRel)
                    Try
                        For Each grandDir In Directory.GetDirectories(childDir)
                            Dim grandName As String = Path.GetFileName(grandDir)
                            If IsIgnoredDirName(grandName) Then Continue For
                            targetSet.Add(childRel & "\" & grandName)
                        Next
                    Catch
                    End Try
                Next
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Ignored・ディレクトリ・名称が条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsIgnoredDirName(name As String) As Boolean
            If String.IsNullOrWhiteSpace(name) Then Return True
            If name.StartsWith(".") Then Return True
            If String.Equals(name, "backup", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "_backup", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase) Then Return True
            If String.Equals(name, "System Volume Information", StringComparison.OrdinalIgnoreCase) Then Return True
            Return False
        End Function

        ''' <summary>
        ''' Pick・Best・写真・写真情報・ディレクトリに関する処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function PickBestPhotoInfoDir(devDir As String, impDir As String) As String
            If Not String.IsNullOrWhiteSpace(devDir) AndAlso File.Exists(Path.Combine(devDir, PhotoInfoService.PhotoInfoFileName)) Then Return devDir
            If Not String.IsNullOrWhiteSpace(impDir) AndAlso File.Exists(Path.Combine(impDir, PhotoInfoService.PhotoInfoFileName)) Then Return impDir
            If Not String.IsNullOrWhiteSpace(devDir) AndAlso Directory.Exists(devDir) Then Return devDir
            If Not String.IsNullOrWhiteSpace(impDir) AndAlso Directory.Exists(impDir) Then Return impDir
            Return ""
        End Function

        ''' <summary>
        ''' Best・撮影日・撮影シーンについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveBestDateScene(rec As StageDateRecord) As SceneDocument
            If rec Is Nothing Then Return Nothing
            If Not String.IsNullOrWhiteSpace(rec.DevPath) AndAlso Directory.Exists(rec.DevPath) Then
                Dim s As SceneDocument = SceneService.ResolveForFolder(rec.DevPath)
                If s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.EventName) Then Return s
            End If
            If Not String.IsNullOrWhiteSpace(rec.ImportPath) AndAlso Directory.Exists(rec.ImportPath) Then
                Dim s As SceneDocument = SceneService.ResolveForFolder(rec.ImportPath)
                If s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.EventName) Then Return s
            End If
            Return Nothing
        End Function

        ''' <summary>
        ''' Best・フォルダ・撮影シーンについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveBestFolderScene(devDir As String, impDir As String, fallbackDateScene As SceneDocument) As SceneDocument
            If Not String.IsNullOrWhiteSpace(devDir) AndAlso Directory.Exists(devDir) Then
                Dim s As SceneDocument = SceneService.ResolveForFolder(devDir)
                If s IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(s.EventName) OrElse Not String.IsNullOrWhiteSpace(s.Category)) Then Return s
            End If
            If Not String.IsNullOrWhiteSpace(impDir) AndAlso Directory.Exists(impDir) Then
                Dim s As SceneDocument = SceneService.ResolveForFolder(impDir)
                If s IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(s.EventName) OrElse Not String.IsNullOrWhiteSpace(s.Category)) Then Return s
            End If
            Return fallbackDateScene
        End Function

        ''' <summary>
        ''' 管理段階・Pathsについて状態や対象を自動検出する。
        ''' </summary>
        Private Shared Function DetectStageFromPaths(devFull As String, impFull As String, rawFull As String, cfg As AppConfig) As String
            Dim allPaths As String() = {devFull, impFull, rawFull}
            For Each p In allPaths
                If String.IsNullOrWhiteSpace(p) Then Continue For
                If StartsWithBase(p, cfg.ImportRoot2) OrElse StartsWithBase(p, cfg.RawSaveRoot2) Then Return "作業用"
            Next
            For Each p In allPaths
                If String.IsNullOrWhiteSpace(p) Then Continue For
                If StartsWithBase(p, cfg.DevelopedArchiveRoot) OrElse StartsWithBase(p, cfg.ImportArchiveRoot) OrElse StartsWithBase(p, cfg.RawArchiveRoot) Then Return "長期アーカイブ"
            Next
            Return "作業完了後"
        End Function

        ''' <summary>
        ''' Starts・基準に関する処理を実行する。
        ''' </summary>
        Private Shared Function StartsWithBase(fullPath As String, baseRoot As String) As Boolean
            If String.IsNullOrWhiteSpace(fullPath) OrElse String.IsNullOrWhiteSpace(baseRoot) Then Return False
            Dim normB As String = ConfigService.NormalizeDirPath(baseRoot)
            If String.IsNullOrWhiteSpace(normB) Then Return False
            Dim pfx As String = If(normB.EndsWith("\"), normB, normB & "\")
            Return fullPath.StartsWith(pfx, StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' Order・安全について文字列やデータを解析して構造化する。
        ''' </summary>
        Private Shared Function ParseOrderSafe(raw As String) As Integer
            Dim v As Integer
            If Integer.TryParse(If(raw, "").Trim(), v) AndAlso v > 0 Then Return v
            Return 1
        End Function

    End Class

End Namespace
