Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LegacySessionService.vb
'   長時間の過去フォルダ解析作業を中断・再開できるよう、セッション状態 JSON の読込・保存・エクスポートを行う永続化サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.Encodings.Web
Imports System.Text.Json
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.LegacyScanner.Models

Namespace Services

    ''' <summary>
    ''' 長時間の過去フォルダ解析作業を中断・再開できるよう、セッション状態 JSON の読込・保存・エクスポートを行う永続化サービス。
    ''' </summary>
    Public NotInheritable Class LegacySessionService
        ''' <summary>
        ''' 静的ユーティリティクラス LegacySessionService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Const SessionFileName As String = "legacy_account_scan_session.json"

        Private Shared ReadOnly _jsonOpts As New JsonSerializerOptions() With {
            .WriteIndented = True,
            .PropertyNameCaseInsensitive = True,
            .Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }

        Private Shared ReadOnly DefaultNoiseHandles As String() = {
            "@gmail", "@yahoo", "@icloud", "@outlook", "@hotmail", "@live",
            "@docomo", "@ezweb", "@softbank", "@au", "@nifty", "@ocn",
            "@example", "@test", "@sample", "@twitter", "@x", "@instagram",
            "@canon", "@nikon", "@sony", "@fujifilm", "@lumix", "@adobe"
        }

        ''' <summary>
        ''' セッション・パスについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetSessionPath(cfg As AppConfig) As String
            Dim dataDir As String = If(cfg IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cfg.DataDir), cfg.DataDir, "D:\PhotoTools\data")
            Return Path.Combine(dataDir, SessionFileName)
        End Function

        ''' <summary>
        ''' 読み込み、画面または内部状態へ反映する（エラー時はログ記録）。
        ''' </summary>
        Public Shared Function Load(cfg As AppConfig) As LegacyScanSession
            Dim pathStr As String = GetSessionPath(cfg)
            Dim session As LegacyScanSession = Nothing
            If File.Exists(pathStr) Then
                Try
                    Dim json As String = File.ReadAllText(pathStr, Encoding.UTF8)
                    If Not String.IsNullOrWhiteSpace(json) Then
                        session = JsonSerializer.Deserialize(Of LegacyScanSession)(json, _jsonOpts)
                    End If
                Catch ex As Exception
                    AppLogger.WriteError("LegacySessionService", ex, "Load")
                End Try
            End If

            If session Is Nothing Then
                session = New LegacyScanSession()
            End If

            NormalizeSessionCollections(session)
            Return session
        End Function

        ''' <summary>
        ''' 現在の内容を保存する。
        ''' </summary>
        Public Shared Sub Save(cfg As AppConfig, session As LegacyScanSession)
            If session Is Nothing Then Return
            NormalizeSessionCollections(session)
            session.UpdatedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

            Dim pathStr As String = GetSessionPath(cfg)
            Dim dir As String = Path.GetDirectoryName(pathStr)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If

            Dim tmpPath As String = pathStr & ".tmp_" & Guid.NewGuid().ToString("N")
            Dim json As String = JsonSerializer.Serialize(session, _jsonOpts)
            File.WriteAllText(tmpPath, json, New UTF8Encoding(False))
            If File.Exists(pathStr) Then
                File.Delete(pathStr)
            End If
            File.Move(tmpPath, pathStr)
        End Sub

        ''' <summary>
        ''' セッション・Collectionsについて表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Sub NormalizeSessionCollections(session As LegacyScanSession)
            If session.Options Is Nothing Then session.Options = New ScanOptionsConfig()
            If session.FolderFindings Is Nothing Then session.FolderFindings = New List(Of FolderFindingRecord)()
            If session.NonPhotoFiles Is Nothing Then session.NonPhotoFiles = New List(Of NonPhotoFileRecord)()
            If session.CandidateImages Is Nothing Then session.CandidateImages = New List(Of CandidateImageRecord)()
            If session.IgnoreRules Is Nothing Then session.IgnoreRules = New LegacyIgnoreRules()
            If session.IgnoreRules.IgnoredImagePaths Is Nothing Then session.IgnoreRules.IgnoredImagePaths = New List(Of String)()
            If session.IgnoreRules.IgnoredNonPhotoPaths Is Nothing Then session.IgnoreRules.IgnoredNonPhotoPaths = New List(Of String)()
            If session.IgnoreRules.IgnoredHandles Is Nothing Then session.IgnoreRules.IgnoredHandles = New List(Of String)()
            If session.IgnoreRules.IgnoredFileNames Is Nothing Then session.IgnoreRules.IgnoredFileNames = New List(Of String)()

            Dim fixedCache As New Dictionary(Of String, OnlineProfileCacheEntry)(StringComparer.OrdinalIgnoreCase)
            If session.OnlineProfileCache IsNot Nothing Then
                For Each kv In session.OnlineProfileCache
                    If Not String.IsNullOrWhiteSpace(kv.Key) AndAlso kv.Value IsNot Nothing Then
                        fixedCache(kv.Key.Trim()) = kv.Value
                    End If
                Next
            End If
            session.OnlineProfileCache = fixedCache

            ' 既定ノイズハンドルが空なら初期シード
            If session.IgnoreRules.IgnoredHandles.Count = 0 Then
                session.IgnoreRules.IgnoredHandles.AddRange(DefaultNoiseHandles)
            End If
        End Sub

        ''' <summary>
        ''' ハンドル・Ignoredが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsHandleIgnored(session As LegacyScanSession, handle As String) As Boolean
            If session Is Nothing OrElse session.IgnoreRules Is Nothing OrElse String.IsNullOrWhiteSpace(handle) Then Return False
            Dim norm As String = handle.Trim()
            If Not norm.StartsWith("@") Then norm = "@" & norm
            Return session.IgnoreRules.IgnoredHandles.Any(Function(h) String.Equals(h, norm, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' Ignored・ハンドルについて項目を追加する。
        ''' </summary>
        Public Shared Sub AddIgnoredHandle(session As LegacyScanSession, handle As String)
            If session Is Nothing OrElse String.IsNullOrWhiteSpace(handle) Then Return
            NormalizeSessionCollections(session)
            Dim norm As String = handle.Trim()
            If Not norm.StartsWith("@") Then norm = "@" & norm
            If Not session.IgnoreRules.IgnoredHandles.Any(Function(h) String.Equals(h, norm, StringComparison.OrdinalIgnoreCase)) Then
                session.IgnoreRules.IgnoredHandles.Add(norm)
            End If
        End Sub

        ''' <summary>
        ''' 画像・Ignoredが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsImageIgnored(session As LegacyScanSession, fullPath As String) As Boolean
            If session Is Nothing OrElse session.IgnoreRules Is Nothing OrElse String.IsNullOrWhiteSpace(fullPath) Then Return False
            Return session.IgnoreRules.IgnoredImagePaths.Any(Function(p) String.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' Ignored・画像について項目を追加する。
        ''' </summary>
        Public Shared Sub AddIgnoredImage(session As LegacyScanSession, fullPath As String)
            If session Is Nothing OrElse String.IsNullOrWhiteSpace(fullPath) Then Return
            NormalizeSessionCollections(session)
            If Not session.IgnoreRules.IgnoredImagePaths.Any(Function(p) String.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase)) Then
                session.IgnoreRules.IgnoredImagePaths.Add(fullPath)
            End If
        End Sub

        ''' <summary>
        ''' Non・写真・Ignoredが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsNonPhotoIgnored(session As LegacyScanSession, fullPath As String) As Boolean
            If session Is Nothing OrElse session.IgnoreRules Is Nothing OrElse String.IsNullOrWhiteSpace(fullPath) Then Return False
            Return session.IgnoreRules.IgnoredNonPhotoPaths.Any(Function(p) String.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' Ignored・Non・写真について項目を追加する。
        ''' </summary>
        Public Shared Sub AddIgnoredNonPhoto(session As LegacyScanSession, fullPath As String)
            If session Is Nothing OrElse String.IsNullOrWhiteSpace(fullPath) Then Return
            NormalizeSessionCollections(session)
            If Not session.IgnoreRules.IgnoredNonPhotoPaths.Any(Function(p) String.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase)) Then
                session.IgnoreRules.IgnoredNonPhotoPaths.Add(fullPath)
            End If
        End Sub

        ''' <summary>
        ''' Create・フォルダ・検出レコードが条件に一致する項目を検索して取得する。
        ''' </summary>
        Public Shared Function FindOrCreateFolderFinding(session As LegacyScanSession, folderKey As String) As FolderFindingRecord
            NormalizeSessionCollections(session)
            Dim existing As FolderFindingRecord = session.FolderFindings.FirstOrDefault(Function(f) String.Equals(f.FolderKey, folderKey, StringComparison.OrdinalIgnoreCase))
            If existing IsNot Nothing Then Return existing

            Dim created As New FolderFindingRecord() With {
                .FolderKey = folderKey
            }
            session.FolderFindings.Add(created)
            Return created
        End Function

        ''' <summary>
        ''' Upsert・候補・フォルダに関する処理を実行する。
        ''' </summary>
        Public Shared Sub UpsertCandidateOnFolder(finding As FolderFindingRecord, candidate As DetectedAccountCandidate)
            If finding Is Nothing OrElse candidate Is Nothing OrElse String.IsNullOrWhiteSpace(candidate.Handle) Then Return
            If finding.Candidates Is Nothing Then finding.Candidates = New List(Of DetectedAccountCandidate)()

            Dim existing As DetectedAccountCandidate = finding.Candidates.FirstOrDefault(
                Function(c) String.Equals(c.Handle, candidate.Handle, StringComparison.OrdinalIgnoreCase))

            If existing Is Nothing Then
                finding.Candidates.Add(candidate)
            Else
                If candidate.Confidence > existing.Confidence Then
                    existing.Confidence = candidate.Confidence
                    If Not String.IsNullOrWhiteSpace(candidate.SourceKind) Then existing.SourceKind = candidate.SourceKind
                    If Not String.IsNullOrWhiteSpace(candidate.SourcePath) Then existing.SourcePath = candidate.SourcePath
                End If
                If String.IsNullOrWhiteSpace(existing.DisplayName) AndAlso Not String.IsNullOrWhiteSpace(candidate.DisplayName) Then
                    existing.DisplayName = candidate.DisplayName
                End If
                If String.IsNullOrWhiteSpace(existing.LocalDbName) AndAlso Not String.IsNullOrWhiteSpace(candidate.LocalDbName) Then
                    existing.LocalDbName = candidate.LocalDbName
                End If
                If String.IsNullOrWhiteSpace(existing.RawSnippet) AndAlso Not String.IsNullOrWhiteSpace(candidate.RawSnippet) Then
                    existing.RawSnippet = candidate.RawSnippet
                End If
            End If
        End Sub

        ''' <summary>
        ''' CSV・レポートについてデータを外部形式へ出力・エクスポートする。
        ''' </summary>
        Public Shared Function ExportCsvReport(session As LegacyScanSession, outputPath As String) As Integer
            If session Is Nothing OrElse String.IsNullOrWhiteSpace(outputPath) Then Return 0
            Dim sb As New StringBuilder()
            sb.AppendLine("FolderKey,ShootDate,Status,DecisionKind,ExistingDbAccounts,DetectedHandles,ResolvedNames,UnreadableImages,NonPhotoFiles,DecisionReason")
            Dim count As Integer = 0
            For Each f In session.FolderFindings.OrderBy(Function(x) x.FolderKey, StringComparer.OrdinalIgnoreCase)
                Dim handlesText As String = String.Join(" / ", f.Candidates.Select(Function(c) c.Handle))
                Dim names As String = String.Join(" / ", f.Candidates.Select(Function(c) c.EffectiveDisplayName()).Where(Function(n) Not String.IsNullOrWhiteSpace(n)))
                Dim dbAcc As String = String.Join(" / ", f.ExistingDbAccounts)
                sb.AppendLine(String.Join(",", New String() {
                    EscapeCsv(f.FolderKey),
                    EscapeCsv(f.ShootDate),
                    EscapeCsv(f.Status.ToString()),
                    EscapeCsv(f.DecisionKind.ToString()),
                    EscapeCsv(dbAcc),
                    EscapeCsv(handlesText),
                    EscapeCsv(names),
                    f.UnreadableImageCount.ToString(),
                    f.NonPhotoFileCount.ToString(),
                    EscapeCsv(f.DecisionReason)
                }))
                count += 1
            Next
            File.WriteAllText(outputPath, sb.ToString(), New UTF8Encoding(True))
            Return count
        End Function

        ''' <summary>
        ''' CSVについて特殊文字をエスケープする。
        ''' </summary>
        Private Shared Function EscapeCsv(val As String) As String
            Dim s As String = If(val, "")
            If s.Contains(","c) OrElse s.Contains(""""c) OrElse s.Contains(ControlChars.Cr) OrElse s.Contains(ControlChars.Lf) Then
                Return """" & s.Replace("""", """""") & """"
            End If
            Return s
        End Function

    End Class

End Namespace
