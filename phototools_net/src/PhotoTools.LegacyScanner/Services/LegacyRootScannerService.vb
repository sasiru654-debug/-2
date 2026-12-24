Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LegacyRootScannerService.vb
'   アーカイブや過去保存ルート配下の撮影日・被写体フォルダ構造を再帰スキャンし、解析対象レコードを収集するスキャナーサービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports Microsoft.Data.Sqlite
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services
Imports PhotoTools.LegacyScanner.Models

Namespace Services

    ''' <summary>
    ''' ルート・Scan・Descriptor（RootScanDescriptor）を表すクラス。
    ''' </summary>
    Public Class RootScanDescriptor
        Public Property Label As String = ""
        Public Property RootPath As String = ""
        Public Property Kind As String = "" ' "Import", "Dev", "Raw"
        Public Property StageName As String = "Working" ' "Working", "Completed", "Archive"
    End Class

    ''' <summary>
    ''' 取込後・現像後・RAW およびアーカイブ先の全8ルートを横断スキャンし、
    ''' 非写真ファイルの全抽出とスマホ画面・名刺・スケッチブック写真のオフライン解析を統合実行します。
    ''' </summary>
    Public NotInheritable Class LegacyRootScannerService
        ''' <summary>
        ''' 静的ユーティリティクラス LegacyRootScannerService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly SystemNoiseFiles As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "desktop.ini", "thumbs.db", ".ds_store"
        }

        ''' <summary>
        ''' 対象・各ルートフォルダについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Public Shared Function BuildTargetRoots(cfg As AppConfig, opt As ScanOptionsConfig) As List(Of RootScanDescriptor)
            Dim list As New List(Of RootScanDescriptor)()
            If cfg Is Nothing OrElse opt Is Nothing Then Return list

            Dim addIfEnabled = Sub(enabled As Boolean, label As String, pathStr As String, kind As String, stage As String)
                                   If Not enabled OrElse String.IsNullOrWhiteSpace(pathStr) Then Return
                                   Dim norm As String = ConfigService.NormalizeDirPath(pathStr)
                                   If String.IsNullOrWhiteSpace(norm) OrElse Not Directory.Exists(norm) Then Return
                                   If list.Any(Function(r) String.Equals(r.RootPath, norm, StringComparison.OrdinalIgnoreCase)) Then Return
                                   list.Add(New RootScanDescriptor() With {
                                       .Label = label,
                                       .RootPath = norm,
                                       .Kind = kind,
                                       .StageName = stage
                                   })
                               End Sub

            addIfEnabled(opt.IncludeImportRoot1, "取込後1", cfg.ImportRoot1, "Import", "Completed")
            addIfEnabled(opt.IncludeImportRoot2, "取込後2(作業用)", cfg.ImportRoot2, "Import", "Working")
            addIfEnabled(opt.IncludeImportArchiveRoot, "取込後アーカイブ", cfg.ImportArchiveRoot, "Import", "Archive")
            addIfEnabled(opt.IncludeDevelopedRoot, "現像後", cfg.DevelopedRoot, "Dev", "Completed")
            addIfEnabled(opt.IncludeDevelopedArchiveRoot, "現像後アーカイブ", cfg.DevelopedArchiveRoot, "Dev", "Archive")
            addIfEnabled(opt.IncludeRawSaveRoot, "RAW保存先1", cfg.RawSaveRoot, "Raw", "Completed")
            addIfEnabled(opt.IncludeRawSaveRoot2, "RAW保存先2(作業用)", cfg.RawSaveRoot2, "Raw", "Working")
            addIfEnabled(opt.IncludeRawArchiveRoot, "RAWアーカイブ", cfg.RawArchiveRoot, "Raw", "Archive")
            Return list
        End Function

        ''' <summary>
        ''' 既存・SQLite DB・フォルダ・Snapshotについて読み込み、画面または内部状態へ反映する（SQLite DB へアクセス・写真情報.txt を操作）。
        ''' </summary>
        Public Shared Function LoadExistingDbFolderSnapshot(cfg As AppConfig) As Dictionary(Of String, Tuple(Of List(Of String), List(Of String)))
            Dim map As New Dictionary(Of String, Tuple(Of List(Of String), List(Of String)))(StringComparer.OrdinalIgnoreCase)
            If cfg Is Nothing Then Return map

            Try
                SqliteDbService.EnsureDatabaseReady(cfg)
                Using conn As SqliteConnection = SqliteDbService.OpenConnection(cfg, readOnlyMode:=True)
                    Using cmd As SqliteCommand = conn.CreateCommand()
                        cmd.CommandText =
                            "SELECT f.folder_key, COALESCE(NULLIF(fp.x_handle_snapshot, ''), m.x_handle, ''), COALESCE(NULLIF(fp.name_snapshot, ''), m.display_name, '') " &
                            "FROM folders f " &
                            "LEFT JOIN folder_persons fp ON fp.folder_id = f.id " &
                            "LEFT JOIN models m ON m.id = fp.model_id;"
                        Using r As SqliteDataReader = cmd.ExecuteReader()
                            While r.Read()
                                Dim fk As String = SqliteDbService.NormalizeFolderKey(SqliteDbService.ReadStr(r, 0))
                                If String.IsNullOrWhiteSpace(fk) Then Continue While
                                Dim xh As String = PhotoInfoService.NormalizeXAccount(SqliteDbService.ReadStr(r, 1))
                                Dim nm As String = SqliteDbService.ReadStr(r, 2).Trim()

                                Dim entry As Tuple(Of List(Of String), List(Of String)) = Nothing
                                If Not map.TryGetValue(fk, entry) Then
                                    entry = Tuple.Create(New List(Of String)(), New List(Of String)())
                                    map(fk) = entry
                                End If
                                If Not String.IsNullOrWhiteSpace(xh) AndAlso Not entry.Item1.Contains(xh, StringComparer.OrdinalIgnoreCase) Then
                                    entry.Item1.Add(xh)
                                End If
                                If Not String.IsNullOrWhiteSpace(nm) AndAlso Not entry.Item2.Contains(nm, StringComparer.OrdinalIgnoreCase) Then
                                    entry.Item2.Add(nm)
                                End If
                            End While
                        End Using
                    End Using
                End Using
            Catch ex As Exception
                AppLogger.WriteError("LegacyRootScannerService", ex, "LoadExistingDbFolderSnapshot")
            End Try
            Return map
        End Function

        ''' <summary>
        ''' Scanについて非同期で処理を実行する（写真情報.txt を操作）。
        ''' </summary>
        Public Shared Async Function RunScanAsync(cfg As AppConfig,
                                                  session As LegacyScanSession,
                                                  progress As IProgress(Of ScanProgressInfo),
                                                  logAction As Action(Of String),
                                                  ct As CancellationToken) As Task
            LegacySessionService.NormalizeSessionCollections(session)
            Dim opt As ScanOptionsConfig = session.Options
            Dim roots As List(Of RootScanDescriptor) = BuildTargetRoots(cfg, opt)
            Dim prog As New ScanProgressInfo()

            If roots.Count = 0 Then
                If logAction IsNot Nothing Then logAction("対象となる実在ルートフォルダがありません。設定画面のパスまたは対象チェックを確認してください。")
                Return
            End If

            session.TotalRunCount += 1
            Dim dbSnapshot As Dictionary(Of String, Tuple(Of List(Of String), List(Of String))) = LoadExistingDbFolderSnapshot(cfg)
            Dim localModels As List(Of DbModelRecord) = SafeLoadModels(cfg)

            If logAction IsNot Nothing Then
                logAction(String.Format("スキャン開始 (第{0}回): 対象ルート={1}件 / 既存DBフォルダ={2}件 / 深度={3}",
                                        session.TotalRunCount, roots.Count, dbSnapshot.Count, opt.ScanDepth.ToString()))
            End If

            ' 1. 全8ルート配下のディレクトリを列挙して論理フォルダ単位にグルーピング
            prog.PhaseLabel = "フォルダ構造を走査中..."
            ReportProgress(progress, prog)

            Dim dirItems As New List(Of Tuple(Of RootScanDescriptor, String, String, String))() ' (root, fullDir, folderKey, shootDate)
            For Each rootDesc In roots
                ct.ThrowIfCancellationRequested()
                CollectLogicalDirectories(rootDesc, opt, dirItems, ct)
            Next

            prog.TotalCount = dirItems.Count
            If logAction IsNot Nothing Then
                logAction(String.Format("走査対象フォルダ数: {0} フォルダ", dirItems.Count))
            End If

            ' 既存セッションの高速ルックアップ辞書
            Dim nonPhotoMap As New Dictionary(Of String, NonPhotoFileRecord)(StringComparer.OrdinalIgnoreCase)
            For Each nf In session.NonPhotoFiles
                If Not String.IsNullOrWhiteSpace(nf.FullPath) Then nonPhotoMap(nf.FullPath) = nf
            Next
            Dim candImgMap As New Dictionary(Of String, CandidateImageRecord)(StringComparer.OrdinalIgnoreCase)
            For Each ci In session.CandidateImages
                If Not String.IsNullOrWhiteSpace(ci.FullPath) Then candImgMap(ci.FullPath) = ci
            Next

            Dim idx As Integer = 0
            For Each item In dirItems
                ct.ThrowIfCancellationRequested()
                idx += 1
                Dim rootDesc As RootScanDescriptor = item.Item1
                Dim fullDir As String = item.Item2
                Dim folderKey As String = item.Item3
                Dim shootDate As String = item.Item4

                Dim finding As FolderFindingRecord = LegacySessionService.FindOrCreateFolderFinding(session, folderKey)
                AttachPhysicalFolderToFinding(finding, rootDesc, fullDir, shootDate)
                AttachExistingDbSnapshot(finding, dbSnapshot)

                ' 既に反映済または除外済、あるいは「未解決のみ」指定時はスキップ判定
                If opt.OnlyUnresolvedFolders AndAlso (finding.Status = LegacyFindingStatus.Applied OrElse finding.Status = LegacyFindingStatus.Excluded OrElse finding.Status = LegacyFindingStatus.AutoReady) Then
                    Continue For
                End If
                If opt.OnlyMissingDbAccounts AndAlso finding.ExistingDbAccounts.Count > 0 Then
                    Continue For
                End If

                prog.PhaseLabel = String.Format("解析中 ({0}/{1}) [{2}]", idx, dirItems.Count, rootDesc.Label)
                prog.CurrentPath = fullDir
                prog.ProcessedCount = idx
                prog.FoundNonPhotoCount = session.NonPhotoFiles.Count
                prog.FoundCandidateImageCount = session.CandidateImages.Count
                prog.FoundAccountFolderCount = session.FolderFindings.Where(Function(f) f.Candidates.Count > 0).Count()
                prog.UnreadableImageCount = session.CandidateImages.Where(Function(c) Not c.IsReadableSuccess AndAlso Not c.IsExcluded).Count()
                ReportProgress(progress, prog)

                ' A) フォルダ名自体からアカウント抽出
                Dim leafName As String = Path.GetFileName(fullDir.TrimEnd("\"c))
                Dim dirNameExtract As TextExtractionResult = XAccountTextExtractor.ExtractFromNameString(leafName)
                For Each h In dirNameExtract.ExtractedHandles
                    If Not LegacySessionService.IsHandleIgnored(session, h) Then
                        AddFindingCandidate(finding, h, dirNameExtract.EstimatedName, "フォルダ名", fullDir, 90, leafName, localModels, session)
                    End If
                Next

                ' B) フォルダ直下のファイルを写真系と非写真系に分類
                Dim files As String() = SafeGetFiles(fullDir)
                Dim photoFiles As New List(Of String)()

                For Each fPath In files
                    ct.ThrowIfCancellationRequested()
                    Dim fName As String = Path.GetFileName(fPath)
                    If SystemNoiseFiles.Contains(fName) Then Continue For

                    Dim ext As String = Path.GetExtension(fPath)
                    Dim isPhoto As Boolean = cfg.IsImageExtension(ext) OrElse cfg.IsRawExtension(ext)
                    If isPhoto Then
                        photoFiles.Add(fPath)
                        Continue For
                    End If

                    ' 写真情報.txt を非写真ファイル一覧に含めるか制御（既定は除外、scene.txtはメモ抽出用に確認可能）
                    If Not opt.IncludePhotoInfoTxtInNonPhoto AndAlso String.Equals(fName, PhotoInfoService.PhotoInfoFileName, StringComparison.OrdinalIgnoreCase) Then
                        Continue For
                    End If

                    ' 非写真ファイルは全件抽出してリスト化！
                    Dim nfRec As NonPhotoFileRecord = Nothing
                    If Not nonPhotoMap.TryGetValue(fPath, nfRec) Then
                        nfRec = New NonPhotoFileRecord() With {
                            .FullPath = fPath,
                            .FileName = fName,
                            .Extension = ext.ToLowerInvariant(),
                            .RootLabel = rootDesc.Label,
                            .FolderKey = folderKey
                        }
                        session.NonPhotoFiles.Add(nfRec)
                        nonPhotoMap(fPath) = nfRec
                    End If

                    If LegacySessionService.IsNonPhotoIgnored(session, fPath) Then
                        nfRec.IsExcluded = True
                        nfRec.Status = NonPhotoFileStatus.Excluded
                        Continue For
                    End If

                    Try
                        Dim fi As New FileInfo(fPath)
                        nfRec.FileSizeBytes = fi.Length
                        nfRec.LastWriteTimeIso = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
                    Catch
                    End Try

                    nfRec.IsTextReadable = XAccountTextExtractor.IsTextReadableExtension(ext) OrElse String.Equals(ext, ".lnk", StringComparison.OrdinalIgnoreCase)
                    Dim extracted As TextExtractionResult = XAccountTextExtractor.ExtractFromFile(fPath)
                    Dim filteredHandles As List(Of String) = extracted.ExtractedHandles.Where(Function(h) Not LegacySessionService.IsHandleIgnored(session, h)).ToList()
                    nfRec.ExtractedHandles = filteredHandles
                    nfRec.EstimatedName = extracted.EstimatedName
                    nfRec.ContentSnippet = extracted.Snippet

                    If filteredHandles.Count > 0 Then
                        If nfRec.Status <> NonPhotoFileStatus.Applied Then
                            nfRec.Status = NonPhotoFileStatus.AccountExtracted
                        End If
                        For Each h In filteredHandles
                            AddFindingCandidate(finding, h, extracted.EstimatedName, "非写真ファイル(" & ext.ToLowerInvariant() & ")", fPath, 95, extracted.Snippet, localModels, session)
                        Next
                    Else
                        ' テキスト系だがアカウント未検出、あるいはPDF/Office等の未知の非写真ファイル → 要判断として残す
                        If nfRec.Status <> NonPhotoFileStatus.Excluded AndAlso nfRec.Status <> NonPhotoFileStatus.Applied Then
                            nfRec.Status = If(Not nfRec.IsTextReadable OrElse Not String.IsNullOrWhiteSpace(nfRec.ContentSnippet), NonPhotoFileStatus.NeedsDecision, NonPhotoFileStatus.NoAccount)
                            If String.IsNullOrWhiteSpace(nfRec.DecisionNote) Then
                                nfRec.DecisionNote = If(nfRec.IsTextReadable,
                                                        "アカウント形式(@ID/URL)が自動抽出できませんでした。内容を確認してください。",
                                                        "非テキスト形式のファイルです。必要に応じて開いて確認してください。")
                            End If
                        End If
                    End If
                Next

                ' C) 画像スキャン（スマホ画面・名刺・スケッチブック推定＋QR＋Windows OCR）
                If opt.ScanImagesEnabled AndAlso photoFiles.Count > 0 Then
                    photoFiles.Sort(StringComparer.OrdinalIgnoreCase)
                    Dim targetPhotos As List(Of String) = SelectPhotosForScanDepth(photoFiles, opt, cfg)
                    Dim scoreThreshold As Integer = ComputeScoreThreshold(opt.ImageSensitivity)

                    For Each imgPath In targetPhotos
                        ct.ThrowIfCancellationRequested()
                        If LegacySessionService.IsImageIgnored(session, imgPath) Then Continue For

                        Dim existingImg As CandidateImageRecord = Nothing
                        candImgMap.TryGetValue(imgPath, existingImg)
                        ' 既に読取成功または手動入力済みなら再処理スキップ（徹底モード時は未読取のみ再トライ）
                        If existingImg IsNot Nothing AndAlso (existingImg.IsExcluded OrElse existingImg.IsReadableSuccess OrElse Not String.IsNullOrWhiteSpace(existingImg.ManualHandle)) Then
                            Continue For
                        End If

                        Dim cls As ImageClassificationResult = OfflineImageAnalyzerService.ClassifyImageCandidate(imgPath, cfg)
                        Dim isCandidate As Boolean = (cls.Kind = CandidatePhotoKind.QrCode) OrElse (cls.Score >= scoreThreshold) OrElse (opt.ScanDepth = ScanDepthMode.Thorough AndAlso cls.Score >= Math.Max(20, scoreThreshold - 20))
                        If Not isCandidate Then Continue For

                        Dim rec As CandidateImageRecord = existingImg
                        If rec Is Nothing Then
                            rec = New CandidateImageRecord() With {
                                .FullPath = imgPath,
                                .FileName = Path.GetFileName(imgPath),
                                .RootLabel = rootDesc.Label,
                                .FolderKey = folderKey
                            }
                            session.CandidateImages.Add(rec)
                            candImgMap(imgPath) = rec
                        End If

                        rec.Kind = cls.Kind
                        rec.HeuristicScore = cls.Score
                        rec.ScoreBreakdown = cls.Breakdown
                        rec.HasExifCamera = cls.HasExifCamera

                        Dim chosenPreset As OcrPresetKind = ChooseBestPresetForImage(cls.Kind, opt)
                        Dim ocrRes As ImageAnalysisResult = Await OfflineImageAnalyzerService.AnalyzeImageAsync(imgPath, cfg, chosenPreset, ct)
                        For Each tp In ocrRes.TriedPresets
                            If Not rec.TriedPresets.Contains(tp) Then rec.TriedPresets.Add(tp)
                        Next
                        If Not String.IsNullOrWhiteSpace(ocrRes.QrText) Then rec.QrText = ocrRes.QrText
                        If Not String.IsNullOrWhiteSpace(ocrRes.RawOcrText) Then rec.RawOcrText = ocrRes.RawOcrText
                        If Not String.IsNullOrWhiteSpace(ocrRes.EstimatedName) Then rec.EstimatedName = ocrRes.EstimatedName

                        Dim validHandles As List(Of String) = ocrRes.ExtractedHandles.Where(Function(h) Not LegacySessionService.IsHandleIgnored(session, h)).ToList()
                        rec.ExtractedHandles = validHandles
                        rec.IsReadableSuccess = (validHandles.Count > 0)

                        If rec.IsReadableSuccess Then
                            Dim srcLabel As String = "写真(" & GetPhotoKindLabel(rec.Kind) & ")"
                            Dim conf As Integer = If(Not String.IsNullOrWhiteSpace(rec.QrText), 98, 82)
                            For Each h In validHandles
                                AddFindingCandidate(finding, h, rec.EstimatedName, srcLabel, imgPath, conf, XAccountTextExtractor.TruncateSnippet(rec.RawOcrText, 160), localModels, session)
                            Next
                        Else
                            If String.IsNullOrWhiteSpace(rec.Note) Then
                                rec.Note = If(Not ocrRes.OcrAvailable,
                                              "Windows OCR未導入のため文字認識スキップ（目視入力可能）",
                                              "候補画像ですが @ID を自動抽出できませんでした（再OCRまたは目視入力）")
                            End If
                        End If
                    Next
                End If

                finding.LastScannedAtIso = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                finding.LastScanPassCount += 1
            Next

            ' 全フォルダの状態・要判断フラグを再評価
            RecalculateAllFolderStatuses(session)

            ' セッション自動保存
            LegacySessionService.Save(cfg, session)

            prog.PhaseLabel = "スキャン完了"
            prog.ProcessedCount = prog.TotalCount
            prog.FoundNonPhotoCount = session.NonPhotoFiles.Count
            prog.FoundCandidateImageCount = session.CandidateImages.Count
            prog.FoundAccountFolderCount = session.FolderFindings.Where(Function(f) f.Candidates.Count > 0).Count()
            prog.UnreadableImageCount = session.CandidateImages.Where(Function(c) Not c.IsReadableSuccess AndAlso Not c.IsExcluded).Count()
            ReportProgress(progress, prog)

            If logAction IsNot Nothing Then
                logAction(String.Format("スキャン完了: フォルダ統合={0}件 / アカウント発見フォルダ={1}件 / 非写真ファイル={2}件 / 候補画像={3}件 (内 読取不可={4}件)",
                                        session.FolderFindings.Count,
                                        prog.FoundAccountFolderCount,
                                        prog.FoundNonPhotoCount,
                                        prog.FoundCandidateImageCount,
                                        prog.UnreadableImageCount))
            End If
        End Function

        ''' <summary>
        ''' Recalculate・全体・フォルダ・Statusesに関する処理を実行する。
        ''' </summary>
        Public Shared Sub RecalculateAllFolderStatuses(session As LegacyScanSession)
            If session Is Nothing Then Return
            LegacySessionService.NormalizeSessionCollections(session)

            Dim unreadableByFolder As Dictionary(Of String, Integer) = session.CandidateImages.
                Where(Function(c) Not c.IsExcluded AndAlso Not c.IsReadableSuccess AndAlso String.IsNullOrWhiteSpace(c.ManualHandle)).
                GroupBy(Function(c) c.FolderKey, StringComparer.OrdinalIgnoreCase).
                ToDictionary(Function(g) g.Key, Function(g) g.Count(), StringComparer.OrdinalIgnoreCase)

            Dim nonPhotoByFolder As Dictionary(Of String, Integer) = session.NonPhotoFiles.
                Where(Function(n) Not n.IsExcluded).
                GroupBy(Function(n) n.FolderKey, StringComparer.OrdinalIgnoreCase).
                ToDictionary(Function(g) g.Key, Function(g) g.Count(), StringComparer.OrdinalIgnoreCase)

            For Each f In session.FolderFindings
                Dim unreadCnt As Integer = 0
                unreadableByFolder.TryGetValue(f.FolderKey, unreadCnt)
                f.UnreadableImageCount = unreadCnt

                Dim npCnt As Integer = 0
                nonPhotoByFolder.TryGetValue(f.FolderKey, npCnt)
                f.NonPhotoFileCount = npCnt

                If f.Status = LegacyFindingStatus.Applied OrElse f.Status = LegacyFindingStatus.Excluded Then
                    Continue For
                End If

                Dim activeCands As List(Of DetectedAccountCandidate) = f.Candidates.Where(Function(c) c.Selected AndAlso Not LegacySessionService.IsHandleIgnored(session, c.Handle)).ToList()
                If activeCands.Count = 0 Then
                    If unreadCnt > 0 Then
                        f.Status = LegacyFindingStatus.UnreadableOnly
                        f.DecisionKind = DecisionPromptKind.UnreadableImage
                        f.DecisionReason = String.Format("スマホ画面・名刺・スケッチブック候補が {0}枚 ありますが自動読取できませんでした。", unreadCnt)
                    Else
                        f.Status = LegacyFindingStatus.Pending
                        f.DecisionKind = DecisionPromptKind.None
                        f.DecisionReason = ""
                    End If
                    Continue For
                End If

                ' 既存DBアカウントとの照合
                Dim existingSet As New HashSet(Of String)(f.ExistingDbAccounts, StringComparer.OrdinalIgnoreCase)
                Dim activeHandleSet As New HashSet(Of String)(activeCands.Select(Function(c) c.Handle), StringComparer.OrdinalIgnoreCase)
                Dim hasNewDiff As Boolean = activeCands.Any(Function(c) Not existingSet.Contains(c.Handle))
                Dim hasMissingExisting As Boolean = existingSet.Any(Function(ex) Not activeHandleSet.Contains(ex))

                ' 既存DBに登録されているIDが今回検出セットに含まれない（完全不一致／アカウント変更の可能性）のみ競合確認とする
                If existingSet.Count > 0 AndAlso hasNewDiff AndAlso hasMissingExisting AndAlso String.IsNullOrWhiteSpace(f.DecisionResolutionNote) Then
                    f.Status = LegacyFindingStatus.NeedsDecision
                    f.DecisionKind = DecisionPromptKind.DbConflict
                    f.DecisionReason = String.Format("既存DB({0})と異なるアカウント({1})が検出されました。複数人として追記・上書き・旧ID紐付けを選択してください。",
                                                     String.Join(", ", f.ExistingDbAccounts),
                                                     String.Join(", ", activeCands.Select(Function(c) c.Handle)))
                    Continue For
                End If

                ' オンライン名前取得に失敗している場合
                Dim failedName As DetectedAccountCandidate = activeCands.FirstOrDefault(Function(c) c.OnlineLookupState = OnlineNameLookupState.NotFoundOrSuspended AndAlso String.IsNullOrWhiteSpace(c.EffectiveDisplayName()))
                If failedName IsNot Nothing AndAlso String.IsNullOrWhiteSpace(f.DecisionResolutionNote) Then
                    f.Status = LegacyFindingStatus.NeedsDecision
                    f.DecisionKind = DecisionPromptKind.OnlineNameFailed
                    f.DecisionReason = String.Format("{0} のオンライン表示名を取得できませんでした（アカウント変更・凍結の可能性）。名前を手動確認してください。", failedName.Handle)
                    Continue For
                End If

                ' 複数アカウント検出時は被写体プロパティと同様に「複数人」として自動確定（AutoReady）
                Dim mergedPersonCount As Integer = activeHandleSet.Union(existingSet, StringComparer.OrdinalIgnoreCase).Count()
                f.Status = LegacyFindingStatus.AutoReady
                f.DecisionKind = DecisionPromptKind.None

                If Not String.IsNullOrWhiteSpace(f.DecisionResolutionNote) Then
                    f.DecisionReason = f.DecisionResolutionNote
                ElseIf existingSet.Count > 0 AndAlso Not hasNewDiff Then
                    f.DecisionReason = If(activeCands.Count > 1,
                                          String.Format("複数人 ({0}名) — 既存DB登録済みアカウントと一致", activeCands.Count),
                                          "既存DB登録済みのアカウントと一致")
                ElseIf existingSet.Count > 0 AndAlso hasNewDiff Then
                    f.DecisionReason = If(unreadCnt > 0,
                                          String.Format("複数人 (計{0}名) として既存DBへ追記準備OK（別途 読取不可画像 {1}枚あり）", mergedPersonCount, unreadCnt),
                                          String.Format("複数人 (計{0}名) として既存DBへ追記準備OK", mergedPersonCount))
                ElseIf activeCands.Count > 1 Then
                    f.DecisionReason = If(unreadCnt > 0,
                                          String.Format("複数人 ({0}名) としてDB・写真情報.txtへ反映準備OK（別途 読取不可画像 {1}枚あり）", activeCands.Count, unreadCnt),
                                          String.Format("複数人 ({0}名) としてDB・写真情報.txtへ反映準備OK", activeCands.Count))
                Else
                    f.DecisionReason = If(unreadCnt > 0, String.Format("反映候補（別途 読取不可画像 {0}枚あり）", unreadCnt), "DB反映準備OK")
                End If
            Next
        End Sub

        ''' <summary>
        ''' 写真・Kind・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetPhotoKindLabel(kind As CandidatePhotoKind) As String
            Select Case kind
                Case CandidatePhotoKind.QrCode : Return "QRコード"
                Case CandidatePhotoKind.SmartphoneScreen : Return "スマホ画面候補"
                Case CandidatePhotoKind.BusinessCard : Return "名刺候補"
                Case CandidatePhotoKind.Sketchbook : Return "スケッチブック候補"
                Case Else : Return "その他候補"
            End Select
        End Function

        ''' <summary>
        ''' Logical・Directoriesについて対象データを収集する（SQLite DB へアクセス）。
        ''' </summary>
        Private Shared Sub CollectLogicalDirectories(rootDesc As RootScanDescriptor,
                                                     opt As ScanOptionsConfig,
                                                     results As List(Of Tuple(Of RootScanDescriptor, String, String, String)),
                                                     ct As CancellationToken)
            Dim dateDirs As New List(Of Tuple(Of String, String))() ' (dateDirPath, dateKey)
            Dim queue As New Queue(Of Tuple(Of String, Integer))()
            queue.Enqueue(Tuple.Create(rootDesc.RootPath, 0))

            While queue.Count > 0
                ct.ThrowIfCancellationRequested()
                Dim cur = queue.Dequeue()
                Dim curPath As String = cur.Item1
                Dim depth As Integer = cur.Item2
                If depth > 3 Then Continue While

                For Each subDir In SafeGetDirectories(curPath)
                    Dim leaf As String = Path.GetFileName(subDir)
                    If String.IsNullOrWhiteSpace(leaf) OrElse leaf.StartsWith(".") OrElse leaf.StartsWith("$") Then Continue For
                    Dim dt As DateTime? = ConfigService.ResolveDateFromFolderName(leaf)
                    If dt.HasValue Then
                        Dim dk As String = dt.Value.ToString("yyyy_MM_dd")
                        If IsWithinDateFilter(dk, opt.DateFromFilter, opt.DateToFilter) Then
                            dateDirs.Add(Tuple.Create(subDir, dk))
                        End If
                    ElseIf depth < 2 Then
                        ' 年フォルダ (2023) や 期フォルダ (2023_Q1) を掘り下げる
                        queue.Enqueue(Tuple.Create(subDir, depth + 1))
                    End If
                Next
            End While

            ' 各日付フォルダ配下（直下＋子＋孫フォルダ）を論理FolderKeyへ展開
            For Each dd In dateDirs
                ct.ThrowIfCancellationRequested()
                Dim dateDirPath As String = dd.Item1
                Dim dk As String = dd.Item2

                ' 日付直下にファイルがある場合のみ日付直下も登録
                If SafeGetFiles(dateDirPath).Length > 0 Then
                    results.Add(Tuple.Create(rootDesc, dateDirPath, SqliteDbService.NormalizeFolderKey(dk), dk))
                End If

                Dim subQueue As New Queue(Of Tuple(Of String, String, Integer))()
                subQueue.Enqueue(Tuple.Create(dateDirPath, dk, 0))
                While subQueue.Count > 0
                    ct.ThrowIfCancellationRequested()
                    Dim s = subQueue.Dequeue()
                    If s.Item3 >= 3 Then Continue While
                    For Each childDir In SafeGetDirectories(s.Item1)
                        Dim childLeaf As String = Path.GetFileName(childDir)
                        If String.IsNullOrWhiteSpace(childLeaf) OrElse childLeaf.StartsWith(".") Then Continue For
                        Dim relKey As String = SqliteDbService.NormalizeFolderKey(s.Item2 & "\" & childLeaf)
                        results.Add(Tuple.Create(rootDesc, childDir, relKey, dk))
                        subQueue.Enqueue(Tuple.Create(childDir, relKey, s.Item3 + 1))
                    Next
                End While
            Next
        End Sub

        ''' <summary>
        ''' Within・撮影日・フィルタが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsWithinDateFilter(dateKey As String, fromStr As String, toStr As String) As Boolean
            Dim normKey As String = dateKey.Replace("-", "_").Replace("/", "_")
            If Not String.IsNullOrWhiteSpace(fromStr) Then
                Dim normFrom As String = fromStr.Trim().Replace("-", "_").Replace("/", "_")
                If String.Compare(normKey, normFrom, StringComparison.OrdinalIgnoreCase) < 0 Then Return False
            End If
            If Not String.IsNullOrWhiteSpace(toStr) Then
                Dim normTo As String = toStr.Trim().Replace("-", "_").Replace("/", "_")
                If String.Compare(normKey, normTo, StringComparison.OrdinalIgnoreCase) > 0 Then Return False
            End If
            Return True
        End Function

        ''' <summary>
        ''' Photos・Scan・Depthについて項目を選択状態にする。
        ''' </summary>
        Private Shared Function SelectPhotosForScanDepth(photoFiles As List(Of String), opt As ScanOptionsConfig, cfg As AppConfig) As List(Of String)
            If opt.ScanDepth <> ScanDepthMode.Fast Then
                Return photoFiles
            End If

            ' 高速モード: 各フォルダの先頭・末尾N枚 ＋ PNG/小さめファイル（スマホスクショはPNGや小容量JPEGが多い）
            Dim n As Integer = Math.Max(2, opt.FastEdgePhotoCount)
            If photoFiles.Count <= n * 2 Then Return photoFiles

            Dim picked As New List(Of String)()
            Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For i As Integer = 0 To Math.Min(n - 1, photoFiles.Count - 1)
                If seen.Add(photoFiles(i)) Then picked.Add(photoFiles(i))
            Next
            For i As Integer = Math.Max(0, photoFiles.Count - n) To photoFiles.Count - 1
                If seen.Add(photoFiles(i)) Then picked.Add(photoFiles(i))
            Next
            For Each p In photoFiles
                If seen.Contains(p) Then Continue For
                Dim ext As String = Path.GetExtension(p)
                If String.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) Then
                    If seen.Add(p) Then picked.Add(p)
                Else
                    Try
                        Dim fi As New FileInfo(p)
                        If fi.Length > 0 AndAlso fi.Length <= 1500000 AndAlso Not cfg.IsRawExtension(ext) Then
                            If seen.Add(p) Then picked.Add(p)
                        End If
                    Catch
                    End Try
                End If
            Next
            Return picked
        End Function

        ''' <summary>
        ''' スコア・Thresholdについて計算値を算出する。
        ''' </summary>
        Private Shared Function ComputeScoreThreshold(sensitivity As Integer) As Integer
            ' Sensitivity 0 (厳格=閾値75) 〜 100 (広め=閾値25)
            Dim clamped As Integer = Math.Max(0, Math.Min(100, sensitivity))
            Return 75 - CInt(Math.Round(clamped * 0.5))
        End Function

        ''' <summary>
        ''' Choose・Best・プリセット・画像に関する処理を実行する。
        ''' </summary>
        Private Shared Function ChooseBestPresetForImage(kind As CandidatePhotoKind, opt As ScanOptionsConfig) As OcrPresetKind
            If opt.ScanDepth = ScanDepthMode.Thorough Then Return OcrPresetKind.ExhaustiveAll
            If opt.DefaultOcrPreset <> OcrPresetKind.Standard Then Return opt.DefaultOcrPreset
            Select Case kind
                Case CandidatePhotoKind.BusinessCard : Return OcrPresetKind.BusinessCardUpscale
                Case CandidatePhotoKind.Sketchbook : Return OcrPresetKind.SketchbookHighContrast
                Case Else : Return OcrPresetKind.Standard
            End Select
        End Function

        ''' <summary>
        ''' Physical・フォルダ・検出レコードについてハンドラや補助機能をフォームへ接続する。
        ''' </summary>
        Private Shared Sub AttachPhysicalFolderToFinding(finding As FolderFindingRecord,
                                                         rootDesc As RootScanDescriptor,
                                                         fullDir As String,
                                                         shootDate As String)
            If String.IsNullOrWhiteSpace(finding.ShootDate) Then finding.ShootDate = shootDate
            If String.IsNullOrWhiteSpace(finding.FolderLeafName) Then finding.FolderLeafName = Path.GetFileName(fullDir.TrimEnd("\"c))
            If Not finding.AllMatchedFolders.Contains(fullDir, StringComparer.OrdinalIgnoreCase) Then
                finding.AllMatchedFolders.Add(fullDir)
            End If

            Select Case rootDesc.Kind
                Case "Dev"
                    If String.IsNullOrWhiteSpace(finding.DevFolder) Then
                        finding.DevFolder = fullDir
                        finding.DevBaseRoot = rootDesc.RootPath
                        finding.StageName = rootDesc.StageName
                    End If
                Case "Import"
                    If String.IsNullOrWhiteSpace(finding.ImportFolder) Then
                        finding.ImportFolder = fullDir
                        finding.ImportBaseRoot = rootDesc.RootPath
                        If String.IsNullOrWhiteSpace(finding.DevFolder) Then finding.StageName = rootDesc.StageName
                    End If
                Case "Raw"
                    If String.IsNullOrWhiteSpace(finding.RawFolder) Then
                        finding.RawFolder = fullDir
                        finding.RawBaseRoot = rootDesc.RootPath
                        If String.IsNullOrWhiteSpace(finding.DevFolder) AndAlso String.IsNullOrWhiteSpace(finding.ImportFolder) Then
                            finding.StageName = rootDesc.StageName
                        End If
                    End If
            End Select
        End Sub

        ''' <summary>
        ''' 既存・SQLite DB・Snapshotについてハンドラや補助機能をフォームへ接続する。
        ''' </summary>
        Private Shared Sub AttachExistingDbSnapshot(finding As FolderFindingRecord,
                                                    dbSnapshot As Dictionary(Of String, Tuple(Of List(Of String), List(Of String))))
            Dim snap As Tuple(Of List(Of String), List(Of String)) = Nothing
            If dbSnapshot.TryGetValue(finding.FolderKey, snap) Then
                finding.ExistingDbAccounts = New List(Of String)(snap.Item1)
                finding.ExistingDbNames = New List(Of String)(snap.Item2)
            End If
        End Sub

        ''' <summary>
        ''' 検出レコード・候補について項目を追加する。
        ''' </summary>
        Private Shared Sub AddFindingCandidate(finding As FolderFindingRecord,
                                               handle As String,
                                               estimatedName As String,
                                               sourceKind As String,
                                               sourcePath As String,
                                               confidence As Integer,
                                               snippet As String,
                                               localModels As List(Of DbModelRecord),
                                               session As LegacyScanSession)
            Dim normHandle As String = XAccountTextExtractor.NormalizeStrictHandle(handle)
            If String.IsNullOrWhiteSpace(normHandle) Then Return

            Dim localName As String = FindLocalModelName(normHandle, localModels)
            Dim cachedName As String = ""
            Dim lookupState As OnlineNameLookupState = If(Not String.IsNullOrWhiteSpace(localName), OnlineNameLookupState.FromLocalDb, OnlineNameLookupState.NotFetched)
            Dim statusNote As String = If(Not String.IsNullOrWhiteSpace(localName), "既存DBモデル一致", "")

            Dim cached As OnlineProfileCacheEntry = Nothing
            If session.OnlineProfileCache.TryGetValue(normHandle, cached) AndAlso cached IsNot Nothing Then
                cachedName = cached.DisplayName
                lookupState = cached.State
                statusNote = cached.DetailMessage
            End If

            Dim effName As String = If(Not String.IsNullOrWhiteSpace(cachedName), cachedName, If(Not String.IsNullOrWhiteSpace(localName), localName, If(estimatedName, "").Trim()))
            Dim cand As New DetectedAccountCandidate() With {
                .Handle = normHandle,
                .DisplayName = effName,
                .LocalDbName = localName,
                .OnlineLookupState = lookupState,
                .OnlineStatusNote = statusNote,
                .SourceKind = sourceKind,
                .SourcePath = sourcePath,
                .Confidence = confidence,
                .Selected = True,
                .RawSnippet = If(snippet, "")
            }
            LegacySessionService.UpsertCandidateOnFolder(finding, cand)
        End Sub

        ''' <summary>
        ''' 安全・Load・モデル一覧に関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeLoadModels(cfg As AppConfig) As List(Of DbModelRecord)
            Try
                Return ModelRepository.GetAllModels(cfg)
            Catch
                Return New List(Of DbModelRecord)()
            End Try
        End Function

        ''' <summary>
        ''' ローカル・モデル（被写体）・名称が条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindLocalModelName(normHandle As String, models As List(Of DbModelRecord)) As String
            If models Is Nothing OrElse String.IsNullOrWhiteSpace(normHandle) Then Return ""
            For Each m In models
                If String.Equals(m.XHandle, normHandle, StringComparison.OrdinalIgnoreCase) Then
                    Return m.DisplayName
                End If
                If Not String.IsNullOrWhiteSpace(m.AliasesSummary) AndAlso m.AliasesSummary.IndexOf(normHandle, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    Return m.DisplayName
                End If
            Next
            Return ""
        End Function

        ''' <summary>
        ''' 安全・Get・Directoriesに関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetDirectories(dirPath As String) As String()
            Try
                Return Directory.GetDirectories(dirPath)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function

        ''' <summary>
        ''' 安全・Get・ファイル群に関する処理を実行する。
        ''' </summary>
        Private Shared Function SafeGetFiles(dirPath As String) As String()
            Try
                Return Directory.GetFiles(dirPath)
            Catch
                Return Array.Empty(Of String)()
            End Try
        End Function

        ''' <summary>
        ''' 進捗について進捗状況や結果を通知・報告する。
        ''' </summary>
        Private Shared Sub ReportProgress(progress As IProgress(Of ScanProgressInfo), info As ScanProgressInfo)
            If progress Is Nothing Then Return
            progress.Report(New ScanProgressInfo() With {
                .PhaseLabel = info.PhaseLabel,
                .CurrentPath = info.CurrentPath,
                .ProcessedCount = info.ProcessedCount,
                .TotalCount = info.TotalCount,
                .FoundNonPhotoCount = info.FoundNonPhotoCount,
                .FoundCandidateImageCount = info.FoundCandidateImageCount,
                .FoundAccountFolderCount = info.FoundAccountFolderCount,
                .UnreadableImageCount = info.UnreadableImageCount
            })
        End Sub

    End Class

End Namespace
