Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SqliteBackupService.vb
'   SQLite データベースのオンラインバックアップ作成・世代管理・復元（リストア）を担うバックアップサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' SQLite Online Backup API を用いた 1日1回自動バックアップ（直近7世代保持）・手動バックアップ・整合性検証付き復元サービス。
    ''' </summary>
    Public NotInheritable Class SqliteBackupService
        ''' <summary>
        ''' 静的ユーティリティクラス SqliteBackupService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const DefaultRetentionGenerations As Integer = 7
        Private Shared ReadOnly SqliteHeaderBytes As Byte() = Encoding.ASCII.GetBytes("SQLite format 3" & ControlChars.NullChar)

        ''' <summary>
        ''' アプリ起動時に 1日1回自動バックアップ（data\db_backups\phototools_YYYYMMDD.db）を作成し、直近7世代のみ保持します。
        ''' </summary>
        Public Shared Function EnsureDailyBackup(cfg As AppConfig, Optional retentionGenerations As Integer = DefaultRetentionGenerations) As DbBackupResult
            Dim res As New DbBackupResult()
            If cfg Is Nothing Then
                res.ErrorMessage = "設定が未初期化です。"
                Return res
            End If

            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then
                res.SkippedAlreadyExists = True
                res.Success = True
                Return res
            End If

            Dim backupDir As String = cfg.DbBackupDir
            Dim todayName As String = String.Format("phototools_{0:yyyyMMdd}.db", DateTime.Now)
            Dim todayPath As String = Path.Combine(backupDir, todayName)

            If File.Exists(todayPath) Then
                res.Success = True
                res.SkippedAlreadyExists = True
                res.BackupFilePath = todayPath
                Return res
            End If

            Return ExecuteOnlineBackup(dbPath, backupDir, todayName, retentionGenerations)
        End Function

        ''' <summary>
        ''' 任意のタイミングでの手動バックアップ（タイムスタンプ付き）を実行します。
        ''' </summary>
        Public Shared Function CreateManualBackup(cfg As AppConfig, Optional retentionGenerations As Integer = DefaultRetentionGenerations) As DbBackupResult
            Dim res As New DbBackupResult()
            If cfg Is Nothing Then
                res.ErrorMessage = "設定が未初期化です。"
                Return res
            End If

            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then
                SqliteDbService.EnsureDatabaseReady(dbPath)
            End If

            Dim fileName As String = String.Format("phototools_{0:yyyyMMdd_HHmmss}.db", DateTime.Now)
            Return ExecuteOnlineBackup(dbPath, cfg.DbBackupDir, fileName, retentionGenerations)
        End Function

        ''' <summary>
        ''' オンライン照合・バックアップについてメイン処理を実行する（SQLite DB へアクセス・エラー時はログ記録）。
        ''' </summary>
        Private Shared Function ExecuteOnlineBackup(sourceDbPath As String, backupDir As String, fileName As String, retentionGenerations As Integer) As DbBackupResult
            Dim res As New DbBackupResult()
            Try
                If Not Directory.Exists(backupDir) Then
                    Directory.CreateDirectory(backupDir)
                End If

                Dim destPath As String = Path.Combine(backupDir, fileName)
                Dim tempPath As String = destPath & ".tmp_" & Guid.NewGuid().ToString("N")

                Using srcConn As SqliteConnection = SqliteDbService.OpenConnection(sourceDbPath, readOnlyMode:=False)
                    Using dstConn As New SqliteConnection(SqliteDbService.BuildConnectionString(tempPath, readOnlyMode:=False))
                        dstConn.Open()
                        srcConn.BackupDatabase(dstConn)
                    End Using
                End Using

                SqliteConnection.ClearAllPools()

                If File.Exists(destPath) Then
                    File.Delete(destPath)
                End If
                File.Move(tempPath, destPath)

                res.DeletedOldCount = PruneOldBackups(backupDir, Math.Max(1, retentionGenerations))
                res.BackupFilePath = destPath
                res.Success = True
                AppLogger.Write("SqliteBackupService", String.Format("DBバックアップ作成完了: {0} (旧世代削除={1}件)", destPath, res.DeletedOldCount), "INFO")
            Catch ex As Exception
                res.Success = False
                res.ErrorMessage = ex.Message
                AppLogger.WriteError("SqliteBackupService", ex, "ExecuteOnlineBackup")
            End Try
            Return res
        End Function

        ''' <summary>
        ''' Prune・古い・Backupsに関する処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function PruneOldBackups(backupDir As String, keepGenerations As Integer) As Integer
            If String.IsNullOrWhiteSpace(backupDir) OrElse Not Directory.Exists(backupDir) Then Return 0
            Dim deleted As Integer = 0
            Try
                Dim files As List(Of FileInfo) = Directory.EnumerateFiles(backupDir, "phototools_*.db", SearchOption.TopDirectoryOnly).
                    Select(Function(p) New FileInfo(p)).
                    OrderByDescending(Function(fi) fi.LastWriteTimeUtc).
                    ThenByDescending(Function(fi) fi.Name, StringComparer.OrdinalIgnoreCase).
                    ToList()

                For i As Integer = keepGenerations To files.Count - 1
                    Try
                        files(i).Delete()
                        deleted += 1
                    Catch
                    End Try
                Next
            Catch ex As Exception
                AppLogger.WriteError("SqliteBackupService", ex, "PruneOldBackups")
            End Try
            Return deleted
        End Function

        ''' <summary>
        ''' 一覧・バックアップ・ファイル群に関する処理を実行する。
        ''' </summary>
        Public Shared Function ListBackupFiles(cfg As AppConfig) As List(Of String)
            Dim list As New List(Of String)()
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.DbBackupDir) OrElse Not Directory.Exists(cfg.DbBackupDir) Then
                Return list
            End If
            Try
                list = Directory.EnumerateFiles(cfg.DbBackupDir, "phototools_*.db", SearchOption.TopDirectoryOnly).
                    OrderByDescending(Function(p) File.GetLastWriteTimeUtc(p)).
                    ThenByDescending(Function(p) Path.GetFileName(p), StringComparer.OrdinalIgnoreCase).
                    ToList()
            Catch
            End Try
            Return list
        End Function

        ''' <summary>
        ''' バックアップファイルが有効な SQLite DB であり、PRAGMA integrity_check = ok を満たすか検証します。
        ''' </summary>
        Public Shared Function VerifySqliteFileIntegrity(candidatePath As String, ByRef errorReason As String) As Boolean
            errorReason = ""
            If String.IsNullOrWhiteSpace(candidatePath) OrElse Not File.Exists(candidatePath) Then
                errorReason = "復元対象ファイルが見つかりません。"
                Return False
            End If

            Try
                Dim fi As New FileInfo(candidatePath)
                If fi.Length < SqliteHeaderBytes.Length Then
                    errorReason = "ファイルサイズが小さすぎます（有効なSQLiteファイルではありません）。"
                    Return False
                End If

                Dim header(SqliteHeaderBytes.Length - 1) As Byte
                Using fs As New FileStream(candidatePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
                    Dim readLen As Integer = fs.Read(header, 0, header.Length)
                    If readLen < SqliteHeaderBytes.Length Then
                        errorReason = "SQLiteヘッダーの読み取りに失敗しました。"
                        Return False
                    End If
                End Using

                For i As Integer = 0 To SqliteHeaderBytes.Length - 1
                    If header(i) <> SqliteHeaderBytes(i) Then
                        errorReason = "有効な SQLite 3 データベースファイルではありません。"
                        Return False
                    End If
                Next

                Using conn As New SqliteConnection(SqliteDbService.BuildConnectionString(candidatePath, readOnlyMode:=True))
                    conn.Open()
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText = "PRAGMA integrity_check;"
                        Dim checkRes As String = Convert.ToString(cmd.ExecuteScalar())
                        If Not String.Equals(If(checkRes, "").Trim(), "ok", StringComparison.OrdinalIgnoreCase) Then
                            errorReason = "SQLite 整合性チェックに失敗しました: " & checkRes
                            Return False
                        End If
                    End Using
                End Using
                Return True
            Catch ex As Exception
                errorReason = "SQLite 検証エラー: " & ex.Message
                Return False
            Finally
                SqliteConnection.ClearAllPools()
            End Try
        End Function

        ''' <summary>
        ''' 復元前に現在の DB を安全退避したうえで、検証済みバックアップファイルから復元します。
        ''' </summary>
        Public Shared Function RestoreFromBackup(cfg As AppConfig, backupFilePath As String) As DbBackupResult
            Dim res As New DbBackupResult()
            If cfg Is Nothing Then
                res.ErrorMessage = "設定が未初期化です。"
                Return res
            End If

            Dim errMsg As String = ""
            If Not VerifySqliteFileIntegrity(backupFilePath, errMsg) Then
                res.Success = False
                res.ErrorMessage = errMsg
                Return res
            End If

            Dim liveDbPath As String = SqliteDbService.ResolveDbPath(cfg)
            Try
                ' 1) 復元前の現行DBを安全バックアップとして退避
                If File.Exists(liveDbPath) Then
                    Dim safetyName As String = String.Format("phototools_pre_restore_{0:yyyyMMdd_HHmmss}.db", DateTime.Now)
                    ExecuteOnlineBackup(liveDbPath, cfg.DbBackupDir, safetyName, retentionGenerations:=14)
                End If

                ' 2) 接続プールを完全解放し、WAL/SHM 残骸も含めて安全に置換
                SqliteConnection.ClearAllPools()
                SqliteDbService.InvalidateInitCache(liveDbPath)

                Dim liveDir As String = Path.GetDirectoryName(liveDbPath)
                If Not String.IsNullOrWhiteSpace(liveDir) AndAlso Not Directory.Exists(liveDir) Then
                    Directory.CreateDirectory(liveDir)
                End If

                For Each sidecar In New String() {liveDbPath & "-wal", liveDbPath & "-shm"}
                    If File.Exists(sidecar) Then
                        Try
                            File.Delete(sidecar)
                        Catch
                        End Try
                    End If
                Next

                File.Copy(backupFilePath, liveDbPath, overwrite:=True)
                SqliteDbService.EnsureDatabaseReady(liveDbPath)

                res.Success = True
                res.BackupFilePath = backupFilePath
                AppLogger.Write("SqliteBackupService", "DBバックアップから復元完了: " & backupFilePath, "INFO")
            Catch ex As Exception
                res.Success = False
                res.ErrorMessage = ex.Message
                AppLogger.WriteError("SqliteBackupService", ex, "RestoreFromBackup")
            End Try
            Return res
        End Function

    End Class

End Namespace
