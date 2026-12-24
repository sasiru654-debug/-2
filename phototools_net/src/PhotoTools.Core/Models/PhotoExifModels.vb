Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoExifModels.vb
'   撮影データ（EXIF / Canon MakerNotes）のDBレコード・スキャン設定・進捗・絞り込み条件・ランキング分布・クロス集計モデル群を定義する。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Models

    ''' <summary>
    ''' SQLite の photo_exif_records テーブルに保存する1写真分の撮影メタデータレコード。
    ''' </summary>
    Public Class PhotoExifRecord
        Public Property Id As Long = 0
        Public Property FilePath As String = ""
        Public Property FolderPath As String = ""
        Public Property FolderId As Long? = Nothing
        Public Property SourceKind As String = "" ' Dev / Import / Raw
        Public Property FileName As String = ""
        Public Property FileStem As String = ""
        Public Property FileExt As String = ""
        Public Property FileSize As Long = 0
        Public Property FileMtimeUtc As String = ""

        Public Property FileNameDate As String = ""
        Public Property ShootDate As String = ""
        Public Property TakenAt As String = ""

        Public Property CameraMake As String = ""
        Public Property CameraModel As String = ""
        Public Property LensModel As String = ""
        Public Property FocalLengthMm As Double? = Nothing
        Public Property FocalLength35mm As Double? = Nothing

        Public Property FNumber As Double? = Nothing
        Public Property FNumberText As String = ""
        Public Property ShutterSpeedSec As Double? = Nothing
        Public Property ShutterSpeedText As String = ""
        Public Property Iso As Integer? = Nothing
        Public Property ExposureComp As String = ""
        Public Property MeteringMode As String = ""
        Public Property ShootingMode As String = ""
        Public Property DriveMode As String = ""
        Public Property WhiteBalance As String = ""
        Public Property WbColorTemp As Integer? = Nothing
        Public Property WbShiftAb As Integer? = Nothing
        Public Property WbShiftGm As Integer? = Nothing
        Public Property WbShiftText As String = ""
        Public Property PictureStyle As String = ""
        Public Property FlashFired As Integer? = Nothing ' 1=発光, 0=非発光, Nothing=不明
        Public Property FlashMode As String = ""
        Public Property FlashExposureComp As String = ""

        Public Property RawTagsJson As String = "{}"
        Public Property ScannedAt As String = ""

        ' 台帳（folders / folder_persons）との JOIN 表示用補助フィールド
        Public Property SceneCategory As String = ""
        Public Property SceneEventName As String = ""
        Public Property ModelNames As String = ""

        Public ReadOnly Property FlashFiredLabel As String
            Get
                If Not FlashFired.HasValue Then Return "不明"
                Return If(FlashFired.Value = 1, "発光", "非発光")
            End Get
        End Property
    End Class

    ''' <summary>
    ''' ExifTool 接続・バージョン確認テストの結果。
    ''' </summary>
    Public Class ExifToolTestResult
        Public Property Success As Boolean = False
        Public Property ResolvedExePath As String = ""
        Public Property VersionText As String = ""
        Public Property IsPauseKVariant As Boolean = False
        Public Property Message As String = ""
    End Class

    ''' <summary>
    ''' 一括スキャン対象アイテム（ルートディレクトリとソース種別）。
    ''' </summary>
    Public Class ExifScanTargetDir
        Public Property DirectoryPath As String = ""
        Public Property SourceKind As String = "" ' Dev / Import / Raw
        Public Property Label As String = ""
    End Class

    ''' <summary>
    ''' 写真 EXIF 一括スキャン時の実行オプション。
    ''' </summary>
    Public Class ExifScanOptions
        Public Property Targets As New List(Of ExifScanTargetDir)()
        Public Property IncludeImages As Boolean = True
        Public Property IncludeRaw As Boolean = True
        Public Property ForceRescan As Boolean = False
        Public Property BatchSize As Integer = 120
    End Class

    ''' <summary>
    ''' 写真 EXIF スキャンのリアルタイム進捗スナップショット。
    ''' </summary>
    Public Class ExifScanProgress
        Public Property TotalFiles As Integer = 0
        Public Property ProcessedFiles As Integer = 0
        Public Property SkippedUnchanged As Integer = 0
        Public Property SavedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property CurrentMessage As String = ""
    End Class

    ''' <summary>
    ''' 写真 EXIF スキャンの最終実行結果。
    ''' </summary>
    Public Class ExifScanResult
        Public Property Success As Boolean = False
        Public Property Cancelled As Boolean = False
        Public Property TotalFiles As Integer = 0
        Public Property SkippedUnchanged As Integer = 0
        Public Property SavedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property Message As String = ""
    End Class

    ''' <summary>
    ''' 撮影データ集計・明細検索の絞り込み条件。
    ''' </summary>
    Public Class ExifFilterCriteria
        Public Property DateFrom As String = ""
        Public Property DateTo As String = ""
        Public Property YearText As String = ""
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property ModelQuery As String = ""
        Public Property CameraModel As String = ""
        Public Property LensModel As String = ""
        Public Property ShootingMode As String = ""
        Public Property FlashFilter As String = "" ' "" / "発光" / "非発光"
        ''' <summary>
        ''' 重複・対象ソース制御:
        ''' "DedupDevFirst" / "DedupImportFirst" / "DevOnly" / "ImportOnly" / "RawOnly" / "All"
        ''' </summary>
        Public Property DedupMode As String = "DedupDevFirst"
        Public Property Keyword As String = ""
    End Class

    ''' <summary>
    ''' 項目別ランキング＆分布表の1行データ。
    ''' </summary>
    Public Class ExifDistributionRow
        Public Property Rank As Integer = 0
        Public Property Label As String = ""
        Public Property Count As Integer = 0
        Public Property RatioPercent As Double = 0.0
        Public Property AvgIso As Double? = Nothing
        Public Property AvgFNumber As Double? = Nothing
    End Class

    ''' <summary>
    ''' 絞り込み対象全体の主要サマリー統計。
    ''' </summary>
    Public Class ExifSummaryStats
        Public Property TotalPhotos As Integer = 0
        Public Property DistinctDates As Integer = 0
        Public Property DistinctCameras As Integer = 0
        Public Property DistinctLenses As Integer = 0
        Public Property TopShootingMode As String = "-"
        Public Property TopFNumber As String = "-"
        Public Property TopShutterSpeed As String = "-"
        Public Property TopIso As String = "-"
        Public Property TopWhiteBalance As String = "-"
        Public Property TopPictureStyle As String = "-"
        Public Property FlashFiredCount As Integer = 0
        Public Property FlashKnownCount As Integer = 0
        Public Property LastScannedAt As String = ""

        Public ReadOnly Property FlashFiredRateText As String
            Get
                If FlashKnownCount <= 0 Then Return "-"
                Dim pct As Double = (CDbl(FlashFiredCount) * 100.0) / CDbl(FlashKnownCount)
                Return String.Format("{0:F1}% ({1:N0}/{2:N0})", pct, FlashFiredCount, FlashKnownCount)
            End Get
        End Property
    End Class

    ''' <summary>
    ''' 2軸クロス集計表の1行。
    ''' </summary>
    Public Class ExifCrossTabRow
        Public Property RowLabel As String = ""
        Public Property Counts As New List(Of Integer)()
        Public Property RowTotal As Integer = 0
        Public Property RowRatioPercent As Double = 0.0
    End Class

    ''' <summary>
    ''' 2軸クロス集計表の結果全体。
    ''' </summary>
    Public Class ExifCrossTabResult
        Public Property RowDimensionKey As String = ""
        Public Property ColDimensionKey As String = ""
        Public Property RowDimensionLabel As String = ""
        Public Property ColDimensionLabel As String = ""
        Public Property ColumnHeaders As New List(Of String)()
        Public Property Rows As New List(Of ExifCrossTabRow)()
        Public Property ColumnTotals As New List(Of Integer)()
        Public Property GrandTotal As Integer = 0
    End Class

    ''' <summary>
    ''' 絞り込みドロップダウン用の候補一覧。
    ''' </summary>
    Public Class ExifFilterChoices
        Public Property Years As New List(Of String)()
        Public Property Categories As New List(Of String)()
        Public Property Events As New List(Of String)()
        Public Property Cameras As New List(Of String)()
        Public Property Lenses As New List(Of String)()
        Public Property ShootingModes As New List(Of String)()
    End Class

End Namespace
