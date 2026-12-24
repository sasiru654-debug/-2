Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 Program.vb
'   PhotoTools 本体のエントリポイント。コマンドライン引数解析（通常起動・フォルダ指定・設定・アンインストール等）、初回ウィザード表示、グローバル例外捕捉を担う。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.App.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

''' <summary>
''' PhotoTools 本体のエントリポイント。コマンドライン引数解析（通常起動・フォルダ指定・設定・アンインストール等）、初回ウィザード表示、グローバル例外捕捉を担う。
''' </summary>
Public Module Program

    ''' <summary>
    ''' アプリケーションのエントリポイント。起動引数解析・初期設定確認・メイン画面起動を行う。
    ''' </summary>
    <STAThread()>
    Public Sub Main(args As String())
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)

        AddHandler Application.ThreadException, Sub(sender, e)
                                                    ErrorReportDialog.ShowError(Nothing, "PhotoTools エラー", "PhotoTools.App", e.Exception, "UI ThreadException")
                                                End Sub

        AddHandler AppDomain.CurrentDomain.UnhandledException, Sub(sender, e)
                                                                   Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
                                                                   If ex IsNot Nothing Then
                                                                       AppLogger.WriteError("PhotoTools.App", ex, "AppDomain UnhandledException")
                                                                   End If
                                                               End Sub

        Dim cfg As AppConfig = ConfigService.Load()
        AppLogger.Write("PhotoTools.App", String.Format("起動: Exe={0} / Ini={1} / LogDir={2} / Args={3}",
                                                        Application.ExecutablePath,
                                                        cfg.IniPath,
                                                        cfg.LogDir,
                                                        If(args IsNot Nothing AndAlso args.Length > 0, String.Join(" ", args), "(なし)")), "INFO")

        ' 実行パスやアイコン定義が変化した場合、有効なOS連携（右クリック / SendTo / プロトコル）を自動再同期
        InstallStateService.SyncRegistrationsIfUpdated(Application.ExecutablePath)

        Dim isMaintenanceExitArg As Boolean = (args IsNot Nothing AndAlso args.Any(Function(x)
                                                                                        Dim lx As String = If(x, "").Trim().ToLowerInvariant()
                                                                                        Return lx = "--uninstall" OrElse lx = "--exit-resident"
                                                                                    End Function))
        Dim isSilentStartupArg As Boolean = (args IsNot Nothing AndAlso args.Any(Function(x)
                                                                                     Dim lx As String = If(x, "").Trim().ToLowerInvariant()
                                                                                     Return lx = "--tray" OrElse lx = "--startup"
                                                                                 End Function))
        If Not isMaintenanceExitArg Then
            InitializeSqliteInBackground(cfg)
            ' 初回機能選択ウィザードは配布モード時のみ表示（通常モードは常にフル機能）
            If Not isSilentStartupArg AndAlso cfg.IsDistributionMode AndAlso Not cfg.FeatureProfileInitialized Then
                Using featureDlg As New FeatureSetupWizardDialog(cfg, isReopenFromSettings:=False, saveImmediately:=True)
                    featureDlg.ShowDialog()
                End Using
                cfg = ConfigService.Load()
            End If
        End If

        If args Is Nothing OrElse args.Length = 0 Then
            AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=True)
            Return
        End If

        Dim mode As String = ""
        Dim targetPath As String = ""
        Dim defaultZipName As String = ""
        Dim focusDate As String = ""
        Dim stageHint As String = ""
        Dim composeLinkType As String = ""
        Dim composePassword As String = ""
        Dim composeExpiry As String = ""
        Dim extraPaths As New List(Of String)()
        Dim forceEditor As Boolean = False
        Dim quietUninstall As Boolean = False

        Dim i As Integer = 0
        While i < args.Length
            Dim a As String = If(args(i), "").Trim()
            Select Case a.ToLowerInvariant()
                Case "--open"
                    mode = "open"
                    If i + 1 < args.Length Then
                        targetPath = args(i + 1)
                        i += 1
                    End If
                Case "--workflow"
                    mode = "workflow"
                    If i + 1 < args.Length Then
                        targetPath = args(i + 1)
                        i += 1
                    End If
                Case "--editor"
                    mode = "editor"
                    If i + 1 < args.Length Then
                        targetPath = args(i + 1)
                        i += 1
                    End If
                Case "--force-editor"
                    forceEditor = True
                Case "--settings"
                    mode = "settings"
                Case "--tray", "--startup"
                    mode = "tray"
                Case "--exit-resident"
                    mode = "exit-resident"
                Case "--setup"
                    mode = "setup"
                Case "--uninstall"
                    mode = "uninstall"
                Case "--quiet", "/s", "--silent"
                    quietUninstall = True
                Case "--gigafile"
                    mode = "gigafile"
                Case "--compose"
                    mode = "compose"
                Case "--link-type"
                    If i + 1 < args.Length Then
                        composeLinkType = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--pw"
                    If i + 1 < args.Length Then
                        composePassword = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--expiry"
                    If i + 1 < args.Length Then
                        composeExpiry = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--zip-name"
                    If i + 1 < args.Length Then
                        defaultZipName = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--sync-excel"
                    mode = "sync-excel"
                Case "--ledger"
                    mode = "ledger"
                Case "--models"
                    mode = "models"
                Case "--excel"
                    If i + 1 < args.Length Then
                        targetPath = args(i + 1).Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--focus-date"
                    If i + 1 < args.Length Then
                        focusDate = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--stage"
                    If i + 1 < args.Length Then
                        stageHint = If(args(i + 1), "").Trim().Trim(""""c)
                        i += 1
                    End If
                Case "--protocol"
                    mode = "protocol"
                    If i + 1 < args.Length Then
                        targetPath = args(i + 1)
                        i += 1
                    End If
                Case Else
                    If Not a.StartsWith("--") Then
                        Dim cleaned As String = a.Trim(""""c)
                        If Not String.IsNullOrWhiteSpace(cleaned) Then
                            extraPaths.Add(cleaned)
                            If String.IsNullOrWhiteSpace(targetPath) Then
                                targetPath = cleaned
                            End If
                        End If
                    End If
            End Select
            i += 1
        End While

        Select Case mode
            Case "uninstall"
                Dim verObj As Version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version
                Dim verStr As String = If(verObj IsNot Nothing, PhotoTools.Core.Services.GitHubUpdateService.FormatVersionShort(verObj), "1.9.8.0")
                Dim uninstallAppId As String = If(cfg.IsEditionLockedThirdParty,
                                                  SingleFileInstallerService.AppIdPhotoToolsPublic,
                                                  SingleFileInstallerService.AppIdPhotoTools)
                Dim uninstallDisplayName As String = If(cfg.IsEditionLockedThirdParty,
                                                        "PhotoTools (配布版)",
                                                        "PhotoTools")
                UninstallConfirmDialog.RunInteractiveOrQuiet(
                    uninstallAppId,
                    uninstallDisplayName,
                    verStr,
                    quietUninstall)
            Case "settings"
                Application.Run(New SettingsForm(cfg))
            Case "tray"
                If cfg.EnableResidentMode Then
                    AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=False)
                Else
                    AppLogger.Write("PhotoTools.App", "常駐モードがOFFのため --tray 起動を終了しました。", "INFO")
                End If
            Case "exit-resident"
                AppWindowManager.RequestRemoteResidentShutdown()
            Case "setup"
                Using setupDlg As New FirstRunSetupDialog(cfg)
                    setupDlg.ShowDialog()
                End Using
            Case "gigafile"
                Dim gigaForm As New GigaFileUploadForm(cfg, extraPaths, defaultZipName)
                gigaForm.OnOpenMessageComposer =
                    Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                        Using compDlg As New MessageComposerForm(folders, cfg, linkType, pw, exp)
                            compDlg.ShowDialog(gigaForm)
                        End Using
                    End Sub
                Application.Run(gigaForm)
            Case "compose"
                Dim composeFolders As New List(Of String)(extraPaths)
                If composeFolders.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(targetPath) Then
                    composeFolders.Add(targetPath)
                End If
                Application.Run(New MessageComposerForm(composeFolders, cfg, composeLinkType, composePassword, composeExpiry))
            Case "workflow"
                AppWindowManager.RunInitialForm(New DailyWorkflowForm(targetPath, cfg))
            Case "editor"
                AppWindowManager.RunInitialForm(New PhotoInfoEditorForm(targetPath, cfg))
            Case "sync-excel"
                Dim res As BackfillHealResult = ExcelLedgerService.InvokeFullBackfillAndHeal(cfg)
                MessageBox.Show(String.Format("台帳自動補完・リンク修復が完了しました。{0}新規: {1}件 / 空欄補完: {2}件 / リンク修復: {3}件 / 合計: {4}行",
                                              ControlChars.CrLf, res.AddedNewRowCount, res.FilledBlankCellCount, res.HealedBrokenLinkCount, res.TotalRowsAfter),
                                "台帳同期完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Case "ledger"
                Application.Run(New LedgerViewerForm(cfg, targetPath))
            Case "models"
                Application.Run(New ModelManagerForm(cfg))
            Case "protocol"
                HandleProtocolUri(targetPath, cfg)
            Case "open", ""
                If String.IsNullOrWhiteSpace(targetPath) AndAlso Not String.IsNullOrWhiteSpace(focusDate) Then
                    AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=True, focusDate:=focusDate, stageHint:=stageHint)
                Else
                    RouteFolderLaunch(targetPath, forceEditor, cfg)
                End If
            Case Else
                AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=True, focusDate:=focusDate, stageHint:=stageHint)
        End Select
    End Sub

    ''' <summary>
    ''' Route・フォルダ・Launchに関する処理を実行する。
    ''' </summary>
    Private Sub RouteFolderLaunch(folderPath As String, forceEditor As Boolean, cfg As AppConfig)
        If String.IsNullOrWhiteSpace(folderPath) Then
            AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=True)
            Return
        End If

        Dim norm As String = ConfigService.NormalizeDirPath(folderPath)
        Dim leaf As String = Path.GetFileName(norm)
        Dim parentDir As String = Path.GetDirectoryName(norm)
        Dim parentLeaf As String = If(String.IsNullOrWhiteSpace(parentDir), "", Path.GetFileName(parentDir))

        ' 日付フォルダ直下かつ親が日付形式でない場合は日次ワークフローへ自動分岐（--force-editor 未指定時）
        If Not forceEditor AndAlso ConfigService.IsDateFolderName(leaf) AndAlso Not ConfigService.IsDateFolderName(parentLeaf) Then
            AppWindowManager.RunInitialForm(New DailyWorkflowForm(norm, cfg))
        Else
            AppWindowManager.RunInitialForm(New PhotoInfoEditorForm(norm, cfg))
        End If
    End Sub

    ''' <summary>
    ''' Protocol・Uriについてイベントまたは要求を処理する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
    ''' </summary>
    Private Sub HandleProtocolUri(rawUri As String, cfg As AppConfig)
        If String.IsNullOrWhiteSpace(rawUri) Then
            AppWindowManager.RunResidentHost(cfg, showMasterOnStart:=True)
            Return
        End If

        Try
            Dim uri As New Uri(rawUri)
            Dim queryStr As String = uri.Query.TrimStart("?"c)
            Dim queryMap As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each pair In queryStr.Split("&"c, StringSplitOptions.RemoveEmptyEntries)
                Dim kv As String() = pair.Split("="c, 2)
                If kv.Length = 2 Then
                    queryMap(Uri.UnescapeDataString(kv(0))) = Uri.UnescapeDataString(kv(1))
                End If
            Next

            Dim pathArg As String = ""
            queryMap.TryGetValue("path", pathArg)

            Select Case uri.Host.ToLowerInvariant()
                Case "explorer"
                    If Not String.IsNullOrWhiteSpace(pathArg) AndAlso Directory.Exists(pathArg) Then
                        Process.Start(New ProcessStartInfo("explorer.exe", """" & pathArg & """") With {.UseShellExecute = True})
                    End If
                Case "workflow"
                    AppWindowManager.RunInitialForm(New DailyWorkflowForm(pathArg, cfg))
                Case "editor"
                    AppWindowManager.RunInitialForm(New PhotoInfoEditorForm(pathArg, cfg))
                Case Else
                    RouteFolderLaunch(pathArg, False, cfg)
            End Select
        Catch ex As Exception
            AppLogger.WriteError("ProtocolRouter", ex, rawUri)
            MessageBox.Show("プロトコルURLの解析に失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    ''' <summary>
    ''' SQLite・バックグラウンドについて初期化して構築する（エラー時はログ記録）。
    ''' </summary>
    Private Sub InitializeSqliteInBackground(cfg As AppConfig)
        Task.Run(Sub()
                     Try
                         DbMigrationService.EnsureInitializedAndMigrated(cfg)
                         SqliteBackupService.EnsureDailyBackup(cfg)
                         HybridSyncService.TryFlushPendingExcelSync(cfg)
                     Catch ex As Exception
                         AppLogger.WriteError("PhotoTools.App", ex, "InitializeSqliteInBackground")
                     End Try
                 End Sub)
    End Sub

End Module
