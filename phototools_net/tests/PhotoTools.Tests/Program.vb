Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Public Module Program

    Private _passed As Integer = 0
    Private _failed As Integer = 0

    Public Function Main(args As String()) As Integer
        Console.OutputEncoding = Encoding.UTF8
        Console.WriteLine("============================================================")
        Console.WriteLine(" PhotoTools.Net 自動検証テストランナー（サンドボックス実行 / 全24項目）")
        Console.WriteLine("============================================================")

        Dim sandbox As String = Path.Combine(Path.GetTempPath(), "PhotoToolsNet_Test_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sandbox)

        Try
            RunTest("1. ConfigService: settings.ini 読み書き＆アーカイブ期分け", Sub() TestConfigService(sandbox))
            RunTest("2. PhotoInfoService: 【項目】形式・X正規化・明示的未送付保護", Sub() TestPhotoInfoService(sandbox))
            RunTest("3. SceneService: 日付直下(A)／子フォルダ直下(B)の2階層継承", Sub() TestSceneService(sandbox))
            RunTest("4. CanonNameNormalizer & WorkflowSteps: Step1〜Step4 & Step5ガード", Sub() TestWorkflowSteps(sandbox))
            RunTest("5. ExcelLedgerService: 22列OpenXML・HYPERLINK・読取専用推奨・閲覧用コピー", Sub() TestExcelLedgerWriteRead(sandbox))
            RunTest("6. ExcelLedgerService: 全8ルート横断補完・リンク切れ修復・オフライン保護", Sub() TestExcelBackfillAndHeal(sandbox))
            RunTest("7. MegaService: URL末尾括弧除外＆リモートパス最優先解決", Sub() TestMegaService(sandbox))
            RunTest("8. MessageTemplateService: 複数フォルダ・統一リンク見出し・連番/併用自動整形", Sub() TestMessageTemplates(sandbox))
            RunTest("9. DpapiHelper: CurrentUser 暗号化／復号ラウンドトリップ", Sub() TestDpapiRoundTrip())
            RunTest("10. InstallStateService / XHistoryService / 同一モデル関連フォルダ横断検索", Sub() TestClickOnceXHistoryAndRelatedFolders(sandbox))
            RunTest("11. GigaFileService: 自動ZIP命名（1名・複数人・scene補完・空欄省略）", Sub() TestGigaFileAutoZipNaming(sandbox))
            RunTest("12. SingleFileInstallerService: D:\PhotoTools共存・自動アップデート・設定/data/旧PS保護・不要ファイル整理", Sub() TestSingleFileInstaller(sandbox))
            RunTest("13. SampleImageService: 現像後優先・取込元切替・非ロックサムネイル生成", Sub() TestSampleImageDualSourcesAndThumbnails(sandbox))
            RunTest("14. FolderRenameService: 日付除外・サニタイズ/文字数制限・孫→子一括3ルート＆台帳連動", Sub() TestFolderRenameService(sandbox))
            RunTest("15. AppLogger & ConfigService: PS互換3種ログ出力・コピー整形・30日自動クリーンアップ・保持日数保存", Sub() TestAppLoggerAndRetention(sandbox))
            RunTest("16. WorkflowStepsService: Step4 固定現像出力先移動・非画像/サブフォルダ除外・上書き制御・同一パスガード・2段パイプライン", Sub() TestStep4OutputFolderMoveAndPipeline(sandbox))
            RunTest("17. LuminarNeoLauncherService & ConfigService: Step3 RAW優先/取込元フォールバック・EXE解決・クリップボード・設定往復", Sub() TestLuminarNeoLauncherAndConfigRoundTrip(sandbox))
            RunTest("18. FolderInfoTipService: desktop.ini(UTF-16 LE BOM)生成・既存設定保護・保存連動・一括反映・ZIP除外・移動安全削除", Sub() TestFolderInfoTipServiceAndSafety(sandbox))
            RunTest("19. ResidentMode & ResidentBackgroundHost: [Resident]設定往復・自動起動コマンド・InstallState・バックグラウンド実行/障害隔離", Sub() TestResidentModeAndBackgroundHost(sandbox))
            RunTest("20. FolderPairService.EnumerateSameDayFolders: Dev/Import統合・自然順・子孫階層・除外ガード・状態ラベル", Sub() TestSameDayFolderNavigation(sandbox))
            RunTest("21. SqliteDbService & SqliteBackupService: 全7テーブル初期化・WAL・1日1回/7世代整理・整合性検証付き復元", Sub() TestSqliteFoundationBackupAndRestore(sandbox))
            RunTest("22. DbMigrationService & HybridSyncService & FolderCountCache: 非破壊移行・オフライン保護・保留同期・定型文DB・枚数集計", Sub() TestSqliteMigrationHybridSyncAndTemplates(sandbox))
            RunTest("23. ModelRepository & DeliveryLogRepository: 名寄せ統合・旧名/旧ID横断検索・過去履歴・送付ログ自動記録・リネーム追従", Sub() TestModelAliasMergeCrossSearchAndDeliveryLogs(sandbox))
            RunTest("24. MasterStageService: アーカイブ移動の進捗報告（残りファイル数・容量・対象ルート）＆安全中断", Sub() TestArchiveMoveProgressAndSafeCancel(sandbox))
        Finally
            Try
                If Directory.Exists(sandbox) Then Directory.Delete(sandbox, True)
            Catch
            End Try
        End Try

        Console.WriteLine("------------------------------------------------------------")
        Console.WriteLine(String.Format("結果: PASS={0}, FAIL={1}", _passed, _failed))
        Console.WriteLine("============================================================")
        Return If(_failed = 0, 0, 1)
    End Function

    Private Sub RunTest(name As String, testAction As Action)
        Try
            testAction()
            _passed += 1
            Console.WriteLine("[PASS] " & name)
        Catch ex As Exception
            _failed += 1
            Console.WriteLine("[FAIL] " & name & " -> " & ex.Message)
        End Try
    End Sub

    Private Sub AssertTrue(condition As Boolean, message As String)
        If Not condition Then Throw New InvalidOperationException(message)
    End Sub

    Private Sub AssertEqual(expected As String, actual As String, label As String)
        If Not String.Equals(expected, actual, StringComparison.Ordinal) Then
            Throw New InvalidOperationException(String.Format("{0}: expected='{1}', actual='{2}'", label, expected, actual))
        End If
    End Sub

    Private Sub AssertEqual(expected As Integer, actual As Integer, label As String)
        If expected <> actual Then
            Throw New InvalidOperationException(String.Format("{0}: expected={1}, actual={2}", label, expected, actual))
        End If
    End Sub

    Private Function CreateSandboxConfig(sandbox As String, subName As String) As AppConfig
        Dim root As String = Path.Combine(sandbox, subName)
        Directory.CreateDirectory(root)
        Dim cfg As New AppConfig() With {
            .RootDir = root,
            .IniPath = Path.Combine(root, "settings.ini"),
            .ImportRoot1 = Path.Combine(root, "Import1"),
            .ImportRoot2 = Path.Combine(root, "Import2"),
            .RawSaveRoot = Path.Combine(root, "Raw1"),
            .RawSaveRoot2 = Path.Combine(root, "Raw2"),
            .DevelopedRoot = Path.Combine(root, "Dev"),
            .RawArchiveRoot = Path.Combine(root, "RawArchive"),
            .DevelopedArchiveRoot = Path.Combine(root, "DevArchive"),
            .ImportArchiveRoot = Path.Combine(root, "ImportArchive"),
            .DataDir = Path.Combine(root, "data"),
            .ExcelPath = Path.Combine(root, "Dev", "写真管理一覧.xlsx"),
            .MegaRemoteRoot = "/写真1/現像後"
        }
        Directory.CreateDirectory(cfg.ImportRoot1)
        Directory.CreateDirectory(cfg.ImportRoot2)
        Directory.CreateDirectory(cfg.RawSaveRoot)
        Directory.CreateDirectory(cfg.RawSaveRoot2)
        Directory.CreateDirectory(cfg.DevelopedRoot)
        Directory.CreateDirectory(cfg.RawArchiveRoot)
        Directory.CreateDirectory(cfg.DevelopedArchiveRoot)
        Directory.CreateDirectory(cfg.ImportArchiveRoot)
        Directory.CreateDirectory(cfg.DataDir)
        Return cfg
    End Function

    Private Sub TestConfigService(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "cfg_test")
        ConfigService.Save(cfg)
        AssertTrue(File.Exists(cfg.IniPath), "settings.ini が生成されていません")

        Dim loaded As AppConfig = ConfigService.Load(cfg.IniPath)
        AssertEqual(cfg.DevelopedRoot, loaded.DevelopedRoot, "DevelopedRoot")
        AssertEqual("2026年\2期", ConfigService.GetArchiveSubPathForDate(New DateTime(2026, 5, 10), loaded), "ArchiveSubPath")
    End Sub

    Private Sub TestPhotoInfoService(sandbox As String)
        Dim dir As String = Path.Combine(sandbox, "pi_test", "2026_05_01", "01_test")
        Directory.CreateDirectory(dir)
        Dim filePath As String = Path.Combine(dir, PhotoInfoService.PhotoInfoFileName)

        Dim legacyText As String =
            "【撮影区分】イベント" & ControlChars.CrLf &
            "【撮影日】2026_05_01" & ControlChars.CrLf &
            "【イベント名】テストフェス" & ControlChars.CrLf &
            "【データ送付状況】未送付" & ControlChars.CrLf &
            "【MEGAリンク】https://mega.nz/folder/AbCdEf#12345" & ControlChars.CrLf &
            "----------------------------------------" & ControlChars.CrLf &
            "【名前】テストモデル@sample_id" & ControlChars.CrLf &
            "【衣装・キャラ】制服" & ControlChars.CrLf &
            "【X】https://x.com/sample_id" & ControlChars.CrLf

        EncodingHelper.WriteAllTextUtf8BomCrlf(filePath, legacyText)
        Dim doc As PhotoInfoDocument = PhotoInfoService.Read(dir)

        AssertEqual("未送付", doc.SentStatus, "明示的未送付の保護")
        AssertTrue(Not doc.IsSent, "IsSent=False を維持すること")
        AssertEqual("テストモデル", doc.Persons(0).Name, "モデル名@以降トリム")
        AssertEqual("@sample_id", doc.Persons(0).XAccount, "Xアカウント正規化")
        AssertEqual("https://x.com/sample_id", doc.Persons(0).XUrl, "X_URL自動補完")
    End Sub

    Private Sub TestSceneService(sandbox As String)
        Dim dateDir As String = Path.Combine(sandbox, "scene_test", "2026_06_01")
        Dim childDir As String = Path.Combine(dateDir, "01_model")
        Dim deepDir As String = Path.Combine(childDir, "sub_inner")
        Directory.CreateDirectory(deepDir)

        SceneService.WriteFile(dateDir, New SceneDocument() With {.Category = "イベント", .EventName = "親イベント"})
        Dim resolvedFromDate As SceneDocument = SceneService.ResolveForFolder(deepDir)
        AssertEqual("親イベント", resolvedFromDate.EventName, "日付直下(A)継承")

        SceneService.WriteFile(childDir, New SceneDocument() With {.Category = "スタジオ", .EventName = "子スタジオ", .CostumeOrChar = "白ドレス"})
        Dim resolvedFromChild As SceneDocument = SceneService.ResolveForFolder(deepDir)
        AssertEqual("子スタジオ", resolvedFromChild.EventName, "子フォルダ直下(B)優先継承")
        AssertEqual("白ドレス", resolvedFromChild.CostumeOrChar, "衣装継承")
    End Sub

    Private Sub TestWorkflowSteps(sandbox As String)
        AssertEqual("IMG_2650", CanonNameNormalizer.GetCoreImageName("IMG_2650_1.JPG"), "Canon 8文字正規化")
        AssertEqual("IMG_2650", CanonNameNormalizer.GetCoreImageName("IMG_2650.CR3"), "Canon RAW正規化")

        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "wf_test")
        Dim dateKey As String = "2026_07_10"
        Dim impDate As String = Path.Combine(cfg.ImportRoot2, dateKey)
        Dim rawDate As String = Path.Combine(cfg.RawSaveRoot2, dateKey)
        Dim devDate As String = Path.Combine(cfg.DevelopedRoot, dateKey)

        Dim created As List(Of String) = WorkflowStepsService.ExecuteStep1CreateFolders(impDate, 2)
        AssertTrue(created.Count = 2, "Step1 で2フォルダ作成")

        File.WriteAllText(Path.Combine(impDate, "01", "IMG_2650.CR3"), "dummy raw")
        File.WriteAllText(Path.Combine(impDate, "01", "IMG_2650.JPG"), "dummy cam jpg")

        Dim step2Res As Tuple(Of Integer, Integer) = WorkflowStepsService.ExecuteStep2DistributeRawAndCloneStructure(impDate, rawDate, devDate, cfg)
        AssertTrue(step2Res.Item1 = 1, "Step2 RAW移動数=1")
        AssertTrue(File.Exists(Path.Combine(rawDate, "01", "IMG_2650.CR3")), "RAWが01へ移動")

        File.WriteAllText(Path.Combine(devDate, "IMG_2650_1.JPG"), "dummy dev jpg")
        File.WriteAllText(Path.Combine(devDate, "写真情報.txt"), "meta")
        Dim cache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim step3Res As Step3SweepResult = WorkflowStepsService.ExecuteStep3SweepOnce(devDate, rawDate, cfg, False, cache)
        AssertTrue(step3Res.MovedCount = 1, "Step3 現像JPG振分=1")
        AssertTrue(File.Exists(Path.Combine(devDate, "01", "IMG_2650_1.JPG")), "現像JPGが01へ移動")
        AssertTrue(File.Exists(Path.Combine(devDate, "写真情報.txt")), "メタTXTは移動対象外")

        Dim cmpRows As List(Of Step4CompareRow) = WorkflowStepsService.ExecuteStep4Compare(impDate, devDate, cfg)
        AssertTrue(cmpRows.Count = 1, "Step4 Canon 8文字一致=1")

        ' 非重複フォルダ(02)および読み取り専用重複ファイルの検証
        Directory.CreateDirectory(Path.Combine(devDate, "02"))
        File.WriteAllText(Path.Combine(devDate, "02", "IMG_9297.jpg"), "dev only")
        Dim impDupPath As String = cmpRows(0).ImportFullPath
        File.SetAttributes(impDupPath, FileAttributes.ReadOnly)

        Dim treeCmp As Step4CompareTreeResult = WorkflowStepsService.ExecuteStep4FolderTreeCompare(impDate, devDate, cfg)
        AssertTrue(treeCmp.Groups.Count = 2, "Step4 ツリー比較: 2フォルダ(重複あり+重複なし)を検出")
        AssertTrue(treeCmp.TotalDevCount = 2 AndAlso treeCmp.TotalDuplicateCount = 1, "Step4 ツリー比較: 全体集計が一致")
        Dim delRes As Step4DeleteResult = WorkflowStepsService.DeleteStep4Files(New String() {impDupPath})
        AssertTrue(delRes.DeletedCount = 1 AndAlso delRes.FailedCount = 0 AndAlso Not File.Exists(impDupPath), "Step4 読み取り専用属性の重複ファイル削除成功")
        Dim treeAfter As Step4CompareTreeResult = WorkflowStepsService.ExecuteStep4FolderTreeCompare(impDate, devDate, cfg)
        AssertTrue(treeAfter.TotalDuplicateCount = 0 AndAlso treeAfter.TotalDevCount = 2, "Step4 削除後の再比較で重複0・現像済み2維持")

        Dim blocked As Boolean = False
        Try
            WorkflowStepsService.ExecuteStep5AdvanceStage(dateKey, PhotoStage.Archive, impDate, rawDate, devDate, cfg)
        Catch ex As InvalidOperationException
            blocked = True
        End Try
        AssertTrue(blocked, "Step5 既アーカイブ二重移動ブロック")
    End Sub

    Private Sub TestExcelLedgerWriteRead(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "excel_test")
        Dim rows As New List(Of LedgerRow)() From {
            New LedgerRow() With {
                .ShootDate = "2026_05_01",
                .Category = "イベント",
                .EventName = "テスト撮影",
                .CostumeOrChar = "オリジナル衣装",
                .ModelName = "モデルA",
                .XAccount = "@model_a",
                .XUrl = "https://x.com/model_a",
                .SentStatus = "未送付",
                .MegaLink = "https://mega.nz/folder/test#key",
                .RelativePath = "2026_05_01\01_model_a",
                .FolderName = "01_model_a",
                .ImportBaseFolder = cfg.ImportRoot1,
                .DevBaseFolder = cfg.DevelopedRoot,
                .RawBaseFolder = cfg.RawSaveRoot,
                .PersonIndex = "1",
                .UpdatedAt = "2026/05/01 12:00:00"
            }
        }

        Dim viewerOk As Boolean = ExcelLedgerService.WriteRows(cfg.ExcelPath, rows)
        AssertTrue(File.Exists(cfg.ExcelPath), "Excel台帳ファイル生成")
        AssertTrue(viewerOk, "閲覧用コピー自動出力成功")
        AssertTrue(File.Exists(ExcelLedgerService.GetViewerCopyPath(cfg.ExcelPath)), "閲覧用コピー実在確認")

        ' OpenXML内部の readOnlyRecommended と HYPERLINK数式を直接検証
        Using zip As ZipArchive = ZipFile.OpenRead(cfg.ExcelPath)
            Using srWb As New StreamReader(zip.GetEntry("xl/workbook.xml").Open(), Encoding.UTF8)
                Dim wbXml As String = srWb.ReadToEnd()
                AssertTrue(wbXml.Contains("readOnlyRecommended=""1"""), "workbook.xml に readOnlyRecommended=""1"" が設定されていること")
            End Using
            Using srWs As New StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml").Open(), Encoding.UTF8)
                Dim wsXml As String = srWs.ReadToEnd()
                AssertTrue(wsXml.Contains("HYPERLINK("), "sheet1.xml に HYPERLINK 数式列が含まれること")
            End Using
        End Using

        Dim readBack As List(Of LedgerRow) = ExcelLedgerService.ReadRows(cfg.ExcelPath, cfg)
        AssertTrue(readBack.Count = 1, "読込行数=1")
        AssertEqual("モデルA", readBack(0).ModelName, "ModelName 読込一致")
        AssertEqual(cfg.DevelopedRoot, readBack(0).DevBaseFolder, "DevBaseFolder 読込一致")

        ' 台帳ツリービューア末端行のフォルダ名解決（子・孫・日付直下・FolderName補完・空フォールバック）
        AssertEqual("01_model_a", ExcelLedgerService.ResolveTreeFolderLabel(readBack(0), "2026_05_01"), "子フォルダ名が解決されること")
        AssertEqual("01_model_a\衣装2", ExcelLedgerService.ResolveTreeFolderLabel(New LedgerRow() With {.RelativePath = "2026\2026_05_01\01_model_a\衣装2", .FolderName = "衣装2"}, "2026_05_01"), "孫フォルダは子\孫形式で解決されること")
        AssertEqual("2026_05_01", ExcelLedgerService.ResolveTreeFolderLabel(New LedgerRow() With {.RelativePath = "2026\2026_05_01", .FolderName = "2026_05_01"}, "2026/05/01"), "日付直下フォルダ時は日付フォルダ名が返ること")
        AssertEqual("03_fallback", ExcelLedgerService.ResolveTreeFolderLabel(New LedgerRow() With {.RelativePath = "", .FolderName = "03_fallback"}, "2026/05/01"), "RelativePath空時はFolderNameが使われること")
        AssertEqual("2026/05/01", ExcelLedgerService.ResolveTreeFolderLabel(New LedgerRow() With {.RelativePath = "", .FolderName = ""}, "2026/05/01"), "両方空時はフォールバック日付が返ること")
    End Sub

    Private Sub TestExcelBackfillAndHeal(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "backfill_test")
        Dim relUnDev As String = "2026_08_01\01_raw_only"
        Dim relHeal As String = "2026_08_02\02_moved"

        ' 未現像（RAWのみ）フォルダを作成
        Directory.CreateDirectory(Path.Combine(cfg.RawSaveRoot, relUnDev))
        ' 移動後の実在フォルダを作成
        Directory.CreateDirectory(Path.Combine(cfg.DevelopedArchiveRoot, "2026年\3期", relHeal))

        ' 既存行（リンク切れ DevBaseFolder + オフラインZドライブの ImportBaseFolder）を台帳に用意
        ExcelLedgerService.WriteRows(cfg.ExcelPath, New List(Of LedgerRow)() From {
            New LedgerRow() With {
                .ShootDate = "2026_08_02",
                .ModelName = "既存モデル",
                .RelativePath = relHeal,
                .FolderName = "02_moved",
                .ImportBaseFolder = "Z:\OfflineDrive\eos",
                .DevBaseFolder = Path.Combine(cfg.DevelopedRoot), ' 実在しない旧パス
                .RawBaseFolder = "",
                .PersonIndex = "1"
            }
        })

        Dim res As BackfillHealResult = ExcelLedgerService.InvokeFullBackfillAndHeal(cfg)
        AssertTrue(res.AddedNewRowCount >= 1, "RAWのみ未現像フォルダが補完登録されること")
        AssertTrue(res.HealedBrokenLinkCount >= 1, "リンク切れフォルダ列が実在アーカイブへ自動修復されること")
        AssertTrue(res.PreservedOfflineCount >= 1, "オフラインドライブ(Z:)のパスが消去されず保護されること")
    End Sub

    Private Sub TestMegaService(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "mega_test")
        Dim extracted As String = MegaService.ExtractShareUrl("Exported /写真1/現像後/2026_05_01/01: (https://mega.nz/folder/XyZ123#Key999)")
        AssertEqual("https://mega.nz/folder/XyZ123#Key999", extracted, "末尾括弧除去URL抽出")

        Dim targetFolder As String = Path.Combine(cfg.DevelopedRoot, "2026_05_01", "01_test")
        Dim cands As List(Of String) = MegaService.ResolveRemoteTargetCandidates(targetFolder, cfg)
        AssertTrue(cands.Count >= 1 AndAlso cands(0) = "/写真1/現像後/2026_05_01/01_test", "リモートパス最優先解決")
    End Sub

    Private Sub TestMessageTemplates(sandbox As String)
        Dim rec1 As New ComposerFolderRecord() With {
            .FolderName = "01_single",
            .PhotoInfo = New PhotoInfoDocument() With {
                .ShootDate = "2026_05_01",
                .EventName = "イベントX",
                .MegaLink = "https://mega.nz/folder/single#1",
                .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "Aさん", .CostumeOrChar = "衣装1"}}
            }
        }
        Dim rec2 As New ComposerFolderRecord() With {
            .FolderName = "02_multi",
            .PhotoInfo = New PhotoInfoDocument() With {
                .ShootDate = "2026_05_01",
                .EventName = "イベントX",
                .MegaLink = "https://mega.nz/folder/multi#2",
                .Persons = New List(Of PersonEntry)() From {
                    New PersonEntry() With {.Name = "Aさん", .CostumeOrChar = "衣装1"},
                    New PersonEntry() With {.Name = "Bさん", .CostumeOrChar = "衣装2"}
                }
            }
        }
        Dim msg As String = MessageTemplateService.BuildMessage("", "Aさん", "@a_san", New List(Of ComposerFolderRecord)() From {rec1, rec2}, True, "※MEGA注意文", "", "")
        AssertTrue(msg.Contains("個人" & ControlChars.CrLf & "https://mega.nz/folder/single#1"), "1人フォルダ単数時の『個人』見出し生成")
        AssertTrue(msg.Contains("衣装1（Aさん）、衣装2（Bさん）" & ControlChars.CrLf & "https://mega.nz/folder/multi#2"), "複数人フォルダのキャラ（名前）見出し生成")
        AssertTrue(msg.Contains("※MEGA注意文"), "MEGAコメント挿入")

        ' 1人フォルダ2件＋同一複数人構成2件の場合は連番付与、MEGA+ギガファイル便併用時はサービスラベル付与
        Dim rec1b As New ComposerFolderRecord() With {
            .FolderName = "01b_single",
            .PhotoInfo = New PhotoInfoDocument() With {
                .ShootDate = "2026_05_01",
                .EventName = "イベントX",
                .MegaLink = "https://mega.nz/folder/single#1b",
                .GigaFileLink = "https://xgf.nu/test1b",
                .DlPassword = "1234",
                .GigaFileExpiry = "2099/12/31",
                .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "Aさん", .XAccount = "@a_san", .CostumeOrChar = "衣装1"}}
            }
        }
        Dim rec2b As New ComposerFolderRecord() With {
            .FolderName = "02b_multi",
            .PhotoInfo = New PhotoInfoDocument() With {
                .ShootDate = "2026_05_01",
                .EventName = "イベントX",
                .MegaLink = "https://mega.nz/folder/multi#2b",
                .Persons = New List(Of PersonEntry)() From {
                    New PersonEntry() With {.Name = "Aさん", .CostumeOrChar = "衣装1"},
                    New PersonEntry() With {.Name = "Bさん", .CostumeOrChar = "衣装2"}
                }
            }
        }
        Dim msgMulti As String = MessageTemplateService.BuildMessage(
            "{データリンク}",
            "Aさん",
            "@a_san",
            New List(Of ComposerFolderRecord)() From {rec1, rec1b, rec2, rec2b},
            includeMega:=True,
            includeGigaFile:=True,
            megaCommentBody:="※MEGA注意文",
            dlPassword:="",
            expiryText:="")
        AssertTrue(msgMulti.Contains("個人1") AndAlso msgMulti.Contains("個人2"), "1人フォルダ複数時の『個人1』『個人2』連番生成")
        AssertTrue(msgMulti.Contains("衣装1（Aさん）、衣装2（Bさん） 1") AndAlso msgMulti.Contains("衣装1（Aさん）、衣装2（Bさん） 2"), "同一複数人パターン複数時の末尾連番生成")
        AssertTrue(msgMulti.Contains("MEGA：https://mega.nz/folder/single#1b"), "MEGA+ギガ併用時のMEGAラベル生成")
        AssertTrue(msgMulti.Contains("ギガファイル便：https://xgf.nu/test1b"), "MEGA+ギガ併用時のギガファイル便ラベル生成")
        AssertTrue(msgMulti.Contains("DLパスワード：1234") AndAlso msgMulti.Contains("保持期間：2099/12/31まで"), "DLパスワード・保持期間の自動付与")

        Dim msgB As String = MessageTemplateService.BuildMessage("{名前}様 / {Xアカウント} / {X_URL} / {衣装}", "Bさん", "@b_san", New List(Of ComposerFolderRecord)() From {rec2}, True, "", "", "")
        AssertTrue(msgB.Contains("Bさん様"), "送信先Bさんへの名前切替")
        AssertTrue(msgB.Contains("@b_san"), "送信先BさんへのXアカウント切替")
        AssertTrue(msgB.Contains("https://x.com/b_san"), "送信先BさんへのX_URL切替")
        AssertTrue(msgB.Contains("衣装2") AndAlso Not msgB.Contains("衣装1"), "送信先Bさんの衣装のみ反映")

        Dim defaultStore As MessageTemplateStore = MessageTemplateService.LoadStore(Path.Combine(sandbox, "default_message_templates.json"))
        AssertTrue(defaultStore.Templates.Count = 6, "初期テンプレートは6区分既定搭載")
        Dim studioTpl As MessageTemplateItem = MessageTemplateService.SelectDefaultTemplateForCategory(defaultStore, "スタジオ")
        AssertTrue(studioTpl IsNot Nothing AndAlso studioTpl.Category = "スタジオ", "スタジオ区分の既定テンプレート自動選択")
    End Sub

    Private Sub TestDpapiRoundTrip()
        Dim entropy As Byte() = Encoding.UTF8.GetBytes("PhotoTools.GeminiCharacterHelper.DPAPI.v1")
        Dim plain As Byte() = Encoding.UTF8.GetBytes("test-secret-api-key-12345")
        Dim cipher As Byte() = DpapiHelper.ProtectCurrentUser(plain, entropy)
        AssertTrue(cipher IsNot Nothing AndAlso cipher.Length > 0, "DPAPI暗号化出力")
        Dim decoded As Byte() = DpapiHelper.UnprotectCurrentUser(cipher, entropy)
        AssertEqual("test-secret-api-key-12345", Encoding.UTF8.GetString(decoded), "DPAPI復号一致")
    End Sub

    Private Sub TestClickOnceXHistoryAndRelatedFolders(sandbox As String)
        ' 1) InstallStateService の保存・読込ラウンドトリップ（PhotoTools本体 ＆ ギガファイル便単体）
        Dim statePath As String = Path.Combine(sandbox, "install_state.json")
        Dim st As New InstallState() With {
            .SetupCompleted = True,
            .LastRegisteredExePath = "C:\Users\Test\AppData\Local\Apps\2.0\abc\PhotoTools.exe",
            .EnableContextMenu = True,
            .EnableSendTo = True,
            .EnableProtocol = False,
            .EnableGigaFileContextMenu = True,
            .EnableGigaFileShortcuts = True
        }
        InstallStateService.SaveState(st, statePath)
        Dim loadedSt As InstallState = InstallStateService.LoadState(statePath)
        AssertTrue(loadedSt.SetupCompleted, "SetupCompleted 保存一致")
        AssertEqual(st.LastRegisteredExePath, loadedSt.LastRegisteredExePath, "LastRegisteredExePath 保存一致")
        AssertTrue(loadedSt.EnableContextMenu AndAlso loadedSt.EnableSendTo AndAlso Not loadedSt.EnableProtocol AndAlso
                   loadedSt.EnableGigaFileContextMenu AndAlso loadedSt.EnableGigaFileShortcuts, "PhotoTools OS連携フラグ保存一致")

        Dim gigaStatePath As String = Path.Combine(sandbox, "gigafile_install_state.json")
        Dim gigaSt As New GigaFileInstallState() With {
            .SetupCompleted = True,
            .LastRegisteredExePath = "C:\Users\Test\AppData\Local\Apps\2.0\xyz\GigaFileUploader.exe",
            .EnableSendTo = True,
            .EnableContextMenu = True
        }
        InstallStateService.SaveGigaFileState(gigaSt, gigaStatePath)
        Dim loadedGiga As GigaFileInstallState = InstallStateService.LoadGigaFileState(gigaStatePath)
        AssertTrue(loadedGiga.SetupCompleted AndAlso loadedGiga.EnableSendTo AndAlso loadedGiga.EnableContextMenu, "単体ギガファイル便 状態保存一致")
        AssertEqual(gigaSt.LastRegisteredExePath, loadedGiga.LastRegisteredExePath, "単体ギガファイル便 LastRegisteredExePath 一致")

        ' 2) XHistoryService: PS版 {items:[...]} ラッパー形式の読込＋複数撮影日のマージ
        Dim xHistPath As String = Path.Combine(sandbox, "x_history.json")
        EncodingHelper.WriteAllTextUtf8BomCrlf(xHistPath, "{""items"":[{""name"":""テストモデル"",""account"":""@test_model"",""dates"":[""2026_10_01""]}]}")
        XHistoryService.UpsertHistory(xHistPath, "テストモデル", "@test_model", "2026_11_15", "フリーナ")
        Dim xEntries As List(Of XHistoryEntry) = XHistoryService.LoadHistory(xHistPath)
        AssertTrue(xEntries.Count = 1, "X履歴マージ後の件数=1")
        AssertEqual("2026_11_15", xEntries(0).LastDate, "最新撮影日が先頭に昇格")
        AssertTrue(xEntries(0).Dates.Count = 2 AndAlso xEntries(0).Dates.Contains("2026_10_01"), "過去撮影日が保持されること")

        ' 3) SceneService.FindSameModelFoldersOnDate: 現像後＋取込元の横断検出
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "related_test")
        Dim dev02 As String = Path.Combine(cfg.DevelopedRoot, "2026_11_15", "02")
        Dim dev12 As String = Path.Combine(cfg.DevelopedRoot, "2026_11_15", "12")
        Dim imp02 As String = Path.Combine(cfg.ImportRoot1, "2026_11_15", "02")
        Directory.CreateDirectory(dev02)
        Directory.CreateDirectory(dev12)
        Directory.CreateDirectory(imp02)

        Dim docTemplate As New PhotoInfoDocument() With {
            .ShootDate = "2026_11_15",
            .EventName = "イベントテスト",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "テストモデル", .CostumeOrChar = "フリーナ"}
            }
        }
        PhotoInfoService.Write(docTemplate, Path.Combine(dev02, PhotoInfoService.PhotoInfoFileName))
        PhotoInfoService.Write(docTemplate, Path.Combine(dev12, PhotoInfoService.PhotoInfoFileName))
        PhotoInfoService.Write(docTemplate, Path.Combine(imp02, PhotoInfoService.PhotoInfoFileName))

        Dim related As List(Of RelatedModelFolder) = SceneService.FindSameModelFoldersOnDate(
            dev02,
            "2026_11_15",
            "テストモデル",
            New String() {Path.Combine(cfg.ImportRoot1, "2026_11_15")}
        )
        AssertTrue(related.Count = 3, "同一モデルの関連フォルダが3件検出されること")
        AssertTrue(related.Exists(Function(r) r.IsCurrent AndAlso String.Equals(r.FolderPath, dev02, StringComparison.OrdinalIgnoreCase)), "現在編集中フォルダに IsCurrent=True が付与されること")

        ' 4) PsLauncherService & PsToolsRootDir の解決・保存テスト
        Dim fakePsRoot As String = Path.Combine(sandbox, "fake_ps_tools")
        Directory.CreateDirectory(Path.Combine(fakePsRoot, "workflow"))
        Directory.CreateDirectory(Path.Combine(fakePsRoot, "editor"))
        File.WriteAllText(Path.Combine(fakePsRoot, "PhotoToolsMaster.ps1"), "# master")
        File.WriteAllText(Path.Combine(fakePsRoot, "workflow", "DailyWorkflow.ps1"), "# daily")
        File.WriteAllText(Path.Combine(fakePsRoot, "editor", "PhotoInfoEditor.ps1"), "# editor")

        cfg.PsToolsRootDir = fakePsRoot
        ConfigService.Save(cfg)
        Dim reloadedPsCfg As AppConfig = ConfigService.Load(cfg.IniPath)
        AssertEqual(fakePsRoot, reloadedPsCfg.PsToolsRootDir, "PsToolsRootDir が settings.ini に保存・復元されること")
        AssertEqual(Path.Combine(fakePsRoot, "PhotoToolsMaster.ps1"), PsLauncherService.ResolveScriptPath(PsLaunchTarget.Master, reloadedPsCfg), "Master PS版パス解決")
        AssertEqual(Path.Combine(fakePsRoot, "workflow", "DailyWorkflow.ps1"), PsLauncherService.ResolveScriptPath(PsLaunchTarget.DailyWorkflow, reloadedPsCfg), "日次ワークフロー PS版パス解決")
        AssertEqual(Path.Combine(fakePsRoot, "editor", "PhotoInfoEditor.ps1"), PsLauncherService.ResolveScriptPath(PsLaunchTarget.PhotoInfoEditor, reloadedPsCfg), "被写体プロパティ PS版パス解決")
        Dim availSummary As String = PsLauncherService.GetAvailabilitySummary(reloadedPsCfg)
        AssertTrue(availSummary.Contains("Master") AndAlso availSummary.Contains("日次ワークフロー") AndAlso availSummary.Contains("被写体プロパティ"), "PS版利用可能サマリー一致")
    End Sub

    Private Sub TestGigaFileAutoZipNaming(sandbox As String)
        Dim dateDir As String = Path.Combine(sandbox, "giga_zip_test", "2026_11_23")
        Dim subSingle As String = Path.Combine(dateDir, "01")
        Dim subMulti As String = Path.Combine(dateDir, "02")
        Dim subNoChar As String = Path.Combine(dateDir, "03")
        Directory.CreateDirectory(subSingle)
        Directory.CreateDirectory(subMulti)
        Directory.CreateDirectory(subNoChar)

        SceneService.WriteFile(dateDir, New SceneDocument() With {.Category = "個撮", .EventName = "シークレットゲート"})

        ' 1) 1名（scene.txtからイベント名を自動補完）
        Dim docSingle As New PhotoInfoDocument() With {
            .ShootDate = "2026/11/23",
            .EventName = "",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "朔夜", .CostumeOrChar = "ファルカ (原神)"}
            }
        }
        PhotoInfoService.Write(docSingle, Path.Combine(subSingle, PhotoInfoService.PhotoInfoFileName))
        AssertEqual("2026_11_23_シークレットゲート_朔夜_ファルカ (原神).zip", GigaFileService.BuildAutoZipFileName(subSingle), "1名ZIP自動命名（scene補完）")

        ' 2) 2名以上（全角括弧＋読点）
        Dim docMulti As New PhotoInfoDocument() With {
            .ShootDate = "2026-11-23",
            .EventName = "シークレットゲート",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "朔夜", .CostumeOrChar = "ファルカ (原神)"},
                New PersonEntry() With {.Name = "沙樹 ☃", .CostumeOrChar = "ローエン"}
            }
        }
        PhotoInfoService.Write(docMulti, Path.Combine(subMulti, PhotoInfoService.PhotoInfoFileName))
        AssertEqual("2026_11_23_シークレットゲート_（朔夜、沙樹 ☃）.zip", GigaFileService.BuildAutoZipFileName(subMulti), "2名以上ZIP自動命名")

        ' 3) キャラ名空欄・2人目空欄枠の省略処理
        Dim docNoChar As New PhotoInfoDocument() With {
            .ShootDate = "20261123",
            .EventName = "",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "朔夜", .CostumeOrChar = ""},
                New PersonEntry() With {.Name = "", .CostumeOrChar = ""}
            }
        }
        AssertEqual("2026_11_23_シークレットゲート_朔夜.zip", GigaFileService.BuildAutoZipFileName(docNoChar, subNoChar), "空欄省略・有効1名判定")

        ' 4) イベント名もキャラ名も空欄の場合（余分な _ を出さない）
        Dim docMinimal As New PhotoInfoDocument() With {
            .ShootDate = "2026_11_23",
            .EventName = "",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "朔夜", .CostumeOrChar = ""}
            }
        }
        AssertEqual("2026_11_23_朔夜.zip", GigaFileService.BuildAutoZipFileName(docMinimal), "イベント・キャラ空欄時の連結")
    End Sub

    Private Sub TestSingleFileInstaller(sandbox As String)
        ' 1) バージョン比較とモード自動判定
        AssertTrue(SingleFileInstallerService.CompareVersions("1.1.0", "1.2.0") < 0, "1.1.0 < 1.2.0 (Upgrade)")
        AssertTrue(SingleFileInstallerService.CompareVersions("1.2.0", "1.2.0") = 0, "1.2.0 = 1.2.0 (Reinstall)")
        AssertTrue(SingleFileInstallerService.CompareVersions("2.0.0", "1.9.5") > 0, "2.0.0 > 1.9.5 (Downgrade)")
        AssertTrue(Not String.IsNullOrEmpty(SingleFileInstallerService.ValidateInstallDir("C:\")), "ドライブルート直下は拒否")

        Dim installDir As String = Path.Combine(sandbox, "single_installer_target", "PhotoTools")
        Dim metaV1 As New InstallerPackageMetadata() With {
            .AppId = SingleFileInstallerService.AppIdPhotoTools,
            .TargetKind = "App",
            .DisplayName = "PhotoTools (VB.NET版)",
            .Version = "1.1.0",
            .MainExeName = "PhotoTools.exe",
            .DefaultInstallFolderName = "PhotoTools"
        }

        ' 2) v1.1.0 ペイロードZIPで新規インストール（レジストリ非書込サンドボックスモード）
        Dim zipV1 As New MemoryStream()
        Using za As New ZipArchive(zipV1, ZipArchiveMode.Create, leaveOpen:=True)
            Using sw As New StreamWriter(za.CreateEntry("PhotoTools.exe").Open(), Encoding.UTF8)
                sw.Write("EXE_V1")
            End Using
            Using sw As New StreamWriter(za.CreateEntry("legacy_helper.dll").Open(), Encoding.UTF8)
                sw.Write("OLD_DLL")
            End Using
        End Using
        zipV1.Position = 0

        Dim freshExisting As New ExistingInstallInfo() With {.IsInstalled = False}
        Dim opts As New InstallExecutionOptions() With {.InstallDir = installDir}
        Dim resV1 As InstallExecutionResult = SingleFileInstallerService.ExecuteInstallOrUpdate(zipV1, metaV1, freshExisting, opts, Nothing, registerToSystem:=False)
        AssertTrue(resV1.Success, "v1.1.0 新規インストール成功")
        AssertTrue(resV1.ActionMode = InstallerActionMode.FreshInstall, "新規インストールモード判定")
        AssertTrue(File.Exists(Path.Combine(installDir, "PhotoTools.exe")), "PhotoTools.exe 配置")
        Dim appManifestPath As String = Path.Combine(installDir, SingleFileInstallerService.GetManifestFileName(SingleFileInstallerService.AppIdPhotoTools))
        AssertTrue(File.Exists(appManifestPath), "アプリ別マニフェスト install_manifest_PhotoTools_Net.json 生成")

        ' ユーザー設定・data・旧PSファイルを配置（アップデート時に消されないことを検証）
        Dim userIni As String = Path.Combine(installDir, "settings.ini")
        EncodingHelper.WriteAllTextUtf8BomCrlf(userIni, "[Paths]" & ControlChars.CrLf & "DevelopedRoot=G:\写真\現像後")
        Dim dataHistory As String = Path.Combine(installDir, "data", "x_history.json")
        EncodingHelper.WriteAllTextUtf8BomCrlf(dataHistory, "[]")
        Dim legacyPs As String = Path.Combine(installDir, "PhotoToolsMaster.ps1")
        EncodingHelper.WriteAllTextUtf8BomCrlf(legacyPs, "# legacy ps archive")

        ' 2b) 同一フォルダへギガファイル便単体版を統合配置（共存検証）
        Dim metaGiga As New InstallerPackageMetadata() With {
            .AppId = SingleFileInstallerService.AppIdGigaFile,
            .TargetKind = "GigaFile",
            .DisplayName = "ギガファイル便アップローダー",
            .Version = "1.2.13",
            .MainExeName = "GigaFileUploader.exe",
            .DefaultInstallFolderName = "PhotoTools"
        }
        Dim zipGiga As New MemoryStream()
        Using za As New ZipArchive(zipGiga, ZipArchiveMode.Create, leaveOpen:=True)
            Using sw As New StreamWriter(za.CreateEntry("GigaFileUploader.exe").Open(), Encoding.UTF8)
                sw.Write("GIGA_EXE_V1")
            End Using
        End Using
        zipGiga.Position = 0
        Dim resGiga As InstallExecutionResult = SingleFileInstallerService.ExecuteInstallOrUpdate(zipGiga, metaGiga, freshExisting, opts, Nothing, registerToSystem:=False)
        AssertTrue(resGiga.Success, "ギガファイル便単体版の同一フォルダ統合配置が成功すること")
        AssertTrue(File.Exists(Path.Combine(installDir, "GigaFileUploader.exe")), "GigaFileUploader.exe 配置")
        AssertTrue(File.Exists(Path.Combine(installDir, SingleFileInstallerService.GetManifestFileName(SingleFileInstallerService.AppIdGigaFile))), "ギガ便別マニフェスト生成")

        ' 3) v1.2.0 ペイロードZIPで本体を自動アップデート（既導入検出 -> 上書き -> 旧DLL整理 -> 共存EXE・settings.ini・data・旧PS保持）
        Dim existingAfterV1 As ExistingInstallInfo = SingleFileInstallerService.DetectExistingInstall(metaV1, overrideDefaultDir:=installDir, skipSystemLookup:=True)
        AssertTrue(existingAfterV1.IsInstalled, "マニフェスト経由で既導入検出")
        AssertEqual("1.1.0", existingAfterV1.InstalledVersion, "導入済みバージョン 1.1.0 検出")

        Dim metaV2 As New InstallerPackageMetadata() With {
            .AppId = SingleFileInstallerService.AppIdPhotoTools,
            .TargetKind = "App",
            .DisplayName = "PhotoTools (VB.NET版)",
            .Version = "1.2.0",
            .MainExeName = "PhotoTools.exe",
            .DefaultInstallFolderName = "PhotoTools"
        }
        Dim zipV2 As New MemoryStream()
        Using za As New ZipArchive(zipV2, ZipArchiveMode.Create, leaveOpen:=True)
            Using sw As New StreamWriter(za.CreateEntry("PhotoTools.exe").Open(), Encoding.UTF8)
                sw.Write("EXE_V2")
            End Using
        End Using
        zipV2.Position = 0

        Dim resV2 As InstallExecutionResult = SingleFileInstallerService.ExecuteInstallOrUpdate(zipV2, metaV2, existingAfterV1, opts, Nothing, registerToSystem:=False)
        AssertTrue(resV2.Success, "v1.2.0 アップデート成功")
        AssertTrue(resV2.ActionMode = InstallerActionMode.Upgrade, "アップデートモード自動切替")
        AssertEqual("EXE_V2", File.ReadAllText(Path.Combine(installDir, "PhotoTools.exe")), "EXE が v2 に差し替わること")
        AssertTrue(Not File.Exists(Path.Combine(installDir, "legacy_helper.dll")), "旧バージョン不要ファイルが整理されること")
        AssertTrue(File.Exists(Path.Combine(installDir, "GigaFileUploader.exe")), "共存する GigaFileUploader.exe が削除されないこと")
        AssertTrue(File.Exists(userIni), "ユーザー settings.ini がアップデート後も保護されること")
        AssertTrue(File.Exists(dataHistory), "data\\ 配下がアップデート後も保護されること")
        AssertTrue(File.Exists(legacyPs), "旧PSスクリプトがアップデート後も保護されること")
        Dim updatedMf As InstalledAppManifest = SingleFileInstallerService.LoadManifest(installDir, SingleFileInstallerService.AppIdPhotoTools)
        Dim gigaMf As InstalledAppManifest = SingleFileInstallerService.LoadManifest(installDir, SingleFileInstallerService.AppIdGigaFile)
        AssertEqual("1.2.0", updatedMf.Version, "本体マニフェストが v1.2.0 に更新されること")
        AssertEqual("1.2.13", gigaMf.Version, "ギガ便マニフェストが独立維持されること")

        ' 4) ClickOnce キャッシュ領域 (\Apps\2.0\) の判定・拒否と旧 .appref-ms ショートカット整理
        Dim clickOnceExe As String = "C:\Users\sasuke\AppData\Local\Apps\2.0\J8JHPEGD.M9Q\QL2YR6OZ.5WM\phot..tion_0000\PhotoTools.exe"
        AssertTrue(SingleFileInstallerService.IsClickOncePath(clickOnceExe), "ClickOnce Apps\2.0 パスが正しく検出されること")
        AssertTrue(Not SingleFileInstallerService.IsClickOncePath("D:\PhotoTools\PhotoTools.exe"), "D:\PhotoTools は ClickOnce 扱いにならないこと")
        AssertTrue(Not String.IsNullOrEmpty(SingleFileInstallerService.ValidateInstallDir("C:\Users\sasuke\AppData\Local\Apps\2.0\abc")), "Apps\2.0 配下はインストール先として拒否されること")

        Dim fakeDesktop As String = Path.Combine(sandbox, "clickonce_sc_desktop")
        Dim fakePrograms As String = Path.Combine(sandbox, "clickonce_sc_programs")
        Dim fakeProgramsPt As String = Path.Combine(fakePrograms, "PhotoTools")
        Directory.CreateDirectory(fakeDesktop)
        Directory.CreateDirectory(fakeProgramsPt)
        Dim oldAppRefDesk As String = Path.Combine(fakeDesktop, "PhotoTools (VB.NET).appref-ms")
        Dim oldAppRefMenu As String = Path.Combine(fakeProgramsPt, "PhotoTools.appref-ms")
        Dim otherAppRef As String = Path.Combine(fakeDesktop, "OtherApp.appref-ms")
        Dim newLnk As String = Path.Combine(fakeDesktop, "PhotoTools (VB.NET).lnk")
        File.WriteAllText(oldAppRefDesk, "dummy")
        File.WriteAllText(oldAppRefMenu, "dummy")
        File.WriteAllText(otherAppRef, "dummy")
        File.WriteAllText(newLnk, "dummy")

        Dim cleanedSc As List(Of String) = SingleFileInstallerService.CleanupLegacyClickOnceShortcuts("App", fakeDesktop, fakePrograms)
        AssertTrue(cleanedSc.Count = 2, "旧PhotoToolsの .appref-ms ショートカット2件が整理されること")
        AssertTrue(Not File.Exists(oldAppRefDesk) AndAlso Not File.Exists(oldAppRefMenu), "旧ClickOnce .appref-ms が削除されること")
        AssertTrue(File.Exists(otherAppRef), "無関係なアプリの .appref-ms は保護されること")
        AssertTrue(File.Exists(newLnk), "新しい .lnk ショートカットは保護されること")

        ' 5) D:\PhotoTools 内旧PS版不要ファイル整理（settings.ini・data・logs・VB.NET本体・ユーザー独自ファイルは完全保護）
        Directory.CreateDirectory(Path.Combine(installDir, "common"))
        Directory.CreateDirectory(Path.Combine(installDir, "editor"))
        Directory.CreateDirectory(Path.Combine(installDir, "workflow"))
        Directory.CreateDirectory(Path.Combine(installDir, "gigafile"))
        Directory.CreateDirectory(Path.Combine(installDir, "icons"))
        Directory.CreateDirectory(Path.Combine(installDir, "tests"))
        Directory.CreateDirectory(Path.Combine(installDir, "updater"))
        Directory.CreateDirectory(Path.Combine(installDir, "logs"))
        File.WriteAllText(Path.Combine(installDir, "common", "Config.ps1"), "# old")
        File.WriteAllText(Path.Combine(installDir, "StartPhotoToolsMaster.bat"), "@echo off")
        File.WriteAllText(Path.Combine(installDir, "updater", "PhotoToolsUpdater.ps1"), "# old updater")
        File.WriteAllText(Path.Combine(installDir, "logs", "app.log"), "keep log")
        File.WriteAllText(Path.Combine(installDir, "user_note.txt"), "keep custom note")

        Dim legacyFound As List(Of String) = SingleFileInstallerService.FindLegacyPowerShellArtifacts(installDir)
        AssertTrue(legacyFound.Count >= 9, "旧PS版の不要ファイル・フォルダが検出されること")
        Dim legacyRemoved As List(Of String) = SingleFileInstallerService.CleanupLegacyPowerShellArtifacts(installDir)
        AssertEqual(legacyFound.Count, legacyRemoved.Count, "検出した旧PS版不要ファイルが全件削除されること")
        AssertTrue(Not File.Exists(legacyPs) AndAlso Not File.Exists(Path.Combine(installDir, "StartPhotoToolsMaster.bat")), "旧PSルートファイルが削除されること")
        AssertTrue(Not Directory.Exists(Path.Combine(installDir, "common")) AndAlso Not Directory.Exists(Path.Combine(installDir, "updater")), "旧PSサブフォルダが削除されること")
        AssertTrue(File.Exists(userIni), "整理後も settings.ini が保護されること")
        AssertTrue(File.Exists(dataHistory), "整理後も data\\ が保護されること")
        AssertTrue(File.Exists(Path.Combine(installDir, "logs", "app.log")), "整理後も logs\\ が保護されること")
        AssertTrue(File.Exists(Path.Combine(installDir, "user_note.txt")), "整理後もユーザー独自ファイルが保護されること")
        AssertTrue(File.Exists(Path.Combine(installDir, "PhotoTools.exe")) AndAlso File.Exists(Path.Combine(installDir, "GigaFileUploader.exe")), "整理後もVB.NET実行ファイルが保護されること")

        ' .NET ソースリポジトリ誤削除防止ガード検証
        Dim fakeRepo As String = Path.Combine(sandbox, "fake_net_repo")
        Directory.CreateDirectory(Path.Combine(fakeRepo, "updater"))
        File.WriteAllText(Path.Combine(fakeRepo, "PhotoTools.sln"), "sln")
        File.WriteAllText(Path.Combine(fakeRepo, "StartUpdater.bat"), "@echo off")
        File.WriteAllText(Path.Combine(fakeRepo, "updater", "PhotoToolsNetUpdater.ps1"), "# net updater")
        AssertTrue(SingleFileInstallerService.FindLegacyPowerShellArtifacts(fakeRepo).Count = 0, "PhotoTools.sln を含むフォルダは整理対象外として完全保護されること")
    End Sub

    Private Sub TestSampleImageDualSourcesAndThumbnails(sandbox As String)
        Dim baseDir As String = Path.Combine(sandbox, "sample_gallery_test")
        Dim devDir As String = Path.Combine(baseDir, "dev")
        Dim impDir As String = Path.Combine(baseDir, "imp")
        Directory.CreateDirectory(devDir)
        Directory.CreateDirectory(impDir)

        Dim devImg1 As String = Path.Combine(devDir, "IMG_0001.png")
        Dim devImg2 As String = Path.Combine(devDir, "IMG_0010.png")
        Dim impImg1 As String = Path.Combine(impDir, "RAW_PREV_1.png")

        Using bmp As New Bitmap(320, 200)
            bmp.Save(devImg1, ImageFormat.Png)
            bmp.Save(devImg2, ImageFormat.Png)
            bmp.Save(impImg1, ImageFormat.Png)
        End Using

        Dim pair As New FolderPair() With {
            .DevFolder = devDir,
            .ImportFolder = impDir,
            .TargetFolder = devDir
        }

        ' 1) 現像後・取込元の両方が存在する場合、既定は現像後かつ取込元へ切替可能
        Dim dual As DualSampleSourceCollection = SampleImageService.ResolveBothSources(pair)
        AssertTrue(dual.DevExists AndAlso dual.ImportExists, "現像後・取込元の両方が存在判定されること")
        AssertEqual("Dev", dual.DefaultSourceKey, "現像後に画像がある場合は既定ソースがDevであること")
        AssertTrue(dual.DevCollection.ImagePaths.Count = 2, "現像後の画像枚数が2枚であること")
        AssertTrue(dual.ImportCollection.ImagePaths.Count = 1, "取込元の画像枚数が1枚であること")
        AssertEqual("取込元", dual.GetCollectionByKey("Import").SourceLabel, "取込元キーで取込元コレクションが取得できること")

        ' 2) 現像後が空の場合は自動的に取込元へフォールバックすること
        Dim emptyDevDir As String = Path.Combine(baseDir, "dev_empty")
        Directory.CreateDirectory(emptyDevDir)
        Dim pairFallback As New FolderPair() With {.DevFolder = emptyDevDir, .ImportFolder = impDir}
        Dim dualFallback As DualSampleSourceCollection = SampleImageService.ResolveBothSources(pairFallback)
        AssertEqual("Import", dualFallback.DefaultSourceKey, "現像後が空なら既定ソースがImportへフォールバックすること")

        ' 3) レターボックスサムネイル生成（指定サイズ一致・元ファイル非ロック）
        Dim origW As Integer = 0
        Dim origH As Integer = 0
        Dim fSize As Long = 0
        Using thumb As Bitmap = SampleImageService.CreateLetterboxedThumbnail(devImg1, 176, 132, origW, origH, fSize)
            AssertTrue(thumb IsNot Nothing, "サムネイルBitmapが生成されること")
            AssertTrue(thumb.Width = 176 AndAlso thumb.Height = 132, "サムネイル寸法が176x132であること")
            AssertTrue(origW = 320 AndAlso origH = 200 AndAlso fSize > 0, "元画像の幅・高さ・サイズが取得できること")
        End Using

        File.Delete(devImg1)
        AssertTrue(Not File.Exists(devImg1), "サムネイル生成後も元画像ファイルがロックされず削除できること")

        Using ph As Bitmap = SampleImageService.CreatePlaceholderThumbnail(128, 96, "読込中...")
            AssertTrue(ph IsNot Nothing AndAlso ph.Width = 128 AndAlso ph.Height = 96, "プレースホルダーサムネイル寸法が128x96であること")
        End Using
    End Sub

    Private Sub TestFolderRenameService(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "folder_rename_test")
        Dim dateKey As String = "2026_09_01"

        ' 1) 日付フォルダ除外ガード
        Dim dateRootPair As New FolderPair() With {
            .IsDateRootMode = True,
            .DateFolderName = dateKey,
            .RelativePath = dateKey,
            .SubFolderRelative = ""
        }
        AssertTrue(Not FolderRenameService.IsRenameableSubFolder(dateRootPair), "日付ルートは変更対象外であること")

        Dim childPair As New FolderPair() With {
            .IsDateRootMode = False,
            .DateFolderName = dateKey,
            .RelativePath = dateKey & "\01",
            .SubFolderRelative = "01"
        }
        AssertTrue(FolderRenameService.IsRenameableSubFolder(childPair), "子フォルダは変更対象であること")

        Dim grandPair As New FolderPair() With {
            .IsDateRootMode = False,
            .DateFolderName = dateKey,
            .RelativePath = dateKey & "\01\subA",
            .SubFolderRelative = "01\subA"
        }
        AssertTrue(FolderRenameService.IsRenameableSubFolder(grandPair), "孫フォルダは変更対象であること")

        ' 2) 命名パターン・フォールバック・複数人・連番維持
        Dim persons As New List(Of PersonEntry)() From {
            New PersonEntry() With {.Name = "山田花子", .CostumeOrChar = "フリーレン"},
            New PersonEntry() With {.Name = "佐藤太郎", .CostumeOrChar = "フェルン"}
        }
        AssertEqual("山田花子", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameOnly}), "NameOnly")
        AssertEqual("フリーレン", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.CharacterOnly}), "CharacterOnly")
        AssertEqual("山田花子_フリーレン", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter}), "NameAndCharacter")
        AssertEqual("フリーレン_山田花子", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.CharacterAndName}), "CharacterAndName")
        AssertEqual("01_山田花子_フリーレン", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter, .KeepNumberPrefix = True}), "KeepNumberPrefix")
        AssertEqual("山田花子_フリーレン_佐藤太郎_フェルン", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter, .MultiPersonMode = FolderRenameMultiPersonMode.AllJoined}), "AllJoined")
        AssertEqual("佐藤太郎_フェルン", FolderRenameService.BuildCandidateFolderName(persons, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter, .MultiPersonMode = FolderRenameMultiPersonMode.SpecificIndex, .SpecificPersonIndex = 1}), "SpecificIndex")

        Dim charOnlyFallback As New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "単独モデル", .CostumeOrChar = ""}}
        AssertEqual("単独モデル", FolderRenameService.BuildCandidateFolderName(charOnlyFallback, "01", New FolderRenameOptions() With {.Pattern = FolderRenamePattern.CharacterOnly}), "キャラ空時の名前フォールバック")

        ' 3) 禁止文字サニタイズ・予約名回避・文字数制限（80 / 100 / フルパス230）
        AssertEqual("A_B_C", FolderRenameService.SanitizeFolderNameSegment("A/B:C*?""<>|"), "禁止文字サニタイズ")
        AssertEqual("CON_folder", FolderRenameService.SanitizeFolderNameSegment("CON"), "予約デバイス名回避")
        Dim longRaw As New String("あ"c, 120)
        AssertTrue(FolderRenameService.SanitizeFolderNameSegment(longRaw).Length = 80, "自動生成は80文字で丸められること")

        Dim leafErr As String = ""
        AssertTrue(Not FolderRenameService.ValidateLeafFolderName("bad:name", leafErr), "手編集の禁止文字は拒否されること")
        AssertTrue(Not FolderRenameService.ValidateLeafFolderName("NUL", leafErr), "手編集の予約名は拒否されること")
        AssertTrue(Not FolderRenameService.ValidateLeafFolderName(New String("x"c, 101), leafErr), "手編集101文字は拒否されること")

        ' 4) 3ルート作成（子01 + 孫01\subA + 衝突テスト用02）＆台帳準備
        Dim impDate As String = Path.Combine(cfg.ImportRoot1, dateKey)
        Dim devDate As String = Path.Combine(cfg.DevelopedRoot, dateKey)
        Dim rawDate As String = Path.Combine(cfg.RawSaveRoot, dateKey)

        For Each baseDir In New String() {impDate, devDate, rawDate}
            Directory.CreateDirectory(Path.Combine(baseDir, "01", "subA"))
            Directory.CreateDirectory(Path.Combine(baseDir, "02"))
        Next
        ' 現像後ルートにのみ衝突先フォルダを事前作成
        Directory.CreateDirectory(Path.Combine(devDate, "衝突モデル"))

        ' 写真情報.txt を現像後フォルダへ保存（子・孫・02）
        PhotoInfoService.Write(New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "山田花子", .CostumeOrChar = "フリーレン"}}
        }, Path.Combine(devDate, "01", PhotoInfoService.PhotoInfoFileName))
        PhotoInfoService.Write(New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "佐藤太郎", .CostumeOrChar = "フェルン"}}
        }, Path.Combine(devDate, "01", "subA", PhotoInfoService.PhotoInfoFileName))
        PhotoInfoService.Write(New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "衝突モデル", .CostumeOrChar = ""}}
        }, Path.Combine(devDate, "02", PhotoInfoService.PhotoInfoFileName))

        ' フルパス230文字超過ガード検証
        Dim deepPlan As New List(Of FolderRenamePlanItem)() From {
            New FolderRenamePlanItem() With {
                .RelativeSubPath = "01",
                .ParentRelativePath = "",
                .Depth = 1,
                .CurrentLeafName = "01",
                .ProposedLeafName = New String("z"c, 95),
                .IsManuallyEdited = True
            }
        }
        Dim longBaseRoot As String = Path.Combine(sandbox, New String("p"c, 150))
        Directory.CreateDirectory(longBaseRoot)
        FolderRenameService.ValidatePlanList(deepPlan, "", "", longBaseRoot)
        AssertTrue(deepPlan(0).Status = FolderRenameStatus.InvalidName AndAlso deepPlan(0).StatusMessage.Contains("230"), "フルパス230文字超はInvalidNameとなること")

        ' Excel台帳へ初期行を登録
        ExcelLedgerService.WriteRows(cfg.ExcelPath, New List(Of LedgerRow)() From {
            New LedgerRow() With {.ShootDate = dateKey, .ModelName = "山田花子", .RelativePath = dateKey & "\01", .FolderName = "01", .ImportBaseFolder = cfg.ImportRoot1, .DevBaseFolder = cfg.DevelopedRoot, .RawBaseFolder = cfg.RawSaveRoot, .PersonIndex = "1"},
            New LedgerRow() With {.ShootDate = dateKey, .ModelName = "佐藤太郎", .RelativePath = dateKey & "\01\subA", .FolderName = "subA", .ImportBaseFolder = cfg.ImportRoot1, .DevBaseFolder = cfg.DevelopedRoot, .RawBaseFolder = cfg.RawSaveRoot, .PersonIndex = "1"}
        })

        ' 一括計画生成（日付ルートは含まれないこと：01, 01\subA, 02, 既存衝突モデルの計4件）
        Dim opts As New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter, .MultiPersonMode = FolderRenameMultiPersonMode.FirstPerson}
        Dim plans As List(Of FolderRenamePlanItem) = FolderRenameService.BuildPlansForDateFolder(impDate, rawDate, devDate, opts)
        AssertTrue(plans.Count = 4 AndAlso Not plans.Exists(Function(p) String.IsNullOrEmpty(p.RelativeSubPath)), "子・孫の4件（01, 01\subA, 02, 衝突モデル）が計画され、日付ルートが除外されること")

        Dim planConflict As FolderRenamePlanItem = Nothing
        For Each pl In plans
            If String.Equals(pl.RelativeSubPath, "02", StringComparison.OrdinalIgnoreCase) Then planConflict = pl
        Next
        AssertTrue(planConflict IsNot Nothing AndAlso planConflict.Status = FolderRenameStatus.Conflict, "3ルートいずれかで衝突する場合はConflictになること")

        ' 孫→子 一括実行
        Dim batchRes As FolderRenameBatchResult = FolderRenameService.ExecuteBatchRename(dateKey, plans, impDate, rawDate, devDate, cfg)
        AssertTrue(batchRes.Errors.Count = 0, "バッチ実行エラーが0件であること")
        AssertTrue(batchRes.RenamedItems.Count = 2, "01と01\subAの2件がリネームされること")

        For Each baseDir In New String() {impDate, devDate, rawDate}
            AssertTrue(Directory.Exists(baseDir), "日付フォルダ自体は変更されず残っていること")
            AssertTrue(Directory.Exists(Path.Combine(baseDir, "山田花子_フリーレン", "佐藤太郎_フェルン")), "孫→子同時リネームが3ルート全てで反映されていること")
            AssertTrue(Not Directory.Exists(Path.Combine(baseDir, "01")), "旧子フォルダ01が残っていないこと")
            AssertTrue(Directory.Exists(Path.Combine(baseDir, "02")), "衝突スキップされた02が全3ルートで安全に残っていること")
        Next

        ' 台帳パス同期確認
        Dim rowsAfter As List(Of LedgerRow) = ExcelLedgerService.ReadRows(cfg.ExcelPath, cfg)
        Dim hasChildRow As Boolean = False
        Dim hasGrandRow As Boolean = False
        For Each r In rowsAfter
            If String.Equals(r.RelativePath, dateKey & "\山田花子_フリーレン", StringComparison.Ordinal) AndAlso String.Equals(r.FolderName, "山田花子_フリーレン", StringComparison.Ordinal) Then
                hasChildRow = True
            End If
            If String.Equals(r.RelativePath, dateKey & "\山田花子_フリーレン\佐藤太郎_フェルン", StringComparison.Ordinal) AndAlso String.Equals(r.FolderName, "佐藤太郎_フェルン", StringComparison.Ordinal) Then
                hasGrandRow = True
            End If
        Next
        AssertTrue(hasChildRow AndAlso hasGrandRow, "Excel台帳の子・孫フォルダ相対パスとフォルダ名が両方更新されていること")
    End Sub

    Private Sub TestAppLoggerAndRetention(sandbox As String)
        Dim prevDir As String = AppLogger.GetLogDirectory()
        Dim prevDays As Integer = AppLogger.GetRetentionDays()
        Dim testLogDir As String = Path.Combine(sandbox, "logger_test", "data", "logs")
        Try
            AppLogger.Configure(testLogDir, 30, runCleanup:=False)

            ' 1) 動作ログ出力 -> process_yyyyMMdd.log のみ生成
            AppLogger.Write("UnitTest", "通常動作メッセージ", "INFO")
            Dim procPath As String = AppLogger.GetProcessLogFilePath()
            Dim errPath As String = AppLogger.GetErrorLogFilePath()
            AssertTrue(File.Exists(procPath), "process_yyyyMMdd.log が生成されること")
            AssertTrue(Not File.Exists(errPath), "INFOログだけでは error_yyyyMMdd.log が生成されないこと")
            AssertTrue(AppLogger.GetTodayErrorCount() = 0, "INFOのみで当日エラー件数が0であること")

            ' 2) エラーログ出力 -> error_yyyyMMdd.log + debug_error_*.log 生成 & 当日件数カウント
            Dim testEx As New InvalidOperationException("テスト用エラー詳細")
            Dim dbgPath As String = AppLogger.WriteError("UnitTest", testEx, "TestContext")
            AssertTrue(File.Exists(errPath), "error_yyyyMMdd.log が生成されること")
            AssertTrue(Not String.IsNullOrWhiteSpace(dbgPath) AndAlso File.Exists(dbgPath), "debug_error_*.log が生成されること")
            AssertTrue(AppLogger.GetTodayErrorCount() = 1, "当日エラー件数が1件として集計されること")

            Dim copyText As String = AppLogger.FormatExceptionCopyText("UnitTest", testEx, "TestContext", dbgPath)
            AssertTrue(copyText.Contains("テスト用エラー詳細") AndAlso copyText.Contains("TestContext"), "コピー用エラーテキストに例外内容とコンテキストが含まれること")

            ' 3) 30日超の古いログのみ自動クリーンアップされること
            Dim oldProc As String = Path.Combine(testLogDir, "process_20250101.log")
            Dim oldErr As String = Path.Combine(testLogDir, "error_20250101.log")
            Dim oldDbg As String = Path.Combine(testLogDir, "debug_error_20250101_000000_000.log")
            Dim otherFile As String = Path.Combine(testLogDir, "keep_manual_note.txt")
            EncodingHelper.WriteAllTextUtf8BomCrlf(oldProc, "old proc")
            EncodingHelper.WriteAllTextUtf8BomCrlf(oldErr, "old err")
            EncodingHelper.WriteAllTextUtf8BomCrlf(oldDbg, "old dbg")
            EncodingHelper.WriteAllTextUtf8BomCrlf(otherFile, "keep")

            Dim nowUtc As DateTime = DateTime.UtcNow
            Dim expiredUtc As DateTime = nowUtc.AddDays(-35)
            File.SetLastWriteTimeUtc(oldProc, expiredUtc)
            File.SetLastWriteTimeUtc(oldErr, expiredUtc)
            File.SetLastWriteTimeUtc(oldDbg, expiredUtc)
            File.SetLastWriteTimeUtc(otherFile, expiredUtc)

            Dim deleted As Integer = AppLogger.CleanupOldLogs(30, testLogDir, nowUtc)
            AssertTrue(deleted = 3, "30日超過のログ3件が削除されること")
            AssertTrue(Not File.Exists(oldProc) AndAlso Not File.Exists(oldErr) AndAlso Not File.Exists(oldDbg), "期限切れログが削除済みであること")
            AssertTrue(File.Exists(procPath) AndAlso File.Exists(errPath) AndAlso File.Exists(dbgPath), "本日のログは保持されること")
            AssertTrue(File.Exists(otherFile), "ログパターン以外のファイルは削除されないこと")

            ' 4) settings.ini の [Logging] LogRetentionDays 保存・読込往復
            Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "logger_cfg_roundtrip")
            cfg.LogRetentionDays = 45
            ConfigService.Save(cfg)
            Dim reloaded As AppConfig = ConfigService.Load(cfg.IniPath)
            AssertTrue(reloaded.LogRetentionDays = 45, "[Logging] LogRetentionDays が保存・再読込で維持されること")
        Finally
            AppLogger.Configure(prevDir, prevDays, runCleanup:=False)
        End Try
    End Sub

    Private Sub TestStep4OutputFolderMoveAndPipeline(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "step4_output_move_test")
        Dim dateKey As String = "2026_12_10"
        Dim rawDate As String = Path.Combine(cfg.RawSaveRoot, dateKey)
        Dim devDate As String = Path.Combine(cfg.DevelopedRoot, dateKey)
        Dim outDir As String = Path.Combine(sandbox, "step4_output_move_test", "FixedDevelopOut")
        Directory.CreateDirectory(Path.Combine(rawDate, "01"))
        Directory.CreateDirectory(Path.Combine(devDate, "01"))
        Directory.CreateDirectory(outDir)
        Directory.CreateDirectory(Path.Combine(outDir, "nested"))

        cfg.DevelopOutputFolder = outDir

        ' RAW 参照ファイル配置
        File.WriteAllText(Path.Combine(rawDate, "01", "IMG_3001.CR3"), "raw1")
        File.WriteAllText(Path.Combine(rawDate, "01", "IMG_3002.CR3"), "raw2")

        ' 1) 固定出力先直下の対象画像・非画像・サブフォルダ内画像を配置
        File.WriteAllText(Path.Combine(outDir, "IMG_3001.JPG"), "new_dev_1")
        File.WriteAllText(Path.Combine(outDir, "IMG_9999.JPG"), "unmatched_raw_img")
        File.WriteAllText(Path.Combine(outDir, "memo.txt"), "keep_txt")
        File.WriteAllText(Path.Combine(outDir, "nested", "IMG_3002.JPG"), "keep_nested")

        ' 現像後直下に既存同名ファイルを用意して上書きOFFスキップ検証
        File.WriteAllText(Path.Combine(devDate, "IMG_3001.JPG"), "existing_dev_1")

        Dim cache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim moveOffRes As Step3SweepResult = WorkflowStepsService.ExecuteStep3MoveFromOutputFolder(outDir, devDate, cfg, allowOverwrite:=False, fileCache:=cache)
        AssertTrue(moveOffRes.MovedToDevCount = 1, "上書きOFF時は非衝突のIMG_9999.JPGのみ1件移動されること")
        AssertTrue(File.Exists(Path.Combine(devDate, "IMG_9999.JPG")), "IMG_9999.JPG が現像後直下へ移動していること")
        AssertTrue(File.Exists(Path.Combine(outDir, "IMG_3001.JPG")), "上書きOFF時は同名衝突ファイルが移動元に保護されること")
        AssertTrue(moveOffRes.HoldItems.Count = 1, "上書きOFF衝突が保留として記録されること")
        AssertTrue(File.Exists(Path.Combine(outDir, "memo.txt")), "非画像TXTは固定出力先に残ること")
        AssertTrue(File.Exists(Path.Combine(outDir, "nested", "IMG_3002.JPG")), "サブフォルダ内画像はスキャン対象外として残ること")

        ' 2) 上書きONで再実行
        Dim moveOnRes As Step3SweepResult = WorkflowStepsService.ExecuteStep3MoveFromOutputFolder(outDir, devDate, cfg, allowOverwrite:=True, fileCache:=cache)
        AssertTrue(moveOnRes.MovedToDevCount = 1, "上書きON時はIMG_3001.JPGが上書き移動されること")
        AssertEqual("new_dev_1", File.ReadAllText(Path.Combine(devDate, "IMG_3001.JPG")), "上書き移動後に新しい内容へ差し替わること")
        AssertTrue(Not File.Exists(Path.Combine(outDir, "IMG_3001.JPG")), "移動元からIMG_3001.JPGが移動済みであること")

        ' 3) 同一フォルダガード検証
        Dim sameCache As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Dim sameRes As Step3SweepResult = WorkflowStepsService.ExecuteStep3MoveFromOutputFolder(devDate, devDate, cfg, allowOverwrite:=True, fileCache:=sameCache)
        AssertTrue(sameRes.MovedToDevCount = 0 AndAlso sameRes.Logs.Count = 1, "固定出力先と現像後が同一パスの場合は移動せずスキップログが記録されること")

        ' 4) 2段パイプライン検証（ON: 固定出力先→現像後→子フォルダ01へ直列仕分け / OFF: 固定出力先には触れない）
        File.WriteAllText(Path.Combine(outDir, "IMG_3002_1.JPG"), "pipeline_img")
        Dim offPipeRes As Step3SweepResult = WorkflowStepsService.ExecuteStep3PipelineOnce(devDate, rawDate, cfg, allowOverwrite:=True, moveFromOutputFolder:=False, fileCache:=cache)
        AssertTrue(offPipeRes.MovedToDevCount = 0 AndAlso File.Exists(Path.Combine(outDir, "IMG_3002_1.JPG")), "自動移動OFF時は固定出力先の画像に触れないこと")
        AssertTrue(File.Exists(Path.Combine(devDate, "01", "IMG_3001.JPG")), "自動移動OFFでも現像後直下の既存画像は従来通り仕分けされること")

        Dim onPipeRes As Step3SweepResult = WorkflowStepsService.ExecuteStep3PipelineOnce(devDate, rawDate, cfg, allowOverwrite:=True, moveFromOutputFolder:=True, fileCache:=cache)
        AssertTrue(onPipeRes.MovedToDevCount = 1 AndAlso onPipeRes.MovedCount = 1, "自動移動ON時は移動(1件)→仕分け(1件)が1サイクルで完結すること")
        AssertTrue(File.Exists(Path.Combine(devDate, "01", "IMG_3002_1.JPG")), "固定出力先のIMG_3002_1.JPGが01子フォルダまで直列移動されること")
        AssertTrue(Not File.Exists(Path.Combine(outDir, "IMG_3002_1.JPG")), "パイプライン完了後に固定出力先から画像が移動済みであること")
    End Sub

    Private Sub TestLuminarNeoLauncherAndConfigRoundTrip(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "luminar_launcher_test")
        Dim dateKey As String = "2026_12_11"
        Dim rawDate As String = Path.Combine(cfg.RawSaveRoot, dateKey)
        Dim impDate As String = Path.Combine(cfg.ImportRoot1, dateKey)
        Dim outDir As String = Path.Combine(sandbox, "luminar_launcher_test", "FixedOut")
        Dim fakeExe As String = Path.Combine(sandbox, "luminar_launcher_test", "Luminar Neo.exe")
        Directory.CreateDirectory(impDate)
        Directory.CreateDirectory(outDir)
        File.WriteAllText(fakeExe, "dummy_exe")

        ' 1) RAWが無い場合は取込元へフォールバック
        Dim fallbackTarget As Tuple(Of String, String) = LuminarNeoLauncherService.ResolveTargetFolder(rawDate, impDate)
        AssertEqual(impDate, fallbackTarget.Item1, "RAW未存在時は取込元フォルダへフォールバックすること")
        AssertEqual("取込元", fallbackTarget.Item2, "フォールバック時のソース種別が取込元であること")

        ' 2) RAWが存在する場合はRAWを最優先
        Directory.CreateDirectory(rawDate)
        Dim rawTarget As Tuple(Of String, String) = LuminarNeoLauncherService.ResolveTargetFolder(rawDate, impDate)
        AssertEqual(rawDate, rawTarget.Item1, "RAW存在時はRAWフォルダが最優先されること")
        AssertEqual("RAW", rawTarget.Item2, "RAW優先時のソース種別がRAWであること")

        ' 3) 実行ファイル解決＋起動補助（プロセス実起動スキップ＆クリップボードモック）
        AssertEqual(fakeExe, LuminarNeoLauncherService.ResolveExecutablePath(fakeExe), "設定EXEパスが最優先で解決されること")
        cfg.LuminarNeoExePath = fakeExe
        cfg.DevelopOutputFolder = outDir
        cfg.AutoMoveFromOutputFolder = True

        Dim copiedPath As String = ""
        Dim launchRes As LuminarNeoLaunchResult = LuminarNeoLauncherService.LaunchForDateFolder(
            rawDate,
            impDate,
            cfg,
            copyPathToClipboard:=True,
            clipboardSetter:=Sub(txt) copiedPath = txt,
            skipProcessStart:=True)

        AssertTrue(launchRes.Success, "Luminar Neo 起動補助が成功すること")
        AssertEqual(rawDate, launchRes.TargetFolder, "対象フォルダがRAW日付フォルダであること")
        AssertEqual(fakeExe, launchRes.ExePath, "解決済みEXEパスが一致すること")
        AssertTrue(launchRes.CopiedToClipboard AndAlso String.Equals(copiedPath, rawDate, StringComparison.Ordinal), "対象フォルダパスがクリップボードへコピーされること")

        Dim launchPsi As System.Diagnostics.ProcessStartInfo = LuminarNeoLauncherService.BuildLaunchProcessStartInfo(fakeExe)
        AssertEqual(fakeExe, launchPsi.FileName, "Luminar Neo 起動 ProcessStartInfo の FileName が一致すること")
        AssertEqual("", launchPsi.Arguments, "フォルダ引数渡しエラー防止のため Arguments が空であること")

        ' 4) ConfigService ラウンドトリップ（DevelopOutputFolder / AutoMoveFromOutputFolder / LuminarNeoExePath）
        ConfigService.Save(cfg)
        Dim reloaded As AppConfig = ConfigService.Load(cfg.IniPath)
        AssertEqual(outDir, reloaded.DevelopOutputFolder, "[Paths] DevelopOutputFolder が保存・復元されること")
        AssertTrue(reloaded.AutoMoveFromOutputFolder, "[Step3] AutoMoveFromOutputFolder が保存・復元されること")
        AssertEqual(fakeExe, reloaded.LuminarNeoExePath, "[Paths] LuminarNeoExePath が保存・復元されること")
    End Sub

    Private Sub TestFolderInfoTipServiceAndSafety(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "infotip_test")
        Dim dateKey As String = "2026_12_14"
        Dim devDate As String = Path.Combine(cfg.DevelopedRoot, dateKey)
        Dim devChild As String = Path.Combine(devDate, "01")
        Dim impChild As String = Path.Combine(cfg.ImportRoot1, dateKey, "01")
        Directory.CreateDirectory(devChild)
        Directory.CreateDirectory(impChild)

        ' 1) 既存アイコン設定入り desktop.ini を用意し、InfoTip追記時に他設定が保護されることを検証
        Dim customIni As String = Path.Combine(devChild, FolderInfoTipService.DesktopIniFileName)
        File.WriteAllText(customIni, "[.ShellClassInfo]" & ControlChars.CrLf & "IconResource=C:\Windows\System32\shell32.dll,4" & ControlChars.CrLf & "[ViewState]" & ControlChars.CrLf & "Mode=1" & ControlChars.CrLf, Encoding.UTF8)

        SceneService.WriteFile(devDate, New SceneDocument() With {.Category = "イベント", .EventName = "冬フェス"})
        Dim doc As New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Category = "",
            .EventName = "",
            .IsSent = True,
            .SentStatus = "送付済み",
            .MegaLink = "https://mega.nz/folder/abc#key",
            .GigaFileLink = "https://10.gigafile.nu/xyz",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "山田花子", .CostumeOrChar = "フリーレン", .XAccount = "@hanako"}
            }
        }

        ' 2) FolderPairService.SavePhotoInfoAndSyncLedger 経由でペア両フォルダの desktop.ini が自動生成されること
        Dim pair As FolderPair = FolderPairService.ResolvePairedFolders(devChild, cfg)
        FolderPairService.SavePhotoInfoAndSyncLedger(doc, pair, cfg)

        AssertTrue(File.Exists(customIni), "現像後フォルダに desktop.ini が存在すること")
        Dim impIni As String = Path.Combine(impChild, FolderInfoTipService.DesktopIniFileName)
        AssertTrue(File.Exists(impIni), "ペアの取込元フォルダにも desktop.ini が自動反映されること")

        Dim rawBytes As Byte() = File.ReadAllBytes(customIni)
        AssertTrue(rawBytes.Length >= 2 AndAlso rawBytes(0) = &HFF AndAlso rawBytes(1) = &HFE, "desktop.ini が UTF-16 LE BOM で出力されること")
        Dim iniText As String = Encoding.Unicode.GetString(rawBytes, 2, rawBytes.Length - 2)
        AssertTrue(iniText.Contains("IconResource=C:\Windows\System32\shell32.dll,4"), "既存の IconResource 設定が保持されること")
        AssertTrue(iniText.Contains("[ViewState]"), "他の INI セクションが保持されること")
        AssertTrue(iniText.Contains("InfoTip=") AndAlso iniText.Contains("山田花子（フリーレン）") AndAlso iniText.Contains("送付済み(MEGA/ギガ便)") AndAlso iniText.Contains("冬フェス"), "InfoTipにモデル名・衣装・送付状況・scene補完イベント名が含まれること")

        ' 3) ZIP除外判定と RemoveInfoTip の挙動検証
        AssertTrue(FolderInfoTipService.IsSystemMetadataFile(customIni), "desktop.ini がシステムメタデータとしてZIP除外判定されること")
        AssertTrue(Not FolderInfoTipService.IsSystemMetadataFile(Path.Combine(devChild, "IMG_0001.JPG")), "通常画像は除外されないこと")

        ' 他キーが残るフォルダでは desktop.ini 自体は残り InfoTip のみ消える
        AssertTrue(FolderInfoTipService.RemoveInfoTip(devChild), "RemoveInfoTip が成功すること")
        AssertTrue(File.Exists(customIni), "IconResource が残るため desktop.ini は削除されないこと")
        Dim afterRemoveBytes As Byte() = File.ReadAllBytes(customIni)
        Dim afterRemoveText As String = Encoding.Unicode.GetString(afterRemoveBytes, 2, afterRemoveBytes.Length - 2)
        AssertTrue(Not afterRemoveText.Contains("InfoTip=") AndAlso afterRemoveText.Contains("IconResource="), "InfoTip のみ除去され IconResource が保持されること")

        ' InfoTip のみのフォルダでは desktop.ini ごと綺麗に片付く
        AssertTrue(FolderInfoTipService.RemoveInfoTip(impChild), "InfoTipのみのフォルダからRemoveInfoTip成功")
        AssertTrue(Not File.Exists(impIni), "他に設定が無い desktop.ini は削除されること")

        ' 4) 一括反映 SyncAllFoldersUnderConfig（写真情報.txt + scene.txt 日付フォルダ）
        Dim syncRes As FolderInfoTipSyncResult = FolderInfoTipService.SyncAllFoldersUnderConfig(cfg)
        AssertTrue(syncRes.UpdatedCount >= 3 AndAlso syncRes.ErrorCount = 0, "一括反映で現像後・取込元・日付sceneフォルダがすべて更新されること")
        AssertTrue(File.Exists(Path.Combine(devDate, FolderInfoTipService.DesktopIniFileName)), "scene.txt のみの日付フォルダにも desktop.ini が反映されること")

        ' 5) MoveDirectorySafe の desktop.ini / ReadOnly フォルダ安全移動検証
        Dim moveDst As String = Path.Combine(sandbox, "infotip_moved_dst", dateKey)
        FolderInfoTipService.ClearAttributesRecursive(devDate)
        ' 再度 desktop.ini 付与した状態で CopyDirectoryRecursive + ClearAttributesRecursive を通す
        FolderInfoTipService.SyncAllFoldersUnderConfig(cfg)
        MasterStageService.CopyDirectoryRecursive(devDate, moveDst)
        FolderInfoTipService.ClearAttributesRecursive(devDate)
        Directory.Delete(devDate, True)
        AssertTrue(Not Directory.Exists(devDate) AndAlso File.Exists(Path.Combine(moveDst, "01", FolderInfoTipService.DesktopIniFileName)), "desktop.ini 付きのフォルダコピー＆元フォルダ削除が安全に完了すること")

        ' 6) ConfigService ラウンドトリップ（[Explorer] EnableFolderInfoTip）
        cfg.EnableFolderInfoTip = False
        ConfigService.Save(cfg)
        Dim reloaded As AppConfig = ConfigService.Load(cfg.IniPath)
        AssertTrue(Not reloaded.EnableFolderInfoTip, "[Explorer] EnableFolderInfoTip=False が保存・復元されること")
    End Sub

    Private NotInheritable Class TestDummyResidentTask
        Implements IResidentBackgroundTask

        Private ReadOnly _id As String
        Private ReadOnly _enabled As Boolean
        Private ReadOnly _shouldThrow As Boolean
        Public Property RunCount As Integer = 0

        Public Sub New(id As String, enabled As Boolean, Optional shouldThrow As Boolean = False)
            _id = id
            _enabled = enabled
            _shouldThrow = shouldThrow
        End Sub

        Public ReadOnly Property TaskId As String Implements IResidentBackgroundTask.TaskId
            Get
                Return _id
            End Get
        End Property

        Public ReadOnly Property DisplayName As String Implements IResidentBackgroundTask.DisplayName
            Get
                Return _id
            End Get
        End Property

        Public ReadOnly Property IntervalSeconds As Integer Implements IResidentBackgroundTask.IntervalSeconds
            Get
                Return 60
            End Get
        End Property

        Public Function IsEnabled(cfg As AppConfig) As Boolean Implements IResidentBackgroundTask.IsEnabled
            Return _enabled AndAlso cfg IsNot Nothing AndAlso cfg.EnableResidentMode
        End Function

        Public Function ExecuteTickAsync(cfg As AppConfig, ct As CancellationToken) As Task Implements IResidentBackgroundTask.ExecuteTickAsync
            If _shouldThrow Then
                Throw New InvalidOperationException("simulated background task failure")
            End If
            RunCount += 1
            Return Task.CompletedTask
        End Function
    End Class

    Private Sub TestResidentModeAndBackgroundHost(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "resident_test")

        ' 1) [Resident] 既定値と ConfigService ラウンドトリップ（常駐OFF切替含む）
        AssertTrue(cfg.EnableResidentMode, "既定で EnableResidentMode=True であること")
        AssertTrue(cfg.StartWithWindows, "既定で StartWithWindows=True であること")
        AssertTrue(cfg.ShowTrayBalloon, "既定で ShowTrayBalloon=True であること")

        cfg.EnableResidentMode = False
        cfg.StartWithWindows = False
        cfg.ShowTrayBalloon = False
        ConfigService.Save(cfg)

        Dim reloadedOff As AppConfig = ConfigService.Load(cfg.IniPath)
        AssertTrue(Not reloadedOff.EnableResidentMode, "[Resident] EnableResidentMode=False が保存・復元されること")
        AssertTrue(Not reloadedOff.StartWithWindows, "[Resident] StartWithWindows=False が保存・復元されること")
        AssertTrue(Not reloadedOff.ShowTrayBalloon, "[Resident] ShowTrayBalloon=False が保存・復元されること")

        ' 2) Windows スタートアップ起動コマンド生成（--tray 付き・引用符保護）
        Dim startupCmd As String = OsRegistrationService.BuildWindowsStartupCommand("D:\PhotoTools\PhotoTools.exe")
        AssertEqual("""D:\PhotoTools\PhotoTools.exe"" --tray", startupCmd, "HKCU Run 用コマンドが --tray 付きで生成されること")
        AssertEqual("", OsRegistrationService.BuildWindowsStartupCommand("   "), "空パスでは空文字を返すこと")

        ' 3) InstallStateService の EnableWindowsStartup 永続化
        Dim statePath As String = Path.Combine(sandbox, "resident_install_state.json")
        Dim st As New InstallState() With {
            .SetupCompleted = True,
            .LastRegisteredExePath = "D:\PhotoTools\PhotoTools.exe",
            .EnableWindowsStartup = False
        }
        InstallStateService.SaveState(st, statePath)
        Dim loadedSt As InstallState = InstallStateService.LoadState(statePath)
        AssertTrue(loadedSt.SetupCompleted AndAlso Not loadedSt.EnableWindowsStartup, "InstallState.EnableWindowsStartup=False が保存・復元されること")
        InstallStateService.RecordManualToggle("D:\PhotoTools\PhotoTools.exe", stateFilePath:=statePath, enableWindowsStartup:=True)
        AssertTrue(InstallStateService.LoadState(statePath).EnableWindowsStartup, "RecordManualToggle で EnableWindowsStartup=True へ更新できること")

        ' 4) ResidentBackgroundHost: タスク登録・重複防止・障害隔離・設定リロード・起動/停止
        cfg.EnableResidentMode = True
        Dim okTask As New TestDummyResidentTask("task-ok", enabled:=True)
        Dim disabledTask As New TestDummyResidentTask("task-disabled", enabled:=False)
        Dim failTask As New TestDummyResidentTask("task-fail", enabled:=True, shouldThrow:=True)

        Using host As New ResidentBackgroundHost(cfg)
            host.RegisterDefaultTasks()
            host.RegisterTask(okTask)
            host.RegisterTask(okTask) ' 重複IDは無視されること
            host.RegisterTask(disabledTask)
            host.RegisterTask(failTask)
            AssertTrue(host.RegisteredTasks.Count = 4, "既定1件 + 独自3件（重複除外）= 4件が登録されていること")

            Dim executedCount As Integer = host.TriggerAllEnabledNowAsync().GetAwaiter().GetResult()
            AssertTrue(okTask.RunCount = 1, "有効なバックグラウンドタスクが実行されること")
            AssertTrue(disabledTask.RunCount = 0, "無効なタスクはスキップされること")
            AssertTrue(executedCount = 2, "例外発生タスクを隔離し、正常な2タスク(既定+okTask)が完走すること")

            ' 常駐OFF設定へ動的リロード後は実行されないこと
            cfg.EnableResidentMode = False
            host.ReloadConfig(cfg)
            host.TriggerAllEnabledNowAsync().GetAwaiter().GetResult()
            AssertTrue(okTask.RunCount = 1, "ReloadConfig 後に IsEnabled=False となったタスクが停止すること")

            ' Start / StopHost の正常ライフサイクル
            cfg.EnableResidentMode = True
            host.Start(cfg)
            AssertTrue(host.IsRunning, "Start 後に IsRunning=True であること")
            host.StopHost()
            AssertTrue(Not host.IsRunning, "StopHost 後に IsRunning=False であること")
        End Using
    End Sub

    Private Sub TestSameDayFolderNavigation(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "sameday_nav_test")
        Dim dateKey As String = "2026_10_15"

        Dim devDateDir As String = Path.Combine(cfg.DevelopedRoot, dateKey)
        Dim impDateDir As String = Path.Combine(cfg.ImportRoot2, dateKey)
        Directory.CreateDirectory(devDateDir)
        Directory.CreateDirectory(impDateDir)

        ' Dev と Import に跨がる子・孫フォルダ＋自然順テスト (01, 2, 10)＋除外フォルダ (.hidden, backup)
        Dim dev01 As String = Path.Combine(devDateDir, "01_モデルA")
        Dim dev01Sub1 As String = Path.Combine(dev01, "01_衣装1")
        Dim dev01Sub2 As String = Path.Combine(dev01, "02_衣装2")
        Dim imp01 As String = Path.Combine(impDateDir, "01_モデルA")
        Dim imp02Only As String = Path.Combine(impDateDir, "2_モデルB")
        Dim dev10 As String = Path.Combine(devDateDir, "10_モデルC")
        Dim dotDir As String = Path.Combine(devDateDir, ".cache")
        Dim backupDir As String = Path.Combine(devDateDir, "backup")

        Directory.CreateDirectory(dev01Sub1)
        Directory.CreateDirectory(dev01Sub2)
        Directory.CreateDirectory(imp01)
        Directory.CreateDirectory(imp02Only)
        Directory.CreateDirectory(dev10)
        Directory.CreateDirectory(dotDir)
        Directory.CreateDirectory(backupDir)

        ' photo_info.txt の状態パターンを設定（送付済 / 入力済 / 未入力）
        Dim docSent As New PhotoInfoDocument() With {
            .ShootDate = "2026-10-15",
            .Category = "イベント",
            .IsSent = True,
            .HasExplicitSentStatus = True
        }
        docSent.Persons.Add(New PersonEntry() With {.Name = "モデルA"})
        PhotoInfoService.Write(docSent, Path.Combine(dev01, PhotoInfoService.PhotoInfoFileName))

        Dim docEntered As New PhotoInfoDocument() With {
            .ShootDate = "2026-10-15",
            .Category = "イベント",
            .IsSent = False,
            .HasExplicitSentStatus = True
        }
        docEntered.Persons.Add(New PersonEntry() With {.Name = "モデルB"})
        PhotoInfoService.Write(docEntered, Path.Combine(imp02Only, PhotoInfoService.PhotoInfoFileName))

        ' 1) 子フォルダ起点での列挙（Dev優先統合・自然順・子→孫階層・隠し/backup除外）
        Dim pair01 As FolderPair = FolderPairService.ResolvePairedFolders(dev01, cfg)
        Dim list As List(Of SameDayFolderItem) = FolderPairService.EnumerateSameDayFolders(pair01, cfg)

        AssertEqual(5, list.Count, "子3件 + 孫2件 = 計5件が列挙されること（.cache と backup は除外）")
        AssertEqual("01_モデルA", list(0).RelativeSubPath, "1番目が 01_モデルA であること")
        AssertEqual("01_モデルA\01_衣装1", list(1).RelativeSubPath, "2番目が 01_モデルA の孫 01_衣装1 であること")
        AssertEqual("01_モデルA\02_衣装2", list(2).RelativeSubPath, "3番目が 01_モデルA の孫 02_衣装2 であること")
        AssertEqual("2_モデルB", list(3).RelativeSubPath, "4番目が自然順で 2_モデルB (Importのみ存在) であること")
        AssertEqual("10_モデルC", list(4).RelativeSubPath, "5番目が自然順で 10_モデルC であること")

        ' Dev優先解決＆階層深さ＆ステータス検証
        AssertEqual(ConfigService.NormalizeDirPath(dev01), list(0).FullPath, "Dev/Import両存在フォルダはDevパス優先であること")
        AssertEqual(ConfigService.NormalizeDirPath(imp02Only), list(3).FullPath, "Importのみ存在フォルダも列挙されること")
        AssertEqual(1, list(0).Depth, "子フォルダの深さが1であること")
        AssertEqual(2, list(1).Depth, "孫フォルダの深さが2であること")
        AssertTrue(list(0).IsSent AndAlso list(0).HasModelName, "送付済フォルダの状態が取得されること")
        AssertTrue(Not list(3).IsSent AndAlso list(3).HasModelName, "入力済・未送付フォルダの状態が取得されること")
        AssertTrue(Not list(4).HasPhotoInfo AndAlso Not list(4).HasModelName, "未入力フォルダの状態が取得されること")

        ' 2) 現在インデックス解決とラベル整形検証
        AssertEqual(0, FolderPairService.FindSameDayFolderIndex(list, pair01, dev01), "01_モデルA の現在インデックスが 0 であること")
        Dim pairSub2 As FolderPair = FolderPairService.ResolvePairedFolders(dev01Sub2, cfg)
        AssertEqual(2, FolderPairService.FindSameDayFolderIndex(list, pairSub2, dev01Sub2), "孫フォルダの現在インデックスが 2 であること")

        Dim lbl0 As String = FolderPairService.FormatSameDayFolderLabel(list(0), 0, list.Count)
        Dim lbl1 As String = FolderPairService.FormatSameDayFolderLabel(list(1), 1, list.Count)
        Dim lbl3 As String = FolderPairService.FormatSameDayFolderLabel(list(3), 3, list.Count)
        Dim lbl4 As String = FolderPairService.FormatSameDayFolderLabel(list(4), 4, list.Count)
        AssertTrue(lbl0.StartsWith("[1/5]") AndAlso lbl0.Contains("[送付済]"), "送付済ラベル形式が正しいこと: " & lbl0)
        AssertTrue(lbl1.Contains("└ 01_モデルA\01_衣装1") AndAlso lbl1.Contains("[未入力]"), "孫フォルダのインデント・未入力ラベルが正しいこと: " & lbl1)
        AssertTrue(lbl3.Contains("[入力済]"), "入力済ラベル形式が正しいこと: " & lbl3)
        AssertTrue(lbl4.Contains("[未入力]"), "未入力ラベル形式が正しいこと: " & lbl4)

        ' 3) 日付フォルダ直下モードでは先頭に日付ルート項目が含まれること
        Dim pairDateRoot As FolderPair = FolderPairService.ResolvePairedFolders(devDateDir, cfg)
        Dim listWithRoot As List(Of SameDayFolderItem) = FolderPairService.EnumerateSameDayFolders(pairDateRoot, cfg)
        AssertEqual(6, listWithRoot.Count, "日付ルートモード時は先頭に日付フォルダを含め6件であること")
        AssertTrue(listWithRoot(0).IsDateRoot AndAlso listWithRoot(0).Depth = 0, "先頭項目が日付ルートであること")
        AssertEqual(0, FolderPairService.FindSameDayFolderIndex(listWithRoot, pairDateRoot, devDateDir), "日付ルートの現在インデックスが 0 であること")
    End Sub

    Private Sub TestSqliteFoundationBackupAndRestore(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "sqlite_foundation_test")
        SqliteDbService.EnsureDatabaseReady(cfg)

        Dim st As DbStatusSummary = SqliteDbService.GetStatusSummary(cfg)
        AssertTrue(st.Exists AndAlso File.Exists(cfg.DatabasePath), "data\\phototools.db が初期化・生成されること")
        AssertTrue(st.SchemaVersion >= 1, "スキーマバージョンが設定されていること")

        ' メタデータ書き込み＆日次バックアップ作成
        SqliteDbService.SetMetaValue(cfg, "unit_test_marker", "before_change")
        Dim daily1 As DbBackupResult = SqliteBackupService.EnsureDailyBackup(cfg)
        AssertTrue(daily1.Success AndAlso Not daily1.SkippedAlreadyExists AndAlso File.Exists(daily1.BackupFilePath), "初回の1日1回バックアップが作成されること")

        Dim daily2 As DbBackupResult = SqliteBackupService.EnsureDailyBackup(cfg)
        AssertTrue(daily2.Success AndAlso daily2.SkippedAlreadyExists, "同日2回目の起動時は重複バックアップをスキップすること")

        ' 7世代保持の整理検証（9ファイル作成 → 最新7ファイルのみ残る）
        Directory.CreateDirectory(cfg.DbBackupDir)
        For idx As Integer = 1 To 9
            Dim dummyBk As String = Path.Combine(cfg.DbBackupDir, String.Format("phototools_2025010{0}.db", idx))
            File.Copy(daily1.BackupFilePath, dummyBk, overwrite:=True)
            File.SetLastWriteTimeUtc(dummyBk, DateTime.UtcNow.AddDays(-20 + idx))
        Next
        Dim pruned As Integer = SqliteBackupService.PruneOldBackups(cfg.DbBackupDir, 7)
        AssertTrue(pruned >= 2, "7世代超過の旧バックアップが自動整理されること")
        AssertTrue(SqliteBackupService.ListBackupFiles(cfg).Count <= 7, "整理後のバックアップが7世代以内であること")

        ' 不正ファイルでの復元拒否検証（ヘッダー破損ファイル）
        Dim badFile As String = Path.Combine(sandbox, "corrupt_backup.db")
        File.WriteAllText(badFile, "not-a-valid-sqlite-database", Encoding.UTF8)
        Dim badRestore As DbBackupResult = SqliteBackupService.RestoreFromBackup(cfg, badFile)
        AssertTrue(Not badRestore.Success AndAlso Not String.IsNullOrWhiteSpace(badRestore.ErrorMessage), "破損ファイルからの復元が整合性チェックで拒否されること")

        ' DB変更後に正常バックアップから復元できることを検証
        SqliteDbService.SetMetaValue(cfg, "unit_test_marker", "after_change")
        AssertEqual("after_change", SqliteDbService.GetMetaValue(cfg, "unit_test_marker"), "DB変更後のメタ値が反映されていること")

        Dim okRestore As DbBackupResult = SqliteBackupService.RestoreFromBackup(cfg, daily1.BackupFilePath)
        AssertTrue(okRestore.Success, "正常なバックアップからの復元が成功すること: " & okRestore.ErrorMessage)
        AssertEqual("before_change", SqliteDbService.GetMetaValue(cfg, "unit_test_marker"), "復元後にバックアップ時点のデータへ戻っていること")
    End Sub

    Private Sub TestSqliteMigrationHybridSyncAndTemplates(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "sqlite_migration_test")
        Dim dateKey As String = "2026_11_20"
        Dim devDate As String = Path.Combine(cfg.DevelopedRoot, dateKey)
        Dim devChild As String = Path.Combine(devDate, "01")
        Dim impChild As String = Path.Combine(cfg.ImportRoot1, dateKey, "01")
        Dim rawChild As String = Path.Combine(cfg.RawSaveRoot, dateKey, "01")
        Directory.CreateDirectory(devChild)
        Directory.CreateDirectory(impChild)
        Directory.CreateDirectory(rawChild)

        ' 取込 4枚 + RAW 3枚 + 現像後 2枚 + scene.txt + 写真情報.txt を用意
        File.WriteAllText(Path.Combine(impChild, "IMG_0001.JPG"), "i1")
        File.WriteAllText(Path.Combine(impChild, "IMG_0002.JPG"), "i2")
        File.WriteAllText(Path.Combine(impChild, "IMG_0003.JPG"), "i3")
        File.WriteAllText(Path.Combine(impChild, "IMG_0004.JPG"), "i4")
        File.WriteAllText(Path.Combine(rawChild, "IMG_0001.CR3"), "r1")
        File.WriteAllText(Path.Combine(rawChild, "IMG_0002.CR3"), "r2")
        File.WriteAllText(Path.Combine(rawChild, "IMG_0003.CR3"), "r3")
        File.WriteAllText(Path.Combine(devChild, "IMG_0001.JPG"), "d1")
        File.WriteAllText(Path.Combine(devChild, "IMG_0002.JPG"), "d2")

        SceneService.WriteFile(devDate, New SceneDocument() With {.Category = "イベント", .EventName = "秋コスプレフェス"})
        Dim infoDoc As New PhotoInfoDocument() With {
            .ShootDate = "2026-11-20",
            .Category = "イベント",
            .EventName = "秋コスプレフェス",
            .IsSent = False,
            .HasExplicitSentStatus = True,
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "鈴原みゆ", .XAccount = "@miyu_cos", .CostumeOrChar = "フリーレン（葬送のフリーレン）"}
            }
        }
        PhotoInfoService.Write(infoDoc, Path.Combine(devChild, PhotoInfoService.PhotoInfoFileName))

        ' 既存 Excel に「未接続外付けドライブ想定」の過去行を1件用意（オフライン保護検証用）
        ExcelLedgerService.WriteRows(cfg.ExcelPath, New List(Of LedgerRow)() From {
            New LedgerRow() With {
                .ShootDate = "2024_08_12",
                .Category = "個撮",
                .EventName = "夏スタジオ",
                .ModelName = "過去モデル",
                .XAccount = "@past_model",
                .CostumeOrChar = "制服",
                .SentStatus = "送付済み",
                .RelativePath = "2024_08_12\01",
                .FolderName = "01",
                .DevBaseFolder = "Z:\OfflineArchiveDrive\Dev",
                .PersonIndex = "1"
            }
        })

        ' 既存 message_templates.json と x_history.json を用意
        Dim legacyStore As New MessageTemplateStore() With {
            .Templates = New List(Of MessageTemplateItem)() From {
                New MessageTemplateItem() With {.Id = "tpl_custom", .Name = "カスタム移行テンプレ", .Category = "個撮", .IsDefault = True, .Body = "{名前}様 テスト本文"}
            },
            .MegaCommentPresets = MessageTemplateService.GetDefaultMegaCommentPresets(),
            .DefaultMegaCommentId = "mega_normal"
        }
        MessageTemplateService.SaveStore(cfg.MessageTemplatesPath, legacyStore)
        XHistoryService.UpsertHistory(cfg.XHistoryPath, "履歴モデル", "@hist_user", "2026_11_20", "メイド")

        ' 1) 初回非破壊自動移行
        Dim migRes As DbMigrationResult = DbMigrationService.EnsureInitializedAndMigrated(cfg)
        AssertTrue(migRes.Executed, "初回自動移行が実行されること")
        AssertTrue(File.Exists(cfg.MessageTemplatesPath), "元ファイル message_templates.json が削除されず保持されること")
        AssertTrue(File.Exists(cfg.ExcelPath), "元ファイル 写真管理一覧.xlsx が削除されず保持されること")

        ' 2) 写真枚数キャッシュ検証（取込=4, RAW=3, Dev=2）および開いた時/再スキャン時のディスク再集計検証
        Dim cacheList As List(Of StageDateRecord) = SqliteDbService.QueryStageDateRecordsFromCache(PhotoStage.Completed, cfg)
        AssertTrue(cacheList.Count >= 1, "SQLite キャッシュから完了後ステージ一覧を取得できること")
        Dim foundRec As StageDateRecord = cacheList.Find(Function(x) x.DateKey = dateKey)
        AssertTrue(foundRec IsNot Nothing, "2026_11_20 がキャッシュ一覧に含まれること")
        AssertEqual(4, foundRec.ImportPhotoCount, "取込写真枚数キャッシュが4枚であること")
        AssertEqual(3, foundRec.RawPhotoCount, "RAW写真枚数キャッシュが3枚であること")
        AssertEqual(2, foundRec.DevPhotoCount, "現像後写真枚数キャッシュが2枚であること")
        AssertEqual(1, foundRec.UnsentFolderCount, "未送付フォルダ件数が1件であること")

        ' ディスクに取込画像を1枚追加して RefreshStageRecordCountsFromDisk で最新化されること＆オフライン行は維持されること
        File.WriteAllText(Path.Combine(impChild, "IMG_0005.JPG"), "i5")
        Dim offlineDummy As New StageDateRecord() With {
            .DateKey = "2024_08_12",
            .ImportPath = "Z:\OfflineArchiveDrive\Imp\2024_08_12",
            .ImportPhotoCount = 77
        }
        FolderCountCacheService.RefreshStageRecordCountsFromDisk(New List(Of StageDateRecord)() From {foundRec, offlineDummy}, cfg)
        AssertEqual(5, foundRec.ImportPhotoCount, "実フォルダ再集計で取込写真枚数が5枚へ更新されること")
        AssertEqual(77, offlineDummy.ImportPhotoCount, "未接続ドライブの取込枚数キャッシュが0で上書きされず維持されること")

        ' 3) オフライン保護検証（未接続ドライブ上の2024_08_12レコードが削除されず保全されること）
        Dim offlineRows As List(Of LedgerRow) = SqliteDbService.QueryLedgerRows(cfg, New DbLedgerSearchFilter() With {.Keyword = "過去モデル"})
        AssertTrue(offlineRows.Count = 1, "未接続外付けドライブの過去レコードが再スキャン後も削除されず検索できること")

        ' 4) 定型文テンプレートの SQLite 読み書き往復
        Dim loadedTpl As MessageTemplateStore = MessageTemplateService.LoadStore(cfg)
        AssertTrue(loadedTpl.Templates.Exists(Function(t) t.Name = "カスタム移行テンプレ"), "message_templates.json が SQLite へ自動移行されていること")
        loadedTpl.Templates.Add(New MessageTemplateItem() With {.Id = "tpl_db_only", .Name = "DB新規テンプレ", .Category = "イベント", .IsDefault = False, .Body = "DB保存確認"})
        MessageTemplateService.SaveStore(cfg, loadedTpl)
        Dim reloadedTpl As MessageTemplateStore = MessageTemplateService.LoadStore(cfg)
        AssertTrue(reloadedTpl.Templates.Exists(Function(t) t.Name = "DB新規テンプレ"), "SQLite へ保存した定型文が再読込できること")

        ' 5) ハイブリッド保存＆Excelロック時の保留フラグ制御と再同期
        HybridSyncService.MarkExcelSyncPending(cfg, True)
        AssertTrue(HybridSyncService.HasPendingExcelSync(cfg), "保留フラグONが検知されること")
        AssertTrue(HybridSyncService.TryFlushPendingExcelSync(cfg), "Excel非ロック時に保留同期が自動消化されること")
        AssertTrue(Not HybridSyncService.HasPendingExcelSync(cfg), "消化後に保留フラグがクリアされること")
    End Sub

    Private Sub TestModelAliasMergeCrossSearchAndDeliveryLogs(sandbox As String)
        Dim cfg As AppConfig = CreateSandboxConfig(sandbox, "sqlite_model_delivery_test")
        SqliteDbService.EnsureDatabaseReady(cfg)

        Dim d1 As String = "2026_05_01"
        Dim d2 As String = "2026_10_01"
        Dim f1 As String = Path.Combine(cfg.DevelopedRoot, d1, "01")
        Dim f2 As String = Path.Combine(cfg.DevelopedRoot, d2, "01")
        Directory.CreateDirectory(f1)
        Directory.CreateDirectory(f2)

        ' 旧名義で1件目保存
        Dim doc1 As New PhotoInfoDocument() With {
            .ShootDate = "2026-05-01",
            .Category = "イベント",
            .EventName = "春イベント",
            .IsSent = False,
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "旧名さくら", .XAccount = "@old_sakura", .CostumeOrChar = "アスカ"}
            }
        }
        FolderPairService.SavePhotoInfoAndSyncLedger(doc1, FolderPairService.ResolvePairedFolders(f1, cfg), cfg)

        ' 新名義で2件目保存（別モデルとして登録される）
        Dim doc2 As New PhotoInfoDocument() With {
            .ShootDate = "2026-10-01",
            .Category = "個撮",
            .EventName = "秋スタジオ",
            .IsSent = True,
            .GigaFileLink = "https://10.gigafile.nu/sample123",
            .DlPassword = "1234",
            .GigaFileExpiry = "2026/10/15まで",
            .Persons = New List(Of PersonEntry)() From {
                New PersonEntry() With {.Name = "新名サクラ", .XAccount = "@new_sakura", .CostumeOrChar = "マキマ"}
            }
        }
        FolderPairService.SavePhotoInfoAndSyncLedger(doc2, FolderPairService.ResolvePairedFolders(f2, cfg), cfg)

        ' 送付履歴ログ自動記録（ギガファイル便＋メッセージ作成）
        Dim logged1 As Integer = DeliveryLogRepository.RecordDelivery(cfg, f2, "ギガファイル便", "https://10.gigafile.nu/sample123", "1234", "2026/10/15まで", "テスト送信")
        AssertTrue(logged1 >= 1, "delivery_logs へ送付履歴が記録されること")

        ' モデル一覧から旧名義・新名義を取得し名寄せ統合
        Dim modelsBefore As List(Of DbModelRecord) = ModelRepository.GetAllModels(cfg)
        Dim oldM As DbModelRecord = modelsBefore.Find(Function(m) m.DisplayName = "旧名さくら")
        Dim newM As DbModelRecord = modelsBefore.Find(Function(m) m.DisplayName = "新名サクラ")
        AssertTrue(oldM IsNot Nothing AndAlso newM IsNot Nothing AndAlso oldM.Id <> newM.Id, "統合前は2名のモデルレコードが存在すること")

        AssertTrue(ModelRepository.MergeModels(cfg, newM.Id, oldM.Id), "名寄せ統合が成功すること")

        ' 1) 旧名義・旧Xアカウントで横断検索しても統合後のモデル＆両撮影履歴がヒットすること
        Dim aliasHitModels As List(Of DbModelRecord) = ModelRepository.GetAllModels(cfg, "@old_sakura")
        AssertEqual(1, aliasHitModels.Count, "旧Xアカウントでモデルマスタ検索がヒットすること")
        AssertEqual("新名サクラ", aliasHitModels(0).DisplayName, "ヒットしたモデルが統合先であること")
        AssertEqual(2, aliasHitModels(0).ShootCount, "統合後の撮影回数が2回に合算されること")

        Dim ledgerAliasRows As List(Of LedgerRow) = SqliteDbService.QueryLedgerRows(cfg, New DbLedgerSearchFilter() With {.Keyword = "旧名さくら"})
        AssertEqual(2, ledgerAliasRows.Count, "台帳横断検索で旧名義を指定すると統合前後の全2件がヒットすること")

        ' 期間フィルタ検証
        Dim rangeRows As List(Of LedgerRow) = SqliteDbService.QueryLedgerRows(cfg, New DbLedgerSearchFilter() With {.DateFrom = "2026_09_01", .DateTo = "2026_12_31"})
        AssertEqual(1, rangeRows.Count, "期間フィルタで2026_10_01の1件のみ絞り込まれること")

        ' 2) モデル別過去履歴・送付ログ確認
        Dim history As List(Of DbModelHistoryItem) = ModelRepository.GetModelHistory(cfg, newM.Id)
        AssertEqual(2, history.Count, "統合後のモデル別過去撮影履歴が2件取得できること")

        Dim logs As List(Of DbDeliveryLogRecord) = DeliveryLogRepository.GetDeliveryLogs(cfg, modelId:=newM.Id)
        AssertTrue(logs.Count >= 1 AndAlso logs(0).Url = "https://10.gigafile.nu/sample123" AndAlso logs(0).Password = "1234", "モデル別の送付履歴ログ（URL・パスワード）が取得できること")

        ' 3) フォルダリネーム時の DB folder_key 追従検証
        SqliteDbService.UpdateFolderKeyAfterRename(d2 & "\01", d2 & "\新名サクラ_マキマ", Path.Combine(cfg.DevelopedRoot, d2, "新名サクラ_マキマ"), "", "", cfg)
        Dim renamedRows As List(Of LedgerRow) = SqliteDbService.QueryLedgerRows(cfg, New DbLedgerSearchFilter() With {.Keyword = "新名サクラ_マキマ"})
        AssertEqual(1, renamedRows.Count, "フォルダリネーム後に DB の folder_key / FolderName が追従更新されていること")
    End Sub

    Private Sub TestArchiveMoveProgressAndSafeCancel(sandbox As String)
        Dim root As String = Path.Combine(sandbox, "archive_progress_test")
        Dim cfg As New AppConfig() With {
            .ImportRoot2 = Path.Combine(root, "work_imp"),
            .RawSaveRoot2 = Path.Combine(root, "work_raw"),
            .ImportRoot1 = Path.Combine(root, "comp_imp"),
            .RawSaveRoot = Path.Combine(root, "comp_raw"),
            .DevelopedRoot = Path.Combine(root, "comp_dev"),
            .ImportArchiveRoot = Path.Combine(root, "arc_imp"),
            .RawArchiveRoot = Path.Combine(root, "arc_raw"),
            .DevelopedArchiveRoot = Path.Combine(root, "arc_dev"),
            .DataDir = Path.Combine(root, "data"),
            .ExcelPath = Path.Combine(root, "data", "ledger.xlsx")
        }

        Dim d1 As String = "2026_12_10"
        Dim impSrc As String = Path.Combine(cfg.ImportRoot1, d1)
        Dim subA As String = Path.Combine(impSrc, "01_modelA")
        Directory.CreateDirectory(subA)
        File.WriteAllBytes(Path.Combine(subA, "IMG_0001.JPG"), New Byte(4095) {})
        File.WriteAllBytes(Path.Combine(subA, "IMG_0002.JPG"), New Byte(8191) {})
        File.WriteAllBytes(Path.Combine(impSrc, "scene.txt"), Encoding.UTF8.GetBytes("【撮影区分】イベント"))

        ' 宛先を事前作成してファイル単位コピー＆残りファイル進捗パスを確実に通す
        Dim periodSub As String = ConfigService.GetArchiveSubPathForDate(New DateTime(2026, 12, 10), cfg)
        Dim impArcDst As String = Path.Combine(cfg.ImportArchiveRoot, periodSub, d1)
        Directory.CreateDirectory(impArcDst)

        Dim rec1 As New StageDateRecord() With {
            .DateKey = d1,
            .Stage = PhotoStage.Completed,
            .ImportPath = impSrc
        }

        Dim snapshots As New List(Of ArchiveMoveProgressInfo)()
        Dim logs As New List(Of String)()
        Dim moved As Integer = MasterStageService.MoveDateRecordsWithProgress(
            New List(Of StageDateRecord)() From {rec1},
            PhotoStage.Archive,
            cfg,
            Sub(msg) logs.Add(msg),
            Sub(info) snapshots.Add(info),
            Function() False)

        AssertEqual(1, moved, "1ルートが長期アーカイブへ移動されること")
        AssertTrue(Not Directory.Exists(impSrc), "移動完了後に移動元フォルダが整理されていること")
        AssertTrue(File.Exists(Path.Combine(impArcDst, "01_modelA", "IMG_0001.JPG")), "移動先にファイル1が配置されること")
        AssertTrue(File.Exists(Path.Combine(impArcDst, "01_modelA", "IMG_0002.JPG")), "移動先にファイル2が配置されること")
        AssertTrue(snapshots.Count >= 3, "進捗スナップショットが複数回通知されること")

        Dim finalSnap As ArchiveMoveProgressInfo = snapshots(snapshots.Count - 1)
        AssertEqual("完了", finalSnap.Phase, "最終フェーズが完了になること")
        AssertEqual(3, finalSnap.TotalFiles, "事前スキャンで総ファイル数3件を把握できること")
        AssertEqual(3, finalSnap.CompletedFiles, "完了ファイル数が3件になること")
        AssertEqual(0, finalSnap.RemainingFiles, "完了時の残りファイル数が0件になること")
        AssertTrue(finalSnap.Percent >= 99.9, "完了時の進捗率が100%になること")
        AssertTrue(logs.Count >= 2, "開始ログと移動完了ログが出力されること")

        ' 安全中断（キャンセル時に移動元フォルダが削除されず保護されること）
        Dim d2 As String = "2026_12_11"
        Dim impSrc2 As String = Path.Combine(cfg.ImportRoot1, d2)
        Directory.CreateDirectory(impSrc2)
        File.WriteAllBytes(Path.Combine(impSrc2, "RAW_0001.CR3"), New Byte(2047) {})
        Dim rec2 As New StageDateRecord() With {
            .DateKey = d2,
            .Stage = PhotoStage.Completed,
            .ImportPath = impSrc2
        }

        Dim cancelledThrown As Boolean = False
        Try
            MasterStageService.MoveDateRecordsWithProgress(
                New List(Of StageDateRecord)() From {rec2},
                PhotoStage.Archive,
                cfg,
                Nothing,
                Nothing,
                Function() True)
        Catch ex As OperationCanceledException
            cancelledThrown = True
        End Try
        AssertTrue(cancelledThrown, "キャンセル要求時に OperationCanceledException が発生すること")
        AssertTrue(File.Exists(Path.Combine(impSrc2, "RAW_0001.CR3")), "キャンセル後も移動元ファイルが削除されず安全に保持されること")
    End Sub

End Module
