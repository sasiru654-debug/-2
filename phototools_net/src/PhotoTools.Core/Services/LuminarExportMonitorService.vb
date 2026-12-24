Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LuminarExportMonitorService.vb
'   Luminar Neo の書き出しフォルダ・プロセス稼働・音声/静止完了を監視し、書き出されたJPEGを元フォルダ構造へ自動仕分け＆完了後電源制御するサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Services

    ''' <summary>
    ''' Luminar プロセスの稼働・CPU/GPU/ディスク書込・WASAPI 個別音声セッションの計測スナップショット
    ''' </summary>
    Public Class LuminarActivitySnapshot
        Public Property SampledUtc As DateTime = DateTime.UtcNow
        Public Property IsRunning As Boolean = False
        Public Property ProcessCount As Integer = 0
        Public Property ProcessNameSummary As String = ""
        Public Property CpuPercent As Double = 0.0
        Public Property GpuPercent As Double = 0.0
        Public Property GpuAvailable As Boolean = False
        Public Property WriteBytesPerSec As Double = 0.0
        Public Property HasAudioSession As Boolean = False
        Public Property IsAudioActive As Boolean = False
        Public Property AudioPeak As Single = 0.0F
        Public Property IsBusy As Boolean = False
    End Class

    ''' <summary>
    ''' Luminar プロセス（および子プロセス）専用の CPU・GPU・書込 I/O・Windows 音量ミキサー (WASAPI) 音声出力をサンプリングするクラス
    ''' </summary>
    Public Class LuminarActivitySampler
        Implements IDisposable

        Private ReadOnly _configuredExePath As String
        Private ReadOnly _prevCpuByPid As New Dictionary(Of Integer, Tuple(Of DateTime, TimeSpan))()
        Private ReadOnly _prevWriteByPid As New Dictionary(Of Integer, Tuple(Of DateTime, ULong))()
        Private ReadOnly _pdhLock As New Object()

        Private _pdhQuery As IntPtr = IntPtr.Zero
        Private _pdhGpuCounter As IntPtr = IntPtr.Zero
        Private _pdhInitialized As Boolean = False
        Private _pdhHasBaseline As Boolean = False
        Private _gpuMissingPidStreak As Integer = 0
        Private _lastPdhReopenUtc As DateTime = DateTime.MinValue
        Private _disposed As Boolean = False

        Private Const CpuBusyThresholdPercent As Double = 6.0
        Private Const GpuBusyThresholdPercent As Double = 8.0
        Private Const WriteBusyThresholdBytesPerSec As Double = 32768.0
        Private Const AudioPeakActiveThreshold As Single = 0.0025F

        ''' <summary>
        ''' LuminarActivitySampler のインスタンスを初期化する（引数: configuredExePath）。
        ''' </summary>
        Public Sub New(Optional configuredExePath As String = "")
            _configuredExePath = If(configuredExePath, "").Trim()
        End Sub

        ''' <summary>
        ''' 状態を初期値へリセットする。
        ''' </summary>
        Public Sub Reset()
            _prevCpuByPid.Clear()
            _prevWriteByPid.Clear()
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _pdhLock
                ClosePdhGpuQueryLocked()
                _gpuMissingPidStreak = 0
                _lastPdhReopenUtc = DateTime.MinValue
            End SyncLock
        End Sub

        ''' <summary>
        ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
        ''' </summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            Dispose(True)
            GC.SuppressFinalize(Me)
        End Sub

        ''' <summary>
        ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
        ''' </summary>
        Protected Overridable Sub Dispose(disposing As Boolean)
            If _disposed Then Return
            _disposed = True
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _pdhLock
                ClosePdhGpuQueryLocked()
            End SyncLock
        End Sub

        ''' <summary>
        ''' Finalizeに関する処理を実行する。
        ''' </summary>
        Protected Overrides Sub Finalize()
            Dispose(False)
        End Sub

        ''' <summary>
        ''' サンプル画像に関する処理を実行する。
        ''' </summary>
        Public Function Sample() As LuminarActivitySnapshot
            Dim nowUtc As DateTime = DateTime.UtcNow
            Dim snap As New LuminarActivitySnapshot() With {
                .SampledUtc = nowUtc
            }

            Dim rootProcs As List(Of Process) = LuminarNeoLauncherService.FindRunningLuminarProcesses(_configuredExePath)
            Dim targetProcs As New List(Of Process)()
            Dim alivePids As New HashSet(Of Integer)()
            Dim nameSet As New List(Of String)()
            Dim totalCpuPercent As Double = 0.0
            Dim totalWriteBytesPerSec As Double = 0.0
            Dim procCountLogical As Integer = Math.Max(1, Environment.ProcessorCount)

            Try
                ' Luminar 本体 PID を収集
                Dim rootPids As New HashSet(Of Integer)()
                For Each p In rootProcs
                    Try
                        If p.HasExited Then
                            p.Dispose()
                            Continue For
                        End If
                        rootPids.Add(p.Id)
                        targetProcs.Add(p)
                        Dim pName As String = If(p.ProcessName, "").Trim()
                        If Not String.IsNullOrWhiteSpace(pName) AndAlso Not nameSet.Contains(pName) Then
                            nameSet.Add(pName)
                        End If
                    Catch
                        Try
                            p.Dispose()
                        Catch
                        End Try
                    End Try
                Next

                ' AI 推論等の子プロセスも監視対象に含める（CPU・GPU・書込 I/O・音声の取りこぼし防止）
                If rootPids.Count > 0 Then
                    Dim expandedPids As HashSet(Of Integer) = ExpandWithDescendantPids(rootPids)
                    For Each childPid In expandedPids
                        If rootPids.Contains(childPid) Then Continue For
                        Try
                            Dim cp As Process = Process.GetProcessById(childPid)
                            If cp IsNot Nothing AndAlso Not cp.HasExited Then
                                targetProcs.Add(cp)
                            ElseIf cp IsNot Nothing Then
                                cp.Dispose()
                            End If
                        Catch
                        End Try
                    Next
                End If

                snap.ProcessCount = targetProcs.Count
                snap.IsRunning = (rootPids.Count > 0)

                For Each p In targetProcs
                    Try
                        If p.HasExited Then Continue For
                        Dim pid As Integer = p.Id
                        alivePids.Add(pid)

                        ' CPU 使用率（全論理コア合計に対する %）
                        Try
                            Dim cpuTime As TimeSpan = p.TotalProcessorTime
                            Dim prevCpu As Tuple(Of DateTime, TimeSpan) = Nothing
                            If _prevCpuByPid.TryGetValue(pid, prevCpu) Then
                                Dim dtSec As Double = (nowUtc - prevCpu.Item1).TotalSeconds
                                If dtSec >= 0.15 Then
                                    Dim cpuDeltaSec As Double = (cpuTime - prevCpu.Item2).TotalSeconds
                                    If cpuDeltaSec > 0 Then
                                        totalCpuPercent += (cpuDeltaSec / (dtSec * procCountLogical)) * 100.0
                                    End If
                                End If
                            End If
                            _prevCpuByPid(pid) = Tuple.Create(nowUtc, cpuTime)
                        Catch
                        End Try

                        ' ディスク書込バイト数 (GetProcessIoCounters)
                        Try
                            Dim ioCounters As IO_COUNTERS
                            If GetProcessIoCounters(p.Handle, ioCounters) Then
                                Dim writeTotal As ULong = ioCounters.WriteTransferCount
                                Dim prevWrite As Tuple(Of DateTime, ULong) = Nothing
                                If _prevWriteByPid.TryGetValue(pid, prevWrite) Then
                                    Dim dtSec As Double = (nowUtc - prevWrite.Item1).TotalSeconds
                                    If dtSec >= 0.15 AndAlso writeTotal >= prevWrite.Item2 Then
                                        totalWriteBytesPerSec += CDbl(writeTotal - prevWrite.Item2) / dtSec
                                    End If
                                End If
                                _prevWriteByPid(pid) = Tuple.Create(nowUtc, writeTotal)
                            End If
                        Catch
                        End Try
                    Catch
                    End Try
                Next
            Finally
                For Each p In targetProcs
                    Try
                        p.Dispose()
                    Catch
                    End Try
                Next
            End Try

            ' 終了済み PID のキャッシュ掃除
            PruneDeadPids(_prevCpuByPid, alivePids)
            PruneDeadPids(_prevWriteByPid, alivePids)

            ' GPU 使用率（Windows PDH "\GPU Engine(*)\Utilization Percentage" による Luminar プロセス専用計測）
            Dim gpuAvailable As Boolean = False
            Dim gpuPercent As Double = 0.0
            If alivePids.Count > 0 Then
                SampleLuminarGpuPercent(alivePids, nowUtc, gpuAvailable, gpuPercent)
            Else
                ' マルチスレッド競合を防ぐため排他ロックを取得する
                SyncLock _pdhLock
                    _gpuMissingPidStreak = 0
                End SyncLock
            End If

            snap.ProcessNameSummary = String.Join(", ", nameSet)
            snap.CpuPercent = Math.Round(totalCpuPercent, 1)
            snap.GpuAvailable = gpuAvailable
            snap.GpuPercent = Math.Round(gpuPercent, 1)
            snap.WriteBytesPerSec = Math.Round(totalWriteBytesPerSec, 0)
            snap.IsBusy = (snap.CpuPercent >= CpuBusyThresholdPercent) OrElse
                          (snap.GpuAvailable AndAlso snap.GpuPercent >= GpuBusyThresholdPercent) OrElse
                          (snap.WriteBytesPerSec >= WriteBusyThresholdBytesPerSec)

            If alivePids.Count > 0 Then
                Dim hasSession As Boolean = False
                Dim isActive As Boolean = False
                Dim maxPeak As Single = 0.0F
                ProbeLuminarAudioSessions(alivePids, _configuredExePath, hasSession, isActive, maxPeak)
                snap.HasAudioSession = hasSession
                snap.IsAudioActive = isActive
                snap.AudioPeak = maxPeak
            End If

            Return snap
        End Function

        ''' <summary>
        ''' Prune・Dead・Pidsに関する処理を実行する。
        ''' </summary>
        Private Shared Sub PruneDeadPids(Of T)(dict As Dictionary(Of Integer, T), alivePids As HashSet(Of Integer))
            If dict.Count = 0 Then Return
            Dim toRemove As New List(Of Integer)()
            For Each kv In dict
                If Not alivePids.Contains(kv.Key) Then
                    toRemove.Add(kv.Key)
                End If
            Next
            For Each pid In toRemove
                dict.Remove(pid)
            Next
        End Sub

#Region "Win32 Process Tree Snapshot (Child Process Discovery)"

        Private Const TH32CS_SNAPPROCESS As UInteger = &H2UI
        Private Shared ReadOnly INVALID_HANDLE_VALUE As New IntPtr(-1)

        ''' <summary>
        ''' PROCESSENTRY・32・W（PROCESSENTRY32W）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
        Private Structure PROCESSENTRY32W
            Public dwSize As UInteger
            Public cntUsage As UInteger
            Public th32ProcessID As UInteger
            Public th32DefaultHeapID As IntPtr
            Public th32ModuleID As UInteger
            Public cntThreads As UInteger
            Public th32ParentProcessID As UInteger
            Public pcPriClassBase As Integer
            Public dwFlags As UInteger
            <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=260)>
            Public szExeFile As String
        End Structure

        ''' <summary>
        ''' Windows ネイティブ API「CreateToolhelp32Snapshot」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("kernel32.dll", SetLastError:=True)>
        Private Shared Function CreateToolhelp32Snapshot(dwFlags As UInteger, th32ProcessID As UInteger) As IntPtr
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「Process32FirstW」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("kernel32.dll", EntryPoint:="Process32FirstW", SetLastError:=True, CharSet:=CharSet.Unicode)>
        Private Shared Function Process32FirstW(hSnapshot As IntPtr, ByRef lppe As PROCESSENTRY32W) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「Process32NextW」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("kernel32.dll", EntryPoint:="Process32NextW", SetLastError:=True, CharSet:=CharSet.Unicode)>
        Private Shared Function Process32NextW(hSnapshot As IntPtr, ByRef lppe As PROCESSENTRY32W) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「CloseHandle」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("kernel32.dll", SetLastError:=True)>
        Private Shared Function CloseHandle(hObject As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Expand・Descendant・Pidsに関する処理を実行する。
        ''' </summary>
        Private Shared Function ExpandWithDescendantPids(rootPids As HashSet(Of Integer)) As HashSet(Of Integer)
            Dim result As New HashSet(Of Integer)(rootPids)
            If rootPids Is Nothing OrElse rootPids.Count = 0 Then Return result

            Dim childrenByParent As New Dictionary(Of Integer, List(Of Integer))()
            Dim hSnap As IntPtr = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0UI)
            If hSnap = IntPtr.Zero OrElse hSnap = INVALID_HANDLE_VALUE Then Return result

            Try
                Dim entry As New PROCESSENTRY32W()
                entry.dwSize = CUInt(Marshal.SizeOf(GetType(PROCESSENTRY32W)))
                If Process32FirstW(hSnap, entry) Then
                    Do
                        Dim pid As Integer = CInt(entry.th32ProcessID)
                        Dim parentPid As Integer = CInt(entry.th32ParentProcessID)
                        If pid > 0 AndAlso parentPid > 0 AndAlso pid <> parentPid Then
                            Dim list As List(Of Integer) = Nothing
                            If Not childrenByParent.TryGetValue(parentPid, list) Then
                                list = New List(Of Integer)()
                                childrenByParent(parentPid) = list
                            End If
                            list.Add(pid)
                        End If
                    Loop While Process32NextW(hSnap, entry)
                End If
            Catch
            Finally
                CloseHandle(hSnap)
            End Try

            Dim queue As New Queue(Of Integer)(rootPids)
            While queue.Count > 0
                Dim cur As Integer = queue.Dequeue()
                Dim kids As List(Of Integer) = Nothing
                If childrenByParent.TryGetValue(cur, kids) Then
                    For Each k In kids
                        If result.Add(k) Then
                            queue.Enqueue(k)
                        End If
                    Next
                End If
            End While

            Return result
        End Function

