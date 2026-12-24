Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 HybridSyncService.vb
'   フォルダ内のテキストファイル（写真情報.txt 等）と SQLite データベース間の双方向ハイブリッド同期（変更差分反映・自動補完）を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' SQLite を正データとしつつ 写真情報.txt へのハイブリッド書込および Excel 台帳へのバックグラウンド自動同期を行うサービス。
    ''' 保存時は SQLite のみ即時コミットして操作レスポンスを最速化し、重い Excel 台帳（＋閲覧用コピー）の書込は
    ''' デバウンス統合（連続保存を1回に集約）＋排他制御付きでバックグラウンド実行します。
    ''' Excel ファイルが他プロセスで開かれてロック中の場合でも SQLite 保存は即座に完了し、
    ''' 保留フラグ（excel_sync_pending）を維持して次回保存時・起動時・終了時または手動再同期で確実に追従させます。
    ''' </summary>
    Public NotInheritable Class HybridSyncService
        ''' <summary>
        ''' 静的ユーティリティクラス HybridSyncService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const DefaultBackgroundExcelDelayMs As Integer = 5000

        Private Shared ReadOnly _excelWriteGate As New SemaphoreSlim(1, 1)
        Private Shared ReadOnly _bgSyncLock As New Object()
        Private Shared _bgSyncTimer As System.Threading.Timer = Nothing
        Private Shared _latestPendingCfg As AppConfig = Nothing
        Private Shared _bgSyncVersion As Long = 0
        Private Shared _activeBackgroundTask As Task = Nothing
        Private Shared _isShuttingDown As Boolean = False

        Public Shared Event BackgroundExcelSyncCompleted(success As Boolean, message As String)

        ''' <summary>
        ''' 待機中・Excel台帳・Syncについて対象を保持・存在するかどうかを判定する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Function HasPendingExcelSync(cfg As AppConfig) As Boolean
            If cfg Is Nothing Then Return False
            Try
                If File.Exists(cfg.DbPendingExcelSyncFlagPath) Then Return True
                Return String.Equals(SqliteDbService.GetMetaValue(cfg, "excel_sync_pending"), "1", StringComparison.Ordinal)
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Excel台帳・Sync・待機中についてステータスフラグを付与・更新する（SQLite DB へアクセス）。
        ''' </summary>
        Public Shared Sub MarkExcelSyncPending(cfg As AppConfig, pending As Boolean)
            If cfg Is Nothing Then Return
            Try
                SqliteDbService.SetMetaValue(cfg, "excel_sync_pending", If(pending, "1", "0"))
            Catch
            End Try
            Try
                If pending Then
                    Dim dir As String = Path.GetDirectoryName(cfg.DbPendingExcelSyncFlagPath)
                    If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                        Directory.CreateDirectory(dir)
                    End If
                    File.WriteAllText(cfg.DbPendingExcelSyncFlagPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                ElseIf File.Exists(cfg.DbPendingExcelSyncFlagPath) Then
                    File.Delete(cfg.DbPendingExcelSyncFlagPath)
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' PhotoInfoDocument を SQLite へ即時コミットし、Excel 台帳の更新は既定でバックグラウンドへ委譲します。
        ''' syncExcelSynchronously:=True を明示した場合のみ同期的に Excel 台帳へ反映します。
        ''' </summary>
        Public Shared Function SyncPhotoInfoToDbAndExcel(doc As PhotoInfoDocument,
                                                         pair As FolderPair,
                                                         cfg As AppConfig,
                                                         Optional syncExcelSynchronously As Boolean = False) As HybridSyncResult
            Dim res As New HybridSyncResult() With {.TxtSaved = True}
            If doc Is Nothing OrElse pair Is Nothing OrElse cfg Is Nothing Then Return res

            ' 1) まず SQLite へ即時コミット（Excel I/O やロックに影響されない）
            Try
                SqliteDbService.UpsertPhotoInfoToDb(doc, pair, cfg)
                res.DbSaved = True
            Catch ex As Exception
                AppLogger.WriteError("HybridSyncService", ex, "UpsertPhotoInfoToDb")
                res.Message = "SQLite保存エラー: " & ex.Message
            End Try

            ' 2) 既定では保存時の同期 Excel 更新を行わず、保留フラグを立ててバックグラウンドで自動反映
            If Not syncExcelSynchronously Then
                MarkExcelSyncPending(cfg, True)
                ScheduleBackgroundExcelSync(cfg, DefaultBackgroundExcelDelayMs)
                res.ExcelSynced = False
                res.ExcelSyncDeferred = True
                If String.IsNullOrWhiteSpace(res.Message) Then
                    res.Message = "SQLiteへ保存しました（Excel台帳はバックグラウンドで自動更新します）。"
                End If
                Return res
            End If

            ' 3) 同期反映が明示指定された場合のみ排他制御付きで即時反映
            _excelWriteGate.Wait()
            Try
                If HasPendingExcelSync(cfg) Then
                    If ExportDbToExcelLedgerCore(cfg, Nothing) Then
                        res.ExcelSynced = True
                        res.Message = "SQLite保存＋保留中のExcel台帳を再同期しました。"
                        Return res
                    End If
                End If

                ExcelLedgerService.UpsertPhotoInfoRows(doc, pair, cfg)
                MarkExcelSyncPending(cfg, False)
                res.ExcelSynced = True
                res.Message = "SQLite保存＋Excel台帳を自動同期しました。"
            Catch ex As Exception
                MarkExcelSyncPending(cfg, True)
                res.ExcelSynced = False
                res.ExcelSyncDeferred = True
                res.Message = "SQLiteへの保存は完了しました（Excel台帳がロック中のため次回自動再同期します）。"
                AppLogger.Write("HybridSyncService", "Excel同期を保留しました（ロック中など）: " & ex.Message, "WARN")
            Finally
                _excelWriteGate.Release()
            End Try

            Return res
        End Function

        ''' <summary>
        ''' 保留中の Excel 台帳同期をバックグラウンドでデバウンス予約します。
        ''' 短時間に連続保存された場合はタイマーを延長し、1回のバックグラウンド書込に自動集約します。
        ''' </summary>
        Public Shared Sub ScheduleBackgroundExcelSync(cfg As AppConfig, Optional delayMs As Integer = DefaultBackgroundExcelDelayMs)
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) Then Return
            Dim effectiveDelay As Integer = Math.Max(500, delayMs)

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _bgSyncLock
                If _isShuttingDown Then Return
                _latestPendingCfg = cfg
                _bgSyncVersion += 1
                If _bgSyncTimer Is Nothing Then
                    _bgSyncTimer = New System.Threading.Timer(AddressOf OnBackgroundSyncTimerFired, Nothing, effectiveDelay, Timeout.Infinite)
                Else
                    Try
                        _bgSyncTimer.Change(effectiveDelay, Timeout.Infinite)
                    Catch
                        _bgSyncTimer = New System.Threading.Timer(AddressOf OnBackgroundSyncTimerFired, Nothing, effectiveDelay, Timeout.Infinite)
                    End Try
                End If
            End SyncLock
        End Sub

        ''' <summary>
        ''' バックグラウンド・Sync・タイマー・Firedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Shared Sub OnBackgroundSyncTimerFired(state As Object)
            Dim cfgSnap As AppConfig = Nothing
            Dim targetVersion As Long = 0

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _bgSyncLock
                If _isShuttingDown Then Return
                cfgSnap = _latestPendingCfg
                targetVersion = _bgSyncVersion
                If cfgSnap Is Nothing Then Return
                ' 既にバックグラウンド書込が進行中なら、完了ループ側で最新バージョンを取り込むため多重起動しない
                If _activeBackgroundTask IsNot Nothing AndAlso Not _activeBackgroundTask.IsCompleted Then
                    Return
                End If

                Dim runCfg As AppConfig = cfgSnap
                Dim runVer As Long = targetVersion
                _activeBackgroundTask = Task.Run(Sub() RunBackgroundExcelSyncLoop(runCfg, runVer))
            End SyncLock
        End Sub

        ''' <summary>
        ''' バックグラウンド・Excel台帳・Sync・Loopについて処理を実行する。
        ''' </summary>
        Private Shared Sub RunBackgroundExcelSyncLoop(initialCfg As AppConfig, initialVersion As Long)
            Dim cfgToRun As AppConfig = initialCfg
            Dim processedVersion As Long = initialVersion

            Do
                Dim ok As Boolean = False
                Dim msg As String = ""
                Dim executed As Boolean = False

                _excelWriteGate.Wait()
                Dim prevPriority As ThreadPriority = Thread.CurrentThread.Priority
                Try
                    Try
                        Thread.CurrentThread.Priority = ThreadPriority.BelowNormal
                    Catch
                    End Try

                    If cfgToRun IsNot Nothing AndAlso
                       Not String.IsNullOrWhiteSpace(cfgToRun.DatabasePath) AndAlso
                       File.Exists(cfgToRun.DatabasePath) AndAlso
                       HasPendingExcelSync(cfgToRun) Then
                        executed = True
                        ok = ExportDbToExcelLedgerCore(cfgToRun, Nothing)
                        msg = If(ok, "Excel台帳をバックグラウンド更新しました。", "Excel台帳のバックグラウンド更新を保留しました（ロック中など）。")
                    End If
                Catch ex As Exception
                    AppLogger.Write("HybridSyncService", "バックグラウンドExcel同期例外: " & ex.Message, "WARN")
                    ok = False
                    msg = "Excel台帳のバックグラウンド更新を保留しました: " & ex.Message
                Finally
                    Try
                        Thread.CurrentThread.Priority = prevPriority
                    Catch
                    End Try
                    _excelWriteGate.Release()
                End Try

                If executed Then
                    Try
                        RaiseEvent BackgroundExcelSyncCompleted(ok, msg)
                    Catch
                    End Try
                End If

                ' 実行中に追加保存が発生した場合は、失敗（Excelロック中）でない限り最新分を1回だけ追従反映する
                Dim hasNewer As Boolean = False
                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _bgSyncLock
                    If Not _isShuttingDown AndAlso ok AndAlso _bgSyncVersion > processedVersion AndAlso _latestPendingCfg IsNot Nothing Then
                        cfgToRun = _latestPendingCfg
                        processedVersion = _bgSyncVersion
                        hasNewer = True
                    End If
                End SyncLock

                If Not hasNewer Then Exit Do
            Loop
        End Sub

        ''' <summary>
        ''' アプリ終了時に進行中のバックグラウンド Excel 更新の完了を安全に待機し、
        ''' 保留分が残っていれば最後に1回だけベストエフォートで Excel 台帳へ反映します。
        ''' </summary>
        Public Shared Sub FlushPendingExcelOnShutdown(Optional cfg As AppConfig = Nothing, Optional maxWaitMs As Integer = 10000)
            Dim targetCfg As AppConfig = Nothing
            Dim inFlight As Task = Nothing
            Dim timerToDispose As System.Threading.Timer = Nothing

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _bgSyncLock
                _isShuttingDown = True
                timerToDispose = _bgSyncTimer
                _bgSyncTimer = Nothing
                targetCfg = If(cfg, _latestPendingCfg)
                inFlight = _activeBackgroundTask
            End SyncLock

            If timerToDispose IsNot Nothing Then
                Try
                    timerToDispose.Dispose()
                Catch
                End Try
            End If

            If inFlight IsNot Nothing AndAlso Not inFlight.IsCompleted Then
                Try
                    inFlight.Wait(Math.Max(1000, maxWaitMs))
                Catch
                End Try
            End If

            Try
                If targetCfg IsNot Nothing AndAlso HasPendingExcelSync(targetCfg) Then
                    AppLogger.Write("HybridSyncService", "終了時の保留Excel台帳同期を実行します。", "INFO")
                    TryFlushPendingExcelSync(targetCfg)
                End If
            Catch ex As Exception
                AppLogger.Write("HybridSyncService", "終了時Excel同期をスキップ（次回起動時に再同期）: " & ex.Message, "WARN")
            Finally
                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _bgSyncLock
                    _isShuttingDown = False
                End SyncLock
            End Try
        End Sub

        ''' <summary>
        ''' SQLite を正として全レコードを 写真管理一覧.xlsx（＋閲覧用コピー）へ一括再同期します。
        ''' </summary>
        Public Shared Function ExportDbToExcelLedger(cfg As AppConfig, Optional progressLog As Action(Of String) = Nothing) As Boolean
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) Then Return False
            _excelWriteGate.Wait()
            Try
                Return ExportDbToExcelLedgerCore(cfg, progressLog)
            Finally
                _excelWriteGate.Release()
            End Try
        End Function

        ''' <summary>
        ''' SQLite DB・Excel台帳・管理台帳・コアについてデータを外部形式へ出力・エクスポートする（SQLite DB へアクセス・Excel台帳と連携）。
        ''' </summary>
        Private Shared Function ExportDbToExcelLedgerCore(cfg As AppConfig, progressLog As Action(Of String)) As Boolean
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) Then Return False
            Try
                Dim allRows As List(Of LedgerRow) = SqliteDbService.QueryLedgerRows(cfg)
                ExcelLedgerService.WriteRows(cfg.ExcelPath, allRows)
                MarkExcelSyncPending(cfg, False)
                If progressLog IsNot Nothing Then
                    progressLog(String.Format("SQLite → Excel台帳の再同期が完了しました（{0} 行）", allRows.Count))
                End If
                AppLogger.Write("HybridSyncService", String.Format("SQLite → Excel同期成功: {0} 行", allRows.Count), "INFO")
                Return True
            Catch ex As Exception
                MarkExcelSyncPending(cfg, True)
                AppLogger.WriteError("HybridSyncService", ex, "ExportDbToExcelLedger")
                If progressLog IsNot Nothing Then
                    progressLog("Excel台帳同期保留（ロック中またはアクセス不可）: " & ex.Message)
                End If
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Excel 同期保留フラグが立っている場合のみ再同期を試行します。
        ''' </summary>
        Public Shared Function TryFlushPendingExcelSync(cfg As AppConfig) As Boolean
            If Not HasPendingExcelSync(cfg) Then Return True
            Return ExportDbToExcelLedger(cfg)
        End Function

    End Class

End Namespace
