Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO

Namespace Models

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

        Public Function IsRawExtension(ext As String) As Boolean
            If String.IsNullOrWhiteSpace(ext) Then Return False
            Dim norm As String = ext.Trim().ToUpperInvariant()
            If Not norm.StartsWith(".") Then norm = "." & norm
            Return RawExtensions.Contains(norm)
        End Function

        Public Function IsImageExtension(ext As String) As Boolean
            If String.IsNullOrWhiteSpace(ext) Then Return False
            Dim norm As String = ext.Trim().ToUpperInvariant()
            If Not norm.StartsWith(".") Then norm = "." & norm
            Return ImageExtensions.Contains(norm)
        End Function
    End Class

End Namespace
