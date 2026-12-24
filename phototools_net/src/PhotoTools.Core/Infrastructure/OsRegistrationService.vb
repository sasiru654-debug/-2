Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 OsRegistrationService.vb
'   Windows レジストリ（HKCU）の右クリックメニュー、SendTo、デスクトップ／スタートメニューショートカット、埋め込みアイコンの登録・解除を担うOS連携基盤。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Reflection
Imports System.Runtime.InteropServices
Imports System.Text
Imports Microsoft.Win32
Imports PhotoTools.Core.Services

Namespace Infrastructure

    ''' <summary>
    ''' 旧バージョンのレジストリ右クリックメニュー残骸を清掃した際の結果サマリー。
    ''' </summary>
    Public Class LegacyContextMenuCleanupResult
        Public Property RemovedHkcuKeys As New List(Of String)()
        Public Property RemovedHklmKeys As New List(Of String)()
        Public Property RemainingHklmKeys As New List(Of String)()
        Public Property UacCancelled As Boolean = False

        Public ReadOnly Property TotalRemovedCount As Integer
            Get
                Return RemovedHkcuKeys.Count + RemovedHklmKeys.Count
            End Get
        End Property
    End Class

    ''' <summary>
    ''' HKCU レジストリ登録（フォルダ/ファイル右クリック / phototools:// プロトコル）・SendTo 連携・アイコン管理・ショートカット管理
    ''' </summary>
    Public NotInheritable Class OsRegistrationService
        ''' <summary>
        ''' OsRegistrationService のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const PhotoToolsIconFileName As String = "phototools.ico"
        Public Const GigaFileIconFileName As String = "gigafile.ico"
        Public Const WindowsStartupRunKeyPath As String = "Software\Microsoft\Windows\CurrentVersion\Run"
        Public Const WindowsStartupValueName As String = "PhotoTools"

        Private Const SHCNE_ASSOCCHANGED As Integer = &H8000000
        Private Const SHCNF_IDLIST As UInteger = 0UI

        ''' <summary>
        ''' SH・Change・Notifyに関する処理を実行する。
        ''' </summary>
        <DllImport("shell32.dll", CharSet:=CharSet.Auto, SetLastError:=False)>
        Private Shared Sub SHChangeNotify(wEventId As Integer, uFlags As UInteger, dwItem1 As IntPtr, dwItem2 As IntPtr)
        End Sub

        ''' <summary>
        ''' Windowsシェル・Association・Changedについて通知イベントを発行・配信する。
        ''' </summary>
        Public Shared Sub NotifyShellAssociationChanged()
            Try
                SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero)
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' PhotoTools.Core に埋め込まれたマルチサイズ .ico を永続アイコンフォルダへ展開してパスを返す
        ''' </summary>
        Public Shared Function EnsureExtractedIconFile(iconFileName As String) As String
            If String.IsNullOrWhiteSpace(iconFileName) Then Return ""
            Try
                Dim cleanName As String = Path.GetFileName(iconFileName.Trim())
                Dim resName As String = "PhotoTools.Core." & cleanName
                Dim asm As Assembly = GetType(OsRegistrationService).Assembly
                Using st As Stream = asm.GetManifestResourceStream(resName)
                    If st Is Nothing Then Return ""
                    Dim bytes As Byte()
                    Using ms As New MemoryStream()
                        st.CopyTo(ms)
                        bytes = ms.ToArray()
                    End Using
                    If bytes.Length = 0 Then Return ""

                    Dim iconDir As String = Path.Combine(ConfigService.GetPersistentAppDataDir(), "icons")
                    Directory.CreateDirectory(iconDir)
                    Dim destPath As String = Path.Combine(iconDir, cleanName)
                    Dim needWrite As Boolean = True
                    If File.Exists(destPath) Then
                        Try
                            Dim existingBytes As Byte() = File.ReadAllBytes(destPath)
                            If existingBytes.Length = bytes.Length Then
                                needWrite = False
                                For i As Integer = 0 To bytes.Length - 1
                                    If existingBytes(i) <> bytes(i) Then
                                        needWrite = True
                                        Exit For
                                    End If
                                Next
                            End If
                        Catch
                            needWrite = True
                        End Try
                    End If
                    If needWrite Then
                        File.WriteAllBytes(destPath, bytes)
                    End If
                    Return destPath
                End Using
            Catch ex As Exception
                AppLogger.WriteError("OsRegistrationService", ex, "EnsureExtractedIconFile:" & iconFileName)
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' ウィンドウタイトルバー／タスクバー表示用に埋め込み .ico から Icon を読み込む
        ''' </summary>
        Public Shared Function TryLoadEmbeddedIcon(iconFileName As String) As Icon
            If String.IsNullOrWhiteSpace(iconFileName) Then Return Nothing
            Try
                Dim cleanName As String = Path.GetFileName(iconFileName.Trim())
                Dim resName As String = "PhotoTools.Core." & cleanName
                Dim asm As Assembly = GetType(OsRegistrationService).Assembly
                Using st As Stream = asm.GetManifestResourceStream(resName)
                    If st Is Nothing Then Return Nothing
                    Using tmp As New Icon(st)
                        Return DirectCast(tmp.Clone(), Icon)
                    End Using
                End Using
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' メニュー・アイコン・値について対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveMenuIconValue(preferredIconFileName As String, fallbackExePath As String) As String
            Dim icoPath As String = EnsureExtractedIconFile(preferredIconFileName)
            If Not String.IsNullOrWhiteSpace(icoPath) AndAlso File.Exists(icoPath) Then
                Return icoPath
            End If
            Return If(String.IsNullOrWhiteSpace(fallbackExePath), "", fallbackExePath & ",0")
        End Function

        ''' <summary>
        ''' フォルダ・コンテキスト・メニューについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterFolderContextMenu(photoToolsExePath As String)
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If

            Dim iconValue As String = ResolveMenuIconValue(PhotoToolsIconFileName, photoToolsExePath)
            Dim menuRoots As String() = {
                "Software\Classes\Directory\shell\PhotoToolsEdit",
                "Software\Classes\Directory\Background\shell\PhotoToolsEdit"
            }

            For Each subKeyPath In menuRoots
                Using key As RegistryKey = Registry.CurrentUser.CreateSubKey(subKeyPath)
                    key.SetValue("", "被写体プロパティ (PhotoTools VB.NET)")
                    key.SetValue("Icon", iconValue)
                End Using
                Using cmdKey As RegistryKey = Registry.CurrentUser.CreateSubKey(subKeyPath & "\command")
                    Dim argToken As String = If(subKeyPath.Contains("Background"), "%V", "%1")
                    cmdKey.SetValue("", String.Format("""{0}"" --open ""{1}""", photoToolsExePath, argToken))
                End Using
            Next

            ' 旧バージョンの HKCU「被写体情報メモを作成」メニューが残っていれば自動で整理
            RemoveLegacyMemoContextMenus(allowUacPromptForHklm:=False)
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' フォルダ・コンテキスト・メニューについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterFolderContextMenu()
            Dim menuRoots As String() = {
                "Software\Classes\Directory\shell\PhotoToolsEdit",
                "Software\Classes\Directory\Background\shell\PhotoToolsEdit"
            }
            For Each subKeyPath In menuRoots
                Try
                    Registry.CurrentUser.DeleteSubKeyTree(subKeyPath, False)
                Catch
                End Try
            Next
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' ギガファイル便・コンテキスト・メニューについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterGigaFileContextMenu(gigaFileExePath As String)
            If String.IsNullOrWhiteSpace(gigaFileExePath) Then
                Throw New ArgumentException("GigaFileUploader.exe のパスが指定されていません。", NameOf(gigaFileExePath))
            End If
            RegisterGigaFileContextMenuCore(gigaFileExePath, "")
        End Sub

        ''' <summary>
        ''' ギガファイル便・コンテキスト・メニュー・Via・写真についてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterGigaFileContextMenuViaPhotoTools(photoToolsExePath As String)
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If
            RegisterGigaFileContextMenuCore(photoToolsExePath, "--gigafile ")
        End Sub

        ''' <summary>
        ''' ギガファイル便・コンテキスト・メニュー・中核についてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Private Shared Sub RegisterGigaFileContextMenuCore(exePath As String, extraArgPrefix As String)
            Dim iconValue As String = ResolveMenuIconValue(GigaFileIconFileName, exePath)
            Dim menuRoots As String() = {
                "Software\Classes\Directory\shell\PhotoToolsGigaFile",
                "Software\Classes\Directory\Background\shell\PhotoToolsGigaFile",
                "Software\Classes\*\shell\PhotoToolsGigaFile"
            }

            For Each subKeyPath In menuRoots
                Using key As RegistryKey = Registry.CurrentUser.CreateSubKey(subKeyPath)
                    key.SetValue("", "ギガファイル便で送る (PhotoTools)")
                    key.SetValue("Icon", iconValue)
                End Using
                Using cmdKey As RegistryKey = Registry.CurrentUser.CreateSubKey(subKeyPath & "\command")
                    Dim argToken As String = If(subKeyPath.Contains("Background"), "%V", "%1")
                    cmdKey.SetValue("", String.Format("""{0}"" {1}""{2}""", exePath, extraArgPrefix, argToken))
                End Using
            Next
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' ギガファイル便・コンテキスト・メニューについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterGigaFileContextMenu()
            Dim menuRoots As String() = {
                "Software\Classes\Directory\shell\PhotoToolsGigaFile",
                "Software\Classes\Directory\Background\shell\PhotoToolsGigaFile",
                "Software\Classes\*\shell\PhotoToolsGigaFile"
            }
            For Each subKeyPath In menuRoots
                Try
                    Registry.CurrentUser.DeleteSubKeyTree(subKeyPath, False)
                Catch
                End Try
            Next
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' 過去フォルダ・メモ・メニュー・キーが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsLegacyMemoMenuKey(subKeyName As String, subKey As RegistryKey) As Boolean
            If subKey Is Nothing Then Return False
            Dim defaultText As String = If(TryCast(subKey.GetValue(""), String), "")
            Dim muiVerb As String = If(TryCast(subKey.GetValue("MUIVerb"), String), "")
            If defaultText.IndexOf("被写体情報メモ", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               muiVerb.IndexOf("被写体情報メモ", StringComparison.OrdinalIgnoreCase) >= 0 Then
                Return True
            End If

            Dim knownNames As String() = {
                "MakePhotoInfo",
                "PhotoInfoMemo",
                "CreatePhotoInfoMemo",
                "PhotoToolsMemo",
                "PhotoTools_Memo"
            }
            For Each kn In knownNames
                If String.Equals(subKeyName, kn, StringComparison.OrdinalIgnoreCase) Then
                    Return True
                End If
            Next
            Return False
        End Function

        ''' <summary>
        ''' 過去フォルダ・メモ・Sub・Keysが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindLegacyMemoSubKeys(hive As RegistryKey) As List(Of String)
            Dim found As New List(Of String)()
            Dim parentPaths As String() = {
                "Software\Classes\Directory\shell",
                "Software\Classes\Directory\Background\shell",
                "Software\Classes\Folder\shell",
                "Software\Classes\*\shell"
            }
            For Each parentPath In parentPaths
                Try
                    Using parentKey As RegistryKey = hive.OpenSubKey(parentPath, writable:=False)
                        If parentKey Is Nothing Then Continue For
                        For Each subName In parentKey.GetSubKeyNames()
                            Try
                                Using childKey As RegistryKey = parentKey.OpenSubKey(subName, writable:=False)
                                    If IsLegacyMemoMenuKey(subName, childKey) Then
                                        found.Add(parentPath & "\" & subName)
                                    End If
                                End Using
                            Catch
                            End Try
                        Next
                    End Using
                Catch
                End Try
            Next
            Return found
        End Function

        ''' <summary>
        ''' 旧バージョンの右クリックメニュー「被写体情報メモを作成」を HKCU（および任意で UAC 昇格により HKLM）から削除する
        ''' </summary>
        Public Shared Function RemoveLegacyMemoContextMenus(Optional allowUacPromptForHklm As Boolean = False) As LegacyContextMenuCleanupResult
            Dim res As New LegacyContextMenuCleanupResult()

            ' 1. HKCU 側（管理者権限不要で即時削除）
            Dim hkcuTargets As List(Of String) = FindLegacyMemoSubKeys(Registry.CurrentUser)
            For Each relPath In hkcuTargets
                Try
                    Registry.CurrentUser.DeleteSubKeyTree(relPath, False)
                    res.RemovedHkcuKeys.Add("HKCU\" & relPath)
                Catch ex As Exception
                    AppLogger.WriteError("OsRegistrationService", ex, "RemoveLegacyMemo.HKCU:" & relPath)
                End Try
            Next

            ' 2. HKLM 側（古い管理者登録が残っている場合を検出）
            Dim hklmTargets As List(Of String) = FindLegacyMemoSubKeys(Registry.LocalMachine)
            If hklmTargets.Count > 0 Then
                If allowUacPromptForHklm Then
                    Dim tempCmd As String = Path.Combine(Path.GetTempPath(), "PhotoTools_CleanLegacyMenu_" & Guid.NewGuid().ToString("N") & ".cmd")
                    Try
                        Dim sb As New StringBuilder()
                        sb.AppendLine("@echo off")
                        For Each relPath In hklmTargets
                            sb.AppendFormat("reg delete ""HKLM\{0}"" /f >nul 2>&1", relPath).AppendLine()
                        Next
                        File.WriteAllText(tempCmd, sb.ToString(), New UTF8Encoding(False))

                        Dim psi As New ProcessStartInfo("cmd.exe", "/c """ & tempCmd & """") With {
                            .UseShellExecute = True,
                            .Verb = "runas",
                            .WindowStyle = ProcessWindowStyle.Hidden
                        }
                        Using proc As Process = Process.Start(psi)
                            If proc IsNot Nothing Then
                                proc.WaitForExit(15000)
                            End If
                        End Using
                    Catch ex As System.ComponentModel.Win32Exception When ex.NativeErrorCode = 1223
                        res.UacCancelled = True
                    Catch ex As Exception
                        AppLogger.WriteError("OsRegistrationService", ex, "RemoveLegacyMemo.HKLM")
                    Finally
                        Try
                            If File.Exists(tempCmd) Then File.Delete(tempCmd)
                        Catch
                        End Try
                    End Try

                    ' 削除後の残存を再確認
                    Dim stillLeft As HashSet(Of String) = New HashSet(Of String)(FindLegacyMemoSubKeys(Registry.LocalMachine), StringComparer.OrdinalIgnoreCase)
                    For Each relPath In hklmTargets
                        If stillLeft.Contains(relPath) Then
                            res.RemainingHklmKeys.Add("HKLM\" & relPath)
                        Else
                            res.RemovedHklmKeys.Add("HKLM\" & relPath)
                        End If
                    Next
                Else
                    For Each relPath In hklmTargets
                        res.RemainingHklmKeys.Add("HKLM\" & relPath)
                    Next
                End If
            End If

            If res.TotalRemovedCount > 0 Then
                NotifyShellAssociationChanged()
            End If
            Return res
        End Function

        ''' <summary>
        ''' カスタム・ProtocolについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterCustomProtocol(photoToolsExePath As String)
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If

            Dim iconValue As String = ResolveMenuIconValue(PhotoToolsIconFileName, photoToolsExePath)
            Using protoKey As RegistryKey = Registry.CurrentUser.CreateSubKey("Software\Classes\phototools")
                protoKey.SetValue("", "URL:PhotoTools Protocol")
                protoKey.SetValue("URL Protocol", "")
            End Using
            Using iconKey As RegistryKey = Registry.CurrentUser.CreateSubKey("Software\Classes\phototools\DefaultIcon")
                iconKey.SetValue("", iconValue)
            End Using
            Using cmdKey As RegistryKey = Registry.CurrentUser.CreateSubKey("Software\Classes\phototools\shell\open\command")
                cmdKey.SetValue("", String.Format("""{0}"" --protocol ""%1""", photoToolsExePath))
            End Using
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' カスタム・ProtocolについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterCustomProtocol()
            Try
                Registry.CurrentUser.DeleteSubKeyTree("Software\Classes\phototools", False)
            Catch
            End Try
            NotifyShellAssociationChanged()
        End Sub

        ''' <summary>
        ''' ギガファイル便・送る(SendTo)・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetGigaFileSendToPath() As String
            Dim sendToDir As String = Environment.GetFolderPath(Environment.SpecialFolder.SendTo)
            Return Path.Combine(sendToDir, "ギガファイル便で送る (VB.NET).cmd")
        End Function

        ''' <summary>
        ''' ギガファイル便・送る(SendTo)についてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Function RegisterGigaFileSendTo(gigaFileExePath As String) As String
            If String.IsNullOrWhiteSpace(gigaFileExePath) Then
                Throw New ArgumentException("GigaFileUploader.exe のパスが指定されていません。", NameOf(gigaFileExePath))
            End If
            Dim cmdPath As String = GetGigaFileSendToPath()
            Dim content As String =
                "@echo off" & ControlChars.CrLf &
                "chcp 65001 >nul" & ControlChars.CrLf &
                "start """" """ & gigaFileExePath & """ %*" & ControlChars.CrLf
            File.WriteAllText(cmdPath, content, New UTF8Encoding(False))
            Return cmdPath
        End Function

        ''' <summary>
        ''' ギガファイル便・送る(SendTo)・Via・写真・ToolsについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Function RegisterGigaFileSendToViaPhotoTools(photoToolsExePath As String) As String
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If
            Dim cmdPath As String = GetGigaFileSendToPath()
            Dim content As String =
                "@echo off" & ControlChars.CrLf &
                "chcp 65001 >nul" & ControlChars.CrLf &
                "start """" """ & photoToolsExePath & """ --gigafile %*" & ControlChars.CrLf
            File.WriteAllText(cmdPath, content, New UTF8Encoding(False))
            Return cmdPath
        End Function

        ''' <summary>
        ''' ギガファイル便・送る(SendTo)についてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterGigaFileSendTo()
            Try
                Dim cmdPath As String = GetGigaFileSendToPath()
                If File.Exists(cmdPath) Then
                    File.Delete(cmdPath)
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' ギガファイル便・Desktop・ショートカット・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetGigaFileDesktopShortcutPath() As String
            Dim desktopDir As String = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            Return Path.Combine(desktopDir, "ギガファイル便アップローダー (PhotoTools).lnk")
        End Function

        ''' <summary>
        ''' ギガファイル便・Start・メニュー・ショートカット・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetGigaFileStartMenuShortcutPath() As String
            Dim programsDir As String = Environment.GetFolderPath(Environment.SpecialFolder.Programs)
            Return Path.Combine(programsDir, "PhotoTools", "ギガファイル便アップローダー.lnk")
        End Function

        ''' <summary>
        ''' ギガファイル便・Shortcuts・Via・写真・ToolsについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterGigaFileShortcutsViaPhotoTools(photoToolsExePath As String)
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If
            Dim workDir As String = If(Path.GetDirectoryName(photoToolsExePath), "")
            Dim iconLoc As String = ResolveMenuIconValue(GigaFileIconFileName, photoToolsExePath)

            Dim desktopLnk As String = GetGigaFileDesktopShortcutPath()
            CreateShellShortcut(desktopLnk, photoToolsExePath, "--gigafile", workDir, "ギガファイル便アップローダー (PhotoTools)", iconLoc)

            Dim startMenuLnk As String = GetGigaFileStartMenuShortcutPath()
            Dim startMenuFolder As String = Path.GetDirectoryName(startMenuLnk)
            If Not String.IsNullOrWhiteSpace(startMenuFolder) AndAlso Not Directory.Exists(startMenuFolder) Then
                Directory.CreateDirectory(startMenuFolder)
            End If
            CreateShellShortcut(startMenuLnk, photoToolsExePath, "--gigafile", workDir, "ギガファイル便アップローダー (PhotoTools)", iconLoc)
        End Sub

        ''' <summary>
        ''' ギガファイル便・ShortcutsについてOS・レジストリ・管理テーブルから登録解除する。
        ''' </summary>
        Public Shared Sub UnregisterGigaFileShortcuts()
            Try
                Dim desktopLnk As String = GetGigaFileDesktopShortcutPath()
                If File.Exists(desktopLnk) Then File.Delete(desktopLnk)
            Catch
            End Try

            Try
                Dim startMenuLnk As String = GetGigaFileStartMenuShortcutPath()
                If File.Exists(startMenuLnk) Then File.Delete(startMenuLnk)
                Dim startMenuFolder As String = Path.GetDirectoryName(startMenuLnk)
                If Not String.IsNullOrWhiteSpace(startMenuFolder) AndAlso Directory.Exists(startMenuFolder) Then
                    If Directory.GetFileSystemEntries(startMenuFolder).Length = 0 Then
                        Directory.Delete(startMenuFolder, False)
                    End If
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Windowsシェル・ショートカットについて新規に生成する。
        ''' </summary>
        Public Shared Sub CreateShellShortcut(lnkPath As String,
                                              targetPath As String,
                                              arguments As String,
                                              workingDir As String,
                                              description As String,
                                              iconLocation As String)
            If String.IsNullOrWhiteSpace(lnkPath) OrElse String.IsNullOrWhiteSpace(targetPath) Then Return
            Dim parentDir As String = Path.GetDirectoryName(lnkPath)
            If Not String.IsNullOrWhiteSpace(parentDir) AndAlso Not Directory.Exists(parentDir) Then
                Directory.CreateDirectory(parentDir)
            End If

            Dim shellType As Type = Type.GetTypeFromProgID("WScript.Shell")
            If shellType Is Nothing Then
                Throw New InvalidOperationException("WScript.Shell が利用できないためショートカットを作成できませんでした。")
            End If

            Dim shellObj As Object = Activator.CreateInstance(shellType)
            Dim shortcutObj As Object = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, Nothing, shellObj, New Object() {lnkPath})
            Dim shortcutType As Type = shortcutObj.GetType()

            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, Nothing, shortcutObj, New Object() {targetPath})
            If Not String.IsNullOrWhiteSpace(arguments) Then
                shortcutType.InvokeMember("Arguments", BindingFlags.SetProperty, Nothing, shortcutObj, New Object() {arguments})
            End If
            If Not String.IsNullOrWhiteSpace(workingDir) Then
                shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, Nothing, shortcutObj, New Object() {workingDir})
            End If
            If Not String.IsNullOrWhiteSpace(description) Then
                shortcutType.InvokeMember("Description", BindingFlags.SetProperty, Nothing, shortcutObj, New Object() {description})
            End If
            If Not String.IsNullOrWhiteSpace(iconLocation) Then
                shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, Nothing, shortcutObj, New Object() {iconLocation})
            End If
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, Nothing, shortcutObj, Nothing)
        End Sub

        ' ====================================================================
        ' Windows 起動時の自動起動（HKCU\...\Run、サービス化不要・UAC不要）
        ' ====================================================================

        ''' <summary>
        ''' Windows・Startup・Commandについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildWindowsStartupCommand(photoToolsExePath As String) As String
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then Return ""
            Dim cleanExe As String = photoToolsExePath.Trim().Trim(""""c)
            If String.IsNullOrWhiteSpace(cleanExe) Then Return ""
            Return String.Format("""{0}"" --tray", cleanExe)
        End Function

        ''' <summary>
        ''' Windows・StartupについてOS・レジストリ・管理テーブルへ登録する。
        ''' </summary>
        Public Shared Sub RegisterWindowsStartup(photoToolsExePath As String)
            If String.IsNullOrWhiteSpace(photoToolsExePath) Then
                Throw New ArgumentException("PhotoTools.exe のパスが指定されていません。", NameOf(photoToolsExePath))
            End If
            Dim cmd As String = BuildWindowsStartupCommand(photoToolsExePath)
            Using runKey As RegistryKey = Registry.CurrentUser.CreateSubKey(WindowsStartupRunKeyPath)
                If runKey Is Nothing Then
                    Throw New InvalidOperationException("スタートアップ登録キーを開けませんでした。")
                End If
                runKey.SetValue(WindowsStartupValueName, cmd, RegistryValueKind.String)
            End Using
            AppLogger.Write("OsRegistrationService", "Windows 起動時の自動起動を登録しました: " & cmd, "INFO")
        End Sub

        ''' <summary>
        ''' Windows・StartupについてOS・レジストリ・管理テーブルから登録解除する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Sub UnregisterWindowsStartup()
            Try
                Using runKey As RegistryKey = Registry.CurrentUser.OpenSubKey(WindowsStartupRunKeyPath, writable:=True)
                    If runKey IsNot Nothing Then
                        runKey.DeleteValue(WindowsStartupValueName, throwOnMissingValue:=False)
                    End If
                End Using
                AppLogger.Write("OsRegistrationService", "Windows 起動時の自動起動を解除しました。", "INFO")
            Catch ex As Exception
                AppLogger.WriteError("OsRegistrationService", ex, "UnregisterWindowsStartup")
            End Try
        End Sub

        ''' <summary>
        ''' Registered・Windows・Startup・Commandについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetRegisteredWindowsStartupCommand() As String
            Try
                Using runKey As RegistryKey = Registry.CurrentUser.OpenSubKey(WindowsStartupRunKeyPath, writable:=False)
                    If runKey Is Nothing Then Return ""
                    Dim raw As String = TryCast(runKey.GetValue(WindowsStartupValueName), String)
                    Return If(raw, "").Trim()
                End Using
            Catch
                Return ""
            End Try
        End Function

        ''' <summary>
        ''' Windows・Startup・Registeredが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsWindowsStartupRegistered(Optional expectedExePath As String = "") As Boolean
            Dim cmd As String = GetRegisteredWindowsStartupCommand()
            If String.IsNullOrWhiteSpace(cmd) Then Return False
            If String.IsNullOrWhiteSpace(expectedExePath) Then Return True
            Dim expectedCmd As String = BuildWindowsStartupCommand(expectedExePath)
            If String.Equals(cmd, expectedCmd, StringComparison.OrdinalIgnoreCase) Then Return True
            Dim cleanExe As String = expectedExePath.Trim().Trim(""""c)
            Return cmd.IndexOf(cleanExe, StringComparison.OrdinalIgnoreCase) >= 0
        End Function
    End Class

End Namespace
