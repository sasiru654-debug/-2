Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoExifBackgroundService.vb
'   取込仕分け確定時・現像後自動振分時に呼び出され、バックグラウンドの低負荷キューで写真の EXIF/MakerNotes を SQLite DB へ自動登録するサービス。
' ============================================================================

Imports System
Imports System.Collections.Concurrent
Imports System.Collections.Generic
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 取込・現像完了後に画面操作をブロックせずバックグラウンドで ExifTool 読取＆SQLite 登録を行う軽量キューサービス。
    ''' </summary>
    Public NotInheritable Class PhotoExifBackgroundService
        Private Sub New()
        End Sub

        Private Class QueuedExifItem
            Public Property FilePath As String = ""
            Public Property SourceKind As String = ""
        End Class

        Private Shared ReadOnly _queue As New ConcurrentQueue(Of QueuedExifItem)()
        Private Shared ReadOnly _queuedSet As New ConcurrentDictionary(Of String, Byte)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _workerLock As New SemaphoreSlim(1, 1)
        Private Shared _latestCfg As AppConfig = Nothing
        Private Shared _isRunning As Integer = 0

        ''' <summary>
        ''' 指定ファイル群をバックグラウンド自動登録キューへ追加する（機能OFF・ExifTool未導入時は何もしない）。
        ''' </summary>
        Public Shared Sub EnqueueFiles(cfg As AppConfig, filePaths As IEnumerable(Of String), Optional sourceKind As String = "")
            If cfg Is Nothing OrElse Not cfg.IsPhotoStatsEnabled OrElse filePaths Is Nothing Then Return
            Dim exe As String = PhotoExifToolService.ResolveExifToolExePath(cfg.ExifToolExePath)
            If String.IsNullOrWhiteSpace(exe) Then Return

            _latestCfg = cfg
            Dim addedAny As Boolean = False
            For Each rawPath In filePaths
                If String.IsNullOrWhiteSpace(rawPath) Then Continue For
                Try
                    If Not File.Exists(rawPath) Then Continue For
                    Dim ext As String = Path.GetExtension(rawPath)
                    Dim isImg As Boolean = cfg.IsImageExtension(ext)
                    Dim isRaw As Boolean = cfg.IsRawExtension(ext)
                    If Not isImg AndAlso Not (cfg.PhotoStatsIncludeRaw AndAlso isRaw) Then Continue For

                    Dim full As String = Path.GetFullPath(rawPath)
                    If _queuedSet.TryAdd(full, 0) Then
                        Dim sk As String = If(isRaw, "Raw", If(Not String.IsNullOrWhiteSpace(sourceKind), sourceKind, PhotoExifRepository.InferSourceKind(full, cfg)))
                        _queue.Enqueue(New QueuedExifItem() With {.FilePath = full, .SourceKind = sk})
                        addedAny = True
                    End If
                Catch
                End Try
            Next

            If addedAny Then
                StartWorkerIfNeeded()
            End If
        End Sub

        ''' <summary>
        ''' 指定フォルダ配下の対象写真ファイルをバックグラウンド自動登録キューへ追加する。
        ''' </summary>
        Public Shared Sub EnqueueFolder(cfg As AppConfig, folderPath As String, Optional sourceKind As String = "", Optional includeSubDirectories As Boolean = True)
            If cfg Is Nothing OrElse Not cfg.IsPhotoStatsEnabled Then Return
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then Return
            Dim exe As String = PhotoExifToolService.ResolveExifToolExePath(cfg.ExifToolExePath)
            If String.IsNullOrWhiteSpace(exe) Then Return

            Task.Run(Sub()
                         Try
                             Dim opt As SearchOption = If(includeSubDirectories, SearchOption.AllDirectories, SearchOption.TopDirectoryOnly)
                             Dim files As New List(Of String)()
                             For Each f In Directory.EnumerateFiles(folderPath, "*.*", opt)
                                 Dim ext As String = Path.GetExtension(f)
                                 If cfg.IsImageExtension(ext) OrElse (cfg.PhotoStatsIncludeRaw AndAlso cfg.IsRawExtension(ext)) Then
                                     files.Add(f)
                                 End If
                             Next
                             If files.Count > 0 Then
                                 EnqueueFiles(cfg, files, sourceKind)
                             End If
                         Catch ex As Exception
                             AppLogger.WriteError("PhotoExifBackgroundService", ex, "EnqueueFolder")
                         End Try
                     End Sub)
        End Sub

        Private Shared Sub StartWorkerIfNeeded()
            If Interlocked.CompareExchange(_isRunning, 1, 0) <> 0 Then Return
            Task.Run(Async Function()
                         Try
                             Await DrainQueueAsync()
                         Catch ex As Exception
                             AppLogger.WriteError("PhotoExifBackgroundService", ex, "Worker")
                         Finally
                             Interlocked.Exchange(_isRunning, 0)
                             If Not _queue.IsEmpty Then
                                 StartWorkerIfNeeded()
                             End If
                         End Try
                     End Function)
        End Sub

        Private Shared Async Function DrainQueueAsync() As Task
            Await _workerLock.WaitAsync()
            Try
                While Not _queue.IsEmpty
                    Dim cfg As AppConfig = _latestCfg
                    If cfg Is Nothing OrElse Not cfg.IsPhotoStatsEnabled Then
                        Dim dummy As QueuedExifItem = Nothing
                        While _queue.TryDequeue(dummy)
                            If dummy IsNot Nothing Then
                                Dim rm As Byte
                                _queuedSet.TryRemove(dummy.FilePath, rm)
                            End If
                        End While
                        Exit While
                    End If

                    ' 1回あたり最大80件をまとめて ExifTool で読取・DB保存
                    Dim batch As New List(Of QueuedExifItem)(80)
                    Dim item As QueuedExifItem = Nothing
                    While batch.Count < 80 AndAlso _queue.TryDequeue(item)
                        If item IsNot Nothing Then
                            Dim rm As Byte
                            _queuedSet.TryRemove(item.FilePath, rm)
                            If File.Exists(item.FilePath) Then
                                batch.Add(item)
                            End If
                        End If
                    End While
                    If batch.Count = 0 Then Continue While

                    Dim skMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                    Dim paths As New List(Of String)(batch.Count)
                    For Each b In batch
                        paths.Add(b.FilePath)
                        skMap(b.FilePath) = b.SourceKind
                    Next

                    Dim parsed As List(Of PhotoExifRecord) = Await PhotoExifToolService.ReadBatchAsync(
                        paths,
                        cfg,
                        Function(fp As String) As String
                            Dim sk As String = Nothing
                            If skMap.TryGetValue(fp, sk) AndAlso Not String.IsNullOrWhiteSpace(sk) Then Return sk
                            Return PhotoExifRepository.InferSourceKind(fp, cfg)
                        End Function)

                    If parsed.Count > 0 Then
                        Dim saved As Integer = PhotoExifRepository.UpsertRecords(cfg, parsed)
                        AppLogger.Write("PhotoExifBackgroundService", String.Format("バックグラウンド自動登録: {0} 件を SQLite へ保存しました。", saved), "INFO")
                    End If
                End While
            Finally
                _workerLock.Release()
            End Try
        End Function

    End Class

End Namespace
