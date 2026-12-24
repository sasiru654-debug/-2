Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 InstallStateService.vb
'   初回導入時のエクスプローラー右クリックメニュー・送る（SendTo）登録状態および手動切替履歴を JSON で永続管理する基盤。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports PhotoTools.Core.Services

Namespace Infrastructure

    ''' <summary>
    ''' PhotoTools 本体の初回セットアップおよび OS 統合（右クリック・SendTo 等）の登録状態を保持するモデル。
    ''' </summary>
    Public Class InstallState
        Public Property SetupCompleted As Boolean = False
        Public Property LastRegisteredExePath As String = ""
        Public Property EnableContextMenu As Boolean = True
        Public Property EnableSendTo As Boolean = True
        Public Property EnableProtocol As Boolean = True
        Public Property EnableGigaFileContextMenu As Boolean = True
        Public Property EnableGigaFileShortcuts As Boolean = True
        Public Property EnableWindowsStartup As Boolean = True
        Public Property IconSchemaVersion As Integer = 0
        Public Property UpdatedAt As String = ""
    End Class

    ''' <summary>
    ''' ギガファイル便アップローダー単体版の初回セットアップおよび OS 統合状態を保持するモデル。
    ''' </summary>
    Public Class GigaFileInstallState
        Public Property SetupCompleted As Boolean = False
        Public Property LastRegisteredExePath As String = ""
        Public Property EnableSendTo As Boolean = True
        Public Property EnableContextMenu As Boolean = True
        Public Property IconSchemaVersion As Integer = 0
        Public Property UpdatedAt As String = ""
    End Class

    ''' <summary>
    ''' 初回セットアップ状態および更新時のOS連携パス自動再同期を管理
    ''' </summary>
    Public NotInheritable Class InstallStateService
        Private Const CurrentIconSchemaVersion As Integer = 2

        ''' <summary>
        ''' InstallStateService のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        ''' <summary>
        ''' 状態・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetStateFilePath() As String
            Return Path.Combine(ConfigService.GetPersistentAppDataDir(), "install_state.json")
        End Function

        ''' <summary>
        ''' ギガファイル便・状態・ファイル・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetGigaFileStateFilePath() As String
            Return Path.Combine(ConfigService.GetPersistentAppDataDir(), "gigafile_install_state.json")
        End Function

        ''' <summary>
        ''' 状態について読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadState(Optional stateFilePath As String = "") As InstallState
            Dim pathToUse As String = If(String.IsNullOrWhiteSpace(stateFilePath), GetStateFilePath(), stateFilePath)
            If Not File.Exists(pathToUse) Then Return New InstallState()
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(pathToUse)
                If String.IsNullOrWhiteSpace(raw) Then Return New InstallState()
                Dim parsed As InstallState = JsonSerializer.Deserialize(Of InstallState)(raw, _jsonOpts)
                Return If(parsed, New InstallState())
            Catch ex As Exception
                AppLogger.WriteError("InstallStateService", ex, "LoadState")
                Return New InstallState()
            End Try
        End Function

        ''' <summary>
        ''' 状態について現在の内容を保存する。
        ''' </summary>
        Public Shared Sub SaveState(state As InstallState, Optional stateFilePath As String = "")
            If state Is Nothing Then Return
            Dim pathToUse As String = If(String.IsNullOrWhiteSpace(stateFilePath), GetStateFilePath(), stateFilePath)
            state.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            Dim json As String = JsonSerializer.Serialize(state, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(pathToUse, json)
        End Sub

        ''' <summary>
        ''' Registrationsについて設定や変更内容を反映・適用する。
        ''' </summary>
        Public Shared Function ApplyRegistrations(photoToolsExePath As String,
                                                  enableContextMenu As Boolean,
                                                  enableSendTo As Boolean,
                                                  enableProtocol As Boolean,
                                                  Optional saveToState As Boolean = True,
                                                  Optional stateFilePath As String = "",
                                                  Optional enableGigaFileContextMenu As Boolean = True,
                                                  Optional enableGigaFileShortcuts As Boolean = True,
                                                  Optional enableWindowsStartup As Boolean? = Nothing) As List(Of String)
            Dim applied As New List(Of String)()
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then Return applied

            If enableContextMenu Then
                OsRegistrationService.RegisterFolderContextMenu(photoToolsExePath)
                applied.Add("フォルダ右クリックメニュー（被写体プロパティ）")
            Else
                OsRegistrationService.UnregisterFolderContextMenu()
            End If

            If enableSendTo Then
                OsRegistrationService.RegisterGigaFileSendToViaPhotoTools(photoToolsExePath)
                applied.Add("送る (SendTo) ギガファイル便アップローダー")
            Else
                OsRegistrationService.UnregisterGigaFileSendTo()
            End If

            If enableGigaFileContextMenu Then
                OsRegistrationService.RegisterGigaFileContextMenuViaPhotoTools(photoToolsExePath)
                applied.Add("フォルダ／ファイル右クリックメニュー（ギガファイル便で送る）")
            Else
                OsRegistrationService.UnregisterGigaFileContextMenu()
            End If

            If enableGigaFileShortcuts Then
                OsRegistrationService.RegisterGigaFileShortcutsViaPhotoTools(photoToolsExePath)
                applied.Add("ギガファイル便 デスクトップ／スタートメニューショートカット")
            Else
                OsRegistrationService.UnregisterGigaFileShortcuts()
            End If

            If enableProtocol Then
                OsRegistrationService.RegisterCustomProtocol(photoToolsExePath)
                applied.Add("phototools:// カスタムプロトコル")
            Else
                OsRegistrationService.UnregisterCustomProtocol()
            End If

            If enableWindowsStartup.HasValue Then
                If enableWindowsStartup.Value Then
                    OsRegistrationService.RegisterWindowsStartup(photoToolsExePath)
                    applied.Add("Windows 起動時の自動起動（トレイ常駐）")
                Else
                    OsRegistrationService.UnregisterWindowsStartup()
                End If
            End If

            If saveToState Then
                Dim prevState As InstallState = LoadState(stateFilePath)
                Dim effectiveStartup As Boolean = If(enableWindowsStartup.HasValue, enableWindowsStartup.Value, prevState.EnableWindowsStartup)
                Dim st As New InstallState() With {
                    .SetupCompleted = True,
                    .LastRegisteredExePath = photoToolsExePath,
                    .EnableContextMenu = enableContextMenu,
                    .EnableSendTo = enableSendTo,
                    .EnableProtocol = enableProtocol,
                    .EnableGigaFileContextMenu = enableGigaFileContextMenu,
                    .EnableGigaFileShortcuts = enableGigaFileShortcuts,
                    .EnableWindowsStartup = effectiveStartup,
                    .IconSchemaVersion = CurrentIconSchemaVersion
                }
                SaveState(st, stateFilePath)
            End If

            Return applied
        End Function

        ''' <summary>
        ''' バージョン更新や配置先変更等で実行パスまたはアイコン定義が変化した場合、有効なOS連携を新パス・新アイコンへ静かに再同期
        ''' </summary>
        Public Shared Function SyncRegistrationsIfUpdated(currentExePath As String, Optional stateFilePath As String = "") As Boolean
            If String.IsNullOrWhiteSpace(currentExePath) Then Return False
            Dim st As InstallState = LoadState(stateFilePath)
            If Not st.SetupCompleted Then Return False
            If String.Equals(st.LastRegisteredExePath, currentExePath, StringComparison.OrdinalIgnoreCase) AndAlso
               st.IconSchemaVersion >= CurrentIconSchemaVersion Then
                Return False
            End If
            If Not st.EnableContextMenu AndAlso Not st.EnableSendTo AndAlso Not st.EnableProtocol AndAlso
               Not st.EnableGigaFileContextMenu AndAlso Not st.EnableGigaFileShortcuts AndAlso Not st.EnableWindowsStartup Then
                st.LastRegisteredExePath = currentExePath
                st.IconSchemaVersion = CurrentIconSchemaVersion
                SaveState(st, stateFilePath)
                Return False
            End If

            Try
                If st.EnableContextMenu Then
                    OsRegistrationService.RegisterFolderContextMenu(currentExePath)
                End If
                If st.EnableSendTo Then
                    OsRegistrationService.RegisterGigaFileSendToViaPhotoTools(currentExePath)
                End If
                If st.EnableGigaFileContextMenu Then
                    OsRegistrationService.RegisterGigaFileContextMenuViaPhotoTools(currentExePath)
                End If
                If st.EnableGigaFileShortcuts Then
                    OsRegistrationService.RegisterGigaFileShortcutsViaPhotoTools(currentExePath)
                End If
                If st.EnableProtocol Then
                    OsRegistrationService.RegisterCustomProtocol(currentExePath)
                End If
                If st.EnableWindowsStartup Then
                    OsRegistrationService.RegisterWindowsStartup(currentExePath)
                End If
                st.LastRegisteredExePath = currentExePath
                st.IconSchemaVersion = CurrentIconSchemaVersion
                SaveState(st, stateFilePath)
                Return True
            Catch ex As Exception
                AppLogger.WriteError("InstallStateService", ex, "SyncRegistrationsIfUpdated")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' マニュアル・Toggleについて履歴や状態を記録する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Sub RecordManualToggle(currentExePath As String,
                                             Optional enableContextMenu As Boolean? = Nothing,
                                             Optional enableSendTo As Boolean? = Nothing,
                                             Optional enableProtocol As Boolean? = Nothing,
                                             Optional stateFilePath As String = "",
                                             Optional enableGigaFileContextMenu As Boolean? = Nothing,
                                             Optional enableGigaFileShortcuts As Boolean? = Nothing,
                                             Optional enableWindowsStartup As Boolean? = Nothing)
            Try
                Dim st As InstallState = LoadState(stateFilePath)
                st.SetupCompleted = True
                If Not String.IsNullOrWhiteSpace(currentExePath) Then
                    st.LastRegisteredExePath = currentExePath
                End If
                If enableContextMenu.HasValue Then st.EnableContextMenu = enableContextMenu.Value
                If enableSendTo.HasValue Then st.EnableSendTo = enableSendTo.Value
                If enableProtocol.HasValue Then st.EnableProtocol = enableProtocol.Value
                If enableGigaFileContextMenu.HasValue Then st.EnableGigaFileContextMenu = enableGigaFileContextMenu.Value
                If enableGigaFileShortcuts.HasValue Then st.EnableGigaFileShortcuts = enableGigaFileShortcuts.Value
                If enableWindowsStartup.HasValue Then st.EnableWindowsStartup = enableWindowsStartup.Value
                SaveState(st, stateFilePath)
            Catch ex As Exception
                AppLogger.WriteError("InstallStateService", ex, "RecordManualToggle")
            End Try
        End Sub

        ''' <summary>
        ''' 全体・SaveについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterAllAndSave(Optional stateFilePath As String = "")
            OsRegistrationService.UnregisterFolderContextMenu()
            OsRegistrationService.UnregisterCustomProtocol()
            OsRegistrationService.UnregisterGigaFileSendTo()
            OsRegistrationService.UnregisterGigaFileContextMenu()
            OsRegistrationService.UnregisterGigaFileShortcuts()
            OsRegistrationService.UnregisterWindowsStartup()

            Dim st As InstallState = LoadState(stateFilePath)
            st.SetupCompleted = True
            st.EnableContextMenu = False
            st.EnableSendTo = False
            st.EnableProtocol = False
            st.EnableGigaFileContextMenu = False
            st.EnableGigaFileShortcuts = False
            st.EnableWindowsStartup = False
            SaveState(st, stateFilePath)
        End Sub

        ' ====================================================================
        ' ギガファイル便 単体版用の独立状態管理
        ' ====================================================================

        ''' <summary>
        ''' ギガファイル便・状態について読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function LoadGigaFileState(Optional stateFilePath As String = "") As GigaFileInstallState
            Dim pathToUse As String = If(String.IsNullOrWhiteSpace(stateFilePath), GetGigaFileStateFilePath(), stateFilePath)
            If Not File.Exists(pathToUse) Then Return New GigaFileInstallState()
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(pathToUse)
                If String.IsNullOrWhiteSpace(raw) Then Return New GigaFileInstallState()
                Dim parsed As GigaFileInstallState = JsonSerializer.Deserialize(Of GigaFileInstallState)(raw, _jsonOpts)
                Return If(parsed, New GigaFileInstallState())
            Catch ex As Exception
                AppLogger.WriteError("InstallStateService", ex, "LoadGigaFileState")
                Return New GigaFileInstallState()
            End Try
        End Function

        ''' <summary>
        ''' ギガファイル便・状態について現在の内容を保存する。
        ''' </summary>
        Public Shared Sub SaveGigaFileState(state As GigaFileInstallState, Optional stateFilePath As String = "")
            If state Is Nothing Then Return
            Dim pathToUse As String = If(String.IsNullOrWhiteSpace(stateFilePath), GetGigaFileStateFilePath(), stateFilePath)
            state.UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            Dim json As String = JsonSerializer.Serialize(state, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(pathToUse, json)
        End Sub

        ''' <summary>
        ''' ギガファイル便・Standalone・Registrationsについて設定や変更内容を反映・適用する。
        ''' </summary>
        Public Shared Function ApplyGigaFileStandaloneRegistrations(gigaFileExePath As String,
                                                                    enableSendTo As Boolean,
                                                                    enableContextMenu As Boolean,
                                                                    Optional saveToState As Boolean = True,
                                                                    Optional stateFilePath As String = "") As List(Of String)
            Dim applied As New List(Of String)()
            If String.IsNullOrWhiteSpace(gigaFileExePath) Then Return applied

            If enableSendTo Then
                OsRegistrationService.RegisterGigaFileSendTo(gigaFileExePath)
                applied.Add("送る (SendTo) ギガファイル便アップローダー")
            Else
                OsRegistrationService.UnregisterGigaFileSendTo()
            End If

            If enableContextMenu Then
                OsRegistrationService.RegisterGigaFileContextMenu(gigaFileExePath)
                applied.Add("フォルダ／ファイル右クリックメニュー（ギガファイル便で送る）")
            Else
                OsRegistrationService.UnregisterGigaFileContextMenu()
            End If

            If saveToState Then
                Dim st As New GigaFileInstallState() With {
                    .SetupCompleted = True,
                    .LastRegisteredExePath = gigaFileExePath,
                    .EnableSendTo = enableSendTo,
                    .EnableContextMenu = enableContextMenu,
                    .IconSchemaVersion = CurrentIconSchemaVersion
                }
                SaveGigaFileState(st, stateFilePath)
            End If

            Return applied
        End Function

        ''' <summary>
        ''' ギガファイル便・Registrations・Updatedについて関連データや画面状態を同期する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function SyncGigaFileRegistrationsIfUpdated(currentExePath As String, Optional stateFilePath As String = "") As Boolean
            If String.IsNullOrWhiteSpace(currentExePath) Then Return False
            Dim st As GigaFileInstallState = LoadGigaFileState(stateFilePath)
            If Not st.SetupCompleted Then Return False
            If String.Equals(st.LastRegisteredExePath, currentExePath, StringComparison.OrdinalIgnoreCase) AndAlso
               st.IconSchemaVersion >= CurrentIconSchemaVersion Then
                Return False
            End If
            If Not st.EnableSendTo AndAlso Not st.EnableContextMenu Then
                st.LastRegisteredExePath = currentExePath
                st.IconSchemaVersion = CurrentIconSchemaVersion
                SaveGigaFileState(st, stateFilePath)
                Return False
            End If

            Try
                If st.EnableSendTo Then
                    OsRegistrationService.RegisterGigaFileSendTo(currentExePath)
                End If
                If st.EnableContextMenu Then
                    OsRegistrationService.RegisterGigaFileContextMenu(currentExePath)
                End If
                st.LastRegisteredExePath = currentExePath
                st.IconSchemaVersion = CurrentIconSchemaVersion
                SaveGigaFileState(st, stateFilePath)
                Return True
            Catch ex As Exception
                AppLogger.WriteError("InstallStateService", ex, "SyncGigaFileRegistrationsIfUpdated")
                Return False
            End Try
        End Function

        ''' <summary>
        ''' ギガファイル便・Standalone・全体・SaveについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterGigaFileStandaloneAllAndSave(Optional stateFilePath As String = "")
            OsRegistrationService.UnregisterGigaFileSendTo()
            OsRegistrationService.UnregisterGigaFileContextMenu()

            Dim st As GigaFileInstallState = LoadGigaFileState(stateFilePath)
            st.SetupCompleted = True
            st.EnableSendTo = False
            st.EnableContextMenu = False
            SaveGigaFileState(st, stateFilePath)
        End Sub
    End Class

End Namespace
