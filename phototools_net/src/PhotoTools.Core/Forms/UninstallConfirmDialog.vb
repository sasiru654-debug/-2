Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 UninstallConfirmDialog.vb
'   コントロールパネル等から呼び出されるアンインストール確認ダイアログ（設定・履歴データの保持／削除選択に対応）。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.IO
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure

Namespace Forms

    ''' <summary>
    ''' コントロールパネル等から呼び出されるアンインストール確認ダイアログ（設定・履歴データの保持／削除選択に対応）。
    ''' </summary>
    Partial Public Class UninstallConfirmDialog

        Private ReadOnly _appId As String
        Private ReadOnly _displayName As String
        Private ReadOnly _version As String
        Private ReadOnly _installDir As String

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property UninstallCompleted As Boolean = False

        ''' <summary>
        ''' UninstallConfirmDialog のインスタンスを初期化する（引数: appId、displayName、version、installDir）。
        ''' </summary>
        Public Sub New(appId As String, displayName As String, version As String, installDir As String)
            InitializeComponent()
            _appId = appId
            _displayName = displayName
            _version = version
            _installDir = installDir

            Me.Text = displayName & " アンインストール"
            lblTitle.Text = displayName & " のアンインストール"
            lblVersion.Text = String.Format("{0}  (v{1})", displayName, If(String.IsNullOrWhiteSpace(version), "不明", version))
            lblInstallDir.Text = "導入先: " & If(String.IsNullOrWhiteSpace(installDir), "(不明)", installDir)
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Cancel（btnCancel）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
        End Sub

        ''' <summary>
        ''' アンインストール（btnUninstall）のクリック時イベントを処理する（エラー時はログ記録）。
        ''' </summary>
        Private Sub btnUninstall_Click(sender As Object, e As EventArgs) Handles btnUninstall.Click
            Dim removeData As Boolean = chkRemoveUserData.Checked
            If removeData Then
                Dim confirmData As DialogResult = MessageBox.Show(
                    Me,
                    "ユーザー設定・履歴データ (%LocalAppData%\PhotoTools_Net) も削除します。本当によろしいですか？" & ControlChars.CrLf &
                    "（D:\PhotoTools\ 内の設定や写真・Excel台帳は削除されません）",
                    "データ削除の確認",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)
                If confirmData <> DialogResult.Yes Then Return
            End If

            btnUninstall.Enabled = False
            btnCancel.Enabled = False
            Me.Cursor = Cursors.WaitCursor

            Try
                Dim actions As List(Of String) = SingleFileInstallerService.ExecuteUninstall(
                    _appId,
                    _installDir,
                    removeData,
                    scheduleSelfDelete:=True)
                Me.UninstallCompleted = True

                MessageBox.Show(
                    Me,
                    _displayName & " のアンインストールが完了しました。" & ControlChars.CrLf & ControlChars.CrLf &
                    "・" & String.Join(ControlChars.CrLf & "・", actions),
                    "アンインストール完了",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)

                Me.DialogResult = DialogResult.OK
                Me.Close()
            Catch ex As Exception
                AppLogger.WriteError("UninstallConfirmDialog", ex, "btnUninstall_Click")
                MessageBox.Show(Me, "アンインストール中にエラーが発生しました:" & ControlChars.CrLf & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                btnUninstall.Enabled = True
                btnCancel.Enabled = True
            Finally
                Me.Cursor = Cursors.Default
            End Try
        End Sub

        ''' <summary>
        ''' アプリ本体 (--uninstall) から呼び出す統一エントリポイント
        ''' </summary>
        Public Shared Sub RunInteractiveOrQuiet(appId As String,
                                                defaultDisplayName As String,
                                                defaultVersion As String,
                                                quiet As Boolean)
            Dim baseDir As String = AppDomain.CurrentDomain.BaseDirectory.TrimEnd("\"c, "/"c)
            Dim mf As InstalledAppManifest = SingleFileInstallerService.LoadManifest(baseDir, appId)
            Dim displayName As String = If(mf IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mf.DisplayName), mf.DisplayName, defaultDisplayName)
            Dim version As String = If(mf IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mf.Version), mf.Version, defaultVersion)
            Dim installDir As String = If(mf IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mf.InstallDir), mf.InstallDir, baseDir)

            If quiet Then
                Try
                    SingleFileInstallerService.ExecuteUninstall(appId, installDir, removeUserData:=False, scheduleSelfDelete:=True)
                Catch ex As Exception
                    AppLogger.WriteError("UninstallConfirmDialog", ex, "RunQuiet")
                End Try
                Return
            End If

            Using dlg As New UninstallConfirmDialog(appId, displayName, version, installDir)
                dlg.ShowDialog()
            End Using
        End Sub

    End Class

End Namespace
