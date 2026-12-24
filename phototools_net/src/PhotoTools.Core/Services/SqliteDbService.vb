Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SqliteDbService.vb
'   SQLite データベース接続管理、スキーマ初期化・マイグレーション、トランザクション・台帳検索クエリを提供する DB 基盤サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' SQLite ローカルデータベース基盤サービス（WALモード / busy_timeout=5000 / 全7テーブル＋索引管理）。
    ''' すべての SQL は厳格にパラメータ化クエリ（SqliteParameter）で実行します。
    ''' </summary>
    Public NotInheritable Class SqliteDbService
        ''' <summary>
        ''' 静的ユーティリティクラス SqliteDbService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const CurrentSchemaVersion As Integer = 5
        Private Shared ReadOnly _initLock As New Object()
        Private Shared ReadOnly _initializedPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        ''' <summary>
        ''' SQLite DB・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveDbPath(cfg As AppConfig) As String
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.DataDir) Then
                Return Path.Combine("D:\PhotoTools\data", "phototools.db")
            End If
            Return cfg.DatabasePath
        End Function

        ''' <summary>
        ''' 接続・文字列について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildConnectionString(dbPath As String, Optional readOnlyMode As Boolean = False) As String
            Dim builder As New SqliteConnectionStringBuilder() With {
                .DataSource = dbPath,
                .Mode = If(readOnlyMode, SqliteOpenMode.ReadOnly, SqliteOpenMode.ReadWriteCreate),
                .DefaultTimeout = 5,
                .Pooling = True
            }
            Return builder.ConnectionString
        End Function

        ''' <summary>
        ''' データベースファイルおよび全7テーブル＋インデックスを初期化（冪等）。
        ''' </summary>
        Public Shared Sub EnsureDatabaseReady(cfg As AppConfig)
            Dim dbPath As String = ResolveDbPath(cfg)
            EnsureDatabaseReady(dbPath)
        End Sub

        ''' <summary>
        ''' データベース・Readyについて必要に応じて生成・確保する。
        ''' </summary>
        Public Shared Sub EnsureDatabaseReady(dbPath As String)
            If String.IsNullOrWhiteSpace(dbPath) Then Return
            Dim normPath As String = Path.GetFullPath(dbPath)
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _initLock
                If _initializedPaths.Contains(normPath) AndAlso File.Exists(normPath) Then
                    Return
                End If
                Dim dir As String = Path.GetDirectoryName(normPath)
                If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                    Directory.CreateDirectory(dir)
                End If

                Using conn As SqliteConnection = OpenRawConnection(normPath, readOnlyMode:=False)
                    ApplySchemaDdl(conn)
                End Using

                _initializedPaths.Add(normPath)
            End SyncLock
        End Sub

        ''' <summary>
        ''' Invalidate・Init・キャッシュに関する処理を実行する。
        ''' </summary>
        Public Shared Sub InvalidateInitCache(Optional dbPath As String = "")
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _initLock
                If String.IsNullOrWhiteSpace(dbPath) Then
                    _initializedPaths.Clear()
                Else
                    _initializedPaths.Remove(Path.GetFullPath(dbPath))
                End If
            End SyncLock
        End Sub

        ''' <summary>
        ''' 接続について対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Public Shared Function OpenConnection(cfg As AppConfig, Optional readOnlyMode As Boolean = False) As SqliteConnection
            Dim dbPath As String = ResolveDbPath(cfg)
            Return OpenConnection(dbPath, readOnlyMode)
        End Function

        ''' <summary>
        ''' 接続について対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Public Shared Function OpenConnection(dbPath As String, Optional readOnlyMode As Boolean = False) As SqliteConnection
            If Not readOnlyMode Then
                EnsureDatabaseReady(dbPath)
            End If
            Return OpenRawConnection(dbPath, readOnlyMode)
        End Function

        ''' <summary>
        ''' RAW・接続について対象フォルダ・画面・外部ツールを開く（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function OpenRawConnection(dbPath As String, readOnlyMode As Boolean) As SqliteConnection
            Dim conn As New SqliteConnection(BuildConnectionString(dbPath, readOnlyMode))
            conn.Open()
            Using cmd As SqliteCommand = conn.CreateCommand()
                If readOnlyMode Then
                    cmd.CommandText = "PRAGMA busy_timeout = 5000; PRAGMA foreign_keys = ON;"
                Else
                    cmd.CommandText = "PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000; PRAGMA foreign_keys = ON;"
                End If
                cmd.ExecuteNonQuery()
            End Using
            Return conn
        End Function

        ''' <summary>
        ''' スキーマ・Ddlについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplySchemaDdl(conn As SqliteConnection)
            Dim ddl As String =
                "CREATE TABLE IF NOT EXISTS schema_meta (" & ControlChars.Lf &
                "  meta_key   TEXT PRIMARY KEY," & ControlChars.Lf &
                "  meta_value TEXT NOT NULL DEFAULT ''" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS shoots (" & ControlChars.Lf &
                "  shoot_date      TEXT PRIMARY KEY," & ControlChars.Lf &
                "  category        TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  event_name      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  stage           TEXT NOT NULL DEFAULT '作業用'," & ControlChars.Lf &
                "  dev_date_dir    TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  raw_date_dir    TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  import_date_dir TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  updated_at      TEXT NOT NULL DEFAULT ''" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_shoots_event_name ON shoots(event_name);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_shoots_stage ON shoots(stage);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS folders (" & ControlChars.Lf &
                "  id               INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  shoot_date       TEXT NOT NULL," & ControlChars.Lf &
                "  folder_key       TEXT NOT NULL UNIQUE," & ControlChars.Lf &
                "  dev_path         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  raw_path         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  import_path      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  archive_path     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  scene_category   TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  scene_event_name TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  mega_url         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  google_drive_url TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  giga_url         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  giga_password    TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  giga_expiry      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  picolin_url      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  picolin_password TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  picolin_expiry   TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  import_photo_count INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  raw_photo_count  INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  dev_photo_count  INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  memo             TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  is_missing       INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  updated_at       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  FOREIGN KEY (shoot_date) REFERENCES shoots(shoot_date) ON UPDATE CASCADE" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_folders_shoot_date ON folders(shoot_date);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_folders_event ON folders(scene_event_name);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS models (" & ControlChars.Lf &
                "  id               INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  display_name     TEXT NOT NULL," & ControlChars.Lf &
                "  x_handle         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  x_url            TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  notes            TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  first_shoot_date TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  last_shoot_date  TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  updated_at       TEXT NOT NULL DEFAULT ''" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_models_display_name ON models(display_name);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_models_x_handle ON models(x_handle);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS model_aliases (" & ControlChars.Lf &
                "  id             INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  model_id       INTEGER NOT NULL," & ControlChars.Lf &
                "  alias_name     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  alias_x_handle TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  created_at     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  FOREIGN KEY (model_id) REFERENCES models(id) ON DELETE CASCADE" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_model_aliases_model_id ON model_aliases(model_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_model_aliases_name ON model_aliases(alias_name);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_model_aliases_x ON model_aliases(alias_x_handle);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS folder_persons (" & ControlChars.Lf &
                "  id                INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  folder_id         INTEGER NOT NULL," & ControlChars.Lf &
                "  model_id          INTEGER NULL," & ControlChars.Lf &
                "  person_order      INTEGER NOT NULL DEFAULT 1," & ControlChars.Lf &
                "  name_snapshot     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  x_handle_snapshot TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  costume_or_char   TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  send_status       TEXT NOT NULL DEFAULT '未送付'," & ControlChars.Lf &
                "  sent_at           TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  sent_via          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  note              TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  FOREIGN KEY (folder_id) REFERENCES folders(id) ON DELETE CASCADE," & ControlChars.Lf &
                "  FOREIGN KEY (model_id) REFERENCES models(id) ON DELETE SET NULL" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_fp_folder_id ON folder_persons(folder_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_fp_model_id ON folder_persons(model_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_fp_costume ON folder_persons(costume_or_char);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_fp_send_status ON folder_persons(send_status);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS delivery_logs (" & ControlChars.Lf &
                "  id          INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  folder_id   INTEGER NOT NULL," & ControlChars.Lf &
                "  model_id    INTEGER NULL," & ControlChars.Lf &
                "  channel     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  url         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  password    TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  expiry_text TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  sent_at     TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  memo        TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  FOREIGN KEY (folder_id) REFERENCES folders(id) ON DELETE CASCADE," & ControlChars.Lf &
                "  FOREIGN KEY (model_id) REFERENCES models(id) ON DELETE SET NULL" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_delivery_logs_folder_id ON delivery_logs(folder_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_delivery_logs_model_id ON delivery_logs(model_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_delivery_logs_sent_at ON delivery_logs(sent_at);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS message_templates (" & ControlChars.Lf &
                "  id           INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  template_key TEXT NOT NULL UNIQUE," & ControlChars.Lf &
                "  name         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  category     TEXT NOT NULL DEFAULT '共通'," & ControlChars.Lf &
                "  is_default   INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  body         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  sort_order   INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  updated_at   TEXT NOT NULL DEFAULT ''" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_msg_tpl_cat ON message_templates(category);" & ControlChars.Lf &
                "" & ControlChars.Lf &
                "CREATE TABLE IF NOT EXISTS photo_exif_records (" & ControlChars.Lf &
                "  id                  INTEGER PRIMARY KEY AUTOINCREMENT," & ControlChars.Lf &
                "  file_path           TEXT NOT NULL UNIQUE," & ControlChars.Lf &
                "  folder_path         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  folder_id           INTEGER NULL," & ControlChars.Lf &
                "  source_kind         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  file_name           TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  file_stem           TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  file_ext            TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  file_size           INTEGER NOT NULL DEFAULT 0," & ControlChars.Lf &
                "  file_mtime_utc      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  file_name_date      TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  shoot_date          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  taken_at            TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  camera_make         TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  camera_model        TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  lens_model          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  focal_length_mm     REAL NULL," & ControlChars.Lf &
                "  focal_length_35mm   REAL NULL," & ControlChars.Lf &
                "  f_number            REAL NULL," & ControlChars.Lf &
                "  f_number_text       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  shutter_speed_sec   REAL NULL," & ControlChars.Lf &
                "  shutter_speed_text  TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  iso                 INTEGER NULL," & ControlChars.Lf &
                "  exposure_comp       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  metering_mode       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  shooting_mode       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  drive_mode          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  white_balance       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  wb_color_temp       INTEGER NULL," & ControlChars.Lf &
                "  wb_shift_ab         INTEGER NULL," & ControlChars.Lf &
                "  wb_shift_gm         INTEGER NULL," & ControlChars.Lf &
                "  wb_shift_text       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  picture_style       TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  flash_fired         INTEGER NULL," & ControlChars.Lf &
                "  flash_mode          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  flash_exposure_comp TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  raw_tags_json       TEXT NOT NULL DEFAULT '{}'," & ControlChars.Lf &
                "  scanned_at          TEXT NOT NULL DEFAULT ''," & ControlChars.Lf &
                "  FOREIGN KEY (folder_id) REFERENCES folders(id) ON DELETE SET NULL" & ControlChars.Lf &
                ");" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_shoot_date ON photo_exif_records(shoot_date);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_filename_date ON photo_exif_records(file_name_date);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_folder_path ON photo_exif_records(folder_path);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_folder_id ON photo_exif_records(folder_id);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_source_kind ON photo_exif_records(source_kind);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_camera_model ON photo_exif_records(camera_model);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_lens_model ON photo_exif_records(lens_model);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_shooting_mode ON photo_exif_records(shooting_mode);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_iso ON photo_exif_records(iso);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_picture_style ON photo_exif_records(picture_style);" & ControlChars.Lf &
                "CREATE INDEX IF NOT EXISTS idx_exif_flash_fired ON photo_exif_records(flash_fired);"

            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.CommandText = ddl
                cmd.ExecuteNonQuery()
            End Using

            EnsureColumnExists(conn, "folders", "import_photo_count", "INTEGER NOT NULL DEFAULT 0")
            EnsureColumnExists(conn, "folders", "picolin_url", "TEXT NOT NULL DEFAULT ''")
            EnsureColumnExists(conn, "folders", "picolin_password", "TEXT NOT NULL DEFAULT ''")
            EnsureColumnExists(conn, "folders", "picolin_expiry", "TEXT NOT NULL DEFAULT ''")
            EnsureColumnExists(conn, "folders", "google_drive_url", "TEXT NOT NULL DEFAULT ''")
            SetMetaValue(conn, "schema_version", CurrentSchemaVersion.ToString())
        End Sub

        ''' <summary>
        ''' 列・Existsについて必要に応じて生成・確保する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Sub EnsureColumnExists(conn As SqliteConnection, tableName As String, columnName As String, columnDef As String)
            Dim found As Boolean = False
            Using cmdInfo As SqliteCommand = conn.CreateCommand()
                cmdInfo.CommandText = "PRAGMA table_info(" & tableName & ");"
                Using r As SqliteDataReader = cmdInfo.ExecuteReader()
                    While r.Read()
                        Dim col As String = ReadStr(r, 1)
                        If String.Equals(col, columnName, StringComparison.OrdinalIgnoreCase) Then
                            found = True
                            Exit While
                        End If
                    End While
                End Using
            End Using
            If Not found Then
                Using cmdAlter As SqliteCommand = conn.CreateCommand()
                    cmdAlter.CommandText = String.Format("ALTER TABLE {0} ADD COLUMN {1} {2};", tableName, columnName, columnDef)
                    cmdAlter.ExecuteNonQuery()
                End Using
            End If
        End Sub

        ' ====================================================================
        ' 汎用リーダー・メタ値ヘルパー
        ' ====================================================================
        ''' <summary>
        ''' Strについてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadStr(r As SqliteDataReader, ordinal As Integer) As String
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return ""
            Return r.GetString(ordinal)
        End Function

        ''' <summary>
        ''' 整数についてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadInt(r As SqliteDataReader, ordinal As Integer) As Integer
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return 0
            Return r.GetInt32(ordinal)
        End Function

        ''' <summary>
        ''' 長整数についてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadLong(r As SqliteDataReader, ordinal As Integer) As Long
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return 0L
            Return r.GetInt64(ordinal)
        End Function

        ''' <summary>
        ''' NULL 許容整数を読み取る。
        ''' </summary>
        Public Shared Function ReadNullableInt(r As SqliteDataReader, ordinal As Integer) As Integer?
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return Nothing
            Return r.GetInt32(ordinal)
        End Function

        ''' <summary>
        ''' NULL 許容長整数を読み取る。
        ''' </summary>
        Public Shared Function ReadNullableLong(r As SqliteDataReader, ordinal As Integer) As Long?
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return Nothing
            Return r.GetInt64(ordinal)
        End Function

        ''' <summary>
        ''' NULL 許容倍精度実数を読み取る。
        ''' </summary>
        Public Shared Function ReadNullableDouble(r As SqliteDataReader, ordinal As Integer) As Double?
            If r Is Nothing OrElse r.IsDBNull(ordinal) Then Return Nothing
            Return r.GetDouble(ordinal)
        End Function

        ''' <summary>
        ''' Now・Isoに関する処理を実行する。
        ''' </summary>
        Public Shared Function NowIso() As String
            Return DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")
        End Function

        ''' <summary>
        ''' Shoot・撮影日・キーについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeShootDateKey(rawDate As String) As String
            Dim s As String = If(rawDate, "").Trim()
            If String.IsNullOrWhiteSpace(s) Then Return ""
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
            Return s.Replace("/"c, "_"c).Replace("-"c, "_"c)
        End Function

        ''' <summary>
        ''' 管理段階・Enum・Japaneseに関する処理を実行する。
        ''' </summary>
        Public Shared Function StageEnumToJapanese(stage As PhotoStage) As String
            Select Case stage
                Case PhotoStage.Working : Return "作業用"
                Case PhotoStage.Completed : Return "作業完了後"
                Case PhotoStage.Archive : Return "長期アーカイブ"
                Case Else : Return "作業用"
            End Select
        End Function

        ''' <summary>
        ''' 管理段階・名称・Japaneseに関する処理を実行する。
        ''' </summary>
        Public Shared Function StageNameToJapanese(stageName As String) As String
            Select Case If(stageName, "").Trim().ToLowerInvariant()
                Case "working", "work", "作業用" : Return "作業用"
                Case "completed", "作業完了後" : Return "作業完了後"
                Case "archive", "長期アーカイブ" : Return "長期アーカイブ"
                Case Else : Return "作業用"
            End Select
        End Function

        ''' <summary>
        ''' Meta・値について対象の値または情報を取得する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function GetMetaValue(conn As SqliteConnection, key As String) As String
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.CommandText = "SELECT meta_value FROM schema_meta WHERE meta_key = @k;"
                cmd.Parameters.AddWithValue("@k", key)
                Dim obj As Object = cmd.ExecuteScalar()
                If obj Is Nothing OrElse obj Is DBNull.Value Then Return ""
                Return Convert.ToString(obj)
            End Using
        End Function

        ''' <summary>
        ''' Meta・値について対象の値を設定する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Sub SetMetaValue(conn As SqliteConnection, key As String, value As String, Optional tx As SqliteTransaction = Nothing)
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = "INSERT INTO schema_meta (meta_key, meta_value) VALUES (@k, @v) ON CONFLICT(meta_key) DO UPDATE SET meta_value = excluded.meta_value;"
                cmd.Parameters.AddWithValue("@k", key)
                cmd.Parameters.AddWithValue("@v", If(value, ""))
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        ''' <summary>
        ''' Meta・値について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetMetaValue(cfg As AppConfig, key As String) As String
            Try
                Using conn As SqliteConnection = OpenConnection(cfg)
                    Return GetMetaValue(conn, key)
                End Using
            Catch
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' Meta・値について対象の値を設定する。
        ''' </summary>
        Public Shared Sub SetMetaValue(cfg As AppConfig, key As String, value As String)
            Using conn As SqliteConnection = OpenConnection(cfg)
                SetMetaValue(conn, key, value)
            End Using
        End Sub

        ' ====================================================================
        ' データベース状態サマリー取得
        ' ====================================================================
        ''' <summary>
        ''' ステータス・サマリーについて対象の値または情報を取得する（SQLite DB へアクセス・エラー時はログ記録）。
        ''' </summary>
        Public Shared Function GetStatusSummary(cfg As AppConfig) As DbStatusSummary
            Dim dbPath As String = ResolveDbPath(cfg)
            Dim s As New DbStatusSummary() With {
                .DbPath = dbPath,
                .Exists = File.Exists(dbPath)
            }
            If Not s.Exists Then Return s

            Try
                s.FileSizeBytes = New FileInfo(dbPath).Length
                Using conn As SqliteConnection = OpenConnection(cfg)
                    Dim verStr As String = GetMetaValue(conn, "schema_version")
                    Integer.TryParse(verStr, s.SchemaVersion)
                    s.ShootsCount = ScalarInt(conn, "SELECT COUNT(*) FROM shoots;")
                    s.FoldersCount = ScalarInt(conn, "SELECT COUNT(*) FROM folders;")
                    s.ModelsCount = ScalarInt(conn, "SELECT COUNT(*) FROM models;")
                    s.AliasesCount = ScalarInt(conn, "SELECT COUNT(*) FROM model_aliases;")
                    s.FolderPersonsCount = ScalarInt(conn, "SELECT COUNT(*) FROM folder_persons;")
                    s.DeliveryLogsCount = ScalarInt(conn, "SELECT COUNT(*) FROM delivery_logs;")
                    s.TemplatesCount = ScalarInt(conn, "SELECT COUNT(*) FROM message_templates;")
                    s.MissingFoldersCount = ScalarInt(conn, "SELECT COUNT(*) FROM folders WHERE is_missing = 1;")
                    s.PendingExcelSync = String.Equals(GetMetaValue(conn, "excel_sync_pending"), "1", StringComparison.Ordinal) OrElse
                                         (cfg IsNot Nothing AndAlso File.Exists(cfg.DbPendingExcelSyncFlagPath))
                End Using

                Dim backups As List(Of String) = SqliteBackupService.ListBackupFiles(cfg)
                s.BackupCount = backups.Count
                If backups.Count > 0 Then
                    s.LastBackupPath = backups(0)
                End If
            Catch ex As Exception
                AppLogger.WriteError("SqliteDbService", ex, "GetStatusSummary")
            End Try
            Return s
        End Function

        ''' <summary>
        ''' 単一値・整数に関する処理を実行する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function ScalarInt(conn As SqliteConnection, sql As String) As Integer
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.CommandText = sql
                Dim obj As Object = cmd.ExecuteScalar()
                If obj Is Nothing OrElse obj Is DBNull.Value Then Return 0
                Return Convert.ToInt32(obj)
            End Using
        End Function

        ' ====================================================================
        ' コア Upsert ロジック（shoots / folders / models / folder_persons）
        ' ====================================================================
        ''' <summary>
        ''' Upsert・Shootに関する処理を実行する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Sub UpsertShoot(conn As SqliteConnection,
                                      tx As SqliteTransaction,
                                      shootDate As String,
                                      category As String,
                                      eventName As String,
                                      stageJp As String,
                                      devDateDir As String,
                                      rawDateDir As String,
                                      importDateDir As String)
            Dim dk As String = NormalizeShootDateKey(shootDate)
            If String.IsNullOrWhiteSpace(dk) Then Return
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "INSERT INTO shoots (shoot_date, category, event_name, stage, dev_date_dir, raw_date_dir, import_date_dir, updated_at) " &
                    "VALUES (@sd, @cat, @ev, @st, @dev, @raw, @imp, @ua) " &
                    "ON CONFLICT(shoot_date) DO UPDATE SET " &
                    "  category = CASE WHEN excluded.category <> '' THEN excluded.category ELSE shoots.category END, " &
                    "  event_name = CASE WHEN excluded.event_name <> '' THEN excluded.event_name ELSE shoots.event_name END, " &
                    "  stage = CASE WHEN excluded.stage <> '' THEN excluded.stage ELSE shoots.stage END, " &
                    "  dev_date_dir = CASE WHEN excluded.dev_date_dir <> '' THEN excluded.dev_date_dir ELSE shoots.dev_date_dir END, " &
                    "  raw_date_dir = CASE WHEN excluded.raw_date_dir <> '' THEN excluded.raw_date_dir ELSE shoots.raw_date_dir END, " &
                    "  import_date_dir = CASE WHEN excluded.import_date_dir <> '' THEN excluded.import_date_dir ELSE shoots.import_date_dir END, " &
                    "  updated_at = excluded.updated_at;"
                cmd.Parameters.AddWithValue("@sd", dk)
                cmd.Parameters.AddWithValue("@cat", If(category, "").Trim())
                cmd.Parameters.AddWithValue("@ev", If(eventName, "").Trim())
                cmd.Parameters.AddWithValue("@st", If(String.IsNullOrWhiteSpace(stageJp), "作業用", stageJp.Trim()))
                cmd.Parameters.AddWithValue("@dev", If(devDateDir, "").Trim())
                cmd.Parameters.AddWithValue("@raw", If(rawDateDir, "").Trim())
                cmd.Parameters.AddWithValue("@imp", If(importDateDir, "").Trim())
                cmd.Parameters.AddWithValue("@ua", NowIso())
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        ''' <summary>
        ''' モデル名またはXアカウント（旧名・旧IDを含む）から models.id を解決、未登録なら自動作成します。
        ''' </summary>
        Public Shared Function FindOrCreateModel(conn As SqliteConnection,
                                                 tx As SqliteTransaction,
                                                 rawName As String,
                                                 rawXAccount As String,
                                                 Optional shootDate As String = "") As Long?
            Dim cleanName As String = PhotoInfoService.CleanModelName(rawName)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(rawXAccount)
            If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then
                Return Nothing
            End If

            Dim xUrl As String = If(Not String.IsNullOrWhiteSpace(normX), PhotoInfoService.BuildXUrl(normX), "")
            Dim dk As String = NormalizeShootDateKey(shootDate)
            Dim foundId As Long = 0L

            ' 1) Xアカウント一致（models.x_handle → model_aliases.alias_x_handle）
            If Not String.IsNullOrWhiteSpace(normX) Then
                foundId = FindModelIdByColumn(conn, tx, "SELECT id FROM models WHERE LOWER(x_handle) = LOWER(@v) LIMIT 1;", normX)
                If foundId = 0L Then
                    foundId = FindModelIdByColumn(conn, tx, "SELECT model_id FROM model_aliases WHERE LOWER(alias_x_handle) = LOWER(@v) LIMIT 1;", normX)
                End If
            End If

            ' 2) 表示名一致（models.display_name → model_aliases.alias_name）
            If foundId = 0L AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                foundId = FindModelIdByColumn(conn, tx, "SELECT id FROM models WHERE LOWER(display_name) = LOWER(@v) LIMIT 1;", cleanName)
                If foundId = 0L Then
                    foundId = FindModelIdByColumn(conn, tx, "SELECT model_id FROM model_aliases WHERE LOWER(alias_name) = LOWER(@v) LIMIT 1;", cleanName)
                End If
            End If

            If foundId > 0L Then
                ' 既存モデルの空欄補完および初回/最新撮影日キャッシュ更新
                Using cmdUpd As SqliteCommand = conn.CreateCommand()
                    cmdUpd.Transaction = tx
                    cmdUpd.CommandText =
                        "UPDATE models SET " &
                        "  display_name = CASE WHEN display_name = '' AND @nm <> '' THEN @nm ELSE display_name END, " &
                        "  x_handle = CASE WHEN x_handle = '' AND @xh <> '' THEN @xh ELSE x_handle END, " &
                        "  x_url = CASE WHEN x_url = '' AND @xu <> '' THEN @xu ELSE x_url END, " &
                        "  first_shoot_date = CASE WHEN @sd <> '' AND (first_shoot_date = '' OR @sd < first_shoot_date) THEN @sd ELSE first_shoot_date END, " &
                        "  last_shoot_date = CASE WHEN @sd <> '' AND (last_shoot_date = '' OR @sd > last_shoot_date) THEN @sd ELSE last_shoot_date END, " &
                        "  updated_at = @ua " &
                        "WHERE id = @id;"
                    cmdUpd.Parameters.AddWithValue("@nm", cleanName)
                    cmdUpd.Parameters.AddWithValue("@xh", normX)
                    cmdUpd.Parameters.AddWithValue("@xu", xUrl)
                    cmdUpd.Parameters.AddWithValue("@sd", dk)
                    cmdUpd.Parameters.AddWithValue("@ua", NowIso())
                    cmdUpd.Parameters.AddWithValue("@id", foundId)
                    cmdUpd.ExecuteNonQuery()
                End Using
                Return foundId
            End If

            ' 3) 新規作成
            Dim dispName As String = If(Not String.IsNullOrWhiteSpace(cleanName), cleanName, normX)
            Using cmdIns As SqliteCommand = conn.CreateCommand()
                cmdIns.Transaction = tx
                cmdIns.CommandText =
                    "INSERT INTO models (display_name, x_handle, x_url, notes, first_shoot_date, last_shoot_date, updated_at) " &
                    "VALUES (@nm, @xh, @xu, '', @sd, @sd, @ua); SELECT last_insert_rowid();"
                cmdIns.Parameters.AddWithValue("@nm", dispName)
                cmdIns.Parameters.AddWithValue("@xh", normX)
                cmdIns.Parameters.AddWithValue("@xu", xUrl)
                cmdIns.Parameters.AddWithValue("@sd", dk)
                cmdIns.Parameters.AddWithValue("@ua", NowIso())
                Dim newIdObj As Object = cmdIns.ExecuteScalar()
                Return Convert.ToInt64(newIdObj)
            End Using
        End Function

        ''' <summary>
        ''' モデル（被写体）・Id・列が条件に一致する項目を検索して取得する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function FindModelIdByColumn(conn As SqliteConnection, tx As SqliteTransaction, sql As String, val As String) As Long
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = sql
                cmd.Parameters.AddWithValue("@v", val)
                Dim obj As Object = cmd.ExecuteScalar()
                If obj Is Nothing OrElse obj Is DBNull.Value Then Return 0L
                Return Convert.ToInt64(obj)
            End Using
        End Function

        ''' <summary>
        ''' PhotoInfoDocument と FolderPair を SQLite の shoots / folders / models / folder_persons へ Upsert 保存します。
        ''' </summary>
        Public Shared Function UpsertPhotoInfoToDb(doc As PhotoInfoDocument,
                                                   pair As FolderPair,
                                                   cfg As AppConfig,
                                                   Optional rawCount As Integer = -1,
                                                   Optional devCount As Integer = -1,
                                                   Optional importCount As Integer = -1) As Long
            If doc Is Nothing OrElse pair Is Nothing OrElse cfg Is Nothing Then Return 0L
            Dim relKey As String = NormalizeFolderKey(pair.RelativePath)
            If String.IsNullOrWhiteSpace(relKey) Then Return 0L

            Dim shootDateKey As String = NormalizeShootDateKey(If(Not String.IsNullOrWhiteSpace(doc.ShootDate), doc.ShootDate, pair.DateFolderName))
            If String.IsNullOrWhiteSpace(shootDateKey) Then
                shootDateKey = NormalizeShootDateKey(pair.DateFolderName)
            End If
            If String.IsNullOrWhiteSpace(shootDateKey) Then
                shootDateKey = DateTime.Now.ToString("yyyy_MM_dd")
            End If

            Dim stageJp As String = StageNameToJapanese(pair.StageName)
            Dim devDateDir As String = If(Not String.IsNullOrWhiteSpace(pair.DevBaseRoot) AndAlso Not String.IsNullOrWhiteSpace(pair.DateFolderName), Path.Combine(pair.DevBaseRoot, pair.DateFolderName), "")
            Dim rawDateDir As String = If(Not String.IsNullOrWhiteSpace(pair.RawBaseRoot) AndAlso Not String.IsNullOrWhiteSpace(pair.DateFolderName), Path.Combine(pair.RawBaseRoot, pair.DateFolderName), "")
            Dim impDateDir As String = If(Not String.IsNullOrWhiteSpace(pair.ImportBaseRoot) AndAlso Not String.IsNullOrWhiteSpace(pair.DateFolderName), Path.Combine(pair.ImportBaseRoot, pair.DateFolderName), "")

            Dim archivePath As String = ""
            If String.Equals(stageJp, "長期アーカイブ", StringComparison.Ordinal) Then
                archivePath = If(Not String.IsNullOrWhiteSpace(pair.DevFolder), pair.DevFolder, If(Not String.IsNullOrWhiteSpace(pair.ImportFolder), pair.ImportFolder, pair.RawFolder))
            End If

            Dim computedImp As Integer = importCount
            Dim computedRaw As Integer = rawCount
            Dim computedDev As Integer = devCount
            If computedImp < 0 AndAlso Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder) Then
                computedImp = FolderCountCacheService.CountImportFilesInFolder(pair.ImportFolder, cfg)
            End If
            If computedRaw < 0 AndAlso Not String.IsNullOrWhiteSpace(pair.RawFolder) AndAlso Directory.Exists(pair.RawFolder) Then
                computedRaw = FolderCountCacheService.CountRawFilesInFolder(pair.RawFolder, cfg)
            End If
            If computedDev < 0 AndAlso Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder) Then
                computedDev = FolderCountCacheService.CountImageFilesInFolder(pair.DevFolder, cfg)
            End If

            Using conn As SqliteConnection = OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    UpsertShoot(conn, tx, shootDateKey, doc.Category, doc.EventName, stageJp, devDateDir, rawDateDir, impDateDir)

                    Dim folderId As Long = UpsertFolderCore(
                        conn, tx, shootDateKey, relKey,
                        If(pair.DevFolder, ""),
                        If(pair.RawFolder, ""),
                        If(pair.ImportFolder, ""),
                        archivePath,
                        If(doc.Category, "").Trim(),
                        If(doc.EventName, "").Trim(),
                        If(doc.MegaLink, "").Trim(),
                        If(doc.GigaFileLink, "").Trim(),
                        If(doc.DlPassword, "").Trim(),
                        If(doc.GigaFileExpiry, "").Trim(),
                        computedRaw,
                        computedDev,
                        If(doc.Notes, "").Trim(),
                        isMissing:=0,
                        importPhotoCount:=computedImp,
                        picolinUrl:=If(doc.PicolinLink, "").Trim(),
                        picolinPassword:=If(doc.PicolinPassword, "").Trim(),
                        picolinExpiry:=If(doc.PicolinExpiry, "").Trim(),
                        googleDriveUrl:=If(doc.GoogleDriveLink, "").Trim())

                    ReplaceFolderPersons(conn, tx, folderId, shootDateKey, doc)

                    tx.Commit()
                    Return folderId
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Upsert・フォルダ・コアに関する処理を実行する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function UpsertFolderCore(conn As SqliteConnection,
                                                tx As SqliteTransaction,
                                                shootDateKey As String,
                                                folderKey As String,
                                                devPath As String,
                                                rawPath As String,
                                                importPath As String,
                                                archivePath As String,
                                                sceneCategory As String,
                                                sceneEventName As String,
                                                megaUrl As String,
                                                gigaUrl As String,
                                                gigaPassword As String,
                                                gigaExpiry As String,
                                                rawPhotoCount As Integer,
                                                devPhotoCount As Integer,
                                                memo As String,
                                                isMissing As Integer,
                                                Optional importPhotoCount As Integer = -1,
                                                Optional picolinUrl As String = "",
                                                Optional picolinPassword As String = "",
                                                Optional picolinExpiry As String = "",
                                                Optional googleDriveUrl As String = "") As Long
            Dim normKey As String = NormalizeFolderKey(folderKey)
            Dim nowStr As String = NowIso()

            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "INSERT INTO folders (shoot_date, folder_key, dev_path, raw_path, import_path, archive_path, " &
                    "  scene_category, scene_event_name, mega_url, google_drive_url, giga_url, giga_password, giga_expiry, " &
                    "  picolin_url, picolin_password, picolin_expiry, " &
                    "  import_photo_count, raw_photo_count, dev_photo_count, memo, is_missing, updated_at) " &
                    "VALUES (@sd, @fk, @dp, @rp, @ip, @ap, @cat, @ev, @mega, @gdrive, @giga, @gpw, @gexp, " &
                    "  @pico, @ppw, @pexp, " &
                    "  CASE WHEN @ic >= 0 THEN @ic ELSE 0 END, CASE WHEN @rc >= 0 THEN @rc ELSE 0 END, CASE WHEN @dc >= 0 THEN @dc ELSE 0 END, @memo, @miss, @ua) " &
                    "ON CONFLICT(folder_key) DO UPDATE SET " &
                    "  shoot_date = excluded.shoot_date, " &
                    "  dev_path = CASE WHEN excluded.dev_path <> '' THEN excluded.dev_path ELSE folders.dev_path END, " &
                    "  raw_path = CASE WHEN excluded.raw_path <> '' THEN excluded.raw_path ELSE folders.raw_path END, " &
                    "  import_path = CASE WHEN excluded.import_path <> '' THEN excluded.import_path ELSE folders.import_path END, " &
                    "  archive_path = CASE WHEN excluded.archive_path <> '' THEN excluded.archive_path ELSE folders.archive_path END, " &
                    "  scene_category = excluded.scene_category, " &
                    "  scene_event_name = excluded.scene_event_name, " &
                    "  mega_url = excluded.mega_url, " &
                    "  google_drive_url = excluded.google_drive_url, " &
                    "  giga_url = excluded.giga_url, " &
                    "  giga_password = excluded.giga_password, " &
                    "  giga_expiry = excluded.giga_expiry, " &
                    "  picolin_url = excluded.picolin_url, " &
                    "  picolin_password = excluded.picolin_password, " &
                    "  picolin_expiry = excluded.picolin_expiry, " &
                    "  import_photo_count = CASE WHEN @ic >= 0 THEN @ic ELSE folders.import_photo_count END, " &
                    "  raw_photo_count = CASE WHEN @rc >= 0 THEN @rc ELSE folders.raw_photo_count END, " &
                    "  dev_photo_count = CASE WHEN @dc >= 0 THEN @dc ELSE folders.dev_photo_count END, " &
                    "  memo = excluded.memo, " &
                    "  is_missing = excluded.is_missing, " &
                    "  updated_at = excluded.updated_at;"
                cmd.Parameters.AddWithValue("@sd", shootDateKey)
                cmd.Parameters.AddWithValue("@fk", normKey)
                cmd.Parameters.AddWithValue("@dp", If(devPath, "").Trim())
                cmd.Parameters.AddWithValue("@rp", If(rawPath, "").Trim())
                cmd.Parameters.AddWithValue("@ip", If(importPath, "").Trim())
                cmd.Parameters.AddWithValue("@ap", If(archivePath, "").Trim())
                cmd.Parameters.AddWithValue("@cat", If(sceneCategory, "").Trim())
                cmd.Parameters.AddWithValue("@ev", If(sceneEventName, "").Trim())
                cmd.Parameters.AddWithValue("@mega", If(megaUrl, "").Trim())
                cmd.Parameters.AddWithValue("@gdrive", If(googleDriveUrl, "").Trim())
                cmd.Parameters.AddWithValue("@giga", If(gigaUrl, "").Trim())
                cmd.Parameters.AddWithValue("@gpw", If(gigaPassword, "").Trim())
                cmd.Parameters.AddWithValue("@gexp", If(gigaExpiry, "").Trim())
                cmd.Parameters.AddWithValue("@pico", If(picolinUrl, "").Trim())
                cmd.Parameters.AddWithValue("@ppw", If(picolinPassword, "").Trim())
                cmd.Parameters.AddWithValue("@pexp", If(picolinExpiry, "").Trim())
                cmd.Parameters.AddWithValue("@ic", importPhotoCount)
                cmd.Parameters.AddWithValue("@rc", rawPhotoCount)
                cmd.Parameters.AddWithValue("@dc", devPhotoCount)
                cmd.Parameters.AddWithValue("@memo", If(memo, "").Trim())
                cmd.Parameters.AddWithValue("@miss", isMissing)
                cmd.Parameters.AddWithValue("@ua", nowStr)
                cmd.ExecuteNonQuery()
            End Using

            Using cmdId As SqliteCommand = conn.CreateCommand()
                cmdId.Transaction = tx
                cmdId.CommandText = "SELECT id FROM folders WHERE folder_key = @fk LIMIT 1;"
                cmdId.Parameters.AddWithValue("@fk", normKey)
                Dim obj As Object = cmdId.ExecuteScalar()
                Return If(obj IsNot Nothing AndAlso obj IsNot DBNull.Value, Convert.ToInt64(obj), 0L)
            End Using
        End Function

        ''' <summary>
        ''' Replace・フォルダ・被写体一覧に関する処理を実行する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Sub ReplaceFolderPersons(conn As SqliteConnection,
                                               tx As SqliteTransaction,
                                               folderId As Long,
                                               shootDateKey As String,
                                               doc As PhotoInfoDocument)
            If folderId <= 0L OrElse doc Is Nothing Then Return

            Dim sendStatus As String = If(doc.IsSent, "送付済み", If(doc.HasExplicitSentStatus, "明示的未送付", "未送付"))
            Dim sentVia As String = ""
            If doc.IsSent Then
                Dim viaParts As New List(Of String)()
                If Not String.IsNullOrWhiteSpace(doc.GigaFileLink) Then viaParts.Add("ギガファイル便")
                If Not String.IsNullOrWhiteSpace(doc.PicolinLink) Then viaParts.Add("Picolin")
                If Not String.IsNullOrWhiteSpace(doc.MegaLink) Then viaParts.Add("MEGA")
                sentVia = String.Join(" / ", viaParts)
            End If

            Using cmdDel As SqliteCommand = conn.CreateCommand()
                cmdDel.Transaction = tx
                cmdDel.CommandText = "DELETE FROM folder_persons WHERE folder_id = @fid;"
                cmdDel.Parameters.AddWithValue("@fid", folderId)
                cmdDel.ExecuteNonQuery()
            End Using

            Dim persons As List(Of PersonEntry) = If(doc.Persons, New List(Of PersonEntry)())
            If persons.Count = 0 Then
                persons = New List(Of PersonEntry)() From {New PersonEntry()}
            End If

            Dim orderNo As Integer = 1
            For Each p In persons
                If p Is Nothing Then Continue For
                Dim cleanName As String = PhotoInfoService.CleanModelName(p.Name)
                Dim normX As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                Dim modelId As Long? = FindOrCreateModel(conn, tx, cleanName, normX, shootDateKey)

                Using cmdIns As SqliteCommand = conn.CreateCommand()
                    cmdIns.Transaction = tx
                    cmdIns.CommandText =
                        "INSERT INTO folder_persons (folder_id, model_id, person_order, name_snapshot, x_handle_snapshot, costume_or_char, send_status, sent_at, sent_via, note) " &
                        "VALUES (@fid, @mid, @ord, @nm, @xh, @cos, @st, @sat, @svia, @nt);"
                    cmdIns.Parameters.AddWithValue("@fid", folderId)
                    cmdIns.Parameters.AddWithValue("@mid", If(modelId.HasValue, CObj(modelId.Value), CObj(DBNull.Value)))
                    cmdIns.Parameters.AddWithValue("@ord", orderNo)
                    cmdIns.Parameters.AddWithValue("@nm", cleanName)
                    cmdIns.Parameters.AddWithValue("@xh", normX)
                    cmdIns.Parameters.AddWithValue("@cos", If(p.CostumeOrChar, "").Trim())
                    cmdIns.Parameters.AddWithValue("@st", sendStatus)
                    cmdIns.Parameters.AddWithValue("@sat", If(doc.IsSent, NowIso(), ""))
                    cmdIns.Parameters.AddWithValue("@svia", sentVia)
                    cmdIns.Parameters.AddWithValue("@nt", If(doc.Notes, "").Trim())
                    cmdIns.ExecuteNonQuery()
                End Using
                orderNo += 1
            Next
        End Sub

        ''' <summary>
        ''' フォルダリネーム後に folders.folder_key および各パスを追従更新します。
        ''' </summary>
        Public Shared Sub UpdateFolderKeyAfterRename(oldRelativePath As String,
                                                     newRelativePath As String,
                                                     newDevPath As String,
                                                     newImportPath As String,
                                                     newRawPath As String,
                                                     cfg As AppConfig)
            If cfg Is Nothing Then Return
            Dim oldKey As String = NormalizeFolderKey(oldRelativePath)
            Dim newKey As String = NormalizeFolderKey(newRelativePath)
            If String.IsNullOrWhiteSpace(oldKey) OrElse String.IsNullOrWhiteSpace(newKey) Then Return
            If String.Equals(oldKey, newKey, StringComparison.OrdinalIgnoreCase) Then Return

            Try
                Using conn As SqliteConnection = OpenConnection(cfg)
                    ' DB更新の整合性を保つためトランザクションを開始する
                    Using tx As SqliteTransaction = conn.BeginTransaction()
                        ' 移行先キーが既に重複している場合は古い重複行を削除してからリネーム
                        Using cmdClean As SqliteCommand = conn.CreateCommand()
                            cmdClean.Transaction = tx
                            cmdClean.CommandText = "DELETE FROM folders WHERE LOWER(folder_key) = LOWER(@nk) AND LOWER(folder_key) <> LOWER(@ok);"
                            cmdClean.Parameters.AddWithValue("@nk", newKey)
                            cmdClean.Parameters.AddWithValue("@ok", oldKey)
                            cmdClean.ExecuteNonQuery()
                        End Using

                        Using cmdUpd As SqliteCommand = conn.CreateCommand()
                            cmdUpd.Transaction = tx
                            cmdUpd.CommandText =
                                "UPDATE folders SET " &
                                "  folder_key = @nk, " &
                                "  dev_path = CASE WHEN @dp <> '' THEN @dp ELSE dev_path END, " &
                                "  import_path = CASE WHEN @ip <> '' THEN @ip ELSE import_path END, " &
                                "  raw_path = CASE WHEN @rp <> '' THEN @rp ELSE raw_path END, " &
                                "  updated_at = @ua " &
                                "WHERE LOWER(folder_key) = LOWER(@ok);"
                            cmdUpd.Parameters.AddWithValue("@nk", newKey)
                            cmdUpd.Parameters.AddWithValue("@dp", If(newDevPath, "").Trim())
                            cmdUpd.Parameters.AddWithValue("@ip", If(newImportPath, "").Trim())
                            cmdUpd.Parameters.AddWithValue("@rp", If(newRawPath, "").Trim())
                            cmdUpd.Parameters.AddWithValue("@ua", NowIso())
                            cmdUpd.Parameters.AddWithValue("@ok", oldKey)
                            cmdUpd.ExecuteNonQuery()
                        End Using

                        ' 子フォルダ配下に孫フォルダがある場合はプレフィックスも追従
                        Dim oldPrefix As String = oldKey & "\"
                        Dim childRows As New List(Of Tuple(Of Long, String, String, String, String))()
                        Using cmdSel As SqliteCommand = conn.CreateCommand()
                            cmdSel.Transaction = tx
                            cmdSel.CommandText = "SELECT id, folder_key, dev_path, import_path, raw_path FROM folders WHERE LOWER(folder_key) LIKE LOWER(@pfx);"
                            cmdSel.Parameters.AddWithValue("@pfx", oldPrefix & "%")
                            Using r As SqliteDataReader = cmdSel.ExecuteReader()
                                While r.Read()
                                    childRows.Add(Tuple.Create(ReadLong(r, 0), ReadStr(r, 1), ReadStr(r, 2), ReadStr(r, 3), ReadStr(r, 4)))
                                End While
                            End Using
                        End Using

                        For Each ch In childRows
                            Dim suffix As String = ch.Item2.Substring(oldPrefix.Length)
                            Dim updatedKey As String = newKey & "\" & suffix
                            Dim updatedDev As String = If(Not String.IsNullOrWhiteSpace(newDevPath), Path.Combine(newDevPath, suffix), ch.Item3)
                            Dim updatedImp As String = If(Not String.IsNullOrWhiteSpace(newImportPath), Path.Combine(newImportPath, suffix), ch.Item4)
                            Dim updatedRaw As String = If(Not String.IsNullOrWhiteSpace(newRawPath), Path.Combine(newRawPath, suffix), ch.Item5)
                            Using cmdCh As SqliteCommand = conn.CreateCommand()
                                cmdCh.Transaction = tx
                                cmdCh.CommandText = "UPDATE folders SET folder_key = @nk, dev_path = @dp, import_path = @ip, raw_path = @rp, updated_at = @ua WHERE id = @id;"
                                cmdCh.Parameters.AddWithValue("@nk", updatedKey)
                                cmdCh.Parameters.AddWithValue("@dp", updatedDev)
                                cmdCh.Parameters.AddWithValue("@ip", updatedImp)
                                cmdCh.Parameters.AddWithValue("@rp", updatedRaw)
                                cmdCh.Parameters.AddWithValue("@ua", NowIso())
                                cmdCh.Parameters.AddWithValue("@id", ch.Item1)
                                cmdCh.ExecuteNonQuery()
                            End Using
                        Next

                        tx.Commit()
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("SqliteDbService", ex, "UpdateFolderKeyAfterRename")
            End Try
        End Sub

        ''' <summary>
        ''' 段階移動（作業用→完了後→アーカイブ等）後に shoots / folders のステージ・パスを更新します。
        ''' </summary>
        Public Shared Sub UpdateStageAndPathsAfterMove(dateKey As String,
                                                       targetStage As PhotoStage,
                                                       newImpBase As String,
                                                       newDevBase As String,
                                                       newRawBase As String,
                                                       cfg As AppConfig)
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(dateKey) Then Return
            Dim dk As String = NormalizeShootDateKey(dateKey)
            Dim stageJp As String = StageEnumToJapanese(targetStage)

            Try
                Using conn As SqliteConnection = OpenConnection(cfg)
                    ' DB更新の整合性を保つためトランザクションを開始する
                    Using tx As SqliteTransaction = conn.BeginTransaction()
                        Dim devDir As String = If(Not String.IsNullOrWhiteSpace(newDevBase), Path.Combine(newDevBase, dateKey), "")
                        Dim impDir As String = If(Not String.IsNullOrWhiteSpace(newImpBase), Path.Combine(newImpBase, dateKey), "")
                        Dim rawDir As String = If(Not String.IsNullOrWhiteSpace(newRawBase), Path.Combine(newRawBase, dateKey), "")

                        UpsertShoot(conn, tx, dk, "", "", stageJp, devDir, rawDir, impDir)

                        Dim targets As New List(Of Tuple(Of Long, String))()
                        Using cmdSel As SqliteCommand = conn.CreateCommand()
                            cmdSel.Transaction = tx
                            cmdSel.CommandText = "SELECT id, folder_key FROM folders WHERE shoot_date = @sd;"
                            cmdSel.Parameters.AddWithValue("@sd", dk)
                            Using r As SqliteDataReader = cmdSel.ExecuteReader()
                                While r.Read()
                                    targets.Add(Tuple.Create(ReadLong(r, 0), ReadStr(r, 1)))
                                End While
                            End Using
                        End Using

                        For Each t In targets
                            Dim fKey As String = t.Item2
                            Dim fDev As String = If(Not String.IsNullOrWhiteSpace(newDevBase), Path.Combine(newDevBase, fKey), "")
                            Dim fImp As String = If(Not String.IsNullOrWhiteSpace(newImpBase), Path.Combine(newImpBase, fKey), "")
                            Dim fRaw As String = If(Not String.IsNullOrWhiteSpace(newRawBase), Path.Combine(newRawBase, fKey), "")
                            Dim fArc As String = If(targetStage = PhotoStage.Archive, If(Not String.IsNullOrWhiteSpace(fDev), fDev, If(Not String.IsNullOrWhiteSpace(fImp), fImp, fRaw)), "")

                            Using cmdUpd As SqliteCommand = conn.CreateCommand()
                                cmdUpd.Transaction = tx
                                cmdUpd.CommandText =
                                    "UPDATE folders SET " &
                                    "  dev_path = CASE WHEN @dp <> '' THEN @dp ELSE dev_path END, " &
                                    "  import_path = CASE WHEN @ip <> '' THEN @ip ELSE import_path END, " &
                                    "  raw_path = CASE WHEN @rp <> '' THEN @rp ELSE raw_path END, " &
                                    "  archive_path = CASE WHEN @ap <> '' THEN @ap ELSE archive_path END, " &
                                    "  is_missing = 0, updated_at = @ua " &
                                    "WHERE id = @id;"
                                cmdUpd.Parameters.AddWithValue("@dp", fDev)
                                cmdUpd.Parameters.AddWithValue("@ip", fImp)
                                cmdUpd.Parameters.AddWithValue("@rp", fRaw)
                                cmdUpd.Parameters.AddWithValue("@ap", fArc)
                                cmdUpd.Parameters.AddWithValue("@ua", NowIso())
                                cmdUpd.Parameters.AddWithValue("@id", t.Item1)
                                cmdUpd.ExecuteNonQuery()
                            End Using
                        Next

                        tx.Commit()
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("SqliteDbService", ex, "UpdateStageAndPathsAfterMove")
            End Try
        End Sub

        ' ====================================================================
        ' 台帳ビューア向け 高速横断検索（名寄せ旧名・旧ID対応）
        ' ====================================================================
        ''' <summary>
        ''' 検索条件・管理台帳・Rowsに関する処理を実行する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function QueryLedgerRows(cfg As AppConfig, Optional filter As DbLedgerSearchFilter = Nothing) As List(Of LedgerRow)
            Dim result As New List(Of LedgerRow)()
            If cfg Is Nothing Then Return result
            Dim dbPath As String = ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return result

            Using conn As SqliteConnection = OpenConnection(cfg)
                Dim sql As New StringBuilder()
                sql.AppendLine("SELECT")
                sql.AppendLine("  f.shoot_date,")
                sql.AppendLine("  CASE WHEN f.scene_category <> '' THEN f.scene_category ELSE COALESCE(s.category, '') END AS eff_category,")
                sql.AppendLine("  CASE WHEN f.scene_event_name <> '' THEN f.scene_event_name ELSE COALESCE(s.event_name, '') END AS eff_event,")
                sql.AppendLine("  COALESCE(fp.costume_or_char, '') AS costume,")
                sql.AppendLine("  CASE WHEN COALESCE(fp.name_snapshot, '') <> '' THEN fp.name_snapshot ELSE COALESCE(m.display_name, '') END AS eff_model_name,")
                sql.AppendLine("  CASE WHEN COALESCE(fp.x_handle_snapshot, '') <> '' THEN fp.x_handle_snapshot ELSE COALESCE(m.x_handle, '') END AS eff_x_handle,")
                sql.AppendLine("  COALESCE(m.x_url, '') AS x_url,")
                sql.AppendLine("  COALESCE(fp.send_status, '未送付') AS send_status,")
                sql.AppendLine("  CASE WHEN COALESCE(fp.note, '') <> '' THEN fp.note ELSE f.memo END AS eff_note,")
                sql.AppendLine("  f.mega_url,")
                sql.AppendLine("  f.giga_url,")
                sql.AppendLine("  f.folder_key,")
                sql.AppendLine("  f.import_path,")
                sql.AppendLine("  f.dev_path,")
                sql.AppendLine("  f.raw_path,")
                sql.AppendLine("  COALESCE(fp.person_order, 1) AS person_order,")
                sql.AppendLine("  f.updated_at,")
                sql.AppendLine("  COALESCE(m.id, 0) AS model_id,")
                sql.AppendLine("  COALESCE(m.display_name, '') AS canonical_name,")
                sql.AppendLine("  COALESCE(m.x_handle, '') AS canonical_x,")
                sql.AppendLine("  COALESCE((SELECT GROUP_CONCAT(ma.alias_name || ' ' || ma.alias_x_handle, ' ') FROM model_aliases ma WHERE ma.model_id = m.id), '') AS alias_blob,")
                sql.AppendLine("  COALESCE(f.picolin_url, '') AS picolin_url")
                sql.AppendLine("FROM folders f")
                sql.AppendLine("LEFT JOIN shoots s ON s.shoot_date = f.shoot_date")
                sql.AppendLine("LEFT JOIN folder_persons fp ON fp.folder_id = f.id")
                sql.AppendLine("LEFT JOIN models m ON m.id = fp.model_id")
                sql.AppendLine("WHERE 1 = 1")

                Using cmd As SqliteCommand = conn.CreateCommand()
                    If filter IsNot Nothing Then
                        If Not String.IsNullOrWhiteSpace(filter.Year) AndAlso filter.Year <> "すべて" Then
                            sql.AppendLine("  AND SUBSTR(f.shoot_date, 1, 4) = @yr")
                            cmd.Parameters.AddWithValue("@yr", filter.Year.Trim())
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.Category) AndAlso filter.Category <> "すべて" Then
                            sql.AppendLine("  AND (CASE WHEN f.scene_category <> '' THEN f.scene_category ELSE COALESCE(s.category, '') END) = @cat")
                            cmd.Parameters.AddWithValue("@cat", filter.Category.Trim())
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.SentStatus) AndAlso filter.SentStatus <> "すべて" Then
                            If String.Equals(filter.SentStatus.Trim(), "送付済み", StringComparison.OrdinalIgnoreCase) Then
                                sql.AppendLine("  AND COALESCE(fp.send_status, '未送付') = '送付済み'")
                            Else
                                sql.AppendLine("  AND COALESCE(fp.send_status, '未送付') <> '送付済み'")
                            End If
                        End If
                        Select Case If(filter.LinkFilter, "").Trim()
                            Case "リンクあり"
                                sql.AppendLine("  AND (f.mega_url <> '' OR f.google_drive_url <> '' OR f.giga_url <> '' OR f.picolin_url <> '')")
                            Case "MEGAあり"
                                sql.AppendLine("  AND f.mega_url <> ''")
                            Case "Googleドライブあり"
                                sql.AppendLine("  AND f.google_drive_url <> ''")
                            Case "GigaFileあり"
                                sql.AppendLine("  AND f.giga_url <> ''")
                            Case "Picolinあり"
                                sql.AppendLine("  AND f.picolin_url <> ''")
                            Case "リンクなし"
                                sql.AppendLine("  AND f.mega_url = '' AND f.google_drive_url = '' AND f.giga_url = '' AND f.picolin_url = ''")
                        End Select
                        If Not String.IsNullOrWhiteSpace(filter.DateFrom) Then
                            sql.AppendLine("  AND f.shoot_date >= @dfrom")
                            cmd.Parameters.AddWithValue("@dfrom", NormalizeShootDateKey(filter.DateFrom))
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.DateTo) Then
                            sql.AppendLine("  AND f.shoot_date <= @dto")
                            cmd.Parameters.AddWithValue("@dto", NormalizeShootDateKey(filter.DateTo))
                        End If
                        If filter.ModelId > 0L Then
                            sql.AppendLine("  AND fp.model_id = @mid")
                            cmd.Parameters.AddWithValue("@mid", filter.ModelId)
                        End If
                    End If

                    sql.AppendLine("ORDER BY f.shoot_date DESC, eff_event ASC, f.folder_key ASC, person_order ASC;")
                    cmd.CommandText = sql.ToString()

                    Dim kwTokens As String() = If(filter IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(filter.Keyword),
                                                  filter.Keyword.Trim().Split(New Char() {" "c, "　"c}, StringSplitOptions.RemoveEmptyEntries),
                                                  Array.Empty(Of String)())

                    ' 同一フォルダ内の複数人判定用
                    Dim folderPersonCounts As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
                    Dim rawRows As New List(Of Tuple(Of LedgerRow, String))()

                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            Dim fk As String = ReadStr(r, 11)
                            Dim impFull As String = ReadStr(r, 12)
                            Dim devFull As String = ReadStr(r, 13)
                            Dim rawFull As String = ReadStr(r, 14)
                            Dim effX As String = ReadStr(r, 5)
                            Dim xUrl As String = ReadStr(r, 6)
                            If String.IsNullOrWhiteSpace(xUrl) AndAlso Not String.IsNullOrWhiteSpace(effX) Then
                                xUrl = PhotoInfoService.BuildXUrl(effX)
                            End If
                            Dim statusRaw As String = ReadStr(r, 7)
                            Dim statusDisp As String = If(String.Equals(statusRaw, "送付済み", StringComparison.OrdinalIgnoreCase), "送付済み", "未送付")

                            Dim lr As New LedgerRow() With {
                                .ShootDate = ReadStr(r, 0),
                                .Category = ReadStr(r, 1),
                                .EventName = ReadStr(r, 2),
                                .CostumeOrChar = ReadStr(r, 3),
                                .ModelName = ReadStr(r, 4),
                                .XAccount = effX,
                                .XUrl = xUrl,
                                .MultiFolder = "",
                                .SentStatus = statusDisp,
                                .Comment = ReadStr(r, 8),
                                .MegaLink = ReadStr(r, 9),
                                .GigaFileLink = ReadStr(r, 10),
                                .PicolinLink = ReadStr(r, 21),
                                .RelativePath = fk,
                                .FolderName = Path.GetFileName(fk.TrimEnd("\"c, "/"c)),
                                .ImportBaseFolder = StripRelativeSuffixForLedger(impFull, fk),
                                .DevBaseFolder = StripRelativeSuffixForLedger(devFull, fk),
                                .RawBaseFolder = StripRelativeSuffixForLedger(rawFull, fk),
                                .PersonIndex = ReadInt(r, 15).ToString(),
                                .UpdatedAt = ReadStr(r, 16)
                            }

                            Dim aliasBlob As String = String.Join(" ", New String() {
                                ReadStr(r, 18),
                                ReadStr(r, 19),
                                ReadStr(r, 20)
                            })

                            If Not folderPersonCounts.ContainsKey(fk) Then
                                folderPersonCounts(fk) = 0
                            End If
                            folderPersonCounts(fk) += 1
                            rawRows.Add(Tuple.Create(lr, aliasBlob))
                        End While
                    End Using

                    For Each item In rawRows
                        Dim lr As LedgerRow = item.Item1
                        Dim cnt As Integer = 0
                        If folderPersonCounts.TryGetValue(lr.RelativePath, cnt) AndAlso cnt >= 2 Then
                            lr.MultiFolder = "複数"
                        End If

                        If kwTokens.Length > 0 Then
                            Dim searchable As String = String.Join(" ", lr.ToArray22()) & " " & If(lr.PicolinLink, "") & " " & item.Item2
                            Dim allHit As Boolean = True
                            For Each tk In kwTokens
                                If searchable.IndexOf(tk, StringComparison.OrdinalIgnoreCase) < 0 Then
                                    allHit = False
                                    Exit For
                                End If
                            Next
                            If Not allHit Then Continue For
                        End If

                        result.Add(lr)
                    Next
                End Using
            End Using

            Return result
        End Function

        ''' <summary>
        ''' MasterForm 向け：SQLite キャッシュから指定ステージの日付一覧・写真枚数・未送付件数を即時読込します。
        ''' </summary>
        Public Shared Function QueryStageDateRecordsFromCache(stage As PhotoStage, cfg As AppConfig) As List(Of StageDateRecord)
            Dim result As New List(Of StageDateRecord)()
            If cfg Is Nothing Then Return result
            Dim dbPath As String = ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return result

            Dim stageJp As String = StageEnumToJapanese(stage)
            Using conn As SqliteConnection = OpenConnection(cfg)
                Dim sql As String =
                    "SELECT " &
                    "  s.shoot_date, s.event_name, s.dev_date_dir, s.raw_date_dir, s.import_date_dir, " &
                    "  COUNT(DISTINCT f.id) AS folder_cnt, " &
                    "  COALESCE(SUM(f.import_photo_count), 0) AS imp_sum, " &
                    "  COALESCE(SUM(f.raw_photo_count), 0) AS raw_sum, " &
                    "  COALESCE(SUM(f.dev_photo_count), 0) AS dev_sum, " &
                    "  COALESCE(SUM(CASE WHEN EXISTS(SELECT 1 FROM folder_persons fp WHERE fp.folder_id = f.id AND fp.send_status <> '送付済み') THEN 1 ELSE 0 END), 0) AS unsent_cnt, " &
                    "  COALESCE(GROUP_CONCAT(DISTINCT CASE WHEN f.scene_event_name <> '' THEN f.scene_event_name ELSE NULL END), '') AS sub_events " &
                    "FROM shoots s " &
                    "LEFT JOIN folders f ON f.shoot_date = s.shoot_date AND f.is_missing = 0 " &
                    "WHERE s.stage = @st " &
                    "GROUP BY s.shoot_date, s.event_name, s.dev_date_dir, s.raw_date_dir, s.import_date_dir " &
                    "ORDER BY s.shoot_date DESC;"

                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@st", stageJp)
                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            Dim dk As String = ReadStr(r, 0)
                            Dim shootEv As String = ReadStr(r, 1)
                            Dim devDir As String = ReadStr(r, 2)
                            Dim rawDir As String = ReadStr(r, 3)
                            Dim impDir As String = ReadStr(r, 4)
                            Dim fCnt As Integer = ReadInt(r, 5)
                            Dim impSum As Integer = ReadInt(r, 6)
                            Dim rawSum As Integer = ReadInt(r, 7)
                            Dim devSum As Integer = ReadInt(r, 8)
                            Dim unsentCnt As Integer = ReadInt(r, 9)
                            Dim subEventsRaw As String = ReadStr(r, 10)

                            Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(dk)
                            Dim yrText As String = If(dt.HasValue, dt.Value.Year.ToString() & "年", If(dk.Length >= 4, dk.Substring(0, 4) & "年", ""))
                            Dim prText As String = ""
                            If stage = PhotoStage.Archive Then
                                Dim samplePath As String = If(Not String.IsNullOrWhiteSpace(devDir), devDir, If(Not String.IsNullOrWhiteSpace(impDir), impDir, rawDir))
                                If Not String.IsNullOrWhiteSpace(samplePath) Then
                                    Dim parentDir As String = Path.GetDirectoryName(samplePath)
                                    Dim parentName As String = If(Not String.IsNullOrWhiteSpace(parentDir), Path.GetFileName(parentDir), "")
                                    If System.Text.RegularExpressions.Regex.IsMatch(parentName, "^\d+期$") Then
                                        prText = parentName
                                    End If
                                End If
                                If String.IsNullOrWhiteSpace(prText) AndAlso dt.HasValue Then
                                    prText = ConfigService.GetArchivePeriodLabel(dt.Value.Month, cfg)
                                End If
                            End If

                            Dim evList As New List(Of String)()
                            If Not String.IsNullOrWhiteSpace(shootEv) Then evList.Add(shootEv.Trim())
                            If Not String.IsNullOrWhiteSpace(subEventsRaw) Then
                                For Each evPart In subEventsRaw.Split(","c, StringSplitOptions.RemoveEmptyEntries)
                                    Dim trimmed As String = evPart.Trim()
                                    If Not String.IsNullOrWhiteSpace(trimmed) AndAlso Not evList.Contains(trimmed, StringComparer.OrdinalIgnoreCase) Then
                                        evList.Add(trimmed)
                                    End If
                                Next
                            End If

                            Dim roots As New List(Of String)()
                            If Not String.IsNullOrWhiteSpace(impDir) Then roots.Add("取込")
                            If Not String.IsNullOrWhiteSpace(rawDir) Then roots.Add("RAW")
                            If Not String.IsNullOrWhiteSpace(devDir) Then roots.Add("現像後")

                            result.Add(New StageDateRecord() With {
                                .DateKey = dk,
                                .YearText = yrText,
                                .PeriodText = prText,
                                .Stage = stage,
                                .ImportPath = impDir,
                                .RawPath = rawDir,
                                .DevPath = devDir,
                                .SubFolderCount = fCnt,
                                .TotalFolderCount = fCnt,
                                .ImportPhotoCount = impSum,
                                .RawPhotoCount = rawSum,
                                .DevPhotoCount = devSum,
                                .UnsentFolderCount = unsentCnt,
                                .StatusSummary = If(roots.Count > 0, String.Join(" / ", roots), "DBキャッシュ"),
                                .EventNames = evList,
                                .EventSummary = String.Join(" / ", evList.Take(2)),
                                .LoadedFromDbCache = True
                            })
                        End While
                    End Using
                End Using
            End Using

            Return result
        End Function

        ''' <summary>
        ''' SQLite DB（folders テーブル）に準拠し、MEGAリンク未取得の現像後フォルダ一覧を返します。
        ''' 原則として子フォルダ、孫フォルダが存在する場合は孫フォルダを対象とし、
        ''' MEGA同期ルート配下かつ実ファイルが存在するフォルダのみ抽出します。
        ''' </summary>
        Public Shared Function QueryMissingMegaDevFolders(cfg As AppConfig) As List(Of String)
            Dim result As New List(Of String)()
            If cfg Is Nothing Then Return result
            Dim dbPath As String = ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return result

            Dim allActiveKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim candidates As New List(Of Tuple(Of String, String, String, String))() ' folder_key, dev_path, mega_url, shoot_date

            Try
                Using conn As SqliteConnection = OpenConnection(cfg)
                    Dim sql As String =
                        "SELECT f.folder_key, f.dev_path, f.mega_url, f.shoot_date, COALESCE(s.stage, '') AS stage " &
                        "FROM folders f " &
                        "LEFT JOIN shoots s ON s.shoot_date = f.shoot_date " &
                        "WHERE f.is_missing = 0 " &
                        "ORDER BY CASE COALESCE(s.stage, '') WHEN '作業用' THEN 0 WHEN '作業完了後' THEN 1 ELSE 2 END, " &
                        "         f.shoot_date DESC, f.folder_key ASC;"
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                Dim fKey As String = NormalizeFolderKey(ReadStr(r, 0))
                                Dim devPath As String = ConfigService.NormalizeDirPath(ReadStr(r, 1))
                                Dim megaUrl As String = ReadStr(r, 2).Trim()
                                Dim shootDate As String = ReadStr(r, 3).Trim()
                                If Not String.IsNullOrWhiteSpace(fKey) Then
                                    allActiveKeys.Add(fKey)
                                    candidates.Add(Tuple.Create(fKey, devPath, megaUrl, shootDate))
                                End If
                            End While
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.Write("SqliteDbService", "QueryMissingMegaDevFolders 失敗: " & ex.Message, "WARN")
                Return result
            End Try

            ' 親フォルダ判定（子や孫が DB に存在するキーを抽出）
            Dim parentKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each k In allActiveKeys
                Dim idx As Integer = k.LastIndexOf("\"c)
                While idx > 0
                    Dim pKey As String = k.Substring(0, idx)
                    parentKeys.Add(pKey)
                    idx = pKey.LastIndexOf("\"c)
                End While
            Next

            Dim seenPaths As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each cand In candidates
                Dim fKey As String = cand.Item1
                Dim devPath As String = cand.Item2
                Dim megaUrl As String = cand.Item3

                If Not String.IsNullOrWhiteSpace(megaUrl) Then Continue For
                If String.IsNullOrWhiteSpace(devPath) OrElse Not Directory.Exists(devPath) Then Continue For
                If Not MegaService.IsUnderMegaManagedDevRoot(devPath, cfg) Then Continue For

                ' 原則子フォルダ・孫フォルダがある場合は孫フォルダを対象とする（親フォルダはスキップ）
                Dim hasDbChild As Boolean = parentKeys.Contains(fKey)
                Dim hasDiskSubDir As Boolean = False
                If Not hasDbChild Then
                    Try
                        For Each sd In Directory.GetDirectories(devPath)
                            Dim nm As String = Path.GetFileName(sd)
                            If Not String.IsNullOrWhiteSpace(nm) AndAlso Not nm.StartsWith(".") AndAlso
                               Not String.Equals(nm, "backup", StringComparison.OrdinalIgnoreCase) AndAlso
                               Not String.Equals(nm, "_backup", StringComparison.OrdinalIgnoreCase) Then
                                hasDiskSubDir = True
                                Exit For
                            End If
                        Next
                    Catch
                    End Try
                End If

                If hasDbChild OrElse hasDiskSubDir Then
                    Continue For
                End If

                ' 実ファイル（写真等）が1件以上存在するフォルダのみ対象（空フォルダはスキップ）
                If Not MegaService.HasRealDataFiles(devPath) Then Continue For

                If seenPaths.Add(devPath) Then
                    result.Add(devPath)
                End If
            Next

            Return result
        End Function

        ''' <summary>
        ''' フォルダ・キーについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeFolderKey(relPath As String) As String
            If String.IsNullOrWhiteSpace(relPath) Then Return ""
            Return relPath.Trim().Replace("/"c, "\"c).Trim("\"c)
        End Function

        ''' <summary>
        ''' 相対・Suffix・管理台帳について不要な接頭辞・記号を取り除く。
        ''' </summary>
        Private Shared Function StripRelativeSuffixForLedger(fullPath As String, relPath As String) As String
            Dim fp As String = If(fullPath, "").Trim().TrimEnd("\"c, "/"c)
            If String.IsNullOrWhiteSpace(fp) Then Return ""
            Dim rp As String = NormalizeFolderKey(relPath)
            If Not String.IsNullOrWhiteSpace(rp) Then
                Dim suffix As String = "\" & rp
                If fp.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) Then
                    Return fp.Substring(0, fp.Length - suffix.Length)
                End If
            End If
            Return fp
        End Function

        ''' <summary>
        ''' フォルダパス候補または撮影日から SQLite 台帳上のイベント名・撮影区分をフォールバック検索する。
        ''' </summary>
        Public Shared Function FindSceneForFolderOrDate(cfg As AppConfig,
                                                        candidatePaths As IEnumerable(Of String),
                                                        shootDate As String) As Tuple(Of String, String)
            Dim emptyRes As Tuple(Of String, String) = Tuple.Create("", "")
            Try
                Dim dbPath As String = ResolveDbPath(cfg)
                If String.IsNullOrWhiteSpace(dbPath) OrElse Not File.Exists(dbPath) Then
                    Return emptyRes
                End If

                Dim normPaths As New List(Of String)()
                Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                If candidatePaths IsNot Nothing Then
                    For Each rawPath In candidatePaths
                        If String.IsNullOrWhiteSpace(rawPath) Then Continue For
                        Dim cleaned As String = rawPath.Trim().Trim(""""c).TrimEnd("\"c, "/"c)
                        If Not String.IsNullOrWhiteSpace(cleaned) AndAlso seen.Add(cleaned) Then
                            normPaths.Add(cleaned)
                        End If
                    Next
                End If

                Dim dateKey As String = NormalizeShootDateKey(shootDate)
                If normPaths.Count = 0 AndAlso String.IsNullOrWhiteSpace(dateKey) Then
                    Return emptyRes
                End If

                Using conn As SqliteConnection = OpenConnection(dbPath, readOnlyMode:=True)
                    For Each p In normPaths
                        Using cmd As SqliteCommand = conn.CreateCommand()
                            cmd.CommandText =
                                "SELECT scene_event_name, scene_category " &
                                "FROM folders " &
                                "WHERE (LOWER(RTRIM(dev_path, '\')) = LOWER(@p) " &
                                "    OR LOWER(RTRIM(import_path, '\')) = LOWER(@p) " &
                                "    OR LOWER(RTRIM(raw_path, '\')) = LOWER(@p) " &
                                "    OR LOWER(RTRIM(archive_path, '\')) = LOWER(@p)) " &
                                "  AND TRIM(scene_event_name) <> '' " &
                                "ORDER BY updated_at DESC LIMIT 1;"
                            cmd.Parameters.AddWithValue("@p", p)
                            Using r As SqliteDataReader = cmd.ExecuteReader()
                                If r.Read() Then
                                    Dim ev As String = ReadStr(r, 0).Trim()
                                    Dim cat As String = ReadStr(r, 1).Trim()
                                    If Not String.IsNullOrWhiteSpace(ev) Then
                                        Return Tuple.Create(ev, cat)
                                    End If
                                End If
                            End Using
                        End Using
                    Next

                    If Not String.IsNullOrWhiteSpace(dateKey) Then
                        Using cmd As SqliteCommand = conn.CreateCommand()
                            cmd.CommandText =
                                "SELECT event_name, category " &
                                "FROM shoots " &
                                "WHERE shoot_date = @d AND TRIM(event_name) <> '' " &
                                "LIMIT 1;"
                            cmd.Parameters.AddWithValue("@d", dateKey)
                            Using r As SqliteDataReader = cmd.ExecuteReader()
                                If r.Read() Then
                                    Dim ev As String = ReadStr(r, 0).Trim()
                                    Dim cat As String = ReadStr(r, 1).Trim()
                                    If Not String.IsNullOrWhiteSpace(ev) Then
                                        Return Tuple.Create(ev, cat)
                                    End If
                                End If
                            End Using
                        End Using

                        Using cmd As SqliteCommand = conn.CreateCommand()
                            cmd.CommandText =
                                "SELECT scene_event_name, scene_category " &
                                "FROM folders " &
                                "WHERE shoot_date = @d AND TRIM(scene_event_name) <> '' " &
                                "ORDER BY updated_at DESC LIMIT 1;"
                            cmd.Parameters.AddWithValue("@d", dateKey)
                            Using r As SqliteDataReader = cmd.ExecuteReader()
                                If r.Read() Then
                                    Dim ev As String = ReadStr(r, 0).Trim()
                                    Dim cat As String = ReadStr(r, 1).Trim()
                                    If Not String.IsNullOrWhiteSpace(ev) Then
                                        Return Tuple.Create(ev, cat)
                                    End If
                                End If
                            End Using
                        End Using
                    End If
                End Using
            Catch ex As Exception
                AppLogger.WriteError("SqliteDbService", ex, "FindSceneForFolderOrDate")
            End Try
            Return emptyRes
        End Function

    End Class

End Namespace
