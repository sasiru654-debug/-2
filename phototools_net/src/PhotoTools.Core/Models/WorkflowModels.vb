Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Drawing

Namespace Models

    Public Enum PhotoStage
        Working = 0
        Completed = 1
        Archive = 2
    End Enum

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

    Public Class DiagnosticIssue
        Public Property Category As String = ""
        Public Property DateKey As String = ""
        Public Property Description As String = ""
        Public Property TargetPath As String = ""
        Public Property CanAutoFix As Boolean = False
    End Class

    Public Enum Step3FlowStage
        DevRoot = 0
        FixedOutput = 1
        SortedSubFolder = 2
    End Enum

    Public Class Step3HoldItem
        Public Property FilePath As String = ""
        Public Property FileName As String = ""
        Public Property Reason As String = ""
        Public Property SourceStage As Step3FlowStage = Step3FlowStage.DevRoot
        Public Property LastWriteTicks As Long = 0
        Public Property DetectedAt As DateTime = DateTime.Now
    End Class

    Public Class Step3ProcessedItem
        Public Property FileName As String = ""
        Public Property SourceStage As Step3FlowStage = Step3FlowStage.DevRoot
        Public Property TargetStage As Step3FlowStage = Step3FlowStage.SortedSubFolder
        Public Property TargetSubFolder As String = ""
        Public Property ProcessedAt As DateTime = DateTime.Now
    End Class

    Public Class Step3SweepResult
        Public Property MovedToDevCount As Integer = 0
        Public Property MovedCount As Integer = 0
        Public Property HoldItems As List(Of Step3HoldItem) = New List(Of Step3HoldItem)()
        Public Property ProcessedItems As List(Of Step3ProcessedItem) = New List(Of Step3ProcessedItem)()
        Public Property Logs As List(Of String) = New List(Of String)()
    End Class

    Public Class Step4CompareRow
        Public Property CoreName As String = ""
        Public Property DevFileName As String = ""
        Public Property DevFullPath As String = ""
        Public Property ImportFileName As String = ""
        Public Property ImportFullPath As String = ""
        Public Property MatchType As String = ""
        Public Property IsRemovableCameraJpeg As Boolean = False
    End Class

    Public Enum Step4EntryStatus
        Duplicate = 0
        DevOnly = 1
        ImportOnly = 2
    End Enum

    Public Class Step4CompareEntry
        Public Property Status As Step4EntryStatus = Step4EntryStatus.DevOnly
        Public Property CoreName As String = ""
        Public Property DevFileName As String = ""
        Public Property DevFullPath As String = ""
        Public Property ImportFileName As String = ""
        Public Property ImportFullPath As String = ""
        Public Property IsRemovable As Boolean = False
    End Class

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

    Public Class Step4CompareTreeResult
        Public Property TotalDevCount As Integer = 0
        Public Property TotalImportCount As Integer = 0
        Public Property TotalDuplicateCount As Integer = 0
        Public Property Groups As List(Of Step4FolderCompareGroup) = New List(Of Step4FolderCompareGroup)()
    End Class

    Public Class Step4DeleteResult
        Public Property DeletedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property SkippedMissingCount As Integer = 0
        Public Property Errors As List(Of String) = New List(Of String)()
    End Class

    Public Class MessageTemplateItem
        Public Property Id As String = Guid.NewGuid().ToString("N")
        Public Property Name As String = ""
        Public Property Category As String = "共通"
        Public Property IsDefault As Boolean = False
        Public Property Body As String = ""
    End Class

    Public Class MegaCommentPreset
        Public Property Id As String = ""
        Public Property Name As String = ""
        Public Property Body As String = ""
    End Class

    Public Class MessageTemplateStore
        Public Property Version As Integer = 1
        Public Property Templates As List(Of MessageTemplateItem) = New List(Of MessageTemplateItem)()
        Public Property MegaCommentPresets As List(Of MegaCommentPreset) = New List(Of MegaCommentPreset)()
        Public Property DefaultMegaCommentId As String = "mega_balance"
    End Class

    Public Class GeminiCharacterSettings
        Public Property Version As Integer = 1
        Public Property ModelName As String = "gemini-4-hydrogen"
        Public Property PaidTierConfirmed As Boolean = False
        Public Property MaxImageEdgePx As Integer = 640
        Public Property JpegQuality As Integer = 75
        Public Property DefaultMaskStyle As String = "Black"
        Public Property DefaultOutputFormat As String = "CharWithSeries"
    End Class

    Public Class CharacterCandidate
        Public Property CharacterName As String = ""
        Public Property SeriesName As String = ""
        Public Property Confidence As String = ""
        Public Property Reason As String = ""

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

    Public Class MaskRegion
        Public Property Rect As Rectangle
        Public Property Style As String = "Black"
    End Class

    Public Class MegaExportResult
        Public Property Success As Boolean = False
        Public Property ShareUrl As String = ""
        Public Property Diagnostics As String = ""
        Public Property UsedTarget As String = ""
        Public Property Cancelled As Boolean = False
    End Class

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
