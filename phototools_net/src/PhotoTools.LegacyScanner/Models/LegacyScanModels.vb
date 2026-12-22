Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic

Namespace Models

    Public Enum LegacyFindingStatus
        Pending = 0
        AutoReady = 1
        NeedsDecision = 2
        UnreadableOnly = 3
        Applied = 4
        Excluded = 5
    End Enum

    Public Enum NonPhotoFileStatus
        AccountExtracted = 0
        NeedsDecision = 1
        NoAccount = 2
        Excluded = 3
        Applied = 4
    End Enum

    Public Enum CandidatePhotoKind
        Unknown = 0
        SmartphoneScreen = 1
        BusinessCard = 2
        Sketchbook = 3
        QrCode = 4
    End Enum

    Public Enum OcrPresetKind
        Standard = 0
        DarkModeInvert = 1
        BusinessCardUpscale = 2
        SketchbookHighContrast = 3
        RotateAll4 = 4
        ExhaustiveAll = 5
    End Enum

    Public Enum ScanDepthMode
        Fast = 0
        Balanced = 1
        Thorough = 2
    End Enum

    Public Enum DecisionPromptKind
        None = 0
        DbConflict = 1
        MultipleAccounts = 2
        OnlineNameFailed = 3
        UnknownNonPhoto = 4
        UnreadableImage = 5
    End Enum

    Public Enum OnlineNameLookupState
        NotFetched = 0
        FromLocalDb = 1
        FetchedOnline = 2
        NotFoundOrSuspended = 3
        NetworkError = 4
    End Enum

    Public Enum ConflictResolutionMode
        MergeAppend = 0
        OverwriteExisting = 1
        KeepExisting = 2
        AddAsAlias = 3
    End Enum

    Public Class DetectedAccountCandidate
        Public Property Handle As String = ""
        Public Property DisplayName As String = ""
        Public Property LocalDbName As String = ""
        Public Property OnlineLookupState As OnlineNameLookupState = OnlineNameLookupState.NotFetched
        Public Property OnlineStatusNote As String = ""
        Public Property SourceKind As String = ""
        Public Property SourcePath As String = ""
        Public Property Confidence As Integer = 0
        Public Property Selected As Boolean = True
        Public Property RawSnippet As String = ""

        Public Function EffectiveDisplayName() As String
            If Not String.IsNullOrWhiteSpace(DisplayName) Then Return DisplayName.Trim()
            If Not String.IsNullOrWhiteSpace(LocalDbName) Then Return LocalDbName.Trim()
            Return ""
        End Function
    End Class

    Public Class FolderFindingRecord
        Public Property FolderKey As String = ""
        Public Property ShootDate As String = ""
        Public Property FolderLeafName As String = ""
        Public Property StageName As String = "Working"
        Public Property DevFolder As String = ""
        Public Property DevBaseRoot As String = ""
        Public Property ImportFolder As String = ""
        Public Property ImportBaseRoot As String = ""
        Public Property RawFolder As String = ""
        Public Property RawBaseRoot As String = ""
        Public Property AllMatchedFolders As List(Of String) = New List(Of String)()
        Public Property ExistingDbAccounts As List(Of String) = New List(Of String)()
        Public Property ExistingDbNames As List(Of String) = New List(Of String)()
        Public Property Candidates As List(Of DetectedAccountCandidate) = New List(Of DetectedAccountCandidate)()
        Public Property Status As LegacyFindingStatus = LegacyFindingStatus.Pending
        Public Property DecisionKind As DecisionPromptKind = DecisionPromptKind.None
        Public Property DecisionReason As String = ""
        Public Property ConflictResolution As ConflictResolutionMode = ConflictResolutionMode.MergeAppend
        Public Property DecisionResolutionNote As String = ""
        Public Property UnreadableImageCount As Integer = 0
        Public Property NonPhotoFileCount As Integer = 0
        Public Property AppliedAtIso As String = ""
        Public Property LastScannedAtIso As String = ""
        Public Property LastScanPassCount As Integer = 0
    End Class

    Public Class NonPhotoFileRecord
        Public Property FullPath As String = ""
        Public Property FileName As String = ""
        Public Property Extension As String = ""
        Public Property RootLabel As String = ""
        Public Property FolderKey As String = ""
        Public Property FileSizeBytes As Long = 0
        Public Property LastWriteTimeIso As String = ""
        Public Property IsTextReadable As Boolean = False
        Public Property ContentSnippet As String = ""
        Public Property ExtractedHandles As List(Of String) = New List(Of String)()
        Public Property EstimatedName As String = ""
        Public Property Status As NonPhotoFileStatus = NonPhotoFileStatus.NoAccount
        Public Property DecisionNote As String = ""
        Public Property IsExcluded As Boolean = False
    End Class

    Public Class CandidateImageRecord
        Public Property FullPath As String = ""
        Public Property FileName As String = ""
        Public Property RootLabel As String = ""
        Public Property FolderKey As String = ""
        Public Property Kind As CandidatePhotoKind = CandidatePhotoKind.Unknown
        Public Property HeuristicScore As Integer = 0
        Public Property ScoreBreakdown As String = ""
        Public Property HasExifCamera As Boolean = False
        Public Property TriedPresets As List(Of String) = New List(Of String)()
        Public Property QrText As String = ""
        Public Property RawOcrText As String = ""
        Public Property ExtractedHandles As List(Of String) = New List(Of String)()
        Public Property EstimatedName As String = ""
        Public Property IsReadableSuccess As Boolean = False
        Public Property IsExcluded As Boolean = False
        Public Property ManualHandle As String = ""
        Public Property ManualName As String = ""
        Public Property Note As String = ""
    End Class

    Public Class OnlineProfileCacheEntry
        Public Property Handle As String = ""
        Public Property DisplayName As String = ""
        Public Property State As OnlineNameLookupState = OnlineNameLookupState.NotFetched
        Public Property DetailMessage As String = ""
        Public Property FetchedAtIso As String = ""
    End Class

    Public Class LegacyIgnoreRules
        Public Property IgnoredImagePaths As List(Of String) = New List(Of String)()
        Public Property IgnoredNonPhotoPaths As List(Of String) = New List(Of String)()
        Public Property IgnoredHandles As List(Of String) = New List(Of String)()
        Public Property IgnoredFileNames As List(Of String) = New List(Of String)()
    End Class

    Public Class ScanOptionsConfig
        Public Property IncludeImportRoot1 As Boolean = True
        Public Property IncludeImportRoot2 As Boolean = True
        Public Property IncludeImportArchiveRoot As Boolean = True
        Public Property IncludeDevelopedRoot As Boolean = True
        Public Property IncludeDevelopedArchiveRoot As Boolean = True
        Public Property IncludeRawSaveRoot As Boolean = True
        Public Property IncludeRawSaveRoot2 As Boolean = True
        Public Property IncludeRawArchiveRoot As Boolean = True
        Public Property DateFromFilter As String = ""
        Public Property DateToFilter As String = ""
        Public Property OnlyMissingDbAccounts As Boolean = False
        Public Property OnlyUnresolvedFolders As Boolean = False
        Public Property IncludePhotoInfoTxtInNonPhoto As Boolean = False
        Public Property ScanImagesEnabled As Boolean = True
        Public Property AutoFetchOnlineNamesAfterScan As Boolean = True
        Public Property ScanDepth As ScanDepthMode = ScanDepthMode.Balanced
        Public Property ImageSensitivity As Integer = 55
        Public Property FastEdgePhotoCount As Integer = 4
        Public Property DefaultOcrPreset As OcrPresetKind = OcrPresetKind.Standard
    End Class

    Public Class LegacyScanSession
        Public Property SchemaVersion As Integer = 1
        Public Property UpdatedAtIso As String = ""
        Public Property TotalRunCount As Integer = 0
        Public Property Options As ScanOptionsConfig = New ScanOptionsConfig()
        Public Property FolderFindings As List(Of FolderFindingRecord) = New List(Of FolderFindingRecord)()
        Public Property NonPhotoFiles As List(Of NonPhotoFileRecord) = New List(Of NonPhotoFileRecord)()
        Public Property CandidateImages As List(Of CandidateImageRecord) = New List(Of CandidateImageRecord)()
        Public Property OnlineProfileCache As Dictionary(Of String, OnlineProfileCacheEntry) = New Dictionary(Of String, OnlineProfileCacheEntry)(StringComparer.OrdinalIgnoreCase)
        Public Property IgnoreRules As LegacyIgnoreRules = New LegacyIgnoreRules()
    End Class

    Public Class ScanProgressInfo
        Public Property PhaseLabel As String = ""
        Public Property CurrentPath As String = ""
        Public Property ProcessedCount As Integer = 0
        Public Property TotalCount As Integer = 0
        Public Property FoundNonPhotoCount As Integer = 0
        Public Property FoundCandidateImageCount As Integer = 0
        Public Property FoundAccountFolderCount As Integer = 0
        Public Property UnreadableImageCount As Integer = 0
    End Class

    Public Class ApplyPreviewItem
        Public Property Selected As Boolean = True
        Public Property FolderKey As String = ""
        Public Property TargetTxtPath As String = ""
        Public Property ExistingSummary As String = ""
        Public Property NewSummary As String = ""
        Public Property ActionSummary As String = ""
        Public Property Finding As FolderFindingRecord = Nothing
    End Class

    Public Class ApplyExecutionResult
        Public Property BackupPath As String = ""
        Public Property AppliedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property SkippedCount As Integer = 0
        Public Property Logs As List(Of String) = New List(Of String)()
    End Class

End Namespace
