Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FolderRenameService.vb
'   日付フォルダ配下の子・孫フォルダ名を一括リネームし、取込・RAW・現像後の3ルートと Excel台帳・DB・写真情報.txt を連動更新するサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' フォルダ名一括変更で使用するリネーム方式パターン列挙型。
    ''' </summary>
    Public Enum FolderRenamePattern
        NameOnly = 0
        CharacterOnly = 1
        NameAndCharacter = 2
        CharacterAndName = 3
    End Enum

    ''' <summary>
    ''' フォルダ・リネーム・複数・被写体（人物）・モード（FolderRenameMultiPersonMode）を表す列挙型。
    ''' </summary>
    Public Enum FolderRenameMultiPersonMode
        FirstPerson = 0
        AllJoined = 1
        SpecificIndex = 2
    End Enum

    ''' <summary>
    ''' フォルダ・リネーム・ステータス（FolderRenameStatus）を表す列挙型。
    ''' </summary>
    Public Enum FolderRenameStatus
        Ready = 0
        Unchanged = 1
        Conflict = 2
        NoInfo = 3
        InvalidName = 4
        DateRootExcluded = 5
    End Enum

    ''' <summary>
    ''' フォルダ・リネーム・オプション設定（FolderRenameOptions）を表すクラス。
    ''' </summary>
    Public Class FolderRenameOptions
        Public Property Pattern As FolderRenamePattern = FolderRenamePattern.NameAndCharacter
        Public Property MultiPersonMode As FolderRenameMultiPersonMode = FolderRenameMultiPersonMode.FirstPerson
        Public Property SpecificPersonIndex As Integer = 0
        Public Property KeepNumberPrefix As Boolean = False
        Public Property UseEventNameForChildFolder As Boolean = True

        ''' <summary>
        ''' オブジェクトの複製を作成する。
        ''' </summary>
        Public Function Clone() As FolderRenameOptions
            Return New FolderRenameOptions() With {
                .Pattern = Me.Pattern,
                .MultiPersonMode = Me.MultiPersonMode,
                .SpecificPersonIndex = Me.SpecificPersonIndex,
                .KeepNumberPrefix = Me.KeepNumberPrefix,
                .UseEventNameForChildFolder = Me.UseEventNameForChildFolder
            }
        End Function
    End Class

    ''' <summary>
    ''' フォルダ・リネーム・変更計画・項目（FolderRenamePlanItem）を表すクラス。
    ''' </summary>
    Public Class FolderRenamePlanItem
        Public Property IsSelected As Boolean = False
        Public Property RelativeSubPath As String = ""
        Public Property ParentRelativePath As String = ""
        Public Property Depth As Integer = 1
        Public Property CurrentLeafName As String = ""
        Public Property ProposedLeafName As String = ""
        Public Property IsManuallyEdited As Boolean = False
        Public Property Persons As List(Of PersonEntry) = New List(Of PersonEntry)()
        Public Property PersonsSummary As String = ""
        Public Property EventName As String = ""
        Public Property SceneCategory As String = ""
        Public Property HasDirectSceneTxt As Boolean = False
        Public Property HasChildSubFolders As Boolean = False
        Public Property IsUsingEventName As Boolean = False
        Public Property ExistsInImport As Boolean = False
        Public Property ExistsInDev As Boolean = False
        Public Property ExistsInRaw As Boolean = False
        Public Property Status As FolderRenameStatus = FolderRenameStatus.NoInfo
        Public Property StatusMessage As String = ""

        Public ReadOnly Property RootBadge As String
            Get
                Dim parts As New List(Of String)()
                If ExistsInImport Then parts.Add("取込")
                If ExistsInDev Then parts.Add("現像")
                If ExistsInRaw Then parts.Add("RAW")
                If parts.Count = 0 Then Return "-"
                Return String.Join("/", parts)
            End Get
        End Property

        Public ReadOnly Property ProposedRelativeSubPath As String
            Get
                Dim leaf As String = If(ProposedLeafName, "").Trim()
                If String.IsNullOrEmpty(leaf) Then Return RelativeSubPath
                If String.IsNullOrEmpty(ParentRelativePath) Then Return leaf
                Return Path.Combine(ParentRelativePath, leaf)
            End Get
        End Property
    End Class

    ''' <summary>
    ''' フォルダ・リネーム・Executed・項目（FolderRenameExecutedItem）を表すクラス。
    ''' </summary>
    Public Class FolderRenameExecutedItem
        Public Property OldRelativeSubPath As String = ""
        Public Property NewRelativeSubPath As String = ""
        Public Property OldLeafName As String = ""
        Public Property NewLeafName As String = ""
        Public Property MovedRoots As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' フォルダ・リネーム・バッチ処理・結果（FolderRenameBatchResult）を表すクラス。
    ''' </summary>
    Public Class FolderRenameBatchResult
        Public Property RenamedItems As List(Of FolderRenameExecutedItem) = New List(Of FolderRenameExecutedItem)()
        Public Property SkippedItems As List(Of String) = New List(Of String)()
        Public Property Errors As List(Of String) = New List(Of String)()
        Public Property LedgerUpdatedRows As Integer = 0
        Public Property Logs As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' 子フォルダ・孫フォルダをモデル名／キャラクター名へ変更し、
    ''' 取込元・現像後・RAW の3ルートおよび Excel台帳 を安全に連動同期する共通サービス。
    ''' ※日付フォルダ自体は絶対に変更対象外（構造的に除外）。
    ''' </summary>
    Public NotInheritable Class FolderRenameService
        ''' <summary>
        ''' 静的ユーティリティクラス FolderRenameService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _leadNumberRegex As New Regex("^(\d{1,3})(?:[_\-\s]+|$)", RegexOptions.Compiled)
        Private Shared ReadOnly _multiUnderscoreRegex As New Regex("_{2,}", RegexOptions.Compiled)
        Private Shared ReadOnly _multiSpaceRegex As New Regex("\s{2,}", RegexOptions.Compiled)
        Private Shared ReadOnly _reservedDeviceNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        }

        ''' <summary>
        ''' Patternについて文字列やデータを解析して構造化する。
        ''' </summary>
        Public Shared Function ParsePattern(raw As String) As FolderRenamePattern
            Select Case If(raw, "").Trim().ToLowerInvariant()
                Case "nameonly", "name"
                    Return FolderRenamePattern.NameOnly
                Case "characteronly", "charonly", "character", "costume"
                    Return FolderRenamePattern.CharacterOnly
                Case "characterandname", "charandname", "char_name"
                    Return FolderRenamePattern.CharacterAndName
                Case Else
                    Return FolderRenamePattern.NameAndCharacter
            End Select
        End Function

        ''' <summary>
        ''' Pattern・設定・文字列に関する処理を実行する。
        ''' </summary>
        Public Shared Function PatternToConfigString(pattern As FolderRenamePattern) As String
            Select Case pattern
                Case FolderRenamePattern.NameOnly
                    Return "NameOnly"
                Case FolderRenamePattern.CharacterOnly
                    Return "CharacterOnly"
                Case FolderRenamePattern.CharacterAndName
                    Return "CharacterAndName"
                Case Else
                    Return "NameAndCharacter"
            End Select
        End Function

        ''' <summary>
        ''' 複数・被写体（人物）・モードについて文字列やデータを解析して構造化する。
        ''' </summary>
        Public Shared Function ParseMultiPersonMode(raw As String) As FolderRenameMultiPersonMode
            Select Case If(raw, "").Trim().ToLowerInvariant()
                Case "alljoined", "all", "join"
                    Return FolderRenameMultiPersonMode.AllJoined
                Case "specificindex", "specific"
                    Return FolderRenameMultiPersonMode.SpecificIndex
                Case Else
                    Return FolderRenameMultiPersonMode.FirstPerson
            End Select
        End Function

        ''' <summary>
        ''' 複数・被写体（人物）・モード・設定・文字列に関する処理を実行する。
        ''' </summary>
        Public Shared Function MultiPersonModeToConfigString(mode As FolderRenameMultiPersonMode) As String
            Select Case mode
                Case FolderRenameMultiPersonMode.AllJoined
                    Return "AllJoined"
                Case Else
                    Return "FirstPerson"
            End Select
        End Function

        ''' <summary>
        ''' オプション設定・設定について新規に生成する。
        ''' </summary>
        Public Shared Function CreateOptionsFromConfig(cfg As AppConfig) As FolderRenameOptions
            If cfg Is Nothing Then Return New FolderRenameOptions()
            Return New FolderRenameOptions() With {
                .Pattern = ParsePattern(cfg.RenamePattern),
                .MultiPersonMode = ParseMultiPersonMode(cfg.RenameMultiPersonMode),
                .SpecificPersonIndex = 0,
                .KeepNumberPrefix = cfg.RenameKeepNumberPrefix,
                .UseEventNameForChildFolder = cfg.RenameUseEventNameForChild
            }
        End Function

        ''' <summary>
        ''' オプション設定・設定について設定や変更内容を反映・適用する。
        ''' </summary>
        Public Shared Sub ApplyOptionsToConfig(opts As FolderRenameOptions, cfg As AppConfig)
            If opts Is Nothing OrElse cfg Is Nothing Then Return
            cfg.RenamePattern = PatternToConfigString(opts.Pattern)
            cfg.RenameMultiPersonMode = MultiPersonModeToConfigString(opts.MultiPersonMode)
            cfg.RenameKeepNumberPrefix = opts.KeepNumberPrefix
            cfg.RenameUseEventNameForChild = opts.UseEventNameForChildFolder
        End Sub

        ''' <summary>
        ''' 厳格な日付フォルダ除外ガード：子フォルダ・孫フォルダ以降のみ True を返す。
        ''' </summary>
        Public Shared Function IsRenameableSubFolder(pair As FolderPair) As Boolean
            If pair Is Nothing Then Return False
            If pair.IsDateRootMode Then Return False
            If String.IsNullOrWhiteSpace(pair.DateFolderName) Then Return False
            Dim relSub As String = NormalizeRelativeSubPath(pair.SubFolderRelative)
            If String.IsNullOrWhiteSpace(relSub) Then Return False
            Return True
        End Function

        ''' <summary>
        ''' 相対・サブ・パスについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeRelativeSubPath(relSub As String) As String
            If String.IsNullOrWhiteSpace(relSub) Then Return ""
            Dim norm As String = relSub.Trim().Replace("/"c, "\"c).Trim("\"c)
            While norm.Contains("\\")
                norm = norm.Replace("\\", "\")
            End While
            Return norm
        End Function

        ''' <summary>
        ''' フォルダ・名称・Segmentについて禁止文字や不正文字を安全な文字列へ変換する。
        ''' </summary>
        Public Shared Function SanitizeFolderNameSegment(raw As String, Optional maxLength As Integer = 80) As String
            If String.IsNullOrWhiteSpace(raw) Then Return ""
            Dim invalidChars As Char() = Path.GetInvalidFileNameChars()
            Dim sb As New StringBuilder(raw.Length)
            For Each ch As Char In raw
                If ch = "\"c OrElse ch = "/"c OrElse ch = ":"c OrElse ch = "*"c OrElse ch = "?"c OrElse ch = """"c OrElse ch = "<"c OrElse ch = ">"c OrElse ch = "|"c OrElse Array.IndexOf(invalidChars, ch) >= 0 OrElse Char.IsControl(ch) Then
                    sb.Append("_"c)
                Else
                    sb.Append(ch)
                End If
            Next

            Dim cleaned As String = sb.ToString()
            cleaned = _multiSpaceRegex.Replace(cleaned, " ")
            cleaned = _multiUnderscoreRegex.Replace(cleaned, "_")
            cleaned = cleaned.Trim(" "c, "_"c, "."c)

            If String.IsNullOrWhiteSpace(cleaned) Then Return ""
            If cleaned = "." OrElse cleaned = ".." Then Return ""

            If maxLength > 0 AndAlso cleaned.Length > maxLength Then
                cleaned = cleaned.Substring(0, maxLength).Trim(" "c, "_"c, "."c)
            End If

            If String.IsNullOrWhiteSpace(cleaned) Then Return ""
            If _reservedDeviceNames.Contains(cleaned) Then
                cleaned = cleaned & "_folder"
            End If
            Return cleaned
        End Function

        ''' <summary>
        ''' 末端・フォルダ・名称について入力値や前提条件の妥当性を検証する。
        ''' </summary>
        Public Shared Function ValidateLeafFolderName(leafName As String, ByRef errorMessage As String) As Boolean
            errorMessage = ""
            If String.IsNullOrWhiteSpace(leafName) Then
                errorMessage = "フォルダ名が空です。"
                Return False
            End If
            Dim trimmed As String = leafName.Trim()
            If trimmed <> leafName Then
                ' 前後空白は呼び出し側でトリム済み想定だが、残っていれば不許可
                trimmed = leafName.Trim()
            End If
            If trimmed.Contains("\") OrElse trimmed.Contains("/") Then
                errorMessage = "パス区切り文字 (\ や /) は使用できません。"
                Return False
            End If
            If trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Then
                errorMessage = "Windows で使用できない文字が含まれています。"
                Return False
            End If
            If trimmed = "." OrElse trimmed = ".." OrElse trimmed.EndsWith(".") Then
                errorMessage = "末尾にドットや特殊名は使用できません。"
                Return False
            End If
            If _reservedDeviceNames.Contains(trimmed) Then
                errorMessage = "Windows 予約名は使用できません。"
                Return False
            End If
            If trimmed.Length > 100 Then
                errorMessage = "フォルダ名が長すぎます（100文字以内）。"
                Return False
            End If
            Return True
        End Function

        ''' <summary>
        ''' 単体・被写体（人物）・トークンについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildSinglePersonToken(person As PersonEntry, pattern As FolderRenamePattern) As String
            If person Is Nothing Then Return ""
            Dim n As String = SanitizeFolderNameSegment(If(person.Name, "").Trim())
            Dim c As String = SanitizeFolderNameSegment(If(person.CostumeOrChar, "").Trim())
            If String.IsNullOrEmpty(n) AndAlso String.IsNullOrEmpty(c) Then Return ""

            Select Case pattern
                Case FolderRenamePattern.NameOnly
                    Return If(Not String.IsNullOrEmpty(n), n, c)
                Case FolderRenamePattern.CharacterOnly
                    Return If(Not String.IsNullOrEmpty(c), c, n)
                Case FolderRenamePattern.CharacterAndName
                    If Not String.IsNullOrEmpty(c) AndAlso Not String.IsNullOrEmpty(n) Then
                        If String.Equals(c, n, StringComparison.OrdinalIgnoreCase) Then Return c
                        Return SanitizeFolderNameSegment(c & "_" & n)
                    End If
                    Return If(Not String.IsNullOrEmpty(c), c, n)
                Case Else ' NameAndCharacter
                    If Not String.IsNullOrEmpty(n) AndAlso Not String.IsNullOrEmpty(c) Then
                        If String.Equals(n, c, StringComparison.OrdinalIgnoreCase) Then Return n
                        Return SanitizeFolderNameSegment(n & "_" & c)
                    End If
                    Return If(Not String.IsNullOrEmpty(n), n, c)
            End Select
        End Function

        ''' <summary>
        ''' Leading・Number・Prefixについて対象から必要な情報を抽出する。
        ''' </summary>
        Public Shared Function ExtractLeadingNumberPrefix(currentLeafName As String) As String
            If String.IsNullOrWhiteSpace(currentLeafName) Then Return ""
            Dim m As Match = _leadNumberRegex.Match(currentLeafName.Trim())
            If m.Success Then
                Return m.Groups(1).Value
            End If
            Return ""
        End Function

        ''' <summary>
        ''' 候補・フォルダ・名称について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildCandidateFolderName(persons As List(Of PersonEntry), currentLeafName As String, opts As FolderRenameOptions) As String
            If persons Is Nothing OrElse persons.Count = 0 Then Return ""
            Dim activeOpts As FolderRenameOptions = If(opts, New FolderRenameOptions())

            Dim validPersons As New List(Of PersonEntry)()
            For Each p In persons
                If p Is Nothing Then Continue For
                If Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar) Then
                    validPersons.Add(p)
                End If
            Next
            If validPersons.Count = 0 Then Return ""

            Dim coreName As String = ""
            Select Case activeOpts.MultiPersonMode
                Case FolderRenameMultiPersonMode.AllJoined
                    Dim tokens As New List(Of String)()
                    Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    For Each p In validPersons
                        Dim tok As String = BuildSinglePersonToken(p, activeOpts.Pattern)
                        If Not String.IsNullOrEmpty(tok) AndAlso Not seen.Contains(tok) Then
                            seen.Add(tok)
                            tokens.Add(tok)
                        End If
                    Next
                    coreName = SanitizeFolderNameSegment(String.Join("_", tokens))
                Case FolderRenameMultiPersonMode.SpecificIndex
                    Dim idx As Integer = activeOpts.SpecificPersonIndex
                    If idx < 0 OrElse idx >= persons.Count Then
                        idx = 0
                    End If
                    Dim picked As PersonEntry = persons(idx)
                    coreName = BuildSinglePersonToken(picked, activeOpts.Pattern)
                    If String.IsNullOrEmpty(coreName) Then
                        coreName = BuildSinglePersonToken(validPersons(0), activeOpts.Pattern)
                    End If
                Case Else ' FirstPerson
                    coreName = BuildSinglePersonToken(validPersons(0), activeOpts.Pattern)
            End Select

            If String.IsNullOrEmpty(coreName) Then Return ""

            Return ApplyOptionalNumberPrefix(coreName, currentLeafName, activeOpts.KeepNumberPrefix)
        End Function

        ''' <summary>
        ''' Optional・Number・Prefixについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Function ApplyOptionalNumberPrefix(coreName As String, currentLeafName As String, keepNumberPrefix As Boolean) As String
            If String.IsNullOrEmpty(coreName) Then Return ""
            Dim result As String = coreName
            If keepNumberPrefix Then
                Dim numPrefix As String = ExtractLeadingNumberPrefix(currentLeafName)
                If Not String.IsNullOrEmpty(numPrefix) Then
                    Dim prefixCheck As String = numPrefix & "_"
                    If Not result.StartsWith(prefixCheck, StringComparison.OrdinalIgnoreCase) AndAlso
                       Not String.Equals(result, numPrefix, StringComparison.OrdinalIgnoreCase) Then
                        result = SanitizeFolderNameSegment(numPrefix & "_" & result)
                    End If
                End If
            End If
            Return result
        End Function

        ''' <summary>
        ''' Any・有効・被写体（人物）について対象を保持・存在するかどうかを判定する。
        ''' </summary>
        Private Shared Function HasAnyValidPerson(persons As List(Of PersonEntry)) As Boolean
            If persons Is Nothing OrElse persons.Count = 0 Then Return False
            For Each p In persons
                If p IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(p.Name) OrElse Not String.IsNullOrWhiteSpace(p.CostumeOrChar)) Then
                    Return True
                End If
            Next
            Return False
        End Function

        ''' <summary>
        ''' 候補・フォルダ・名称・項目について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildCandidateFolderNameForItem(item As FolderRenamePlanItem, opts As FolderRenameOptions) As String
            If item Is Nothing Then Return ""
            Dim activeOpts As FolderRenameOptions = If(opts, New FolderRenameOptions())
            Dim hasPersons As Boolean = HasAnyValidPerson(item.Persons)

            ' 子フォルダ (Depth = 1) がイベントフォルダ (直下 scene.txt あり、または孫フォルダ配下イベント名ありで自身に被写体未登録) の場合はイベント名を優先採用
            If activeOpts.UseEventNameForChildFolder AndAlso item.Depth = 1 AndAlso Not String.IsNullOrWhiteSpace(item.EventName) AndAlso
               (item.HasDirectSceneTxt OrElse item.HasChildSubFolders OrElse Not hasPersons) Then
                Dim sanitizedEvent As String = SanitizeFolderNameSegment(item.EventName)
                If Not String.IsNullOrEmpty(sanitizedEvent) Then
                    item.IsUsingEventName = True
                    item.PersonsSummary = FormatPlanSummary(item)
                    Return ApplyOptionalNumberPrefix(sanitizedEvent, item.CurrentLeafName, activeOpts.KeepNumberPrefix)
                End If
            End If

            item.IsUsingEventName = False
            item.PersonsSummary = FormatPlanSummary(item)
            Return BuildCandidateFolderName(item.Persons, item.CurrentLeafName, activeOpts)
        End Function

        ''' <summary>
        ''' 変更計画・サマリーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatPlanSummary(item As FolderRenamePlanItem) As String
            If item Is Nothing Then Return "(被写体情報なし)"
            Dim personText As String = FormatPersonsSummary(item.Persons)
            Dim hasPersons As Boolean = HasAnyValidPerson(item.Persons)
            If Not String.IsNullOrWhiteSpace(item.EventName) AndAlso (item.IsUsingEventName OrElse Not hasPersons) Then
                Dim catLabel As String = If(String.IsNullOrWhiteSpace(item.SceneCategory), "イベント", item.SceneCategory.Trim())
                Dim evSummary As String = String.Format("[{0}] {1}", catLabel, item.EventName.Trim())
                If hasPersons Then
                    Return evSummary & "  (" & personText & ")"
                End If
                Return evSummary
            End If
            Return personText
        End Function

        ''' <summary>
        ''' 被写体一覧・サマリーについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatPersonsSummary(persons As List(Of PersonEntry)) As String
            If persons Is Nothing OrElse persons.Count = 0 Then Return "(被写体情報なし)"
            Dim parts As New List(Of String)()
            For Each p In persons
                If p Is Nothing Then Continue For
                Dim n As String = If(p.Name, "").Trim()
                Dim c As String = If(p.CostumeOrChar, "").Trim()
                If String.IsNullOrEmpty(n) AndAlso String.IsNullOrEmpty(c) Then Continue For
                If Not String.IsNullOrEmpty(n) AndAlso Not String.IsNullOrEmpty(c) Then
                    parts.Add(n & " / " & c)
                ElseIf Not String.IsNullOrEmpty(n) Then
                    parts.Add(n)
                Else
                    parts.Add(c)
                End If
            Next
            If parts.Count = 0 Then Return "(被写体情報なし)"
            If parts.Count = 1 Then Return parts(0)
            Return String.Format("{0} (+他{1}名)", parts(0), parts.Count - 1)
        End Function

        ''' <summary>
        ''' 撮影日・ルート・フォルダについて対象パスや設定値を解決する。
        ''' </summary>
        Public Shared Function ResolveDateRootFolder(fullFolderPath As String, subFolderRelative As String) As String
            If String.IsNullOrWhiteSpace(fullFolderPath) Then Return ""
            Dim curr As String = fullFolderPath.Trim().TrimEnd("\"c)
            Dim normSub As String = NormalizeRelativeSubPath(subFolderRelative)
            If String.IsNullOrEmpty(normSub) Then Return curr
            Dim depth As Integer = normSub.Split("\"c).Length
            For i As Integer = 1 To depth
                Dim parentDir As String = Path.GetDirectoryName(curr)
                If String.IsNullOrWhiteSpace(parentDir) Then Exit For
                curr = parentDir
            Next
            Return curr
        End Function

        ''' <summary>
        ''' 単体・変更計画について必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildSinglePlan(pair As FolderPair,
                                               doc As PhotoInfoDocument,
                                               opts As FolderRenameOptions) As FolderRenamePlanItem
            Dim item As New FolderRenamePlanItem()
            If pair Is Nothing OrElse Not IsRenameableSubFolder(pair) Then
                item.Status = FolderRenameStatus.DateRootExcluded
                item.StatusMessage = "日付フォルダは変更対象外"
                item.IsSelected = False
                Return item
            End If

            Dim relSub As String = NormalizeRelativeSubPath(pair.SubFolderRelative)
            Dim segs As String() = relSub.Split("\"c)
            item.RelativeSubPath = relSub
            item.Depth = segs.Length
            item.CurrentLeafName = segs(segs.Length - 1)
            item.ParentRelativePath = If(segs.Length > 1, String.Join("\", segs.Take(segs.Length - 1)), "")

            Dim importDateDir As String = ResolveDateRootFolder(pair.ImportFolder, relSub)
            Dim rawDateDir As String = ResolveDateRootFolder(pair.RawFolder, relSub)
            Dim devDateDir As String = ResolveDateRootFolder(pair.DevFolder, relSub)

            item.ExistsInImport = Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder)
            item.ExistsInDev = Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder)
            item.ExistsInRaw = Not String.IsNullOrWhiteSpace(pair.RawFolder) AndAlso Directory.Exists(pair.RawFolder)

            Dim persons As New List(Of PersonEntry)()
            If doc IsNot Nothing AndAlso doc.Persons IsNot Nothing Then
                For Each p In doc.Persons
                    If p IsNot Nothing Then persons.Add(p.Clone())
                Next
            End If
            item.Persons = persons

            Dim directScene As SceneDocument = ReadDirectSceneAcrossRoots(relSub, importDateDir, rawDateDir, devDateDir)
            If directScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(directScene.EventName) Then
                item.HasDirectSceneTxt = True
                item.EventName = directScene.EventName.Trim()
                item.SceneCategory = If(directScene.Category, "").Trim()
            End If

            Dim cand As String = BuildCandidateFolderNameForItem(item, opts)
            item.ProposedLeafName = If(Not String.IsNullOrEmpty(cand), cand, item.CurrentLeafName)
            item.IsManuallyEdited = False

            Dim singleList As New List(Of FolderRenamePlanItem) From {item}
            ValidatePlanList(singleList, importDateDir, rawDateDir, devDateDir)
            item.IsSelected = (item.Status = FolderRenameStatus.Ready)
            Return item
        End Function

        ''' <summary>
        ''' 日付フォルダ配下の全「子フォルダ・孫フォルダ以降」を走査してリネーム計画を生成する。
        ''' ※日付フォルダ自体は絶対に含めない。
        ''' </summary>
        Public Shared Function BuildPlansForDateFolder(importDateDir As String,
                                                       rawDateDir As String,
                                                       devDateDir As String,
                                                       opts As FolderRenameOptions,
                                                       Optional preselectRelSubPath As String = "") As List(Of FolderRenamePlanItem)
            Dim plans As New List(Of FolderRenamePlanItem)()
            Dim relSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim canonicalRel As New List(Of String)()

            For Each baseDir In New String() {devDateDir, importDateDir, rawDateDir}
                If String.IsNullOrWhiteSpace(baseDir) OrElse Not Directory.Exists(baseDir) Then Continue For
                CollectSubFolderRelativePaths(baseDir, "", relSet, canonicalRel)
            Next

            canonicalRel.Sort(StringComparer.OrdinalIgnoreCase)
            Dim targetPreselect As String = NormalizeRelativeSubPath(preselectRelSubPath)
            Dim docByRel As New Dictionary(Of String, PhotoInfoDocument)(StringComparer.OrdinalIgnoreCase)

            For Each relSub In canonicalRel
                Dim normSub As String = NormalizeRelativeSubPath(relSub)
                If String.IsNullOrEmpty(normSub) Then Continue For ' 日付ルートは絶対に除外

                Dim segs As String() = normSub.Split("\"c)
                Dim item As New FolderRenamePlanItem() With {
                    .RelativeSubPath = normSub,
                    .Depth = segs.Length,
                    .CurrentLeafName = segs(segs.Length - 1),
                    .ParentRelativePath = If(segs.Length > 1, String.Join("\", segs.Take(segs.Length - 1)), ""),
                    .ExistsInImport = Not String.IsNullOrWhiteSpace(importDateDir) AndAlso Directory.Exists(Path.Combine(importDateDir, normSub)),
                    .ExistsInDev = Not String.IsNullOrWhiteSpace(devDateDir) AndAlso Directory.Exists(Path.Combine(devDateDir, normSub)),
                    .ExistsInRaw = Not String.IsNullOrWhiteSpace(rawDateDir) AndAlso Directory.Exists(Path.Combine(rawDateDir, normSub))
                }

                Dim doc As PhotoInfoDocument = ReadPhotoInfoAcrossRoots(normSub, importDateDir, rawDateDir, devDateDir)
                If doc IsNot Nothing Then
                    docByRel(normSub) = doc
                    If doc.Persons IsNot Nothing Then
                        For Each p In doc.Persons
                            If p IsNot Nothing Then item.Persons.Add(p.Clone())
                        Next
                    End If
                End If

                Dim directScene As SceneDocument = ReadDirectSceneAcrossRoots(normSub, importDateDir, rawDateDir, devDateDir)
                If directScene IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(directScene.EventName) Then
                    item.HasDirectSceneTxt = True
                    item.EventName = directScene.EventName.Trim()
                    item.SceneCategory = If(directScene.Category, "").Trim()
                End If

                plans.Add(item)
            Next

            ' 子フォルダ (Depth = 1) が孫フォルダを持つか判定し、直下に scene.txt が無い場合も配下の共通イベント名から補完
            Dim parentRelSet As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each p In plans
                If Not String.IsNullOrWhiteSpace(p.ParentRelativePath) Then
                    parentRelSet.Add(p.ParentRelativePath)
                End If
            Next

            For Each item In plans
                item.HasChildSubFolders = parentRelSet.Contains(item.RelativeSubPath)
                If item.Depth = 1 AndAlso String.IsNullOrWhiteSpace(item.EventName) AndAlso item.HasChildSubFolders AndAlso Not HasAnyValidPerson(item.Persons) Then
                    Dim childPrefix As String = item.RelativeSubPath & "\"
                    Dim childEvents As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                    Dim firstCat As String = ""
                    For Each kv In docByRel
                        If kv.Key.StartsWith(childPrefix, StringComparison.OrdinalIgnoreCase) Then
                            Dim ev As String = If(kv.Value.EventName, "").Trim()
                            If Not String.IsNullOrWhiteSpace(ev) Then
                                childEvents.Add(ev)
                                If String.IsNullOrWhiteSpace(firstCat) AndAlso Not String.IsNullOrWhiteSpace(kv.Value.Category) Then
                                    firstCat = kv.Value.Category.Trim()
                                End If
                            End If
                        End If
                    Next
                    If childEvents.Count = 1 Then
                        item.EventName = childEvents.First()
                        item.SceneCategory = firstCat
                    End If
                End If

                Dim cand As String = BuildCandidateFolderNameForItem(item, opts)
                item.ProposedLeafName = If(Not String.IsNullOrEmpty(cand), cand, item.CurrentLeafName)
                item.IsManuallyEdited = False
            Next

            ValidatePlanList(plans, importDateDir, rawDateDir, devDateDir)

            For Each item In plans
                If Not String.IsNullOrEmpty(targetPreselect) Then
                    item.IsSelected = String.Equals(item.RelativeSubPath, targetPreselect, StringComparison.OrdinalIgnoreCase) AndAlso
                                      (item.Status = FolderRenameStatus.Ready)
                Else
                    item.IsSelected = (item.Status = FolderRenameStatus.Ready)
                End If
            Next

            Return plans
        End Function

        ''' <summary>
        ''' Regenerate・Proposed・名称群に関する処理を実行する。
        ''' </summary>
        Public Shared Sub RegenerateProposedNames(plans As List(Of FolderRenamePlanItem),
                                                  opts As FolderRenameOptions,
                                                  importDateDir As String,
                                                  rawDateDir As String,
                                                  devDateDir As String,
                                                  Optional overwriteManuallyEdited As Boolean = False)
            If plans Is Nothing Then Return
            For Each item In plans
                If item Is Nothing Then Continue For
                If Not overwriteManuallyEdited AndAlso item.IsManuallyEdited Then Continue For
                Dim cand As String = BuildCandidateFolderNameForItem(item, opts)
                item.ProposedLeafName = If(Not String.IsNullOrEmpty(cand), cand, item.CurrentLeafName)
                If overwriteManuallyEdited Then item.IsManuallyEdited = False
            Next
            ValidatePlanList(plans, importDateDir, rawDateDir, devDateDir)
        End Sub

        ''' <summary>
        ''' 変更計画・一覧について入力値や前提条件の妥当性を検証する。
        ''' </summary>
        Public Shared Sub ValidatePlanList(plans As List(Of FolderRenamePlanItem),
                                           importDateDir As String,
                                           rawDateDir As String,
                                           devDateDir As String)
            If plans Is Nothing Then Return

            Dim roots As New List(Of Tuple(Of String, String))()
            If Not String.IsNullOrWhiteSpace(importDateDir) AndAlso Directory.Exists(importDateDir) Then
                roots.Add(Tuple.Create("取込", importDateDir))
            End If
            If Not String.IsNullOrWhiteSpace(devDateDir) AndAlso Directory.Exists(devDateDir) Then
                roots.Add(Tuple.Create("現像", devDateDir))
            End If
            If Not String.IsNullOrWhiteSpace(rawDateDir) AndAlso Directory.Exists(rawDateDir) Then
                roots.Add(Tuple.Create("RAW", rawDateDir))
            End If

            ' 同一親フォルダ内での変更先重複チェック用にカウント（選択中または変更予定のアイテム）
            Dim proposedKeyCounts As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            For Each item In plans
                If item Is Nothing Then Continue For
                Dim normRel As String = NormalizeRelativeSubPath(item.RelativeSubPath)
                If String.IsNullOrEmpty(normRel) Then Continue For
                Dim proposed As String = If(item.ProposedLeafName, "").Trim()
                If String.IsNullOrEmpty(proposed) Then Continue For
                Dim targetRel As String = If(String.IsNullOrEmpty(item.ParentRelativePath), proposed, Path.Combine(item.ParentRelativePath, proposed))
                Dim key As String = targetRel.ToLowerInvariant()
                If proposedKeyCounts.ContainsKey(key) Then
                    proposedKeyCounts(key) += 1
                Else
                    proposedKeyCounts(key) = 1
                End If
            Next

            For Each item In plans
                If item Is Nothing Then Continue For
                Dim normRel As String = NormalizeRelativeSubPath(item.RelativeSubPath)
                If String.IsNullOrEmpty(normRel) Then
                    item.Status = FolderRenameStatus.DateRootExcluded
                    item.StatusMessage = "日付フォルダは変更対象外"
                    item.IsSelected = False
                    Continue For
                End If

                Dim proposed As String = If(item.ProposedLeafName, "").Trim()
                item.ProposedLeafName = proposed

                Dim hasAnyInfo As Boolean = HasAnyValidPerson(item.Persons) OrElse item.IsUsingEventName

                If Not item.IsManuallyEdited AndAlso Not hasAnyInfo AndAlso String.Equals(proposed, item.CurrentLeafName, StringComparison.Ordinal) Then
                    item.Status = FolderRenameStatus.NoInfo
                    item.StatusMessage = "名前/キャラ未登録"
                    Continue For
                End If

                Dim nameErr As String = ""
                If Not ValidateLeafFolderName(proposed, nameErr) Then
                    item.Status = FolderRenameStatus.InvalidName
                    item.StatusMessage = nameErr
                    Continue For
                End If

                If String.Equals(proposed, item.CurrentLeafName, StringComparison.Ordinal) Then
                    item.Status = FolderRenameStatus.Unchanged
                    item.StatusMessage = If(item.IsUsingEventName, "変更なし (イベント名)", "変更なし")
                    Continue For
                End If

                Dim targetRel As String = If(String.IsNullOrEmpty(item.ParentRelativePath), proposed, Path.Combine(item.ParentRelativePath, proposed))
                Dim isCaseOnly As Boolean = String.Equals(proposed, item.CurrentLeafName, StringComparison.OrdinalIgnoreCase)

                ' 1. バッチ内での同一階層重複チェック
                Dim dupCount As Integer = 0
                If proposedKeyCounts.TryGetValue(targetRel.ToLowerInvariant(), dupCount) AndAlso dupCount > 1 Then
                    item.Status = FolderRenameStatus.Conflict
                    item.StatusMessage = "同階層に変更先重複あり"
                    Continue For
                End If

                ' 2. 既存フォルダとの衝突チェック＆Windows MAX_PATH フルパス長チェック（全3ルート横断）
                Dim maxFullPathLen As Integer = 0
                For Each rt In roots
                    Dim newDirCheck As String = Path.Combine(rt.Item2, targetRel)
                    If newDirCheck.Length > maxFullPathLen Then maxFullPathLen = newDirCheck.Length
                Next
                If maxFullPathLen > 230 Then
                    item.Status = FolderRenameStatus.InvalidName
                    item.StatusMessage = String.Format("フルパスが長すぎます ({0}文字 / 230文字以内)", maxFullPathLen)
                    Continue For
                End If

                If Not isCaseOnly Then
                    Dim conflictRoots As New List(Of String)()
                    For Each rt In roots
                        Dim oldDir As String = Path.Combine(rt.Item2, normRel)
                        Dim newDir As String = Path.Combine(rt.Item2, targetRel)
                        If Directory.Exists(oldDir) AndAlso Directory.Exists(newDir) Then
                            conflictRoots.Add(rt.Item1)
                        End If
                    Next
                    If conflictRoots.Count > 0 Then
                        item.Status = FolderRenameStatus.Conflict
                        item.StatusMessage = "既存フォルダと重複 (" & String.Join("/", conflictRoots) & ")"
                        Continue For
                    End If
                End If

                item.Status = FolderRenameStatus.Ready
                If isCaseOnly Then
                    item.StatusMessage = "変更可 (大文字/小文字)"
                ElseIf item.IsUsingEventName Then
                    item.StatusMessage = "変更可 (イベント名)"
                Else
                    item.StatusMessage = "変更可"
                End If
            Next
        End Sub

        ''' <summary>
        ''' 選択された子・孫フォルダを「孫→子（深い順）」で3ルート一括リネームし、Excel台帳を1回のロックで同期する。
        ''' </summary>
        Public Shared Function ExecuteBatchRename(dateKey As String,
                                                  plans As List(Of FolderRenamePlanItem),
                                                  importDateDir As String,
                                                  rawDateDir As String,
                                                  devDateDir As String,
                                                  cfg As AppConfig) As FolderRenameBatchResult
            Dim result As New FolderRenameBatchResult()
            If plans Is Nothing OrElse plans.Count = 0 Then Return result

            ' 最新状態で再検証
            ValidatePlanList(plans, importDateDir, rawDateDir, devDateDir)

            Dim targets As New List(Of FolderRenamePlanItem)()
            For Each item In plans
                If item Is Nothing OrElse Not item.IsSelected Then Continue For
                ' 二重ガード：日付フォルダは絶対に通さない
                Dim normRel As String = NormalizeRelativeSubPath(item.RelativeSubPath)
                If String.IsNullOrEmpty(normRel) Then
                    result.SkippedItems.Add("(日付フォルダは対象外)")
                    Continue For
                End If
                If item.Status <> FolderRenameStatus.Ready Then
                    result.SkippedItems.Add(String.Format("{0} ({1})", normRel, item.StatusMessage))
                    Continue For
                End If
                targets.Add(item)
            Next

            If targets.Count = 0 Then Return result

            ' 深い階層（孫フォルダ）から先に実行 → 親（子フォルダ）の同時リネームでもパスが壊れない
            targets.Sort(Function(a, b)
                             Dim depthCmp As Integer = b.Depth.CompareTo(a.Depth)
                             If depthCmp <> 0 Then Return depthCmp
                             Return String.Compare(a.RelativeSubPath, b.RelativeSubPath, StringComparison.OrdinalIgnoreCase)
                         End Function)

            Dim rootSpecs As New List(Of Tuple(Of String, String))()
            If Not String.IsNullOrWhiteSpace(importDateDir) Then rootSpecs.Add(Tuple.Create("取込", importDateDir))
            If Not String.IsNullOrWhiteSpace(devDateDir) Then rootSpecs.Add(Tuple.Create("現像", devDateDir))
            If Not String.IsNullOrWhiteSpace(rawDateDir) Then rootSpecs.Add(Tuple.Create("RAW", rawDateDir))

            For Each item In targets
                Dim oldRel As String = NormalizeRelativeSubPath(item.RelativeSubPath)
                Dim newLeaf As String = If(item.ProposedLeafName, "").Trim()
                Dim newRel As String = If(String.IsNullOrEmpty(item.ParentRelativePath), newLeaf, Path.Combine(item.ParentRelativePath, newLeaf))

                If String.IsNullOrEmpty(oldRel) OrElse String.IsNullOrEmpty(newRel) OrElse String.Equals(oldRel, newRel, StringComparison.Ordinal) Then
                    result.SkippedItems.Add(oldRel & " (変更なし)")
                    Continue For
                End If

                Dim isCaseOnly As Boolean = String.Equals(oldRel, newRel, StringComparison.OrdinalIgnoreCase)

                ' All-or-Nothing 事前衝突チェック（3ルートすべて確認してから移動開始）
                Dim preflightConflict As New List(Of String)()
                Dim moveOps As New List(Of Tuple(Of String, String, String))()
                For Each rs In rootSpecs
                    If Not Directory.Exists(rs.Item2) Then Continue For
                    Dim oldPath As String = Path.Combine(rs.Item2, oldRel)
                    Dim newPath As String = Path.Combine(rs.Item2, newRel)
                    If Not Directory.Exists(oldPath) Then Continue For
                    If Not isCaseOnly AndAlso Directory.Exists(newPath) Then
                        preflightConflict.Add(rs.Item1)
                    Else
                        moveOps.Add(Tuple.Create(rs.Item1, oldPath, newPath))
                    End If
                Next

                If preflightConflict.Count > 0 Then
                    Dim msg As String = String.Format("{0} → {1}: 既存フォルダと衝突のためスキップ ({2})", oldRel, newLeaf, String.Join("/", preflightConflict))
                    result.SkippedItems.Add(msg)
                    result.Logs.Add("[SKIP] " & msg)
                    Continue For
                End If

                If moveOps.Count = 0 Then
                    Dim msg As String = String.Format("{0}: 実フォルダが見つからないためスキップ", oldRel)
                    result.SkippedItems.Add(msg)
                    result.Logs.Add("[SKIP] " & msg)
                    Continue For
                End If

                Dim movedSoFar As New List(Of Tuple(Of String, String, String))()
                Dim movedRootLabels As New List(Of String)()
                Dim itemErr As String = ""

                For Each op In moveOps
                    Try
                        MoveDirectorySafe(op.Item2, op.Item3, isCaseOnly)
                        movedSoFar.Add(op)
                        movedRootLabels.Add(op.Item1)
                    Catch ex As Exception
                        itemErr = String.Format("{0} ({1}): {2}", oldRel, op.Item1, ex.Message)
                        AppLogger.WriteError("FolderRenameService", ex, "MoveDirectorySafe " & op.Item2 & " -> " & op.Item3)
                        Exit For
                    End Try
                Next

                If Not String.IsNullOrEmpty(itemErr) Then
                    ' 途中失敗した場合は既に動かしたルートをロールバック試行
                    For i As Integer = movedSoFar.Count - 1 To 0 Step -1
                        Dim rb = movedSoFar(i)
                        Try
                            MoveDirectorySafe(rb.Item3, rb.Item2, isCaseOnly)
                        Catch rbEx As Exception
                            AppLogger.WriteError("FolderRenameService", rbEx, "Rollback " & rb.Item3 & " -> " & rb.Item2)
                        End Try
                    Next
                    result.Errors.Add(itemErr)
                    result.Logs.Add("[ERR] " & itemErr)
                    Continue For
                End If

                Dim executed As New FolderRenameExecutedItem() With {
                    .OldRelativeSubPath = oldRel,
                    .NewRelativeSubPath = newRel,
                    .OldLeafName = item.CurrentLeafName,
                    .NewLeafName = newLeaf,
                    .MovedRoots = movedRootLabels
                }
                result.RenamedItems.Add(executed)
                result.Logs.Add(String.Format("[OK] {0} → {1} ({2})", oldRel, newRel, String.Join("/", movedRootLabels)))
            Next

            ' SQLite DB の folder_key および各パスを必ず追従更新
            If result.RenamedItems.Count > 0 AndAlso cfg IsNot Nothing Then
                Try
                    For Each execItem In result.RenamedItems
                        Dim oldFullRel As String = Path.Combine(dateKey, execItem.OldRelativeSubPath).Trim("\"c)
                        Dim newFullRel As String = Path.Combine(dateKey, execItem.NewRelativeSubPath).Trim("\"c)
                        Dim newDevPath As String = If(Not String.IsNullOrWhiteSpace(devDateDir), Path.Combine(devDateDir, execItem.NewRelativeSubPath), "")
                        Dim newImpPath As String = If(Not String.IsNullOrWhiteSpace(importDateDir), Path.Combine(importDateDir, execItem.NewRelativeSubPath), "")
                        Dim newRawPath As String = If(Not String.IsNullOrWhiteSpace(rawDateDir), Path.Combine(rawDateDir, execItem.NewRelativeSubPath), "")
                        SqliteDbService.UpdateFolderKeyAfterRename(oldFullRel, newFullRel, newDevPath, newImpPath, newRawPath, cfg)
                    Next
                    result.Logs.Add(String.Format("[DB] SQLite フォルダキー更新: {0} 件", result.RenamedItems.Count))
                Catch dbEx As Exception
                    AppLogger.WriteError("FolderRenameService", dbEx, "UpdateFolderKeyAfterRename")
                End Try
            End If

            ' Excel台帳を1回のロック・読み書きで一括同期（実行した深い順と同じ順で適用すれば孫→子も整合）
            If result.RenamedItems.Count > 0 AndAlso cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.ExcelPath) AndAlso File.Exists(cfg.ExcelPath) Then
                Try
                    result.LedgerUpdatedRows = UpdateLedgerAfterBatchRename(dateKey, result.RenamedItems, cfg)
                    result.Logs.Add(String.Format("[LEDGER] Excel台帳更新: {0} 行", result.LedgerUpdatedRows))
                Catch ex As Exception
                    AppLogger.WriteError("FolderRenameService", ex, "UpdateLedgerAfterBatchRename")
                    HybridSyncService.MarkExcelSyncPending(cfg, True)
                    result.Errors.Add("Excel台帳の更新に失敗しました（SQLite保存済・次回自動再同期対象）: " & ex.Message)
                    result.Logs.Add("[ERR] Excel台帳更新失敗（次回自動再同期フラグ設定）: " & ex.Message)
                End Try
            End If

            Return result
        End Function

        ''' <summary>
        ''' ディレクトリ・安全についてファイルまたはフォルダを移動する。
        ''' </summary>
        Private Shared Sub MoveDirectorySafe(oldPath As String, newPath As String, isCaseOnly As Boolean)
            If isCaseOnly Then
                Dim parentDir As String = Path.GetDirectoryName(oldPath)
                Dim tempPath As String = Path.Combine(parentDir, ".__pt_rename_" & Guid.NewGuid().ToString("N").Substring(0, 8))
                Directory.Move(oldPath, tempPath)
                Try
                    Directory.Move(tempPath, newPath)
                Catch
                    Try
                        If Directory.Exists(tempPath) AndAlso Not Directory.Exists(oldPath) Then
                            Directory.Move(tempPath, oldPath)
                        End If
                    Catch
                    End Try
                    Throw
                End Try
            Else
                Directory.Move(oldPath, newPath)
            End If
        End Sub

        ''' <summary>
        ''' 管理台帳・After・バッチ処理・リネームについて状態を最新の内容へ更新する（Excel台帳と連携）。
        ''' </summary>
        Private Shared Function UpdateLedgerAfterBatchRename(dateKey As String,
                                                             executedItems As List(Of FolderRenameExecutedItem),
                                                             cfg As AppConfig) As Integer
            If String.IsNullOrWhiteSpace(dateKey) OrElse executedItems Is Nothing OrElse executedItems.Count = 0 Then Return 0
            If cfg Is Nothing OrElse String.IsNullOrWhiteSpace(cfg.ExcelPath) OrElse Not File.Exists(cfg.ExcelPath) Then Return 0

            Dim rows As List(Of LedgerRow) = ExcelLedgerService.ReadRows(cfg.ExcelPath, cfg)
            If rows Is Nothing OrElse rows.Count = 0 Then Return 0

            Dim updatedRowIndices As New HashSet(Of Integer)()
            Dim nowStr As String = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss")

            For Each execItem In executedItems
                Dim oldFullRel As String = Path.Combine(dateKey, execItem.OldRelativeSubPath).Trim("\"c)
                Dim newFullRel As String = Path.Combine(dateKey, execItem.NewRelativeSubPath).Trim("\"c)
                Dim oldPrefix As String = oldFullRel & "\"

                For i As Integer = 0 To rows.Count - 1
                    Dim r As LedgerRow = rows(i)
                    Dim curRel As String = If(r.RelativePath, "").Trim().Trim("\"c)
                    If String.IsNullOrEmpty(curRel) Then Continue For

                    If String.Equals(curRel, oldFullRel, StringComparison.OrdinalIgnoreCase) Then
                        r.RelativePath = newFullRel
                        r.FolderName = Path.GetFileName(newFullRel)
                        r.UpdatedAt = nowStr
                        updatedRowIndices.Add(i)
                    ElseIf curRel.StartsWith(oldPrefix, StringComparison.OrdinalIgnoreCase) Then
                        Dim nextRel As String = newFullRel & curRel.Substring(oldFullRel.Length)
                        r.RelativePath = nextRel
                        r.FolderName = Path.GetFileName(nextRel)
                        r.UpdatedAt = nowStr
                        updatedRowIndices.Add(i)
                    End If
                Next
            Next

            If updatedRowIndices.Count > 0 Then
                ExcelLedgerService.WriteRows(cfg.ExcelPath, rows)
            End If
            Return updatedRowIndices.Count
        End Function

        ''' <summary>
        ''' サブ・フォルダ・相対・Pathsについて対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectSubFolderRelativePaths(baseDateDir As String,
                                                         relParent As String,
                                                         relSet As HashSet(Of String),
                                                         orderedList As List(Of String))
            Dim curDir As String = If(String.IsNullOrEmpty(relParent), baseDateDir, Path.Combine(baseDateDir, relParent))
            If Not Directory.Exists(curDir) Then Return
            Try
                For Each subDir In Directory.GetDirectories(curDir)
                    Dim leaf As String = Path.GetFileName(subDir)
                    If String.IsNullOrWhiteSpace(leaf) OrElse leaf.StartsWith(".") Then Continue For
                    Dim nextRel As String = If(String.IsNullOrEmpty(relParent), leaf, Path.Combine(relParent, leaf))
                    If Not relSet.Contains(nextRel) Then
                        relSet.Add(nextRel)
                        orderedList.Add(nextRel)
                    End If
                    CollectSubFolderRelativePaths(baseDateDir, nextRel, relSet, orderedList)
                Next
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' 写真・写真情報・Across・各ルートフォルダについてデータを読み取る（写真情報.txt を操作）。
        ''' </summary>
        Private Shared Function ReadPhotoInfoAcrossRoots(relSub As String,
                                                         importDateDir As String,
                                                         rawDateDir As String,
                                                         devDateDir As String) As PhotoInfoDocument
            Dim candidates As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(devDateDir) Then candidates.Add(Path.Combine(devDateDir, relSub))
            If Not String.IsNullOrWhiteSpace(importDateDir) Then candidates.Add(Path.Combine(importDateDir, relSub))
            If Not String.IsNullOrWhiteSpace(rawDateDir) Then candidates.Add(Path.Combine(rawDateDir, relSub))

            For Each dirPath In candidates
                If Not Directory.Exists(dirPath) Then Continue For
                Dim infoTxt As String = Path.Combine(dirPath, "写真情報.txt")
                If File.Exists(infoTxt) Then
                    Try
                        Return PhotoInfoService.Read(dirPath, infoTxt)
                    Catch
                    End Try
                End If
            Next
            Return Nothing
        End Function

        ''' <summary>
        ''' Direct・撮影シーン・Across・各ルートフォルダについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadDirectSceneAcrossRoots(relSub As String,
                                                           importDateDir As String,
                                                           rawDateDir As String,
                                                           devDateDir As String) As SceneDocument
            Dim candidates As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(devDateDir) Then candidates.Add(Path.Combine(devDateDir, relSub))
            If Not String.IsNullOrWhiteSpace(importDateDir) Then candidates.Add(Path.Combine(importDateDir, relSub))
            If Not String.IsNullOrWhiteSpace(rawDateDir) Then candidates.Add(Path.Combine(rawDateDir, relSub))

            For Each dirPath In candidates
                If Not Directory.Exists(dirPath) Then Continue For
                Dim scFile As String = Path.Combine(dirPath, SceneService.SceneFileName)
                If File.Exists(scFile) Then
                    Try
                        Dim parsed As SceneDocument = SceneService.ReadFile(scFile)
                        If parsed IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(parsed.EventName) Then
                            Return parsed
                        End If
                    Catch
                    End Try
                End If
            Next
            Return Nothing
        End Function
    End Class

End Namespace
