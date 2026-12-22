Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.IO.Compression
Imports System.Linq
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports Microsoft.Win32
Imports PhotoTools.Core.Services

Namespace Infrastructure

    Public Enum InstallerActionMode
        FreshInstall = 0
        Upgrade = 1
        Reinstall = 2
        Downgrade = 3
    End Enum

    Public Class InstallerPackageMetadata
        Public Property AppId As String = "PhotoTools_Net"
        Public Property TargetKind As String = "App"
        Public Property DisplayName As String = "PhotoTools (VB.NET版)"
        Public Property Version As String = "1.1.0"
        Public Property MainExeName As String = "PhotoTools.exe"
        Public Property DefaultInstallFolderName As String = "PhotoTools"
        Public Property Publisher As String = "PhotoTools"
        Public Property BuildTimestamp As String = ""
    End Class

    Public Class InstalledAppManifest
        Public Property AppId As String = ""
        Public Property TargetKind As String = ""
        Public Property DisplayName As String = ""
        Public Property Version As String = ""
        Public Property MainExeName As String = ""
        Public Property InstallDir As String = ""
        Public Property InstalledAt As String = ""
        Public Property UpdatedAt As String = ""
        Public Property DesktopShortcutPath As String = ""
        Public Property StartMenuShortcutPath As String = ""
        Public Property ManagedFiles As New List(Of String)()
    End Class

    Public Class InstallRecordPointer
        Public Property AppId As String = ""
        Public Property InstallDir As String = ""
        Public Property Version As String = ""
        Public Property UpdatedAt As String = ""
    End Class

    Public Class ExistingInstallInfo
        Public Property IsInstalled As Boolean = False
        Public Property InstallDir As String = ""
        Public Property InstalledVersion As String = ""
        Public Property DetectedSource As String = ""
        Public Property Manifest As InstalledAppManifest = Nothing
    End Class

    Public Class InstallExecutionOptions
        Public Property InstallDir As String = ""
        Public Property CreateDesktopShortcut As Boolean = True
        Public Property CreateStartMenuShortcut As Boolean = True
        Public Property ApplyOsRegistrations As Boolean = True
        Public Property RegisterContextMenu As Boolean = True
        Public Property RegisterSendTo As Boolean = True
        Public Property RegisterProtocol As Boolean = True
        Public Property RegisterGigaFileContextMenu As Boolean = True
        Public Property RegisterGigaFileShortcuts As Boolean = True
        Public Property RegisterWindowsStartup As Boolean = True
        Public Property CleanupLegacyPsFiles As Boolean = False
    End Class

    Public Class InstallExecutionResult
        Public Property Success As Boolean = False
        Public Property ActionMode As InstallerActionMode = InstallerActionMode.FreshInstall
        Public Property InstallDir As String = ""
        Public Property MainExePath As String = ""
        Public Property InstalledVersion As String = ""
        Public Property PreviousVersion As String = ""
        Public Property DeployedFileCount As Integer = 0
        Public Property RemovedObsoleteFileCount As Integer = 0
        Public Property RegisteredItems As New List(Of String)()
        Public Property LegacyClickOnceEntries As New List(Of String)()
        Public Property RemovedLegacyPsItems As New List(Of String)()
        Public Property ErrorMessage As String = ""
    End Class

    ''' <summary>
    ''' 単一ファイルインストーラー (.exe) の導入・自動アップデート判定・HKCU アプリ登録・アンインストール管理
    ''' </summary>
    Public NotInheritable Class SingleFileInstallerService
        Private Sub New()
        End Sub

        Public Const ManifestFileName As String = "install_manifest.json"
        Public Const DefaultUnifiedInstallDir As String = "D:\PhotoTools"
        Public Const AppIdPhotoTools As String = "PhotoTools_Net"
        Public Const AppIdGigaFile As String = "PhotoTools_GigaFile"
        Public Const AppIdLegacyScanner As String = "PhotoTools_LegacyScanner"

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        Public Shared Function GetManifestFileName(appId As String) As String
            If String.IsNullOrWhiteSpace(appId) Then Return ManifestFileName
            Dim safe As String = appId.Trim()
            For Each ch In Path.GetInvalidFileNameChars()
                safe = safe.Replace(ch, "_"c)
            Next
            Return "install_manifest_" & safe & ".json"
        End Function

        Public Shared Function GetUninstallRegistryKeyPath(appId As String) As String
            Dim safeId As String = If(String.IsNullOrWhiteSpace(appId), AppIdPhotoTools, appId.Trim())
            Return "Software\Microsoft\Windows\CurrentVersion\Uninstall\" & safeId
        End Function

        Public Shared Function GetInstallRecordPointerPath(appId As String) As String
            Dim safeId As String = If(String.IsNullOrWhiteSpace(appId), AppIdPhotoTools, appId.Trim())
            Return Path.Combine(ConfigService.GetPersistentAppDataDir(), "installer_record_" & safeId & ".json")
        End Function

        Public Shared Function GetDefaultInstallDir(defaultFolderName As String) As String
            Try
                If Directory.Exists(DefaultUnifiedInstallDir) OrElse Directory.Exists("D:\") Then
                    Return DefaultUnifiedInstallDir
                End If
            Catch
            End Try
            Dim folderName As String = If(String.IsNullOrWhiteSpace(defaultFolderName), "PhotoTools", defaultFolderName.Trim())
            Dim localAppData As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            If String.IsNullOrWhiteSpace(localAppData) Then
                Return Path.Combine("C:\Users\Public", folderName)
            End If
            Return Path.Combine(localAppData, "Programs", folderName)
        End Function

        ''' <summary>
        ''' ClickOnce キャッシュ領域 (\Apps\2.0\) 配下のパスかどうかを判定する
        ''' </summary>
        Public Shared Function IsClickOncePath(pathStr As String) As Boolean
            If String.IsNullOrWhiteSpace(pathStr) Then Return False
            Dim norm As String = pathStr.Replace("/"c, "\"c)
            Return norm.IndexOf("\Apps\2.0\", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   norm.EndsWith("\Apps\2.0", StringComparison.OrdinalIgnoreCase)
        End Function

        Public Shared Function GetAppDesktopShortcutPath(meta As InstallerPackageMetadata) As String
            Dim desktopDir As String = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            Dim label As String
            If String.Equals(meta.TargetKind, "GigaFile", StringComparison.OrdinalIgnoreCase) Then
                label = "ギガファイル便アップローダー.lnk"
            ElseIf String.Equals(meta.TargetKind, "LegacyScanner", StringComparison.OrdinalIgnoreCase) Then
                label = "PhotoTools 過去アカウント発掘ツール.lnk"
            Else
                label = "PhotoTools (VB.NET).lnk"
            End If
            Return Path.Combine(desktopDir, label)
        End Function

        Public Shared Function GetAppStartMenuShortcutPath(meta As InstallerPackageMetadata) As String
            Dim programsDir As String = Environment.GetFolderPath(Environment.SpecialFolder.Programs)
            If String.Equals(meta.TargetKind, "GigaFile", StringComparison.OrdinalIgnoreCase) Then
                Return Path.Combine(programsDir, "PhotoTools", "ギガファイル便アップローダー (単体).lnk")
            ElseIf String.Equals(meta.TargetKind, "LegacyScanner", StringComparison.OrdinalIgnoreCase) Then
                Return Path.Combine(programsDir, "PhotoTools", "過去フォルダ Xアカウント発掘ツール.lnk")
            End If
            Return Path.Combine(programsDir, "PhotoTools", "PhotoTools (VB.NET).lnk")
        End Function

        Public Shared Function ParseVersionSafe(raw As String) As Version
            If String.IsNullOrWhiteSpace(raw) Then Return New Version(0, 0, 0, 0)
            Dim s As String = raw.Trim()
            If s.StartsWith("v", StringComparison.OrdinalIgnoreCase) Then
                s = s.Substring(1).Trim()
            End If
            Dim dashIdx As Integer = s.IndexOf("-"c)
            If dashIdx >= 0 Then s = s.Substring(0, dashIdx)
            Dim plusIdx As Integer = s.IndexOf("+"c)
            If plusIdx >= 0 Then s = s.Substring(0, plusIdx)

            Dim parts As String() = s.Split("."c, StringSplitOptions.RemoveEmptyEntries)
            Dim nums(3) As Integer
            For i As Integer = 0 To Math.Min(3, parts.Length - 1)
                Dim n As Integer = 0
                If Integer.TryParse(parts(i).Trim(), n) AndAlso n >= 0 Then
                    nums(i) = n
                End If
            Next
            Return New Version(nums(0), nums(1), nums(2), nums(3))
        End Function

        ''' <summary>
        ''' 負数: incoming が新しい (Upgrade), 0: 同一 (Reinstall), 正数: current が新しい (Downgrade)
        ''' </summary>
        Public Shared Function CompareVersions(currentVersion As String, incomingVersion As String) As Integer
            Dim vCur As Version = ParseVersionSafe(currentVersion)
            Dim vNew As Version = ParseVersionSafe(incomingVersion)
            Return vCur.CompareTo(vNew)
        End Function

        Public Shared Function DetermineActionMode(existing As ExistingInstallInfo, incomingVersion As String) As InstallerActionMode
            If existing Is Nothing OrElse Not existing.IsInstalled Then
                Return InstallerActionMode.FreshInstall
            End If
            If String.IsNullOrWhiteSpace(existing.InstalledVersion) Then
                Return InstallerActionMode.Upgrade
            End If
            Dim cmp As Integer = CompareVersions(existing.InstalledVersion, incomingVersion)
            If cmp < 0 Then Return InstallerActionMode.Upgrade
            If cmp = 0 Then Return InstallerActionMode.Reinstall
            Return InstallerActionMode.Downgrade
        End Function

        Private Shared Function ReadManifestFileSafe(manifestPath As String) As InstalledAppManifest
            If String.IsNullOrWhiteSpace(manifestPath) OrElse Not File.Exists(manifestPath) Then Return Nothing
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(manifestPath)
                If String.IsNullOrWhiteSpace(raw) Then Return Nothing
                Return JsonSerializer.Deserialize(Of InstalledAppManifest)(raw, _jsonOpts)
            Catch ex As Exception
                AppLogger.WriteError("SingleFileInstallerService", ex, "ReadManifestFileSafe:" & manifestPath)
                Return Nothing
            End Try
        End Function

        Public Shared Function LoadManifest(installDir As String, Optional appId As String = "") As InstalledAppManifest
            If String.IsNullOrWhiteSpace(installDir) Then Return Nothing
            If Not String.IsNullOrWhiteSpace(appId) Then
                Dim perAppPath As String = Path.Combine(installDir, GetManifestFileName(appId))
                Dim perAppMf As InstalledAppManifest = ReadManifestFileSafe(perAppPath)
                If perAppMf IsNot Nothing Then Return perAppMf

                Dim legacyMf As InstalledAppManifest = ReadManifestFileSafe(Path.Combine(installDir, ManifestFileName))
                If legacyMf IsNot Nothing AndAlso
                   (String.IsNullOrWhiteSpace(legacyMf.AppId) OrElse String.Equals(legacyMf.AppId, appId, StringComparison.OrdinalIgnoreCase)) Then
                    Return legacyMf
                End If
                Return Nothing
            End If

            Dim primary As InstalledAppManifest = ReadManifestFileSafe(Path.Combine(installDir, ManifestFileName))
            If primary IsNot Nothing Then Return primary
            Dim appMf As InstalledAppManifest = ReadManifestFileSafe(Path.Combine(installDir, GetManifestFileName(AppIdPhotoTools)))
            If appMf IsNot Nothing Then Return appMf
            Return ReadManifestFileSafe(Path.Combine(installDir, GetManifestFileName(AppIdGigaFile)))
        End Function

        Public Shared Sub SaveManifest(installDir As String, manifest As InstalledAppManifest)
            If String.IsNullOrWhiteSpace(installDir) OrElse manifest Is Nothing Then Return
            Dim manifestPath As String = Path.Combine(installDir, GetManifestFileName(manifest.AppId))
            Dim json As String = JsonSerializer.Serialize(manifest, _jsonOpts)
            EncodingHelper.WriteAllTextUtf8BomCrlf(manifestPath, json)

            ' 旧単一マニフェストが同一AppIdのものならアプリ別マニフェストへ移行済みのため整理
            Try
                Dim legacyPath As String = Path.Combine(installDir, ManifestFileName)
                If Not String.Equals(manifestPath, legacyPath, StringComparison.OrdinalIgnoreCase) AndAlso File.Exists(legacyPath) Then
                    Dim legacyMf As InstalledAppManifest = ReadManifestFileSafe(legacyPath)
                    If legacyMf IsNot Nothing AndAlso
                       (String.IsNullOrWhiteSpace(legacyMf.AppId) OrElse String.Equals(legacyMf.AppId, manifest.AppId, StringComparison.OrdinalIgnoreCase)) Then
                        File.Delete(legacyPath)
                    End If
                End If
            Catch
            End Try
        End Sub

        Public Shared Function GetSiblingManagedFiles(installDir As String, excludeAppId As String) As HashSet(Of String)
            Dim result As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If String.IsNullOrWhiteSpace(installDir) OrElse Not Directory.Exists(installDir) Then Return result
            Try
                For Each mfPath In Directory.EnumerateFiles(installDir, "install_manifest*.json", SearchOption.TopDirectoryOnly)
                    Dim mf As InstalledAppManifest = ReadManifestFileSafe(mfPath)
                    If mf Is Nothing OrElse mf.ManagedFiles Is Nothing Then Continue For
                    If Not String.IsNullOrWhiteSpace(excludeAppId) AndAlso
                       String.Equals(mf.AppId, excludeAppId, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If
                    For Each rel In mf.ManagedFiles
                        If Not String.IsNullOrWhiteSpace(rel) Then
                            result.Add(rel.Replace("/"c, "\"c).TrimStart("\"c))
                        End If
                    Next
                Next
            Catch
            End Try
            Return result
        End Function

        Private Shared Function IsProtectedUserRelativePath(relPath As String) As Boolean
            If String.IsNullOrWhiteSpace(relPath) Then Return True
            Dim norm As String = relPath.Replace("/"c, "\"c).TrimStart("\"c)
            Dim fileName As String = Path.GetFileName(norm)
            If String.Equals(fileName, "settings.ini", StringComparison.OrdinalIgnoreCase) Then Return True
            If norm.StartsWith("data\", StringComparison.OrdinalIgnoreCase) Then Return True
            If norm.StartsWith("common\", StringComparison.OrdinalIgnoreCase) Then Return True
            If norm.StartsWith("editor\", StringComparison.OrdinalIgnoreCase) Then Return True
            If norm.StartsWith("workflow\", StringComparison.OrdinalIgnoreCase) Then Return True
            If norm.StartsWith("gigafile\", StringComparison.OrdinalIgnoreCase) Then Return True
            Dim ext As String = Path.GetExtension(fileName)
            If String.Equals(ext, ".ps1", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(ext, ".bat", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(ext, ".vbs", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
            Return False
        End Function

        Private Shared ReadOnly _legacyPsRootFileNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "PhotoToolsMaster.ps1",
            "LedgerViewer.ps1",
            "MakePhotoInfo.bat",
            "RegisterContextMenu.bat",
            "RegisterProtocol.bat",
            "RunTestManager.bat",
            "StartDailyWorkflow.bat",
            "StartLedgerViewer.bat",
            "StartPhotoToolsMaster.bat",
            "SyncExcelFromTxt.bat",
            "UnblockFiles.bat",
            "StartUpdater.bat"
        }

        Private Shared ReadOnly _legacyPsDirNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "common",
            "editor",
            "workflow",
            "gigafile",
            "icons",
            "tests"
        }

        Private Shared Function IsLegacyPsRootVbsName(fileName As String) As Boolean
            If String.IsNullOrWhiteSpace(fileName) Then Return False
            If Not fileName.EndsWith(".vbs", StringComparison.OrdinalIgnoreCase) Then Return False
            Return fileName.StartsWith("StartPhotoTools", StringComparison.OrdinalIgnoreCase) OrElse
                   fileName.StartsWith("StartDailyWorkflow", StringComparison.OrdinalIgnoreCase) OrElse
                   fileName.StartsWith("StartLedgerViewer", StringComparison.OrdinalIgnoreCase) OrElse
                   fileName.StartsWith("MakePhotoInfo", StringComparison.OrdinalIgnoreCase)
        End Function

        Private Shared Function IsLegacyPsUpdaterDir(updaterDirPath As String) As Boolean
            If String.IsNullOrWhiteSpace(updaterDirPath) OrElse Not Directory.Exists(updaterDirPath) Then Return False
            ' VB.NET版アップデータが存在するフォルダは絶対に削除対象にしない
            If File.Exists(Path.Combine(updaterDirPath, "PhotoToolsNetUpdater.ps1")) OrElse
               File.Exists(Path.Combine(updaterDirPath, "BuildSingleFileInstaller.ps1")) Then
                Return False
            End If
            Return File.Exists(Path.Combine(updaterDirPath, "PhotoToolsUpdater.ps1")) OrElse
                   File.Exists(Path.Combine(updaterDirPath, "StartPhotoToolsUpdater.vbs"))
        End Function

        ''' <summary>
        ''' インストール先フォルダ (D:\PhotoTools 等) 内に残存する旧PowerShell版の不要ファイル／フォルダ一覧を返す。
        ''' settings.ini・data\・logs\・backup\・VB.NETアプリファイル・ユーザー独自ファイルは一切対象にしない。
        ''' </summary>
        Public Shared Function FindLegacyPowerShellArtifacts(installDir As String) As List(Of String)
            Dim found As New List(Of String)()
            If String.IsNullOrWhiteSpace(installDir) OrElse Not Directory.Exists(installDir) Then Return found

            ' .NET ソースリポジトリ誤操作防止ガード
            If File.Exists(Path.Combine(installDir, "PhotoTools.sln")) Then Return found

            Dim managedFiles As HashSet(Of String) = GetSiblingManagedFiles(installDir, "")

            Try
                For Each f In Directory.EnumerateFiles(installDir, "*", SearchOption.TopDirectoryOnly)
                    Dim name As String = Path.GetFileName(f)
                    If String.IsNullOrWhiteSpace(name) Then Continue For
                    If String.Equals(name, "settings.ini", StringComparison.OrdinalIgnoreCase) Then Continue For
                    If name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) Then Continue For
                    If managedFiles.Contains(name) Then Continue For

                    If _legacyPsRootFileNames.Contains(name) OrElse IsLegacyPsRootVbsName(name) Then
                        found.Add(name)
                    End If
                Next
            Catch
            End Try

            Try
                For Each d In Directory.EnumerateDirectories(installDir, "*", SearchOption.TopDirectoryOnly)
                    Dim dirName As String = Path.GetFileName(d)
                    If String.IsNullOrWhiteSpace(dirName) Then Continue For
                    If String.Equals(dirName, "data", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(dirName, "logs", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(dirName, "backup", StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If

                    If _legacyPsDirNames.Contains(dirName) Then
                        found.Add(dirName & "\")
                    ElseIf String.Equals(dirName, "updater", StringComparison.OrdinalIgnoreCase) AndAlso IsLegacyPsUpdaterDir(d) Then
                        found.Add(dirName & "\")
                    End If
                Next
            Catch
            End Try

            found.Sort(StringComparer.OrdinalIgnoreCase)
            Return found
        End Function

        ''' <summary>
        ''' 旧PowerShell版の不要ファイル／フォルダのみを安全に削除する（settings.ini・data\・VB.NET本体・ユーザー独自ファイルは完全保護）
        ''' </summary>
        Public Shared Function CleanupLegacyPowerShellArtifacts(installDir As String) As List(Of String)
            Dim removed As New List(Of String)()
            Dim targets As List(Of String) = FindLegacyPowerShellArtifacts(installDir)
            If targets.Count = 0 Then Return removed

            For Each rel In targets
                Dim isDir As Boolean = rel.EndsWith("\", StringComparison.Ordinal)
                Dim cleanRel As String = rel.TrimEnd("\"c)
                Dim fullPath As String = Path.Combine(installDir, cleanRel)
                Try
                    If isDir Then
                        If Directory.Exists(fullPath) Then
                            FolderInfoTipService.ClearAttributesRecursive(fullPath)
                            Directory.Delete(fullPath, True)
                            removed.Add(rel)
                        End If
                    Else
                        If File.Exists(fullPath) Then
                            Try
                                File.SetAttributes(fullPath, FileAttributes.Normal)
                            Catch
                            End Try
                            File.Delete(fullPath)
                            removed.Add(rel)
                        End If
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("SingleFileInstallerService", ex, "CleanupLegacyPowerShellArtifacts:" & fullPath)
                End Try
            Next

            If removed.Count > 0 Then
                AppLogger.Write("SingleFileInstallerService", String.Format("旧PS版不要ファイル整理完了: Dir={0}, Removed={1}", installDir, removed.Count), "INFO")
            End If
            Return removed
        End Function

        Public Shared Function DetectExistingInstall(meta As InstallerPackageMetadata,
                                                     Optional overrideDefaultDir As String = "",
                                                     Optional skipSystemLookup As Boolean = False) As ExistingInstallInfo
            Dim result As New ExistingInstallInfo()
            If meta Is Nothing Then Return result

            If Not skipSystemLookup Then
                ' 1. HKCU Uninstall レジストリから検出（最優先・ClickOnceキャッシュ領域は除外）
                Try
                    Using key As RegistryKey = Registry.CurrentUser.OpenSubKey(GetUninstallRegistryKeyPath(meta.AppId), False)
                        If key IsNot Nothing Then
                            Dim regLoc As String = TryCast(key.GetValue("InstallLocation"), String)
                            Dim regVer As String = TryCast(key.GetValue("DisplayVersion"), String)
                            If Not String.IsNullOrWhiteSpace(regLoc) AndAlso Not IsClickOncePath(regLoc) AndAlso Directory.Exists(regLoc) Then
                                Dim mf As InstalledAppManifest = LoadManifest(regLoc, meta.AppId)
                                Dim exePath As String = Path.Combine(regLoc, meta.MainExeName)
                                If mf IsNot Nothing OrElse File.Exists(exePath) Then
                                    result.IsInstalled = True
                                    result.InstallDir = regLoc.TrimEnd("\"c)
                                    result.Manifest = mf
                                    result.InstalledVersion = If(mf IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mf.Version), mf.Version, If(regVer, ""))
                                    result.DetectedSource = "Registry"
                                    Return result
                                End If
                            End If
                        End If
                    End Using
                Catch ex As Exception
                    AppLogger.WriteError("SingleFileInstallerService", ex, "DetectExistingInstall.Registry")
                End Try

                ' 2. 永続ポインタファイルから検出（ClickOnceキャッシュ領域は除外）
                Try
                    Dim ptrPath As String = GetInstallRecordPointerPath(meta.AppId)
                    If File.Exists(ptrPath) Then
                        Dim raw As String = EncodingHelper.ReadAllTextUtf8(ptrPath)
                        Dim ptr As InstallRecordPointer = JsonSerializer.Deserialize(Of InstallRecordPointer)(raw, _jsonOpts)
                        If ptr IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(ptr.InstallDir) AndAlso Not IsClickOncePath(ptr.InstallDir) AndAlso Directory.Exists(ptr.InstallDir) Then
                            Dim mf As InstalledAppManifest = LoadManifest(ptr.InstallDir, meta.AppId)
                            Dim exePath As String = Path.Combine(ptr.InstallDir, meta.MainExeName)
                            If mf IsNot Nothing OrElse File.Exists(exePath) Then
                                result.IsInstalled = True
                                result.InstallDir = ptr.InstallDir.TrimEnd("\"c)
                                result.Manifest = mf
                                result.InstalledVersion = If(mf IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(mf.Version), mf.Version, If(ptr.Version, ""))
                                result.DetectedSource = "Record"
                                Return result
                            End If
                        End If
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("SingleFileInstallerService", ex, "DetectExistingInstall.Record")
                End Try
            End If

            ' 3. 既定インストールフォルダに既存ファイルがあるか検出
            Dim defaultDir As String = If(String.IsNullOrWhiteSpace(overrideDefaultDir), GetDefaultInstallDir(meta.DefaultInstallFolderName), overrideDefaultDir)
            If Not String.IsNullOrWhiteSpace(defaultDir) AndAlso Directory.Exists(defaultDir) Then
                Dim mf As InstalledAppManifest = LoadManifest(defaultDir, meta.AppId)
                Dim exePath As String = Path.Combine(defaultDir, meta.MainExeName)
                If mf IsNot Nothing OrElse File.Exists(exePath) Then
                    result.IsInstalled = True
                    result.InstallDir = defaultDir.TrimEnd("\"c)
                    result.Manifest = mf
                    Dim ver As String = If(mf IsNot Nothing, mf.Version, "")
                    If String.IsNullOrWhiteSpace(ver) AndAlso File.Exists(exePath) Then
                        Try
                            Dim fvi As FileVersionInfo = FileVersionInfo.GetVersionInfo(exePath)
                            ver = If(String.IsNullOrWhiteSpace(fvi.ProductVersion), fvi.FileVersion, fvi.ProductVersion)
                        Catch
                        End Try
                    End If
                    result.InstalledVersion = If(ver, "")
                    result.DetectedSource = "DefaultPath"
                    Return result
                End If
            End If

            Return result
        End Function

        Public Shared Function FindRunningTargetProcesses(mainExeName As String, Optional installDir As String = "") As List(Of Process)
            Dim hits As New List(Of Process)()
            If String.IsNullOrWhiteSpace(mainExeName) Then Return hits
            Dim procName As String = Path.GetFileNameWithoutExtension(mainExeName)
            Dim currentPid As Integer = Process.GetCurrentProcess().Id
            Dim normDir As String = If(String.IsNullOrWhiteSpace(installDir), "", Path.GetFullPath(installDir).TrimEnd("\"c) & "\")

            Try
                For Each p In Process.GetProcessesByName(procName)
                    If p.Id = currentPid Then Continue For
                    Dim includeProc As Boolean = True
                    If Not String.IsNullOrWhiteSpace(normDir) Then
                        Try
                            Dim modPath As String = p.MainModule?.FileName
                            If Not String.IsNullOrWhiteSpace(modPath) Then
                                includeProc = modPath.StartsWith(normDir, StringComparison.OrdinalIgnoreCase)
                            End If
                        Catch
                            ' アクセス権限等で MainModule が読めない場合は安全側で対象に含める
                            includeProc = True
                        End Try
                    End If
                    If includeProc Then
                        hits.Add(p)
                    End If
                Next
            Catch
            End Try
            Return hits
        End Function

        ''' <summary>
        ''' 旧 ClickOnce キャッシュ (\Apps\2.0\) から起動中の対象プロセスを検出する
        ''' </summary>
        Public Shared Function FindRunningClickOnceProcesses(mainExeName As String) As List(Of Process)
            Dim hits As New List(Of Process)()
            If String.IsNullOrWhiteSpace(mainExeName) Then Return hits
            Dim procName As String = Path.GetFileNameWithoutExtension(mainExeName)
            Dim currentPid As Integer = Process.GetCurrentProcess().Id
            Try
                For Each p In Process.GetProcessesByName(procName)
                    If p.Id = currentPid Then Continue For
                    Try
                        Dim modPath As String = p.MainModule?.FileName
                        If IsClickOncePath(modPath) Then
                            hits.Add(p)
                        End If
                    Catch
                    End Try
                Next
            Catch
            End Try
            Return hits
        End Function

        Private Shared Function IsMatchingClickOnceShortcutFile(filePath As String, isGiga As Boolean) As Boolean
            If String.IsNullOrWhiteSpace(filePath) Then Return False
            Dim name As String = Path.GetFileName(filePath)
            If Not name.EndsWith(".appref-ms", StringComparison.OrdinalIgnoreCase) Then Return False
            Dim stem As String = Path.GetFileNameWithoutExtension(name)
            If isGiga Then
                Return stem.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                       stem.IndexOf("GigaFile", StringComparison.OrdinalIgnoreCase) >= 0
            End If
            Dim isPhotoTools As Boolean = stem.IndexOf("PhotoTools", StringComparison.OrdinalIgnoreCase) >= 0
            Dim isGigaName As Boolean = stem.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                                        stem.IndexOf("GigaFile", StringComparison.OrdinalIgnoreCase) >= 0
            Return isPhotoTools AndAlso Not isGigaName
        End Function

        ''' <summary>
        ''' 旧 ClickOnce が作成したデスクトップ／スタートメニューの .appref-ms ショートカットを整理する
        ''' </summary>
        Public Shared Function CleanupLegacyClickOnceShortcuts(targetKind As String,
                                                               Optional desktopDirOverride As String = "",
                                                               Optional startMenuProgramsDirOverride As String = "") As List(Of String)
            Dim removed As New List(Of String)()
            Dim isGiga As Boolean = String.Equals(targetKind, "GigaFile", StringComparison.OrdinalIgnoreCase)
            Dim desktopDir As String = If(String.IsNullOrWhiteSpace(desktopDirOverride),
                                          Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                                          desktopDirOverride)
            Dim programsDir As String = If(String.IsNullOrWhiteSpace(startMenuProgramsDirOverride),
                                           Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                                           startMenuProgramsDirOverride)

            Dim scanDirs As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(desktopDir) AndAlso Directory.Exists(desktopDir) Then
                scanDirs.Add(desktopDir)
            End If
            If Not String.IsNullOrWhiteSpace(programsDir) AndAlso Directory.Exists(programsDir) Then
                scanDirs.Add(programsDir)
                Try
                    For Each subDir In Directory.EnumerateDirectories(programsDir, "*", SearchOption.TopDirectoryOnly)
                        Dim dirName As String = Path.GetFileName(subDir)
                        If dirName.IndexOf("PhotoTools", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                           dirName.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            scanDirs.Add(subDir)
                        End If
                    Next
                Catch
                End Try
            End If

            For Each dirPath In scanDirs
                Try
                    For Each f In Directory.EnumerateFiles(dirPath, "*.appref-ms", SearchOption.TopDirectoryOnly)
                        If Not IsMatchingClickOnceShortcutFile(f, isGiga) Then Continue For
                        Try
                            File.Delete(f)
                            removed.Add("旧ClickOnceショートカット削除: " & Path.GetFileName(f))
                        Catch ex As Exception
                            AppLogger.WriteError("SingleFileInstallerService", ex, "CleanupLegacyClickOnceShortcuts:" & f)
                        End Try
                    Next
                Catch
                End Try
            Next

            ' Start Menu 配下で空になった PhotoTools 以外の旧 ClickOnce サブフォルダがあれば整理
            If Not String.IsNullOrWhiteSpace(programsDir) AndAlso Directory.Exists(programsDir) Then
                Try
                    For Each subDir In Directory.EnumerateDirectories(programsDir, "*", SearchOption.TopDirectoryOnly)
                        Dim dirName As String = Path.GetFileName(subDir)
                        If dirName.IndexOf("PhotoTools", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                           dirName.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            If Directory.GetFileSystemEntries(subDir).Length = 0 Then
                                Directory.Delete(subDir, False)
                            End If
                        End If
                    Next
                Catch
                End Try
            End If

            Return removed
        End Function

        ''' <summary>
        ''' Windows「インストールされているアプリ」に残存している旧 ClickOnce 登録を検出する
        ''' </summary>
        Public Shared Function FindLegacyClickOnceUninstallEntries(targetKind As String) As List(Of String)
            Dim found As New List(Of String)()
            Dim isGiga As Boolean = String.Equals(targetKind, "GigaFile", StringComparison.OrdinalIgnoreCase)
            Try
                Using rootKey As RegistryKey = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Uninstall", False)
                    If rootKey Is Nothing Then Return found
                    For Each subName In rootKey.GetSubKeyNames()
                        Try
                            Using subKey As RegistryKey = rootKey.OpenSubKey(subName, False)
                                If subKey Is Nothing Then Continue For
                                Dim uninstallStr As String = If(TryCast(subKey.GetValue("UninstallString"), String), "")
                                If uninstallStr.IndexOf("dfshim.dll", StringComparison.OrdinalIgnoreCase) < 0 Then Continue For
                                Dim dispName As String = If(TryCast(subKey.GetValue("DisplayName"), String), "")
                                If String.IsNullOrWhiteSpace(dispName) Then Continue For
                                Dim matches As Boolean
                                If isGiga Then
                                    matches = dispName.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                                              dispName.IndexOf("GigaFile", StringComparison.OrdinalIgnoreCase) >= 0
                                Else
                                    matches = dispName.IndexOf("PhotoTools", StringComparison.OrdinalIgnoreCase) >= 0 AndAlso
                                              dispName.IndexOf("ギガファイル", StringComparison.OrdinalIgnoreCase) < 0 AndAlso
                                              dispName.IndexOf("GigaFile", StringComparison.OrdinalIgnoreCase) < 0
                                End If
                                If matches Then
                                    Dim dispVer As String = If(TryCast(subKey.GetValue("DisplayVersion"), String), "")
                                    Dim label As String = If(String.IsNullOrWhiteSpace(dispVer), dispName, String.Format("{0} (v{1})", dispName, dispVer))
                                    found.Add(label)
                                End If
                            End Using
                        Catch
                        End Try
                    Next
                End Using
            Catch
            End Try
            Return found
        End Function

        Public Shared Function TryCloseProcessesGracefully(procs As IEnumerable(Of Process),
                                                           Optional timeoutMs As Integer = 5000,
                                                           Optional forceKillAfterTimeout As Boolean = True) As Boolean
            If procs Is Nothing Then Return True
            Dim list As List(Of Process) = procs.Where(Function(p) p IsNot Nothing).ToList()
            If list.Count = 0 Then Return True

            Dim navDir As String = Path.Combine(ConfigService.GetPersistentAppDataDir(), "window_nav")
            For Each p In list
                Try
                    If Not p.HasExited Then
                        ' トレイ常駐（可視ウィンドウなし）プロセスにも安全終了を通知する
                        Try
                            Directory.CreateDirectory(navDir)
                            Dim cmdPath As String = Path.Combine(navDir, String.Format("net_cmd_{0}.json", p.Id))
                            EncodingHelper.WriteAllTextUtf8BomCrlf(cmdPath, "{""Action"":""shutdown""}")
                        Catch
                        End Try
                        p.CloseMainWindow()
                    End If
                Catch
                End Try
            Next

            Dim sw As Stopwatch = Stopwatch.StartNew()
            While sw.ElapsedMilliseconds < timeoutMs
                Dim allExited As Boolean = True
                For Each p In list
                    Try
                        If Not p.HasExited Then
                            allExited = False
                            Exit For
                        End If
                    Catch
                    End Try
                Next
                If allExited Then Return True
                Threading.Thread.Sleep(200)
            End While

            If forceKillAfterTimeout Then
                For Each p In list
                    Try
                        If Not p.HasExited Then
                            p.Kill(True)
                            p.WaitForExit(3000)
                        End If
                    Catch
                    End Try
                Next
            End If

            For Each p In list
                Try
                    If Not p.HasExited Then Return False
                Catch
                End Try
            Next
            Return True
        End Function

        Public Shared Function ValidateInstallDir(installDir As String) As String
            If String.IsNullOrWhiteSpace(installDir) Then
                Return "インストール先フォルダを指定してください。"
            End If
            Dim full As String
            Try
                full = Path.GetFullPath(installDir.Trim())
            Catch ex As Exception
                Return "インストール先フォルダのパス形式が不正です: " & ex.Message
            End Try
            Dim root As String = Path.GetPathRoot(full)
            If String.Equals(full.TrimEnd("\"c), If(root, "").TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then
                Return "ドライブルート直下にはインストールできません。サブフォルダを指定してください。"
            End If
            Dim userProfile As String = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            If Not String.IsNullOrWhiteSpace(userProfile) AndAlso
               String.Equals(full.TrimEnd("\"c), userProfile.TrimEnd("\"c), StringComparison.OrdinalIgnoreCase) Then
                Return "ユーザーフォルダ直下にはインストールできません。サブフォルダを指定してください。"
            End If
            If IsClickOncePath(full) Then
                Return "ClickOnce キャッシュフォルダ (\Apps\2.0\) はインストール先に指定できません。D:\PhotoTools などの通常フォルダを指定してください。"
            End If
            Return ""
        End Function

        Public Shared Function ExecuteInstallOrUpdate(payloadZipStream As Stream,
                                                      meta As InstallerPackageMetadata,
                                                      existing As ExistingInstallInfo,
                                                      opts As InstallExecutionOptions,
                                                      Optional progressCallback As Action(Of Integer, String) = Nothing,
                                                      Optional registerToSystem As Boolean = True) As InstallExecutionResult
            Dim res As New InstallExecutionResult()
            If payloadZipStream Is Nothing Then
                res.ErrorMessage = "インストーラー内部のアプリデータが見つかりません。"
                Return res
            End If
            If meta Is Nothing OrElse opts Is Nothing Then
                res.ErrorMessage = "インストール設定が不正です。"
                Return res
            End If

            Dim validationErr As String = ValidateInstallDir(opts.InstallDir)
            If Not String.IsNullOrEmpty(validationErr) Then
                res.ErrorMessage = validationErr
                Return res
            End If

            Dim targetDir As String = Path.GetFullPath(opts.InstallDir.Trim()).TrimEnd("\"c)
            Dim mode As InstallerActionMode = DetermineActionMode(existing, meta.Version)
            res.ActionMode = mode
            res.InstallDir = targetDir
            res.InstalledVersion = meta.Version
            res.PreviousVersion = If(existing IsNot Nothing, existing.InstalledVersion, "")

            Dim stageDir As String = Path.Combine(Path.GetTempPath(), "PhotoToolsStage_" & Guid.NewGuid().ToString("N"))
            Dim backupDir As String = Path.Combine(Path.GetTempPath(), "PhotoToolsRollback_" & Guid.NewGuid().ToString("N"))
            Dim backedUpRelPaths As New List(Of String)()
            Dim newlyCreatedRelPaths As New List(Of String)()
            Dim deployedRelPaths As New List(Of String)()

            Dim report As Action(Of Integer, String) = Sub(pct, msg)
                                                           If progressCallback IsNot Nothing Then progressCallback(pct, msg)
                                                       End Sub

            Try
                report(10, "パッケージを展開準備中...")
                Directory.CreateDirectory(stageDir)

                Using archive As New ZipArchive(payloadZipStream, ZipArchiveMode.Read, leaveOpen:=True)
                    Dim totalEntries As Integer = Math.Max(1, archive.Entries.Count)
                    Dim idx As Integer = 0
                    For Each entry In archive.Entries
                        idx += 1
                        Dim relNorm As String = entry.FullName.Replace("/"c, "\"c).TrimStart("\"c)
                        If String.IsNullOrWhiteSpace(relNorm) Then Continue For

                        Dim stagePath As String = Path.GetFullPath(Path.Combine(stageDir, relNorm))
                        If Not stagePath.StartsWith(Path.GetFullPath(stageDir) & "\", StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidDataException("不正なZIPパスを検出しました: " & entry.FullName)
                        End If

                        If relNorm.EndsWith("\", StringComparison.Ordinal) Then
                            Directory.CreateDirectory(stagePath)
                        Else
                            Dim parentDir As String = Path.GetDirectoryName(stagePath)
                            If Not String.IsNullOrWhiteSpace(parentDir) Then
                                Directory.CreateDirectory(parentDir)
                            End If
                            entry.ExtractToFile(stagePath, overwrite:=True)
                            deployedRelPaths.Add(relNorm)
                        End If

                        Dim pct As Integer = 10 + CInt(Math.Floor((idx / CDbl(totalEntries)) * 30.0))
                        report(pct, "展開中: " & Path.GetFileName(relNorm))
                    Next
                End Using

                If deployedRelPaths.Count = 0 Then
                    Throw New InvalidDataException("パッケージ内に展開対象ファイルが含まれていません。")
                End If

                report(45, "インストール先フォルダを確認中...")
                Directory.CreateDirectory(targetDir)
                Directory.CreateDirectory(backupDir)

                Dim previousManifest As InstalledAppManifest = LoadManifest(targetDir, meta.AppId)
                If previousManifest Is Nothing AndAlso existing IsNot Nothing AndAlso existing.Manifest IsNot Nothing AndAlso
                   String.Equals(existing.InstallDir, targetDir, StringComparison.OrdinalIgnoreCase) AndAlso
                   String.Equals(existing.Manifest.AppId, meta.AppId, StringComparison.OrdinalIgnoreCase) Then
                    previousManifest = existing.Manifest
                End If
                Dim siblingManaged As HashSet(Of String) = GetSiblingManagedFiles(targetDir, meta.AppId)
                AppLogger.Write("SingleFileInstallerService", String.Format("導入開始: AppId={0}, Mode={1}, Version={2}, TargetDir={3}", meta.AppId, mode.ToString(), meta.Version, targetDir), "INFO")

                ' 既存ファイルの退避と新ファイル配置（ロールバック可能）
                Dim totalDeploy As Integer = deployedRelPaths.Count
                For i As Integer = 0 To totalDeploy - 1
                    Dim rel As String = deployedRelPaths(i)
                    Dim srcFile As String = Path.Combine(stageDir, rel)
                    Dim dstFile As String = Path.Combine(targetDir, rel)
                    Dim dstParent As String = Path.GetDirectoryName(dstFile)
                    If Not String.IsNullOrWhiteSpace(dstParent) Then
                        Directory.CreateDirectory(dstParent)
                    End If

                    If File.Exists(dstFile) Then
                        Dim bakFile As String = Path.Combine(backupDir, rel)
                        Dim bakParent As String = Path.GetDirectoryName(bakFile)
                        If Not String.IsNullOrWhiteSpace(bakParent) Then
                            Directory.CreateDirectory(bakParent)
                        End If
                        File.Copy(dstFile, bakFile, overwrite:=True)
                        backedUpRelPaths.Add(rel)
                    Else
                        newlyCreatedRelPaths.Add(rel)
                    End If

                    File.Copy(srcFile, dstFile, overwrite:=True)

                    Dim pct As Integer = 45 + CInt(Math.Floor(((i + 1) / CDbl(totalDeploy)) * 30.0))
                    report(pct, "配置中: " & rel)
                Next

                ' 旧バージョンで管理されていた不要ファイルのみ整理（settings.ini・data\・旧PS資産・共存アプリのファイルは絶対に保護）
                Dim newRelSet As New HashSet(Of String)(deployedRelPaths, StringComparer.OrdinalIgnoreCase)
                Dim removedCount As Integer = 0
                If previousManifest IsNot Nothing AndAlso previousManifest.ManagedFiles IsNot Nothing Then
                    For Each oldRel In previousManifest.ManagedFiles
                        If String.IsNullOrWhiteSpace(oldRel) Then Continue For
                        Dim normOld As String = oldRel.Replace("/"c, "\"c).TrimStart("\"c)
                        If newRelSet.Contains(normOld) Then Continue For
                        If siblingManaged.Contains(normOld) Then Continue For
                        If IsProtectedUserRelativePath(normOld) Then Continue For
                        Dim obsoletePath As String = Path.Combine(targetDir, normOld)
                        If File.Exists(obsoletePath) Then
                            Try
                                File.Delete(obsoletePath)
                                removedCount += 1
                            Catch
                            End Try
                        End If
                    Next
                End If
                res.DeployedFileCount = deployedRelPaths.Count
                res.RemovedObsoleteFileCount = removedCount

                If opts.CleanupLegacyPsFiles Then
                    report(78, "旧PowerShell版の不要ファイルを整理中（settings.ini・data等は保護）...")
                    Dim removedLegacy As List(Of String) = CleanupLegacyPowerShellArtifacts(targetDir)
                    If removedLegacy.Count > 0 Then
                        res.RemovedLegacyPsItems.AddRange(removedLegacy)
                        res.RegisteredItems.Add(String.Format("旧PowerShell版の不要ファイル {0} 件を整理（settings.ini・data等は保護）", removedLegacy.Count))
                    End If
                End If

                Dim mainExePath As String = Path.Combine(targetDir, meta.MainExeName)
                res.MainExePath = mainExePath

                report(80, "マニフェスト情報を書き込み中...")
                Dim nowStr As String = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                Dim desktopLnk As String = ""
                Dim startMenuLnk As String = ""

                If registerToSystem Then
                    report(85, "ショートカットおよびOS連携を更新中...")
                    Dim iconLoc As String = mainExePath & ",0"

                    If opts.CreateDesktopShortcut Then
                        desktopLnk = GetAppDesktopShortcutPath(meta)
                        OsRegistrationService.CreateShellShortcut(desktopLnk, mainExePath, "", targetDir, meta.DisplayName, iconLoc)
                        res.RegisteredItems.Add("デスクトップショートカット")
                    ElseIf previousManifest IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(previousManifest.DesktopShortcutPath) Then
                        desktopLnk = previousManifest.DesktopShortcutPath
                    End If

                    If opts.CreateStartMenuShortcut Then
                        startMenuLnk = GetAppStartMenuShortcutPath(meta)
                        OsRegistrationService.CreateShellShortcut(startMenuLnk, mainExePath, "", targetDir, meta.DisplayName, iconLoc)
                        res.RegisteredItems.Add("スタートメニューショートカット")
                    ElseIf previousManifest IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(previousManifest.StartMenuShortcutPath) Then
                        startMenuLnk = previousManifest.StartMenuShortcutPath
                    End If

                    ' 旧 ClickOnce 版の .appref-ms ショートカットが残っていると旧パス (Apps\2.0) が起動するため自動で整理
                    Dim removedClickOnceShortcuts As List(Of String) = CleanupLegacyClickOnceShortcuts(meta.TargetKind)
                    If removedClickOnceShortcuts.Count > 0 Then
                        res.RegisteredItems.AddRange(removedClickOnceShortcuts)
                    End If
                    res.LegacyClickOnceEntries = FindLegacyClickOnceUninstallEntries(meta.TargetKind)

                    If String.Equals(meta.TargetKind, "LegacyScanner", StringComparison.OrdinalIgnoreCase) Then
                        ' 独立過去データ補完ツールはOS右クリック連携等を変更せず共存導入
                        res.RegisteredItems.Add("独立ツールとして配置（PhotoTools本体の設定・DBを共有）")
                    ElseIf String.Equals(meta.TargetKind, "GigaFile", StringComparison.OrdinalIgnoreCase) Then
                        If opts.ApplyOsRegistrations Then
                            Dim applied As List(Of String) = InstallStateService.ApplyGigaFileStandaloneRegistrations(
                                mainExePath,
                                opts.RegisterSendTo,
                                opts.RegisterGigaFileContextMenu,
                                saveToState:=True)
                            res.RegisteredItems.AddRange(applied)
                        Else
                            ' アップデート時は既存のOS連携設定を新パスへ自動再同期
                            If InstallStateService.SyncGigaFileRegistrationsIfUpdated(mainExePath) Then
                                res.RegisteredItems.Add("既存OS連携パスを最新バージョンへ自動再同期")
                            End If
                        End If
                    Else
                        If opts.ApplyOsRegistrations Then
                            Dim applied As List(Of String) = InstallStateService.ApplyRegistrations(
                                mainExePath,
                                opts.RegisterContextMenu,
                                opts.RegisterSendTo,
                                opts.RegisterProtocol,
                                saveToState:=True,
                                enableGigaFileContextMenu:=opts.RegisterGigaFileContextMenu,
                                enableGigaFileShortcuts:=opts.RegisterGigaFileShortcuts,
                                enableWindowsStartup:=opts.RegisterWindowsStartup)
                            res.RegisteredItems.AddRange(applied)
                        Else
                            If InstallStateService.SyncRegistrationsIfUpdated(mainExePath) Then
                                res.RegisteredItems.Add("既存OS連携パスを最新バージョンへ自動再同期")
                            End If
                        End If
                    End If

                    report(93, "Windows アプリ一覧へ登録中...")
                    Dim estimatedKb As Integer = CalculateDirectorySizeKb(targetDir)
                    RegisterUninstallEntry(meta, targetDir, mainExePath, estimatedKb)
                    res.RegisteredItems.Add("Windows「インストールされているアプリ」登録 (v" & meta.Version & ")")

                    SaveInstallRecordPointer(meta.AppId, targetDir, meta.Version)
                End If

                Dim manifest As New InstalledAppManifest() With {
                    .AppId = meta.AppId,
                    .TargetKind = meta.TargetKind,
                    .DisplayName = meta.DisplayName,
                    .Version = meta.Version,
                    .MainExeName = meta.MainExeName,
                    .InstallDir = targetDir,
                    .InstalledAt = If(previousManifest IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(previousManifest.InstalledAt), previousManifest.InstalledAt, nowStr),
                    .UpdatedAt = nowStr,
                    .DesktopShortcutPath = desktopLnk,
                    .StartMenuShortcutPath = startMenuLnk,
                    .ManagedFiles = deployedRelPaths
                }
                SaveManifest(targetDir, manifest)

                AppLogger.Write("SingleFileInstallerService", String.Format("導入完了: AppId={0}, Version={1}, Deployed={2}, RemovedObsolete={3}, Dir={4}", meta.AppId, meta.Version, res.DeployedFileCount, res.RemovedObsoleteFileCount, targetDir), "INFO")
                report(100, If(mode = InstallerActionMode.FreshInstall, "インストールが完了しました。", "アップデートが完了しました。"))
                res.Success = True
                Return res
            Catch ex As Exception
                AppLogger.WriteError("SingleFileInstallerService", ex, "ExecuteInstallOrUpdate")
                ' 失敗時は退避済みファイルを自動ロールバック
                Try
                    For Each rel In backedUpRelPaths
                        Dim bakFile As String = Path.Combine(backupDir, rel)
                        Dim dstFile As String = Path.Combine(targetDir, rel)
                        If File.Exists(bakFile) Then
                            File.Copy(bakFile, dstFile, overwrite:=True)
                        End If
                    Next
                    For Each rel In newlyCreatedRelPaths
                        Dim dstFile As String = Path.Combine(targetDir, rel)
                        If File.Exists(dstFile) Then
                            File.Delete(dstFile)
                        End If
                    Next
                Catch rollbackEx As Exception
                    AppLogger.WriteError("SingleFileInstallerService", rollbackEx, "Rollback")
                End Try

                res.Success = False
                res.ErrorMessage = ex.Message
                Return res
            Finally
                TryDeleteDirectorySafe(stageDir)
                TryDeleteDirectorySafe(backupDir)
            End Try
        End Function

        Public Shared Sub RegisterUninstallEntry(meta As InstallerPackageMetadata,
                                                 installDir As String,
                                                 mainExePath As String,
                                                 estimatedSizeKb As Integer)
            Using key As RegistryKey = Registry.CurrentUser.CreateSubKey(GetUninstallRegistryKeyPath(meta.AppId))
                key.SetValue("DisplayName", meta.DisplayName, RegistryValueKind.String)
                key.SetValue("DisplayVersion", meta.Version, RegistryValueKind.String)
                key.SetValue("Publisher", If(String.IsNullOrWhiteSpace(meta.Publisher), "PhotoTools", meta.Publisher), RegistryValueKind.String)
                key.SetValue("InstallLocation", installDir, RegistryValueKind.String)
                key.SetValue("DisplayIcon", mainExePath & ",0", RegistryValueKind.String)
                key.SetValue("UninstallString", String.Format("""{0}"" --uninstall", mainExePath), RegistryValueKind.String)
                key.SetValue("QuietUninstallString", String.Format("""{0}"" --uninstall --quiet", mainExePath), RegistryValueKind.String)
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String)
                key.SetValue("EstimatedSize", Math.Max(1, estimatedSizeKb), RegistryValueKind.DWord)
                key.SetValue("NoModify", 1, RegistryValueKind.DWord)
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord)
            End Using
        End Sub

        Public Shared Sub UnregisterUninstallEntry(appId As String)
            Try
                Registry.CurrentUser.DeleteSubKeyTree(GetUninstallRegistryKeyPath(appId), False)
            Catch
            End Try
        End Sub

        Private Shared Sub SaveInstallRecordPointer(appId As String, installDir As String, version As String)
            Try
                Dim ptr As New InstallRecordPointer() With {
                    .AppId = appId,
                    .InstallDir = installDir,
                    .Version = version,
                    .UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                }
                Dim json As String = JsonSerializer.Serialize(ptr, _jsonOpts)
                EncodingHelper.WriteAllTextUtf8BomCrlf(GetInstallRecordPointerPath(appId), json)
            Catch ex As Exception
                AppLogger.WriteError("SingleFileInstallerService", ex, "SaveInstallRecordPointer")
            End Try
        End Sub

        Private Shared Function CalculateDirectorySizeKb(dirPath As String) As Integer
            Try
                Dim totalBytes As Long = 0
                For Each f In Directory.EnumerateFiles(dirPath, "*", SearchOption.AllDirectories)
                    Try
                        totalBytes += New FileInfo(f).Length
                    Catch
                    End Try
                Next
                Return CInt(Math.Max(1L, totalBytes \ 1024L))
            Catch
                Return 1024
            End Try
        End Function

        ''' <summary>
        ''' 導入済みアプリのアンインストール処理（OS連携解除・ショートカット削除・HKCU登録解除・自己フォルダ遅延削除）
        ''' </summary>
        Public Shared Function ExecuteUninstall(appId As String,
                                                installDir As String,
                                                removeUserData As Boolean,
                                                Optional scheduleSelfDelete As Boolean = True) As List(Of String)
            Dim actions As New List(Of String)()
            Dim isGiga As Boolean = String.Equals(appId, AppIdGigaFile, StringComparison.OrdinalIgnoreCase)
            Dim isLegacy As Boolean = String.Equals(appId, AppIdLegacyScanner, StringComparison.OrdinalIgnoreCase)
            Dim mf As InstalledAppManifest = LoadManifest(installDir, appId)
            Dim siblingManaged As HashSet(Of String) = GetSiblingManagedFiles(installDir, appId)
            AppLogger.Write("SingleFileInstallerService", String.Format("アンインストール開始: AppId={0}, Dir={1}, RemoveUserData={2}", appId, installDir, removeUserData), "INFO")

            ' 1. OS連携解除
            Try
                If isLegacy Then
                    actions.Add("過去フォルダ Xアカウント発掘ツールの登録情報を整理（本体OS連携は維持）")
                ElseIf isGiga Then
                    InstallStateService.UnregisterGigaFileStandaloneAllAndSave()
                    actions.Add("ギガファイル便 OS連携（送る・右クリック）を解除")
                Else
                    InstallStateService.UnregisterAllAndSave()
                    actions.Add("PhotoTools OS連携（右クリック・送る・プロトコル・ショートカット）を解除")
                End If
            Catch ex As Exception
                AppLogger.WriteError("SingleFileInstallerService", ex, "ExecuteUninstall.UnregisterOs")
            End Try

            ' 2. アプリショートカット削除
            Dim dummyMeta As New InstallerPackageMetadata() With {
                .AppId = appId,
                .TargetKind = If(isLegacy, "LegacyScanner", If(isGiga, "GigaFile", "App"))
            }
            Dim shortcutCandidates As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            shortcutCandidates.Add(GetAppDesktopShortcutPath(dummyMeta))
            shortcutCandidates.Add(GetAppStartMenuShortcutPath(dummyMeta))
            If mf IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(mf.DesktopShortcutPath) Then shortcutCandidates.Add(mf.DesktopShortcutPath)
                If Not String.IsNullOrWhiteSpace(mf.StartMenuShortcutPath) Then shortcutCandidates.Add(mf.StartMenuShortcutPath)
            End If

            For Each sc In shortcutCandidates
                Try
                    If File.Exists(sc) Then
                        File.Delete(sc)
                        actions.Add("ショートカット削除: " & Path.GetFileName(sc))
                    End If
                    Dim parentDir As String = Path.GetDirectoryName(sc)
                    If Not String.IsNullOrWhiteSpace(parentDir) AndAlso
                       parentDir.IndexOf("\Start Menu\", StringComparison.OrdinalIgnoreCase) >= 0 AndAlso
                       Directory.Exists(parentDir) AndAlso
                       Directory.GetFileSystemEntries(parentDir).Length = 0 Then
                        Directory.Delete(parentDir, False)
                    End If
                Catch
                End Try
            Next

            ' 3. HKCU Uninstall レジストリ＆レコード削除
            UnregisterUninstallEntry(appId)
            actions.Add("Windows アプリ一覧の登録を削除")

            Try
                Dim ptrPath As String = GetInstallRecordPointerPath(appId)
                If File.Exists(ptrPath) Then File.Delete(ptrPath)
            Catch
            End Try

            ' 4. 任意：ユーザー設定データ削除（%LocalAppData%\PhotoTools_Net のみ。D:\PhotoTools は絶対保護）
            If removeUserData Then
                Try
                    Dim persistentDir As String = ConfigService.GetPersistentAppDataDir()
                    If Directory.Exists(persistentDir) AndAlso
                       persistentDir.IndexOf("\PhotoTools_Net", StringComparison.OrdinalIgnoreCase) >= 0 Then
                        Directory.Delete(persistentDir, True)
                        actions.Add("ユーザー設定データ削除: " & persistentDir)
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("SingleFileInstallerService", ex, "ExecuteUninstall.RemoveUserData")
                End Try
            End If

            ' 5. インストール先フォルダの遅延自己削除（管理対象ファイルのみ削除し、settings.ini・data\・共存アプリは完全保護）
            If scheduleSelfDelete AndAlso Not String.IsNullOrWhiteSpace(installDir) AndAlso Directory.Exists(installDir) Then
                Dim valErr As String = ValidateInstallDir(installDir)
                Dim perAppManifestPath As String = Path.Combine(installDir, GetManifestFileName(appId))
                Dim legacyManifestPath As String = Path.Combine(installDir, ManifestFileName)
                If String.IsNullOrEmpty(valErr) AndAlso (File.Exists(perAppManifestPath) OrElse File.Exists(legacyManifestPath)) Then
                    ScheduleManagedCleanupScript(installDir, mf, appId, siblingManaged)
                    actions.Add("プログラムファイルの削除をスケジュール完了")
                End If
            End If

            AppLogger.Write("SingleFileInstallerService", String.Format("アンインストール完了: AppId={0}, Actions={1}", appId, actions.Count), "INFO")
            Return actions
        End Function

        Private Shared Sub ScheduleManagedCleanupScript(installDir As String,
                                                        mf As InstalledAppManifest,
                                                        appId As String,
                                                        siblingManaged As HashSet(Of String))
            Try
                Dim normDir As String = Path.GetFullPath(installDir).TrimEnd("\"c)
                Dim scriptPath As String = Path.Combine(Path.GetTempPath(), "PhotoTools_Uninstall_" & Guid.NewGuid().ToString("N") & ".cmd")
                Dim sb As New StringBuilder()
                sb.AppendLine("@echo off")
                sb.AppendLine("chcp 65001 >nul")
                sb.AppendLine("ping 127.0.0.1 -n 3 >nul")

                ' 管理対象ファイルのみ個別削除（共存アプリ・settings.ini・data\・旧PSファイルは絶対保護）
                If mf IsNot Nothing AndAlso mf.ManagedFiles IsNot Nothing AndAlso mf.ManagedFiles.Count > 0 Then
                    For Each rel In mf.ManagedFiles
                        If String.IsNullOrWhiteSpace(rel) Then Continue For
                        Dim normRel As String = rel.Replace("/"c, "\"c).TrimStart("\"c)
                        If siblingManaged IsNot Nothing AndAlso siblingManaged.Contains(normRel) Then Continue For
                        If IsProtectedUserRelativePath(normRel) Then Continue For
                        Dim fullFile As String = Path.Combine(normDir, normRel)
                        sb.AppendLine(String.Format("if exist ""{0}"" del /f /q ""{0}"" >nul 2>&1", fullFile))
                    Next
                End If
                sb.AppendLine(String.Format("if exist ""{0}"" del /f /q ""{0}"" >nul 2>&1", Path.Combine(normDir, GetManifestFileName(appId))))
                If siblingManaged Is Nothing OrElse siblingManaged.Count = 0 Then
                    Dim legacyPath As String = Path.Combine(normDir, ManifestFileName)
                    Dim legacyMf As InstalledAppManifest = ReadManifestFileSafe(legacyPath)
                    If legacyMf IsNot Nothing AndAlso (String.IsNullOrWhiteSpace(legacyMf.AppId) OrElse String.Equals(legacyMf.AppId, appId, StringComparison.OrdinalIgnoreCase)) Then
                        sb.AppendLine(String.Format("if exist ""{0}"" del /f /q ""{0}"" >nul 2>&1", legacyPath))
                    End If
                End If
                ' 空になった場合のみフォルダを削除（rd は空フォルダのみ削除するため D:\PhotoTools のデータが残っていれば絶対に消えない）
                sb.AppendLine(String.Format("rd ""{0}"" >nul 2>&1", normDir))
                sb.AppendLine("del /f /q ""%~f0"" >nul 2>&1")

                File.WriteAllText(scriptPath, sb.ToString(), New UTF8Encoding(False))
                Dim psi As New ProcessStartInfo("cmd.exe", "/c """ & scriptPath & """") With {
                    .UseShellExecute = False,
                    .CreateNoWindow = True,
                    .WindowStyle = ProcessWindowStyle.Hidden
                }
                Process.Start(psi)
            Catch ex As Exception
                AppLogger.WriteError("SingleFileInstallerService", ex, "ScheduleManagedCleanupScript")
            End Try
        End Sub

        Private Shared Sub TryDeleteDirectorySafe(dirPath As String)
            Try
                If Not String.IsNullOrWhiteSpace(dirPath) AndAlso Directory.Exists(dirPath) Then
                    Directory.Delete(dirPath, True)
                End If
            Catch
            End Try
        End Sub
    End Class

End Namespace
