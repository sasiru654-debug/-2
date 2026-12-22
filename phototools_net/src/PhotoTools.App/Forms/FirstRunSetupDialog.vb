Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class FirstRunSetupDialog

        Private ReadOnly _cfg As AppConfig

        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        Public Sub New(cfg As AppConfig)
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
        End Sub

        Private Sub FirstRunSetupDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Dim st As InstallState = InstallStateService.LoadState()
            If st.SetupCompleted Then
                chkContextMenu.Checked = st.EnableContextMenu
                chkSendTo.Checked = st.EnableSendTo
                chkGigaFileContextMenu.Checked = st.EnableGigaFileContextMenu
                chkGigaFileShortcuts.Checked = st.EnableGigaFileShortcuts
                chkProtocol.Checked = st.EnableProtocol
                chkWindowsStartup.Checked = st.EnableWindowsStartup
            Else
                chkContextMenu.Checked = True
                chkSendTo.Checked = True
                chkGigaFileContextMenu.Checked = True
                chkGigaFileShortcuts.Checked = True
                chkProtocol.Checked = True
                chkWindowsStartup.Checked = True
            End If

            If Not String.IsNullOrWhiteSpace(_cfg.IniPath) AndAlso File.Exists(_cfg.IniPath) Then
                lblConfigStatus.Text = "既存設定を保護して引き継ぎます: " & _cfg.IniPath
            Else
                lblConfigStatus.Text = "新規作成先（更新時も保護）: " & _cfg.IniPath
            End If
            lblDataDirInfo.Text = "履歴・テンプレート・APIキー保護先: " & _cfg.DataDir
        End Sub

        Private Sub btnApply_Click(sender As Object, e As EventArgs) Handles btnApply.Click
            Try
                ' 既存 settings.ini は絶対に上書きしない（未存在時のみ永続領域へ初期作成）
                If Not String.IsNullOrWhiteSpace(_cfg.IniPath) AndAlso Not File.Exists(_cfg.IniPath) Then
                    _cfg.StartWithWindows = chkWindowsStartup.Checked
                    If chkWindowsStartup.Checked Then _cfg.EnableResidentMode = True
                    ConfigService.Save(_cfg)
                End If
                If Not String.IsNullOrWhiteSpace(_cfg.DataDir) AndAlso Not Directory.Exists(_cfg.DataDir) Then
                    Directory.CreateDirectory(_cfg.DataDir)
                End If

                Dim applied As List(Of String) = InstallStateService.ApplyRegistrations(
                    Application.ExecutablePath,
                    chkContextMenu.Checked,
                    chkSendTo.Checked,
                    chkProtocol.Checked,
                    saveToState:=True,
                    enableGigaFileContextMenu:=chkGigaFileContextMenu.Checked,
                    enableGigaFileShortcuts:=chkGigaFileShortcuts.Checked,
                    enableWindowsStartup:=chkWindowsStartup.Checked)

                Dim summary As String = If(applied.Count > 0,
                    "以下の Windows 連携を登録しました:" & ControlChars.CrLf & "・" & String.Join(ControlChars.CrLf & "・", applied),
                    "Windows 連携はすべて未登録のまま設定を保存しました。")
                MessageBox.Show(Me, summary, "セットアップ完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
                DialogResult = DialogResult.OK
                Close()
            Catch ex As Exception
                AppLogger.WriteError("FirstRunSetupDialog", ex, "Apply")
                MessageBox.Show(Me, "セットアップの適用中にエラーが発生しました:" & ControlChars.CrLf & ex.Message, "セットアップエラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub btnSkip_Click(sender As Object, e As EventArgs) Handles btnSkip.Click
            Try
                Dim st As InstallState = InstallStateService.LoadState()
                If Not st.SetupCompleted Then
                    st.SetupCompleted = True
                    st.LastRegisteredExePath = Application.ExecutablePath
                    st.EnableContextMenu = False
                    st.EnableSendTo = False
                    st.EnableGigaFileContextMenu = False
                    st.EnableGigaFileShortcuts = False
                    st.EnableProtocol = False
                    st.EnableWindowsStartup = False
                    InstallStateService.SaveState(st)
                End If
            Catch
            End Try
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
