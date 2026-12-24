Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ModelRepository.vb
'   SQLite データベース上の被写体（モデル）マスタ・別名（エイリアス）・撮影履歴の検索・登録・統合・削除を行うリポジトリ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' SQLite モデルマスタ（models）・名寄せ（model_aliases）・モデル別撮影履歴リポジトリ。
    ''' すべての SQL はパラメータ化クエリで実行します。
    ''' </summary>
    Public NotInheritable Class ModelRepository
        ''' <summary>
        ''' 静的ユーティリティクラス ModelRepository の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' モデル一覧（撮影回数・初回/最新撮影日・別名義・衣装サマリー・未送付数付き）を取得します。
        ''' 検索キーワードは標準表示名・Xアカウント・メモに加えて、旧名義・旧Xアカウント（model_aliases）にも横断ヒットします。
        ''' </summary>
        Public Shared Function GetAllModels(cfg As AppConfig, Optional searchKeyword As String = "") As List(Of DbModelRecord)
            Dim list As New List(Of DbModelRecord)()
            If cfg Is Nothing Then Return list
            Dim dbPath As String = SqliteDbService.ResolveDbPath(cfg)
            If Not File.Exists(dbPath) Then Return list

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Dim sql As String =
                    "SELECT " &
                    "  m.id, m.display_name, m.x_handle, m.x_url, m.notes, " &
                    "  m.first_shoot_date, m.last_shoot_date, m.updated_at, " &
                    "  COUNT(DISTINCT f.shoot_date) AS shoot_cnt, " &
                    "  COUNT(DISTINCT fp.folder_id) AS folder_cnt, " &
                    "  COALESCE(SUM(CASE WHEN fp.send_status = '送付済み' THEN 1 ELSE 0 END), 0) AS sent_cnt, " &
                    "  COALESCE(SUM(CASE WHEN fp.id IS NOT NULL AND fp.send_status <> '送付済み' THEN 1 ELSE 0 END), 0) AS unsent_cnt, " &
                    "  COALESCE((SELECT GROUP_CONCAT(DISTINCT CASE " &
                    "     WHEN ma.alias_name <> '' AND ma.alias_x_handle <> '' THEN ma.alias_name || ' (' || ma.alias_x_handle || ')' " &
                    "     WHEN ma.alias_name <> '' THEN ma.alias_name " &
                    "     ELSE ma.alias_x_handle END) FROM model_aliases ma WHERE ma.model_id = m.id), '') AS aliases_summary, " &
                    "  COALESCE(GROUP_CONCAT(DISTINCT CASE WHEN fp.costume_or_char <> '' THEN fp.costume_or_char ELSE NULL END), '') AS costumes_summary, " &
                    "  COALESCE(MIN(CASE WHEN f.shoot_date <> '' THEN f.shoot_date ELSE NULL END), '') AS calc_first, " &
                    "  COALESCE(MAX(CASE WHEN f.shoot_date <> '' THEN f.shoot_date ELSE NULL END), '') AS calc_last " &
                    "FROM models m " &
                    "LEFT JOIN folder_persons fp ON fp.model_id = m.id " &
                    "LEFT JOIN folders f ON f.id = fp.folder_id " &
                    "GROUP BY m.id, m.display_name, m.x_handle, m.x_url, m.notes, m.first_shoot_date, m.last_shoot_date, m.updated_at " &
                    "ORDER BY shoot_cnt DESC, calc_last DESC, m.display_name ASC;"

                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    Dim tokens As String() = If(String.IsNullOrWhiteSpace(searchKeyword),
                                                Array.Empty(Of String)(),
                                                searchKeyword.Trim().Split(New Char() {" "c, "　"c}, StringSplitOptions.RemoveEmptyEntries))

                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            Dim firstDate As String = SqliteDbService.ReadStr(r, 14)
                            If String.IsNullOrWhiteSpace(firstDate) Then firstDate = SqliteDbService.ReadStr(r, 5)
                            Dim lastDate As String = SqliteDbService.ReadStr(r, 15)
                            If String.IsNullOrWhiteSpace(lastDate) Then lastDate = SqliteDbService.ReadStr(r, 6)

                            Dim rec As New DbModelRecord() With {
                                .Id = SqliteDbService.ReadLong(r, 0),
                                .DisplayName = SqliteDbService.ReadStr(r, 1),
                                .XHandle = SqliteDbService.ReadStr(r, 2),
                                .XUrl = SqliteDbService.ReadStr(r, 3),
                                .Notes = SqliteDbService.ReadStr(r, 4),
                                .FirstShootDate = firstDate,
                                .LastShootDate = lastDate,
                                .UpdatedAt = SqliteDbService.ReadStr(r, 7),
                                .ShootCount = SqliteDbService.ReadInt(r, 8),
                                .FolderCount = SqliteDbService.ReadInt(r, 9),
                                .SentCount = SqliteDbService.ReadInt(r, 10),
                                .UnsentCount = SqliteDbService.ReadInt(r, 11),
                                .AliasesSummary = SqliteDbService.ReadStr(r, 12),
                                .CostumesSummary = SqliteDbService.ReadStr(r, 13)
                            }

                            If tokens.Length > 0 Then
                                Dim haystack As String = String.Join(" ", New String() {
                                    rec.DisplayName, rec.XHandle, rec.Notes, rec.AliasesSummary, rec.CostumesSummary
                                })
                                Dim hitAll As Boolean = True
                                For Each tk In tokens
                                    If haystack.IndexOf(tk, StringComparison.OrdinalIgnoreCase) < 0 Then
                                        hitAll = False
                                        Exit For
                                    End If
                                Next
                                If Not hitAll Then Continue While
                            End If

                            list.Add(rec)
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        ''' <summary>
        ''' モデル（被写体）・Idについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetModelById(cfg As AppConfig, modelId As Long) As DbModelRecord
            If cfg Is Nothing OrElse modelId <= 0L Then Return Nothing
            Return GetAllModels(cfg).FirstOrDefault(Function(m) m.Id = modelId)
        End Function

        ''' <summary>
        ''' モデル（被写体）について新規に生成する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function CreateModel(cfg As AppConfig, displayName As String, xHandle As String, notes As String) As Long
            If cfg Is Nothing Then Return 0L
            Dim cleanName As String = PhotoInfoService.CleanModelName(displayName)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(xHandle)
            If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then Return 0L
            Dim disp As String = If(Not String.IsNullOrWhiteSpace(cleanName), cleanName, normX)
            Dim xUrl As String = If(Not String.IsNullOrWhiteSpace(normX), PhotoInfoService.BuildXUrl(normX), "")

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "INSERT INTO models (display_name, x_handle, x_url, notes, first_shoot_date, last_shoot_date, updated_at) " &
                        "VALUES (@nm, @xh, @xu, @nt, '', '', @ua); SELECT last_insert_rowid();"
                    cmd.Parameters.AddWithValue("@nm", disp)
                    cmd.Parameters.AddWithValue("@xh", normX)
                    cmd.Parameters.AddWithValue("@xu", xUrl)
                    cmd.Parameters.AddWithValue("@nt", If(notes, "").Trim())
                    cmd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                    Return Convert.ToInt64(cmd.ExecuteScalar())
                End Using
            End Using
        End Function

        ''' <summary>
        ''' モデルの表示名・Xアカウント・個別メモを更新します。
        ''' recordOldAsAlias=True の場合、変更前の表示名やXアカウントを自動的に model_aliases へ記録します。
        ''' </summary>
        Public Shared Function UpdateModelProfile(cfg As AppConfig,
                                                  modelId As Long,
                                                  newDisplayName As String,
                                                  newXHandle As String,
                                                  newNotes As String,
                                                  Optional recordOldAsAlias As Boolean = True) As Boolean
            If cfg Is Nothing OrElse modelId <= 0L Then Return False
            Dim cleanName As String = PhotoInfoService.CleanModelName(newDisplayName)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(newXHandle)
            If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then Return False
            Dim finalName As String = If(Not String.IsNullOrWhiteSpace(cleanName), cleanName, normX)
            Dim xUrl As String = If(Not String.IsNullOrWhiteSpace(normX), PhotoInfoService.BuildXUrl(normX), "")

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    Dim oldName As String = ""
                    Dim oldX As String = ""
                    Using cmdCur As SqliteCommand = conn.CreateCommand()
                        cmdCur.Transaction = tx
                        cmdCur.CommandText = "SELECT display_name, x_handle FROM models WHERE id = @id;"
                        cmdCur.Parameters.AddWithValue("@id", modelId)
                        Using r As SqliteDataReader = cmdCur.ExecuteReader()
                            If Not r.Read() Then Return False
                            oldName = SqliteDbService.ReadStr(r, 0)
                            oldX = SqliteDbService.ReadStr(r, 1)
                        End Using
                    End Using

                    If recordOldAsAlias Then
                        Dim nameChanged As Boolean = Not String.IsNullOrWhiteSpace(oldName) AndAlso Not String.Equals(oldName, finalName, StringComparison.OrdinalIgnoreCase)
                        Dim xChanged As Boolean = Not String.IsNullOrWhiteSpace(oldX) AndAlso Not String.Equals(oldX, normX, StringComparison.OrdinalIgnoreCase)
                        If nameChanged OrElse xChanged Then
                            InsertAliasInternal(conn, tx, modelId, If(nameChanged, oldName, ""), If(xChanged, oldX, ""))
                        End If
                    End If

                    Using cmdUpd As SqliteCommand = conn.CreateCommand()
                        cmdUpd.Transaction = tx
                        cmdUpd.CommandText =
                            "UPDATE models SET display_name = @nm, x_handle = @xh, x_url = @xu, notes = @nt, updated_at = @ua WHERE id = @id;"
                        cmdUpd.Parameters.AddWithValue("@nm", finalName)
                        cmdUpd.Parameters.AddWithValue("@xh", normX)
                        cmdUpd.Parameters.AddWithValue("@xu", xUrl)
                        cmdUpd.Parameters.AddWithValue("@nt", If(newNotes, "").Trim())
                        cmdUpd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                        cmdUpd.Parameters.AddWithValue("@id", modelId)
                        cmdUpd.ExecuteNonQuery()
                    End Using

                    tx.Commit()
                    Return True
                End Using
            End Using
        End Function

        ''' <summary>
        ''' モデル（被写体）・別名一覧について対象の値または情報を取得する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function GetModelAliases(cfg As AppConfig, modelId As Long) As List(Of DbModelAliasRecord)
            Dim list As New List(Of DbModelAliasRecord)()
            If cfg Is Nothing OrElse modelId <= 0L Then Return list

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText = "SELECT id, model_id, alias_name, alias_x_handle, created_at FROM model_aliases WHERE model_id = @mid ORDER BY id DESC;"
                    cmd.Parameters.AddWithValue("@mid", modelId)
                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            list.Add(New DbModelAliasRecord() With {
                                .Id = SqliteDbService.ReadLong(r, 0),
                                .ModelId = SqliteDbService.ReadLong(r, 1),
                                .AliasName = SqliteDbService.ReadStr(r, 2),
                                .AliasXHandle = SqliteDbService.ReadStr(r, 3),
                                .CreatedAt = SqliteDbService.ReadStr(r, 4)
                            })
                        End While
                    End Using
                End Using
            End Using
            Return list
        End Function

        ''' <summary>
        ''' 別名について項目を追加する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function AddAlias(cfg As AppConfig, modelId As Long, aliasName As String, aliasXHandle As String) As Long
            If cfg Is Nothing OrElse modelId <= 0L Then Return 0L
            Dim cleanName As String = PhotoInfoService.CleanModelName(aliasName)
            Dim normX As String = PhotoInfoService.NormalizeXAccount(aliasXHandle)
            If String.IsNullOrWhiteSpace(cleanName) AndAlso String.IsNullOrWhiteSpace(normX) Then Return 0L

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    Dim newId As Long = InsertAliasInternal(conn, tx, modelId, cleanName, normX)
                    tx.Commit()
                    Return newId
                End Using
            End Using
        End Function

        ''' <summary>
        ''' 別名についてデータを挿入する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Function InsertAliasInternal(conn As SqliteConnection, tx As SqliteTransaction, modelId As Long, aliasName As String, aliasXHandle As String) As Long
            Dim nm As String = If(aliasName, "").Trim()
            Dim xh As String = If(aliasXHandle, "").Trim()
            If String.IsNullOrWhiteSpace(nm) AndAlso String.IsNullOrWhiteSpace(xh) Then Return 0L

            ' 重複登録防止
            Using cmdChk As SqliteCommand = conn.CreateCommand()
                cmdChk.Transaction = tx
                cmdChk.CommandText = "SELECT id FROM model_aliases WHERE model_id = @mid AND LOWER(alias_name) = LOWER(@nm) AND LOWER(alias_x_handle) = LOWER(@xh) LIMIT 1;"
                cmdChk.Parameters.AddWithValue("@mid", modelId)
                cmdChk.Parameters.AddWithValue("@nm", nm)
                cmdChk.Parameters.AddWithValue("@xh", xh)
                Dim existing As Object = cmdChk.ExecuteScalar()
                If existing IsNot Nothing AndAlso existing IsNot DBNull.Value Then
                    Return Convert.ToInt64(existing)
                End If
            End Using

            Using cmdIns As SqliteCommand = conn.CreateCommand()
                cmdIns.Transaction = tx
                cmdIns.CommandText =
                    "INSERT INTO model_aliases (model_id, alias_name, alias_x_handle, created_at) " &
                    "VALUES (@mid, @nm, @xh, @ca); SELECT last_insert_rowid();"
                cmdIns.Parameters.AddWithValue("@mid", modelId)
                cmdIns.Parameters.AddWithValue("@nm", nm)
                cmdIns.Parameters.AddWithValue("@xh", xh)
                cmdIns.Parameters.AddWithValue("@ca", SqliteDbService.NowIso())
                Return Convert.ToInt64(cmdIns.ExecuteScalar())
            End Using
        End Function

        ''' <summary>
        ''' 別名について対象を削除する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function DeleteAlias(cfg As AppConfig, aliasId As Long) As Boolean
            If cfg Is Nothing OrElse aliasId <= 0L Then Return False
            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText = "DELETE FROM model_aliases WHERE id = @id;"
                    cmd.Parameters.AddWithValue("@id", aliasId)
                    Return cmd.ExecuteNonQuery() > 0
                End Using
            End Using
        End Function

        ''' <summary>
        ''' 名寄せ統合: sourceModelId の全撮影履歴・送付履歴・エイリアスを targetModelId へ安全に統合し、
        ''' 統合元の表示名・Xアカウントをエイリアス登録したうえで統合元レコードを削除します。
        ''' </summary>
        Public Shared Function MergeModels(cfg As AppConfig, targetModelId As Long, sourceModelId As Long) As Boolean
            If cfg Is Nothing OrElse targetModelId <= 0L OrElse sourceModelId <= 0L OrElse targetModelId = sourceModelId Then
                Return False
            End If

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                ' DB更新の整合性を保つためトランザクションを開始する
                Using tx As SqliteTransaction = conn.BeginTransaction()
                    Dim srcName As String = ""
                    Dim srcX As String = ""
                    Dim srcNotes As String = ""
                    Using cmdSrc As SqliteCommand = conn.CreateCommand()
                        cmdSrc.Transaction = tx
                        cmdSrc.CommandText = "SELECT display_name, x_handle, notes FROM models WHERE id = @sid;"
                        cmdSrc.Parameters.AddWithValue("@sid", sourceModelId)
                        Using r As SqliteDataReader = cmdSrc.ExecuteReader()
                            If Not r.Read() Then Return False
                            srcName = SqliteDbService.ReadStr(r, 0)
                            srcX = SqliteDbService.ReadStr(r, 1)
                            srcNotes = SqliteDbService.ReadStr(r, 2)
                        End Using
                    End Using

                    Dim tgtName As String = ""
                    Dim tgtX As String = ""
                    Dim tgtNotes As String = ""
                    Using cmdTgt As SqliteCommand = conn.CreateCommand()
                        cmdTgt.Transaction = tx
                        cmdTgt.CommandText = "SELECT display_name, x_handle, notes FROM models WHERE id = @tid;"
                        cmdTgt.Parameters.AddWithValue("@tid", targetModelId)
                        Using r As SqliteDataReader = cmdTgt.ExecuteReader()
                            If Not r.Read() Then Return False
                            tgtName = SqliteDbService.ReadStr(r, 0)
                            tgtX = SqliteDbService.ReadStr(r, 1)
                            tgtNotes = SqliteDbService.ReadStr(r, 2)
                        End Using
                    End Using

                    ' 1) folder_persons と delivery_logs を統合先へ付け替え
                    Using cmdFp As SqliteCommand = conn.CreateCommand()
                        cmdFp.Transaction = tx
                        cmdFp.CommandText = "UPDATE folder_persons SET model_id = @tid WHERE model_id = @sid;"
                        cmdFp.Parameters.AddWithValue("@tid", targetModelId)
                        cmdFp.Parameters.AddWithValue("@sid", sourceModelId)
                        cmdFp.ExecuteNonQuery()
                    End Using

                    Using cmdDl As SqliteCommand = conn.CreateCommand()
                        cmdDl.Transaction = tx
                        cmdDl.CommandText = "UPDATE delivery_logs SET model_id = @tid WHERE model_id = @sid;"
                        cmdDl.Parameters.AddWithValue("@tid", targetModelId)
                        cmdDl.Parameters.AddWithValue("@sid", sourceModelId)
                        cmdDl.ExecuteNonQuery()
                    End Using

                    ' 2) 既存の統合元エイリアスも統合先へ付け替え
                    Using cmdAl As SqliteCommand = conn.CreateCommand()
                        cmdAl.Transaction = tx
                        cmdAl.CommandText = "UPDATE model_aliases SET model_id = @tid WHERE model_id = @sid;"
                        cmdAl.Parameters.AddWithValue("@tid", targetModelId)
                        cmdAl.Parameters.AddWithValue("@sid", sourceModelId)
                        cmdAl.ExecuteNonQuery()
                    End Using

                    ' 3) 統合元の名前・Xアカウントを統合先のエイリアスへ登録
                    Dim aliasNm As String = If(Not String.Equals(srcName, tgtName, StringComparison.OrdinalIgnoreCase), srcName, "")
                    Dim aliasX As String = If(Not String.Equals(srcX, tgtX, StringComparison.OrdinalIgnoreCase), srcX, "")
                    If Not String.IsNullOrWhiteSpace(aliasNm) OrElse Not String.IsNullOrWhiteSpace(aliasX) Then
                        InsertAliasInternal(conn, tx, targetModelId, aliasNm, aliasX)
                    End If

                    ' 4) メモと空Xアカウントを統合先へ安全マージ
                    Dim mergedNotes As String = tgtNotes
                    If Not String.IsNullOrWhiteSpace(srcNotes) Then
                        If String.IsNullOrWhiteSpace(mergedNotes) Then
                            mergedNotes = srcNotes
                        ElseIf mergedNotes.IndexOf(srcNotes, StringComparison.OrdinalIgnoreCase) < 0 Then
                            mergedNotes = mergedNotes & ControlChars.CrLf & srcNotes
                        End If
                    End If
                    Dim finalX As String = If(Not String.IsNullOrWhiteSpace(tgtX), tgtX, srcX)
                    Dim finalXUrl As String = If(Not String.IsNullOrWhiteSpace(finalX), PhotoInfoService.BuildXUrl(finalX), "")

                    Using cmdUpdTgt As SqliteCommand = conn.CreateCommand()
                        cmdUpdTgt.Transaction = tx
                        cmdUpdTgt.CommandText = "UPDATE models SET x_handle = @xh, x_url = @xu, notes = @nt, updated_at = @ua WHERE id = @tid;"
                        cmdUpdTgt.Parameters.AddWithValue("@xh", finalX)
                        cmdUpdTgt.Parameters.AddWithValue("@xu", finalXUrl)
                        cmdUpdTgt.Parameters.AddWithValue("@nt", mergedNotes)
                        cmdUpdTgt.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                        cmdUpdTgt.Parameters.AddWithValue("@tid", targetModelId)
                        cmdUpdTgt.ExecuteNonQuery()
                    End Using

                    ' 5) 統合元のモデル行を削除し、初回/最新撮影日キャッシュを再計算
                    Using cmdDel As SqliteCommand = conn.CreateCommand()
                        cmdDel.Transaction = tx
                        cmdDel.CommandText = "DELETE FROM models WHERE id = @sid;"
                        cmdDel.Parameters.AddWithValue("@sid", sourceModelId)
                        cmdDel.ExecuteNonQuery()
                    End Using

                    RecalculateModelShootDateCache(conn, tx, targetModelId)
                    tx.Commit()
                    AppLogger.Write("ModelRepository", String.Format("モデル名寄せ統合完了: {0}({1}) → {2}({3})", srcName, sourceModelId, tgtName, targetModelId), "INFO")
                    Return True
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Recalculate・モデル（被写体）・Shoot・撮影日・キャッシュに関する処理を実行する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Sub RecalculateModelShootDateCache(conn As SqliteConnection, tx As SqliteTransaction, modelId As Long)
            Using cmd As SqliteCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "UPDATE models SET " &
                    "  first_shoot_date = COALESCE((SELECT MIN(f.shoot_date) FROM folder_persons fp JOIN folders f ON f.id = fp.folder_id WHERE fp.model_id = @mid AND f.shoot_date <> ''), ''), " &
                    "  last_shoot_date  = COALESCE((SELECT MAX(f.shoot_date) FROM folder_persons fp JOIN folders f ON f.id = fp.folder_id WHERE fp.model_id = @mid AND f.shoot_date <> ''), ''), " &
                    "  updated_at = @ua " &
                    "WHERE id = @mid;"
                cmd.Parameters.AddWithValue("@mid", modelId)
                cmd.Parameters.AddWithValue("@ua", SqliteDbService.NowIso())
                cmd.ExecuteNonQuery()
            End Using
        End Sub

        ''' <summary>
        ''' 指定モデル（名寄せ済み全旧名義含む）の過去撮影・衣装履歴を最新日付順で取得します。
        ''' </summary>
        Public Shared Function GetModelHistory(cfg As AppConfig, modelId As Long) As List(Of DbModelHistoryItem)
            Dim list As New List(Of DbModelHistoryItem)()
            If cfg Is Nothing OrElse modelId <= 0L Then Return list

            Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg)
                Using cmd As SqliteCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT " &
                        "  f.id, f.shoot_date, f.folder_key, " &
                        "  CASE WHEN f.scene_category <> '' THEN f.scene_category ELSE COALESCE(s.category, '') END AS cat, " &
                        "  CASE WHEN f.scene_event_name <> '' THEN f.scene_event_name ELSE COALESCE(s.event_name, '') END AS ev, " &
                        "  fp.name_snapshot, fp.x_handle_snapshot, fp.costume_or_char, " &
                        "  fp.send_status, fp.sent_at, fp.sent_via, " &
                        "  f.mega_url, f.giga_url, f.dev_path, f.import_path, f.raw_path, " &
                        "  f.import_photo_count, f.raw_photo_count, f.dev_photo_count, f.is_missing, " &
                        "  CASE WHEN fp.note <> '' THEN fp.note ELSE f.memo END AS eff_note " &
                        "FROM folder_persons fp " &
                        "INNER JOIN folders f ON f.id = fp.folder_id " &
                        "LEFT JOIN shoots s ON s.shoot_date = f.shoot_date " &
                        "WHERE fp.model_id = @mid " &
                        "ORDER BY f.shoot_date DESC, f.folder_key ASC;"
                    cmd.Parameters.AddWithValue("@mid", modelId)
                    Using r As SqliteDataReader = cmd.ExecuteReader()
                        While r.Read()
                            list.Add(New DbModelHistoryItem() With {
                                .FolderId = SqliteDbService.ReadLong(r, 0),
                                .ShootDate = SqliteDbService.ReadStr(r, 1),
                                .FolderKey = SqliteDbService.ReadStr(r, 2),
                                .Category = SqliteDbService.ReadStr(r, 3),
                                .EventName = SqliteDbService.ReadStr(r, 4),
                                .NameSnapshot = SqliteDbService.ReadStr(r, 5),
                                .XHandleSnapshot = SqliteDbService.ReadStr(r, 6),
                                .CostumeOrChar = SqliteDbService.ReadStr(r, 7),
                                .SendStatus = SqliteDbService.ReadStr(r, 8),
                                .SentAt = SqliteDbService.ReadStr(r, 9),
                                .SentVia = SqliteDbService.ReadStr(r, 10),
                                .MegaUrl = SqliteDbService.ReadStr(r, 11),
                                .GigaUrl = SqliteDbService.ReadStr(r, 12),
                                .DevPath = SqliteDbService.ReadStr(r, 13),
                                .ImportPath = SqliteDbService.ReadStr(r, 14),
                                .RawPath = SqliteDbService.ReadStr(r, 15),
                                .ImportPhotoCount = SqliteDbService.ReadInt(r, 16),
                                .RawPhotoCount = SqliteDbService.ReadInt(r, 17),
                                .DevPhotoCount = SqliteDbService.ReadInt(r, 18),
                                .IsMissing = (SqliteDbService.ReadInt(r, 19) <> 0),
                                .Note = SqliteDbService.ReadStr(r, 20)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

    End Class

End Namespace
