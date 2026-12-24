Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FolderInfoTipService.vb
'   Windows エクスプローラーの desktop.ini（InfoTip）へ被写体名・衣装・送付状況などを書き込み、フォルダのツールチップ表示を同期するサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Text
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' フォルダ・フォルダInfoTip・Sync・結果（FolderInfoTipSyncResult）を表すクラス。
    ''' </summary>
    Public Class FolderInfoTipSyncResult
        Public Property UpdatedCount As Integer = 0
        Public Property SkippedCount As Integer = 0
        Public Property ErrorCount As Integer = 0
    End Class

    ''' <summary>
    ''' Windows エクスプローラーのフォルダポップアップ説明（desktop.ini の InfoTip）自動反映サービス
    ''' </summary>
    Public NotInheritable Class FolderInfoTipService
        ''' <summary>
        ''' 静的ユーティリティクラス FolderInfoTipService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const DesktopIniFileName As String = "desktop.ini"
        Private Const MaxInfoTipLength As Integer = 240
        Private Const SHCNE_UPDATEITEM As Integer = &H2000
        Private Const SHCNF_PATHW As UInteger = &H5UI

        ''' <summary>
        ''' Windows ネイティブ API「SHChangeNotify」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("shell32.dll", CharSet:=CharSet.Unicode)>
        Private Shared Sub SHChangeNotify(wEventId As Integer, uFlags As UInteger, dwItem1 As String, dwItem2 As IntPtr)
        End Sub

        ''' <summary>
        ''' PhotoInfoDocument からエクスプローラー表示用の1行ツールチップ文字列を生成
        ''' </summary>
        Public Shared Function BuildInfoTipText(doc As PhotoInfoDocument, Optional fallbackScene As SceneDocument = Nothing) As String
            If doc Is Nothing Then Return ""

            Dim segments As New List(Of String)()

            ' 1. 被写体（モデル名・衣装/キャラ・Xアカウント）
            Dim validPersons As New List(Of PersonEntry)()
            If doc.Persons IsNot Nothing Then
                For Each p In doc.Persons
                    If p Is Nothing Then Continue For
                    Dim nm As String = PhotoInfoService.CleanModelName(p.Name)
                    Dim cos As String = If(p.CostumeOrChar, "").Trim()
                    Dim xAcc As String = PhotoInfoService.NormalizeXAccount(p.XAccount)
                    If Not String.IsNullOrWhiteSpace(nm) OrElse Not String.IsNullOrWhiteSpace(cos) OrElse Not String.IsNullOrWhiteSpace(xAcc) Then
                        validPersons.Add(New PersonEntry() With {
                            .Name = nm,
                            .CostumeOrChar = cos,
                            .XAccount = xAcc
                        })
                    End If
                Next
            End If

            If validPersons.Count = 1 Then
                Dim p As PersonEntry = validPersons(0)
                Dim personPart As String = ""
                If Not String.IsNullOrWhiteSpace(p.Name) AndAlso Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                    personPart = p.Name & "（" & p.CostumeOrChar & "）"
                ElseIf Not String.IsNullOrWhiteSpace(p.Name) Then
                    personPart = p.Name
                ElseIf Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                    personPart = p.CostumeOrChar
                End If
                If Not String.IsNullOrWhiteSpace(p.XAccount) Then
                    personPart = If(String.IsNullOrWhiteSpace(personPart), p.XAccount, personPart & " " & p.XAccount)
                End If
                If Not String.IsNullOrWhiteSpace(personPart) Then segments.Add(personPart)
            ElseIf validPersons.Count >= 2 Then
                Dim names As New List(Of String)()
                For Each p In validPersons
                    Dim lbl As String = If(Not String.IsNullOrWhiteSpace(p.Name), p.Name, p.CostumeOrChar)
                    If Not String.IsNullOrWhiteSpace(lbl) Then
                        names.Add(lbl)
                    End If
                Next
                If names.Count > 0 Then
                    Dim joined As String = String.Join("・", names)
                    If Not String.IsNullOrWhiteSpace(validPersons(0).CostumeOrChar) AndAlso Not String.IsNullOrWhiteSpace(validPersons(0).Name) Then
                        joined &= " ほか"
                    End If
                    segments.Add(joined)
                End If
            End If

            ' 2. 送付状況 ＋ 共有リンク種別
            Dim statusText As String = If(doc.IsSent OrElse String.Equals(doc.SentStatus, "送付済み", StringComparison.OrdinalIgnoreCase), "送付済み", "未送付")
            Dim linkKinds As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(doc.MegaLink) Then linkKinds.Add("MEGA")
            If Not String.IsNullOrWhiteSpace(doc.GoogleDriveLink) Then linkKinds.Add("Gドライブ")
            If Not String.IsNullOrWhiteSpace(doc.GigaFileLink) Then linkKinds.Add("ギガ便")
            If Not String.IsNullOrWhiteSpace(doc.PicolinLink) Then linkKinds.Add("Picolin")
            If linkKinds.Count > 0 Then
                statusText &= "(" & String.Join("/", linkKinds) & ")"
            End If
            segments.Add(statusText)

            ' 3. 撮影日・区分・イベント名（空欄なら scene.txt から補完）
            Dim cat As String = If(doc.Category, "").Trim()
            Dim evName As String = If(doc.EventName, "").Trim()
            If fallbackScene IsNot Nothing Then
                If String.IsNullOrWhiteSpace(cat) Then cat = If(fallbackScene.Category, "").Trim()
                If String.IsNullOrWhiteSpace(evName) Then evName = If(fallbackScene.EventName, "").Trim()
            End If

            Dim metaParts As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(doc.ShootDate) Then metaParts.Add(doc.ShootDate.Trim())
            If Not String.IsNullOrWhiteSpace(cat) Then metaParts.Add("[" & cat & "]")
            If Not String.IsNullOrWhiteSpace(evName) Then metaParts.Add(evName)
            If metaParts.Count > 0 Then
                segments.Add(String.Join(" ", metaParts))
            End If

            Return SanitizeInfoTipLine(String.Join(" | ", segments))
        End Function

        ''' <summary>
        ''' scene.txt のみを持つフォルダ（日付フォルダ等）向けの1行ツールチップ文字列を生成
        ''' </summary>
        Public Shared Function BuildSceneOnlyInfoTipText(sceneDoc As SceneDocument) As String
            If sceneDoc Is Nothing Then Return ""
            Dim parts As New List(Of String)()
            Dim cat As String = If(sceneDoc.Category, "").Trim()
            Dim evName As String = If(sceneDoc.EventName, "").Trim()
            Dim cos As String = If(sceneDoc.CostumeOrChar, "").Trim()

            If Not String.IsNullOrWhiteSpace(cat) Then parts.Add("[" & cat & "]")
            If Not String.IsNullOrWhiteSpace(evName) Then parts.Add(evName)
            If Not String.IsNullOrWhiteSpace(cos) Then parts.Add("衣装: " & cos)
            Return SanitizeInfoTipLine(String.Join(" ", parts))
        End Function

        ''' <summary>
        ''' 写真情報.txt の内容をフォルダの desktop.ini (InfoTip) へ反映
        ''' </summary>
        Public Shared Function ApplyFromPhotoInfo(folderPath As String, doc As PhotoInfoDocument, Optional cfg As AppConfig = Nothing) As Boolean
            If cfg IsNot Nothing AndAlso Not cfg.EnableFolderInfoTip Then Return False
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) OrElse doc Is Nothing Then Return False

            Dim fallbackScene As SceneDocument = Nothing
            If String.IsNullOrWhiteSpace(doc.EventName) OrElse String.IsNullOrWhiteSpace(doc.Category) Then
                Try
                    fallbackScene = SceneService.ResolveForFolder(folderPath)
                Catch
                End Try
            End If

            Dim tip As String = BuildInfoTipText(doc, fallbackScene)
            If String.IsNullOrWhiteSpace(tip) Then Return False
            Return WriteInfoTip(folderPath, tip)
        End Function

        ''' <summary>
        ''' scene.txt の内容をフォルダの desktop.ini (InfoTip) へ反映（写真情報.txt が存在する場合は写真情報側を優先更新）
        ''' </summary>
        Public Shared Function ApplyFromScene(folderPath As String, sceneDoc As SceneDocument, Optional cfg As AppConfig = Nothing) As Boolean
            If cfg IsNot Nothing AndAlso Not cfg.EnableFolderInfoTip Then Return False
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) OrElse sceneDoc Is Nothing Then Return False

            Dim photoInfoPath As String = Path.Combine(folderPath, PhotoInfoService.PhotoInfoFileName)
            If File.Exists(photoInfoPath) Then
                Dim doc As PhotoInfoDocument = PhotoInfoService.Read(folderPath, photoInfoPath)
                Dim tip As String = BuildInfoTipText(doc, sceneDoc)
                If Not String.IsNullOrWhiteSpace(tip) Then
                    Return WriteInfoTip(folderPath, tip)
                End If
            End If

            Dim sceneTip As String = BuildSceneOnlyInfoTipText(sceneDoc)
            If String.IsNullOrWhiteSpace(sceneTip) Then Return False
            Return WriteInfoTip(folderPath, sceneTip)
        End Function

        ''' <summary>
        ''' フォルダ直下の desktop.ini に InfoTip を安全に書き込む（既存アイコン設定等を保持・UTF-16 LE BOM出力）
        ''' </summary>
        Public Shared Function WriteInfoTip(folderPath As String, infoTipText As String) As Boolean
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then Return False
            Dim cleanTip As String = SanitizeInfoTipLine(infoTipText)
            If String.IsNullOrWhiteSpace(cleanTip) Then Return False

            Dim normFolder As String = Path.GetFullPath(folderPath).TrimEnd("\"c, "/"c)
            Dim root As String = Path.GetPathRoot(normFolder)
            If Not String.IsNullOrWhiteSpace(root) AndAlso String.Equals(normFolder & "\", root, StringComparison.OrdinalIgnoreCase) Then
                Return False
            End If

            Dim iniPath As String = Path.Combine(normFolder, DesktopIniFileName)
            Try
                Dim existingLines As New List(Of String)()
                If File.Exists(iniPath) Then
                    existingLines.AddRange(ReadDesktopIniLines(iniPath))
                    Try
                        File.SetAttributes(iniPath, FileAttributes.Normal)
                    Catch
                    End Try
                End If

                Dim updatedLines As List(Of String) = UpsertInfoTipInIniLines(existingLines, cleanTip)
                Dim body As String = String.Join(ControlChars.CrLf, updatedLines) & ControlChars.CrLf

                ' Windows Shell (GetPrivateProfileStringW) は日本語を含む desktop.ini で UTF-16 LE BOM を最も確実に認識する
                Dim utf16LeBom As New UnicodeEncoding(bigEndian:=False, byteOrderMark:=True)
                File.WriteAllText(iniPath, body, utf16LeBom)

                Try
                    File.SetAttributes(iniPath, FileAttributes.Hidden Or FileAttributes.System)
                Catch
                End Try

                Try
                    Dim dirAttr As FileAttributes = File.GetAttributes(normFolder)
                    If (dirAttr And FileAttributes.ReadOnly) = 0 Then
                        File.SetAttributes(normFolder, dirAttr Or FileAttributes.ReadOnly)
                    End If
                Catch
                End Try

                NotifyExplorerFolderUpdated(normFolder)
                Return True
            Catch ex As Exception
                AppLogger.WriteWarn("FolderInfoTipService", "desktop.ini 書き込みスキップ (" & normFolder & "): " & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' フォルダ直下の desktop.ini から InfoTip のみを安全に除去（他のカスタム設定が無ければ desktop.ini 自体を片付ける）
        ''' </summary>
        Public Shared Function RemoveInfoTip(folderPath As String) As Boolean
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then Return False
            Dim normFolder As String = Path.GetFullPath(folderPath).TrimEnd("\"c, "/"c)
            Dim iniPath As String = Path.Combine(normFolder, DesktopIniFileName)
            If Not File.Exists(iniPath) Then Return False

            Try
                Dim lines As List(Of String) = ReadDesktopIniLines(iniPath)
                Dim remaining As New List(Of String)()
                Dim inShellSection As Boolean = False
                Dim removedAny As Boolean = False

                For Each rawLine In lines
                    Dim t As String = rawLine.Trim()
                    If t.StartsWith("[") AndAlso t.EndsWith("]") Then
                        inShellSection = String.Equals(t, "[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase)
                        remaining.Add(rawLine)
                        Continue For
                    End If
                    If inShellSection AndAlso t.StartsWith("InfoTip=", StringComparison.OrdinalIgnoreCase) Then
                        removedAny = True
                        Continue For
                    End If
                    remaining.Add(rawLine)
                Next

                If Not removedAny Then Return False

                ' [.ShellClassInfo] 以外に実キーが残っているか判定
                Dim hasMeaningfulKey As Boolean = False
                For Each rawLine In remaining
                    Dim t As String = rawLine.Trim()
                    If String.IsNullOrWhiteSpace(t) OrElse t.StartsWith(";") OrElse t.StartsWith("#") Then Continue For
                    If t.StartsWith("[") AndAlso t.EndsWith("]") Then Continue For
                    hasMeaningfulKey = True
                    Exit For
                Next

                Try
                    File.SetAttributes(iniPath, FileAttributes.Normal)
                Catch
                End Try

                If Not hasMeaningfulKey Then
                    File.Delete(iniPath)
                    Try
                        Dim dirAttr As FileAttributes = File.GetAttributes(normFolder)
                        If (dirAttr And FileAttributes.ReadOnly) <> 0 Then
                            File.SetAttributes(normFolder, dirAttr And (Not FileAttributes.ReadOnly))
                        End If
                    Catch
                    End Try
                Else
                    Dim utf16LeBom As New UnicodeEncoding(bigEndian:=False, byteOrderMark:=True)
                    File.WriteAllText(iniPath, String.Join(ControlChars.CrLf, remaining) & ControlChars.CrLf, utf16LeBom)
                    Try
                        File.SetAttributes(iniPath, FileAttributes.Hidden Or FileAttributes.System)
                    Catch
                    End Try
                End If

                NotifyExplorerFolderUpdated(normFolder)
                Return True
            Catch ex As Exception
                AppLogger.WriteWarn("FolderInfoTipService", "desktop.ini InfoTip 解除失敗 (" & normFolder & "): " & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>
        ''' 設定済み全ルート配下の既存 写真情報.txt / scene.txt フォルダへ desktop.ini (InfoTip) を一括反映
        ''' </summary>
        Public Shared Function SyncAllFoldersUnderConfig(cfg As AppConfig, Optional onProgress As Action(Of String) = Nothing) As FolderInfoTipSyncResult
            Dim res As New FolderInfoTipSyncResult()
            If cfg Is Nothing Then Return res

            Dim roots As New List(Of String)()
            For Each r In New String() {cfg.DevelopedRoot, cfg.ImportRoot1, cfg.ImportRoot2, cfg.DevelopedArchiveRoot, cfg.ImportArchiveRoot}
                Dim norm As String = ConfigService.NormalizeDirPath(r)
                If Not String.IsNullOrWhiteSpace(norm) AndAlso Directory.Exists(norm) AndAlso Not roots.Contains(norm, StringComparer.OrdinalIgnoreCase) Then
                    roots.Add(norm)
                End If
            Next

            Dim processedPhotoDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            ' 1. 写真情報.txt のあるフォルダを優先して一括反映
            For Each rootDir In roots
                If onProgress IsNot Nothing Then onProgress("走査中: " & rootDir)
                Dim photoFiles As List(Of String) = EnumerateFilesSafe(rootDir, PhotoInfoService.PhotoInfoFileName)
                For Each f In photoFiles
                    Dim dir As String = Path.GetDirectoryName(f)
                    If String.IsNullOrWhiteSpace(dir) OrElse processedPhotoDirs.Contains(dir) Then Continue For
                    processedPhotoDirs.Add(dir)
                    Try
                        Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir, f)
                        Dim fallbackScene As SceneDocument = Nothing
                        If String.IsNullOrWhiteSpace(doc.EventName) OrElse String.IsNullOrWhiteSpace(doc.Category) Then
                            fallbackScene = SceneService.ResolveForFolder(dir)
                        End If
                        Dim tip As String = BuildInfoTipText(doc, fallbackScene)
                        If String.IsNullOrWhiteSpace(tip) Then
                            res.SkippedCount += 1
                        ElseIf WriteInfoTip(dir, tip) Then
                            res.UpdatedCount += 1
                        Else
                            res.ErrorCount += 1
                        End If
                    Catch ex As Exception
                        res.ErrorCount += 1
                        AppLogger.WriteWarn("FolderInfoTipService", "一括反映エラー (" & dir & "): " & ex.Message)
                    End Try
                Next

                ' 2. 写真情報.txt が無い scene.txt フォルダ（日付フォルダ等）にも反映
                Dim sceneFiles As List(Of String) = EnumerateFilesSafe(rootDir, SceneService.SceneFileName)
                For Each sf In sceneFiles
                    Dim dir As String = Path.GetDirectoryName(sf)
                    If String.IsNullOrWhiteSpace(dir) OrElse processedPhotoDirs.Contains(dir) Then Continue For
                    processedPhotoDirs.Add(dir)
                    Try
                        Dim sc As SceneDocument = SceneService.ReadFile(sf)
                        Dim tip As String = BuildSceneOnlyInfoTipText(sc)
                        If String.IsNullOrWhiteSpace(tip) Then
                            res.SkippedCount += 1
                        ElseIf WriteInfoTip(dir, tip) Then
                            res.UpdatedCount += 1
                        Else
                            res.ErrorCount += 1
                        End If
                    Catch ex As Exception
                        res.ErrorCount += 1
                        AppLogger.WriteWarn("FolderInfoTipService", "scene一括反映エラー (" & dir & "): " & ex.Message)
                    End Try
                Next
            Next

            AppLogger.Write("FolderInfoTipService",
                            String.Format("フォルダ説明(desktop.ini)一括反映完了: 更新={0} / スキップ={1} / エラー={2}",
                                          res.UpdatedCount, res.SkippedCount, res.ErrorCount),
                            "INFO")
            Return res
        End Function

        ''' <summary>
        ''' 指定ファイルが Windows/macOS のシステムメタデータファイル（ZIP除外対象）かを判定
        ''' </summary>
        Public Shared Function IsSystemMetadataFile(fileNameOrPath As String) As Boolean
            If String.IsNullOrWhiteSpace(fileNameOrPath) Then Return False
            Dim name As String = Path.GetFileName(fileNameOrPath)
            Return String.Equals(name, DesktopIniFileName, StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(name, "Thumbs.db", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(name, ".DS_Store", StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' 再帰削除前にフォルダ・配下ファイルの ReadOnly / Hidden / System 属性を解除（desktop.ini による削除失敗防止）
        ''' </summary>
        Public Shared Sub ClearAttributesRecursive(rootDir As String)
            If String.IsNullOrWhiteSpace(rootDir) OrElse Not Directory.Exists(rootDir) Then Return
            Dim stack As New Stack(Of String)()
            stack.Push(rootDir)
            While stack.Count > 0
                Dim cur As String = stack.Pop()
                Try
                    File.SetAttributes(cur, FileAttributes.Directory)
                Catch
                End Try
                Try
                    For Each f In Directory.GetFiles(cur)
                        Try
                            File.SetAttributes(f, FileAttributes.Normal)
                        Catch
                        End Try
                    Next
                Catch
                End Try
                Try
                    For Each subDir In Directory.GetDirectories(cur)
                        stack.Push(subDir)
                    Next
                Catch
                End Try
            End While
        End Sub

        ''' <summary>
        ''' desktop.ini・行一覧についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadDesktopIniLines(iniPath As String) As List(Of String)
            Dim bytes As Byte() = File.ReadAllBytes(iniPath)
            Dim text As String
            If bytes.Length >= 2 AndAlso bytes(0) = &HFF AndAlso bytes(1) = &HFE Then
                text = Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2)
            ElseIf bytes.Length >= 2 AndAlso bytes(0) = &HFE AndAlso bytes(1) = &HFF Then
                text = Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2)
            ElseIf bytes.Length >= 3 AndAlso bytes(0) = &HEF AndAlso bytes(1) = &HBB AndAlso bytes(2) = &HBF Then
                text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
            Else
                text = Encoding.UTF8.GetString(bytes)
            End If
            Dim rawLines As String() = text.Replace(ControlChars.CrLf, ControlChars.Lf).Replace(ControlChars.Cr, ControlChars.Lf).Split(ControlChars.Lf)
            Dim result As New List(Of String)(rawLines)
            While result.Count > 0 AndAlso String.IsNullOrEmpty(result(result.Count - 1))
                result.RemoveAt(result.Count - 1)
            End While
            Return result
        End Function

        ''' <summary>
        ''' Upsert・フォルダInfoTip・INI設定・行一覧に関する処理を実行する。
        ''' </summary>
        Private Shared Function UpsertInfoTipInIniLines(existingLines As List(Of String), infoTipText As String) As List(Of String)
            Dim result As New List(Of String)()
            Dim foundSection As Boolean = False
            Dim inShellSection As Boolean = False
            Dim wroteKey As Boolean = False

            For Each rawLine In existingLines
                Dim t As String = rawLine.Trim()
                If t.StartsWith("[") AndAlso t.EndsWith("]") Then
                    If inShellSection AndAlso Not wroteKey Then
                        result.Add("InfoTip=" & infoTipText)
                        wroteKey = True
                    End If
                    inShellSection = String.Equals(t, "[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase)
                    If inShellSection Then foundSection = True
                    result.Add(rawLine)
                    Continue For
                End If

                If inShellSection AndAlso t.StartsWith("InfoTip=", StringComparison.OrdinalIgnoreCase) Then
                    If Not wroteKey Then
                        result.Add("InfoTip=" & infoTipText)
                        wroteKey = True
                    End If
                    Continue For
                End If

                result.Add(rawLine)
            Next

            If inShellSection AndAlso Not wroteKey Then
                result.Add("InfoTip=" & infoTipText)
                wroteKey = True
            End If

            If Not foundSection Then
                If result.Count > 0 AndAlso Not String.IsNullOrWhiteSpace(result(result.Count - 1)) Then
                    result.Add("")
                End If
                result.Add("[.ShellClassInfo]")
                result.Add("InfoTip=" & infoTipText)
            End If

            Return result
        End Function

        ''' <summary>
        ''' フォルダInfoTip・行について禁止文字や不正文字を安全な文字列へ変換する。
        ''' </summary>
        Private Shared Function SanitizeInfoTipLine(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return ""
            Dim s As String = raw.Replace(ControlChars.Cr, " "c).Replace(ControlChars.Lf, " "c).Replace(ControlChars.Tab, " "c).Trim()
            While s.Contains("  ")
                s = s.Replace("  ", " ")
            End While
            If s.Length > MaxInfoTipLength Then
                s = s.Substring(0, MaxInfoTipLength - 1) & "…"
            End If
            Return s
        End Function

        ''' <summary>
        ''' エクスプローラー・フォルダ・Updatedについて通知イベントを発行・配信する。
        ''' </summary>
        Private Shared Sub NotifyExplorerFolderUpdated(folderPath As String)
            Try
                If OperatingSystem.IsWindows() Then
                    SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW, folderPath, IntPtr.Zero)
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Enumerate・ファイル群・安全に関する処理を実行する。
        ''' </summary>
        Private Shared Function EnumerateFilesSafe(rootDir As String, fileName As String) As List(Of String)
            Dim found As New List(Of String)()
            Dim stack As New Stack(Of String)()
            stack.Push(rootDir)
            While stack.Count > 0
                Dim cur As String = stack.Pop()
                Try
                    Dim candidate As String = Path.Combine(cur, fileName)
                    If File.Exists(candidate) Then found.Add(candidate)
                Catch
                End Try
                Try
                    For Each subDir In Directory.GetDirectories(cur)
                        stack.Push(subDir)
                    Next
                Catch
                End Try
            End While
            Return found
        End Function
    End Class

End Namespace
