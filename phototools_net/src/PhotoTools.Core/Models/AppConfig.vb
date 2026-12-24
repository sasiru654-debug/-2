Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 AppConfig.vb
'   PhotoTools 全体で共有する設定モデル（settings.ini の全項目・機能ON/OFF・配布モード・ツールチップ設定など）を保持するクラス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.IO

Namespace Models

    ''' <summary>
    ''' settings.ini に保存される全設定値と実行時のエディション・機能ON/OFF状態を保持する設定クラス。
    ''' </summary>
    Public Class AppConfig
        Public Property RootDir As String = "D:\PhotoTools"
        Public Property IniPath As String = "D:\PhotoTools\settings.ini"

        ' [Paths]
        Public Property ImportRoot1 As String = "G:\写真\eos"
        Public Property ImportRoot2 As String = "H:\写真作業用\eos"
        Public Property RawSaveRoot As String = "G:\写真raw"
        Public Property RawSaveRoot2 As String = "H:\写真作業用\作業用RAW"
        Public Property DevelopedRoot As String = "G:\写真\現像後"
        Public Property RawArchiveRoot As String = "L:\"
        Public Property DevelopedArchiveRoot As String = "J:\写真2\現像後"
        Public Property ImportArchiveRoot As String = "J:\写真2\eos"
        Public Property DataDir As String = "D:\PhotoTools\data"
        Public Property LedgerFileName As String = "写真管理一覧.xlsx"
        Public Property ExcelPath As String = "G:\写真\現像後\写真管理一覧.xlsx"
        Public Property XHistoryPath As String = "D:\PhotoTools\data\x_history.json"
        Public Property SceneHistoryPath As String = "D:\PhotoTools\data\scene_history.json"
        Public Property GigaFileScriptPath As String = "D:\PhotoTools\gigafile\send_to_gigafile.ps1"
        Public Property MegaSyncRootPath As String = ""
        Public Property PsToolsRootDir As String = ""
        Public Property DevelopOutputFolder As String = ""
        Public Property LuminarNeoExePath As String = ""

        ' [ArchivePeriod]
        Public Property Q1Months As List(Of Integer) = New List(Of Integer) From {1, 2, 3}
        Public Property Q2Months As List(Of Integer) = New List(Of Integer) From {4, 5, 6}
        Public Property Q3Months As List(Of Integer) = New List(Of Integer) From {7, 8, 9}
        Public Property Q4Months As List(Of Integer) = New List(Of Integer) From {10, 11, 12}

        ' [Extensions]
        Public Property RawExtensions As List(Of String) = New List(Of String) From {".ARW", ".CR2", ".CR3", ".NEF", ".RAF", ".ORF", ".RW2", ".DNG"}
        Public Property ImageExtensions As List(Of String) = New List(Of String) From {".JPG", ".JPEG", ".PNG", ".TIF", ".TIFF"}

        ' [Mega]
        Public Property MegaCmdPath As String = ""
        Public Property MegaRemoteRoot As String = "/写真1/現像後"
        Public Property MegaImportRemoteRoot As String = ""
        Public Property MegaLogPath As String = "D:\PhotoTools\data\logs\mega_debug.log"

        ' [FolderRename]
        Public Property RenamePattern As String = "NameAndCharacter"
        Public Property RenameMultiPersonMode As String = "FirstPerson"
        Public Property RenameKeepNumberPrefix As Boolean = False
        Public Property RenameUseEventNameForChild As Boolean = True
        Public Property RenameOnEditorSave As Boolean = False

        ' [Step3]
        Public Property AutoMoveFromOutputFolder As Boolean = False
        Public Property ExportIdleFallbackSeconds As Integer = 90
        Public Property ExportSoundSettleSeconds As Integer = 8
        Public Property ExportPowerCountdownSeconds As Integer = 60
        Public Property ExportAbortPowerOnUnsorted As Boolean = True

        ' [Discord]
        Public Property DiscordEnabled As Boolean = False
        Public Property DiscordChannelId As String = ""
        Public Property DiscordAllowedUserId As String = ""
        Public Property DiscordRemoteTimeoutMinutes As Integer = 30
        Public Property DiscordClientId As String = ""

        ' [Logging]
        Public Property LogRetentionDays As Integer = 30

        ' [Explorer]
        Public Property EnableFolderInfoTip As Boolean = True

        ' [Resident]
        Public Property EnableResidentMode As Boolean = True
        Public Property StartWithWindows As Boolean = True
        Public Property ShowTrayBalloon As Boolean = True
        Public Property WorkingAutoRefreshCooldownSeconds As Integer = 30

        ' [XBrowser]
        Public Property XBrowserType As String = "Auto"
        Public Property XBrowserExePath As String = ""
        Public Property XBrowserDebugPort As Integer = 9322

        ' [Edition] (runtime-detected; not stored in settings.ini)
        Public Property IsEditionLockedThirdParty As Boolean = False
        Public Property HasExistingIniFile As Boolean = False

        ' [Features] (生の設定値: 配布モード時に適用され、通常モード時は常時フル機能のまま設定値のみ保全)
        Private _savedEnableRawWorkflow As Boolean = True
        Private _savedEnableDevelopWorkflow As Boolean = True
        Private _savedEnableArchiveWorkflow As Boolean = True

        Public Property FeatureProfileInitialized As Boolean = False
        Public Property ThirdPartyMode As Boolean = False

        ''' <summary>
        ''' settings.ini に保存される RAW データ管理設定値（通常モードでも非破壊で保持）。
        ''' </summary>
        Public Property SavedEnableRawWorkflow As Boolean
            Get
                Return _savedEnableRawWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableRawWorkflow = value
            End Set
        End Property

        ''' <summary>
        ''' settings.ini に保存される現像ワークフロー設定値（通常モードでも非破壊で保持）。
        ''' </summary>
        Public Property SavedEnableDevelopWorkflow As Boolean
            Get
                Return _savedEnableDevelopWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableDevelopWorkflow = value
            End Set
        End Property

        ''' <summary>
        ''' settings.ini に保存されるアーカイブ機能設定値（通常モードでも非破壊で保持）。
        ''' </summary>
        Public Property SavedEnableArchiveWorkflow As Boolean
            Get
                Return _savedEnableArchiveWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableArchiveWorkflow = value
            End Set
        End Property

        ''' <summary>
        ''' 実効の RAW データ管理 ON/OFF。通常モードでは設定値に関係なく常に True（フル機能）。
        ''' </summary>
        Public Property EnableRawWorkflow As Boolean
            Get
                If Not IsDistributionMode Then Return True
                Return _savedEnableRawWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableRawWorkflow = value
            End Set
        End Property

        ''' <summary>
        ''' 実効の現像ワークフロー ON/OFF。通常モードでは設定値に関係なく常に True（フル機能）。
        ''' </summary>
        Public Property EnableDevelopWorkflow As Boolean
            Get
                If Not IsDistributionMode Then Return True
                Return _savedEnableDevelopWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableDevelopWorkflow = value
            End Set
        End Property

        ''' <summary>
        ''' 実効のアーカイブ機能 ON/OFF。通常モードでは設定値に関係なく常に True（フル機能）。
        ''' </summary>
        Public Property EnableArchiveWorkflow As Boolean
            Get
                If Not IsDistributionMode Then Return True
                Return _savedEnableArchiveWorkflow
            End Get
            Set(value As Boolean)
                _savedEnableArchiveWorkflow = value
            End Set
        End Property

        ' [Profile]
        Public Property PhotographerName As String = ""

        ' [UI]
        Public Property EnableUiToolTips As Boolean = True

        ' [GoogleDrive] (rclone 連携：通常モード・配布モード両方で独立 ON/OFF 可能、既定 OFF)
        Public Property EnableGoogleDriveIntegration As Boolean = False
        Public Property RcloneExePath As String = ""
        Public Property GoogleDriveRcloneRemote As String = ""
        Public Property GoogleDriveLocalSyncRoot As String = ""
        Public Property GoogleDriveRemoteRoot As String = ""

        ' [PhotoStats] (ExifTool 撮影データDB登録・集計：通常モード・配布モード両方で独立 ON/OFF 可能、既定 OFF)
        Public Property EnablePhotoStats As Boolean = False
        Public Property ExifToolExePath As String = ""
        Public Property PhotoStatsAutoScanOnImport As Boolean = True
        Public Property PhotoStatsAutoScanOnDevelop As Boolean = True
        Public Property PhotoStatsIncludeRaw As Boolean = True

        Public ReadOnly Property EffectiveThirdPartyMode As Boolean
            Get
                Return IsEditionLockedThirdParty OrElse ThirdPartyMode
            End Get
        End Property

        ''' <summary>
        ''' 配布モード（配布専用版または通常版でのテスト切替）で動作中かどうか。
        ''' </summary>
        Public ReadOnly Property IsDistributionMode As Boolean
            Get
                Return EffectiveThirdPartyMode
            End Get
        End Property

        ''' <summary>
        ''' 通常版アプリでテスト用に配布モードへ切り替えている状態かどうか（配布専用インストーラー固定時は False）。
        ''' </summary>
        Public ReadOnly Property IsDistributionTestMode As Boolean
            Get
                Return (Not IsEditionLockedThirdParty) AndAlso ThirdPartyMode
            End Get
        End Property

        ''' <summary>
        ''' 通常版で配布モードをテスト動作させている時のみ、ウィンドウタイトル末尾へ「[配布モード]」を付与する。
        ''' </summary>
        Public Function FormatWindowTitle(baseTitle As String) As String
            Return FormatWindowTitle(baseTitle, Me)
        End Function

        ''' <summary>
        ''' 通常版で配布モードをテスト動作させている時のみ、ウィンドウタイトル末尾へ「[配布モード]」を付与する。
        ''' </summary>
        Public Shared Function FormatWindowTitle(baseTitle As String, cfg As AppConfig) As String
            Dim t As String = If(baseTitle, "").Trim()
            If cfg IsNot Nothing AndAlso cfg.IsDistributionTestMode Then
                If Not t.Contains("[配布モード]") Then
                    Return t & " [配布モード]"
                End If
            End If
            Return t
        End Function

        ''' <summary>
        ''' 2段階管理（作業用ルート2 → 作業完了後ルート1）が有効かどうか。配布モードでは単一の管理中フォルダへ統合するため False。
        ''' </summary>
        Public ReadOnly Property IsWorkingStageEnabled As Boolean
            Get
                Return Not IsDistributionMode
            End Get
        End Property

        Public ReadOnly Property IsMegaEnabled As Boolean
            Get
                Return Not IsDistributionMode
            End Get
        End Property

        ''' <summary>
        ''' Google ドライブ（rclone）共有リンク取得連携が有効かどうか。通常モード・配布モード共通で独立 ON/OFF 可能。
        ''' </summary>
        Public ReadOnly Property IsGoogleDriveEnabled As Boolean
            Get
                Return EnableGoogleDriveIntegration
            End Get
        End Property

        ''' <summary>
        ''' 撮影データ（EXIF / Canon MakerNotes）DB登録・集計機能が有効かどうか。通常モード・配布モード共通で独立 ON/OFF 可能。
        ''' </summary>
        Public ReadOnly Property IsPhotoStatsEnabled As Boolean
            Get
                Return EnablePhotoStats
            End Get
        End Property

        Public ReadOnly Property IsLuminarEnabled As Boolean
            Get
                Return (Not IsDistributionMode) AndAlso EnableDevelopWorkflow
            End Get
        End Property

        ''' <summary>
        ''' Discord 遠隔連携が有効かどうか。配布モードでは非表示・無効。
        ''' </summary>
        Public ReadOnly Property IsDiscordEnabled As Boolean
            Get
                Return Not IsDistributionMode
            End Get
        End Property

        ''' <summary>
        ''' Gemini AI キャラ名検索機能が有効かどうか。配布モードでは非表示・無効。
        ''' </summary>
        Public ReadOnly Property IsGeminiAiEnabled As Boolean
            Get
                Return Not IsDistributionMode
            End Get
        End Property

        Public ReadOnly Property CanSyncAcrossRoots As Boolean
            Get
                Return EnableRawWorkflow OrElse EnableDevelopWorkflow
            End Get
        End Property

        Public ReadOnly Property MessageTemplatesPath As String
            Get
                Return Path.Combine(DataDir, "message_templates.json")
            End Get
        End Property

        Public ReadOnly Property AiCharacterSettingsPath As String
            Get
                Return Path.Combine(DataDir, "ai_character_settings.json")
            End Get
        End Property

        Public ReadOnly Property GeminiApiKeyPath As String
            Get
                Return Path.Combine(DataDir, "gemini_api_key.dat")
            End Get
        End Property

        Public ReadOnly Property DiscordBotTokenPath As String
            Get
                Return Path.Combine(DataDir, "discord_bot_token.dat")
            End Get
        End Property

        Public ReadOnly Property LogDir As String
            Get
                Return Path.Combine(DataDir, "logs")
            End Get
        End Property

        Public ReadOnly Property DatabasePath As String
            Get
                Return Path.Combine(DataDir, "phototools.db")
            End Get
        End Property

        Public ReadOnly Property DbBackupDir As String
            Get
                Return Path.Combine(DataDir, "db_backups")
            End Get
        End Property

        Public ReadOnly Property DbPendingExcelSyncFlagPath As String
            Get
                Return Path.Combine(DataDir, "excel_sync_pending.flag")
            End Get
        End Property

        ''' <summary>
        ''' RAW・拡張子が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Function IsRawExtension(ext As String) As Boolean
            If String.IsNullOrWhiteSpace(ext) Then Return False
            Dim norm As String = ext.Trim().ToUpperInvariant()
            If Not norm.StartsWith(".") Then norm = "." & norm
            Return RawExtensions.Contains(norm)
        End Function

        ''' <summary>
        ''' 画像・拡張子が条件を満たすかどうかを判定する。
        ''' </summary>
        Public Function IsImageExtension(ext As String) As Boolean
            If String.IsNullOrWhiteSpace(ext) Then Return False
            Dim norm As String = ext.Trim().ToUpperInvariant()
            If Not norm.StartsWith(".") Then norm = "." & norm
            Return ImageExtensions.Contains(norm)
        End Function

        ''' <summary>
        ''' Primary・ルートフォルダ・フォルダについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetPrimaryRootFolder() As String
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If EnableDevelopWorkflow AndAlso Not String.IsNullOrWhiteSpace(DevelopedRoot) Then
                Return DevelopedRoot
            End If
            If Not String.IsNullOrWhiteSpace(ImportRoot1) Then Return ImportRoot1
            If IsWorkingStageEnabled AndAlso Not String.IsNullOrWhiteSpace(ImportRoot2) Then Return ImportRoot2
            If Not String.IsNullOrWhiteSpace(DevelopedRoot) Then Return DevelopedRoot
            Return ""
        End Function

        ''' <summary>
        ''' Primary・フォルダ・3ルート対について対象の値または情報を取得する。
        ''' </summary>
        Public Function GetPrimaryFolderForPair(pair As FolderPair) As String
            If pair Is Nothing Then Return ""
            ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
            If EnableDevelopWorkflow Then
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) AndAlso Directory.Exists(pair.DevFolder) Then
                    Return pair.DevFolder
                End If
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder) Then
                    Return pair.ImportFolder
                End If
                If Not String.IsNullOrWhiteSpace(pair.DevFolder) Then Return pair.DevFolder
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then Return pair.ImportFolder
                Return If(pair.TargetFolder, "")
            Else
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) AndAlso Directory.Exists(pair.ImportFolder) Then
                    Return pair.ImportFolder
                End If
                If Not String.IsNullOrWhiteSpace(pair.TargetFolder) AndAlso Directory.Exists(pair.TargetFolder) Then
                    Return pair.TargetFolder
                End If
                If Not String.IsNullOrWhiteSpace(pair.ImportFolder) Then Return pair.ImportFolder
                Return If(pair.TargetFolder, "")
            End If
        End Function

        ''' <summary>
        ''' 作業用段階・管理段階・各ルートフォルダについて対象を保持・存在するかどうかを判定する。
        ''' </summary>
        Public Function HasWorkingStageRoots() As Boolean
            If Not IsWorkingStageEnabled Then Return False
            If Not String.IsNullOrWhiteSpace(ImportRoot2) Then Return True
            ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
            If EnableRawWorkflow AndAlso Not String.IsNullOrWhiteSpace(RawSaveRoot2) Then Return True
            Return False
        End Function

        ''' <summary>
        ''' 管理段階・Display・ラベルについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetStageDisplayLabel(stage As PhotoStage) As String
            Dim roots As New List(Of String)()
            Select Case stage
                Case PhotoStage.Working
                    roots.Add(ImportRoot2)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If EnableRawWorkflow Then roots.Add(RawSaveRoot2)
                    Dim drv As String = ExtractDistinctDriveLabels(roots)
                    Return If(String.IsNullOrWhiteSpace(drv), "作業用", String.Format("作業用 ({0})", drv))

                Case PhotoStage.Completed
                    ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                    If EnableDevelopWorkflow Then roots.Add(DevelopedRoot)
                    roots.Add(ImportRoot1)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If EnableRawWorkflow Then roots.Add(RawSaveRoot)
                    Dim drv As String = ExtractDistinctDriveLabels(roots)
                    Dim baseLabel As String = If(IsDistributionMode, "管理中", "作業完了後")
                    Return If(String.IsNullOrWhiteSpace(drv), baseLabel, String.Format("{0} ({1})", baseLabel, drv))

                Case PhotoStage.Archive
                    ' 現像ワークフロー機能のON/OFF設定に応じて対象ルートを切り替える
                    If EnableDevelopWorkflow Then roots.Add(DevelopedArchiveRoot)
                    roots.Add(ImportArchiveRoot)
                    ' RAWデータ管理機能のON/OFF設定に応じて処理を分岐する
                    If EnableRawWorkflow Then roots.Add(RawArchiveRoot)
                    Dim drv As String = ExtractDistinctDriveLabels(roots)
                    Return If(String.IsNullOrWhiteSpace(drv), "長期アーカイブ", String.Format("長期アーカイブ ({0})", drv))

                Case Else
                    Return stage.ToString()
            End Select
        End Function

        ''' <summary>
        ''' Distinct・ドライブ・Labelsについて対象から必要な情報を抽出する。
        ''' </summary>
        Private Shared Function ExtractDistinctDriveLabels(paths As IEnumerable(Of String)) As String
            Dim drives As New List(Of String)()
            If paths IsNot Nothing Then
                For Each p In paths
                    If String.IsNullOrWhiteSpace(p) Then Continue For
                    Dim t As String = p.Trim()
                    If t.Length >= 2 AndAlso Char.IsLetter(t(0)) AndAlso t(1) = ":"c Then
                        Dim d As String = Char.ToUpperInvariant(t(0)) & ":"
                        If Not drives.Contains(d) Then
                            drives.Add(d)
                        End If
                    End If
                Next
            End If
            Return String.Join("/", drives)
        End Function
    End Class

End Namespace
