Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoExifRepository.vb
'   photo_exif_records テーブルへのバッチ登録・増分スキャン・絞り込み検索・項目別ランキング＆分布集計・2軸クロス集計・UTF-8 BOM CSV 出力を提供するリポジトリサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 撮影メタデータ（photo_exif_records）の SQLite 永続化・一括スキャン・集計分析・CSV出力を担うリポジトリ。
    ''' </summary>
    Public NotInheritable Class PhotoExifRepository
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 集計項目の定義（キー・表示名）。
        ''' </summary>
        Public Class ExifDimensionDef
            Public Property Key As String = ""
            Public Property Label As String = ""
            Public Overrides Function ToString() As String
                Return Label
            End Function
        End Class

        ''' <summary>
        ''' 利用可能な集計軸の一覧を返す。
        ''' </summary>
        Public Shared Function GetAvailableDimensions() As List(Of ExifDimensionDef)
            Return New List(Of ExifDimensionDef) From {
                New ExifDimensionDef() With {.Key = "shooting_mode", .Label = "撮影モード (M / Av / Tv / P / Fv 等)"},
                New ExifDimensionDef() With {.Key = "f_number", .Label = "絞り数値 (F値)"},
                New ExifDimensionDef() With {.Key = "shutter_speed", .Label = "シャッタースピード"},
                New ExifDimensionDef() With {.Key = "iso_band", .Label = "ISO感度帯"},
                New ExifDimensionDef() With {.Key = "iso_exact", .Label = "ISO感度 (厳密値)"},
                New ExifDimensionDef() With {.Key = "exposure_comp", .Label = "露出補正量"},
                New ExifDimensionDef() With {.Key = "metering_mode", .Label = "測光モード"},
                New ExifDimensionDef() With {.Key = "drive_mode", .Label = "ドライブモード"},
                New ExifDimensionDef() With {.Key = "white_balance", .Label = "ホワイトバランス"},
                New ExifDimensionDef() With {.Key = "wb_shift", .Label = "WB補正値 (AB / GM)"},
                New ExifDimensionDef() With {.Key = "picture_style", .Label = "ピクチャースタイル"},
                New ExifDimensionDef() With {.Key = "flash_fired", .Label = "ストロボ発光有無"},
                New ExifDimensionDef() With {.Key = "flash_mode", .Label = "ストロボ発光モード詳細"},
                New ExifDimensionDef() With {.Key = "flash_exposure_comp", .Label = "ストロボ調光補正"},
                New ExifDimensionDef() With {.Key = "camera_model", .Label = "カメラ機種"},
                New ExifDimensionDef() With {.Key = "lens_model", .Label = "レンズ"},
                New ExifDimensionDef() With {.Key = "focal_length", .Label = "焦点距離帯"},
                New ExifDimensionDef() With {.Key = "month", .Label = "撮影月別 (YYYY-MM)"},
                New ExifDimensionDef() With {.Key = "shoot_date", .Label = "撮影日別 (YYYY-MM-DD)"},
                New ExifDimensionDef() With {.Key = "file_name_date", .Label = "ファイル名日付別"},
                New ExifDimensionDef() With {.Key = "category", .Label = "撮影区分"},
                New ExifDimensionDef() With {.Key = "event_name", .Label = "イベント名"}
            }
        End Function

        ''' <summary>
        ''' 現在の AppConfig から標準的な一括スキャン対象ルート一覧を構築する。
        ''' </summary>
        Public Shared Function BuildDefaultScanTargets(cfg As AppConfig, Optional includeArchive As Boolean = False) As List(Of ExifScanTargetDir)
            Dim list As New List(Of ExifScanTargetDir)()
            If cfg Is Nothing Then Return list
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim addTarget As Action(Of String, String, String) =
                Sub(dirPath As String, srcKind As String, label As String)
                    Dim norm As String = ConfigService.NormalizeDirPath(dirPath)
                    If String.IsNullOrWhiteSpace(norm) OrElse Not Directory.Exists(norm) Then Return
                    If seen.Add(norm) Then
                        list.Add(New ExifScanTargetDir() With {.DirectoryPath = norm, .SourceKind = srcKind, .Label = label})
                    End If
                End Sub

            If cfg.EnableDevelopWorkflow Then
                addTarget(cfg.DevelopedRoot, "Dev", "現像後ルート")
            End If
            addTarget(cfg.ImportRoot1, "Import", If(cfg.IsDistributionMode, "管理中(取込)ルート", "作業完了後(取込)ルート"))
            If cfg.IsWorkingStageEnabled Then
                addTarget(cfg.ImportRoot2, "Import", "作業用(取込)ルート")
            End If
            If cfg.EnableRawWorkflow Then
                addTarget(cfg.RawSaveRoot, "Raw", "RAWルート")
                If cfg.IsWorkingStageEnabled Then
                    addTarget(cfg.RawSaveRoot2, "Raw", "作業用RAWルート")
                End If
            End If

            If includeArchive AndAlso cfg.EnableArchiveWorkflow Then
                If cfg.EnableDevelopWorkflow Then addTarget(cfg.DevelopedArchiveRoot, "Dev", "アーカイブ(現像後)")
                addTarget(cfg.ImportArchiveRoot, "Import", "アーカイブ(取込)")
                If cfg.EnableRawWorkflow Then addTarget(cfg.RawArchiveRoot, "Raw", "アーカイブ(RAW)")
            End If

            Return list
        End Function

        ''' <summary>
        ''' 指定ファイルの所属ルートから SourceKind（Dev / Import / Raw）を推定する。
        ''' </summary>
        Public Shared Function InferSourceKind(filePath As String, cfg As AppConfig) As String
            If String.IsNullOrWhiteSpace(filePath) Then Return "Import"
            Dim ext As String = Path.GetExtension(filePath)
            If cfg IsNot Nothing AndAlso cfg.IsRawExtension(ext) Then Return "Raw"
            If cfg IsNot Nothing Then
                Dim normFile As String = ConfigService.NormalizeDirPath(filePath)
                If MatchesRoot(normFile, cfg.DevelopedRoot) OrElse MatchesRoot(normFile, cfg.DevelopedArchiveRoot) Then Return "Dev"
                If MatchesRoot(normFile, cfg.RawSaveRoot) OrElse MatchesRoot(normFile, cfg.RawSaveRoot2) OrElse MatchesRoot(normFile, cfg.RawArchiveRoot) Then Return "Raw"
                If MatchesRoot(normFile, cfg.ImportRoot1) OrElse MatchesRoot(normFile, cfg.ImportRoot2) OrElse MatchesRoot(normFile, cfg.ImportArchiveRoot) Then Return "Import"
            End If
            Return "Import"
        End Function

        Private Shared Function MatchesRoot(fullPath As String, rootPath As String) As Boolean
            Dim r As String = ConfigService.NormalizeDirPath(rootPath)
            If String.IsNullOrWhiteSpace(r) Then Return False
            If String.Equals(fullPath, r, StringComparison.OrdinalIgnoreCase) Then Return True
            Return fullPath.StartsWith(r.TrimEnd("\"c) & "\", StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' 増分スキャン用に既登録ファイルの (FileSize, FileMtimeUtc) マップをロードする。
        ''' </summary>
        Public Shared Function LoadExistingFileStamps(cfg As AppConfig) As Dictionary(Of String, Tuple(Of Long, String))
            Dim map As New Dictionary(Of String, Tuple(Of Long, String))(StringComparer.OrdinalIgnoreCase)
            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT file_path, file_size, file_mtime_utc FROM photo_exif_records;"
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                Dim fp As String = SqliteDbService.ReadStr(r, 0)
                                If Not String.IsNullOrWhiteSpace(fp) Then
                                    map(fp) = Tuple.Create(SqliteDbService.ReadLong(r, 1), SqliteDbService.ReadStr(r, 2))
                                End If
                            End While
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifRepository", ex, "LoadExistingFileStamps")
            End Try
            Return map
        End Function

        ''' <summary>
        ''' 複数レコードを単一トランザクションで SQLite photo_exif_records へ Upsert 保存する。
        ''' </summary>
        Public Shared Function UpsertRecords(cfg As AppConfig, records As IList(Of PhotoExifRecord)) As Integer
            If records Is Nothing OrElse records.Count = 0 Then Return 0
            Dim saved As Integer = 0
            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                ' folders テーブルのパス → id マップを構築して紐付けを高速化
                Dim folderIdMap As Dictionary(Of String, Long) = BuildFolderPathIdMap(conn)

                Using tx As SqliteTransaction = conn.BeginTransaction()
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.Transaction = tx
                        cmd.CommandText =
                            "INSERT INTO photo_exif_records (" &
                            "  file_path, folder_path, folder_id, source_kind, file_name, file_stem, file_ext, file_size, file_mtime_utc," &
                            "  file_name_date, shoot_date, taken_at," &
                            "  camera_make, camera_model, lens_model, focal_length_mm, focal_length_35mm," &
                            "  f_number, f_number_text, shutter_speed_sec, shutter_speed_text, iso, exposure_comp," &
                            "  metering_mode, shooting_mode, drive_mode, white_balance, wb_color_temp, wb_shift_ab, wb_shift_gm, wb_shift_text," &
                            "  picture_style, flash_fired, flash_mode, flash_exposure_comp, raw_tags_json, scanned_at" &
                            ") VALUES (" &
                            "  $file_path, $folder_path, $folder_id, $source_kind, $file_name, $file_stem, $file_ext, $file_size, $file_mtime_utc," &
                            "  $file_name_date, $shoot_date, $taken_at," &
                            "  $camera_make, $camera_model, $lens_model, $focal_length_mm, $focal_length_35mm," &
                            "  $f_number, $f_number_text, $shutter_speed_sec, $shutter_speed_text, $iso, $exposure_comp," &
                            "  $metering_mode, $shooting_mode, $drive_mode, $white_balance, $wb_color_temp, $wb_shift_ab, $wb_shift_gm, $wb_shift_text," &
                            "  $picture_style, $flash_fired, $flash_mode, $flash_exposure_comp, $raw_tags_json, $scanned_at" &
                            ") ON CONFLICT(file_path) DO UPDATE SET " &
                            "  folder_path = excluded.folder_path," &
                            "  folder_id = COALESCE(excluded.folder_id, photo_exif_records.folder_id)," &
                            "  source_kind = excluded.source_kind," &
                            "  file_name = excluded.file_name," &
                            "  file_stem = excluded.file_stem," &
                            "  file_ext = excluded.file_ext," &
                            "  file_size = excluded.file_size," &
                            "  file_mtime_utc = excluded.file_mtime_utc," &
                            "  file_name_date = excluded.file_name_date," &
                            "  shoot_date = excluded.shoot_date," &
                            "  taken_at = excluded.taken_at," &
                            "  camera_make = excluded.camera_make," &
                            "  camera_model = excluded.camera_model," &
                            "  lens_model = excluded.lens_model," &
                            "  focal_length_mm = excluded.focal_length_mm," &
                            "  focal_length_35mm = excluded.focal_length_35mm," &
                            "  f_number = excluded.f_number," &
                            "  f_number_text = excluded.f_number_text," &
                            "  shutter_speed_sec = excluded.shutter_speed_sec," &
                            "  shutter_speed_text = excluded.shutter_speed_text," &
                            "  iso = excluded.iso," &
                            "  exposure_comp = excluded.exposure_comp," &
                            "  metering_mode = excluded.metering_mode," &
                            "  shooting_mode = excluded.shooting_mode," &
                            "  drive_mode = excluded.drive_mode," &
                            "  white_balance = excluded.white_balance," &
                            "  wb_color_temp = excluded.wb_color_temp," &
                            "  wb_shift_ab = excluded.wb_shift_ab," &
                            "  wb_shift_gm = excluded.wb_shift_gm," &
                            "  wb_shift_text = excluded.wb_shift_text," &
                            "  picture_style = excluded.picture_style," &
                            "  flash_fired = excluded.flash_fired," &
                            "  flash_mode = excluded.flash_mode," &
                            "  flash_exposure_comp = excluded.flash_exposure_comp," &
                            "  raw_tags_json = excluded.raw_tags_json," &
                            "  scanned_at = excluded.scanned_at;"

                        For Each rec In records
                            If rec Is Nothing OrElse String.IsNullOrWhiteSpace(rec.FilePath) Then Continue For
                            Dim fid As Long? = rec.FolderId
                            If Not fid.HasValue AndAlso Not String.IsNullOrWhiteSpace(rec.FolderPath) Then
                                Dim resolvedId As Long
                                If folderIdMap.TryGetValue(rec.FolderPath, resolvedId) Then
                                    fid = resolvedId
                                End If
                            End If

                            cmd.Parameters.Clear()
                            cmd.Parameters.AddWithValue("$file_path", rec.FilePath)
                            cmd.Parameters.AddWithValue("$folder_path", If(rec.FolderPath, ""))
                            cmd.Parameters.AddWithValue("$folder_id", If(fid.HasValue, DirectCast(fid.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$source_kind", If(rec.SourceKind, ""))
                            cmd.Parameters.AddWithValue("$file_name", If(rec.FileName, ""))
                            cmd.Parameters.AddWithValue("$file_stem", If(rec.FileStem, ""))
                            cmd.Parameters.AddWithValue("$file_ext", If(rec.FileExt, ""))
                            cmd.Parameters.AddWithValue("$file_size", rec.FileSize)
                            cmd.Parameters.AddWithValue("$file_mtime_utc", If(rec.FileMtimeUtc, ""))
                            cmd.Parameters.AddWithValue("$file_name_date", If(rec.FileNameDate, ""))
                            cmd.Parameters.AddWithValue("$shoot_date", If(rec.ShootDate, ""))
                            cmd.Parameters.AddWithValue("$taken_at", If(rec.TakenAt, ""))
                            cmd.Parameters.AddWithValue("$camera_make", If(rec.CameraMake, ""))
                            cmd.Parameters.AddWithValue("$camera_model", If(rec.CameraModel, ""))
                            cmd.Parameters.AddWithValue("$lens_model", If(rec.LensModel, ""))
                            cmd.Parameters.AddWithValue("$focal_length_mm", If(rec.FocalLengthMm.HasValue, DirectCast(rec.FocalLengthMm.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$focal_length_35mm", If(rec.FocalLength35mm.HasValue, DirectCast(rec.FocalLength35mm.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$f_number", If(rec.FNumber.HasValue, DirectCast(rec.FNumber.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$f_number_text", If(rec.FNumberText, ""))
                            cmd.Parameters.AddWithValue("$shutter_speed_sec", If(rec.ShutterSpeedSec.HasValue, DirectCast(rec.ShutterSpeedSec.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$shutter_speed_text", If(rec.ShutterSpeedText, ""))
                            cmd.Parameters.AddWithValue("$iso", If(rec.Iso.HasValue, DirectCast(rec.Iso.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$exposure_comp", If(rec.ExposureComp, ""))
                            cmd.Parameters.AddWithValue("$metering_mode", If(rec.MeteringMode, ""))
                            cmd.Parameters.AddWithValue("$shooting_mode", If(rec.ShootingMode, ""))
                            cmd.Parameters.AddWithValue("$drive_mode", If(rec.DriveMode, ""))
                            cmd.Parameters.AddWithValue("$white_balance", If(rec.WhiteBalance, ""))
                            cmd.Parameters.AddWithValue("$wb_color_temp", If(rec.WbColorTemp.HasValue, DirectCast(rec.WbColorTemp.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$wb_shift_ab", If(rec.WbShiftAb.HasValue, DirectCast(rec.WbShiftAb.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$wb_shift_gm", If(rec.WbShiftGm.HasValue, DirectCast(rec.WbShiftGm.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$wb_shift_text", If(rec.WbShiftText, ""))
                            cmd.Parameters.AddWithValue("$picture_style", If(rec.PictureStyle, ""))
                            cmd.Parameters.AddWithValue("$flash_fired", If(rec.FlashFired.HasValue, DirectCast(rec.FlashFired.Value, Object), DBNull.Value))
                            cmd.Parameters.AddWithValue("$flash_mode", If(rec.FlashMode, ""))
                            cmd.Parameters.AddWithValue("$flash_exposure_comp", If(rec.FlashExposureComp, ""))
                            cmd.Parameters.AddWithValue("$raw_tags_json", If(String.IsNullOrWhiteSpace(rec.RawTagsJson), "{}", rec.RawTagsJson))
                            cmd.Parameters.AddWithValue("$scanned_at", If(String.IsNullOrWhiteSpace(rec.ScannedAt), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), rec.ScannedAt))
                            cmd.ExecuteNonQuery()
                            saved += 1
                        Next
                    End Using
                    tx.Commit()
                End Using
            End Using
            Return saved
        End Function

        Private Shared Function BuildFolderPathIdMap(conn As SqliteConnection) As Dictionary(Of String, Long)
            Dim map As New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
            Try
                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText = "SELECT id, dev_path, import_path, raw_path, archive_path FROM folders;"
                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            Dim id As Long = SqliteDbService.ReadLong(r, 0)
                            For colIdx As Integer = 1 To 4
                                Dim p As String = ConfigService.NormalizeDirPath(SqliteDbService.ReadStr(r, colIdx))
                                If Not String.IsNullOrWhiteSpace(p) AndAlso Not map.ContainsKey(p) Then
                                    map(p) = id
                                End If
                            Next
                        End While
                    End Using
                End Using
            Catch
            End Try
            Return map
        End Function

        ''' <summary>
        ''' 指定ターゲット群の写真ファイルを再帰列挙し、ExifTool でバッチ読み取り＆SQLite 登録する。
        ''' </summary>
        Public Shared Async Function ScanTargetsAsync(
            cfg As AppConfig,
            options As ExifScanOptions,
            Optional progressCallback As Action(Of ExifScanProgress) = Nothing,
            Optional logCallback As Action(Of String) = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of ExifScanResult)

            Dim result As New ExifScanResult()
            If options Is Nothing OrElse options.Targets Is Nothing OrElse options.Targets.Count = 0 Then
                result.Message = "スキャン対象フォルダが指定されていません。"
                Return result
            End If

            Dim exe As String = PhotoExifToolService.ResolveExifToolExePath(If(cfg IsNot Nothing, cfg.ExifToolExePath, ""))
            If String.IsNullOrWhiteSpace(exe) Then
                result.Message = "exiftool.exe が見つかりません。設定画面「撮影データ分析」タブで ExifTool パスを設定してください。"
                Return result
            End If

            Dim progress As New ExifScanProgress()
            Dim report As Action(Of String) =
                Sub(msg As String)
                    progress.CurrentMessage = msg
                    If progressCallback IsNot Nothing Then progressCallback(progress)
                End Sub

            Try
                report("スキャン対象の写真ファイルを列挙しています...")
                Dim targetFileList As New List(Of Tuple(Of String, String))()
                Dim seenFiles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                For Each t In options.Targets
                    If ct.IsCancellationRequested Then Exit For
                    If t Is Nothing OrElse String.IsNullOrWhiteSpace(t.DirectoryPath) OrElse Not Directory.Exists(t.DirectoryPath) Then Continue For
                    If logCallback IsNot Nothing Then logCallback("[INFO] 探索中: " & t.DirectoryPath)
                    EnumeratePhotoFilesSafe(t.DirectoryPath, t.SourceKind, cfg, options.IncludeImages, options.IncludeRaw, seenFiles, targetFileList, ct)
                Next

                If ct.IsCancellationRequested Then
                    result.Cancelled = True
                    result.Message = "スキャンを中断しました。"
                    Return result
                End If

                progress.TotalFiles = targetFileList.Count
                result.TotalFiles = targetFileList.Count
                If targetFileList.Count = 0 Then
                    result.Success = True
                    result.Message = "対象フォルダ内に読み取り対象の写真ファイルが見つかりませんでした。"
                    report(result.Message)
                    Return result
                End If

                Dim existingStamps As Dictionary(Of String, Tuple(Of Long, String)) = If(options.ForceRescan, New Dictionary(Of String, Tuple(Of Long, String))(StringComparer.OrdinalIgnoreCase), LoadExistingFileStamps(cfg))
                Dim toScan As New List(Of Tuple(Of String, String))()

                For Each item In targetFileList
                    If ct.IsCancellationRequested Then Exit For
                    Dim fp As String = item.Item1
                    If Not options.ForceRescan AndAlso existingStamps.Count > 0 Then
                        Dim stamp As Tuple(Of Long, String) = Nothing
                        If existingStamps.TryGetValue(fp, stamp) Then
                            Try
                                Dim fi As New FileInfo(fp)
                                Dim mtime As String = fi.LastWriteTimeUtc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)
                                If fi.Length = stamp.Item1 AndAlso String.Equals(mtime, stamp.Item2, StringComparison.Ordinal) Then
                                    progress.SkippedUnchanged += 1
                                    progress.ProcessedFiles += 1
                                    Continue For
                                End If
                            Catch
                            End Try
                        End If
                    End If
                    toScan.Add(item)
                Next

                If logCallback IsNot Nothing Then
                    logCallback(String.Format("[INFO] 検出 {0:N0} 件 / 変更なしスキップ {1:N0} 件 / 読取対象 {2:N0} 件",
                                              targetFileList.Count, progress.SkippedUnchanged, toScan.Count))
                End If
                report(String.Format("読取開始: {0:N0} 件（スキップ {1:N0} 件）", toScan.Count, progress.SkippedUnchanged))

                Dim batchSize As Integer = Math.Max(20, Math.Min(300, options.BatchSize))
                Dim sourceKindMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                For Each item In toScan
                    sourceKindMap(item.Item1) = item.Item2
                Next

                Dim idx As Integer = 0
                While idx < toScan.Count
                    If ct.IsCancellationRequested Then Exit While
                    Dim chunkCount As Integer = Math.Min(batchSize, toScan.Count - idx)
                    Dim chunkPaths As New List(Of String)(chunkCount)
                    For k As Integer = 0 To chunkCount - 1
                        chunkPaths.Add(toScan(idx + k).Item1)
                    Next

                    report(String.Format("ExifTool 読取中... ({0:N0} / {1:N0})", progress.ProcessedFiles + chunkCount, progress.TotalFiles))
                    Dim parsed As List(Of PhotoExifRecord) = Await PhotoExifToolService.ReadBatchAsync(
                        chunkPaths,
                        cfg,
                        Function(fp As String) As String
                            Dim sk As String = Nothing
                            If sourceKindMap.TryGetValue(fp, sk) AndAlso Not String.IsNullOrWhiteSpace(sk) Then Return sk
                            Return InferSourceKind(fp, cfg)
                        End Function,
                        logCallback,
                        ct)

                    If parsed.Count > 0 Then
                        Dim savedChunk As Integer = UpsertRecords(cfg, parsed)
                        progress.SavedCount += savedChunk
                    End If
                    Dim failedInChunk As Integer = Math.Max(0, chunkPaths.Count - parsed.Count)
                    progress.FailedCount += failedInChunk
                    progress.ProcessedFiles += chunkPaths.Count
                    idx += chunkCount
                    report(String.Format("DB保存完了: {0:N0} 件（処理済 {1:N0} / {2:N0}）", progress.SavedCount, progress.ProcessedFiles, progress.TotalFiles))
                End While

                result.SkippedUnchanged = progress.SkippedUnchanged
                result.SavedCount = progress.SavedCount
                result.FailedCount = progress.FailedCount

                If ct.IsCancellationRequested Then
                    result.Cancelled = True
                    result.Message = String.Format("スキャンを中断しました（登録・更新 {0:N0} 件 / スキップ {1:N0} 件）。", result.SavedCount, result.SkippedUnchanged)
                Else
                    result.Success = True
                    result.Message = String.Format("スキャン完了：登録・更新 {0:N0} 件 / 変更なしスキップ {1:N0} 件 / 読取失敗 {2:N0} 件",
                                                   result.SavedCount, result.SkippedUnchanged, result.FailedCount)
                End If
                If logCallback IsNot Nothing Then logCallback("[INFO] " & result.Message)
            Catch ex As OperationCanceledException
                result.Cancelled = True
                result.SkippedUnchanged = progress.SkippedUnchanged
                result.SavedCount = progress.SavedCount
                result.FailedCount = progress.FailedCount
                result.Message = String.Format("スキャンを中断しました（登録・更新 {0:N0} 件）。", result.SavedCount)
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifRepository", ex, "ScanTargetsAsync")
                result.Success = False
                result.Message = "スキャン中にエラーが発生しました: " & ex.Message
                If logCallback IsNot Nothing Then logCallback("[ERROR] " & ex.Message)
            End Try

            Return result
        End Function

        Private Shared Sub EnumeratePhotoFilesSafe(
            dirPath As String,
            sourceKindHint As String,
            cfg As AppConfig,
            includeImages As Boolean,
            includeRaw As Boolean,
            seenFiles As HashSet(Of String),
            outputList As List(Of Tuple(Of String, String)),
            ct As CancellationToken)

            If ct.IsCancellationRequested Then Return
            Try
                For Each f In Directory.EnumerateFiles(dirPath)
                    If ct.IsCancellationRequested Then Return
                    Dim ext As String = Path.GetExtension(f)
                    Dim isImg As Boolean = If(cfg IsNot Nothing, cfg.IsImageExtension(ext), (ext.Equals(".JPG", StringComparison.OrdinalIgnoreCase) OrElse ext.Equals(".JPEG", StringComparison.OrdinalIgnoreCase)))
                    Dim isRaw As Boolean = If(cfg IsNot Nothing, cfg.IsRawExtension(ext), False)
                    If (includeImages AndAlso isImg) OrElse (includeRaw AndAlso isRaw) Then
                        Dim full As String = Path.GetFullPath(f)
                        If seenFiles.Add(full) Then
                            Dim sk As String = If(isRaw, "Raw", If(Not String.IsNullOrWhiteSpace(sourceKindHint), sourceKindHint, InferSourceKind(full, cfg)))
                            outputList.Add(Tuple.Create(full, sk))
                        End If
                    End If
                Next
            Catch
            End Try

            Try
                For Each subDir In Directory.EnumerateDirectories(dirPath)
                    If ct.IsCancellationRequested Then Return
                    Dim name As String = Path.GetFileName(subDir)
                    If String.IsNullOrWhiteSpace(name) OrElse name.StartsWith(".") OrElse name.StartsWith("$") Then Continue For
                    EnumeratePhotoFilesSafe(subDir, sourceKindHint, cfg, includeImages, includeRaw, seenFiles, outputList, ct)
                Next
            Catch
            End Try
        End Sub

        Private Shared ReadOnly _leadingDatePrefixRegex As New Regex(
            "^(?:19|20)\d{2}[_\-]?(?:0[1-9]|1[0-2])[_\-]?(?:0[1-9]|[12]\d|3[01])[_\-\s]+(.+)$",
            RegexOptions.Compiled)

        ''' <summary>
        ''' 同一カット判定用の正規化キー（撮影日＋Canon コア名）を生成する。
        ''' JPG / RAW / 現像後リネーム（IMG_2650.CR3 / IMG_2650.JPG / IMG_2650_1.jpg / 20261220_IMG_2650.jpg 等）を1カットへ集約する。
        ''' </summary>
        Public Shared Function BuildCutDedupKey(shootDate As String, fileName As String, fileStem As String) As String
            Dim rawName As String = If(Not String.IsNullOrWhiteSpace(fileName), fileName, If(fileStem, "")).Trim()
            Dim stem As String = Path.GetFileNameWithoutExtension(rawName).Trim()
            If String.IsNullOrWhiteSpace(stem) Then stem = If(fileStem, "").Trim()
            Dim mDate As Match = _leadingDatePrefixRegex.Match(stem)
            If mDate.Success AndAlso Not String.IsNullOrWhiteSpace(mDate.Groups(1).Value) Then
                stem = mDate.Groups(1).Value.Trim()
            End If
            Dim core As String = CanonNameNormalizer.GetCoreImageName(stem)
            If String.IsNullOrWhiteSpace(core) Then
                core = stem.ToUpperInvariant()
            End If
            Return String.Format("{0}|{1}", If(shootDate, "").Trim(), core)
        End Function

        ''' <summary>
        ''' DB 内の総登録ファイル数と最終スキャン日時を取得する。
        ''' </summary>
        Public Shared Function GetDatabaseRecordStats(cfg As AppConfig) As Tuple(Of Integer, String)
            Dim summary As Tuple(Of Integer, Integer, String) = GetDatabaseRecordSummary(cfg)
            Return Tuple.Create(summary.Item2, summary.Item3)
        End Function

        ''' <summary>
        ''' DB 内の重複除外後カット数・登録ファイル総数・最終スキャン日時を取得する。
        ''' </summary>
        Public Shared Function GetDatabaseRecordSummary(cfg As AppConfig) As Tuple(Of Integer, Integer, String)
            Try
                Dim cutKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Dim totalFiles As Integer = 0
                Dim maxScannedAt As String = ""
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT shoot_date, file_name, file_stem, scanned_at FROM photo_exif_records;"
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                totalFiles += 1
                                Dim sd As String = SqliteDbService.ReadStr(r, 0)
                                Dim fn As String = SqliteDbService.ReadStr(r, 1)
                                Dim fs As String = SqliteDbService.ReadStr(r, 2)
                                Dim sc As String = SqliteDbService.ReadStr(r, 3)
                                cutKeys.Add(BuildCutDedupKey(sd, fn, fs))
                                If Not String.IsNullOrWhiteSpace(sc) AndAlso String.Compare(sc, maxScannedAt, StringComparison.Ordinal) > 0 Then
                                    maxScannedAt = sc
                                End If
                            End While
                        End Using
                    End Using
                End Using
                Return Tuple.Create(cutKeys.Count, totalFiles, maxScannedAt)
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifRepository", ex, "GetDatabaseRecordSummary")
            End Try
            Return Tuple.Create(0, 0, "")
        End Function

        ''' <summary>
        ''' 絞り込み用コンボボックスの選択肢一覧を DB から収集する。
        ''' </summary>
        Public Shared Function GetFilterChoices(cfg As AppConfig) As ExifFilterChoices
            Dim choices As New ExifFilterChoices()
            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                    choices.Years = ReadDistinctStrings(conn, "SELECT DISTINCT substr(shoot_date, 1, 4) FROM photo_exif_records WHERE length(shoot_date) >= 4 ORDER BY 1 DESC;")
                    choices.Categories = ReadDistinctStrings(conn, "SELECT DISTINCT f.scene_category FROM photo_exif_records p INNER JOIN folders f ON f.id = p.folder_id WHERE f.scene_category <> '' ORDER BY 1;")
                    choices.Events = ReadDistinctStrings(conn, "SELECT DISTINCT f.scene_event_name FROM photo_exif_records p INNER JOIN folders f ON f.id = p.folder_id WHERE f.scene_event_name <> '' ORDER BY 1;")
                    choices.Cameras = ReadDistinctStrings(conn, "SELECT DISTINCT camera_model FROM photo_exif_records WHERE camera_model <> '' ORDER BY 1;")
                    choices.Lenses = ReadDistinctStrings(conn, "SELECT DISTINCT lens_model FROM photo_exif_records WHERE lens_model <> '' ORDER BY 1;")
                    choices.ShootingModes = ReadDistinctStrings(conn, "SELECT DISTINCT shooting_mode FROM photo_exif_records WHERE shooting_mode <> '' ORDER BY 1;")
                End Using
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifRepository", ex, "GetFilterChoices")
            End Try
            Return choices
        End Function

        Private Shared Function ReadDistinctStrings(conn As SqliteConnection, sql As String) As List(Of String)
            Dim list As New List(Of String)()
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.CommandText = sql
                Using r As SqliteDataReader = cmd.ExecuteReader()
                    While r.Read()
                        Dim v As String = SqliteDbService.ReadStr(r, 0).Trim()
                        If Not String.IsNullOrWhiteSpace(v) Then list.Add(v)
                    End While
                End Using
            End Using
            Return list
        End Function

        Private Class QueryRowBundle
            Public Property Record As PhotoExifRecord
            Public Property XHandles As String = ""
        End Class

        ''' <summary>
        ''' 絞り込み条件・重複整理モードに従って photo_exif_records を取得する（台帳の区分・イベント・モデル名も JOIN）。
        ''' 同一カット（JPG / RAW / 現像後リネーム）の重複を除外しつつ、現像後 JPEG で欠落した Canon 固有タグを RAW/取込元から自動補完する。
        ''' </summary>
        Public Shared Function QueryRecords(cfg As AppConfig, filter As ExifFilterCriteria, Optional includeRawJson As Boolean = False) As List(Of PhotoExifRecord)
            Dim bundles As New List(Of QueryRowBundle)()
            Dim f As ExifFilterCriteria = If(filter, New ExifFilterCriteria())
            Dim dedupMode As String = If(String.IsNullOrWhiteSpace(f.DedupMode), "DedupDevFirst", f.DedupMode.Trim())

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                Dim whereParts As New List(Of String)()
                Using cmd As SqliteCommand = conn.CreateCommand()
                    ' 日付・年および単一種別フィルタのみ SQL 側で先行適用し、同一カット間のタグ補完を壊さないようにする
                    If Not String.IsNullOrWhiteSpace(f.DateFrom) Then
                        whereParts.Add("p.shoot_date >= $date_from")
                        cmd.Parameters.AddWithValue("$date_from", f.DateFrom.Trim())
                    End If
                    If Not String.IsNullOrWhiteSpace(f.DateTo) Then
                        whereParts.Add("p.shoot_date <= $date_to")
                        cmd.Parameters.AddWithValue("$date_to", f.DateTo.Trim())
                    End If
                    If Not String.IsNullOrWhiteSpace(f.YearText) Then
                        whereParts.Add("p.shoot_date LIKE $year_prefix")
                        cmd.Parameters.AddWithValue("$year_prefix", f.YearText.Trim() & "%")
                    End If
                    If String.Equals(dedupMode, "DevOnly", StringComparison.OrdinalIgnoreCase) Then
                        whereParts.Add("p.source_kind = 'Dev'")
                    ElseIf String.Equals(dedupMode, "ImportOnly", StringComparison.OrdinalIgnoreCase) Then
                        whereParts.Add("p.source_kind = 'Import'")
                    ElseIf String.Equals(dedupMode, "RawOnly", StringComparison.OrdinalIgnoreCase) Then
                        whereParts.Add("p.source_kind = 'Raw'")
                    End If

                    Dim rawJsonCol As String = If(includeRawJson, "p.raw_tags_json", "''")
                    Dim sql As String =
                        "SELECT " &
                        "  p.id, p.file_path, p.folder_path, p.folder_id, p.source_kind, p.file_name, p.file_stem, p.file_ext, p.file_size, p.file_mtime_utc," &
                        "  p.file_name_date, p.shoot_date, p.taken_at," &
                        "  p.camera_make, p.camera_model, p.lens_model, p.focal_length_mm, p.focal_length_35mm," &
                        "  p.f_number, p.f_number_text, p.shutter_speed_sec, p.shutter_speed_text, p.iso, p.exposure_comp," &
                        "  p.metering_mode, p.shooting_mode, p.drive_mode, p.white_balance, p.wb_color_temp, p.wb_shift_ab, p.wb_shift_gm, p.wb_shift_text," &
                        "  p.picture_style, p.flash_fired, p.flash_mode, p.flash_exposure_comp, " & rawJsonCol & ", p.scanned_at," &
                        "  COALESCE(f.scene_category, ''), COALESCE(f.scene_event_name, '')," &
                        "  COALESCE((SELECT GROUP_CONCAT(DISTINCT CASE WHEN fp.costume_or_char <> '' THEN fp.name_snapshot || '(' || fp.costume_or_char || ')' ELSE fp.name_snapshot END) FROM folder_persons fp WHERE fp.folder_id = p.folder_id AND (fp.name_snapshot <> '' OR fp.costume_or_char <> '')), '')," &
                        "  COALESCE((SELECT GROUP_CONCAT(DISTINCT fp.x_handle_snapshot) FROM folder_persons fp WHERE fp.folder_id = p.folder_id AND fp.x_handle_snapshot <> ''), '')" &
                        " FROM photo_exif_records p" &
                        " LEFT JOIN folders f ON f.id = p.folder_id"

                    If whereParts.Count > 0 Then
                        sql &= " WHERE " & String.Join(" AND ", whereParts)
                    End If
                    sql &= " ORDER BY p.shoot_date DESC, p.taken_at DESC, p.file_name ASC;"

                    cmd.CommandText = sql
                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            Dim rec As New PhotoExifRecord() With {
                                .Id = SqliteDbService.ReadLong(r, 0),
                                .FilePath = SqliteDbService.ReadStr(r, 1),
                                .FolderPath = SqliteDbService.ReadStr(r, 2),
                                .FolderId = SqliteDbService.ReadNullableLong(r, 3),
                                .SourceKind = SqliteDbService.ReadStr(r, 4),
                                .FileName = SqliteDbService.ReadStr(r, 5),
                                .FileStem = SqliteDbService.ReadStr(r, 6),
                                .FileExt = SqliteDbService.ReadStr(r, 7),
                                .FileSize = SqliteDbService.ReadLong(r, 8),
                                .FileMtimeUtc = SqliteDbService.ReadStr(r, 9),
                                .FileNameDate = SqliteDbService.ReadStr(r, 10),
                                .ShootDate = SqliteDbService.ReadStr(r, 11),
                                .TakenAt = SqliteDbService.ReadStr(r, 12),
                                .CameraMake = SqliteDbService.ReadStr(r, 13),
                                .CameraModel = SqliteDbService.ReadStr(r, 14),
                                .LensModel = SqliteDbService.ReadStr(r, 15),
                                .FocalLengthMm = SqliteDbService.ReadNullableDouble(r, 16),
                                .FocalLength35mm = SqliteDbService.ReadNullableDouble(r, 17),
                                .FNumber = SqliteDbService.ReadNullableDouble(r, 18),
                                .FNumberText = SqliteDbService.ReadStr(r, 19),
                                .ShutterSpeedSec = SqliteDbService.ReadNullableDouble(r, 20),
                                .ShutterSpeedText = SqliteDbService.ReadStr(r, 21),
                                .Iso = SqliteDbService.ReadNullableInt(r, 22),
                                .ExposureComp = SqliteDbService.ReadStr(r, 23),
                                .MeteringMode = SqliteDbService.ReadStr(r, 24),
                                .ShootingMode = SqliteDbService.ReadStr(r, 25),
                                .DriveMode = SqliteDbService.ReadStr(r, 26),
                                .WhiteBalance = SqliteDbService.ReadStr(r, 27),
                                .WbColorTemp = SqliteDbService.ReadNullableInt(r, 28),
                                .WbShiftAb = SqliteDbService.ReadNullableInt(r, 29),
                                .WbShiftGm = SqliteDbService.ReadNullableInt(r, 30),
                                .WbShiftText = SqliteDbService.ReadStr(r, 31),
                                .PictureStyle = SqliteDbService.ReadStr(r, 32),
                                .FlashFired = SqliteDbService.ReadNullableInt(r, 33),
                                .FlashMode = SqliteDbService.ReadStr(r, 34),
                                .FlashExposureComp = SqliteDbService.ReadStr(r, 35),
                                .RawTagsJson = SqliteDbService.ReadStr(r, 36),
                                .ScannedAt = SqliteDbService.ReadStr(r, 37),
                                .SceneCategory = SqliteDbService.ReadStr(r, 38),
                                .SceneEventName = SqliteDbService.ReadStr(r, 39),
                                .ModelNames = SqliteDbService.ReadStr(r, 40)
                            }
                            bundles.Add(New QueryRowBundle() With {
                                .Record = rec,
                                .XHandles = SqliteDbService.ReadStr(r, 41)
                            })
                        End While
                    End Using
                End Using
            End Using

            ' "All" 以外はすべて同一カット（撮影日＋Canon コア名）で1件に集約し、二重カウントを完全に防止する
            Dim working As List(Of QueryRowBundle)
            If String.Equals(dedupMode, "All", StringComparison.OrdinalIgnoreCase) Then
                working = bundles
            Else
                Dim devFirst As Boolean = Not String.Equals(dedupMode, "DedupImportFirst", StringComparison.OrdinalIgnoreCase)
                working = DeduplicateAndMergeBundles(bundles, devFirst)
            End If

            ' 集約＆タグ補完後の1カット単位で属性絞り込みを適用
            Dim filtered As New List(Of PhotoExifRecord)(working.Count)
            For Each b In working
                If MatchesAttributeFilter(b, f) Then
                    filtered.Add(b.Record)
                End If
            Next
            Return filtered
        End Function

        ''' <summary>
        ''' 指定レコード ID の raw_tags_json（取得済み全タグ JSON）のみをオンデマンド取得する。
        ''' </summary>
        Public Shared Function GetRawTagsJsonById(cfg As AppConfig, recordId As Long) As String
            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=False)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = "SELECT raw_tags_json FROM photo_exif_records WHERE id = $id LIMIT 1;"
                        cmd.Parameters.AddWithValue("$id", recordId)
                        Dim obj As Object = cmd.ExecuteScalar()
                        If obj IsNot Nothing AndAlso Not Convert.IsDBNull(obj) Then
                            Return Convert.ToString(obj)
                        End If
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("PhotoExifRepository", ex, "GetRawTagsJsonById")
            End Try
            Return "{}"
        End Function

        Private Shared Function DeduplicateAndMergeBundles(source As List(Of QueryRowBundle), devFirst As Boolean) As List(Of QueryRowBundle)
            Dim groups As New Dictionary(Of String, List(Of QueryRowBundle))(StringComparer.OrdinalIgnoreCase)
            Dim orderedKeys As New List(Of String)()

            For Each b In source
                If b Is Nothing OrElse b.Record Is Nothing Then Continue For
                Dim key As String = BuildCutDedupKey(b.Record.ShootDate, b.Record.FileName, b.Record.FileStem)
                Dim grp As List(Of QueryRowBundle) = Nothing
                If Not groups.TryGetValue(key, grp) Then
                    grp = New List(Of QueryRowBundle)()
                    groups(key) = grp
                    orderedKeys.Add(key)
                End If
                grp.Add(b)
            Next

            Dim result As New List(Of QueryRowBundle)(orderedKeys.Count)
            For Each k In orderedKeys
                Dim grp As List(Of QueryRowBundle) = groups(k)
                If grp.Count = 1 Then
                    result.Add(grp(0))
                    Continue For
                End If

                ' 代表レコードを選定（優先種別 → 新しいスキャン日時 → 大きい ID）
                Dim winner As QueryRowBundle = grp(0)
                For i As Integer = 1 To grp.Count - 1
                    Dim cand As QueryRowBundle = grp(i)
                    Dim pCand As Integer = GetSourcePriority(cand.Record.SourceKind, devFirst)
                    Dim pWin As Integer = GetSourcePriority(winner.Record.SourceKind, devFirst)
                    If pCand < pWin Then
                        winner = cand
                    ElseIf pCand = pWin Then
                        Dim cmpTime As Integer = String.Compare(If(cand.Record.ScannedAt, ""), If(winner.Record.ScannedAt, ""), StringComparison.Ordinal)
                        If cmpTime > 0 OrElse (cmpTime = 0 AndAlso cand.Record.Id > winner.Record.Id) Then
                            winner = cand
                        End If
                    End If
                Next

                ' 欠落している EXIF / Canon 固有タグ・台帳情報を同一カットの兄弟ファイル（RAW → Import → Dev 順）から補完
                Dim donors As List(Of QueryRowBundle) = grp.
                    Where(Function(x) Not Object.ReferenceEquals(x, winner)).
                    OrderBy(Function(x) GetTagRichnessPriority(x.Record.SourceKind)).
                    ToList()
                For Each d In donors
                    BackfillMissingMetadata(winner, d)
                Next
                result.Add(winner)
            Next
            Return result
        End Function

        Private Shared Sub BackfillMissingMetadata(target As QueryRowBundle, donor As QueryRowBundle)
            If target Is Nothing OrElse target.Record Is Nothing OrElse donor Is Nothing OrElse donor.Record Is Nothing Then Return
            Dim t As PhotoExifRecord = target.Record
            Dim d As PhotoExifRecord = donor.Record

            If String.IsNullOrWhiteSpace(t.FileNameDate) AndAlso Not String.IsNullOrWhiteSpace(d.FileNameDate) Then t.FileNameDate = d.FileNameDate
            If String.IsNullOrWhiteSpace(t.TakenAt) AndAlso Not String.IsNullOrWhiteSpace(d.TakenAt) Then t.TakenAt = d.TakenAt
            If String.IsNullOrWhiteSpace(t.CameraMake) AndAlso Not String.IsNullOrWhiteSpace(d.CameraMake) Then t.CameraMake = d.CameraMake
            If String.IsNullOrWhiteSpace(t.CameraModel) AndAlso Not String.IsNullOrWhiteSpace(d.CameraModel) Then t.CameraModel = d.CameraModel
            If String.IsNullOrWhiteSpace(t.LensModel) AndAlso Not String.IsNullOrWhiteSpace(d.LensModel) Then t.LensModel = d.LensModel
            If Not t.FocalLengthMm.HasValue AndAlso d.FocalLengthMm.HasValue Then t.FocalLengthMm = d.FocalLengthMm
            If Not t.FocalLength35mm.HasValue AndAlso d.FocalLength35mm.HasValue Then t.FocalLength35mm = d.FocalLength35mm
            If Not t.FNumber.HasValue AndAlso d.FNumber.HasValue Then t.FNumber = d.FNumber
            If String.IsNullOrWhiteSpace(t.FNumberText) AndAlso Not String.IsNullOrWhiteSpace(d.FNumberText) Then t.FNumberText = d.FNumberText
            If Not t.ShutterSpeedSec.HasValue AndAlso d.ShutterSpeedSec.HasValue Then t.ShutterSpeedSec = d.ShutterSpeedSec
            If String.IsNullOrWhiteSpace(t.ShutterSpeedText) AndAlso Not String.IsNullOrWhiteSpace(d.ShutterSpeedText) Then t.ShutterSpeedText = d.ShutterSpeedText
            If Not t.Iso.HasValue AndAlso d.Iso.HasValue Then t.Iso = d.Iso
            If String.IsNullOrWhiteSpace(t.ExposureComp) AndAlso Not String.IsNullOrWhiteSpace(d.ExposureComp) Then t.ExposureComp = d.ExposureComp
            If String.IsNullOrWhiteSpace(t.MeteringMode) AndAlso Not String.IsNullOrWhiteSpace(d.MeteringMode) Then t.MeteringMode = d.MeteringMode
            If String.IsNullOrWhiteSpace(t.ShootingMode) AndAlso Not String.IsNullOrWhiteSpace(d.ShootingMode) Then t.ShootingMode = d.ShootingMode
            If String.IsNullOrWhiteSpace(t.DriveMode) AndAlso Not String.IsNullOrWhiteSpace(d.DriveMode) Then t.DriveMode = d.DriveMode
            If String.IsNullOrWhiteSpace(t.WhiteBalance) AndAlso Not String.IsNullOrWhiteSpace(d.WhiteBalance) Then t.WhiteBalance = d.WhiteBalance
            If Not t.WbColorTemp.HasValue AndAlso d.WbColorTemp.HasValue Then t.WbColorTemp = d.WbColorTemp
            If Not t.WbShiftAb.HasValue AndAlso d.WbShiftAb.HasValue Then t.WbShiftAb = d.WbShiftAb
            If Not t.WbShiftGm.HasValue AndAlso d.WbShiftGm.HasValue Then t.WbShiftGm = d.WbShiftGm
            If String.IsNullOrWhiteSpace(t.WbShiftText) AndAlso Not String.IsNullOrWhiteSpace(d.WbShiftText) Then t.WbShiftText = d.WbShiftText
            If String.IsNullOrWhiteSpace(t.PictureStyle) AndAlso Not String.IsNullOrWhiteSpace(d.PictureStyle) Then t.PictureStyle = d.PictureStyle
            If Not t.FlashFired.HasValue AndAlso d.FlashFired.HasValue Then t.FlashFired = d.FlashFired
            If String.IsNullOrWhiteSpace(t.FlashMode) AndAlso Not String.IsNullOrWhiteSpace(d.FlashMode) Then t.FlashMode = d.FlashMode
            If String.IsNullOrWhiteSpace(t.FlashExposureComp) AndAlso Not String.IsNullOrWhiteSpace(d.FlashExposureComp) Then t.FlashExposureComp = d.FlashExposureComp

            ' 台帳紐付け（区分・イベント・モデル名）も欠落時は兄弟ファイルから補完
            If Not t.FolderId.HasValue AndAlso d.FolderId.HasValue Then t.FolderId = d.FolderId
            If String.IsNullOrWhiteSpace(t.SceneCategory) AndAlso Not String.IsNullOrWhiteSpace(d.SceneCategory) Then t.SceneCategory = d.SceneCategory
            If String.IsNullOrWhiteSpace(t.SceneEventName) AndAlso Not String.IsNullOrWhiteSpace(d.SceneEventName) Then t.SceneEventName = d.SceneEventName
            If String.IsNullOrWhiteSpace(t.ModelNames) AndAlso Not String.IsNullOrWhiteSpace(d.ModelNames) Then t.ModelNames = d.ModelNames
            If String.IsNullOrWhiteSpace(target.XHandles) AndAlso Not String.IsNullOrWhiteSpace(donor.XHandles) Then target.XHandles = donor.XHandles
        End Sub

        Private Shared Function MatchesAttributeFilter(bundle As QueryRowBundle, f As ExifFilterCriteria) As Boolean
            If bundle Is Nothing OrElse bundle.Record Is Nothing Then Return False
            Dim rec As PhotoExifRecord = bundle.Record

            If Not String.IsNullOrWhiteSpace(f.Category) AndAlso Not String.Equals(If(rec.SceneCategory, ""), f.Category.Trim(), StringComparison.Ordinal) Then Return False
            If Not String.IsNullOrWhiteSpace(f.EventName) AndAlso Not String.Equals(If(rec.SceneEventName, ""), f.EventName.Trim(), StringComparison.Ordinal) Then Return False
            If Not String.IsNullOrWhiteSpace(f.CameraModel) AndAlso Not String.Equals(If(rec.CameraModel, ""), f.CameraModel.Trim(), StringComparison.Ordinal) Then Return False
            If Not String.IsNullOrWhiteSpace(f.LensModel) AndAlso Not String.Equals(If(rec.LensModel, ""), f.LensModel.Trim(), StringComparison.Ordinal) Then Return False
            If Not String.IsNullOrWhiteSpace(f.ShootingMode) AndAlso Not String.Equals(If(rec.ShootingMode, ""), f.ShootingMode.Trim(), StringComparison.Ordinal) Then Return False

            If String.Equals(f.FlashFilter, "発光", StringComparison.Ordinal) Then
                If Not rec.FlashFired.HasValue OrElse rec.FlashFired.Value <> 1 Then Return False
            ElseIf String.Equals(f.FlashFilter, "非発光", StringComparison.Ordinal) Then
                If Not rec.FlashFired.HasValue OrElse rec.FlashFired.Value <> 0 Then Return False
            End If

            If Not String.IsNullOrWhiteSpace(f.ModelQuery) Then
                Dim mq As String = f.ModelQuery.Trim()
                Dim hitName As Boolean = If(rec.ModelNames, "").IndexOf(mq, StringComparison.OrdinalIgnoreCase) >= 0
                Dim hitHandle As Boolean = If(bundle.XHandles, "").IndexOf(mq, StringComparison.OrdinalIgnoreCase) >= 0
                If Not hitName AndAlso Not hitHandle Then Return False
            End If

            If Not String.IsNullOrWhiteSpace(f.Keyword) Then
                Dim kw As String = f.Keyword.Trim()
                Dim hit As Boolean =
                    If(rec.FileName, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.FolderPath, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.CameraModel, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.LensModel, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.PictureStyle, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.WhiteBalance, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                    If(rec.SceneEventName, "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                If Not hit Then Return False
            End If

            Return True
        End Function

        Private Shared Function GetTagRichnessPriority(sourceKind As String) As Integer
            If String.Equals(sourceKind, "Raw", StringComparison.OrdinalIgnoreCase) Then Return 0
            If String.Equals(sourceKind, "Import", StringComparison.OrdinalIgnoreCase) Then Return 1
            Return 2
        End Function

        Private Shared Function GetSourcePriority(sourceKind As String, devFirst As Boolean) As Integer
            If devFirst Then
                If String.Equals(sourceKind, "Dev", StringComparison.OrdinalIgnoreCase) Then Return 0
                If String.Equals(sourceKind, "Import", StringComparison.OrdinalIgnoreCase) Then Return 1
                Return 2
            Else
                If String.Equals(sourceKind, "Import", StringComparison.OrdinalIgnoreCase) Then Return 0
                If String.Equals(sourceKind, "Raw", StringComparison.OrdinalIgnoreCase) Then Return 1
                Return 2
            End If
        End Function

        ''' <summary>
        ''' 指定集計軸の値を1レコードから取り出す。
        ''' </summary>
        Public Shared Function GetDimensionValue(rec As PhotoExifRecord, dimKey As String) As String
            If rec Is Nothing Then Return "(未記録)"
            Dim val As String = ""
            Select Case If(dimKey, "").Trim().ToLowerInvariant()
                Case "shooting_mode"
                    val = rec.ShootingMode
                Case "f_number"
                    val = rec.FNumberText
                Case "shutter_speed"
                    val = rec.ShutterSpeedText
                Case "iso_band"
                    val = FormatIsoBand(rec.Iso)
                Case "iso_exact"
                    val = If(rec.Iso.HasValue, "ISO " & rec.Iso.Value.ToString(CultureInfo.InvariantCulture), "")
                Case "exposure_comp"
                    val = rec.ExposureComp
                Case "metering_mode"
                    val = rec.MeteringMode
                Case "drive_mode"
                    val = rec.DriveMode
                Case "white_balance"
                    If Not String.IsNullOrWhiteSpace(rec.WhiteBalance) Then
                        val = rec.WhiteBalance
                        If rec.WbColorTemp.HasValue AndAlso rec.WhiteBalance.IndexOf("Kelvin", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            val &= String.Format(" ({0}K)", rec.WbColorTemp.Value)
                        End If
                    End If
                Case "wb_shift"
                    val = rec.WbShiftText
                Case "picture_style"
                    val = rec.PictureStyle
                Case "flash_fired"
                    val = rec.FlashFiredLabel
                Case "flash_mode"
                    val = rec.FlashMode
                Case "flash_exposure_comp"
                    val = rec.FlashExposureComp
                Case "camera_model"
                    val = rec.CameraModel
                Case "lens_model"
                    val = rec.LensModel
                Case "focal_length"
                    val = FormatFocalBand(rec.FocalLengthMm)
                Case "month"
                    val = If(rec.ShootDate.Length >= 7, rec.ShootDate.Substring(0, 7), "")
                Case "shoot_date"
                    val = rec.ShootDate
                Case "file_name_date"
                    val = rec.FileNameDate
                Case "category"
                    val = rec.SceneCategory
                Case "event_name"
                    val = rec.SceneEventName
            End Select
            Return If(String.IsNullOrWhiteSpace(val), "(未記録)", val.Trim())
        End Function

        Private Shared Function FormatIsoBand(iso As Integer?) As String
            If Not iso.HasValue OrElse iso.Value <= 0 Then Return "(未記録)"
            Dim v As Integer = iso.Value
            If v <= 100 Then Return "ISO 100以下"
            If v <= 400 Then Return "ISO 125-400"
            If v <= 800 Then Return "ISO 500-800"
            If v <= 1600 Then Return "ISO 1000-1600"
            If v <= 3200 Then Return "ISO 2000-3200"
            If v <= 6400 Then Return "ISO 4000-6400"
            If v <= 12800 Then Return "ISO 8000-12800"
            Return "ISO 16000以上"
        End Function

        Private Shared Function FormatFocalBand(mm As Double?) As String
            If Not mm.HasValue OrElse mm.Value <= 0 Then Return "(未記録)"
            Dim v As Double = mm.Value
            If v < 24 Then Return "超広角 (~23mm)"
            If v <= 35 Then Return "広角 (24-35mm)"
            If v <= 55 Then Return "標準 (36-55mm)"
            If v <= 90 Then Return "中望遠 (56-90mm)"
            If v <= 135 Then Return "ポートレート望遠 (91-135mm)"
            If v <= 200 Then Return "望遠 (136-200mm)"
            Return "超望遠 (201mm~)"
        End Function

        ''' <summary>
        ''' 指定項目のランキング＆分布表を構築する。
        ''' </summary>
        Public Shared Function BuildDistribution(records As IList(Of PhotoExifRecord), dimKey As String) As List(Of ExifDistributionRow)
            Dim rows As New List(Of ExifDistributionRow)()
            If records Is Nothing OrElse records.Count = 0 Then Return rows

            Dim groups = records.GroupBy(Function(r) GetDimensionValue(r, dimKey), StringComparer.OrdinalIgnoreCase)
            Dim total As Integer = records.Count

            Dim sortedGroups As List(Of IGrouping(Of String, PhotoExifRecord))
            If String.Equals(dimKey, "month", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(dimKey, "shoot_date", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(dimKey, "file_name_date", StringComparison.OrdinalIgnoreCase) Then
                sortedGroups = groups.OrderByDescending(Function(g) g.Key, StringComparer.OrdinalIgnoreCase).ToList()
            Else
                sortedGroups = groups.OrderByDescending(Function(g) g.Count()).ThenBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase).ToList()
            End If

            Dim rank As Integer = 1
            For Each g In sortedGroups
                Dim cnt As Integer = g.Count()
                Dim isoVals As List(Of Integer) = g.Where(Function(x) x.Iso.HasValue AndAlso x.Iso.Value > 0).Select(Function(x) x.Iso.Value).ToList()
                Dim fVals As List(Of Double) = g.Where(Function(x) x.FNumber.HasValue AndAlso x.FNumber.Value > 0).Select(Function(x) x.FNumber.Value).ToList()

                rows.Add(New ExifDistributionRow() With {
                    .Rank = rank,
                    .Label = g.Key,
                    .Count = cnt,
                    .RatioPercent = If(total > 0, (CDbl(cnt) * 100.0) / CDbl(total), 0.0),
                    .AvgIso = If(isoVals.Count > 0, New Double?(isoVals.Average()), Nothing),
                    .AvgFNumber = If(fVals.Count > 0, New Double?(fVals.Average()), Nothing)
                })
                rank += 1
            Next
            Return rows
        End Function

        ''' <summary>
        ''' 絞り込みレコード群の主要サマリー統計を構築する。
        ''' </summary>
        Public Shared Function BuildSummaryStats(records As IList(Of PhotoExifRecord), Optional lastScannedAt As String = "") As ExifSummaryStats
            Dim st As New ExifSummaryStats() With {.LastScannedAt = If(lastScannedAt, "")}
            If records Is Nothing OrElse records.Count = 0 Then Return st

            st.TotalPhotos = records.Count
            st.DistinctDates = records.Select(Function(r) r.ShootDate).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            st.DistinctCameras = records.Select(Function(r) r.CameraModel).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            st.DistinctLenses = records.Select(Function(r) r.LensModel).Where(Function(s) Not String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count()
            st.TopShootingMode = PickTopLabel(records, "shooting_mode")
            st.TopFNumber = PickTopLabel(records, "f_number")
            st.TopShutterSpeed = PickTopLabel(records, "shutter_speed")
            st.TopIso = PickTopLabel(records, "iso_exact")
            st.TopWhiteBalance = PickTopLabel(records, "white_balance")
            st.TopPictureStyle = PickTopLabel(records, "picture_style")

            For Each r In records
                If r.FlashFired.HasValue Then
                    st.FlashKnownCount += 1
                    If r.FlashFired.Value = 1 Then st.FlashFiredCount += 1
                End If
            Next
            Return st
        End Function

        Private Shared Function PickTopLabel(records As IList(Of PhotoExifRecord), dimKey As String) As String
            Dim dist = BuildDistribution(records, dimKey).Where(Function(x) x.Label <> "(未記録)").ToList()
            If dist.Count = 0 Then Return "-"
            Return String.Format("{0} ({1:F1}%)", dist(0).Label, dist(0).RatioPercent)
        End Function

        ''' <summary>
        ''' 任意の2軸でクロス集計表を構築する（列上位 maxCols 件＋その他）。
        ''' </summary>
        Public Shared Function BuildCrossTab(records As IList(Of PhotoExifRecord), rowDimKey As String, colDimKey As String, Optional maxCols As Integer = 10) As ExifCrossTabResult
            Dim defs = GetAvailableDimensions()
            Dim rowDef = defs.FirstOrDefault(Function(d) String.Equals(d.Key, rowDimKey, StringComparison.OrdinalIgnoreCase))
            Dim colDef = defs.FirstOrDefault(Function(d) String.Equals(d.Key, colDimKey, StringComparison.OrdinalIgnoreCase))

            Dim res As New ExifCrossTabResult() With {
                .RowDimensionKey = rowDimKey,
                .ColDimensionKey = colDimKey,
                .RowDimensionLabel = If(rowDef IsNot Nothing, rowDef.Label, rowDimKey),
                .ColDimensionLabel = If(colDef IsNot Nothing, colDef.Label, colDimKey)
            }
            If records Is Nothing OrElse records.Count = 0 Then Return res

            Dim colGroups = records.GroupBy(Function(r) GetDimensionValue(r, colDimKey), StringComparer.OrdinalIgnoreCase) _
                                   .OrderByDescending(Function(g) g.Count()) _
                                   .ThenBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase) _
                                   .ToList()
            Dim hasOtherCol As Boolean = (colGroups.Count > maxCols)
            Dim topColKeys As List(Of String) = colGroups.Take(maxCols).Select(Function(g) g.Key).ToList()
            res.ColumnHeaders.AddRange(topColKeys)
            If hasOtherCol Then res.ColumnHeaders.Add("その他")

            Dim colCount As Integer = res.ColumnHeaders.Count
            For i As Integer = 0 To colCount - 1
                res.ColumnTotals.Add(0)
            Next

            Dim topColIndex As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            For i As Integer = 0 To topColKeys.Count - 1
                topColIndex(topColKeys(i)) = i
            Next

            Dim rowGroups = records.GroupBy(Function(r) GetDimensionValue(r, rowDimKey), StringComparer.OrdinalIgnoreCase) _
                                   .OrderByDescending(Function(g) g.Count()) _
                                   .ThenBy(Function(g) g.Key, StringComparer.OrdinalIgnoreCase) _
                                   .ToList()
            res.GrandTotal = records.Count

            For Each rg In rowGroups
                Dim counts As New List(Of Integer)(colCount)
                For i As Integer = 0 To colCount - 1
                    counts.Add(0)
                Next
                For Each rec In rg
                    Dim cv As String = GetDimensionValue(rec, colDimKey)
                    Dim cIdx As Integer
                    If topColIndex.TryGetValue(cv, cIdx) Then
                        counts(cIdx) += 1
                        res.ColumnTotals(cIdx) += 1
                    ElseIf hasOtherCol Then
                        counts(colCount - 1) += 1
                        res.ColumnTotals(colCount - 1) += 1
                    End If
                Next
                Dim rTotal As Integer = rg.Count()
                res.Rows.Add(New ExifCrossTabRow() With {
                    .RowLabel = rg.Key,
                    .Counts = counts,
                    .RowTotal = rTotal,
                    .RowRatioPercent = If(res.GrandTotal > 0, (CDbl(rTotal) * 100.0) / CDbl(res.GrandTotal), 0.0)
                })
            Next

            Return res
        End Function

        ''' <summary>
        ''' 項目別ランキング＆分布表を UTF-8 (BOM付) CSV として出力する。
        ''' </summary>
        Public Shared Sub ExportDistributionCsv(outputPath As String, dimLabel As String, rows As IList(Of ExifDistributionRow))
            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(",", {CsvEscape("順位"), CsvEscape(dimLabel), CsvEscape("枚数"), CsvEscape("構成比(%)"), CsvEscape("平均ISO"), CsvEscape("平均F値")}))
            If rows IsNot Nothing Then
                For Each r In rows
                    Dim isoText As String = If(r.AvgIso.HasValue, Math.Round(r.AvgIso.Value).ToString(CultureInfo.InvariantCulture), "")
                    Dim fText As String = If(r.AvgFNumber.HasValue, "F" & r.AvgFNumber.Value.ToString("0.0", CultureInfo.InvariantCulture), "")
                    sb.AppendLine(String.Join(",", {
                        r.Rank.ToString(CultureInfo.InvariantCulture),
                        CsvEscape(r.Label),
                        r.Count.ToString(CultureInfo.InvariantCulture),
                        r.RatioPercent.ToString("0.0", CultureInfo.InvariantCulture),
                        CsvEscape(isoText),
                        CsvEscape(fText)
                    }))
                Next
            End If
            EncodingHelper.WriteAllTextUtf8BomCrlf(outputPath, sb.ToString())
        End Sub

        ''' <summary>
        ''' 2軸クロス集計表を UTF-8 (BOM付) CSV として出力する。
        ''' </summary>
        Public Shared Sub ExportCrossTabCsv(outputPath As String, cross As ExifCrossTabResult)
            Dim sb As New StringBuilder()
            Dim headerCols As New List(Of String)()
            headerCols.Add(CsvEscape(cross.RowDimensionLabel & " \ " & cross.ColDimensionLabel))
            For Each ch In cross.ColumnHeaders
                headerCols.Add(CsvEscape(ch))
            Next
            headerCols.Add(CsvEscape("合計"))
            headerCols.Add(CsvEscape("構成比(%)"))
            sb.AppendLine(String.Join(",", headerCols))

            For Each row In cross.Rows
                Dim cols As New List(Of String)()
                cols.Add(CsvEscape(row.RowLabel))
                For Each cnt In row.Counts
                    cols.Add(cnt.ToString(CultureInfo.InvariantCulture))
                Next
                cols.Add(row.RowTotal.ToString(CultureInfo.InvariantCulture))
                cols.Add(row.RowRatioPercent.ToString("0.0", CultureInfo.InvariantCulture))
                sb.AppendLine(String.Join(",", cols))
            Next

            Dim footCols As New List(Of String)()
            footCols.Add(CsvEscape("合計"))
            For Each ctVal In cross.ColumnTotals
                footCols.Add(ctVal.ToString(CultureInfo.InvariantCulture))
            Next
            footCols.Add(cross.GrandTotal.ToString(CultureInfo.InvariantCulture))
            footCols.Add("100.0")
            sb.AppendLine(String.Join(",", footCols))

            EncodingHelper.WriteAllTextUtf8BomCrlf(outputPath, sb.ToString())
        End Sub

        ''' <summary>
        ''' 絞り込み済み明細レコード全項目を UTF-8 (BOM付) CSV として出力する。
        ''' </summary>
        Public Shared Sub ExportDetailRecordsCsv(outputPath As String, records As IList(Of PhotoExifRecord))
            Dim sb As New StringBuilder()
            sb.AppendLine(String.Join(",", {
                "撮影日", "ファイル名日付", "撮影日時", "区分", "イベント名", "被写体", "ソース",
                "ファイル名", "カメラ機種", "レンズ", "焦点距離(mm)", "F値", "シャッタースピード",
                "ISO感度", "露出補正", "測光モード", "撮影モード", "ドライブモード",
                "ホワイトバランス", "色温度(K)", "WB補正値", "ピクチャースタイル",
                "ストロボ発光", "ストロボ詳細", "ストロボ調光補正", "ファイルパス"
            }.Select(AddressOf CsvEscape)))

            If records IsNot Nothing Then
                For Each r In records
                    sb.AppendLine(String.Join(",", {
                        CsvEscape(r.ShootDate),
                        CsvEscape(r.FileNameDate),
                        CsvEscape(r.TakenAt),
                        CsvEscape(r.SceneCategory),
                        CsvEscape(r.SceneEventName),
                        CsvEscape(r.ModelNames),
                        CsvEscape(r.SourceKind),
                        CsvEscape(r.FileName),
                        CsvEscape(r.CameraModel),
                        CsvEscape(r.LensModel),
                        CsvEscape(If(r.FocalLengthMm.HasValue, r.FocalLengthMm.Value.ToString("0.#", CultureInfo.InvariantCulture), "")),
                        CsvEscape(r.FNumberText),
                        CsvEscape(r.ShutterSpeedText),
                        CsvEscape(If(r.Iso.HasValue, r.Iso.Value.ToString(CultureInfo.InvariantCulture), "")),
                        CsvEscape(r.ExposureComp),
                        CsvEscape(r.MeteringMode),
                        CsvEscape(r.ShootingMode),
                        CsvEscape(r.DriveMode),
                        CsvEscape(r.WhiteBalance),
                        CsvEscape(If(r.WbColorTemp.HasValue, r.WbColorTemp.Value.ToString(CultureInfo.InvariantCulture), "")),
                        CsvEscape(r.WbShiftText),
                        CsvEscape(r.PictureStyle),
                        CsvEscape(r.FlashFiredLabel),
                        CsvEscape(r.FlashMode),
                        CsvEscape(r.FlashExposureComp),
                        CsvEscape(r.FilePath)
                    }))
                Next
            End If
            EncodingHelper.WriteAllTextUtf8BomCrlf(outputPath, sb.ToString())
        End Sub

        Private Shared Function CsvEscape(raw As String) As String
            Dim s As String = If(raw, "")
            If s.Contains(",") OrElse s.Contains("""") OrElse s.Contains(ControlChars.Cr) OrElse s.Contains(ControlChars.Lf) Then
                Return """" & s.Replace("""", """""") & """"
            End If
            Return s
        End Function

    End Class

End Namespace
