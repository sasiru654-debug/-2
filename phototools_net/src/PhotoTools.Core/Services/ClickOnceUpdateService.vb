Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.IO
Imports System.Reflection
Imports System.Xml.Linq

Namespace Services

    Public Class ClickOnceUpdateCheckResult
        Public Property IsClickOnceDeployed As Boolean = False
        Public Property HasUpdate As Boolean = False
        Public Property CurrentVersion As Version
        Public Property LatestVersion As Version
        Public Property PublishDirectory As String = ""
        Public Property ManifestPath As String = ""
        Public Property InstallerPath As String = ""
    End Class

    ''' <summary>
    ''' ClickOnce 起動時にローカル発行フォルダ（または共有フォルダ）の .application マニフェストを確認し、
    ''' 新バージョンがあれば更新インストーラーを起動できるようにする軽量サービス
    ''' </summary>
    Public NotInheritable Class ClickOnceUpdateService
        Private Sub New()
        End Sub

        Public Shared Function IsClickOnceRuntime() As Boolean
            Dim raw As String = Environment.GetEnvironmentVariable("ClickOnce_IsNetworkDeployed")
            Dim flag As Boolean = False
            If Not String.IsNullOrWhiteSpace(raw) AndAlso Boolean.TryParse(raw.Trim(), flag) Then
                Return flag
            End If
            Return False
        End Function

        Public Shared Function GetCurrentRunningVersion() As Version
            Dim envVer As String = Environment.GetEnvironmentVariable("ClickOnce_CurrentVersion")
            Dim parsed As Version = Nothing
            If Not String.IsNullOrWhiteSpace(envVer) AndAlso Version.TryParse(envVer.Trim(), parsed) Then
                Return parsed
            End If
            Dim entryAsm As Assembly = Assembly.GetEntryAssembly()
            If entryAsm IsNot Nothing AndAlso entryAsm.GetName().Version IsNot Nothing Then
                Return entryAsm.GetName().Version
            End If
            Return New Version(1, 0, 0, 0)
        End Function

        Public Shared Function ParseManifestVersion(manifestPath As String) As Version
            If String.IsNullOrWhiteSpace(manifestPath) OrElse Not File.Exists(manifestPath) Then Return Nothing
            Try
                Dim doc As XDocument = XDocument.Load(manifestPath)
                If doc.Root Is Nothing Then Return Nothing
                For Each el As XElement In doc.Root.Elements()
                    If String.Equals(el.Name.LocalName, "assemblyIdentity", StringComparison.OrdinalIgnoreCase) Then
                        Dim vAttr As XAttribute = el.Attribute("version")
                        Dim v As Version = Nothing
                        If vAttr IsNot Nothing AndAlso Version.TryParse(vAttr.Value.Trim(), v) Then
                            Return v
                        End If
                    End If
                Next
            Catch
            End Try
            Return Nothing
        End Function

        Public Shared Function CheckForLocalPublishUpdate(manifestFileName As String, defaultPublishDir As String, Optional pointerFileName As String = "clickonce_update_source.txt") As ClickOnceUpdateCheckResult
            Dim res As New ClickOnceUpdateCheckResult()
            res.IsClickOnceDeployed = IsClickOnceRuntime()
            res.CurrentVersion = GetCurrentRunningVersion()

            If Not res.IsClickOnceDeployed Then
                Return res
            End If

            Dim candidates As New List(Of String)()

            ' 1. PhotoToolsNetUpdater.ps1 が記録した最新発行フォルダ
            Try
                Dim localDir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PhotoTools_Net")
                Dim ptrFile As String = Path.Combine(localDir, pointerFileName)
                If File.Exists(ptrFile) Then
                    Dim savedDir As String = File.ReadAllText(ptrFile).Trim()
                    If Not String.IsNullOrWhiteSpace(savedDir) Then candidates.Add(savedDir)
                End If
            Catch
            End Try

            ' 2. ClickOnce 環境変数の更新先（UNC/ローカルの場合）
            Try
                Dim updLoc As String = Environment.GetEnvironmentVariable("ClickOnce_UpdateLocation")
                If Not String.IsNullOrWhiteSpace(updLoc) Then
                    Dim uriObj As Uri = Nothing
                    If Uri.TryCreate(updLoc.Trim(), UriKind.Absolute, uriObj) AndAlso uriObj.IsFile Then
                        Dim localPath As String = uriObj.LocalPath
                        Dim dirPath As String = If(File.Exists(localPath), Path.GetDirectoryName(localPath), localPath)
                        If Not String.IsNullOrWhiteSpace(dirPath) Then candidates.Add(dirPath)
                    End If
                End If
            Catch
            End Try

            ' 3. 既定の発行フォルダ
            If Not String.IsNullOrWhiteSpace(defaultPublishDir) Then
                candidates.Add(defaultPublishDir.Trim())
            End If

            Dim checkedDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each dirPath In candidates
                Dim normDir As String = dirPath.TrimEnd("\"c, "/"c)
                If String.IsNullOrWhiteSpace(normDir) OrElse Not checkedDirs.Add(normDir) Then Continue For
                If Not Directory.Exists(normDir) Then Continue For

                Dim manifestPath As String = ""
                If Not String.IsNullOrWhiteSpace(manifestFileName) Then
                    Dim directCandidate As String = Path.Combine(normDir, manifestFileName)
                    If File.Exists(directCandidate) Then manifestPath = directCandidate
                End If
                If String.IsNullOrWhiteSpace(manifestPath) Then
                    Try
                        Dim apps As String() = Directory.GetFiles(normDir, "*.application", SearchOption.TopDirectoryOnly)
                        If apps.Length > 0 Then manifestPath = apps(0)
                    Catch
                    End Try
                End If
                If String.IsNullOrWhiteSpace(manifestPath) Then Continue For

                Dim latestVer As Version = ParseManifestVersion(manifestPath)
                If latestVer Is Nothing Then Continue For

                res.PublishDirectory = normDir
                res.ManifestPath = manifestPath
                res.LatestVersion = latestVer

                If res.CurrentVersion IsNot Nothing AndAlso latestVer > res.CurrentVersion Then
                    Dim setupExe As String = Path.Combine(normDir, "setup.exe")
                    res.InstallerPath = If(File.Exists(setupExe), setupExe, manifestPath)
                    res.HasUpdate = True
                End If
                Exit For
            Next

            Return res
        End Function

        Public Shared Function LaunchInstaller(installerPath As String) As Boolean
            If String.IsNullOrWhiteSpace(installerPath) OrElse Not File.Exists(installerPath) Then Return False
            Try
                Dim workDir As String = Path.GetDirectoryName(installerPath)
                Process.Start(New ProcessStartInfo(installerPath) With {
                    .UseShellExecute = True,
                    .WorkingDirectory = If(String.IsNullOrWhiteSpace(workDir), "", workDir)
                })
                Return True
            Catch
                Return False
            End Try
        End Function
    End Class

End Namespace
