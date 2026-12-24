Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 Program.vb
'   過去フォルダ Xアカウント発掘ツール（LegacyScanner）のエントリポイント。設定読込・アンインストール分岐・メイン画面起動を担う。
' ============================================================================

Imports System
Imports System.Text
Imports System.Windows.Forms
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Forms

''' <summary>
''' 過去フォルダ Xアカウント発掘ツール（LegacyScanner）のエントリポイント。設定読込・アンインストール分岐・メイン画面起動を担う。
''' </summary>
Public Module Program

    ''' <summary>
    ''' アプリケーションのエントリポイント。起動引数解析・初期設定確認・メイン画面起動を行う。
    ''' </summary>
    <STAThread()>
    Public Sub Main(args As String())
        ' Shift-JIS (CP932) の古いテキストファイル読込に対応
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)

        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)

        AddHandler Application.ThreadException, Sub(sender, e)
                                                    ErrorReportDialog.ShowError(Nothing, "過去フォルダ Xアカウント発掘ツール エラー", "PhotoTools.LegacyScanner", e.Exception, "UI ThreadException")
                                                End Sub

        AddHandler AppDomain.CurrentDomain.UnhandledException, Sub(sender, e)
                                                                   Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
                                                                   If ex IsNot Nothing Then
                                                                       AppLogger.WriteError("PhotoTools.LegacyScanner", ex, "AppDomain UnhandledException")
                                                                   End If
                                                               End Sub

        Dim cfg As AppConfig = ConfigService.Load()
        AppLogger.Configure(cfg.LogDir, cfg.LogRetentionDays)
        AppLogger.Write("PhotoTools.LegacyScanner", "起動: Exe=" & Application.ExecutablePath, "INFO")

        Dim runUninstall As Boolean = False
        Dim quietUninstall As Boolean = False
        If args IsNot Nothing Then
            For Each rawArg In args
                Dim trimmed As String = If(rawArg, "").Trim()
                If String.Equals(trimmed, "--uninstall", StringComparison.OrdinalIgnoreCase) Then
                    runUninstall = True
                ElseIf String.Equals(trimmed, "--quiet", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(trimmed, "/S", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(trimmed, "--silent", StringComparison.OrdinalIgnoreCase) Then
                    quietUninstall = True
                End If
            Next
        End If

        If runUninstall Then
            Dim verObj As Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version
            Dim verStr As String = If(verObj IsNot Nothing, PhotoTools.Core.Services.GitHubUpdateService.FormatVersionShort(verObj), "1.9.8.0")
            UninstallConfirmDialog.RunInteractiveOrQuiet(
                SingleFileInstallerService.AppIdLegacyScanner,
                "過去フォルダ Xアカウント発掘ツール (PhotoTools)",
                verStr,
                quietUninstall)
            Return
        End If

        Application.Run(New MainScannerForm(cfg))
    End Sub

End Module
