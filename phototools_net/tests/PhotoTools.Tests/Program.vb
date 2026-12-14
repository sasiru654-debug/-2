Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.IO.Compression
Imports System.Text
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Public Module Program

    Private _passed As Integer = 0
    Private _failed As Integer = 0

    Public Function Main(args As String()) As Integer
        Console.OutputEncoding = Encoding.UTF8
        Console.WriteLine("============================================================")
        Console.WriteLine(" PhotoTools.Net 自動検証テストランナー（ゼロNuGet / サンドボックス実行）")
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
            RunTest("8. MessageTemplateService: 複数フォルダ・個撮/複数ラベル自動整形", Sub() TestMessageTemplates(sandbox))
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
        AssertTrue(msg.Contains("個撮リンク１"), "個撮リンク１ラベル生成")
        AssertTrue(msg.Contains("複数リンク１"), "複数リンク１ラベル生成")
        AssertTrue(msg.Contains("※MEGA注意文"), "MEGAコメント挿入")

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
            .Version = "1.2.12",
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
        Dim existingAfterV1 As ExistingInstallInfo = SingleFileInstallerService.DetectExistingInstall(metaV1, overrideDefaultDir:=installDir)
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
        AssertEqual("1.2.12", gigaMf.Version, "ギガ便マニフェストが独立維持されること")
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
        PhotoInfoService.Save(Path.Combine(devDate, "01"), New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "山田花子", .CostumeOrChar = "フリーレン"}}
        }, cfg)
        PhotoInfoService.Save(Path.Combine(devDate, "01", "subA"), New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "佐藤太郎", .CostumeOrChar = "フェルン"}}
        }, cfg)
        PhotoInfoService.Save(Path.Combine(devDate, "02"), New PhotoInfoDocument() With {
            .ShootDate = dateKey,
            .Persons = New List(Of PersonEntry)() From {New PersonEntry() With {.Name = "衝突モデル", .CostumeOrChar = ""}}
        }, cfg)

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

        ' 一括計画生成（日付ルートは含まれないこと）
        Dim opts As New FolderRenameOptions() With {.Pattern = FolderRenamePattern.NameAndCharacter, .MultiPersonMode = FolderRenameMultiPersonMode.FirstPerson}
        Dim plans As List(Of FolderRenamePlanItem) = FolderRenameService.BuildPlansForDateFolder(impDate, rawDate, devDate, cfg, opts)
        AssertTrue(plans.Count = 3, "子・孫の3件が計画されること（日付ルート除外）")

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

End Module
