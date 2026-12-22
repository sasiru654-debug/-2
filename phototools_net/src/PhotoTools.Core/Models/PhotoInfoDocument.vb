Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic

Namespace Models

    Public Class PersonEntry
        Public Property Name As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property XAccount As String = ""
        Public Property XUrl As String = ""
        Public Property Comment As String = ""

        Public Function Clone() As PersonEntry
            Return New PersonEntry() With {
                .Name = Me.Name,
                .CostumeOrChar = Me.CostumeOrChar,
                .XAccount = Me.XAccount,
                .XUrl = Me.XUrl,
                .Comment = Me.Comment
            }
        End Function
    End Class

    Public Class PhotoInfoDocument
        Public Property FolderPath As String = ""
        Public Property FolderName As String = ""
        Public Property ShootDate As String = ""
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property Persons As List(Of PersonEntry) = New List(Of PersonEntry)()
        Public Property MegaLink As String = ""
        Public Property GigaFileLink As String = ""
        Public Property DlPassword As String = ""
        Public Property GigaFileExpiry As String = ""
        Public Property PicolinLink As String = ""
        Public Property PicolinPassword As String = ""
        Public Property PicolinExpiry As String = ""
        Public Property SentStatus As String = "未送付"
        Public Property IsSent As Boolean = False
        Public Property HasExplicitSentStatus As Boolean = False
        Public Property Notes As String = ""
        Public Property UpdatedAt As String = ""
        Public Property NeedsAutoRewrite As Boolean = False
    End Class

    Public Class SceneDocument
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property SourceFilePath As String = ""
    End Class

    Public Class FolderPair
        Public Property TargetFolder As String = ""
        Public Property RelativePath As String = ""
        Public Property DateFolderName As String = ""
        Public Property SubFolderRelative As String = ""
        Public Property IsDateRootMode As Boolean = False
        Public Property ImportFolder As String = ""
        Public Property ImportBaseRoot As String = ""
        Public Property DevFolder As String = ""
        Public Property DevBaseRoot As String = ""
        Public Property RawFolder As String = ""
        Public Property RawBaseRoot As String = ""
        Public Property StageName As String = "Working"
    End Class

    Public Class SameDayFolderItem
        Public Property RelativeSubPath As String = ""
        Public Property FullPath As String = ""
        Public Property LeafName As String = ""
        Public Property Depth As Integer = 0
        Public Property HasPhotoInfo As Boolean = False
        Public Property HasModelName As Boolean = False
        Public Property ModelSummary As String = ""
        Public Property IsSent As Boolean = False
        Public Property IsDateRoot As Boolean = False
    End Class

End Namespace
