Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ImportSortModels.vb
'   取込仕分け（ImportSortDialog）で使用するショット単位データ・フォルダノード・Undo履歴・移動進捗モデル群。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.IO

Namespace Models

    ''' <summary>
    ''' 取込後ファイル仕分け支援で扱う1ショット単位（同名JPG＋RAW＋サイドカーのまとまり）
    ''' </summary>
    Public Class ImportSortShot
        Public Property ShotId As String = ""
        Public Property CoreKey As String = ""
        Public Property BaseName As String = ""
        Public Property OriginalFolderRel As String = ""
        Public Property CurrentFolderRel As String = ""
        Public Property PreviewImagePath As String = ""
        Public Property PairedFilePaths As List(Of String) = New List(Of String)()
        Public Property PairedFileSizes As Dictionary(Of String, Long) = New Dictionary(Of String, Long)(StringComparer.OrdinalIgnoreCase)
        Public Property HasImage As Boolean = False
        Public Property HasRaw As Boolean = False
        Public Property RawExtensionLabel As String = ""
        Public Property TotalBytes As Long = 0
        Public Property CaptureTime As DateTime = DateTime.MinValue

        Public Const TrashRelPath As String = "::TRASH::"

        Public ReadOnly Property IsMarkedForDelete As Boolean
            Get
                Return String.Equals(If(CurrentFolderRel, ""), TrashRelPath, StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property IsPendingMove As Boolean
            Get
                Return Not IsMarkedForDelete AndAlso Not String.Equals(If(OriginalFolderRel, ""), If(CurrentFolderRel, ""), StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property IsPendingChange As Boolean
            Get
                Return IsPendingMove OrElse IsMarkedForDelete
            End Get
        End Property

        Public ReadOnly Property FileCount As Integer
            Get
                Return If(PairedFilePaths IsNot Nothing, PairedFilePaths.Count, 0)
            End Get
        End Property

        ''' <summary>
        ''' 3ルート対・バッジ・文字列について対象の値または情報を取得する。
        ''' </summary>
        Public Function GetPairBadgeText() As String
            Dim rawTag As String = If(String.IsNullOrWhiteSpace(RawExtensionLabel), "RAW", RawExtensionLabel.TrimStart("."c).ToUpperInvariant())
            If HasImage AndAlso HasRaw Then
                Return "JPG+" & rawTag
            ElseIf HasImage Then
                Dim ext As String = If(Not String.IsNullOrWhiteSpace(PreviewImagePath), Path.GetExtension(PreviewImagePath).TrimStart("."c).ToUpperInvariant(), "IMG")
                If String.IsNullOrWhiteSpace(ext) Then ext = "IMG"
                Return ext
            ElseIf HasRaw Then
                Return rawTag
            End If
            Return "FILE"
        End Function
    End Class

    ''' <summary>
    ''' ツリー表示用のフォルダノード情報（ディスク既存・仮想新規の両対応）
    ''' </summary>
    Public Class ImportSortFolderNode
        Public Property RelPath As String = ""
        Public Property Name As String = ""
        Public Property ExistsOnDisk As Boolean = False
        Public Property ShortcutIndex As Integer = 0
        Public Property AccentColorArgb As Integer = Color.FromArgb(37, 99, 235).ToArgb()

        Public ReadOnly Property IsRoot As Boolean
            Get
                Return String.IsNullOrWhiteSpace(RelPath)
            End Get
        End Property

        Public ReadOnly Property IsTrash As Boolean
            Get
                Return String.Equals(If(RelPath, ""), ImportSortShot.TrashRelPath, StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        ''' <summary>
        ''' Accent・配色について対象の値または情報を取得する。
        ''' </summary>
        Public Function GetAccentColor() As Color
            Return Color.FromArgb(AccentColorArgb)
        End Function
    End Class

    ''' <summary>
    ''' 取込元日付フォルダ全体の仕分けワークスペース状態
    ''' </summary>
    Public Class ImportSortWorkspace
        Public Property RootFolder As String = ""
        Public Property RawRootFolder As String = ""
        Public Property RootDisplayName As String = ""
        Public Property Folders As List(Of ImportSortFolderNode) = New List(Of ImportSortFolderNode)()
        Public Property Shots As List(Of ImportSortShot) = New List(Of ImportSortShot)()

        Private _rawRootExistsCheckedPath As String = Nothing
        Private _rawRootExistsCached As Boolean = False

        Public ReadOnly Property HasRawRoot As Boolean
            Get
                If String.IsNullOrWhiteSpace(RawRootFolder) OrElse
                   String.Equals(RawRootFolder, RootFolder, StringComparison.OrdinalIgnoreCase) Then
                    Return False
                End If
                If Not String.Equals(_rawRootExistsCheckedPath, RawRootFolder, StringComparison.OrdinalIgnoreCase) Then
                    _rawRootExistsCheckedPath = RawRootFolder
                    _rawRootExistsCached = Directory.Exists(RawRootFolder)
                End If
                Return _rawRootExistsCached
            End Get
        End Property
    End Class

    ''' <summary>
    ''' 1ファイル分の移動Undo記録
    ''' </summary>
    Public Class ImportSortUndoEntry
        Public Property SourcePath As String = ""
        Public Property DestinationPath As String = ""
    End Class

    ''' <summary>
    ''' 確定一括移動1回分のUndoトランザクション記録
    ''' </summary>
    Public Class ImportSortUndoBatch
        Public Property BatchId As String = ""
        Public Property RootFolder As String = ""
        Public Property ExecutedAtIso As String = ""
        Public Property ShotCount As Integer = 0
        Public Property CreatedDirectories As List(Of String) = New List(Of String)()
        Public Property MovedEntries As List(Of ImportSortUndoEntry) = New List(Of ImportSortUndoEntry)()
    End Class

    ''' <summary>
    ''' ローカルJSONに保存するUndo履歴ストア
    ''' </summary>
    Public Class ImportSortUndoHistoryStore
        Public Property Batches As List(Of ImportSortUndoBatch) = New List(Of ImportSortUndoBatch)()
    End Class

    ''' <summary>
    ''' 非同期移動・Undo中の進捗情報
    ''' </summary>
    Public Class ImportSortMoveProgress
        Public Property CompletedShots As Integer = 0
        Public Property TotalShots As Integer = 0
        Public Property CompletedFiles As Integer = 0
        Public Property TotalFiles As Integer = 0
        Public Property MovedShots As Integer = 0
        Public Property DeletedShots As Integer = 0
        Public Property PhaseText As String = ""
        Public Property CurrentLabel As String = ""
    End Class

    ''' <summary>
    ''' 確定一括移動の実行結果
    ''' </summary>
    Public Class ImportSortExecutionResult
        Public Property MovedShotCount As Integer = 0
        Public Property MovedFileCount As Integer = 0
        Public Property DeletedShotCount As Integer = 0
        Public Property DeletedFileCount As Integer = 0
        Public Property SkippedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property CreatedFolderCount As Integer = 0
        Public Property UndoBatch As ImportSortUndoBatch = Nothing
        Public Property Errors As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' 直前移動Undoの実行結果
    ''' </summary>
    Public Class ImportSortUndoResult
        Public Property RestoredFileCount As Integer = 0
        Public Property SkippedCount As Integer = 0
        Public Property FailedCount As Integer = 0
        Public Property RemovedEmptyFolderCount As Integer = 0
        Public Property Errors As List(Of String) = New List(Of String)()
    End Class

End Namespace
