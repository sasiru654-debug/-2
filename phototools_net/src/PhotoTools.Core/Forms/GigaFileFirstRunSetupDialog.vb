Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 GigaFileFirstRunSetupDialog.vb
'   ギガファイル便アップローダー単体版の初回起動時に SendTo・右クリックメニュー登録を案内する初期設定ダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Forms

    ''' <summary>
    ''' ギガファイル便アップローダー単体版の初回起動時に SendTo・右クリックメニュー登録を案内する初期設定ダイアログ。
    ''' </summary>
    Partial Public Class GigaFileFirstRunSetupDialog

        ''' <summary>
        ''' GigaFileFirstRunSetupDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' 実行中・Inside・写真・Tools・バックグラウンドホストが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsRunningInsidePhotoToolsHost() As Boolean
            Dim exeName As String = Path.GetFileNameWithoutExtension(Application.ExecutablePath)
            Return String.Equals(exeName, "PhotoTools", StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' GigaFileFirstRunSetupDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub GigaFileFirstRunSetupDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            If LicenseManager.UsageMode = LicenseUsageMode.Designtime Then Return

            If IsRunningInsidePhotoToolsHost() Then
                Dim st As InstallState = InstallStateService.LoadState()
                If st.SetupCompleted Then
                    chkSendTo.Checked = st.EnableSendTo
                    chkContextMenu.Checked = st.EnableGigaFileContextMenu
                Else
                    chkSendTo.Checked = True
                    chkContextMenu.Checked = True
                End If
            Else
                Dim st As GigaFileInstallState = InstallStateService.LoadGigaFileState()
                If st.SetupCompleted Then
                    chkSendTo.Checked = st.EnableSendTo
                    chkContextMenu.Checked = st.EnableContextMenu
                Else
                    chkSendTo.Checked = True
                    chkContextMenu.Checked = True
                End If
            End If
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Apply（btnApply）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
            Try
                Dim applied As New List(Of String)()

                If IsRunningInsidePhotoToolsHost() Then
                    If chkSendTo.Checked Then
                        OsRegistrationService.RegisterGigaFileSendToViaPhotoTools(Application.ExecutablePath)
                        applied.Add("送る (SendTo) ギガファイル便アップローダー")
                    Else
                        OsRegistrationService.UnregisterGigaFileSendTo()
                    End If

                    If chkContextMenu.Checked Then
                        OsRegistrationService.RegisterGigaFileContextMenuViaPhotoTools(Application.ExecutablePath)
                        applied.Add("フォルダ／ファイル右クリックメニュー（ギガファイル便で送る）")
                    Else
                        OsRegistrationService.UnregisterGigaFileContextMenu()
                    End If

                    InstallStateService.RecordManualToggle(
                        Application.ExecutablePath,
                        enableSendTo:=chkSendTo.Checked,
                        enableGigaFileContextMenu:=chkContextMenu.Checked)
                Else
                    applied = InstallStateService.ApplyGigaFileStandaloneRegistrations(
                        Application.ExecutablePath,
                        chkSendTo.Checked,
                        chkContextMenu.Checked,
                        saveToState:=True)
                End If

                Dim summary As String = If(applied.Count > 0,
                    "以下の Windows 連携を登録しました:" & ControlChars.CrLf & "・" & String.Join(ControlChars.CrLf & "・", applied),
                    "Windows 連携はすべて未登録の状態に設定しました。")
                MessageBox.Show(Me, summary, "セットアップ完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                DialogResult = DialogResult.OK
                Close()
            Catch ex As Exception
                AppLogger.WriteError("GigaFileFirstRunSetupDialog", ex, "Apply")
                MessageBox.Show(Me, "設定の適用中にエラーが発生しました:" & ControlChars.CrLf & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Unregister・全体（btnUnregisterAll）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnUnregisterAll_Click(sender As Object, e As EventArgs) Handles btnUnregisterAll.Click
            If MessageBox.Show(Me, "「送る (SendTo)」およびフォルダ／ファイル右クリックメニュー（「ギガファイル便で送る」）の登録をすべて解除しますか？", "OS連携の全解除確認", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If
            Try
                If IsRunningInsidePhotoToolsHost() Then
                    OsRegistrationService.UnregisterGigaFileSendTo()
                    OsRegistrationService.UnregisterGigaFileContextMenu()
                    InstallStateService.RecordManualToggle(Application.ExecutablePath, enableSendTo:=False, enableGigaFileContextMenu:=False)
                Else
                    InstallStateService.UnregisterGigaFileStandaloneAllAndSave()
                End If
                chkSendTo.Checked = False
                chkContextMenu.Checked = False
                MessageBox.Show(Me, "ギガファイル便の Windows OS 連携をすべて解除しました。", "解除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                AppLogger.WriteError("GigaFileFirstRunSetupDialog", ex, "UnregisterAll")
                MessageBox.Show(Me, "解除中にエラーが発生しました:" & ControlChars.CrLf & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Try
                If Not IsRunningInsidePhotoToolsHost() Then
                    Dim st As GigaFileInstallState = InstallStateService.LoadGigaFileState()
                    If Not st.SetupCompleted Then
                        st.SetupCompleted = True
                        st.LastRegisteredExePath = Application.ExecutablePath
                        st.EnableSendTo = False
                        st.EnableContextMenu = False
                        InstallStateService.SaveGigaFileState(st)
                    End If
                End If
            Catch
            End Try
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