#End Region

#Region "Windows PDH Per-Process GPU Utilization Monitor"

        Private Const ERROR_SUCCESS As UInteger = 0UI
        Private Const PDH_MORE_DATA As UInteger = &H800007D2UI
        Private Const PDH_FMT_DOUBLE As UInteger = &H200UI
        Private Const PDH_CSTATUS_VALID_DATA As UInteger = 0UI
        Private Const PDH_CSTATUS_NEW_DATA As UInteger = 1UI
        Private Const GpuEngineCounterPath As String = "\GPU Engine(*)\Utilization Percentage"

        ''' <summary>
        ''' PDH・FMT・COUNTERVALUE（PDH_FMT_COUNTERVALUE）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Explicit, Size:=16)>
        Private Structure PDH_FMT_COUNTERVALUE
            <FieldOffset(0)>
            Public CStatus As UInteger
            <FieldOffset(8)>
            Public DoubleValue As Double
        End Structure

        ''' <summary>
        ''' PDH・FMT・COUNTERVALUE・ITEM（PDH_FMT_COUNTERVALUE_ITEM）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Sequential)>
        Private Structure PDH_FMT_COUNTERVALUE_ITEM
            Public szName As IntPtr
            Public FmtValue As PDH_FMT_COUNTERVALUE
        End Structure

        ''' <summary>
        ''' Windows ネイティブ API「PdhOpenQueryW」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("pdh.dll", CharSet:=CharSet.Unicode)>
        Private Shared Function PdhOpenQueryW(szDataSource As String, dwUserData As IntPtr, ByRef phQuery As IntPtr) As UInteger
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「PdhAddEnglishCounterW」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("pdh.dll", CharSet:=CharSet.Unicode)>
        Private Shared Function PdhAddEnglishCounterW(hQuery As IntPtr, szFullCounterPath As String, dwUserData As IntPtr, ByRef phCounter As IntPtr) As UInteger
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「PdhCollectQueryData」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("pdh.dll")>
        Private Shared Function PdhCollectQueryData(hQuery As IntPtr) As UInteger
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「PdhGetFormattedCounterArrayW」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("pdh.dll", CharSet:=CharSet.Unicode)>
        Private Shared Function PdhGetFormattedCounterArrayW(hCounter As IntPtr,
                                                             dwFormat As UInteger,
                                                             ByRef lpdwBufferSize As UInteger,
                                                             ByRef lpdwItemCount As UInteger,
                                                             ItemBuffer As IntPtr) As UInteger
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「PdhCloseQuery」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("pdh.dll")>
        Private Shared Function PdhCloseQuery(hQuery As IntPtr) As UInteger
        End Function

        ''' <summary>
        ''' Pdh・Gpu・検索条件・Lockedについて画面またはリソースを閉じる。
        ''' </summary>
        Private Sub ClosePdhGpuQueryLocked()
            If _pdhQuery <> IntPtr.Zero Then
                Try
                    PdhCloseQuery(_pdhQuery)
                Catch
                End Try
            End If
            _pdhQuery = IntPtr.Zero
            _pdhGpuCounter = IntPtr.Zero
            _pdhInitialized = False
            _pdhHasBaseline = False
        End Sub

        ''' <summary>
        ''' Pdh・Gpu・検索条件・Lockedについて必要に応じて生成・確保する。
        ''' </summary>
        Private Function EnsurePdhGpuQueryLocked() As Boolean
            If _disposed Then Return False
            If _pdhInitialized AndAlso _pdhQuery <> IntPtr.Zero AndAlso _pdhGpuCounter <> IntPtr.Zero Then
                Return True
            End If

            ClosePdhGpuQueryLocked()

            Try
                Dim hQuery As IntPtr = IntPtr.Zero
                If PdhOpenQueryW(Nothing, IntPtr.Zero, hQuery) <> ERROR_SUCCESS OrElse hQuery = IntPtr.Zero Then
                    Return False
                End If

                Dim hCounter As IntPtr = IntPtr.Zero
                If PdhAddEnglishCounterW(hQuery, GpuEngineCounterPath, IntPtr.Zero, hCounter) <> ERROR_SUCCESS OrElse hCounter = IntPtr.Zero Then
                    PdhCloseQuery(hQuery)
                    Return False
                End If

                _pdhQuery = hQuery
                _pdhGpuCounter = hCounter
                _pdhInitialized = True

                ' レートカウンターの基準サンプルを取得
                If PdhCollectQueryData(_pdhQuery) = ERROR_SUCCESS Then
                    _pdhHasBaseline = True
                End If
                Return True
            Catch
                ClosePdhGpuQueryLocked()
                Return False
            End Try
        End Function

        ''' <summary>
        ''' サンプル画像・Luminar Neo・Gpu・進捗率に関する処理を実行する。
        ''' </summary>
        Private Sub SampleLuminarGpuPercent(luminarPids As HashSet(Of Integer),
                                            nowUtc As DateTime,
                                            ByRef gpuAvailable As Boolean,
                                            ByRef gpuPercent As Double)
            gpuAvailable = False
            gpuPercent = 0.0
            If luminarPids Is Nothing OrElse luminarPids.Count = 0 Then Return

            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _pdhLock
                If _disposed Then Return
                If Not EnsurePdhGpuQueryLocked() Then Return

                Try
                    Dim collectStatus As UInteger = PdhCollectQueryData(_pdhQuery)
                    If collectStatus <> ERROR_SUCCESS Then
                        ClosePdhGpuQueryLocked()
                        Return
                    End If

                    If Not _pdhHasBaseline Then
                        _pdhHasBaseline = True
                        gpuAvailable = True
                        Return
                    End If

                    Dim bufSize As UInteger = 0UI
                    Dim itemCount As UInteger = 0UI
                    Dim status As UInteger = PdhGetFormattedCounterArrayW(_pdhGpuCounter, PDH_FMT_DOUBLE, bufSize, itemCount, IntPtr.Zero)
                    If status <> PDH_MORE_DATA AndAlso status <> ERROR_SUCCESS Then
                        Return
                    End If

                    gpuAvailable = True
                    If bufSize = 0UI OrElse itemCount = 0UI Then
                        Return
                    End If

                    Dim ptr As IntPtr = Marshal.AllocHGlobal(CInt(bufSize))
                    Dim matchedAnyLuminarPid As Boolean = False
                    Dim engineTotals As New Dictionary(Of String, Double)(StringComparer.OrdinalIgnoreCase)

                    Try
                        status = PdhGetFormattedCounterArrayW(_pdhGpuCounter, PDH_FMT_DOUBLE, bufSize, itemCount, ptr)
                        If status = ERROR_SUCCESS AndAlso itemCount > 0UI Then
                            Dim itemSize As Integer = Marshal.SizeOf(GetType(PDH_FMT_COUNTERVALUE_ITEM))
                            Dim safeCount As Integer = CInt(Math.Min(itemCount, 16384UI))
                            For i As Integer = 0 To safeCount - 1
                                Dim elemPtr As IntPtr = IntPtr.Add(ptr, i * itemSize)
                                Dim item As PDH_FMT_COUNTERVALUE_ITEM = Marshal.PtrToStructure(Of PDH_FMT_COUNTERVALUE_ITEM)(elemPtr)
                                If item.szName = IntPtr.Zero Then Continue For

                                Dim instName As String = Marshal.PtrToStringUni(item.szName)
                                If String.IsNullOrEmpty(instName) OrElse Not instName.StartsWith("pid_", StringComparison.OrdinalIgnoreCase) Then
                                    Continue For
                                End If

                                Dim sepIdx As Integer = instName.IndexOf("_"c, 4)
                                If sepIdx <= 4 Then Continue For

                                Dim instPid As Integer = 0
                                If Not Integer.TryParse(instName.Substring(4, sepIdx - 4), instPid) Then Continue For
                                If Not luminarPids.Contains(instPid) Then Continue For

                                matchedAnyLuminarPid = True

                                If item.FmtValue.CStatus <> PDH_CSTATUS_VALID_DATA AndAlso
                                   item.FmtValue.CStatus <> PDH_CSTATUS_NEW_DATA Then
                                    Continue For
                                End If

                                Dim val As Double = item.FmtValue.DoubleValue
                                If Double.IsNaN(val) OrElse Double.IsInfinity(val) OrElse val <= 0.0 Then Continue For

                                ' Windows タスクマネージャー準拠: 同一 GPU エンジン (luid+phys+eng+engtype) 単位で合算し、エンジン間は最大値を採用
                                Dim engineKey As String = instName.Substring(sepIdx + 1)
                                Dim curVal As Double = 0.0
                                engineTotals.TryGetValue(engineKey, curVal)
                                engineTotals(engineKey) = Math.Min(100.0, curVal + val)
                            Next
                        End If
                    Finally
                        Marshal.FreeHGlobal(ptr)
                    End Try

                    If matchedAnyLuminarPid Then
                        _gpuMissingPidStreak = 0
                        Dim maxEnginePct As Double = 0.0
                        For Each kv In engineTotals
                            If kv.Value > maxEnginePct Then
                                maxEnginePct = kv.Value
                            End If
                        Next
                        gpuPercent = Math.Max(0.0, Math.Min(100.0, maxEnginePct))
                    Else
                        ' 監視開始後に新しく起動された Luminar PID がワイルドカード未展開の場合に備え、定期的にクエリを再構築する
                        _gpuMissingPidStreak += 1
                        If _gpuMissingPidStreak >= 2 AndAlso (nowUtc - _lastPdhReopenUtc).TotalSeconds >= 10.0 Then
                            _gpuMissingPidStreak = 0
                            _lastPdhReopenUtc = nowUtc
                            ClosePdhGpuQueryLocked()
                            EnsurePdhGpuQueryLocked()
                        End If
                    End If
                Catch
                    ClosePdhGpuQueryLocked()
                End Try
            End SyncLock
        End Sub

#End Region

#Region "Win32 Process I/O Counters"

        ''' <summary>
        ''' IO・COUNTERS（IO_COUNTERS）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Sequential)>
        Private Structure IO_COUNTERS
            Public ReadOperationCount As ULong
            Public WriteOperationCount As ULong
            Public OtherOperationCount As ULong
            Public ReadTransferCount As ULong
            Public WriteTransferCount As ULong
            Public OtherTransferCount As ULong
        End Structure

        ''' <summary>
        ''' Windows ネイティブ API「GetProcessIoCounters」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("kernel32.dll", SetLastError:=True)>
        Private Shared Function GetProcessIoCounters(hProcess As IntPtr, ByRef lpIoCounters As IO_COUNTERS) As Boolean
        End Function

#End Region

#Region "Windows Core Audio (WASAPI) Per-Process Audio Session Monitor"

        Private Shared ReadOnly CLSID_MMDeviceEnumerator As New Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")
        Private Shared ReadOnly IID_IAudioSessionManager2 As New Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")

        Private Const ERender As Integer = 0
        Private Const ERoleConsole As Integer = 0
        Private Const ERoleMultimedia As Integer = 1
        Private Const ClsCtxAll As Integer = &H17
        Private Const AudioSessionStateActive As Integer = 1

        ''' <summary>
        ''' IMM・Device・Enumerator（IMMDeviceEnumerator）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IMMDeviceEnumerator
            <PreserveSig>
            Function EnumAudioEndpoints(dataFlow As Integer, dwStateMask As Integer, ByRef ppDevices As IntPtr) As Integer
            <PreserveSig>
            Function GetDefaultAudioEndpoint(dataFlow As Integer, role As Integer, ByRef ppEndpoint As IMMDevice) As Integer
        End Interface

        ''' <summary>
        ''' IMM・Device（IMMDevice）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IMMDevice
            <PreserveSig>
            Function Activate(ByRef iid As Guid, dwClsCtx As Integer, pActivationParams As IntPtr, <MarshalAs(UnmanagedType.IUnknown)> ByRef ppInterface As Object) As Integer
        End Interface

        ''' <summary>
        ''' I・音声・セッション・管理・2（IAudioSessionManager2）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IAudioSessionManager2
            <PreserveSig>
            Function GetAudioSessionControl(ByRef audioSessionGuid As Guid, streamFlags As Integer, ByRef sessionControl As IntPtr) As Integer
            <PreserveSig>
            Function GetSimpleAudioVolume(ByRef audioSessionGuid As Guid, streamFlags As Integer, ByRef audioVolume As IntPtr) As Integer
            <PreserveSig>
            Function GetSessionEnumerator(ByRef sessionEnum As IAudioSessionEnumerator) As Integer
        End Interface

        ''' <summary>
        ''' I・音声・セッション・Enumerator（IAudioSessionEnumerator）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IAudioSessionEnumerator
            <PreserveSig>
            Function GetCount(ByRef sessionCount As Integer) As Integer
            <PreserveSig>
            Function GetSession(sessionIndex As Integer, ByRef session As IAudioSessionControl) As Integer
        End Interface

        ''' <summary>
        ''' I・音声・セッション・コントロール（IAudioSessionControl）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IAudioSessionControl
            <PreserveSig>
            Function GetState(ByRef pRetVal As Integer) As Integer
        End Interface

        ''' <summary>
        ''' I・音声・セッション・コントロール・2（IAudioSessionControl2）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IAudioSessionControl2
            ' Inherited from IAudioSessionControl (9 methods)
            <PreserveSig>
            Function GetState(ByRef pRetVal As Integer) As Integer
            <PreserveSig>
            Function GetDisplayName(<MarshalAs(UnmanagedType.LPWStr)> ByRef pRetVal As String) As Integer
            <PreserveSig>
            Function SetDisplayName(<MarshalAs(UnmanagedType.LPWStr)> value As String, ByRef eventContext As Guid) As Integer
            <PreserveSig>
            Function GetIconPath(<MarshalAs(UnmanagedType.LPWStr)> ByRef pRetVal As String) As Integer
            <PreserveSig>
            Function SetIconPath(<MarshalAs(UnmanagedType.LPWStr)> value As String, ByRef eventContext As Guid) As Integer
            <PreserveSig>
            Function GetGroupingParam(ByRef pRetVal As Guid) As Integer
            <PreserveSig>
            Function SetGroupingParam(ByRef overrideVal As Guid, ByRef eventContext As Guid) As Integer
            <PreserveSig>
            Function RegisterAudioSessionNotification(newNotifications As IntPtr) As Integer
            <PreserveSig>
            Function UnregisterAudioSessionNotification(newNotifications As IntPtr) As Integer
            ' Own methods of IAudioSessionControl2
            <PreserveSig>
            Function GetSessionIdentifier(<MarshalAs(UnmanagedType.LPWStr)> ByRef pRetVal As String) As Integer
            <PreserveSig>
            Function GetSessionInstanceIdentifier(<MarshalAs(UnmanagedType.LPWStr)> ByRef pRetVal As String) As Integer
            <PreserveSig>
            Function GetProcessId(ByRef pRetVal As UInteger) As Integer
            <PreserveSig>
            Function IsSystemSoundsSession() As Integer
            <PreserveSig>
            Function SetDuckingPreference(optOut As Boolean) As Integer
        End Interface

        ''' <summary>
        ''' I・音声・Meter・Information（IAudioMeterInformation）を表すインターフェース。
        ''' </summary>
        <ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IAudioMeterInformation
            <PreserveSig>
            Function GetPeakValue(ByRef pfPeak As Single) As Integer
        End Interface

        ''' <summary>
        ''' Luminar Neo・音声・Sessionsについて環境やツールの利用可否を事前確認する。
        ''' </summary>
        Private Shared Sub ProbeLuminarAudioSessions(luminarPids As HashSet(Of Integer),
                                                     configuredExePath As String,
                                                     ByRef hasSession As Boolean,
                                                     ByRef isAudioActive As Boolean,
                                                     ByRef maxPeak As Single)
            hasSession = False
            isAudioActive = False
            maxPeak = 0.0F

            ' Multimedia 既定出力を優先し、見つからなければ Console 既定出力も確認
            Dim roles As Integer() = {ERoleMultimedia, ERoleConsole}
            For Each role In roles
                ProbeRoleAudioSessions(role, luminarPids, configuredExePath, hasSession, isAudioActive, maxPeak)
                If hasSession Then Exit For
            Next
        End Sub

        ''' <summary>
        ''' Role・音声・Sessionsについて環境やツールの利用可否を事前確認する。
        ''' </summary>
        Private Shared Sub ProbeRoleAudioSessions(role As Integer,
                                                  luminarPids As HashSet(Of Integer),
                                                  configuredExePath As String,
                                                  ByRef hasSession As Boolean,
                                                  ByRef isAudioActive As Boolean,
                                                  ByRef maxPeak As Single)
            Dim enumObj As Object = Nothing
            Dim device As IMMDevice = Nothing
            Dim mgrObj As Object = Nothing
            Dim sessionEnum As IAudioSessionEnumerator = Nothing

            Try
                Dim enumType As Type = Type.GetTypeFromCLSID(CLSID_MMDeviceEnumerator)
                If enumType Is Nothing Then Return
                enumObj = Activator.CreateInstance(enumType)
                Dim enumerator As IMMDeviceEnumerator = TryCast(enumObj, IMMDeviceEnumerator)
                If enumerator Is Nothing Then Return

                Dim hr As Integer = enumerator.GetDefaultAudioEndpoint(ERender, role, device)
                If hr <> 0 OrElse device Is Nothing Then Return

                Dim iidMgr As Guid = IID_IAudioSessionManager2
                hr = device.Activate(iidMgr, ClsCtxAll, IntPtr.Zero, mgrObj)
                If hr <> 0 OrElse mgrObj Is Nothing Then Return

                Dim mgr As IAudioSessionManager2 = TryCast(mgrObj, IAudioSessionManager2)
                If mgr Is Nothing Then Return

                hr = mgr.GetSessionEnumerator(sessionEnum)
                If hr <> 0 OrElse sessionEnum Is Nothing Then Return

                Dim count As Integer = 0
                If sessionEnum.GetCount(count) <> 0 OrElse count <= 0 Then Return

                For i As Integer = 0 To count - 1
                    Dim ctrl As IAudioSessionControl = Nothing
                    Try
                        If sessionEnum.GetSession(i, ctrl) <> 0 OrElse ctrl Is Nothing Then Continue For
                        Dim ctrl2 As IAudioSessionControl2 = TryCast(ctrl, IAudioSessionControl2)
                        If ctrl2 Is Nothing Then Continue For

                        Dim pidU As UInteger = 0UI
                        If ctrl2.GetProcessId(pidU) <> 0 Then Continue For

                        Dim isMatch As Boolean = False
                        If pidU > 0UI AndAlso luminarPids.Contains(CInt(pidU)) Then
                            isMatch = True
                        Else
                            ' 補助判定: セッション識別子に Luminar が含まれる場合（別子プロセス経由の再生にも対応）
                            Dim sessionId As String = Nothing
                            If ctrl2.GetSessionIdentifier(sessionId) = 0 AndAlso Not String.IsNullOrWhiteSpace(sessionId) Then
                                If sessionId.IndexOf("\Luminar", StringComparison.OrdinalIgnoreCase) >= 0 Then
                                    isMatch = True
                                ElseIf Not String.IsNullOrWhiteSpace(configuredExePath) Then
                                    Dim exeName As String = System.IO.Path.GetFileName(configuredExePath)
                                    If Not String.IsNullOrWhiteSpace(exeName) AndAlso
                                       sessionId.IndexOf(exeName, StringComparison.OrdinalIgnoreCase) >= 0 Then
                                        isMatch = True
                                    End If
                                End If
                            End If
                        End If

                        If Not isMatch Then Continue For

                        hasSession = True

                        Dim state As Integer = 0
                        ctrl2.GetState(state)

                        Dim peak As Single = 0.0F
                        Dim meter As IAudioMeterInformation = TryCast(ctrl, IAudioMeterInformation)
                        If meter IsNot Nothing Then
                            meter.GetPeakValue(peak)
                        End If

                        If peak > maxPeak Then
                            maxPeak = peak
                        End If

                        If peak >= AudioPeakActiveThreshold Then
                            isAudioActive = True
                        ElseIf state = AudioSessionStateActive AndAlso peak > 0.0005F Then
                            isAudioActive = True
                        End If
                    Catch
                    Finally
                        SafeReleaseCom(ctrl)
                    End Try
                Next
            Catch
                ' オーディオデバイス未接続環境やリモートセッション等では静かにスキップ
            Finally
                SafeReleaseCom(sessionEnum)
                SafeReleaseCom(mgrObj)
                SafeReleaseCom(device)
                SafeReleaseCom(enumObj)
            End Try
        End Sub

        ''' <summary>
        ''' 安全・リリース・Comに関する処理を実行する。
        ''' </summary>
        Private Shared Sub SafeReleaseCom(obj As Object)
            If obj Is Nothing Then Return
            Try
                If Marshal.IsComObject(obj) Then
                    Marshal.FinalReleaseComObject(obj)
                End If
            Catch
            End Try
        End Sub

#End Region
    End Class

    ''' <summary>
    ''' エクスポート完了後の PC スリープ・シャットダウン実行ヘルパー
    ''' </summary>
    Public NotInheritable Class SystemPowerService
        ''' <summary>
        ''' 静的ユーティリティクラス SystemPowerService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' スリープについてメイン処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function ExecuteSleep(Optional configuredLuminarExe As String = "") As Boolean
            Try
                AppLogger.Write("SystemPower", "PCスリープ準備開始: Luminar の安全終了を試行します。", "INFO")
                Dim closed As Boolean = LuminarNeoLauncherService.TryGracefullyCloseLuminar(configuredLuminarExe, 6000)
                AppLogger.Write("SystemPower", "Luminar 安全終了結果=" & closed.ToString() & " -> スリープ実行", "INFO")
                Thread.Sleep(500)
                Return Application.SetSuspendState(PowerState.Suspend, False, False)
            Catch ex As Exception
                AppLogger.WriteError("SystemPower", ex, "ExecuteSleep")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' シャットダウンについてメイン処理を実行する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
        ''' </summary>
        Public Shared Function ExecuteShutdown(Optional configuredLuminarExe As String = "") As Boolean
            Try
                AppLogger.Write("SystemPower", "PCシャットダウン準備開始: Luminar の安全終了を試行します。", "INFO")
                Dim closed As Boolean = LuminarNeoLauncherService.TryGracefullyCloseLuminar(configuredLuminarExe, 6000)
                AppLogger.Write("SystemPower", "Luminar 安全終了結果=" & closed.ToString() & " -> shutdown.exe /s /t 0 実行", "INFO")
                Thread.Sleep(500)
                Dim psi As New ProcessStartInfo() With {
                    .FileName = "shutdown.exe",
                    .Arguments = "/s /t 0",
                    .UseShellExecute = False,
                    .CreateNoWindow = True
                }
                Process.Start(psi)
                Return True
            Catch ex As Exception
                AppLogger.WriteError("SystemPower", ex, "ExecuteShutdown")
                Return False
            End Try
        End Function
    End Class

End Namespace
