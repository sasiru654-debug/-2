Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 InstallerWizardForm.vb
'   通常版・配布版・付属ツール共通の単体インストーラーウィザード画面。導入先選択・オプション設定・展開進捗・ショートカット作成を行う。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Reflection
Imports System.Text.Json
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Forms

    ''' <summary>
    ''' 通常版・配布版・付属ツール共通の単体インストーラーウィザード画面。導入先選択・オプション設定・展開進捗・ショートカット作成を行う。
    ''' </summary>
    Partial Public Class InstallerWizardForm

        Private ReadOnly _meta As InstallerPackageMetadata
        Private ReadOnly _hasPayload As Boolean
        Private ReadOnly _overrideInstallDir As String
        Private ReadOnly _noLaunch As Boolean
        Private _existing As ExistingInstallInfo
        Private _actionMode As InstallerActionMode
        Private _isBusy As Boolean = False
        Private _installCompleted As Boolean = False
        Private _deployedMainExe As String = ""

        ''' <summary>
        ''' InstallerWizardForm のインスタンスを初期化する（引数: meta、hasPayload、overrideInstallDir、noLaunch）。
        ''' </summary>
        Public Sub New(meta As InstallerPackageMetadata,
                       hasPayload As Boolean,
                       Optional overrideInstallDir As String = "",
                       Optional noLaunch As Boolean = False)
            InitializeComponent()
            Try
                Dim exeIcon As Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                If exeIcon IsNot Nothing Then Me.Icon = exeIcon
            Catch
            End Try
            _meta = If(meta, New InstallerPackageMetadata())
            _hasPayload = hasPayload
            _overrideInstallDir = If(overrideInstallDir, "").Trim()
            _noLaunch = noLaunch

            If _noLaunch Then
                chkLaunchAfter.Checked = False
            End If

            InitializeStateAndUi()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 状態・UIについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeStateAndUi()
            Dim isGiga As Boolean = String.Equals(_meta.TargetKind, "GigaFile", StringComparison.OrdinalIgnoreCase)
            Dim isLegacy As Boolean = String.Equals(_meta.TargetKind, "LegacyScanner", StringComparison.OrdinalIgnoreCase)
            Dim isPublic As Boolean = String.Equals(_meta.TargetKind, "PublicApp", StringComparison.OrdinalIgnoreCase)
            _existing = SingleFileInstallerService.DetectExistingInstall(_meta)
            _actionMode = SingleFileInstallerService.DetermineActionMode(_existing, _meta.Version)

            Me.Text = _meta.DisplayName & " インストーラー"
            lblHeaderTitle.Text = _meta.DisplayName

            ' 対象アプリに応じたオプション表示の整理
            If isLegacy Then
                chkContextMenu.Visible = False
                chkSendTo.Visible = False
                chkGigaContextMenu.Visible = False
                chkGigaShortcuts.Visible = False
                chkProtocol.Visible = False
                chkWindowsStartup.Visible = False
            ElseIf isGiga Then
                chkContextMenu.Visible = False
                chkProtocol.Visible = False
                chkGigaShortcuts.Visible = False
                chkWindowsStartup.Visible = False
                chkSendTo.Location = New Point(16, 80)
                chkGigaContextMenu.Location = New Point(16, 108)
                Dim gigaState As GigaFileInstallState = InstallStateService.LoadGigaFileState()
                If gigaState.SetupCompleted Then
                    chkSendTo.Checked = gigaState.EnableSendTo
                    chkGigaContextMenu.Checked = gigaState.EnableContextMenu
                End If
            Else
                Dim appState As InstallState = InstallStateService.LoadState()
                If appState.SetupCompleted Then
                    chkContextMenu.Checked = appState.EnableContextMenu
                    chkSendTo.Checked = appState.EnableSendTo
                    chkGigaContextMenu.Checked = appState.EnableGigaFileContextMenu
                    chkGigaShortcuts.Checked = appState.EnableGigaFileShortcuts
                    chkProtocol.Checked = appState.EnableProtocol
                    chkWindowsStartup.Checked = appState.EnableWindowsStartup
                End If
            End If

            ' 既導入 vs 新規導入でモード・配色・文言を自動切替
            Select Case _actionMode
                Case InstallerActionMode.FreshInstall
                    Dim hdrColor As Color = If(isLegacy, Color.FromArgb(67, 56, 202), If(isGiga, Color.FromArgb(3, 105, 161), If(isPublic, Color.FromArgb(30, 64, 175), Color.FromArgb(15, 118, 110))))
                    pnlHeader.BackColor = hdrColor
                    lblModeBadge.Text = If(isPublic, "配布版 新規導入", "新規インストール")
                    lblModeBadge.ForeColor = hdrColor
                    lblHeaderSub.Text = If(isPublic, "配布版（配布モード） — 管理者権限不要・ユーザー領域へ安全に導入します", "管理者権限不要・ユーザー領域へ安全に導入します")
                    lblVersionCompare.Text = String.Format("導入バージョン: v{0}", _meta.Version)
                    btnAction.Text = "インストール開始"
                    btnAction.BackColor = hdrColor
                    lblProgressStatus.Text = "準備完了 — 「インストール開始」をクリックしてください。"
                    txtInstallDir.Text = If(Not String.IsNullOrWhiteSpace(_overrideInstallDir),
                                            _overrideInstallDir,
                                            SingleFileInstallerService.GetDefaultInstallDir(_meta.DefaultInstallFolderName, _meta.TargetKind))
                    chkUnlockDir.Visible = False
                    chkOverwriteOsReg.Visible = False
                    chkOverwriteOsReg.Checked = True

                Case InstallerActionMode.Upgrade
                    Dim hdrColor As Color = Color.FromArgb(29, 78, 216)
                    pnlHeader.BackColor = hdrColor
                    lblModeBadge.Text = "アップデート (上書き更新)"
                    lblModeBadge.ForeColor = hdrColor
                    lblHeaderSub.Text = "インストール済みを検出しました — 設定・履歴を保持して最新版へ更新します"
                    lblVersionCompare.Text = String.Format("バージョン更新: v{0}  →  v{1}",
                                                           If(String.IsNullOrWhiteSpace(_existing.InstalledVersion), "不明", _existing.InstalledVersion),
                                                           _meta.Version)
                    btnAction.Text = "アップデート開始"
                    btnAction.BackColor = hdrColor
                    lblProgressStatus.Text = "アップデート準備完了 — 「アップデート開始」をクリックしてください。"
                    ConfigureExistingLocationUi()

                Case InstallerActionMode.Reinstall
                    Dim hdrColor As Color = Color.FromArgb(15, 118, 110)
                    pnlHeader.BackColor = hdrColor
                    lblModeBadge.Text = "再インストール / 修復"
                    lblModeBadge.ForeColor = hdrColor
                    lblHeaderSub.Text = "同一バージョンが既に導入されています — プログラムを上書き修復できます"
                    lblVersionCompare.Text = String.Format("現在: v{0}  ／  パッケージ: v{1}（同一バージョン）", _existing.InstalledVersion, _meta.Version)
                    btnAction.Text = "再インストール開始"
                    btnAction.BackColor = hdrColor
                    lblProgressStatus.Text = "再インストール準備完了 — 実行すると上書き更新を行います。"
                    ConfigureExistingLocationUi()

                Case InstallerActionMode.Downgrade
                    Dim hdrColor As Color = Color.FromArgb(180, 83, 9)
                    pnlHeader.BackColor = hdrColor
                    lblModeBadge.Text = "旧バージョンへ上書き"
                    lblModeBadge.ForeColor = hdrColor
                    lblHeaderSub.Text = "より新しいバージョンが導入済みです — 必要な場合のみ上書き実行してください"
                    lblVersionCompare.Text = String.Format("現在: v{0}  →  パッケージ: v{1}（ダウングレード）", _existing.InstalledVersion, _meta.Version)
                    btnAction.Text = "上書き更新を実行"
                    btnAction.BackColor = hdrColor
                    lblProgressStatus.Text = "注意: 現在導入済みより古いバージョンです。"
                    ConfigureExistingLocationUi()
            End Select

            ' 右上バッジをヘッダー右端に揃える
            lblModeBadge.Left = pnlHeader.ClientSize.Width - lblModeBadge.Width - 18

            UpdateOsOptionEnabledState()

            If Not _hasPayload Then
                AppendLog("[WARN] このビルドにはアプリ本体パッケージ(payload.zip)が埋め込まれていません。")
                AppendLog("単一インストーラーを出力するには publish_installer.bat または StartUpdater.bat を実行してください。")
                btnAction.Enabled = False
                lblProgressStatus.Text = "ペイロード未埋め込み（publish_installer.bat からビルドしてください）"
            Else
                AppendLog(String.Format("パッケージ準備完了: {0} v{1} ({2})", _meta.DisplayName, _meta.Version, _meta.AppId))
                If _existing.IsInstalled Then
                    AppendLog(String.Format("既導入検出 ({0}): {1} (v{2})", _existing.DetectedSource, _existing.InstallDir, _existing.InstalledVersion))
                Else
                    AppendLog("既導入なし: 新規インストールモードで待機中")
                End If
            End If
        End Sub

        ''' <summary>
        ''' 既存・Location・UIについて設定値を構成・適用する。
        ''' </summary>
        Private Sub ConfigureExistingLocationUi()
            txtInstallDir.Text = If(Not String.IsNullOrWhiteSpace(_overrideInstallDir), _overrideInstallDir, _existing.InstallDir)
            txtInstallDir.ReadOnly = True
            btnBrowseDir.Enabled = False
            chkUnlockDir.Visible = True
            chkUnlockDir.Checked = False

            chkOverwriteOsReg.Visible = True
            chkOverwriteOsReg.Checked = False

            Dim isPublic As Boolean = String.Equals(_meta.TargetKind, "PublicApp", StringComparison.OrdinalIgnoreCase)
            If Not isPublic AndAlso
               String.IsNullOrWhiteSpace(_overrideInstallDir) AndAlso
               Directory.Exists("D:\") AndAlso
               Not String.Equals(_existing.InstallDir, SingleFileInstallerService.DefaultUnifiedInstallDir, StringComparison.OrdinalIgnoreCase) Then
                AppendLog(String.Format("[ヒント] 既定外のフォルダ ({0}) が検出されました。「インストール先フォルダを変更する」をチェックすると {1} へ配置先を変更できます。",
                                        _existing.InstallDir,
                                        SingleFileInstallerService.DefaultUnifiedInstallDir))
            End If
        End Sub

        ''' <summary>
        ''' Os・オプション・Enabled・状態について状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateOsOptionEnabledState()
            Dim enableOsBoxes As Boolean = (_actionMode = InstallerActionMode.FreshInstall) OrElse chkOverwriteOsReg.Checked
            chkContextMenu.Enabled = enableOsBoxes
            chkSendTo.Enabled = enableOsBoxes
            chkGigaContextMenu.Enabled = enableOsBoxes
            chkGigaShortcuts.Enabled = enableOsBoxes
            chkProtocol.Enabled = enableOsBoxes
            chkWindowsStartup.Enabled = enableOsBoxes
        End Sub

        ''' <summary>
        ''' Unlock・ディレクトリ（chkUnlockDir）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkUnlockDir_CheckedChanged(sender As Object, e As EventArgs) Handles chkUnlockDir.CheckedChanged
            txtInstallDir.ReadOnly = Not chkUnlockDir.Checked
            btnBrowseDir.Enabled = chkUnlockDir.Checked
        End Sub

        ''' <summary>
        ''' Overwrite・Os・Reg（chkOverwriteOsReg）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkOverwriteOsReg_CheckedChanged(sender As Object, e As EventArgs) Handles chkOverwriteOsReg.CheckedChanged
            UpdateOsOptionEnabledState()
        End Sub

        ''' <summary>
        ''' Browse・ディレクトリ（btnBrowseDir）のクリック時イベントを処理する（FolderBrowserDialog を開く）。
        ''' </summary>
        Private Sub btnBrowseDir_Click(sender As Object, e As EventArgs) Handles btnBrowseDir.Click
            Using dlg As New FolderBrowserDialog()
                dlg.Description = _meta.DisplayName & " のインストール先フォルダを選択してください"
                dlg.UseDescriptionForTitle = True
                If Directory.Exists(txtInstallDir.Text.Trim()) Then
                    dlg.SelectedPath = txtInstallDir.Text.Trim()
                End If
                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso Not String.IsNullOrWhiteSpace(dlg.SelectedPath) Then
                    Dim chosen As String = dlg.SelectedPath.Trim()
                    ' 既存フォルダ内に直接散らからないよう、空でなくアプリ名を含まない場合は自動でサブフォルダ補完
                    Dim leaf As String = Path.GetFileName(chosen.TrimEnd("\"c))
                    If Not String.Equals(leaf, _meta.DefaultInstallFolderName, StringComparison.OrdinalIgnoreCase) AndAlso
                       Not File.Exists(Path.Combine(chosen, SingleFileInstallerService.ManifestFileName)) AndAlso
                       Not File.Exists(Path.Combine(chosen, _meta.MainExeName)) Then
                        chosen = Path.Combine(chosen, _meta.DefaultInstallFolderName)
                    End If
                    txtInstallDir.Text = chosen
                End If
            End Using
        End Sub

        ''' <summary>
        ''' アクション（btnAction）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnAction_Click(sender As Object, e As EventArgs) Handles btnAction.Click
            If _isBusy Then Return

            If _installCompleted Then
                LaunchDeployedAppAndClose()
                Return
            End If

            Dim targetDir As String = txtInstallDir.Text.Trim()
            Dim valErr As String = SingleFileInstallerService.ValidateInstallDir(targetDir)
            If Not String.IsNullOrEmpty(valErr) Then
                MessageBox.Show(Me, valErr, "インストール先の確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            If _actionMode = InstallerActionMode.Downgrade Then
                Dim confirmDown As DialogResult = MessageBox.Show(
                    Me,
                    String.Format("現在 v{0} が導入されています。古いバージョン (v{1}) で上書きしてもよろしいですか？",
                                  _existing.InstalledVersion, _meta.Version),
                    "ダウングレード確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)
                If confirmDown <> DialogResult.Yes Then Return
            End If

            ' 起動中プロセスの検出と安全な終了確認
            Dim running As List(Of Process) = SingleFileInstallerService.FindRunningTargetProcesses(_meta.MainExeName, targetDir)
            If running.Count > 0 Then
                Dim procConfirm As DialogResult = MessageBox.Show(
                    Me,
                    String.Format("{0} ({1}) が現在 {2} 個起動しています。{3}続行するにはアプリを終了する必要があります。自動で終了して続行しますか？",
                                  _meta.DisplayName, _meta.MainExeName, running.Count, ControlChars.CrLf),
                    "起動中アプリの確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question)
                If procConfirm <> DialogResult.Yes Then Return

                AppendLog("起動中の対象アプリを終了しています...")
                Dim closed As Boolean = SingleFileInstallerService.TryCloseProcessesGracefully(running, 5000, forceKillAfterTimeout:=True)
                If Not closed Then
                    MessageBox.Show(Me, "起動中のアプリを自動終了できませんでした。手動で閉じてから再度実行してください。",
                                    "終了待機エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If
                Threading.Thread.Sleep(400)
            End If

            Dim opts As New InstallExecutionOptions() With {
                .InstallDir = targetDir,
                .CreateDesktopShortcut = chkDesktopShortcut.Checked,
                .CreateStartMenuShortcut = chkStartMenuShortcut.Checked,
                .ApplyOsRegistrations = (_actionMode = InstallerActionMode.FreshInstall) OrElse chkOverwriteOsReg.Checked,
                .RegisterContextMenu = chkContextMenu.Checked,
                .RegisterSendTo = chkSendTo.Checked,
                .RegisterProtocol = chkProtocol.Checked,
                .RegisterGigaFileContextMenu = chkGigaContextMenu.Checked,
                .RegisterGigaFileShortcuts = chkGigaShortcuts.Checked,
                .RegisterWindowsStartup = chkWindowsStartup.Checked
            }

            SetBusyState(True)
            AppendLog("============================================================")
            AppendLog(String.Format("{0} を開始します -> {1}", lblModeBadge.Text, targetDir))

            Dim progressCallback As Action(Of Integer, String) =
                Sub(pct, msg)
                    If Me.IsDisposed OrElse Me.Disposing Then Return
                    Try
                        Me.BeginInvoke(Sub()
                                           If Me.IsDisposed OrElse Me.Disposing Then Return
                                           prgInstall.Value = Math.Max(0, Math.Min(100, pct))
                                           lblProgressStatus.Text = msg
                                           AppendLog(msg)
                                       End Sub)
                    Catch
                    End Try
                End Sub

            ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
            Dim result As InstallExecutionResult = Await Task.Run(
                Function() As InstallExecutionResult
                    Using payloadStream As Stream = OpenEmbeddedPayloadStream()
                        Return SingleFileInstallerService.ExecuteInstallOrUpdate(
                            payloadStream,
                            _meta,
                            _existing,
                            opts,
                            progressCallback,
                            registerToSystem:=True)
                    End Using
                End Function)

            SetBusyState(False)

            If Not result.Success Then
                prgInstall.Value = 0
                lblProgressStatus.Text = "エラーが発生しました（変更はロールバックされました）"
                AppendLog("[ERROR] " & result.ErrorMessage)
                MessageBox.Show(Me,
                                "処理中にエラーが発生しました（既存ファイルは可能な限り元の状態へ復元しました）。" & ControlChars.CrLf & ControlChars.CrLf & result.ErrorMessage,
                                "セットアップエラー",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error)
                Return
            End If

            _installCompleted = True
            _deployedMainExe = result.MainExePath
            prgInstall.Value = 100

            Dim doneVerb As String = If(result.ActionMode = InstallerActionMode.FreshInstall, "インストール", "アップデート")
            lblProgressStatus.Text = String.Format("{0}完了！ ({1}ファイル配置 / v{2})", doneVerb, result.DeployedFileCount, result.InstalledVersion)
            AppendLog(String.Format("[完了] {0} が完了しました。実行ファイル: {1}", doneVerb, result.MainExePath))
            If result.RemovedObsoleteFileCount > 0 Then
                AppendLog(String.Format("旧バージョンの不要ファイル {0} 件を整理しました。", result.RemovedObsoleteFileCount))
            End If
            For Each item In result.RegisteredItems
                AppendLog("  ・" & item)
            Next

            btnAction.Text = If(chkLaunchAfter.Checked, "アプリを起動して終了", "完了")
            btnAction.BackColor = Color.FromArgb(4, 120, 87)
            btnClose.Text = "閉じる"

            MessageBox.Show(Me,
                            String.Format("{0} (v{1}) の{2}が完了しました。{3}インストール先: {4}",
                                          _meta.DisplayName, result.InstalledVersion, doneVerb, ControlChars.CrLf, result.InstallDir),
                            doneVerb & "完了",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information)

            If chkLaunchAfter.Checked Then
                LaunchDeployedAppAndClose()
            End If
        End Sub

        ''' <summary>
        ''' Deployed・アプリ・Closeについて外部アプリケーションまたは子画面を起動する（外部アプリまたはエクスプローラーを起動・エラー時はログ記録）。
        ''' </summary>
        Private Sub LaunchDeployedAppAndClose()
            If chkLaunchAfter.Checked AndAlso Not String.IsNullOrWhiteSpace(_deployedMainExe) AndAlso File.Exists(_deployedMainExe) Then
                Try
                    Process.Start(New ProcessStartInfo(_deployedMainExe) With {
                        .UseShellExecute = True,
                        .WorkingDirectory = Path.GetDirectoryName(_deployedMainExe)
                    })
                Catch ex As Exception
                    AppLogger.WriteError("InstallerWizardForm", ex, "LaunchDeployedApp")
                End Try
            End If
            Me.Close()
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            If _isBusy Then Return
            Me.Close()
        End Sub

        ''' <summary>
        ''' 処理中状態・状態について対象の値を設定する。
        ''' </summary>
        Private Sub SetBusyState(busy As Boolean)
            _isBusy = busy
            btnAction.Enabled = Not busy
            btnClose.Enabled = Not busy
            grpLocation.Enabled = Not busy
            grpOptions.Enabled = Not busy
            Me.UseWaitCursor = busy
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLog(message As String)
            If String.IsNullOrEmpty(message) Then Return
            Dim line As String = String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, message, ControlChars.CrLf)
            txtLog.AppendText(line)
            txtLog.SelectionStart = txtLog.TextLength
            txtLog.ScrollToCaret()
        End Sub

        ''' <summary>
        ''' Embedded・ペイロード・ストリームについて対象フォルダ・画面・外部ツールを開く。
        ''' </summary>
        Public Shared Function OpenEmbeddedPayloadStream() As Stream
            Dim asm As Assembly = Assembly.GetExecutingAssembly()
            For Each resName As String In asm.GetManifestResourceNames()
                If resName.EndsWith("payload.zip", StringComparison.OrdinalIgnoreCase) Then
                    Return asm.GetManifestResourceStream(resName)
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' Embedded・Metadataについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Public Shared Function LoadEmbeddedMetadata() As InstallerPackageMetadata
            Dim asm As Assembly = Assembly.GetExecutingAssembly()
            For Each resName As String In asm.GetManifestResourceNames()
                If resName.EndsWith("package_meta.json", StringComparison.OrdinalIgnoreCase) Then
                    Using st As Stream = asm.GetManifestResourceStream(resName)
                        If st IsNot Nothing Then
                            Using sr As New StreamReader(st, True)
                                Dim json As String = sr.ReadToEnd()
                                Dim parsed As InstallerPackageMetadata = JsonSerializer.Deserialize(Of InstallerPackageMetadata)(
                                    json,
                                    New JsonSerializerOptions() With {.PropertyNameCaseInsensitive = True})
                                If parsed IsNot Nothing Then Return parsed
                            End Using
                        End If
                    End Using
                End If
            Next
            Return New InstallerPackageMetadata()
        End Function

    End Class

End Namespace
