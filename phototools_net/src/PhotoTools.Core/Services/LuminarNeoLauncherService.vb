Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Windows.Forms
Imports Microsoft.Win32
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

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
        Private Sub New()
        End Sub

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

        Public Shared Function GetDefaultExeCandidates() As List(Of String)
            Dim list As New List(Of String)()
            Dim pf As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
            Dim pf86 As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            Dim localApp As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)

            If Not String.IsNullOrWhiteSpace(pf) Then
                list.Add(Path.Combine(pf, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            list.Add("C:\Program Files\Skylum\Luminar Neo\Luminar Neo.exe")
            If Not String.IsNullOrWhiteSpace(pf86) Then
                list.Add(Path.Combine(pf86, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            If Not String.IsNullOrWhiteSpace(localApp) Then
                list.Add(Path.Combine(localApp, "Programs", "Skylum", "Luminar Neo", "Luminar Neo.exe"))
                list.Add(Path.Combine(localApp, "Skylum", "Luminar Neo", "Luminar Neo.exe"))
            End If
            Return list
        End Function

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

        Private Shared Function FindExecutableFromRegistry() As String
            Dim roots As RegistryKey() = {Registry.LocalMachine, Registry.CurrentUser}

            ' App Paths チェック
            For Each root In roots
                Try
                    Using k As RegistryKey = root.OpenSubKey("SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Luminar Neo.exe", False)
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

            ' Uninstall キーから Luminar Neo の InstallLocation / DisplayIcon を探索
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
                                        If String.IsNullOrWhiteSpace(disp) OrElse disp.IndexOf("Luminar Neo", StringComparison.OrdinalIgnoreCase) < 0 Then
                                            Continue For
                                        End If

                                        Dim instLoc As String = TryCast(child.GetValue("InstallLocation"), String)
                                        If Not String.IsNullOrWhiteSpace(instLoc) Then
                                            Dim exeFromLoc As String = Path.Combine(instLoc.Trim().Trim(""""c), "Luminar Neo.exe")
                                            If File.Exists(exeFromLoc) Then Return exeFromLoc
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

        Public Shared Function LaunchForDateFolder(rawDateFolder As String,
                                                   importDateFolder As String,
                                                   cfg As AppConfig,
                                                   Optional copyPathToClipboard As Boolean = True,
                                                   Optional clipboardSetter As Action(Of String) = Nothing,
                                                   Optional skipProcessStart As Boolean = False) As LuminarNeoLaunchResult
            Dim res As New LuminarNeoLaunchResult()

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
                res.ErrorMessage = "Luminar Neo.exe が見つかりませんでした。設定画面の「フォルダ・台帳パス」タブで Luminar Neo の実行ファイル (.exe) を指定してください。"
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
                    Dim psi As New ProcessStartInfo() With {
                        .FileName = res.ExePath,
                        .Arguments = """" & res.TargetFolder & """",
                        .WorkingDirectory = res.TargetFolder,
                        .UseShellExecute = False
                    }
                    Process.Start(psi)
                Catch ex As Exception
                    AppLogger.WriteError("LuminarNeoLauncher", ex, "ProcessStart")
                    res.ErrorMessage = "Luminar Neo の起動に失敗しました: " & ex.Message
                    Return res
                End Try
            End If

            res.Success = True
            AppLogger.Write("LuminarNeoLauncher",
                            String.Format("Luminar Neo 起動: Source={0} / Target={1} / Exe={2} / Copied={3}",
                                          res.TargetSourceKind, res.TargetFolder, res.ExePath, res.CopiedToClipboard),
                            "INFO")
            Return res
        End Function
    End Class

End Namespace
