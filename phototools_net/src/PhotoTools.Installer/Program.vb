Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 Program.vb
'   単体EXEインストーラーのエントリポイント。埋め込みパッケージメタデータ読込、サイレント更新モード、ウィザード画面起動を制御する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Services
Imports PhotoTools.Installer.Forms

''' <summary>
''' 単体EXEインストーラーのエントリポイント。埋め込みパッケージメタデータ読込、サイレント更新モード、ウィザード画面起動を制御する。
''' </summary>
Public Module Program

    ''' <summary>
    ''' アプリケーションのエントリポイント。起動引数解析・初期設定確認・メイン画面起動を行う。
    ''' </summary>
    <STAThread()>
    Public Function Main(args As String()) As Integer
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)

        AppLogger.Configure(AppLogger.ResolveDefaultLogDir())
        AppLogger.Write("PhotoTools.Installer", "インストーラー起動: " & If(args IsNot Nothing AndAlso args.Length > 0, String.Join(" ", args), "(GUIモード)"), "INFO")

        AddHandler Application.ThreadException, Sub(sender, e)
                                                    ErrorReportDialog.ShowError(Nothing, "インストーラー エラー", "PhotoTools.Installer", e.Exception, "UI ThreadException")
                                                End Sub

        AddHandler AppDomain.CurrentDomain.UnhandledException, Sub(sender, e)
                                                                   Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
                                                                   If ex IsNot Nothing Then
                                                                       AppLogger.WriteError("PhotoTools.Installer", ex, "AppDomain UnhandledException")
                                                                   End If
                                                               End Sub

        Dim silent As Boolean = False
        Dim noLaunch As Boolean = False
        Dim overrideDir As String = ""

        If args IsNot Nothing Then
            Dim i As Integer = 0
            While i < args.Length
                Dim a As String = If(args(i), "").Trim()
                If String.Equals(a, "--silent", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(a, "/S", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(a, "-s", StringComparison.OrdinalIgnoreCase) Then
                    silent = True
                ElseIf String.Equals(a, "--no-launch", StringComparison.OrdinalIgnoreCase) Then
                    noLaunch = True
                ElseIf String.Equals(a, "--install-dir", StringComparison.OrdinalIgnoreCase) AndAlso i + 1 < args.Length Then
                    overrideDir = If(args(i + 1), "").Trim().Trim(""""c)
                    i += 1
                End If
                i += 1
            End While
        End If

        Dim meta As InstallerPackageMetadata = InstallerWizardForm.LoadEmbeddedMetadata()
        Dim hasPayload As Boolean = False
        Using checkStream As Stream = InstallerWizardForm.OpenEmbeddedPayloadStream()
            hasPayload = (checkStream IsNot Nothing)
        End Using

        If silent Then
            Return RunSilentInstallOrUpdate(meta, hasPayload, overrideDir, noLaunch)
        End If

        Application.Run(New InstallerWizardForm(meta, hasPayload, overrideDir, noLaunch))
        Return 0
    End Function

    ''' <summary>
    ''' サイレント・インストール・更新について処理を実行する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
    ''' </summary>
    Private Function RunSilentInstallOrUpdate(meta As InstallerPackageMetadata,
                                              hasPayload As Boolean,
                                              overrideDir As String,
                                              noLaunch As Boolean) As Integer
        If Not hasPayload Then
            AppLogger.WriteError("PhotoTools.Installer", New InvalidOperationException("payload.zip が埋め込まれていません。"), "SilentInstall")
            Return 2
        End If

        Dim existing As ExistingInstallInfo = SingleFileInstallerService.DetectExistingInstall(meta)
        Dim mode As InstallerActionMode = SingleFileInstallerService.DetermineActionMode(existing, meta.Version)
        Dim targetDir As String = If(Not String.IsNullOrWhiteSpace(overrideDir),
                                     overrideDir,
                                     If(existing.IsInstalled AndAlso Not String.IsNullOrWhiteSpace(existing.InstallDir),
                                        existing.InstallDir,
                                        SingleFileInstallerService.GetDefaultInstallDir(meta.DefaultInstallFolderName, meta.TargetKind)))

        Dim running As List(Of Process) = SingleFileInstallerService.FindRunningTargetProcesses(meta.MainExeName, targetDir)
        If running.Count > 0 Then
            SingleFileInstallerService.TryCloseProcessesGracefully(running, 5000, forceKillAfterTimeout:=True)
            Threading.Thread.Sleep(400)
        End If

        Dim opts As New InstallExecutionOptions() With {
            .InstallDir = targetDir,
            .CreateDesktopShortcut = True,
            .CreateStartMenuShortcut = True,
            .ApplyOsRegistrations = (mode = InstallerActionMode.FreshInstall)
        }

        Dim res As InstallExecutionResult
        Using payloadStream As Stream = InstallerWizardForm.OpenEmbeddedPayloadStream()
            res = SingleFileInstallerService.ExecuteInstallOrUpdate(payloadStream, meta, existing, opts, Nothing, registerToSystem:=True)
        End Using

        If Not res.Success Then
            AppLogger.WriteError("PhotoTools.Installer", New Exception(res.ErrorMessage), "SilentInstallFailed")
            Return 1
        End If

        If Not noLaunch AndAlso File.Exists(res.MainExePath) Then
            Try
                Process.Start(New ProcessStartInfo(res.MainExePath) With {
                    .UseShellExecute = True,
                    .WorkingDirectory = Path.GetDirectoryName(res.MainExePath)
                })
            Catch
            End Try
        End If
        Return 0
    End Function

End Module
