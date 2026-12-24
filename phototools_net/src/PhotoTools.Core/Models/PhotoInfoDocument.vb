Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 PhotoInfoDocument.vb
'   写真情報.txt・撮影シーン情報（scene.txt）・3ルート対フォルダ情報・同日フォルダ項目を表すデータモデル群。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Models

    ''' <summary>
    ''' 写真情報.txt 内の1名分の被写体情報（名前・作品・キャラ・Xアカウント・メモ等）を表すモデル。
    ''' </summary>
    Public Class PersonEntry
        Public Property Name As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property XAccount As String = ""
        Public Property XUrl As String = ""
        Public Property Comment As String = ""

        ''' <summary>
        ''' オブジェクトの複製を作成する。
        ''' </summary>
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

    ''' <summary>
    ''' 1フォルダ分の 写真情報.txt 全体（被写体一覧・各種配布URL・PW・保持期限・送付状態）を表すドキュメントモデル。
    ''' </summary>
    Public Class PhotoInfoDocument
        Public Property FolderPath As String = ""
        Public Property FolderName As String = ""
        Public Property ShootDate As String = ""
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property Persons As List(Of PersonEntry) = New List(Of PersonEntry)()
        Public Property MegaLink As String = ""
        Public Property GoogleDriveLink As String = ""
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

    ''' <summary>
    ''' 1撮影日分の撮影シーン情報（撮影区分・イベント/スタジオ名・個別フォルダ別シーン）を表すモデル。
    ''' </summary>
    Public Class SceneDocument
        Public Property Category As String = ""
        Public Property EventName As String = ""
        Public Property CostumeOrChar As String = ""
        Public Property SourceFilePath As String = ""
    End Class

    ''' <summary>
    ''' 同一撮影日／被写体に対応する取込元・RAW・現像後の3ルートパスと管理段階を束ねるモデル。
    ''' </summary>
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

    ''' <summary>
    ''' 同一撮影日内の前後フォルダ移動（Alt+←/→）で使用するフォルダ一覧項目。
    ''' </summary>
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
