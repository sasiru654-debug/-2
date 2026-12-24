Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 WorkflowModels.vb
'   ワークフロー管理段階（作業用/完了後/長期アーカイブ）・比較結果・定型文・AIキャラ解析・MEGA/ギガファイル結果モデル群。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing

Namespace Models

    ''' <summary>
    ''' 写真の管理段階（作業用 / 完了後 / 長期アーカイブ）を表す列挙型。
    ''' </summary>
    Public Enum PhotoStage
        Working = 0
        Completed = 1
        Archive = 2
    End Enum

    ''' <summary>
    ''' マスター画面の一覧に表示する1撮影日分の集計レコード（各ルートパス・枚数・送付状況・ズレ件数）。
    ''' </summary>
    Public Class StageDateRecord
        Public Property DateKey As String = ""
        Public Property YearText As String = ""
        Public Property PeriodText As String = ""
        Public Property Stage As PhotoStage = PhotoStage.Working
        Public Property ImportPath As String = ""
        Public Property RawPath As String = ""
        Public Property DevPath As String = ""
        Public Property SubFolderCount As Integer = 0
        Public Property MismatchCount As Integer = 0
        Public Property MismatchDetail As String = ""
        Public Property StatusSummary As String = ""
        Public Property EventNames As List(Of String) = New List(Of String)()
        Public Property EventSummary As String = ""
        Public Property ImportPhotoCount As Integer = 0
        Public Property RawPhotoCount As Integer = 0
        Public Property DevPhotoCount As Integer = 0
        Public Property UnsentFolderCount As Integer = 0
        Public Property TotalFolderCount As Integer = 0
        Public Property LoadedFromDbCache As Boolean = False
    End Class

    ''' <summary>
    ''' フォルダ整合性診断や事前チェックで検出された警告・エラー項目。
    ''' </summary>
    Public Class DiagnosticIssue
        Public Property Category As String = ""
        Public Property DateKey As String = ""
        Public Property Description As String = ""
        Public Property TargetPath As String = ""
        Public Property CanAutoFix As Boolean = False
    End Class

    ''' <summary>
    ''' Step 5（書き出し監視・自動仕分け）における現在の進行フェーズを表す列挙型。
    ''' </summary>
    Public Enum Step3FlowStage
        DevRoot = 0
        FixedOutput = 1
        SortedSubFolder = 2
    End Enum

    ''' <summary>
    ''' 仕分け先が一意に決まらず保留リストへ退避された書き出しファイル項目。
    ''' </summary>
    Public Class Step3HoldItem
        Public Property FilePath As String = ""
        Public Property FileName As String = ""
        Public Property Reason As String = ""
        Public Property SourceStage As Step3FlowStage = Step3FlowStage.DevRoot
        Public Property LastWriteTicks As Long = 0
        Public Property DetectedAt As DateTime = DateTime.Now
    End Class

    ''' <summary>
    ''' 自動仕分けが完了した書き出しファイルの移動元・移動先・時刻レコード。
    ''' </summary>
    Public Class Step3ProcessedItem
        Public Property FileName As String = ""
        Public Property SourceStage As Step3FlowStage = Step3FlowStage.DevRoot
        Public Property TargetStage As Step3FlowStage = Step3FlowStage.SortedSubFolder
        Public Property TargetSubFolder As String = ""
        Public Property ProcessedAt As DateTime = DateTime.Now
    End Class

    ''' <summary>
    ''' 書き出しフォルダ一括スキャン・仕分け処理の件数サマリー。
    ''' </summary>
    Public Class Step3SweepResult
        Public Property MovedToDevCount As Integer = 0
        Public Property MovedCount As Integer = 0
        Public Property HoldItems As List(Of Step3HoldItem) = New List(Of Step3HoldItem)()
        Public Property ProcessedItems As List(Of Step3ProcessedItem) = New List(Of Step3ProcessedItem)()
        Public Property Logs As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' Step 6（取込元 vs 現像後比較）のフォルダ単位集計行。
    ''' </summary>
    Public Class Step4CompareRow
        Public Property CoreName As String = ""
        Public Property DevFileName As String = ""
        Public Property DevFullPath As String = ""
        Public Property ImportFileName As String = ""
        Public Property ImportFullPath As String = ""
        Public Property MatchType As String = ""
        Public Property IsRemovableCameraJpeg As Boolean = False
    End Class

    ''' <summary>
    ''' Step 6 比較における個別ファイルの一致・未現像・余剰などの状態列挙型。
    ''' </summary>
    Public Enum Step4EntryStatus
        Duplicate = 0
        DevOnly = 1
        ImportOnly = 2
    End Enum

    ''' <summary>
    ''' Step 6 比較における1ファイル単位の比較結果レコード。
    ''' </summary>
    Public Class Step4CompareEntry
        Public Property Status As Step4EntryStatus = Step4EntryStatus.DevOnly
        Public Property CoreName As String = ""
        Public Property DevFileName As String = ""
        Public Property DevFullPath As String = ""
        Public Property ImportFileName As String = ""
        Public Property ImportFullPath As String = ""
        Public Property IsRemovable As Boolean = False
    End Class

    ''' <summary>
    ''' Step 6 比較画面のツリー表示用フォルダグループ。
    ''' </summary>
    Public Class Step4FolderCompareGroup
        Public Property RelativeFolder As String = ""
        Public Property DisplayLabel As String = ""
        Public Property ImportFolderPath As String = ""
        Public Property DevFolderPath As String = ""
        Public Property DevCount As Integer = 0
        Public Property ImportCount As Integer = 0
        Public Property DuplicateCount As Integer = 0
        Public Property Entries As List(Of Step4CompareEntry) = New List(Of Step4CompareEntry)()
    End Class

    ''' <summary>
    ''' Step 6 比較処理全体のツリー結果と集計サマリー。
    ''' </summary>
    Public Class Step4CompareTreeResult
        Public Property TotalDevCount As Integer = 0
        Public Property TotalImportCount As Integer = 0
        Public Property TotalDuplicateCount As Integer = 0
        Public Property Groups As List(Of Step4FolderCompareGroup) = New List(Of Step4FolderCompareGroup)()
    End Class

    ''' <summary>
    ''' Step 6 からの不要ファイル削除結果サマリー。
    ''' </summary>
    Public Class Step4DeleteResult
        Public Property DeletedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property SkippedMissingCount As Integer = 0
        Public Property Errors As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' 送付メッセージ定型文1件分のデータ（名前・撮影区分・本文・既定フラグ）。
    ''' </summary>
    Public Class MessageTemplateItem
        Public Property Id As String = Guid.NewGuid().ToString("N")
        Public Property Name As String = ""
        Public Property Category As String = "共通"
        Public Property IsDefault As Boolean = False
        Public Property Body As String = ""
    End Class

    ''' <summary>
    ''' MEGA 共有リンク送付時に差し込むコメント定型パターン。
    ''' </summary>
    Public Class MegaCommentPreset
        Public Property Id As String = ""
        Public Property Name As String = ""
        Public Property Body As String = ""
    End Class

    ''' <summary>
    ''' 送付メッセージ定型文一覧と MEGA コメントパターン一覧をまとめて永続化するストアモデル。
    ''' </summary>
    Public Class MessageTemplateStore
        Public Property Version As Integer = 1
        Public Property Templates As List(Of MessageTemplateItem) = New List(Of MessageTemplateItem)()
        Public Property MegaCommentPresets As List(Of MegaCommentPreset) = New List(Of MegaCommentPreset)()
        Public Property DefaultMegaCommentId As String = "mega_balance"
    End Class

    ''' <summary>
    ''' Gemini AI キャラ検索の設定（使用モデル名・APIキー有無・追加指示等）。
    ''' </summary>
    Public Class GeminiCharacterSettings
        Public Property Version As Integer = 1
        Public Property ModelName As String = "gemini-4-hydrogen"
        Public Property PaidTierConfirmed As Boolean = False
        Public Property MaxImageEdgePx As Integer = 640
        Public Property JpegQuality As Integer = 75
        Public Property DefaultMaskStyle As String = "Black"
        Public Property DefaultOutputFormat As String = "CharWithSeries"
    End Class

    ''' <summary>
    ''' Gemini AI から返却された作品名・キャラクター名・確度の候補レコード。
    ''' </summary>
    Public Class CharacterCandidate
        Public Property CharacterName As String = ""
        Public Property SeriesName As String = ""
        Public Property Confidence As String = ""
        Public Property Reason As String = ""

        ''' <summary>
        ''' Displayについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Function FormatDisplay(formatMode As String) As String
            Dim c As String = If(CharacterName, "").Trim()
            Dim s As String = If(SeriesName, "").Trim()
            Select Case formatMode
                Case "CharOnly"
                    Return c
                Case "SeriesSlashChar"
                    If String.IsNullOrWhiteSpace(s) Then Return c
                    Return s & " / " & c
                Case Else
                    If String.IsNullOrWhiteSpace(s) Then Return c
                    Return c & "（" & s & "）"
            End Select
        End Function
    End Class

    ''' <summary>
    ''' AI送信前に画像上の顔領域などを隠すための正規化矩形マスク領域。
    ''' </summary>
    Public Class MaskRegion
        Public Property Rect As Rectangle
        Public Property Style As String = "Black"
    End Class

    ''' <summary>
    ''' MEGA 共有リンク取得処理の成否・発行URL・エラー詳細。
    ''' </summary>
    Public Class MegaExportResult
        Public Property Success As Boolean = False
        Public Property ShareUrl As String = ""
        Public Property Diagnostics As String = ""
        Public Property UsedTarget As String = ""
        Public Property Cancelled As Boolean = False
    End Class

    ''' <summary>
    ''' Google ドライブ（rclone）共有リンク取得処理の成否・発行URL・エラー詳細。
    ''' </summary>
    Public Class GoogleDriveLinkResult
        Public Property Success As Boolean = False
        Public Property ShareUrl As String = ""
        Public Property Diagnostics As String = ""
        Public Property UsedTarget As String = ""
        Public Property Cancelled As Boolean = False
    End Class

    ''' <summary>
    ''' ギガファイル便アップロード完了後のURL・削除キー・保持期限・結果情報。
    ''' </summary>
    Public Class GigaFileUploadResult
        Public Property Success As Boolean = False
        Public Property DownloadUrl As String = ""
        Public Property DeleteKey As String = ""
        Public Property Password As String = ""
        Public Property ExpiryText As String = ""
        Public Property ZipFileName As String = ""
        Public Property ErrorMessage As String = ""
    End Class

End Namespace
