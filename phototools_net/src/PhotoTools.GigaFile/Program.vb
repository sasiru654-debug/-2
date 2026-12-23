Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Windows.Forms
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Public Module Program

    <STAThread()>
    Public Sub Main(args As String())
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)

        AddHandler Application.ThreadException, Sub(sender, e)
                                                    ErrorReportDialog.ShowError(Nothing, "ギガファイル便アップローダー エラー", "PhotoTools.GigaFile", e.Exception, "UI ThreadException")
                                                End Sub

        AddHandler AppDomain.CurrentDomain.UnhandledException, Sub(sender, e)
                                                                   Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
                                                                   If ex IsNot Nothing Then
                                                                       AppLogger.WriteError("PhotoTools.GigaFile", ex, "AppDomain UnhandledException")
                                                                   End If
                                                               End Sub

        Dim cfg As AppConfig = ConfigService.Load()
        AppLogger.Configure(cfg.LogDir, cfg.LogRetentionDays)
        AppLogger.Write("PhotoTools.GigaFile", String.Format("起動: Exe={0} / LogDir={1} / Args={2}",
                                                             Application.ExecutablePath,
                                                             cfg.LogDir,
                                                             If(args IsNot Nothing AndAlso args.Length > 0, String.Join(" ", args), "(なし)")), "INFO")

        ' ClickOnce 更新で実行パスが変化した場合、有効なOS連携（送る / 右クリック）を自動再同期
        ' ただし既に通常インストール版（D:\PhotoTools 等）が存在する場合は、旧ClickOnce誤起動による連携先の上書きを防止
        Dim skipGigaSyncBecauseStandardInstalled As Boolean = False
        If ConfigService.IsClickOnceExecution() Then
            Dim stdGiga As ExistingInstallInfo = SingleFileInstallerService.DetectExistingInstall(
                New InstallerPackageMetadata() With {
                    .AppId = SingleFileInstallerService.AppIdGigaFile,
                    .TargetKind = "GigaFile",
                    .MainExeName = "GigaFileUploader.exe"
                })
            If stdGiga.IsInstalled AndAlso Not SingleFileInstallerService.IsClickOncePath(stdGiga.InstallDir) Then
                skipGigaSyncBecauseStandardInstalled = True
            End If
        End If
        If Not skipGigaSyncBecauseStandardInstalled Then
            InstallStateService.SyncGigaFileRegistrationsIfUpdated(Application.ExecutablePath)
        End If

        Dim showSetupOnly As Boolean = False
        Dim runUninstall As Boolean = False
        Dim quietUninstall As Boolean = False
        Dim defaultZipName As String = ""
        Dim initialPaths As New List(Of String)()
        If args IsNot Nothing Then
            Dim i As Integer = 0
            While i < args.Length
                Dim trimmed As String = If(args(i), "").Trim()
                If String.Equals(trimmed, "--setup", StringComparison.OrdinalIgnoreCase) Then
                    showSetupOnly = True
                ElseIf String.Equals(trimmed, "--uninstall", StringComparison.OrdinalIgnoreCase) Then
                    runUninstall = True
                ElseIf String.Equals(trimmed, "--quiet", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(trimmed, "/S", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(trimmed, "--silent", StringComparison.OrdinalIgnoreCase) Then
                    quietUninstall = True
                ElseIf String.Equals(trimmed, "--zip-name", StringComparison.OrdinalIgnoreCase) AndAlso i + 1 < args.Length Then
                    defaultZipName = If(args(i + 1), "").Trim().Trim(""""c)
                    i += 1
                ElseIf Not String.IsNullOrWhiteSpace(trimmed) AndAlso Not trimmed.StartsWith("--") Then
                    initialPaths.Add(trimmed.Trim(""""c))
                End If
                i += 1
            End While
        End If

        If runUninstall Then
            Dim verObj As Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version
            Dim verStr As String = If(verObj IsNot Nothing, PhotoTools.Core.Services.GitHubUpdateService.FormatVersionShort(verObj), "1.5.1.0")
            UninstallConfirmDialog.RunInteractiveOrQuiet(
                SingleFileInstallerService.AppIdGigaFile,
                "ギガファイル便アップローダー (PhotoTools)",
                verStr,
                quietUninstall)
            Return
        End If

        If showSetupOnly Then
            Using setupDlg As New GigaFileFirstRunSetupDialog()
                setupDlg.ShowDialog()
            End Using
            Return
        End If

        If initialPaths.Count = 0 AndAlso ConfigService.IsClickOnceExecution() AndAlso Not InstallStateService.LoadGigaFileState().SetupCompleted Then
            Using setupDlg As New GigaFileFirstRunSetupDialog()
                setupDlg.ShowDialog()
            End Using
        End If

        Application.Run(New GigaFileUploadForm(cfg, initialPaths, defaultZipName))
    End Sub

End Module
