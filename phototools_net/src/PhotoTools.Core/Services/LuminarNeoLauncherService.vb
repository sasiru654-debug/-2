Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LuminarNeoLauncherService.vb
'   Luminar Neo 実行ファイルの検出と対象日付フォルダ指定での安全な起動を行うランチャーサービス（配布モード時は無効化）。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Windows.Forms
Imports Microsoft.Win32
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' Luminar Neo・Launch・結果（LuminarNeoLaunchResult）を表すクラス。
    ''' </summary>
    Public Class LuminarNeoLaunchResult
        Public Property Success As Boolean = False
        Public Property ExePath As String = ""
        Public Property TargetFolder As String = ""
        Public Property TargetSourceKind As String = ""
        Public Property CopiedToClipboard As Boolean = False
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' Luminar Neo の実行ファイル自動検出・対象日付フォルダ解決・起動＋クリップボードコピー補助サービス
    ''' </summary>
    Public NotInheritable Class LuminarNeoLauncherService
        ''' <summary>
        ''' 静的ユーティリティクラス LuminarNeoLauncherService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' 対象・フォルダについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveTargetFolder(rawDateFolder As String, importDateFolder As String) As Tuple(Of String, String)
            Dim rawTrim As String = If(rawDateFolder, "").Trim()
            If Not String.IsNullOrWhiteSpace(rawTrim) AndAlso Directory.Exists(rawTrim) Then
                Return Tuple.Create(rawTrim, "RAW")
            End If

            Dim impTrim As String = If(importDateFolder, "").Trim()
            If Not String.IsNullOrWhiteSpace(impTrim) AndAlso Directory.Exists(impTrim) Then
                Return Tuple.Create(impTrim, "取込元")
            End If

            Return Tuple.Create("", "")
        End Function

        ''' <summary>
        ''' 既定値・実行ファイル・候補一覧について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetDefaultExeCandidates() As List(Of String)
            Dim list As New List(Of String)()
            Dim pf As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            Dim pf86 As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)

            If Not String.IsNullOrWhiteSpace(pf) Then
                list.Add(Path.Combine(pf, "Skylum", "Luminar", "Luminar.exe"))
                list.Add(Path.Combine(pf, "Skylum", "Luminar Neo", "Luminar.exe"))
                list.Add(Path.Combine(pf, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            list.Add("C:\Program Files\Skylum\Luminar\Luminar.exe")
            list.Add("C:\Program Files\Skylum\Luminar Neo\Luminar.exe")
            list.Add("C:\Program Files\Skylum\Luminar Neo\Luminar Neo.exe")
            If Not String.IsNullOrWhiteSpace(pf86) Then
                list.Add(Path.Combine(pf86, "Skylum", "Luminar", "Luminar.exe"))
                list.Add(Path.Combine(pf86, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(localApp) Then
                list.Add(Path.Combine(localApp, "Programs", "Skylum", "Luminar", "Luminar.exe"))
                list.Add(Path.Combine(localApp, "Skylum", "Luminar", "Luminar.exe"))
                list.Add(Path.Combine(localApp, "Programs", "Skylum", "Luminar Neo", "Luminar Neo.exe"))
                list.Add(Path.Combine(localApp, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            Return list
        End Function

        ''' <summary>
        ''' Luminar Neo・プロセス・名称が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsLuminarProcessName(processName As String, Optional configuredExePath As String = "") As Boolean
            Dim name As String = If(processName, "").Trim()
            If String.IsNullOrWhiteSpace(name) Then Return False
            If name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) Then
                name = Path.GetFileNameWithoutExtension(name)
            End If

            If String.Equals(name, "Luminar", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(name, "Luminar Neo", StringComparison.OrdinalIgnoreCase) OrElse
               name.StartsWith("Luminar ", StringComparison.OrdinalIgnoreCase) OrElse
               name.StartsWith("Luminar_", StringComparison.OrdinalIgnoreCase) OrElse
               name.StartsWith("LuminarNeo", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If

            Dim cfgExe As String = If(configuredExePath, "").Trim().Trim(""""c)
            If Not String.IsNullOrWhiteSpace(cfgExe) Then
                Dim cfgName As String = Path.GetFileNameWithoutExtension(cfgExe)
                If Not String.IsNullOrWhiteSpace(cfgName) AndAlso String.Equals(name, cfgName, StringComparison.OrdinalIgnoreCase) Then
                    Return True
                End If
            End If

            Return False
        End Function

        ''' <summary>
        ''' 実行中・Luminar Neo・Processesが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindRunningLuminarProcesses(Optional configuredExePath As String = "") As List(Of Process)
            Dim result As New List(Of Process)()
            Dim allProcs As Process() = Nothing
            Try
                allProcs = Process.GetProcesses()
                For Each p In allProcs
                    Dim matched As Boolean = False
                    Try
                        If IsLuminarProcessName(p.ProcessName, configuredExePath) Then
                            matched = True
                        End If
                    Catch
                        matched = False
                    End Try

                    If matched Then
                        result.Add(p)
                    Else
                        Try
                            p.Dispose()
                        Catch
                        End Try
                    End If
                Next
            Catch
            End Try
            Return result
        End Function

        ''' <summary>
        ''' Gracefully・Close・Luminar Neoについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Public Shared Function TryGracefullyCloseLuminar(Optional configuredExePath As String = "", Optional waitTimeoutMs As Integer = 6000) As Boolean
            Dim procs As List(Of Process) = FindRunningLuminarProcesses(configuredExePath)
            If procs.Count = 0 Then Return True
            Try
                For Each p In procs
                    Try
                        If Not p.HasExited Then
                            p.CloseMainWindow()
                        End If
                    Catch
                    End Try
                Next

                Dim deadline As DateTime = DateTime.UtcNow.AddMilliseconds(Math.Max(500, waitTimeoutMs))
                While DateTime.UtcNow < deadline
                    Dim anyAlive As Boolean = False
                    For Each p In procs
                        Try
                            If Not p.HasExited Then
                                anyAlive = True
                                Exit For
                            End If
                        Catch
                        End Try
                    Next
                    If Not anyAlive Then Return True
                    System.Threading.Thread.Sleep(250)
                End While
                Return False
            Finally
                For Each p In procs
                    Try
                        p.Dispose()
                    Catch
                    End Try
                Next
            End Try
        End Function

        ''' <summary>
        ''' Executable・パスについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveExecutablePath(configuredPath As String) As String
            ' 1) 設定画面での明示指定を最優先
            Dim custom As String = If(configuredPath, "").Trim().Trim(""""c)
            If Not String.IsNullOrWhiteSpace(custom) AndAlso File.Exists(custom) Then
                Return custom
            End If

            ' 2) 既定インストール先候補を探索
            For Each cand In GetDefaultExeCandidates()
                Try
                    If Not String.IsNullOrWhiteSpace(cand) AndAlso File.Exists(cand) Then
                        Return cand
                    End If
                Catch
                End Try
            Next

            ' 3) Windows レジストリ（App Paths / Uninstall）から検出
            Dim regFound As String = FindExecutableFromRegistry()
            If Not String.IsNullOrWhiteSpace(regFound) AndAlso File.Exists(regFound) Then
                Return regFound
            End If

            Return ""
        End Function

        ''' <summary>
        ''' Executable・レジストリが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindExecutableFromRegistry() As String
            Dim roots As RegistryKey() = {Registry.LocalMachine, Registry.CurrentUser}
            Dim appPathExeNames As String() = {"Luminar.exe", "Luminar Neo.exe"}

            ' App Paths チェック
            For Each root In roots
                For Each exeKeyName In appPathExeNames
                    Try
                        Using k As RegistryKey = root.OpenSubKey("SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" & exeKeyName, False)
                            If k IsNot Nothing Then
                                Dim val As String = TryCast(k.GetValue(""), String)
                                If Not String.IsNullOrWhiteSpace(val) Then
                                    Dim clean As String = val.Trim().Trim(""""c)
                                    If File.Exists(clean) Then Return clean
                                End If
                            End If
                        End Using
                    Catch
                    End Try
                Next
            Next

            ' Uninstall キーから Luminar / Luminar Neo の InstallLocation / DisplayIcon を探索
            Dim uninstallSubKeys As String() = {
                "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                "SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            }
            For Each root In roots
                For Each subPath In uninstallSubKeys
                    Try
                        Using parent As RegistryKey = root.OpenSubKey(subPath, False)
                            If parent Is Nothing Then Continue For
                            For Each name In parent.GetSubKeyNames()
                                Try
                                    Using child As RegistryKey = parent.OpenSubKey(name, False)
                                        If child Is Nothing Then Continue For
                                        Dim disp As String = TryCast(child.GetValue("DisplayName"), String)
                                        If String.IsNullOrWhiteSpace(disp) OrElse disp.IndexOf("Luminar", StringComparison.OrdinalIgnoreCase) < 0 Then
                                            Continue For
                                        End If

                                        Dim instLoc As String = TryCast(child.GetValue("InstallLocation"), String)
                                        If Not String.IsNullOrWhiteSpace(instLoc) Then
                                            Dim cleanLoc As String = instLoc.Trim().Trim(""""c)
                                            For Each exeCandName In appPathExeNames
                                                Dim exeFromLoc As String = Path.Combine(cleanLoc, exeCandName)
                                                If File.Exists(exeFromLoc) Then Return exeFromLoc
                                            Next
                                        End If

                                        Dim dispIcon As String = TryCast(child.GetValue("DisplayIcon"), String)
                                        If Not String.IsNullOrWhiteSpace(dispIcon) Then
                                            Dim iconPath As String = dispIcon.Split(","c)(0).Trim().Trim(""""c)
                                            If iconPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(iconPath) Then
                                                Return iconPath
                                            End If
                                        End If
                                    End Using
                                Catch
                                End Try
                            Next
                        End Using
                    Catch
                    End Try
                Next
            Next

            Return ""
        End Function

        ''' <summary>
        ''' Luminar 起動用 ProcessStartInfo を生成する（フォルダ引数渡しは Luminar 側でエラーになるため引数なしで起動）
        ''' </summary>
        Public Shared Function BuildLaunchProcessStartInfo(exePath As String) As ProcessStartInfo
            Dim cleanExe As String = If(exePath, "").Trim().Trim(""""c)
            Dim exeDir As String = ""
            Try
                If Not String.IsNullOrWhiteSpace(cleanExe) Then
                    exeDir = If(Path.GetDirectoryName(cleanExe), "")
                End If
            Catch
            End Try
            Return New ProcessStartInfo() With {
                .FileName = cleanExe,
                .Arguments = "",
                .WorkingDirectory = exeDir,
                .UseShellExecute = True
            }
        End Function

        ''' <summary>
        ''' 撮影日・フォルダについて外部アプリケーションまたは子画面を起動する（外部アプリまたはエクスプローラーを起動・クリップボード操作を行う）。
        ''' </summary>
        Public Shared Function LaunchForDateFolder(rawDateFolder As String,
                                                   importDateFolder As String,
                                                   cfg As AppConfig,
                                                   Optional copyPathToClipboard As Boolean = True,
                                                   Optional clipboardSetter As Action(Of String) = Nothing,
                                                   Optional skipProcessStart As Boolean = False) As LuminarNeoLaunchResult
            Dim res As New LuminarNeoLaunchResult()
            ' Luminar連携が有効な場合（現像ONかつ通常モード）のみ実行する
            If cfg IsNot Nothing AndAlso Not cfg.IsLuminarEnabled Then
                res.ErrorMessage = "現在のモード・設定では Luminar 連携は無効です。"
                Return res
            End If

            Dim resolvedTarget As Tuple(Of String, String) = ResolveTargetFolder(rawDateFolder, importDateFolder)
            res.TargetFolder = resolvedTarget.Item1
            res.TargetSourceKind = resolvedTarget.Item2

            If String.IsNullOrWhiteSpace(res.TargetFolder) Then
                res.ErrorMessage = "現像対象となる日付フォルダ（RAW または 取込元）が見つかりません。"
                Return res
            End If

            Dim configuredExe As String = If(cfg IsNot Nothing, cfg.LuminarNeoExePath, "")
            res.ExePath = ResolveExecutablePath(configuredExe)
            If String.IsNullOrWhiteSpace(res.ExePath) Then
                res.ErrorMessage = "Luminar.exe（または Luminar Neo.exe）が見つかりませんでした。設定画面の「フォルダ・台帳パス」タブで実行ファイル (.exe) を指定してください。"
                Return res
            End If

            If copyPathToClipboard Then
                Try
                    If clipboardSetter IsNot Nothing Then
                        clipboardSetter(res.TargetFolder)
                    Else
                        Clipboard.SetText(res.TargetFolder)
                    End If
                    res.CopiedToClipboard = True
                Catch ex As Exception
                    AppLogger.WriteWarn("LuminarNeoLauncher", "クリップボードコピーに失敗: " & ex.Message)
                    res.CopiedToClipboard = False
                End Try
            End If

            If Not skipProcessStart Then
                Try
                    Dim psi As ProcessStartInfo = BuildLaunchProcessStartInfo(res.ExePath)
                    Process.Start(psi)
                Catch ex As Exception
                    AppLogger.WriteError("LuminarNeoLauncher", ex, "ProcessStart")
                    res.ErrorMessage = "Luminar の起動に失敗しました: " & ex.Message
                    Return res
                End Try
            End If

            res.Success = True
            AppLogger.Write("LuminarNeoLauncher",
                            String.Format("Luminar 起動: Source={0} / Target={1} / Exe={2} / Copied={3}",
                                          res.TargetSourceKind, res.TargetFolder, res.ExePath, res.CopiedToClipboard),
                            "INFO")
            Return res
        End Function
    End Class

End Namespace
