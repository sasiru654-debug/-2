Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Windows.Forms
Imports PhotoTools.App.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Infrastructure

    Public Class WindowNavEntry
        Public Property Key As String = ""
        Public Property Pid As Integer = 0
        Public Property Hwnd As Long = 0
        Public Property TargetPath As String = ""
        Public Property UpdatedAt As String = ""
    End Class

    Public Class WindowNavCommand
        Public Property Action As String = ""
        Public Property DateKey As String = ""
        Public Property DateName As String = ""
        Public Property StageHint As String = ""
        Public Property TargetPath As String = ""
    End Class

    ''' <summary>
    ''' Master / DailyWorkflow / PhotoInfoEditor 間のモードレス画面遷移・二重起動防止・
    ''' クロスプロセス前面復帰と撮影日フォーカス連携を統括するウィンドウ管理ハブ
    ''' </summary>
    Public NotInheritable Class AppWindowManager

        Private Const SW_RESTORE As Integer = 9

        <DllImport("user32.dll")>
        Private Shared Function ShowWindow(hWnd As IntPtr, nCmdShow As Integer) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function IsIconic(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function IsWindow(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function IsWindowVisible(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function BringWindowToTop(hWnd As IntPtr) As Boolean
        End Function

        <DllImport("user32.dll")>
        Private Shared Function AllowSetForegroundWindow(dwProcessId As Integer) As Boolean
        End Function

        Private NotInheritable Class MultiWindowContext
            Inherits ApplicationContext

            Private ReadOnly _cmdTimer As Timer

            Public Sub New()
                _cmdTimer = New Timer() With {.Interval = 400}
                AddHandler _cmdTimer.Tick, Sub(s, e) ProcessIncomingCommands()
                _cmdTimer.Start()
            End Sub

            Public Sub CheckExit()
                If _openForms.Count = 0 Then
                    Try
                        _cmdTimer.Stop()
                        _cmdTimer.Dispose()
                    Catch
                    End Try
                    ExitThread()
                End If
            End Sub

            Protected Overrides Sub Dispose(disposing As Boolean)
                If disposing Then
                    Try
                        _cmdTimer.Stop()
                        _cmdTimer.Dispose()
                    Catch
                    End Try
                End If
                MyBase.Dispose(disposing)
            End Sub
        End Class

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        Private Shared _context As MultiWindowContext
        Private Shared ReadOnly _openForms As New List(Of Form)()
        Private Shared _masterForm As MasterForm
        Private Shared ReadOnly _workflowForms As New Dictionary(Of String, DailyWorkflowForm)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _editorForms As New Dictionary(Of String, PhotoInfoEditorForm)(StringComparer.OrdinalIgnoreCase)
        Private Shared ReadOnly _formKeys As New Dictionary(Of Form, String)()

        Private Sub New()
        End Sub

        Private Shared Function GetNavDir() As String
            Dim dir As String = Path.Combine(ConfigService.GetPersistentAppDataDir(), "window_nav")
            If Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Return dir
        End Function

        Private Shared Function GetInstancesFilePath() As String
            Return Path.Combine(GetNavDir(), "net_instances.json")
        End Function

        Private Shared Function GetCommandFilePath(pid As Integer) As String
            Return Path.Combine(GetNavDir(), String.Format("net_cmd_{0}.json", pid))
        End Function

        Public Shared Sub RunInitialForm(initialForm As Form)
            If initialForm Is Nothing Then Return
            _context = New MultiWindowContext()
            TrackForm(initialForm)
            initialForm.Show()
            Application.Run(_context)
        End Sub

        Public Shared Function NormalizeDateKeyFromInput(rawDateOrPath As String) As String
            If String.IsNullOrWhiteSpace(rawDateOrPath) Then Return ""
            Dim s As String = rawDateOrPath.Trim().Trim(""""c).TrimEnd("\"c, "/"c)
            Dim parsed As DateTime? = ConfigService.ResolveDateFromFolderName(s)
            If parsed.HasValue Then
                Return parsed.Value.ToString("yyyy-MM-dd")
            End If
            Dim leaf As String = Path.GetFileName(s)
            parsed = ConfigService.ResolveDateFromFolderName(leaf)
            If parsed.HasValue Then
                Return parsed.Value.ToString("yyyy-MM-dd")
            End If
            Return s
        End Function

        Public Shared Function ResolveWorkflowDateKey(targetPath As String, cfg As AppConfig) As String
            If String.IsNullOrWhiteSpace(targetPath) Then Return ""
            Try
                Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(targetPath, If(cfg, ConfigService.Load()))
                If pair IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(pair.DateFolderName) Then
                    Dim dk As String = NormalizeDateKeyFromInput(pair.DateFolderName)
                    If Not String.IsNullOrWhiteSpace(dk) Then Return dk
                End If
            Catch
            End Try
            Dim fromPath As String = NormalizeDateKeyFromInput(targetPath)
            If Not String.IsNullOrWhiteSpace(fromPath) Then Return fromPath
            Return ConfigService.NormalizeDirPath(targetPath)
        End Function

        Public Shared Sub TrackForm(frm As Form)
            If frm Is Nothing OrElse _openForms.Contains(frm) Then Return
            _openForms.Add(frm)
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then
                    frm.Icon = appIcon
                End If
            Catch
            End Try

            Dim navKey As String = ""
            Dim targetPath As String = ""

            If TypeOf frm Is MasterForm Then
                _masterForm = DirectCast(frm, MasterForm)
                navKey = "master"
            ElseIf TypeOf frm Is DailyWorkflowForm Then
                Dim wf As DailyWorkflowForm = DirectCast(frm, DailyWorkflowForm)
                Dim dk As String = wf.GetNavigationDateKey()
                If Not String.IsNullOrWhiteSpace(dk) Then
                    navKey = "workflow:" & dk
                    _workflowForms(dk) = wf
                    targetPath = wf.GetPreferredDateFolderPath()
                End If
            ElseIf TypeOf frm Is PhotoInfoEditorForm Then
                Dim ed As PhotoInfoEditorForm = DirectCast(frm, PhotoInfoEditorForm)
                Dim fp As String = ed.GetNavigationFolderKey()
                If Not String.IsNullOrWhiteSpace(fp) Then
                    navKey = "editor:" & fp
                    _editorForms(fp) = ed
                    targetPath = fp
                End If
            End If

            If Not String.IsNullOrWhiteSpace(navKey) Then
                _formKeys(frm) = navKey
            End If

            AddHandler frm.Shown, Sub(s, e)
                                      Dim k As String = ""
                                      If _formKeys.TryGetValue(frm, k) AndAlso Not String.IsNullOrWhiteSpace(k) Then
                                          RegisterWindowInRegistry(k, frm.Handle, targetPath)
                                      End If
                                  End Sub

            AddHandler frm.FormClosed, Sub(s, e)
                                           UntrackForm(frm)
                                       End Sub
        End Sub

        Public Shared Sub UpdateWorkflowRegistrationKey(wf As DailyWorkflowForm)
            If wf Is Nothing OrElse wf.IsDisposed Then Return
            Dim dk As String = wf.GetNavigationDateKey()
            If String.IsNullOrWhiteSpace(dk) Then Return

            Dim oldKey As String = ""
            If _formKeys.TryGetValue(wf, oldKey) Then
                Dim newKey As String = "workflow:" & dk
                If Not String.Equals(oldKey, newKey, StringComparison.OrdinalIgnoreCase) Then
                    UnregisterWindowInRegistry(oldKey)
                    For Each kv In _workflowForms.Where(Function(p) Object.ReferenceEquals(p.Value, wf)).ToList()
                        _workflowForms.Remove(kv.Key)
                    Next
                    _workflowForms(dk) = wf
                    _formKeys(wf) = newKey
                    If wf.IsHandleCreated Then
                        RegisterWindowInRegistry(newKey, wf.Handle, wf.GetPreferredDateFolderPath())
                    End If
                End If
            Else
                Dim newKey As String = "workflow:" & dk
                _workflowForms(dk) = wf
                _formKeys(wf) = newKey
                If wf.IsHandleCreated Then
                    RegisterWindowInRegistry(newKey, wf.Handle, wf.GetPreferredDateFolderPath())
                End If
            End If
        End Sub

        Private Shared Sub UntrackForm(frm As Form)
            If frm Is Nothing Then Return
            _openForms.Remove(frm)

            Dim navKey As String = ""
            If _formKeys.TryGetValue(frm, navKey) Then
                _formKeys.Remove(frm)
                UnregisterWindowInRegistry(navKey)
            End If

            If Object.ReferenceEquals(_masterForm, frm) Then
                _masterForm = Nothing
            End If

            If TypeOf frm Is DailyWorkflowForm Then
                For Each kv In _workflowForms.Where(Function(p) Object.ReferenceEquals(p.Value, frm)).ToList()
                    _workflowForms.Remove(kv.Key)
                Next
            ElseIf TypeOf frm Is PhotoInfoEditorForm Then
                For Each kv In _editorForms.Where(Function(p) Object.ReferenceEquals(p.Value, frm)).ToList()
                    _editorForms.Remove(kv.Key)
                Next
            End If

            If _context IsNot Nothing Then
                _context.CheckExit()
            End If
        End Sub

        Public Shared Sub BringFormToFront(frm As Form)
            If frm Is Nothing OrElse frm.IsDisposed Then Return
            Try
                If frm.WindowState = FormWindowState.Minimized Then
                    frm.WindowState = FormWindowState.Normal
                End If
                If Not frm.Visible Then
                    frm.Show()
                End If
                frm.BringToFront()
                frm.Activate()
                If frm.IsHandleCreated Then
                    BringHwndToFront(frm.Handle, Process.GetCurrentProcess().Id)
                End If
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "BringFormToFront")
            End Try
        End Sub

        Private Shared Sub BringHwndToFront(hwnd As IntPtr, targetPid As Integer)
            If hwnd = IntPtr.Zero Then Return
            Try
                If targetPid > 0 Then
                    AllowSetForegroundWindow(targetPid)
                End If
                If IsIconic(hwnd) Then
                    ShowWindow(hwnd, SW_RESTORE)
                End If
                BringWindowToTop(hwnd)
                SetForegroundWindow(hwnd)
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' MasterForm を前面復帰または新規起動し、指定撮影日があれば自動選択する
        ''' </summary>
        Public Shared Sub OpenMaster(cfg As AppConfig,
                                     Optional focusDateKeyOrName As String = "",
                                     Optional stageHint As String = "")
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            Dim normDateKey As String = NormalizeDateKeyFromInput(focusDateKeyOrName)

            ' 1. 同一プロセス内に既に MasterForm が開いている場合
            If _masterForm IsNot Nothing AndAlso Not _masterForm.IsDisposed Then
                BringFormToFront(_masterForm)
                If Not String.IsNullOrWhiteSpace(focusDateKeyOrName) Then
                    _masterForm.RequestFocusDate(focusDateKeyOrName, stageHint)
                End If
                Return
            End If

            ' 2. 別プロセスの PhotoTools.exe に MasterForm が開いている場合
            Dim cmd As New WindowNavCommand() With {
                .Action = "focus-date",
                .DateKey = normDateKey,
                .DateName = If(focusDateKeyOrName, ""),
                .StageHint = If(stageHint, "")
            }
            If TryActivateRemoteWindow("master", cmd) Then
                Return
            End If

            ' 3. 未起動の場合は同一プロセス内でモードレス起動
            Dim mf As New MasterForm(effectiveCfg, focusDateKeyOrName, stageHint)
            TrackForm(mf)
            mf.Show()
            BringFormToFront(mf)
        End Sub

        ''' <summary>
        ''' 指定日付フォルダの DailyWorkflowForm を前面復帰または新規起動する
        ''' </summary>
        Public Shared Sub OpenWorkflow(targetFolder As String, cfg As AppConfig)
            If String.IsNullOrWhiteSpace(targetFolder) Then Return
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            Dim dateKey As String = ResolveWorkflowDateKey(targetFolder, effectiveCfg)

            ' 1. 同一プロセス内に同一撮影日の DailyWorkflowForm が開いている場合
            If Not String.IsNullOrWhiteSpace(dateKey) Then
                Dim existingWf As DailyWorkflowForm = Nothing
                If _workflowForms.TryGetValue(dateKey, existingWf) AndAlso existingWf IsNot Nothing AndAlso Not existingWf.IsDisposed Then
                    BringFormToFront(existingWf)
                    existingWf.RefreshFromExternalNavigation()
                    Return
                End If
            End If

            ' 2. 別プロセスに同一撮影日の DailyWorkflowForm が開いている場合
            If Not String.IsNullOrWhiteSpace(dateKey) Then
                Dim cmd As New WindowNavCommand() With {
                    .Action = "refresh",
                    .DateKey = dateKey,
                    .TargetPath = targetFolder
                }
                If TryActivateRemoteWindow("workflow:" & dateKey, cmd) Then
                    Return
                End If
            End If

            ' 3. 未起動の場合は同一プロセス内でモードレス起動
            Dim wf As New DailyWorkflowForm(targetFolder, effectiveCfg)
            TrackForm(wf)
            wf.Show()
            BringFormToFront(wf)
        End Sub

        ''' <summary>
        ''' 指定フォルダの PhotoInfoEditorForm を前面復帰または新規起動する
        ''' </summary>
        Public Shared Sub OpenEditor(targetFolder As String, cfg As AppConfig, Optional initialPersonIndex As Integer = 0)
            If String.IsNullOrWhiteSpace(targetFolder) Then Return
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            Dim normKey As String = ConfigService.NormalizeDirPath(targetFolder)

            ' 1. 同一プロセス内に同一フォルダの Editor が開いている場合
            Dim existingEd As PhotoInfoEditorForm = Nothing
            If _editorForms.TryGetValue(normKey, existingEd) AndAlso existingEd IsNot Nothing AndAlso Not existingEd.IsDisposed Then
                BringFormToFront(existingEd)
                existingEd.SelectPersonIndexIfValid(initialPersonIndex)
                Return
            End If

            ' 2. 別プロセスに同一フォルダの Editor が開いている場合
            If TryActivateRemoteWindow("editor:" & normKey, Nothing) Then
                Return
            End If

            ' 3. 未起動の場合は同一プロセス内でモードレス起動
            Dim ed As New PhotoInfoEditorForm(targetFolder, effectiveCfg, initialPersonIndex)
            TrackForm(ed)
            ed.Show()
            BringFormToFront(ed)
        End Sub

        ''' <summary>
        ''' 被写体プロパティ保存時に関連する日次ワークフローへツリー再読込を通知
        ''' </summary>
        Public Shared Sub NotifyPhotoInfoSaved(dateFolderOrKey As String)
            Dim dk As String = NormalizeDateKeyFromInput(dateFolderOrKey)
            If String.IsNullOrWhiteSpace(dk) Then Return

            Dim existingWf As DailyWorkflowForm = Nothing
            If _workflowForms.TryGetValue(dk, existingWf) AndAlso existingWf IsNot Nothing AndAlso Not existingWf.IsDisposed Then
                existingWf.RefreshFromExternalNavigation()
                Return
            End If

            ' 別プロセスのワークフローにもリフレッシュシグナルを送る（前面復帰はしない）
            TrySendRemoteCommandOnly("workflow:" & dk, New WindowNavCommand() With {
                .Action = "refresh",
                .DateKey = dk
            })
        End Sub

        ''' <summary>
        ''' 日次ワークフローで scene.txt 保存時に、開いている該当撮影日のエディッターへイベント名を反映
        ''' </summary>
        Public Shared Sub NotifySceneSaved(dateFolderOrKey As String, eventName As String, category As String)
            Dim dk As String = NormalizeDateKeyFromInput(dateFolderOrKey)
            If String.IsNullOrWhiteSpace(dk) Then Return
            For Each ed In _editorForms.Values.ToList()
                If ed IsNot Nothing AndAlso Not ed.IsDisposed Then
                    If String.Equals(ed.GetNavigationDateKey(), dk, StringComparison.OrdinalIgnoreCase) Then
                        ed.ApplyExternalSceneUpdate(eventName, category)
                    End If
                End If
            Next
        End Sub

        ''' <summary>
        ''' Step5等でステージ移動が完了した際に開いている MasterForm を再読込
        ''' </summary>
        Public Shared Sub NotifyStageChanged()
            If _masterForm IsNot Nothing AndAlso Not _masterForm.IsDisposed Then
                _masterForm.RequestStageRefresh()
            End If
        End Sub

        ' ====================================================================
        ' クロスプロセス ウィンドウ台帳 ＆ 軽量コマンド通信
        ' ====================================================================

        Private Shared Function LoadRegistrySafe() As List(Of WindowNavEntry)
            Dim list As New List(Of WindowNavEntry)()
            Try
                Dim pathStr As String = GetInstancesFilePath()
                If Not File.Exists(pathStr) Then Return list
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(pathStr)
                If String.IsNullOrWhiteSpace(raw) Then Return list
                Dim parsed As List(Of WindowNavEntry) = JsonSerializer.Deserialize(Of List(Of WindowNavEntry))(raw, _jsonOpts)
                If parsed IsNot Nothing Then list = parsed
            Catch
            End Try
            Return list
        End Function

        Private Shared Sub SaveRegistrySafe(entries As List(Of WindowNavEntry))
            Try
                Dim json As String = JsonSerializer.Serialize(entries, _jsonOpts)
                EncodingHelper.WriteAllTextUtf8BomCrlf(GetInstancesFilePath(), json)
            Catch
            End Try
        End Sub

        Private Shared Function IsEntryAlive(entry As WindowNavEntry) As Boolean
            If entry Is Nothing OrElse entry.Pid <= 0 OrElse entry.Hwnd = 0 Then Return False
            Try
                Dim p As Process = Process.GetProcessById(entry.Pid)
                If p Is Nothing OrElse p.HasExited Then Return False
                Dim myName As String = Process.GetCurrentProcess().ProcessName
                If Not String.Equals(p.ProcessName, myName, StringComparison.OrdinalIgnoreCase) Then Return False
                Dim hwnd As New IntPtr(entry.Hwnd)
                Return IsWindow(hwnd) AndAlso IsWindowVisible(hwnd)
            Catch
                Return False
            End Try
        End Function

        Private Shared Sub RegisterWindowInRegistry(key As String, hwnd As IntPtr, targetPath As String)
            If String.IsNullOrWhiteSpace(key) OrElse hwnd = IntPtr.Zero Then Return
            Try
                Dim myPid As Integer = Process.GetCurrentProcess().Id
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe().Where(Function(x) IsEntryAlive(x)).ToList()
                entries.RemoveAll(Function(x) String.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase))
                entries.Add(New WindowNavEntry() With {
                    .Key = key,
                    .Pid = myPid,
                    .Hwnd = hwnd.ToInt64(),
                    .TargetPath = If(targetPath, ""),
                    .UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                })
                SaveRegistrySafe(entries)
            Catch
            End Try
        End Sub

        Private Shared Sub UnregisterWindowInRegistry(key As String)
            If String.IsNullOrWhiteSpace(key) Then Return
            Try
                Dim myPid As Integer = Process.GetCurrentProcess().Id
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe().Where(Function(x) IsEntryAlive(x)).ToList()
                entries.RemoveAll(Function(x) String.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase) AndAlso x.Pid = myPid)
                SaveRegistrySafe(entries)
            Catch
            End Try
        End Sub

        Private Shared Function TryActivateRemoteWindow(key As String, cmd As WindowNavCommand) As Boolean
            If String.IsNullOrWhiteSpace(key) Then Return False
            Try
                Dim myPid As Integer = Process.GetCurrentProcess().Id
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe()
                Dim alive As New List(Of WindowNavEntry)()
                Dim matched As WindowNavEntry = Nothing
                For Each ent In entries
                    If IsEntryAlive(ent) Then
                        alive.Add(ent)
                        If ent.Pid <> myPid AndAlso String.Equals(ent.Key, key, StringComparison.OrdinalIgnoreCase) Then
                            matched = ent
                        End If
                    End If
                Next
                If alive.Count <> entries.Count Then
                    SaveRegistrySafe(alive)
                End If
                If matched Is Nothing Then Return False

                If cmd IsNot Nothing Then
                    Dim cmdJson As String = JsonSerializer.Serialize(cmd, _jsonOpts)
                    EncodingHelper.WriteAllTextUtf8BomCrlf(GetCommandFilePath(matched.Pid), cmdJson)
                End If
                BringHwndToFront(New IntPtr(matched.Hwnd), matched.Pid)
                Return True
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "TryActivateRemoteWindow")
                Return False
            End Try
        End Function

        Private Shared Sub TrySendRemoteCommandOnly(key As String, cmd As WindowNavCommand)
            If String.IsNullOrWhiteSpace(key) OrElse cmd Is Nothing Then Return
            Try
                Dim myPid As Integer = Process.GetCurrentProcess().Id
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe()
                For Each ent In entries
                    If ent.Pid <> myPid AndAlso String.Equals(ent.Key, key, StringComparison.OrdinalIgnoreCase) AndAlso IsEntryAlive(ent) Then
                        Dim cmdJson As String = JsonSerializer.Serialize(cmd, _jsonOpts)
                        EncodingHelper.WriteAllTextUtf8BomCrlf(GetCommandFilePath(ent.Pid), cmdJson)
                        Exit For
                    End If
                Next
            Catch
            End Try
        End Sub

        Private Shared Sub ProcessIncomingCommands()
            Try
                Dim cmdPath As String = GetCommandFilePath(Process.GetCurrentProcess().Id)
                If Not File.Exists(cmdPath) Then Return

                Dim raw As String = EncodingHelper.ReadAllTextUtf8(cmdPath)
                Try
                    File.Delete(cmdPath)
                Catch
                End Try
                If String.IsNullOrWhiteSpace(raw) Then Return

                Dim cmd As WindowNavCommand = JsonSerializer.Deserialize(Of WindowNavCommand)(raw, _jsonOpts)
                If cmd Is Nothing Then Return

                Select Case If(cmd.Action, "").ToLowerInvariant()
                    Case "focus-date"
                        If _masterForm IsNot Nothing AndAlso Not _masterForm.IsDisposed Then
                            BringFormToFront(_masterForm)
                            Dim targetDate As String = If(Not String.IsNullOrWhiteSpace(cmd.DateName), cmd.DateName, cmd.DateKey)
                            If Not String.IsNullOrWhiteSpace(targetDate) Then
                                _masterForm.RequestFocusDate(targetDate, cmd.StageHint)
                            End If
                        End If
                    Case "refresh"
                        Dim dk As String = NormalizeDateKeyFromInput(cmd.DateKey)
                        Dim wf As DailyWorkflowForm = Nothing
                        If Not String.IsNullOrWhiteSpace(dk) AndAlso _workflowForms.TryGetValue(dk, wf) AndAlso wf IsNot Nothing AndAlso Not wf.IsDisposed Then
                            wf.RefreshFromExternalNavigation()
                        End If
                End Select
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "ProcessIncomingCommands")
            End Try
        End Sub

    End Class

End Namespace
