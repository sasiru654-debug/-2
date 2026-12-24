Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 DeliveryLogRepository.vb
'   SQLite データベース上の送付履歴ログ（ギガファイル便・Picolin・MEGA・X DM等）の登録・参照・集計を行うリポジトリ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' SQLite 送付履歴ログ（delivery_logs）の自動記録・参照リポジトリ。
    ''' ギガファイル便送信完了時およびメッセージ作成コピー時に URL・パスワード・期限・日時を自動追記します。
    ''' </summary>
    Public NotInheritable Class DeliveryLogRepository
        ''' <summary>
        ''' 静的ユーティリティクラス DeliveryLogRepository の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 指定フォルダの送付イベントを delivery_logs へ記録します。
        ''' フォルダが未登録の場合は自動登録し、対象モデル（宛先指定またはフォルダ内全被写体）と紐づけます。
        ''' </summary>
        Public Shared Function RecordDelivery(cfg As AppConfig,
                                              targetFolder As String,
                                              channel As String,
                                              url As String,
                                              Optional password As String = "",
                                              Optional expiryText As String = "",
                                              Optional memo As String = "",
                                              Optional recipientName As String = "",
                                              Optional recipientX As String = "") As Integer
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(targetFolder) Then Return 0
            Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(targetFolder, cfg)
            Dim folderKey As String = SqliteDbService.NormalizeFolderKey(pair.RelativePath)
            If String.IsNullOrWhiteSpace(folderKey) Then Return 0

            Try
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                    Dim folderId As Long = 0L
                    Using cmdFind As SqliteCommand = conn.CreateCommand()
                        cmdFind.CommandText = "SELECT id FROM folders WHERE LOWER(folder_key) = LOWER(@fk) LIMIT 1;"
                        cmdFind.Parameters.AddWithValue("@fk", folderKey)
                        Dim obj As Object = cmdFind.ExecuteScalar()
                        If obj IsNot Nothing AndAlso obj IsNot DBNull.Value Then
                            folderId = Convert.ToInt64(obj)
                        End If
                    End Using

                    If folderId <= 0L Then
                        Dim doc As PhotoInfoDocument = If(Directory.Exists(targetFolder), PhotoInfoService.Read(targetFolder), New PhotoInfoDocument())
                        folderId = SqliteDbService.UpsertPhotoInfoToDb(doc, pair, cfg)
                    End If
                    If folderId <= 0L Then Return 0

                    Dim modelIds As New List(Of Long?)()
                    Dim nowStr As String = SqliteDbService.NowIso()

                    ' DB更新の整合性を保つためトランザクションを開始する
                    Using tx As SqliteTransaction = conn.BeginTransaction()
                        ' 宛先が明示されていれば該当モデルを優先解決
                        If Not String.IsNullOrWhiteSpace(recipientName) OrElse Not String.IsNullOrWhiteSpace(recipientX) Then
                            Dim explicitMid As Long? = SqliteDbService.FindOrCreateModel(conn, tx, recipientName, recipientX, pair.DateFolderName)
                            If explicitMid.HasValue Then
                                modelIds.Add(explicitMid)
                            End If
                        End If

                        ' 宛先未指定時はフォルダ配下の被写体モデルすべてへ記録
                        If modelIds.Count = 0 Then
                            Using cmdM As SqliteCommand = conn.CreateCommand()
                                cmdM.Transaction = tx
                                cmdM.CommandText = "SELECT DISTINCT model_id FROM folder_persons WHERE folder_id = @fid AND model_id IS NOT NULL;"
                                cmdM.Parameters.AddWithValue("@fid", folderId)
                                Using r As SqliteDataReader = cmdM.ExecuteReader()
                                    While r.Read()
                                        modelIds.Add(SqliteDbService.ReadLong(r, 0))
                                    End While
                                End Using
                            End Using
                        End If

                        If modelIds.Count = 0 Then
                            modelIds.Add(Nothing)
                        End If

                        Dim inserted As Integer = 0
                        For Each modelIdItem In modelIds
                            Using cmdIns As SqliteCommand = conn.CreateCommand()
                                cmdIns.Transaction = tx
                                cmdIns.CommandText =
                                    "INSERT INTO delivery_logs (folder_id, model_id, channel, url, password, expiry_text, sent_at, memo) " &
                                    "VALUES (@fid, @mid, @ch, @url, @pw, @exp, @sat, @memo);"
                                cmdIns.Parameters.AddWithValue("@fid", folderId)
                                cmdIns.Parameters.AddWithValue("@mid", If(modelIdItem.HasValue, CObj(modelIdItem.Value), CObj(DBNull.Value)))
                                cmdIns.Parameters.AddWithValue("@ch", If(channel, "").Trim())
                                cmdIns.Parameters.AddWithValue("@url", If(url, "").Trim())
                                cmdIns.Parameters.AddWithValue("@pw", If(password, "").Trim())
                                cmdIns.Parameters.AddWithValue("@exp", If(expiryText, "").Trim())
                                cmdIns.Parameters.AddWithValue("@sat", nowStr)
                                cmdIns.Parameters.AddWithValue("@memo", If(memo, "").Trim())
                                cmdIns.ExecuteNonQuery()
                                inserted += 1
                            End Using
                        Next

                        ' folder_persons の最終送付日時・送付経路も更新
                        Using cmdUpdFp As SqliteCommand = conn.CreateCommand()
                            cmdUpdFp.Transaction = tx
                            cmdUpdFp.CommandText = "UPDATE folder_persons SET sent_at = @sat, sent_via = CASE WHEN @ch <> '' THEN @ch ELSE sent_via END WHERE folder_id = @fid;"
                            cmdUpdFp.Parameters.AddWithValue("@sat", nowStr)
                            cmdUpdFp.Parameters.AddWithValue("@ch", If(channel, "").Trim())
                            cmdUpdFp.Parameters.AddWithValue("@fid", folderId)
                            cmdUpdFp.ExecuteNonQuery()
                        End Using

                        tx.Commit()
                        Return inserted
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("DeliveryLogRepository", ex, "RecordDelivery")
                Return 0
            End Try
        End Function

        ''' <summary>
        ''' 送付履歴・Logsについて対象の値または情報を取得する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function GetDeliveryLogs(cfg As AppConfig,
                                               Optional modelId As Long = 0L,
                                               Optional folderId As Long = 0L,
                                               Optional limit As Integer = 300) As List(Of DbDeliveryLogRecord)
            Dim list As New List(Of DbDeliveryLogRecord)()
            If cfg Is Nothing Then Return list
            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return list

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Dim sql As New StringBuilder()
                sql.AppendLine("SELECT")
                sql.AppendLine("  dl.id, dl.folder_id, COALESCE(dl.model_id, 0),")
                sql.AppendLine("  COALESCE(f.shoot_date, ''), COALESCE(f.folder_key, ''),")
                sql.AppendLine("  CASE WHEN COALESCE(f.scene_event_name, '') <> '' THEN f.scene_event_name ELSE COALESCE(s.event_name, '') END,")
                sql.AppendLine("  COALESCE(m.display_name, ''),")
                sql.AppendLine("  dl.channel, dl.url, dl.password, dl.expiry_text, dl.sent_at, dl.memo")
                sql.AppendLine("FROM delivery_logs dl")
                sql.AppendLine("LEFT JOIN folders f ON f.id = dl.folder_id")
                sql.AppendLine("LEFT JOIN shoots s ON s.shoot_date = f.shoot_date")
                sql.AppendLine("LEFT JOIN models m ON m.id = dl.model_id")
                sql.AppendLine("WHERE 1 = 1")

                Using cmd As SqliteCommand = conn.CreateCommand()
                    If modelId > 0L Then
                        sql.AppendLine("  AND dl.model_id = @mid")
                        cmd.Parameters.AddWithValue("@mid", modelId)
                    End If
                    If folderId > 0L Then
                        sql.AppendLine("  AND dl.folder_id = @fid")
                        cmd.Parameters.AddWithValue("@fid", folderId)
                    End If
                    sql.AppendLine("ORDER BY dl.sent_at DESC, dl.id DESC")
                    sql.AppendLine("LIMIT @lim;")
                    cmd.Parameters.AddWithValue("@lim", Math.Max(1, limit))
                    cmd.CommandText = sql.ToString()

                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            list.Add(New DbDeliveryLogRecord() With {
                                .Id = SqliteDbService.ReadLong(r, 0),
                                .FolderId = SqliteDbService.ReadLong(r, 1),
                                .ModelId = SqliteDbService.ReadLong(r, 2),
                                .ShootDate = SqliteDbService.ReadStr(r, 3),
                                .FolderKey = SqliteDbService.ReadStr(r, 4),
                                .EventName = SqliteDbService.ReadStr(r, 5),
                                .ModelName = SqliteDbService.ReadStr(r, 6),
                                .Channel = SqliteDbService.ReadStr(r, 7),
                                .Url = SqliteDbService.ReadStr(r, 8),
                                .Password = SqliteDbService.ReadStr(r, 9),
                                .ExpiryText = SqliteDbService.ReadStr(r, 10),
                                .SentAt = SqliteDbService.ReadStr(r, 11),
                                .Memo = SqliteDbService.ReadStr(r, 12)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

    End Class

End Namespace
