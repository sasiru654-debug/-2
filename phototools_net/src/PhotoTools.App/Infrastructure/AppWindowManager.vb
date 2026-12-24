Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 AppWindowManager.vb
'   複数画面（マスター・日次ワークフロー・被写体プロパティ・送付作成・台帳・モデル管理等）の重複起動防止・前面切替・ナビゲーション連携を統括するウィンドウ管理基盤。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Threading
Imports System.Windows.Forms
Imports PhotoTools.App.Forms
Imports PhotoTools.Core.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Infrastructure

    ''' <summary>
    ''' ウィンドウ・Nav・エントリ（WindowNavEntry）を表すクラス。
    ''' </summary>
    Public Class WindowNavEntry
        Public Property Key As String = ""
        Public Property Pid As Integer = 0
        Public Property Hwnd As Long = 0
        Public Property TargetPath As String = ""
        Public Property UpdatedAt As String = ""
    End Class

    ''' <summary>
    ''' ウィンドウ・Nav・コマンド（WindowNavCommand）を表すクラス。
    ''' </summary>
    Public Class WindowNavCommand
        Public Property Action As String = ""
        Public Property DateKey As String = ""
        Public Property DateName As String = ""
        Public Property StageHint As String = ""
        Public Property TargetPath As String = ""
    End Class

    ''' <summary>
    ''' Master / DailyWorkflow / PhotoInfoEditor 間のモードレス画面遷移・二重起動防止・
    ''' システムトレイ常駐ホスト・クロスプロセス前面復帰と撮影日フォーカス連携を統括するウィンドウ管理ハブ
    ''' </summary>
    Public NotInheritable Class AppWindowManager

        Public Const ResidentMutexName As String = "Local\PhotoTools_Net_ResidentHost_V1"
        Public Const ResidentHostRegistryKey As String = "resident-host"

        Private Const SW_RESTORE As Integer = 9

        ''' <summary>
        ''' Windows ネイティブ API「ShowWindow」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function ShowWindow(hWnd As IntPtr, nCmdShow As Integer) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「IsIconic」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function IsIconic(hWnd As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「IsWindow」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function IsWindow(hWnd As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「IsWindowVisible」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function IsWindowVisible(hWnd As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「SetForegroundWindow」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function SetForegroundWindow(hWnd As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「BringWindowToTop」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function BringWindowToTop(hWnd As IntPtr) As Boolean
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「AllowSetForegroundWindow」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll")>
        Private Shared Function AllowSetForegroundWindow(dwProcessId As Integer) As Boolean
        End Function

        ''' <summary>
        ''' 複数・ウィンドウ・コンテキスト（MultiWindowContext）を表すクラス。
        ''' </summary>
        Private NotInheritable Class MultiWindowContext
            Inherits ApplicationContext

            Private ReadOnly _cmdTimer As System.Windows.Forms.Timer

            ''' <summary>
            ''' MultiWindowContext のインスタンスを既定設定で初期化する。
            ''' </summary>
            Public Sub New()
                _cmdTimer = New System.Windows.Forms.Timer() With {.Interval = 400}
                AddHandler _cmdTimer.Tick, Sub(s, e) ProcessIncomingCommands()
                _cmdTimer.Start()
            End Sub

            ''' <summary>
            ''' Exitが条件や状態を判定する。
            ''' </summary>
            Public Sub CheckExit()
                If _openForms.Count = 0 Then
                    If _isResidentHostOwner AndAlso _residentEnabled AndAlso Not _forceExitRequested Then
                        ShowTrayResidentBalloonOnce()
                        Return
                    End If

                    Try
                        _cmdTimer.Stop()
                        _cmdTimer.Dispose()
                    Catch
                    End Try
                    Try
                        MegaBackgroundQueueService.Shutdown()
                    Catch
                    End Try
                    Try
                        HybridSyncService.FlushPendingExcelOnShutdown(_residentCfg)
                    Catch
                    End Try
                    CleanupResidentResources()
                    ExitThread()
                End If
            End Sub

            ''' <summary>
            ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
            ''' </summary>
            Protected Overrides Sub Dispose(disposing As Boolean)
                If disposing Then
                    Try
                        _cmdTimer.Stop()
                        _cmdTimer.Dispose()
                    Catch
                    End Try
                    CleanupResidentResources()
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
        Private Shared ReadOnly _activeArchiveMoves As New Dictionary(Of ArchiveMoveProgressDialog, HashSet(Of String))()

        Private Shared _residentMutex As Mutex = Nothing
        Private Shared _isResidentHostOwner As Boolean = False
        Private Shared _residentEnabled As Boolean = False
        Private Shared _forceExitRequested As Boolean = False
        Private Shared _residentCfg As AppConfig = Nothing
        Private Shared _backgroundHost As ResidentBackgroundHost = Nothing
        Private Shared _trayIcon As NotifyIcon = Nothing
        Private Shared _trayMenu As ContextMenuStrip = Nothing
        Private Shared _aboutDialog As AboutDialog = Nothing
        Private Shared _mnuResidentToggle As ToolStripMenuItem = Nothing
        Private Shared _mnuStartupToggle As ToolStripMenuItem = Nothing
        Private Shared _shownTrayBalloonOnce As Boolean = False

        ''' <summary>
        ''' 静的ユーティリティクラス AppWindowManager の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' Nav・ディレクトリについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetNavDir() As String
            Dim dir As String = Path.Combine(ConfigService.GetPersistentAppDataDir(), "window_nav")
            If Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Return dir
        End Function

        ''' <summary>
        ''' Instances・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetInstancesFilePath() As String
            Return Path.Combine(GetNavDir(), "net_instances.json")
        End Function

        ''' <summary>
        ''' コマンド・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetCommandFilePath(pid As Integer) As String
            Return Path.Combine(GetNavDir(), String.Format("net_cmd_{0}.json", pid))
        End Function

        ''' <summary>
        ''' Initial・フォームについて処理を実行する。
        ''' </summary>
        Public Shared Sub RunInitialForm(initialForm As Form)
            If initialForm Is Nothing Then Return
            _context = New MultiWindowContext()
            TrackForm(initialForm)
            initialForm.Show()
            Application.Run(_context)
        End Sub

        ''' <summary>
        ''' 単一インスタンスのシステムトレイ常駐ホストを起動する（既に常駐中の場合は既存ホストへ前面表示を委譲）
        ''' </summary>
        Public Shared Sub RunResidentHost(cfg As AppConfig,
                                          showMasterOnStart As Boolean,
                                          Optional focusDate As String = "",
                                          Optional stageHint As String = "")
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            Dim createdNew As Boolean = False
            Dim mtx As Mutex = Nothing
            Try
                mtx = New Mutex(True, ResidentMutexName, createdNew)
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "RunResidentHost.Mutex")
                createdNew = False
            End Try

            If Not createdNew Then
                Try
                    If mtx IsNot Nothing Then mtx.Dispose()
                Catch
                End Try

                If showMasterOnStart Then
                    Dim cmd As New WindowNavCommand() With {
                        .Action = "open-master",
                        .DateKey = NormalizeDateKeyFromInput(focusDate),
                        .DateName = If(focusDate, ""),
                        .StageHint = If(stageHint, "")
                    }
                    If TrySendRemoteCommandOnly(ResidentHostRegistryKey, cmd) Then
                        AppLogger.Write("AppWindowManager", "既存の常駐ホストへマスター画面表示を委譲しました。", "INFO")
                        Return
                    End If
                    If TryActivateRemoteWindow("master", New WindowNavCommand() With {
                        .Action = "focus-date",
                        .DateKey = NormalizeDateKeyFromInput(focusDate),
                        .DateName = If(focusDate, ""),
                        .StageHint = If(stageHint, "")
                    }) Then
                        Return
                    End If

                    ' 既存ホストが終了直前だった場合などのフォールバック
                    Thread.Sleep(250)
                    RunInitialForm(New MasterForm(effectiveCfg, focusDate, stageHint))
                Else
                    AppLogger.Write("AppWindowManager", "既に常駐ホストが起動中のため、トレイ自動起動をスキップしました。", "INFO")
                End If
                Return
            End If

            _residentMutex = mtx
            _isResidentHostOwner = True
            _forceExitRequested = False
            _shownTrayBalloonOnce = False
            _residentCfg = effectiveCfg
            _residentEnabled = effectiveCfg.EnableResidentMode

            If Not showMasterOnStart AndAlso Not _residentEnabled Then
                AppLogger.Write("AppWindowManager", "常駐モードがOFFのため、トレイ自動起動を終了しました。", "INFO")
                CleanupResidentResources()
                Return
            End If

            _context = New MultiWindowContext()
            RegisterWindowInRegistry(ResidentHostRegistryKey, IntPtr.Zero, Application.ExecutablePath)
            ConfigureResidentHostState(effectiveCfg)

            If showMasterOnStart Then
                Dim mf As New MasterForm(effectiveCfg, focusDate, stageHint)
                TrackForm(mf)
                mf.Show()
                BringFormToFront(mf)
            Else
                AppLogger.Write("AppWindowManager", "Windows 起動時／トレイ指定で常駐待機を開始しました。", "INFO")
            End If

            Try
                Application.Run(_context)
            Finally
                CleanupResidentResources()
            End Try
        End Sub

        ''' <summary>
        ''' 設定変更時にシステムトレイ常駐・バックグラウンドホストの有効/無効を即時反映する
        ''' </summary>
        Public Shared Sub ApplyResidentSettings(cfg As AppConfig)
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            _residentCfg = effectiveCfg

            If _isResidentHostOwner Then
                ConfigureResidentHostState(effectiveCfg)
                If Not _residentEnabled AndAlso _openForms.Count = 0 AndAlso _context IsNot Nothing Then
                    _context.CheckExit()
                End If
            Else
                TrySendRemoteCommandOnly(ResidentHostRegistryKey, New WindowNavCommand() With {
                    .Action = "reload-resident"
                })
            End If
        End Sub

        ''' <summary>
        ''' 常駐ホスト（自プロセスまたは別プロセス）が現在稼働中かを返す
        ''' </summary>
        Public Shared Function IsResidentHostRunning() As Boolean
            If _isResidentHostOwner AndAlso _residentEnabled Then Return True
            Try
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe()
                For Each ent In entries
                    If String.Equals(ent.Key, ResidentHostRegistryKey, StringComparison.OrdinalIgnoreCase) AndAlso IsEntryAlive(ent) Then
                        Return True
                    End If
                Next
            Catch
            End Try
            Return False
        End Function

        ''' <summary>
        ''' 実行中の常駐ホストへ完全終了コマンドを送信する（アップデータ・CLI --exit-resident 用）
        ''' </summary>
        Public Shared Function RequestRemoteResidentShutdown() As Boolean
            If _isResidentHostOwner Then
                RequestFullExit()
                Return True
            End If
            Return TrySendRemoteCommandOnly(ResidentHostRegistryKey, New WindowNavCommand() With {
                .Action = "shutdown"
            })
        End Function

        ''' <summary>
        ''' リクエスト・完全・Exitに関する処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Sub RequestFullExit()
            _forceExitRequested = True
            Dim snapshot As List(Of Form) = _openForms.ToList()
            For Each frm In snapshot
                Try
                    If frm IsNot Nothing AndAlso Not frm.IsDisposed Then
                        frm.Close()
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("AppWindowManager", ex, "RequestFullExit.CloseForm")
                End Try
            Next

            If _openForms.Count > 0 Then
                ' 処理中フォーム等が閉じるのをキャンセルした場合は常駐を維持
                _forceExitRequested = False
                Return
            End If

            If _context IsNot Nothing Then
                _context.CheckExit()
            End If
        End Sub

        ''' <summary>
        ''' 常駐・バックグラウンドホスト・状態について設定値を構成・適用する（settings.ini を読込）。
        ''' </summary>
        Private Shared Sub ConfigureResidentHostState(cfg As AppConfig)
            If Not _isResidentHostOwner Then Return
            Dim effectiveCfg As AppConfig = If(cfg, ConfigService.Load())
            _residentCfg = effectiveCfg
            _residentEnabled = effectiveCfg.EnableResidentMode

            If _residentEnabled Then
                EnsureTrayIcon()
                If _trayIcon IsNot Nothing Then
                    _trayIcon.Visible = True
                End If
                EnsureBackgroundHostStarted(effectiveCfg)
                UpdateTrayMenuCheckedState()
                AppLogger.Write("AppWindowManager", "システムトレイ常駐モードを有効化しました。", "INFO")
            Else
                StopAndDisposeBackgroundHost()
                HideAndDisposeTrayIcon()
                AppLogger.Write("AppWindowManager", "システムトレイ常駐モードを無効化しました（ウィンドウ終了時にアプリも終了します）。", "INFO")
            End If
        End Sub

        ''' <summary>
        ''' バックグラウンド・バックグラウンドホスト・Startedについて必要に応じて生成・確保する（エラー時はログ記録）。
        ''' </summary>
        Private Shared Sub EnsureBackgroundHostStarted(cfg As AppConfig)
            Try
                If _backgroundHost Is Nothing Then
                    _backgroundHost = New ResidentBackgroundHost(cfg)
                    _backgroundHost.RegisterDefaultTasks()
                    _backgroundHost.Start(cfg)
                Else
                    _backgroundHost.ReloadConfig(cfg)
                    If Not _backgroundHost.IsRunning Then
                        _backgroundHost.Start(cfg)
                    End If
                End If
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "EnsureBackgroundHostStarted")
            End Try
        End Sub

        ''' <summary>
        ''' Dispose・バックグラウンド・バックグラウンドホストについて処理・監視・タイマーを停止する（エラー時はログ記録）。
        ''' </summary>
        Private Shared Sub StopAndDisposeBackgroundHost()
            If _backgroundHost Is Nothing Then Return
            Try
                _backgroundHost.Dispose()
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "StopAndDisposeBackgroundHost")
            Finally
                _backgroundHost = Nothing
            End Try
        End Sub

        ''' <summary>
        ''' Tray・アイコンについて必要に応じて生成・確保する（settings.ini を読込）。
        ''' </summary>
        Private Shared Sub EnsureTrayIcon()
            If _trayIcon IsNot Nothing Then Return

            Dim menu As New ContextMenuStrip()
            AddHandler menu.Opening, Sub(s, e) UpdateTrayMenuCheckedState()

            Dim mnuOpenMaster As New ToolStripMenuItem("マスター画面を開く")
            mnuOpenMaster.Font = New Font(mnuOpenMaster.Font, FontStyle.Bold)
            AddHandler mnuOpenMaster.Click, Sub(s, e) OpenMaster(ConfigService.Load())

            Dim mnuOpenLedger As New ToolStripMenuItem("台帳ツリービューアを開く")
            AddHandler mnuOpenLedger.Click, Sub(s, e) OpenLedgerViewerFromTray()

            Dim mnuOpenModels As New ToolStripMenuItem("モデル管理を開く")
            AddHandler mnuOpenModels.Click, Sub(s, e) OpenModelManagerFromTray()

            Dim mnuOpenGiga As New ToolStripMenuItem("ギガファイル便アップローダーを開く")
            AddHandler mnuOpenGiga.Click, Sub(s, e) OpenGigaFileFromTray()

            Dim mnuSettings As New ToolStripMenuItem("設定...")
            AddHandler mnuSettings.Click, Sub(s, e) OpenSettingsFromTray()

            Dim mnuLogs As New ToolStripMenuItem("動作・エラーログ確認...")
            AddHandler mnuLogs.Click, Sub(s, e) OpenLogsFromTray()

            _mnuResidentToggle = New ToolStripMenuItem("常駐モードを有効にする") With {
                .CheckOnClick = False
            }
            AddHandler _mnuResidentToggle.Click, Sub(s, e) ToggleResidentModeFromTray()

            _mnuStartupToggle = New ToolStripMenuItem("Windows 起動時に自動起動") With {
                .CheckOnClick = False
            }
            AddHandler _mnuStartupToggle.Click, Sub(s, e) ToggleWindowsStartupFromTray()

            Dim mnuHelp As New ToolStripMenuItem("ヘルプ / 説明書...")
            AddHandler mnuHelp.Click, Sub(s, e) OpenHelpCenter(HelpContentService.TopicOverview, False, Nothing)

            Dim mnuAbout As New ToolStripMenuItem("バージョン情報...")
            AddHandler mnuAbout.Click, Sub(s, e) OpenAboutDialog(Nothing)

            Dim mnuExit As New ToolStripMenuItem("PhotoTools を完全終了")
            AddHandler mnuExit.Click, Sub(s, e) RequestFullExit()

            menu.Items.Add(mnuOpenMaster)
            menu.Items.Add(mnuOpenLedger)
            menu.Items.Add(mnuOpenModels)
            menu.Items.Add(mnuOpenGiga)
            menu.Items.Add(New ToolStripSeparator())
            menu.Items.Add(mnuSettings)
            menu.Items.Add(mnuLogs)
            menu.Items.Add(New ToolStripSeparator())
            menu.Items.Add(_mnuResidentToggle)
            menu.Items.Add(_mnuStartupToggle)
            menu.Items.Add(New ToolStripSeparator())
            menu.Items.Add(mnuHelp)
            menu.Items.Add(mnuAbout)
            menu.Items.Add(New ToolStripSeparator())
            menu.Items.Add(mnuExit)

            Dim trayIco As Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
            If trayIco Is Nothing Then
                trayIco = SystemIcons.Application
            End If

            _trayMenu = menu
            _trayIcon = New NotifyIcon() With {
                .Icon = trayIco,
                .Text = "PhotoTools (常駐中)",
                .ContextMenuStrip = _trayMenu,
                .Visible = False
            }
            AddHandler _trayIcon.MouseClick, Sub(s, e)
                                                 If e.Button = MouseButtons.Left Then
                                                     OpenMaster(ConfigService.Load())
                                                 End If
                                             End Sub
        End Sub

        ''' <summary>
        ''' Tray・メニュー・Checked・状態について状態を最新の内容へ更新する。
        ''' </summary>
        Private Shared Sub UpdateTrayMenuCheckedState()
            Try
                If _mnuResidentToggle IsNot Nothing Then
                    _mnuResidentToggle.Checked = _residentEnabled
                End If
                If _mnuStartupToggle IsNot Nothing Then
                    _mnuStartupToggle.Checked = OsRegistrationService.IsWindowsStartupRegistered()
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Tray・常駐・Balloon・Onceについて画面・ダイアログ・表示要素を表示する。
        ''' </summary>
        Private Shared Sub ShowTrayResidentBalloonOnce()
            If _shownTrayBalloonOnce Then Return
            If _trayIcon Is Nothing OrElse Not _trayIcon.Visible Then Return
            If _residentCfg IsNot Nothing AndAlso Not _residentCfg.ShowTrayBalloon Then Return
            Try
                _shownTrayBalloonOnce = True
                _trayIcon.ShowBalloonTip(
                    2500,
                    "PhotoTools はトレイに常駐しています",
                    "アイコンをクリックするとマスター画面を再表示できます。右クリックから常駐OFF・完全終了も可能です。",
                    ToolTipIcon.Info)
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Dispose・Tray・アイコンについて表示要素を非表示にする。
        ''' </summary>
        Private Shared Sub HideAndDisposeTrayIcon()
            If _trayIcon IsNot Nothing Then
                Try
                    _trayIcon.Visible = False
                    _trayIcon.Dispose()
                Catch
                Finally
                    _trayIcon = Nothing
                End Try
            End If
            If _trayMenu IsNot Nothing Then
                Try
                    _trayMenu.Dispose()
                Catch
                Finally
                    _trayMenu = Nothing
                    _mnuResidentToggle = Nothing
                    _mnuStartupToggle = Nothing
                End Try
            End If
        End Sub

        ''' <summary>
        ''' 常駐・Resourcesについて一時ファイルや不要データを清掃する。
        ''' </summary>
        Private Shared Sub CleanupResidentResources()
            StopAndDisposeBackgroundHost()
            HideAndDisposeTrayIcon()

            If _isResidentHostOwner Then
                UnregisterWindowInRegistry(ResidentHostRegistryKey)
                _isResidentHostOwner = False
            End If

            If _residentMutex IsNot Nothing Then
                Try
                    _residentMutex.ReleaseMutex()
                Catch
                End Try
                Try
                    _residentMutex.Dispose()
                Catch
                Finally
                    _residentMutex = Nothing
                End Try
            End If
        End Sub

        ''' <summary>
        ''' 管理台帳・ビューア・Trayについて対象フォルダ・画面・外部ツールを開く（settings.ini を読込）。
        ''' </summary>
        Private Shared Sub OpenLedgerViewerFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Dim frm As New LedgerViewerForm(cfg)
                TrackForm(frm)
                frm.Show()
                BringFormToFront(frm)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "台帳ビューア起動エラー", "AppWindowManager", ex, "OpenLedgerViewerFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' モデル（被写体）・管理・Trayについて対象フォルダ・画面・外部ツールを開く（settings.ini を読込）。
        ''' </summary>
        Private Shared Sub OpenModelManagerFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Dim frm As New ModelManagerForm(cfg)
                TrackForm(frm)
                frm.Show()
                BringFormToFront(frm)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "モデル管理起動エラー", "AppWindowManager", ex, "OpenModelManagerFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' ギガファイル便・Trayについて対象フォルダ・画面・外部ツールを開く（GigaFileUploadForm を開く・settings.ini を読込）。
        ''' </summary>
        Private Shared Sub OpenGigaFileFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Dim gigaForm As New GigaFileUploadForm(cfg, New List(Of String)(), "")
                gigaForm.OnOpenMessageComposer =
                    Sub(folders As List(Of String), linkType As String, pw As String, exp As String)
                        Using compDlg As New MessageComposerForm(folders, cfg, linkType, pw, exp)
                            compDlg.ShowDialog(gigaForm)
                        End Using
                    End Sub
                TrackForm(gigaForm)
                gigaForm.Show()
                BringFormToFront(gigaForm)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "ギガファイル便起動エラー", "AppWindowManager", ex, "OpenGigaFileFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' 設定・Trayについて対象フォルダ・画面・外部ツールを開く（SettingsForm を開く・settings.ini を読込）。
        ''' </summary>
        Private Shared Sub OpenSettingsFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Using dlg As New SettingsForm(cfg)
                    If dlg.ShowDialog() = DialogResult.OK Then
                        Dim reloaded As AppConfig = ConfigService.Load(cfg.IniPath)
                        ApplyResidentSettings(reloaded)
                    End If
                End Using
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "設定画面エラー", "AppWindowManager", ex, "OpenSettingsFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' Logs・Trayについて対象フォルダ・画面・外部ツールを開く（LogViewerDialog を開く）。
        ''' </summary>
        Private Shared Sub OpenLogsFromTray()
            Try
                Using dlg As New LogViewerDialog()
                    dlg.ShowDialog()
                End Using
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "ログ表示エラー", "AppWindowManager", ex, "OpenLogsFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' ヘルプ・Centerについて対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Public Shared Sub OpenHelpCenter(
            Optional topicId As String = HelpContentService.TopicOverview,
            Optional openDetailed As Boolean = False,
            Optional owner As IWin32Window = Nothing)
            Try
                HelpCenterForm.ShowTopic(topicId, openDetailed, owner)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "ヘルプ表示エラー", "AppWindowManager", ex, "OpenHelpCenter")
            End Try
        End Sub

        ''' <summary>
        ''' About・ダイアログについて対象フォルダ・画面・外部ツールを開く（AboutDialog を開く）。
        ''' </summary>
        Public Shared Sub OpenAboutDialog(
            Optional owner As IWin32Window = Nothing,
            Optional preCheckedResult As GitHubUpdateCheckResult = Nothing,
            Optional startDownloadOnShown As Boolean = False)
            Try
                If _aboutDialog IsNot Nothing AndAlso Not _aboutDialog.IsDisposed Then
                    BringFormToFront(_aboutDialog)
                    Return
                End If

                Using dlg As New AboutDialog(preCheckedResult, startDownloadOnShown)
                    _aboutDialog = dlg
                    Try
                        If owner IsNot Nothing Then
                            dlg.StartPosition = FormStartPosition.CenterParent
                            dlg.ShowDialog(owner)
                        Else
                            dlg.StartPosition = FormStartPosition.CenterScreen
                            dlg.ShowDialog()
                        End If
                    Finally
                        If Object.ReferenceEquals(_aboutDialog, dlg) Then
                            _aboutDialog = Nothing
                        End If
                    End Try
                End Using
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "バージョン情報表示エラー", "AppWindowManager", ex, "OpenAboutDialog")
            End Try
        End Sub

        ''' <summary>
        ''' 常駐・モード・Trayについて有効/無効または表示状態を反転切替する（settings.ini へ保存）。
        ''' </summary>
        Private Shared Sub ToggleResidentModeFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Dim nextEnabled As Boolean = Not cfg.EnableResidentMode
                cfg.EnableResidentMode = nextEnabled
                If Not nextEnabled Then
                    cfg.StartWithWindows = False
                    OsRegistrationService.UnregisterWindowsStartup()
                    InstallStateService.RecordManualToggle(Application.ExecutablePath, enableWindowsStartup:=False)
                End If
                ConfigService.Save(cfg)
                ApplyResidentSettings(cfg)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "常駐モード切替エラー", "AppWindowManager", ex, "ToggleResidentModeFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' Windows・Startup・Trayについて有効/無効または表示状態を反転切替する（settings.ini へ保存）。
        ''' </summary>
        Private Shared Sub ToggleWindowsStartupFromTray()
            Try
                Dim cfg As AppConfig = ConfigService.Load()
                Dim nextStartup As Boolean = Not OsRegistrationService.IsWindowsStartupRegistered()
                If nextStartup Then
                    OsRegistrationService.RegisterWindowsStartup(Application.ExecutablePath)
                    cfg.StartWithWindows = True
                    cfg.EnableResidentMode = True
                Else
                    OsRegistrationService.UnregisterWindowsStartup()
                    cfg.StartWithWindows = False
                End If
                ConfigService.Save(cfg)
                InstallStateService.RecordManualToggle(Application.ExecutablePath, enableWindowsStartup:=nextStartup)
                ApplyResidentSettings(cfg)
            Catch ex As Exception
                ErrorReportDialog.ShowError(Nothing, "自動起動設定エラー", "AppWindowManager", ex, "ToggleWindowsStartupFromTray")
            End Try
        End Sub

        ''' <summary>
        ''' 撮影日・キー・Inputについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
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

        ''' <summary>
        ''' ワークフロー・撮影日・キーについて対象パスや設定値を解決する（settings.ini を読込）。
        ''' </summary>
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

        ''' <summary>
        ''' Track・フォームに関する処理を実行する。
        ''' </summary>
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

        ''' <summary>
        ''' ワークフロー・Registration・キーについて状態を最新の内容へ更新する。
        ''' </summary>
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

        ''' <summary>
        ''' PhotoInfoEditorForm のフォルダ切替・リネーム後にウィンドウ登録キーを最新フォルダへ更新する
        ''' </summary>
        Public Shared Sub UpdateEditorRegistrationKey(ed As PhotoInfoEditorForm)
            If ed Is Nothing OrElse ed.IsDisposed Then Return
            Dim fp As String = ed.GetNavigationFolderKey()
            If String.IsNullOrWhiteSpace(fp) Then Return

            Dim newKey As String = "editor:" & fp
            Dim oldKey As String = ""
            If _formKeys.TryGetValue(ed, oldKey) Then
                If Not String.Equals(oldKey, newKey, StringComparison.OrdinalIgnoreCase) Then
                    UnregisterWindowInRegistry(oldKey)
                    For Each kv In _editorForms.Where(Function(p) Object.ReferenceEquals(p.Value, ed)).ToList()
                        _editorForms.Remove(kv.Key)
                    Next
                    _editorForms(fp) = ed
                    _formKeys(ed) = newKey
                    If ed.IsHandleCreated Then
                        RegisterWindowInRegistry(newKey, ed.Handle, fp)
                    End If
                End If
            Else
                _editorForms(fp) = ed
                _formKeys(ed) = newKey
                If ed.IsHandleCreated Then
                    RegisterWindowInRegistry(newKey, ed.Handle, fp)
                End If
            End If
        End Sub

        ''' <summary>
        ''' 移動先フォルダが別のプロパティウィンドウで既に開かれている場合は前面復帰して True を返す
        ''' </summary>
        Public Shared Function TryFocusOtherEditorForFolder(currentEditor As PhotoInfoEditorForm, targetFolder As String) As Boolean
            Dim normKey As String = ConfigService.NormalizeDirPath(targetFolder)
            If String.IsNullOrWhiteSpace(normKey) Then Return False

            For Each kv In _editorForms.ToList()
                Dim ed As PhotoInfoEditorForm = kv.Value
                If ed Is Nothing OrElse ed.IsDisposed OrElse Object.ReferenceEquals(ed, currentEditor) Then Continue For
                If String.Equals(kv.Key, normKey, StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(ed.GetNavigationFolderKey(), normKey, StringComparison.OrdinalIgnoreCase) Then
                    BringFormToFront(ed)
                    Return True
                End If
            Next

            If TryActivateRemoteWindow("editor:" & normKey, Nothing) Then
                Return True
            End If

            Return False
        End Function

        ''' <summary>
        ''' Untrack・フォームに関する処理を実行する。
        ''' </summary>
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
            ElseIf TypeOf frm Is ArchiveMoveProgressDialog Then
                Dim dlg As ArchiveMoveProgressDialog = DirectCast(frm, ArchiveMoveProgressDialog)
                If _activeArchiveMoves.ContainsKey(dlg) Then
                    _activeArchiveMoves.Remove(dlg)
                End If
            End If

            If _context IsNot Nothing Then
                _context.CheckExit()
            End If
        End Sub

        ''' <summary>
        ''' Bring・フォーム・Frontに関する処理を実行する（エラー時はログ記録）。
        ''' </summary>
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

        ''' <summary>
        ''' Bring・Hwnd・Frontに関する処理を実行する。
        ''' </summary>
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

            ' 3. 別プロセスで常駐ホストが待機中の場合はそちらで MasterForm を開く
            If Not _isResidentHostOwner Then
                Dim openCmd As New WindowNavCommand() With {
                    .Action = "open-master",
                    .DateKey = normDateKey,
                    .DateName = If(focusDateKeyOrName, ""),
                    .StageHint = If(stageHint, "")
                }
                If TrySendRemoteCommandOnly(ResidentHostRegistryKey, openCmd) Then
                    Return
                End If
            End If

            ' 4. 未起動の場合は同一プロセス内でモードレス起動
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

            ' アーカイブ移動中の日付フォルダは衝突防止のため完了後オープンを案内
            If Not String.IsNullOrWhiteSpace(dateKey) AndAlso IsDateMoving(dateKey) Then
                Dim activeDlg As ArchiveMoveProgressDialog = FindActiveMoveDialogForDate(dateKey)
                MessageBox.Show(
                    String.Format("撮影日「{0}」は現在アーカイブ移動を実行中のため、完了後に開いてください。{1}（他の撮影日や台帳ビューア・モデル管理などはそのまま操作できます）",
                                  dateKey, Environment.NewLine),
                    "アーカイブ移動中", MessageBoxButtons.OK, MessageBoxIcon.Information)
                If activeDlg IsNot Nothing AndAlso Not activeDlg.IsDisposed Then
                    BringFormToFront(activeDlg)
                End If
                Return
            End If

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
            Dim dateKey As String = ResolveWorkflowDateKey(targetFolder, effectiveCfg)
            If Not String.IsNullOrWhiteSpace(dateKey) AndAlso IsDateMoving(dateKey) Then
                Dim activeDlg As ArchiveMoveProgressDialog = FindActiveMoveDialogForDate(dateKey)
                MessageBox.Show(
                    String.Format("撮影日「{0}」は現在アーカイブ移動を実行中のため、完了後にプロパティを開いてください。{1}（他の撮影日の編集や台帳閲覧などはそのまま操作できます）",
                                  dateKey, Environment.NewLine),
                    "アーカイブ移動中", MessageBoxButtons.OK, MessageBoxIcon.Information)
                If activeDlg IsNot Nothing AndAlso Not activeDlg.IsDisposed Then
                    BringFormToFront(activeDlg)
                End If
                Return
            End If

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

        ' ====================================================================
        ' バックグラウンド（モードレス）アーカイブ移動管理
        ' ====================================================================

        Public Shared ReadOnly Property HasActiveArchiveMoves As Boolean
            Get
                For Each kv In _activeArchiveMoves.ToList()
                    If kv.Key IsNot Nothing AndAlso Not kv.Key.IsDisposed AndAlso kv.Key.IsRunning Then
                        Return True
                    End If
                Next
                Return False
            End Get
        End Property

        ''' <summary>
        ''' 撮影日・Movingが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsDateMoving(dateKeyOrName As String) As Boolean
            Return FindActiveMoveDialogForDate(dateKeyOrName) IsNot Nothing
        End Function

        ''' <summary>
        ''' アクティブ・Move・ダイアログ・撮影日が条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindActiveMoveDialogForDate(dateKeyOrName As String) As ArchiveMoveProgressDialog
            Dim norm As String = NormalizeDateKeyFromInput(dateKeyOrName)
            Dim raw As String = If(dateKeyOrName, "").Trim()
            If String.IsNullOrWhiteSpace(norm) AndAlso String.IsNullOrWhiteSpace(raw) Then Return Nothing

            For Each kv In _activeArchiveMoves.ToList()
                Dim dlg As ArchiveMoveProgressDialog = kv.Key
                If dlg Is Nothing OrElse dlg.IsDisposed OrElse Not dlg.IsRunning Then Continue For
                If (Not String.IsNullOrWhiteSpace(norm) AndAlso kv.Value.Contains(norm)) OrElse
                   (Not String.IsNullOrWhiteSpace(raw) AndAlso kv.Value.Contains(raw)) Then
                    Return dlg
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' Open・Editors・Workflows・Datesについて画面またはリソースを閉じる。
        ''' </summary>
        Public Shared Sub CloseOpenEditorsAndWorkflowsForDates(dateKeys As IEnumerable(Of String))
            If dateKeys Is Nothing Then Return
            Dim targetSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each dk In dateKeys
                Dim norm As String = NormalizeDateKeyFromInput(dk)
                If Not String.IsNullOrWhiteSpace(norm) Then targetSet.Add(norm)
            Next
            If targetSet.Count = 0 Then Return

            For Each kv In _workflowForms.ToList()
                Dim wf As DailyWorkflowForm = kv.Value
                If wf IsNot Nothing AndAlso Not wf.IsDisposed AndAlso targetSet.Contains(kv.Key) Then
                    Try
                        wf.Close()
                    Catch
                    End Try
                End If
            Next

            For Each kv In _editorForms.ToList()
                Dim ed As PhotoInfoEditorForm = kv.Value
                If ed IsNot Nothing AndAlso Not ed.IsDisposed Then
                    Dim edDate As String = NormalizeDateKeyFromInput(ed.GetNavigationDateKey())
                    If Not String.IsNullOrWhiteSpace(edDate) AndAlso targetSet.Contains(edDate) Then
                        Try
                            ed.Close()
                        Catch
                        End Try
                    End If
                End If
            Next
        End Sub

        ''' <summary>
        ''' バックグラウンド・長期アーカイブ・Moveについて処理・監視・タイマーを開始する。
        ''' </summary>
        Public Shared Function StartBackgroundArchiveMove(titleText As String,
                                                          subtitleText As String,
                                                          dateKeys As IEnumerable(Of String),
                                                          workFunc As Func(Of Action(Of String), Action(Of ArchiveMoveProgressInfo), Func(Of Boolean), Integer),
                                                          Optional externalLogCallback As Action(Of String) = Nothing,
                                                          Optional progressCallback As Action(Of ArchiveMoveProgressInfo) = Nothing,
                                                          Optional onCompleted As Action(Of ArchiveMoveProgressDialog) = Nothing) As ArchiveMoveProgressDialog
            Dim normSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If dateKeys IsNot Nothing Then
                For Each dk In dateKeys
                    Dim raw As String = If(dk, "").Trim()
                    Dim norm As String = NormalizeDateKeyFromInput(raw)
                    If Not String.IsNullOrWhiteSpace(norm) Then normSet.Add(norm)
                    If Not String.IsNullOrWhiteSpace(raw) Then normSet.Add(raw)
                Next
            End If

            Dim dlgRef As ArchiveMoveProgressDialog = Nothing
            dlgRef = New ArchiveMoveProgressDialog(
                titleText,
                subtitleText,
                workFunc,
                externalLogCallback,
                progressCallback,
                Sub(completedDlg)
                    If _activeArchiveMoves.ContainsKey(completedDlg) Then
                        _activeArchiveMoves.Remove(completedDlg)
                    End If
                    If onCompleted IsNot Nothing Then
                        Try
                            onCompleted(completedDlg)
                        Catch
                        End Try
                    End If
                    NotifyStageChanged(forceLiveScan:=True)
                End Sub)

            _activeArchiveMoves(dlgRef) = normSet
            TrackForm(dlgRef)
            dlgRef.Show()
            BringFormToFront(dlgRef)
            Return dlgRef
        End Function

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
        Public Shared Sub NotifyStageChanged(Optional forceLiveScan As Boolean = False)
            If _masterForm IsNot Nothing AndAlso Not _masterForm.IsDisposed Then
                _masterForm.RequestStageRefresh(forceLiveScan)
            End If
        End Sub

        ' ====================================================================
        ' クロスプロセス ウィンドウ台帳 ＆ 軽量コマンド通信
        ' ====================================================================

        ''' <summary>
        ''' レジストリ・安全について読み込み、画面または内部状態へ反映する。
        ''' </summary>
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

        ''' <summary>
        ''' レジストリ・安全について現在の内容を保存する。
        ''' </summary>
        Private Shared Sub SaveRegistrySafe(entries As List(Of WindowNavEntry))
            Try
                Dim json As String = JsonSerializer.Serialize(entries, _jsonOpts)
                EncodingHelper.WriteAllTextUtf8BomCrlf(GetInstancesFilePath(), json)
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' エントリ・Aliveが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsEntryAlive(entry As WindowNavEntry) As Boolean
            If entry Is Nothing OrElse entry.Pid <= 0 Then Return False
            Dim isResidentEntry As Boolean = String.Equals(entry.Key, ResidentHostRegistryKey, StringComparison.OrdinalIgnoreCase)
            If Not isResidentEntry AndAlso entry.Hwnd = 0 Then Return False
            Try
                Dim p As Process = Process.GetProcessById(entry.Pid)
                If p Is Nothing OrElse p.HasExited Then Return False
                Dim myName As String = Process.GetCurrentProcess().ProcessName
                If Not String.Equals(p.ProcessName, myName, StringComparison.OrdinalIgnoreCase) Then Return False
                If isResidentEntry Then Return True
                Dim hwnd As New IntPtr(entry.Hwnd)
                Return IsWindow(hwnd) AndAlso IsWindowVisible(hwnd)
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' ウィンドウ・レジストリについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Private Shared Sub RegisterWindowInRegistry(key As String, hwnd As IntPtr, targetPath As String)
            Dim isResidentEntry As Boolean = String.Equals(key, ResidentHostRegistryKey, StringComparison.OrdinalIgnoreCase)
            If String.IsNullOrWhiteSpace(key) Then Return
            If Not isResidentEntry AndAlso hwnd = IntPtr.Zero Then Return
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

        ''' <summary>
        ''' ウィンドウ・レジストリについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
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

        ''' <summary>
        ''' Activate・リモート・ウィンドウについて例外を抑止しつつ安全に取得・実行を試みる（エラー時はログ記録）。
        ''' </summary>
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
                If matched.Hwnd <> 0 Then
                    BringHwndToFront(New IntPtr(matched.Hwnd), matched.Pid)
                End If
                Return True
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "TryActivateRemoteWindow")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' Send・リモート・コマンド・Onlyについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TrySendRemoteCommandOnly(key As String, cmd As WindowNavCommand) As Boolean
            If String.IsNullOrWhiteSpace(key) OrElse cmd Is Nothing Then Return False
            Try
                Dim myPid As Integer = Process.GetCurrentProcess().Id
                Dim entries As List(Of WindowNavEntry) = LoadRegistrySafe()
                For Each ent In entries
                    If ent.Pid <> myPid AndAlso String.Equals(ent.Key, key, StringComparison.OrdinalIgnoreCase) AndAlso IsEntryAlive(ent) Then
                        Dim cmdJson As String = JsonSerializer.Serialize(cmd, _jsonOpts)
                        EncodingHelper.WriteAllTextUtf8BomCrlf(GetCommandFilePath(ent.Pid), cmdJson)
                        Return True
                    End If
                Next
            Catch
            End Try
            Return False
        End Function

        ''' <summary>
        ''' Incoming・Commandsについて対象データを順次処理する（settings.ini を読込・エラー時はログ記録）。
        ''' </summary>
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
                    Case "open-master"
                        Dim targetDate As String = If(Not String.IsNullOrWhiteSpace(cmd.DateName), cmd.DateName, cmd.DateKey)
                        OpenMaster(ConfigService.Load(), targetDate, cmd.StageHint)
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
                    Case "reload-resident"
                        ApplyResidentSettings(ConfigService.Load())
                    Case "shutdown"
                        AppLogger.Write("AppWindowManager", "外部要求により常駐ホストを完全終了します。", "INFO")
                        RequestFullExit()
                End Select
            Catch ex As Exception
                AppLogger.WriteError("AppWindowManager", ex, "ProcessIncomingCommands")
            End Try
        End Sub

    End Class

End Namespace
