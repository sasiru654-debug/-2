Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FolderCountCacheService.vb
'   各日付フォルダのファイル枚数・RAW枚数・送付状況・ズレ件数をキャッシュし、マスター画面一覧表示を高速化するキャッシュサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' フォルダごとの 取込元 / RAW / 現像後 写真枚数キャッシュ計算・更新サービス。
    ''' </summary>
    Public NotInheritable Class FolderCountCacheService
        ''' <summary>
        ''' 静的ユーティリティクラス FolderCountCacheService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 取込元・ファイル群・フォルダについて対象件数を集計する。
        ''' </summary>
        Public Shared Function CountImportFilesInFolder(folderPath As String, cfg As AppConfig) As Integer
            If String.IsNullOrWhiteSpace(folderPath) OrElse cfg Is Nothing OrElse Not Directory.Exists(folderPath) Then Return 0
            Dim cnt As Integer = 0
            Try
                For Each f In Directory.EnumerateFiles(folderPath, "*", SearchOption.TopDirectoryOnly)
                    If FolderInfoTipService.IsSystemMetadataFile(f) Then Continue For
                    Dim ext As String = Path.GetExtension(f)
                    If cfg.IsImageExtension(ext) OrElse cfg.IsRawExtension(ext) Then
                        cnt += 1
                    End If
                Next
            Catch
            End Try
            Return cnt
        End Function

        ''' <summary>
        ''' RAW・ファイル群・フォルダについて対象件数を集計する。
        ''' </summary>
        Public Shared Function CountRawFilesInFolder(folderPath As String, cfg As AppConfig) As Integer
            If String.IsNullOrWhiteSpace(folderPath) OrElse cfg Is Nothing OrElse Not Directory.Exists(folderPath) Then Return 0
            Dim cnt As Integer = 0
            Try
                For Each f In Directory.EnumerateFiles(folderPath, "*", SearchOption.TopDirectoryOnly)
                    Dim ext As String = Path.GetExtension(f)
                    If cfg.IsRawExtension(ext) Then
                        cnt += 1
                    End If
                Next
            Catch
            End Try
            Return cnt
        End Function

        ''' <summary>
        ''' 画像・ファイル群・フォルダについて対象件数を集計する。
        ''' </summary>
        Public Shared Function CountImageFilesInFolder(folderPath As String, cfg As AppConfig) As Integer
            If String.IsNullOrWhiteSpace(folderPath) OrElse cfg Is Nothing OrElse Not Directory.Exists(folderPath) Then Return 0
            Dim cnt As Integer = 0
            Try
                For Each f In Directory.EnumerateFiles(folderPath, "*", SearchOption.TopDirectoryOnly)
                    If FolderInfoTipService.IsSystemMetadataFile(f) Then Continue For
                    Dim ext As String = Path.GetExtension(f)
                    If cfg.IsImageExtension(ext) Then
                        cnt += 1
                    End If
                Next
            Catch
            End Try
            Return cnt
        End Function

        ''' <summary>
        ''' 日付フォルダ配下（サブフォルダ含む）の取込元写真枚数を集計します。
        ''' </summary>
        Public Shared Function CountImportFilesInTree(dateFolderPath As String, cfg As AppConfig) As Integer
            Return CountFilesInTreeCore(dateFolderPath, cfg, countImages:=True, countRaws:=True)
        End Function

        ''' <summary>
        ''' 日付フォルダ配下（サブフォルダ含む）の RAW 写真枚数を集計します。
        ''' </summary>
        Public Shared Function CountRawFilesInTree(dateFolderPath As String, cfg As AppConfig) As Integer
            Return CountFilesInTreeCore(dateFolderPath, cfg, countImages:=False, countRaws:=True)
        End Function

        ''' <summary>
        ''' 日付フォルダ配下（サブフォルダ含む）の現像後画像枚数を集計します。
        ''' </summary>
        Public Shared Function CountImageFilesInTree(dateFolderPath As String, cfg As AppConfig) As Integer
            Return CountFilesInTreeCore(dateFolderPath, cfg, countImages:=True, countRaws:=False)
        End Function

        ''' <summary>
        ''' ファイル群・フォルダツリー・コアについて対象件数を集計する。
        ''' </summary>
        Private Shared Function CountFilesInTreeCore(rootFolderPath As String, cfg As AppConfig, countImages As Boolean, countRaws As Boolean) As Integer
            If String.IsNullOrWhiteSpace(rootFolderPath) OrElse cfg Is Nothing OrElse Not Directory.Exists(rootFolderPath) Then Return 0
            Dim total As Integer = 0
            Dim stack As New Stack(Of String)()
            stack.Push(rootFolderPath)
            While stack.Count > 0
                Dim dir As String = stack.Pop()
                Try
                    For Each f In Directory.EnumerateFiles(dir, "*", SearchOption.TopDirectoryOnly)
                        If countImages AndAlso FolderInfoTipService.IsSystemMetadataFile(f) Then Continue For
                        Dim ext As String = Path.GetExtension(f)
                        Dim matched As Boolean = (countImages AndAlso cfg.IsImageExtension(ext)) OrElse (countRaws AndAlso cfg.IsRawExtension(ext))
                        If matched Then
                            total += 1
                        End If
                    Next
                Catch
                End Try
                Try
                    For Each subDir In Directory.EnumerateDirectories(dir, "*", SearchOption.TopDirectoryOnly)
                        stack.Push(subDir)
                    Next
                Catch
                End Try
            End While
            Return total
        End Function

        ''' <summary>
        ''' 指定フォルダIDまたは相対キーの 取込元 / RAW / 現像後写真枚数を再集計して SQLite キャッシュを更新します。
        ''' </summary>
        Public Shared Sub RefreshFolderCounts(folderKey As String,
                                              rawFolder As String,
                                              devFolder As String,
                                              cfg As AppConfig,
                                              Optional importFolder As String = "")
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(folderKey) Then Return
            Dim normKey As String = SqliteDbService.NormalizeFolderKey(folderKey)
            Dim impCnt As Integer = If(Not String.IsNullOrWhiteSpace(importFolder) AndAlso Directory.Exists(importFolder), CountImportFilesInFolder(importFolder, cfg), -1)
            Dim rawCnt As Integer = If(Not String.IsNullOrWhiteSpace(rawFolder) AndAlso Directory.Exists(rawFolder), CountRawFilesInFolder(rawFolder, cfg), -1)
            Dim devCnt As Integer = If(Not String.IsNullOrWhiteSpace(devFolder) AndAlso Directory.Exists(devFolder), CountImageFilesInFolder(devFolder, cfg), -1)
            If impCnt < 0 AndAlso rawCnt < 0 AndAlso devCnt < 0 Then Return

            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "UPDATE folders SET " &
                            "  import_photo_count = CASE WHEN @ic >= 0 THEN @ic ELSE import_photo_count END, " &
                            "  raw_photo_count = CASE WHEN @rc >= 0 THEN @rc ELSE raw_photo_count END, " &
                            "  dev_photo_count = CASE WHEN @dc >= 0 THEN @dc ELSE dev_photo_count END, " &
                            "  updated_at = @ua " &
                            "WHERE LOWER(folder_key) = LOWER(@fk);"
                        cmd.Parameters.AddWithValue("@ic", impCnt)
                        cmd.Parameters.AddWithValue("@rc", rawCnt)
                        cmd.Parameters.AddWithValue("@dc", devCnt)
                        cmd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                        cmd.Parameters.AddWithValue("@fk", normKey)
                        cmd.ExecuteNonQuery()
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("FolderCountCacheService", ex, "RefreshFolderCounts")
            End Try
        End Sub

        ''' <summary>
        ''' SQLite に登録されている全実在フォルダの 取込元 / RAW / 現像後写真枚数を一括更新します（未接続ドライブは維持）。
        ''' </summary>
        Public Shared Function RefreshAllExistingFolderCounts(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As Integer
            If cfg Is Nothing Then Return 0
            Dim updated As Integer = 0
            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Dim rows As New List(Of Tuple(Of Long, String, String, String, Integer, Integer, Integer))()
                    Using cmdSel As SqliteCommand = conn.CreateCommand()
                        cmdSel.CommandText = "SELECT id, import_path, raw_path, dev_path, import_photo_count, raw_photo_count, dev_photo_count FROM folders;"
                        Using r As SqliteDataReader = cmdSel.ExecuteReader()
                            While r.Read()
                                rows.Add(Tuple.Create(
                                    SqliteDbService.ReadLong(r, 0),
                                    SqliteDbService.ReadStr(r, 1),
                                    SqliteDbService.ReadStr(r, 2),
                                    SqliteDbService.ReadStr(r, 3),
                                    SqliteDbService.ReadInt(r, 4),
                                    SqliteDbService.ReadInt(r, 5),
                                    SqliteDbService.ReadInt(r, 6)))
                            End While
                        End Using
                    End Using

                    ' DB更新の整合性を保つためトランザクションを開始する
                    Using tx As SqliteTransaction = conn.BeginTransaction()
                        For Each item In rows
                            Dim fid As Long = item.Item1
                            Dim impPath As String = item.Item2
                            Dim rawPath As String = item.Item3
                            Dim devPath As String = item.Item4
                            Dim newImp As Integer = item.Item5
                            Dim newRaw As Integer = item.Item6
                            Dim newDev As Integer = item.Item7
                            Dim changed As Boolean = False

                            If Not String.IsNullOrWhiteSpace(impPath) AndAlso Directory.Exists(impPath) Then
                                Dim c As Integer = CountImportFilesInFolder(impPath, cfg)
                                If c <> newImp Then
                                    newImp = c
                                    changed = True
                                End If
                            End If
                            If Not String.IsNullOrWhiteSpace(rawPath) AndAlso Directory.Exists(rawPath) Then
                                Dim c As Integer = CountRawFilesInFolder(rawPath, cfg)
                                If c <> newRaw Then
                                    newRaw = c
                                    changed = True
                                End If
                            End If
                            If Not String.IsNullOrWhiteSpace(devPath) AndAlso Directory.Exists(devPath) Then
                                Dim c As Integer = CountImageFilesInFolder(devPath, cfg)
                                If c <> newDev Then
                                    newDev = c
                                    changed = True
                                End If
                            End If

                            If changed Then
                                Using cmdUpd As SqliteCommand = conn.CreateCommand()
                                    cmdUpd.Transaction = tx
                                    cmdUpd.CommandText = "UPDATE folders SET import_photo_count = @ic, raw_photo_count = @rc, dev_photo_count = @dc, updated_at = @ua WHERE id = @id;"
                                    cmdUpd.Parameters.AddWithValue("@ic", newImp)
                                    cmdUpd.Parameters.AddWithValue("@rc", newRaw)
                                    cmdUpd.Parameters.AddWithValue("@dc", newDev)
                                    cmdUpd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdUpd.Parameters.AddWithValue("@id", fid)
                                    cmdUpd.ExecuteNonQuery()
                                End Using
                                updated += 1
                            End If
                        Next
                        tx.Commit()
                    End Using
                End Using

                If progressLog IsNot Nothing Then
                    progressLog(String.Format("写真枚数キャッシュ更新完了: {0} フォルダ更新", updated))
                End If
            Catch ex As Exception
                AppLogger.WriteError("FolderCountCacheService", ex, "RefreshAllExistingFolderCounts")
            End Try
            Return updated
        End Function

        ''' <summary>
        ''' MasterStageService.ScanStage の結果に SQLite の写真枚数・未送付件数を合算付与します。
        ''' </summary>
        Public Shared Sub EnrichStageRecordsWithDbStats(records As List(Of StageDateRecord), cfg As AppConfig)
            If records Is Nothing OrElse records.Count = 0 OrElse cfg Is Nothing Then Return
            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return

            Try
                Dim statsMap As New Dictionary(Of String, Tuple(Of Integer, Integer, Integer, Integer, Integer))(StringComparer.OrdinalIgnoreCase)
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "SELECT " &
                            "  f.shoot_date, " &
                            "  COUNT(DISTINCT f.id) AS fcnt, " &
                            "  COALESCE(SUM(f.import_photo_count), 0) AS imp_sum, " &
                            "  COALESCE(SUM(f.raw_photo_count), 0) AS raw_sum, " &
                            "  COALESCE(SUM(f.dev_photo_count), 0) AS dev_sum, " &
                            "  COALESCE(SUM(CASE WHEN EXISTS(SELECT 1 FROM folder_persons fp WHERE fp.folder_id = f.id AND fp.send_status <> '送付済み') THEN 1 ELSE 0 END), 0) AS unsent_cnt " &
                            "FROM folders f " &
                            "GROUP BY f.shoot_date;"
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                Dim dk As String = SqliteDbService.ReadStr(r, 0)
                                If Not String.IsNullOrWhiteSpace(dk) Then
                                    statsMap(dk) = Tuple.Create(
                                        SqliteDbService.ReadInt(r, 1),
                                        SqliteDbService.ReadInt(r, 2),
                                        SqliteDbService.ReadInt(r, 3),
                                        SqliteDbService.ReadInt(r, 4),
                                        SqliteDbService.ReadInt(r, 5))
                                End If
                            End While
                        End Using
                    End Using
                End Using

                For Each rec In records
                    Dim dk As String = SqliteDbService.NormalizeShootDateKey(rec.DateKey)
                    Dim st As Tuple(Of Integer, Integer, Integer, Integer, Integer) = Nothing
                    If statsMap.TryGetValue(dk, st) Then
                        rec.TotalFolderCount = st.Item1
                        rec.ImportPhotoCount = st.Item2
                        rec.RawPhotoCount = st.Item3
                        rec.DevPhotoCount = st.Item4
                        rec.UnsentFolderCount = st.Item5
                    End If
                Next
            Catch ex As Exception
                AppLogger.WriteError("FolderCountCacheService", ex, "EnrichStageRecordsWithDbStats")
            End Try
        End Sub

        ''' <summary>
        ''' MasterForm を開いた時・再スキャン時に、表示中ステージの実在フォルダから取込元 / RAW / 現像後枚数を直接再集計します。
        ''' 未接続ドライブや存在しないパスは既存の SQLite キャッシュ値を維持します。
        ''' 併せて SQLite の folders テーブル内キャッシュも最新値へ同期します。
        ''' </summary>
        Public Shared Sub RefreshStageRecordCountsFromDisk(records As List(Of StageDateRecord), cfg As AppConfig)
            If records Is Nothing OrElse records.Count = 0 OrElse cfg Is Nothing Then Return

            Dim dateKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each rec In records
                If rec Is Nothing Then Continue For
                Dim dk As String = SqliteDbService.NormalizeShootDateKey(rec.DateKey)
                If Not String.IsNullOrWhiteSpace(dk) Then
                    dateKeys.Add(dk)
                End If

                Dim impDir As String = ResolveExistingDatePath(rec.ImportPath, rec.Stage, "Import", rec.DateKey, cfg)
                If Not String.IsNullOrWhiteSpace(impDir) Then
                    If String.IsNullOrWhiteSpace(rec.ImportPath) Then rec.ImportPath = impDir
                    rec.ImportPhotoCount = CountImportFilesInTree(impDir, cfg)
                End If
                Dim rawDir As String = ResolveExistingDatePath(rec.RawPath, rec.Stage, "Raw", rec.DateKey, cfg)
                If Not String.IsNullOrWhiteSpace(rawDir) Then
                    If String.IsNullOrWhiteSpace(rec.RawPath) Then rec.RawPath = rawDir
                    rec.RawPhotoCount = CountRawFilesInTree(rawDir, cfg)
                End If
                Dim devDir As String = ResolveExistingDatePath(rec.DevPath, rec.Stage, "Dev", rec.DateKey, cfg)
                If Not String.IsNullOrWhiteSpace(devDir) Then
                    If String.IsNullOrWhiteSpace(rec.DevPath) Then rec.DevPath = devDir
                    rec.DevPhotoCount = CountImageFilesInTree(devDir, cfg)
                End If
            Next

            ' SQLite に登録済みの該当撮影日フォルダキャッシュも同期更新（存在しないドライブは維持）
            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If dateKeys.Count = 0 OrElse Not File.Exists(dbPath) Then Return

            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Dim targetRows As New List(Of Tuple(Of Long, String, String, String, Integer, Integer, Integer))()
                    Using cmdSel As SqliteCommand = conn.CreateCommand()
                        cmdSel.CommandText = "SELECT id, shoot_date, import_path, raw_path, dev_path, import_photo_count, raw_photo_count, dev_photo_count FROM folders;"
                        Using r As SqliteDataReader = cmdSel.ExecuteReader()
                            While r.Read()
                                Dim sd As String = SqliteDbService.ReadStr(r, 1)
                                If Not dateKeys.Contains(sd) Then Continue While
                                targetRows.Add(Tuple.Create(
                                    SqliteDbService.ReadLong(r, 0),
                                    SqliteDbService.ReadStr(r, 2),
                                    SqliteDbService.ReadStr(r, 3),
                                    SqliteDbService.ReadStr(r, 4),
                                    SqliteDbService.ReadInt(r, 5),
                                    SqliteDbService.ReadInt(r, 6),
                                    SqliteDbService.ReadInt(r, 7)))
                            End While
                        End Using
                    End Using

                    If targetRows.Count = 0 Then Return

                    ' DB更新の整合性を保つためトランザクションを開始する
                    Using tx As SqliteTransaction = conn.BeginTransaction()
                        For Each item In targetRows
                            Dim fid As Long = item.Item1
                            Dim impPath As String = item.Item2
                            Dim rawPath As String = item.Item3
                            Dim devPath As String = item.Item4
                            Dim newImp As Integer = item.Item5
                            Dim newRaw As Integer = item.Item6
                            Dim newDev As Integer = item.Item7
                            Dim changed As Boolean = False

                            If Not String.IsNullOrWhiteSpace(impPath) AndAlso Directory.Exists(impPath) Then
                                Dim c As Integer = CountImportFilesInFolder(impPath, cfg)
                                If c <> newImp Then
                                    newImp = c
                                    changed = True
                                End If
                            End If
                            If Not String.IsNullOrWhiteSpace(rawPath) AndAlso Directory.Exists(rawPath) Then
                                Dim c As Integer = CountRawFilesInFolder(rawPath, cfg)
                                If c <> newRaw Then
                                    newRaw = c
                                    changed = True
                                End If
                            End If
                            If Not String.IsNullOrWhiteSpace(devPath) AndAlso Directory.Exists(devPath) Then
                                Dim c As Integer = CountImageFilesInFolder(devPath, cfg)
                                If c <> newDev Then
                                    newDev = c
                                    changed = True
                                End If
                            End If

                            If changed Then
                                Using cmdUpd As SqliteCommand = conn.CreateCommand()
                                    cmdUpd.Transaction = tx
                                    cmdUpd.CommandText = "UPDATE folders SET import_photo_count = @ic, raw_photo_count = @rc, dev_photo_count = @dc, updated_at = @ua WHERE id = @id;"
                                    cmdUpd.Parameters.AddWithValue("@ic", newImp)
                                    cmdUpd.Parameters.AddWithValue("@rc", newRaw)
                                    cmdUpd.Parameters.AddWithValue("@dc", newDev)
                                    cmdUpd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                                    cmdUpd.Parameters.AddWithValue("@id", fid)
                                    cmdUpd.ExecuteNonQuery()
                                End Using
                            End If
                        Next
                        tx.Commit()
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("FolderCountCacheService", ex, "RefreshStageRecordCountsFromDisk")
            End Try
        End Sub

        ''' <summary>
        ''' 既存・撮影日・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveExistingDatePath(existingPath As String,
                                                        stage As PhotoStage,
                                                        rootKind As String,
                                                        dateKey As String,
                                                        cfg As AppConfig) As String
            If Not String.IsNullOrWhiteSpace(existingPath) Then
                Return If(Directory.Exists(existingPath), existingPath, "")
            End If
            If String.IsNullOrWhiteSpace(dateKey) OrElse cfg Is Nothing Then Return ""

            Dim baseRoot As String = ""
            Select Case stage
                Case PhotoStage.Working
                    If rootKind = "Import" Then baseRoot = cfg.ImportRoot2
                    If rootKind = "Raw" Then baseRoot = cfg.RawSaveRoot2
                    If rootKind = "Dev" Then baseRoot = cfg.DevelopedRoot
                Case PhotoStage.Completed
                    If rootKind = "Import" Then baseRoot = cfg.ImportRoot1
                    If rootKind = "Raw" Then baseRoot = cfg.RawSaveRoot
                    If rootKind = "Dev" Then baseRoot = cfg.DevelopedRoot
                Case PhotoStage.Archive
                    If rootKind = "Import" Then baseRoot = cfg.ImportArchiveRoot
                    If rootKind = "Raw" Then baseRoot = cfg.RawArchiveRoot
                    If rootKind = "Dev" Then baseRoot = cfg.DevelopedArchiveRoot
            End Select

            If String.IsNullOrWhiteSpace(baseRoot) OrElse Not Directory.Exists(baseRoot) Then Return ""

            If stage = PhotoStage.Archive Then
                Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(dateKey)
                If dt.HasValue Then
                    Dim periodSub As String = ConfigService.GetArchiveSubPathForDate(dt.Value, cfg)
                    Dim periodCand As String = Path.Combine(baseRoot, periodSub, dateKey)
                    If Directory.Exists(periodCand) Then Return periodCand
                End If
            End If

            Dim directCand As String = Path.Combine(baseRoot, dateKey)
            If Directory.Exists(directCand) Then Return directCand
            Return ""
        End Function

    End Class

End Namespace
