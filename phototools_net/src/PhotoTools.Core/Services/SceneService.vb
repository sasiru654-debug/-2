Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SceneService.vb
'   日付フォルダ単位の撮影シーン情報（区分・イベント/スタジオ名・個別シーン）と入力履歴の読込・保存・移行を行うサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 撮影イベント・スタジオ名の入力履歴1件分。
    ''' </summary>
    Public Class SceneHistoryEntry
        Public Property Category As String = "イベント"
        Public Property SceneName As String = ""
        Public Property ModelName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property Count As Integer = 1
        Public Property LastDate As String = ""
        Public Property UpdatedAt As String = ""
    End Class

    ''' <summary>
    ''' 撮影シーン・履歴・候補一覧（SceneHistoryCandidates）を表すクラス。
    ''' </summary>
    Public Class SceneHistoryCandidates
        Public Property Scenes As List(Of String) = New List(Of String)()
        Public Property Costumes As List(Of String) = New List(Of String)()
        Public Property Models As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' Same・Day・被写体（人物）・候補（SameDayPersonCandidate）を表すクラス。
    ''' </summary>
    Public Class SameDayPersonCandidate
        Public Property ModelName As String = ""
        Public Property XAccount As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property SourceLabel As String = ""
    End Class

    ''' <summary>
    ''' 日付フォルダ単位の撮影シーン情報（区分・イベント/スタジオ名・個別シーン）と入力履歴の読込・保存・移行を行うサービス。
    ''' </summary>
    Public NotInheritable Class SceneService
        ''' <summary>
        ''' 静的ユーティリティクラス SceneService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const SceneFileName As String = "scene.txt"

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        Private Shared ReadOnly DateSepRegex As New Regex("(?<!\d)(\d{4})[-._/年](\d{1,2})[-._/月](\d{1,2})(?!\d)", RegexOptions.Compiled)
        Private Shared ReadOnly DateCompactRegex As New Regex("(?<!\d)(\d{4})(\d{2})(\d{2})(?!\d)", RegexOptions.Compiled)

        ''' <summary>
        ''' 撮影日文字列やフォルダ名から YYYY-MM-DD 形式の正規化キーを抽出
        ''' </summary>
        Public Shared Function NormalizeDateKey(rawDate As String) As String
            If String.IsNullOrWhiteSpace(rawDate) Then Return ""
            Dim s As String = rawDate.Trim().Trim(""""c).TrimEnd("\"c, "/"c)
            Dim m As Match = DateSepRegex.Match(s)
            If m.Success Then
                Dim y As Integer = Integer.Parse(m.Groups(1).Value)
                Dim mo As Integer = Integer.Parse(m.Groups(2).Value)
                Dim d As Integer = Integer.Parse(m.Groups(3).Value)
                If y >= 1990 AndAlso y <= 2100 AndAlso mo >= 1 AndAlso mo <= 12 AndAlso d >= 1 AndAlso d <= 31 Then
                    Return String.Format("{0:0000}-{1:00}-{2:00}", y, mo, d)
                End If
            End If
            Dim mc As Match = DateCompactRegex.Match(s)
            If mc.Success Then
                Dim y As Integer = Integer.Parse(mc.Groups(1).Value)
                Dim mo As Integer = Integer.Parse(mc.Groups(2).Value)
                Dim d As Integer = Integer.Parse(mc.Groups(3).Value)
                If y >= 1990 AndAlso y <= 2100 AndAlso mo >= 1 AndAlso mo <= 12 AndAlso d >= 1 AndAlso d <= 31 Then
                    Return String.Format("{0:0000}-{1:00}-{2:00}", y, mo, d)
                End If
            End If
            Return s
        End Function

        ''' <summary>
        ''' Are・Same・Shoot・撮影日に関する処理を実行する。
        ''' </summary>
        Public Shared Function AreSameShootDate(dateA As String, dateB As String) As Boolean
            Dim ka As String = NormalizeDateKey(dateA)
            Dim kb As String = NormalizeDateKey(dateB)
            If String.IsNullOrWhiteSpace(ka) OrElse String.IsNullOrWhiteSpace(kb) Then Return False
            Return String.Equals(ka, kb, StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>
        ''' Same・Day・ドキュメントが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsSameDayDocument(doc As PhotoInfoDocument, dir As String, dateStr As String) As Boolean
            Dim targetKey As String = NormalizeDateKey(dateStr)
            If String.IsNullOrWhiteSpace(targetKey) Then Return True
            If doc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(doc.ShootDate) Then
                Return AreSameShootDate(doc.ShootDate, dateStr)
            End If
            If Not String.IsNullOrWhiteSpace(dir) Then
                Dim cleanedDir As String = dir.Trim().Trim(""""c).TrimEnd("\"c, "/"c)
                Dim dirKey As String = NormalizeDateKey(cleanedDir)
                If Not String.IsNullOrWhiteSpace(dirKey) AndAlso
                   Not String.Equals(dirKey, cleanedDir, StringComparison.OrdinalIgnoreCase) Then
                    Return String.Equals(dirKey, targetKey, StringComparison.OrdinalIgnoreCase)
                End If
            End If
            Return True
        End Function

        ''' <summary>
        ''' フォルダ階層が深くても「日付直下(A)」または「子フォルダ直下(B)」の2階層のみから scene.txt を解決
        ''' </summary>
        Public Shared Function ResolveForFolder(folderPath As String) As SceneDocument
            Dim result As New SceneDocument()
            If String.IsNullOrWhiteSpace(folderPath) Then Return result

            Dim candidates As New List(Of String)()
            Dim curr As String = folderPath.TrimEnd("\"c)
            Dim dateFolder As String = ""
            Dim childOfDate As String = ""

            Dim chain As New List(Of String)()
            Dim probe As String = curr
            For i As Integer = 0 To 6
                If String.IsNullOrWhiteSpace(probe) Then Exit For
                chain.Add(probe)
                Dim leaf As String = Path.GetFileName(probe)
                If ConfigService.IsDateFolderName(leaf) Then
                    dateFolder = probe
                    If chain.Count >= 2 Then
                        childOfDate = chain(chain.Count - 2)
                    End If
                    Exit For
                End If
                Dim p As String = Path.GetDirectoryName(probe)
                If String.IsNullOrWhiteSpace(p) OrElse p = probe Then Exit For
                probe = p
            Next

            Dim seenCand As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim addCandidate As Action(Of String) =
                Sub(dirPath As String)
                    If String.IsNullOrWhiteSpace(dirPath) Then Return
                    Dim fp As String = Path.Combine(dirPath, SceneFileName)
                    If seenCand.Add(fp) Then candidates.Add(fp)
                End Sub

            addCandidate(curr)
            addCandidate(childOfDate)
            addCandidate(dateFolder)

            For Each cand In candidates
                If File.Exists(cand) Then
                    Dim parsed As SceneDocument = ReadFile(cand)
                    If String.IsNullOrWhiteSpace(result.EventName) AndAlso Not String.IsNullOrWhiteSpace(parsed.EventName) Then
                        result.EventName = parsed.EventName.Trim()
                        If String.IsNullOrWhiteSpace(result.Category) AndAlso Not String.IsNullOrWhiteSpace(parsed.Category) Then
                            result.Category = parsed.Category.Trim()
                        End If
                        result.SourceFilePath = cand
                    End If
                    If String.IsNullOrWhiteSpace(result.Category) AndAlso Not String.IsNullOrWhiteSpace(parsed.Category) Then
                        result.Category = parsed.Category.Trim()
                    End If
                    If String.IsNullOrWhiteSpace(result.CostumeOrChar) AndAlso Not String.IsNullOrWhiteSpace(parsed.CostumeOrChar) Then
                        result.CostumeOrChar = parsed.CostumeOrChar.Trim()
                    End If
                End If
            Next

            Return result
        End Function

        ''' <summary>
        ''' フォルダペア（現像後・対象・取込元・RAW および各日付ルート）全体から最初に有効な scene.txt を横断解決する。
        ''' </summary>
        Public Shared Function ResolveForFolderPair(pair As FolderPair, Optional fallbackFolder As String = "") As SceneDocument
            Dim result As New SceneDocument()
            Dim probeDirs As New List(Of String)()
            Dim seenDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            Dim addProbeDir As Action(Of String) =
                Sub(rawDir As String)
                    If String.IsNullOrWhiteSpace(rawDir) Then Return
                    Dim cleaned As String = rawDir.Trim().Trim(""""c).TrimEnd("\"c, "/"c)
                    If Not String.IsNullOrWhiteSpace(cleaned) AndAlso seenDirs.Add(cleaned) Then
                        probeDirs.Add(cleaned)
                    End If
                End Sub

            addProbeDir(fallbackFolder)
            If pair IsNot Nothing Then
                addProbeDir(pair.DevFolder)
                addProbeDir(pair.TargetFolder)
                addProbeDir(pair.ImportFolder)
                addProbeDir(pair.RawFolder)
                If Not String.IsNullOrWhiteSpace(pair.DateFolderName) Then
                    If Not String.IsNullOrWhiteSpace(pair.DevBaseRoot) Then
                        addProbeDir(Path.Combine(pair.DevBaseRoot, pair.DateFolderName))
                    End If
                    If Not String.IsNullOrWhiteSpace(pair.ImportBaseRoot) Then
                        addProbeDir(Path.Combine(pair.ImportBaseRoot, pair.DateFolderName))
                    End If
                    If Not String.IsNullOrWhiteSpace(pair.RawBaseRoot) Then
                        addProbeDir(Path.Combine(pair.RawBaseRoot, pair.DateFolderName))
                    End If
                End If
            End If

            For Each probeDir In probeDirs
                Dim sc As SceneDocument = ResolveForFolder(probeDir)
                If sc Is Nothing Then Continue For
                If String.IsNullOrWhiteSpace(result.EventName) AndAlso Not String.IsNullOrWhiteSpace(sc.EventName) Then
                    result.EventName = sc.EventName.Trim()
                    result.SourceFilePath = sc.SourceFilePath
                End If
                If String.IsNullOrWhiteSpace(result.Category) AndAlso Not String.IsNullOrWhiteSpace(sc.Category) Then
                    result.Category = sc.Category.Trim()
                End If
                If String.IsNullOrWhiteSpace(result.CostumeOrChar) AndAlso Not String.IsNullOrWhiteSpace(sc.CostumeOrChar) Then
                    result.CostumeOrChar = sc.CostumeOrChar.Trim()
                End If
                If Not String.IsNullOrWhiteSpace(result.EventName) AndAlso
                   Not String.IsNullOrWhiteSpace(result.Category) AndAlso
                   Not String.IsNullOrWhiteSpace(result.CostumeOrChar) Then
                    Exit For
                End If
            Next

            Return result
        End Function

        ''' <summary>
        ''' ファイルについてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadFile(sceneFilePath As String) As SceneDocument
            Dim doc As New SceneDocument() With {.SourceFilePath = sceneFilePath}
            If Not File.Exists(sceneFilePath) Then Return doc
            Dim raw As String = EncodingHelper.ReadAllTextUtf8(sceneFilePath)
            For Each line In raw.Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                Dim t As String = line.Trim()
                Dim idx As Integer = t.IndexOf("】"c)
                If t.StartsWith("【") AndAlso idx > 0 Then
                    Dim tag As String = t.Substring(0, idx + 1)
                    Dim val As String = t.Substring(idx + 1).Trim()
                    Select Case tag
                        Case "【撮影区分】"
                            If Not String.IsNullOrWhiteSpace(val) Then doc.Category = val
                        Case "【催事・場所名】", "【イベント・場所名】", "【イベント・場所】", "【イベント名】", "【催事名】", "【スタジオ名】", "【併せ名】", "【場所】", "【撮影場所】"
                            If Not String.IsNullOrWhiteSpace(val) Then doc.EventName = val
                        Case "【衣装・キャラクター】", "【衣装・キャラ】", "【衣装】", "【キャラ名】"
                            If Not String.IsNullOrWhiteSpace(val) Then doc.CostumeOrChar = val
                    End Select
                End If
            Next
            Return doc
        End Function

        ''' <summary>
        ''' ファイルについてデータを書き出す。
        ''' </summary>
        Public Shared Sub WriteFile(targetFolder As String, doc As SceneDocument)
            If String.IsNullOrWhiteSpace(targetFolder) OrElse doc Is Nothing Then Return
            Dim sb As New StringBuilder()
            sb.AppendLine("【撮影区分】" & If(String.IsNullOrWhiteSpace(doc.Category), "イベント", doc.Category.Trim()))
            sb.AppendLine("【催事・場所名】" & If(doc.EventName, "").Trim())
            If Not String.IsNullOrWhiteSpace(doc.CostumeOrChar) Then
                sb.AppendLine("【衣装・キャラクター】" & doc.CostumeOrChar.Trim())
            End If
            EncodingHelper.WriteAllTextUtf8BomCrlf(Path.Combine(targetFolder, SceneFileName), sb.ToString())
        End Sub

        ''' <summary>
        ''' scene_history.json（オブジェクト配列 / 文字列配列の両形式対応）を読み込む
        ''' </summary>
        Public Shared Function LoadHistoryEntries(historyPath As String) As List(Of SceneHistoryEntry)
            Dim result As New List(Of SceneHistoryEntry)()
            If String.IsNullOrWhiteSpace(historyPath) OrElse Not File.Exists(historyPath) Then Return result
            Try
                Dim raw As String = EncodingHelper.ReadAllTextUtf8(historyPath)
                If String.IsNullOrWhiteSpace(raw) Then Return result
                Using doc As JsonDocument = JsonDocument.Parse(raw)
                    Dim arr As JsonElement
                    Dim hasArr As Boolean = False
                    If doc.RootElement.ValueKind = JsonValueKind.Array Then
                        arr = doc.RootElement
                        hasArr = True
                    ElseIf doc.RootElement.ValueKind = JsonValueKind.Object Then
                        If doc.RootElement.TryGetProperty("items", arr) AndAlso arr.ValueKind = JsonValueKind.Array Then
                            hasArr = True
                        ElseIf doc.RootElement.TryGetProperty("history", arr) AndAlso arr.ValueKind = JsonValueKind.Array Then
                            hasArr = True
                        End If
                    End If

                    If hasArr Then
                        For Each el In arr.EnumerateArray()
                            If el.ValueKind = JsonValueKind.String Then
                                Dim s As String = If(el.GetString(), "").Trim()
                                If Not String.IsNullOrWhiteSpace(s) Then
                                    result.Add(New SceneHistoryEntry() With {.SceneName = s})
                                End If
                            ElseIf el.ValueKind = JsonValueKind.Object Then
                                Dim ent As New SceneHistoryEntry() With {
                                    .Category = GetJsonStr(el, "イベント", "Category", "category"),
                                    .SceneName = GetJsonStr(el, "", "SceneName", "EventName", "Name", "sceneName"),
                                    .ModelName = PhotoInfoService.CleanModelName(GetJsonStr(el, "", "ModelName", "modelName")),
                                    .CostumeOrChar = GetJsonStr(el, "", "CostumeOrChar", "Costume", "value", "costumeOrChar"),
                                    .Count = GetJsonInt(el, 1, "Count", "count"),
                                    .LastDate = GetJsonStr(el, "", "LastDate", "lastDate", "ShootDate", "Date"),
                                    .UpdatedAt = GetJsonStr(el, "", "UpdatedAt", "updatedAt")
                                }
                                If Not String.IsNullOrWhiteSpace(ent.SceneName) OrElse
                                   Not String.IsNullOrWhiteSpace(ent.CostumeOrChar) OrElse
                                   Not String.IsNullOrWhiteSpace(ent.ModelName) Then
                                    result.Add(ent)
                                End If
                            End If
                        Next
                    End If
                End Using
            Catch ex As Exception
                AppLogger.WriteError("SceneService", ex, "LoadHistoryEntries")
            End Try
            Return result
        End Function

        ''' <summary>
        ''' 履歴・候補一覧について読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Public Shared Function LoadHistoryCandidates(historyPath As String) As SceneHistoryCandidates
            Dim cands As New SceneHistoryCandidates()
            Dim entries As List(Of SceneHistoryEntry) = LoadHistoryEntries(historyPath)
            For Each ent In entries
                If Not String.IsNullOrWhiteSpace(ent.SceneName) AndAlso Not cands.Scenes.Contains(ent.SceneName, StringComparer.OrdinalIgnoreCase) Then
                    cands.Scenes.Add(ent.SceneName)
                End If
                If Not String.IsNullOrWhiteSpace(ent.CostumeOrChar) AndAlso Not cands.Costumes.Contains(ent.CostumeOrChar, StringComparer.OrdinalIgnoreCase) Then
                    cands.Costumes.Add(ent.CostumeOrChar)
                End If
                If Not String.IsNullOrWhiteSpace(ent.ModelName) AndAlso Not cands.Models.Contains(ent.ModelName, StringComparer.OrdinalIgnoreCase) Then
                    cands.Models.Add(ent.ModelName)
                End If
            Next
            Return cands
        End Function

        ''' <summary>
        ''' 履歴について読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Public Shared Function LoadHistory(historyPath As String) As List(Of String)
            Return LoadHistoryCandidates(historyPath).Scenes
        End Function

        ''' <summary>
        ''' 履歴について項目を追加する。
        ''' </summary>
        Public Shared Sub AddHistory(historyPath As String, eventName As String)
            UpsertSceneHistoryEntry(historyPath, "イベント", eventName, "", "", "")
        End Sub

        ''' <summary>
        ''' 既存スキーマを保持したまま scene_history.json を更新（既存衣装・モデル候補を破壊しない）
        ''' </summary>
        Public Shared Sub UpsertSceneHistoryEntry(historyPath As String, category As String, sceneName As String, modelName As String, costumeOrChar As String, shootDate As String)
            If String.IsNullOrWhiteSpace(historyPath) Then Return
            Dim catNorm As String = If(String.IsNullOrWhiteSpace(category), "イベント", category.Trim())
            Dim scnNorm As String = If(sceneName, "").Trim()
            Dim modNorm As String = PhotoInfoService.CleanModelName(modelName)
            Dim cosNorm As String = If(costumeOrChar, "").Trim()
            Dim dtNorm As String = If(shootDate, "").Trim()

            If String.IsNullOrWhiteSpace(scnNorm) AndAlso String.IsNullOrWhiteSpace(modNorm) AndAlso String.IsNullOrWhiteSpace(cosNorm) Then Return

            Try
                Dim list As List(Of SceneHistoryEntry) = LoadHistoryEntries(historyPath)
                Dim matchedIdx As Integer = -1
                For i As Integer = 0 To list.Count - 1
                    Dim e As SceneHistoryEntry = list(i)
                    If String.Equals(e.SceneName, scnNorm, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(e.ModelName, modNorm, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(e.CostumeOrChar, cosNorm, StringComparison.OrdinalIgnoreCase) Then
                        matchedIdx = i
                        Exit For
                    End If
                Next

                Dim cnt As Integer = 1
                Dim prevDate As String = ""
                If matchedIdx >= 0 Then
                    cnt = Math.Max(1, list(matchedIdx).Count) + 1
                    prevDate = list(matchedIdx).LastDate
                    list.RemoveAt(matchedIdx)
                End If

                list.Insert(0, New SceneHistoryEntry() With {
                    .Category = catNorm,
                    .SceneName = scnNorm,
                    .ModelName = modNorm,
                    .CostumeOrChar = cosNorm,
                    .Count = cnt,
                    .LastDate = If(Not String.IsNullOrWhiteSpace(dtNorm), dtNorm, prevDate),
                    .UpdatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                })

                If list.Count > 500 Then list = list.Take(500).ToList()
                Dim json As String = JsonSerializer.Serialize(list, _jsonOpts)
                EncodingHelper.WriteAllTextUtf8BomCrlf(historyPath, json)
            Catch ex As Exception
                AppLogger.WriteError("SceneService", ex, "UpsertSceneHistoryEntry")
            End Try
        End Sub

        ''' <summary>
        ''' 現在のペアフォルダ群から同一撮影日のルートフォルダ一覧を解決
        ''' </summary>
        Public Shared Function ResolveDateRoots(currentFolder As String, dateStr As String, Optional additionalRoots As IEnumerable(Of String) = Nothing) As List(Of String)
            Dim candidateBases As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(currentFolder) Then candidateBases.Add(currentFolder)
            If additionalRoots IsNot Nothing Then
                For Each ar In additionalRoots
                    If Not String.IsNullOrWhiteSpace(ar) Then candidateBases.Add(ar)
                Next
            End If

            Dim dateRoots As New List(Of String)()
            Dim targetDateKey As String = NormalizeDateKey(dateStr)

            For Each basePath In candidateBases
                If String.IsNullOrWhiteSpace(basePath) OrElse Not Directory.Exists(basePath) Then Continue For
                Dim curr As String = basePath.TrimEnd("\"c)
                Dim foundDateRoot As String = ""
                For i As Integer = 0 To 5
                    If String.IsNullOrWhiteSpace(curr) Then Exit For
                    Dim leaf As String = Path.GetFileName(curr)
                    Dim leafKey As String = NormalizeDateKey(leaf)
                    If ConfigService.IsDateFolderName(leaf) OrElse
                       (Not String.IsNullOrWhiteSpace(targetDateKey) AndAlso String.Equals(leafKey, targetDateKey, StringComparison.OrdinalIgnoreCase)) Then
                        foundDateRoot = curr
                        Exit For
                    End If
                    Dim parentDir As String = Path.GetDirectoryName(curr)
                    If String.IsNullOrWhiteSpace(parentDir) OrElse String.Equals(parentDir, curr, StringComparison.OrdinalIgnoreCase) Then Exit For
                    curr = parentDir
                Next
                If String.IsNullOrWhiteSpace(foundDateRoot) Then
                    Dim parentFallback As String = Path.GetDirectoryName(basePath.TrimEnd("\"c))
                    If Not String.IsNullOrWhiteSpace(parentFallback) AndAlso Directory.Exists(parentFallback) Then
                        foundDateRoot = parentFallback
                    End If
                End If
                If Not String.IsNullOrWhiteSpace(foundDateRoot) AndAlso Directory.Exists(foundDateRoot) AndAlso
                   Not dateRoots.Contains(foundDateRoot, StringComparer.OrdinalIgnoreCase) Then
                    dateRoots.Add(foundDateRoot)
                End If
            Next

            Return dateRoots
        End Function

        ''' <summary>
        ''' 同一撮影日の他子フォルダ・同一フォルダ内他人物・履歴から、指定モデルの当日衣装/キャラ名を取得
        ''' </summary>
        Public Shared Function FindSameDayCostumeForModel(
            modelName As String,
            dateStr As String,
            pair As FolderPair,
            Optional currentPersons As IList(Of PersonEntry) = Nothing,
            Optional excludeIndex As Integer = -1,
            Optional xHistory As IEnumerable(Of XHistoryEntry) = Nothing,
            Optional sceneHistoryPath As String = "") As String

            Dim cleanTarget As String = PhotoInfoService.CleanModelName(modelName)
            If String.IsNullOrWhiteSpace(cleanTarget) Then Return ""

            ' 1. 同一フォルダ内の別人物から検索
            If currentPersons IsNot Nothing Then
                For i As Integer = 0 To currentPersons.Count - 1
                    If i = excludeIndex Then Continue For
                    Dim p As PersonEntry = currentPersons(i)
                    If p Is Nothing Then Continue For
                    Dim pName As String = PhotoInfoService.CleanModelName(p.Name)
                    If String.Equals(pName, cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                       Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                        Return p.CostumeOrChar.Trim()
                    End If
                Next
            End If

            ' 2. 同一撮影日の兄弟・別子フォルダ（Target / Dev / Import）配下の 写真情報.txt を横断検索
            Dim baseFolder As String = If(pair IsNot Nothing, pair.TargetFolder, "")
            Dim extraRoots As New List(Of String)()
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) Then extraRoots.Add(pair.DevFolder)
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then extraRoots.Add(pair.ImportFolder)
            End If
            Dim dateRoots As List(Of String) = ResolveDateRoots(baseFolder, dateStr, extraRoots)
            Dim seenDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each dateRoot In dateRoots
                Dim files As String()
                Try
                    files = Directory.GetFiles(dateRoot, PhotoInfoService.PhotoInfoFileName, SearchOption.AllDirectories)
                Catch
                    files = Array.Empty(Of String)()
                End Try

                For Each f In files
                    If String.IsNullOrWhiteSpace(f) Then Continue For
                    Dim dir As String = If(Path.GetDirectoryName(f), "").TrimEnd("\"c)
                    If String.IsNullOrWhiteSpace(dir) OrElse seenDirs.Contains(dir) Then Continue For
                    seenDirs.Add(dir)

                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)
                    If doc Is Nothing OrElse doc.Persons Is Nothing Then Continue For
                    If Not IsSameDayDocument(doc, dir, dateStr) Then Continue For
                    For Each p In doc.Persons
                        If p Is Nothing Then Continue For
                        Dim pName As String = PhotoInfoService.CleanModelName(p.Name)
                        If String.Equals(pName, cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                           Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                            Return p.CostumeOrChar.Trim()
                        End If
                    Next
                Next
            Next

            ' 3. scene_history.json の同日・同モデル登録から検索
            If Not String.IsNullOrWhiteSpace(sceneHistoryPath) AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each ent In LoadHistoryEntries(sceneHistoryPath)
                    If String.Equals(ent.ModelName, cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                       AreSameShootDate(ent.LastDate, dateStr) AndAlso
                       Not String.IsNullOrWhiteSpace(ent.CostumeOrChar) Then
                        Return ent.CostumeOrChar.Trim()
                    End If
                Next
            End If

            ' 4. x_history.json の同日・同モデル登録から検索
            If xHistory IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each xh In xHistory
                    If xh Is Nothing Then Continue For
                    If String.Equals(PhotoInfoService.CleanModelName(xh.Name), cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                       AreSameShootDate(xh.LastDate, dateStr) AndAlso
                       Not String.IsNullOrWhiteSpace(xh.CostumeOrChar) Then
                        Return xh.CostumeOrChar.Trim()
                    End If
                Next
            End If

            Return ""
        End Function

        ''' <summary>
        ''' 同一撮影日の子フォルダ群・同日履歴から登録済みの衣装・キャラ名およびモデル名候補を収集
        ''' </summary>
        Public Shared Function CollectSameDayCandidates(
            dateStr As String,
            pair As FolderPair,
            Optional currentPersons As IEnumerable(Of PersonEntry) = Nothing,
            Optional xHistory As IEnumerable(Of XHistoryEntry) = Nothing,
            Optional sceneHistoryPath As String = "") As Tuple(Of List(Of String), List(Of String))

            Dim costumes As New List(Of String)()
            Dim models As New List(Of String)()

            Dim addCostume As Action(Of String) =
                Sub(s As String)
                    Dim t As String = If(s, "").Trim()
                    If Not String.IsNullOrWhiteSpace(t) AndAlso Not costumes.Contains(t, StringComparer.OrdinalIgnoreCase) Then
                        costumes.Add(t)
                    End If
                End Sub

            Dim addModel As Action(Of String) =
                Sub(s As String)
                    Dim t As String = PhotoInfoService.CleanModelName(s)
                    If Not String.IsNullOrWhiteSpace(t) AndAlso Not models.Contains(t, StringComparer.OrdinalIgnoreCase) Then
                        models.Add(t)
                    End If
                End Sub

            If currentPersons IsNot Nothing Then
                For Each p In currentPersons
                    If p Is Nothing Then Continue For
                    addCostume(p.CostumeOrChar)
                    addModel(p.Name)
                Next
            End If

            Dim baseFolder As String = If(pair IsNot Nothing, pair.TargetFolder, "")
            Dim extraRoots As New List(Of String)()
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) Then extraRoots.Add(pair.DevFolder)
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then extraRoots.Add(pair.ImportFolder)
            End If
            Dim dateRoots As List(Of String) = ResolveDateRoots(baseFolder, dateStr, extraRoots)
            Dim seenDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each dateRoot In dateRoots
                Dim files As String()
                Try
                    files = Directory.GetFiles(dateRoot, PhotoInfoService.PhotoInfoFileName, SearchOption.AllDirectories)
                Catch
                    files = Array.Empty(Of String)()
                End Try

                For Each f In files
                    If String.IsNullOrWhiteSpace(f) Then Continue For
                    Dim dir As String = If(Path.GetDirectoryName(f), "").TrimEnd("\"c)
                    If String.IsNullOrWhiteSpace(dir) OrElse seenDirs.Contains(dir) Then Continue For
                    seenDirs.Add(dir)

                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)
                    If doc Is Nothing OrElse doc.Persons Is Nothing Then Continue For
                    If Not IsSameDayDocument(doc, dir, dateStr) Then Continue For
                    For Each p In doc.Persons
                        If p Is Nothing Then Continue For
                        addCostume(p.CostumeOrChar)
                        addModel(p.Name)
                    Next
                Next
            Next

            ' 同日登録分の scene_history.json からも補完
            If Not String.IsNullOrWhiteSpace(sceneHistoryPath) AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each ent In LoadHistoryEntries(sceneHistoryPath)
                    If ent Is Nothing Then Continue For
                    If AreSameShootDate(ent.LastDate, dateStr) Then
                        addCostume(ent.CostumeOrChar)
                        addModel(ent.ModelName)
                    End If
                Next
            End If

            ' 同日登録分の x_history.json からも補完
            If xHistory IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each xh In xHistory
                    If xh Is Nothing Then Continue For
                    If AreSameShootDate(xh.LastDate, dateStr) Then
                        addCostume(xh.CostumeOrChar)
                        addModel(xh.Name)
                    End If
                Next
            End If

            Return Tuple.Create(costumes, models)
        End Function

        ''' <summary>
        ''' 選択された衣装・キャラ名に該当する同一撮影日のモデル名・Xアカウント候補一覧を取得する。
        ''' </summary>
        Public Shared Function FindSameDayPersonsForCostume(
            costumeOrChar As String,
            dateStr As String,
            pair As FolderPair,
            Optional currentPersons As IList(Of PersonEntry) = Nothing,
            Optional excludeIndex As Integer = -1,
            Optional xHistory As IEnumerable(Of XHistoryEntry) = Nothing,
            Optional sceneHistoryPath As String = "") As List(Of SameDayPersonCandidate)

            Dim targetCostume As String = If(costumeOrChar, "").Trim()
            If String.IsNullOrWhiteSpace(targetCostume) Then Return New List(Of SameDayPersonCandidate)()

            Dim rawCandidates As New List(Of SameDayPersonCandidate)()
            Dim sameDayXByModel As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

            Dim recordModelX As Action(Of String, String) =
                Sub(mName As String, xAcc As String)
                    Dim cm As String = PhotoInfoService.CleanModelName(mName)
                    Dim cx As String = PhotoInfoService.NormalizeXAccount(xAcc)
                    If Not String.IsNullOrWhiteSpace(cm) AndAlso Not String.IsNullOrWhiteSpace(cx) AndAlso Not sameDayXByModel.ContainsKey(cm) Then
                        sameDayXByModel(cm) = cx
                    End If
                End Sub

            ' 1. 同一フォルダ内の他人物
            If currentPersons IsNot Nothing Then
                For i As Integer = 0 To currentPersons.Count - 1
                    If i = excludeIndex Then Continue For
                    Dim p As PersonEntry = currentPersons(i)
                    If p Is Nothing Then Continue For
                    recordModelX(p.Name, p.XAccount)
                    Dim pc As String = If(p.CostumeOrChar, "").Trim()
                    If String.Equals(pc, targetCostume, StringComparison.OrdinalIgnoreCase) Then
                        rawCandidates.Add(New SameDayPersonCandidate() With {
                            .ModelName = PhotoInfoService.CleanModelName(p.Name),
                            .XAccount = PhotoInfoService.NormalizeXAccount(p.XAccount),
                            .CostumeOrChar = pc,
                            .SourceLabel = "同一フォルダ内"
                        })
                    End If
                Next
            End If

            ' 2. 同一撮影日の各ルート配下（Target / Dev / Import）の 写真情報.txt を横断検索
            Dim baseFolder As String = If(pair IsNot Nothing, pair.TargetFolder, "")
            Dim extraRoots As New List(Of String)()
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) Then extraRoots.Add(pair.DevFolder)
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then extraRoots.Add(pair.ImportFolder)
            End If
            Dim dateRoots As List(Of String) = ResolveDateRoots(baseFolder, dateStr, extraRoots)
            Dim seenDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each dateRoot In dateRoots
                Dim files As String()
                Try
                    files = Directory.GetFiles(dateRoot, PhotoInfoService.PhotoInfoFileName, SearchOption.AllDirectories)
                Catch
                    files = Array.Empty(Of String)()
                End Try

                For Each f In files
                    If String.IsNullOrWhiteSpace(f) Then Continue For
                    Dim dir As String = If(Path.GetDirectoryName(f), "").TrimEnd("\"c)
                    If String.IsNullOrWhiteSpace(dir) OrElse seenDirs.Contains(dir) Then Continue For
                    seenDirs.Add(dir)

                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)
                    If doc Is Nothing OrElse doc.Persons Is Nothing Then Continue For
                    If Not IsSameDayDocument(doc, dir, dateStr) Then Continue For

                    Dim relLabel As String = If(dir.Length > dateRoot.Length, dir.Substring(dateRoot.Length).TrimStart("\"c), Path.GetFileName(dir))
                    If String.IsNullOrWhiteSpace(relLabel) Then relLabel = Path.GetFileName(dir)

                    For Each p In doc.Persons
                        If p Is Nothing Then Continue For
                        recordModelX(p.Name, p.XAccount)
                        Dim pc As String = If(p.CostumeOrChar, "").Trim()
                        If String.Equals(pc, targetCostume, StringComparison.OrdinalIgnoreCase) Then
                            rawCandidates.Add(New SameDayPersonCandidate() With {
                                .ModelName = PhotoInfoService.CleanModelName(p.Name),
                                .XAccount = PhotoInfoService.NormalizeXAccount(p.XAccount),
                                .CostumeOrChar = pc,
                                .SourceLabel = "同日フォルダ: " & relLabel
                            })
                        End If
                    Next
                Next
            Next

            ' 3. x_history.json の同日登録
            If xHistory IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each xh In xHistory
                    If xh Is Nothing Then Continue For
                    If AreSameShootDate(xh.LastDate, dateStr) Then
                        recordModelX(xh.Name, xh.XAccount)
                        Dim xc As String = If(xh.CostumeOrChar, "").Trim()
                        If String.Equals(xc, targetCostume, StringComparison.OrdinalIgnoreCase) Then
                            rawCandidates.Add(New SameDayPersonCandidate() With {
                                .ModelName = PhotoInfoService.CleanModelName(xh.Name),
                                .XAccount = PhotoInfoService.NormalizeXAccount(xh.XAccount),
                                .CostumeOrChar = xc,
                                .SourceLabel = "同日X履歴"
                            })
                        End If
                    End If
                Next
            End If

            ' 4. scene_history.json の同日登録
            If Not String.IsNullOrWhiteSpace(sceneHistoryPath) AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each ent In LoadHistoryEntries(sceneHistoryPath)
                    If ent Is Nothing Then Continue For
                    If AreSameShootDate(ent.LastDate, dateStr) Then
                        Dim ec As String = If(ent.CostumeOrChar, "").Trim()
                        If String.Equals(ec, targetCostume, StringComparison.OrdinalIgnoreCase) Then
                            rawCandidates.Add(New SameDayPersonCandidate() With {
                                .ModelName = PhotoInfoService.CleanModelName(ent.ModelName),
                                .XAccount = "",
                                .CostumeOrChar = ec,
                                .SourceLabel = "同日履歴"
                            })
                        End If
                    End If
                Next
            End If

            ' モデル名のみでXアカウントが空の候補を同日データ → 過去X履歴の順で補完
            For Each c In rawCandidates
                If String.IsNullOrWhiteSpace(c.XAccount) AndAlso Not String.IsNullOrWhiteSpace(c.ModelName) Then
                    Dim resolvedX As String = Nothing
                    If sameDayXByModel.TryGetValue(c.ModelName, resolvedX) AndAlso Not String.IsNullOrWhiteSpace(resolvedX) Then
                        c.XAccount = resolvedX
                    ElseIf xHistory IsNot Nothing Then
                        Dim xHit As XHistoryEntry = xHistory.FirstOrDefault(
                            Function(x) x IsNot Nothing AndAlso
                                        String.Equals(PhotoInfoService.CleanModelName(x.Name), c.ModelName, StringComparison.OrdinalIgnoreCase) AndAlso
                                        Not String.IsNullOrWhiteSpace(x.XAccount))
                        If xHit IsNot Nothing Then
                            c.XAccount = PhotoInfoService.NormalizeXAccount(xHit.XAccount)
                        End If
                    End If
                End If
            Next

            ' (ModelName, XAccount) で重複排除（同一モデルでXあり候補がある場合はX空の重複を除外）
            Dim modelsWithX As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In rawCandidates
                If Not String.IsNullOrWhiteSpace(c.ModelName) AndAlso Not String.IsNullOrWhiteSpace(c.XAccount) Then
                    modelsWithX.Add(c.ModelName)
                End If
            Next

            Dim dedup As New List(Of SameDayPersonCandidate)()
            Dim seenKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In rawCandidates
                If String.IsNullOrWhiteSpace(c.ModelName) AndAlso String.IsNullOrWhiteSpace(c.XAccount) Then Continue For
                If String.IsNullOrWhiteSpace(c.XAccount) AndAlso Not String.IsNullOrWhiteSpace(c.ModelName) AndAlso modelsWithX.Contains(c.ModelName) Then
                    Continue For
                End If
                Dim key As String = c.ModelName.ToUpperInvariant() & "|" & c.XAccount.ToUpperInvariant()
                If seenKeys.Add(key) Then
                    dedup.Add(c)
                End If
            Next

            Return dedup
        End Function

        ''' <summary>
        ''' 指定モデル名に該当する同一撮影日の (衣装・キャラ, Xアカウント) 候補一覧を取得する。
        ''' </summary>
        Public Shared Function FindSameDayEntriesForModel(
            modelName As String,
            dateStr As String,
            pair As FolderPair,
            Optional currentPersons As IList(Of PersonEntry) = Nothing,
            Optional excludeIndex As Integer = -1,
            Optional xHistory As IEnumerable(Of XHistoryEntry) = Nothing,
            Optional sceneHistoryPath As String = "") As List(Of SameDayPersonCandidate)

            Dim cleanTarget As String = PhotoInfoService.CleanModelName(modelName)
            If String.IsNullOrWhiteSpace(cleanTarget) Then Return New List(Of SameDayPersonCandidate)()

            Dim rawList As New List(Of SameDayPersonCandidate)()

            If currentPersons IsNot Nothing Then
                For i As Integer = 0 To currentPersons.Count - 1
                    If i = excludeIndex Then Continue For
                    Dim p As PersonEntry = currentPersons(i)
                    If p Is Nothing Then Continue For
                    If String.Equals(PhotoInfoService.CleanModelName(p.Name), cleanTarget, StringComparison.OrdinalIgnoreCase) Then
                        rawList.Add(New SameDayPersonCandidate() With {
                            .ModelName = cleanTarget,
                            .XAccount = PhotoInfoService.NormalizeXAccount(p.XAccount),
                            .CostumeOrChar = If(p.CostumeOrChar, "").Trim(),
                            .SourceLabel = "同一フォルダ内"
                        })
                    End If
                Next
            End If

            Dim baseFolder As String = If(pair IsNot Nothing, pair.TargetFolder, "")
            Dim extraRoots As New List(Of String)()
            If pair IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) Then extraRoots.Add(pair.DevFolder)
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then extraRoots.Add(pair.ImportFolder)
            End If
            Dim dateRoots As List(Of String) = ResolveDateRoots(baseFolder, dateStr, extraRoots)
            Dim seenDirs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each dateRoot In dateRoots
                Dim files As String()
                Try
                    files = Directory.GetFiles(dateRoot, PhotoInfoService.PhotoInfoFileName, SearchOption.AllDirectories)
                Catch
                    files = Array.Empty(Of String)()
                End Try

                For Each f In files
                    If String.IsNullOrWhiteSpace(f) Then Continue For
                    Dim dir As String = If(Path.GetDirectoryName(f), "").TrimEnd("\"c)
                    If String.IsNullOrWhiteSpace(dir) OrElse seenDirs.Contains(dir) Then Continue For
                    seenDirs.Add(dir)

                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)
                    If doc Is Nothing OrElse doc.Persons Is Nothing Then Continue For
                    If Not IsSameDayDocument(doc, dir, dateStr) Then Continue For

                    Dim relLabel As String = If(dir.Length > dateRoot.Length, dir.Substring(dateRoot.Length).TrimStart("\"c), Path.GetFileName(dir))
                    If String.IsNullOrWhiteSpace(relLabel) Then relLabel = Path.GetFileName(dir)

                    For Each p In doc.Persons
                        If p Is Nothing Then Continue For
                        If String.Equals(PhotoInfoService.CleanModelName(p.Name), cleanTarget, StringComparison.OrdinalIgnoreCase) Then
                            rawList.Add(New SameDayPersonCandidate() With {
                                .ModelName = cleanTarget,
                                .XAccount = PhotoInfoService.NormalizeXAccount(p.XAccount),
                                .CostumeOrChar = If(p.CostumeOrChar, "").Trim(),
                                .SourceLabel = "同日フォルダ: " & relLabel
                            })
                        End If
                    Next
                Next
            Next

            If xHistory IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each xh In xHistory
                    If xh Is Nothing Then Continue For
                    If String.Equals(PhotoInfoService.CleanModelName(xh.Name), cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                       AreSameShootDate(xh.LastDate, dateStr) Then
                        rawList.Add(New SameDayPersonCandidate() With {
                            .ModelName = cleanTarget,
                            .XAccount = PhotoInfoService.NormalizeXAccount(xh.XAccount),
                            .CostumeOrChar = If(xh.CostumeOrChar, "").Trim(),
                            .SourceLabel = "同日X履歴"
                        })
                    End If
                Next
            End If

            If Not String.IsNullOrWhiteSpace(sceneHistoryPath) AndAlso Not String.IsNullOrWhiteSpace(dateStr) Then
                For Each ent In LoadHistoryEntries(sceneHistoryPath)
                    If ent Is Nothing Then Continue For
                    If String.Equals(ent.ModelName, cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                       AreSameShootDate(ent.LastDate, dateStr) Then
                        rawList.Add(New SameDayPersonCandidate() With {
                            .ModelName = cleanTarget,
                            .XAccount = "",
                            .CostumeOrChar = If(ent.CostumeOrChar, "").Trim(),
                            .SourceLabel = "同日履歴"
                        })
                    End If
                Next
            End If

            ' 同日データ内のXアカウントが一意なら空欄候補へ補完、同日にXが無い場合は過去X履歴から補完
            Dim distinctSameDayX As New List(Of String)()
            For Each c In rawList
                If Not String.IsNullOrWhiteSpace(c.XAccount) AndAlso Not distinctSameDayX.Contains(c.XAccount, StringComparer.OrdinalIgnoreCase) Then
                    distinctSameDayX.Add(c.XAccount)
                End If
            Next

            Dim fallbackX As String = ""
            If distinctSameDayX.Count = 1 Then
                fallbackX = distinctSameDayX(0)
            ElseIf distinctSameDayX.Count = 0 AndAlso xHistory IsNot Nothing Then
                Dim xHit As XHistoryEntry = xHistory.FirstOrDefault(
                    Function(x) x IsNot Nothing AndAlso
                                String.Equals(PhotoInfoService.CleanModelName(x.Name), cleanTarget, StringComparison.OrdinalIgnoreCase) AndAlso
                                Not String.IsNullOrWhiteSpace(x.XAccount))
                If xHit IsNot Nothing Then
                    fallbackX = PhotoInfoService.NormalizeXAccount(xHit.XAccount)
                End If
            End If

            If Not String.IsNullOrWhiteSpace(fallbackX) Then
                For Each c In rawList
                    If String.IsNullOrWhiteSpace(c.XAccount) Then
                        c.XAccount = fallbackX
                    End If
                Next
            End If

            ' より情報量の多い候補（衣装あり・Xあり）を優先して重複排除
            Dim xWithCostume As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim costumeWithX As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In rawList
                If Not String.IsNullOrWhiteSpace(c.CostumeOrChar) Then
                    xWithCostume.Add(c.XAccount)
                End If
                If Not String.IsNullOrWhiteSpace(c.XAccount) Then
                    costumeWithX.Add(c.CostumeOrChar)
                End If
            Next

            Dim dedup As New List(Of SameDayPersonCandidate)()
            Dim seenKeys As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each c In rawList
                If String.IsNullOrWhiteSpace(c.CostumeOrChar) AndAlso String.IsNullOrWhiteSpace(c.XAccount) Then Continue For
                If String.IsNullOrWhiteSpace(c.CostumeOrChar) AndAlso xWithCostume.Contains(c.XAccount) Then Continue For
                If String.IsNullOrWhiteSpace(c.XAccount) AndAlso Not String.IsNullOrWhiteSpace(c.CostumeOrChar) AndAlso costumeWithX.Contains(c.CostumeOrChar) Then Continue For
                Dim key As String = c.CostumeOrChar.ToUpperInvariant() & "|" & c.XAccount.ToUpperInvariant()
                If seenKeys.Add(key) Then
                    dedup.Add(c)
                End If
            Next

            Return dedup
        End Function

        ''' <summary>
        ''' 同一撮影日の各ルート（現像後・取込元など）配下から同一モデル名の写真情報.txtを横断検索
        ''' </summary>
        Public Shared Function FindSameModelFoldersOnDate(currentFolder As String, dateStr As String, modelName As String, Optional additionalRoots As IEnumerable(Of String) = Nothing) As List(Of RelatedModelFolder)
            Dim result As New List(Of RelatedModelFolder)()
            Dim targetModel As String = PhotoInfoService.CleanModelName(modelName)
            If String.IsNullOrWhiteSpace(targetModel) OrElse String.IsNullOrWhiteSpace(currentFolder) Then Return result

            Dim dateRoots As List(Of String) = ResolveDateRoots(currentFolder, dateStr, additionalRoots)
            If dateRoots.Count = 0 Then Return result

            Dim normCurrent As String = currentFolder.TrimEnd("\"c)
            Dim seenFolders As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

            For Each dateRoot In dateRoots
                Dim files As String()
                Try
                    files = Directory.GetFiles(dateRoot, PhotoInfoService.PhotoInfoFileName, SearchOption.AllDirectories)
                Catch
                    files = Array.Empty(Of String)()
                End Try

                For Each f In files
                    If String.IsNullOrWhiteSpace(f) Then Continue For
                    Dim dir As String = If(Path.GetDirectoryName(f), "").TrimEnd("\"c)
                    If String.IsNullOrWhiteSpace(dir) OrElse seenFolders.Contains(dir) Then Continue For

                    Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)
                    Dim hitModel As String = ""
                    Dim hitCostume As String = ""
                    For Each p In doc.Persons
                        Dim pName As String = PhotoInfoService.CleanModelName(p.Name)
                        If String.Equals(pName, targetModel, StringComparison.OrdinalIgnoreCase) Then
                            hitModel = pName
                            hitCostume = If(p.CostumeOrChar, "")
                            Exit For
                        End If
                    Next

                    If Not String.IsNullOrWhiteSpace(hitModel) Then
                        seenFolders.Add(dir)
                        Dim rel As String = If(dir.Length > dateRoot.Length, dir.Substring(dateRoot.Length).TrimStart("\"c), Path.GetFileName(dir))
                        If String.IsNullOrWhiteSpace(rel) Then rel = Path.GetFileName(dir)
                        result.Add(New RelatedModelFolder() With {
                            .FolderPath = dir,
                            .RelativeLabel = rel,
                            .ModelName = hitModel,
                            .SceneName = If(doc.EventName, ""),
                            .CostumeOrChar = hitCostume,
                            .IsCurrent = String.Equals(dir, normCurrent, StringComparison.OrdinalIgnoreCase)
                        })
                    End If
                Next
            Next

            Return result
        End Function

        ''' <summary>
        ''' JSON・Strについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetJsonStr(el As JsonElement, defaultVal As String, ParamArray keys As String()) As String
            For Each k In keys
                Dim prop As JsonElement
                If el.TryGetProperty(k, prop) AndAlso prop.ValueKind = JsonValueKind.String Then
                    Dim s As String = prop.GetString()
                    If Not String.IsNullOrWhiteSpace(s) Then Return s.Trim()
                End If
            Next
            Return defaultVal
        End Function

        ''' <summary>
        ''' JSON・整数について対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetJsonInt(el As JsonElement, defaultVal As Integer, ParamArray keys As String()) As Integer
            For Each k In keys
                Dim prop As JsonElement
                If el.TryGetProperty(k, prop) Then
                    If prop.ValueKind = JsonValueKind.Number Then
                        Dim v As Integer
                        If prop.TryGetInt32(v) Then Return v
                    ElseIf prop.ValueKind = JsonValueKind.String Then
                        Dim v As Integer
                        If Integer.TryParse(prop.GetString(), v) Then Return v
                    End If
                End If
            Next
            Return defaultVal
        End Function
    End Class

    ''' <summary>
    ''' Related・モデル（被写体）・フォルダ（RelatedModelFolder）を表すクラス。
    ''' </summary>
    Public Class RelatedModelFolder
        Public Property FolderPath As String = ""
        Public Property RelativeLabel As String = ""
        Public Property ModelName As String = ""
        Public Property SceneName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property IsCurrent As Boolean = False
    End Class

End Namespace
