Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 DbModels.vb
'   SQLite データベースに保存される被写体・別名・履歴・送付ログ・台帳検索フィルタ・同期結果などのデータモデル群。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Models

    ''' <summary>
    ''' SQLite モデルマスタ（models）＋統計情報サマリーモデル
    ''' </summary>
    Public Class DbModelRecord
        Public Property Id As Long = 0
        Public Property DisplayName As String = ""
        Public Property XHandle As String = ""
        Public Property XUrl As String = ""
        Public Property Notes As String = ""
        Public Property FirstShootDate As String = ""
        Public Property LastShootDate As String = ""
        Public Property UpdatedAt As String = ""
        Public Property ShootCount As Integer = 0
        Public Property FolderCount As Integer = 0
        Public Property SentCount As Integer = 0
        Public Property UnsentCount As Integer = 0
        Public Property AliasesSummary As String = ""
        Public Property CostumesSummary As String = ""
    End Class

    ''' <summary>
    ''' SQLite モデル名寄せテーブル（model_aliases）レコード
    ''' </summary>
    Public Class DbModelAliasRecord
        Public Property Id As Long = 0
        Public Property ModelId As Long = 0
        Public Property AliasName As String = ""
        Public Property AliasXHandle As String = ""
        Public Property CreatedAt As String = ""
    End Class

    ''' <summary>
    ''' モデル別の過去撮影・衣装履歴レコード（folders + folder_persons + shoots 結合結果）
    ''' </summary>
    Public Class DbModelHistoryItem
        Public Property FolderId As Long = 0
        Public Property ShootDate As String = ""
        Public Property FolderKey As String = ""
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property NameSnapshot As String = ""
        Public Property XHandleSnapshot As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property SendStatus As String = "未送付"
        Public Property SentAt As String = ""
        Public Property SentVia As String = ""
        Public Property MegaUrl As String = ""
        Public Property GigaUrl As String = ""
        Public Property DevPath As String = ""
        Public Property ImportPath As String = ""
        Public Property RawPath As String = ""
        Public Property ImportPhotoCount As Integer = 0
        Public Property RawPhotoCount As Integer = 0
        Public Property DevPhotoCount As Integer = 0
        Public Property IsMissing As Boolean = False
        Public Property Note As String = ""
    End Class

    ''' <summary>
    ''' SQLite 送付履歴ログ（delivery_logs）レコード
    ''' </summary>
    Public Class DbDeliveryLogRecord
        Public Property Id As Long = 0
        Public Property FolderId As Long = 0
        Public Property ModelId As Long = 0
        Public Property ShootDate As String = ""
        Public Property FolderKey As String = ""
        Public Property EventName As String = ""
        Public Property ModelName As String = ""
        Public Property Channel As String = ""
        Public Property Url As String = ""
        Public Property Password As String = ""
        Public Property ExpiryText As String = ""
        Public Property SentAt As String = ""
        Public Property Memo As String = ""
    End Class

    ''' <summary>
    ''' SQLite 台帳横断検索フィルタ条件（LedgerViewerForm 向け）
    ''' </summary>
    Public Class DbLedgerSearchFilter
        Public Property Keyword As String = ""
        Public Property Year As String = ""
        Public Property Category As String = ""
        Public Property SentStatus As String = ""
        Public Property LinkFilter As String = ""
        Public Property DateFrom As String = ""
        Public Property DateTo As String = ""
        Public Property ModelId As Long = 0
    End Class

    ''' <summary>
    ''' SQLite データベース状態サマリー（設定画面・ログ表示向け）
    ''' </summary>
    Public Class DbStatusSummary
        Public Property DbPath As String = ""
        Public Property Exists As Boolean = False
        Public Property FileSizeBytes As Long = 0
        Public Property SchemaVersion As Integer = 0
        Public Property ShootsCount As Integer = 0
        Public Property FoldersCount As Integer = 0
        Public Property ModelsCount As Integer = 0
        Public Property AliasesCount As Integer = 0
        Public Property FolderPersonsCount As Integer = 0
        Public Property DeliveryLogsCount As Integer = 0
        Public Property TemplatesCount As Integer = 0
        Public Property MissingFoldersCount As Integer = 0
        Public Property PendingExcelSync As Boolean = False
        Public Property LastBackupPath As String = ""
        Public Property BackupCount As Integer = 0
    End Class

    ''' <summary>
    ''' SQLite 初回移行・全ルート再スキャン同期結果
    ''' </summary>
    Public Class DbMigrationResult
        Public Property Executed As Boolean = False
        Public Property ImportedShoots As Integer = 0
        Public Property ImportedFolders As Integer = 0
        Public Property ImportedModels As Integer = 0
        Public Property ImportedPersons As Integer = 0
        Public Property ImportedTemplates As Integer = 0
        Public Property MarkedMissingFolders As Integer = 0
        Public Property UpdatedPhotoCounts As Integer = 0
        Public Property Messages As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' ハイブリッド保存（SQLite + txt + Excel自動同期）の結果
    ''' </summary>
    Public Class HybridSyncResult
        Public Property DbSaved As Boolean = False
        Public Property TxtSaved As Boolean = False
        Public Property ExcelSynced As Boolean = False
        Public Property ExcelSyncDeferred As Boolean = False
        Public Property Message As String = ""
    End Class

    ''' <summary>
    ''' SQLite バックアップ／復元結果
    ''' </summary>
    Public Class DbBackupResult
        Public Property Success As Boolean = False
        Public Property SkippedAlreadyExists As Boolean = False
        Public Property BackupFilePath As String = ""
        Public Property DeletedOldCount As Integer = 0
        Public Property ErrorMessage As String = ""
    End Class

End Namespace
