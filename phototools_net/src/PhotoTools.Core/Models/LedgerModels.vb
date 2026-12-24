Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 LedgerModels.vb
'   Excel管理台帳および台帳ビューアで扱う撮影台帳行・ルート解決インデックス・補完修復結果モデル群。
' ============================================================================

Imports System
Imports System.Collections.Generic

Namespace Models

    ''' <summary>
    ''' 写真管理一覧.xlsx 全22列（A〜V列）データモデル（REV-66/67 100% 互換）
    ''' </summary>
    Public Class LedgerRow
        Public Property ShootDate As String = ""             ' A: 撮影日
        Public Property Category As String = ""              ' B: 撮影区分
        Public Property EventName As String = ""             ' C: 催事・場所名
        Public Property CostumeOrChar As String = ""         ' D: 衣装・キャラ名
        Public Property ModelName As String = ""             ' E: モデル名
        Public Property XAccount As String = ""              ' F: Xアカウント
        Public Property XUrl As String = ""                  ' G: X_URL
        Public Property MultiFolder As String = ""           ' H: 複数フォルダ
        Public Property SentStatus As String = "未送付"      ' I: データ送付状況
        Public Property Comment As String = ""               ' J: コメント
        Public Property MegaLink As String = ""              ' K: MEGAリンク
        Public Property GigaFileLink As String = ""          ' L: ギガファイル便リンク
        Public Property PicolinLink As String = ""           ' SQLite拡張: Picolinリンク（ビューア表示・検索用）
        Public Property RelativePath As String = ""          ' M: 相対パス
        Public Property FolderName As String = ""            ' N: フォルダ名
        Public Property ImportBaseFolder As String = ""      ' O: 取込フォルダ（ベースのみ）
        Public Property DevBaseFolder As String = ""         ' P: 現像後フォルダ（ベースのみ）
        Public Property RawBaseFolder As String = ""         ' Q: RAWフォルダ（ベースのみ）
        Public Property PersonIndex As String = "1"          ' R: 人物連番
        Public Property UpdatedAt As String = ""             ' S: 最終更新日時
        ' T: 取込リンク / U: 現像後リンク / V: RAWリンク は OpenXML HYPERLINK 数式として出力

        ''' <summary>
        ''' Unique・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetUniqueKey() As String
            Dim relKey As String = If(RelativePath, "").Trim().Trim("\"c, "/"c).ToLowerInvariant()
            Dim mdlKey As String = If(ModelName, "").Trim().ToLowerInvariant()
            Dim idxKey As String = If(String.IsNullOrWhiteSpace(PersonIndex), "1", PersonIndex.Trim())
            Return relKey & "|" & mdlKey & "|" & idxKey
        End Function

        ''' <summary>
        ''' Array・22に関する処理を実行する。
        ''' </summary>
        Public Function ToArray22() As String()
            Return New String() {
                If(ShootDate, ""),
                If(Category, ""),
                If(EventName, ""),
                If(CostumeOrChar, ""),
                If(ModelName, ""),
                If(XAccount, ""),
                If(XUrl, ""),
                If(MultiFolder, ""),
                If(SentStatus, ""),
                If(Comment, ""),
                If(MegaLink, ""),
                If(GigaFileLink, ""),
                If(RelativePath, ""),
                If(FolderName, ""),
                If(ImportBaseFolder, ""),
                If(DevBaseFolder, ""),
                If(RawBaseFolder, ""),
                If(PersonIndex, "1"),
                If(UpdatedAt, ""),
                "",
                "",
                ""
            }
        End Function
    End Class

    ''' <summary>
    ''' 各ルートから解決された撮影日・被写体フォルダのパスと存在情報を保持するモデル。
    ''' </summary>
    Public Class RootResolvedEntry
        Public Property RelativePath As String = ""
        Public Property BaseFolder As String = ""
        Public Property FullFolderPath As String = ""
        Public Property StagePriority As Integer = 0
    End Class

    ''' <summary>
    ''' 全段階・全ルートのフォルダ解決結果を高速検索できるようまとめたインデックス。
    ''' </summary>
    Public Class AllRootsIndex
        Public Property DevByRel As Dictionary(Of String, RootResolvedEntry) = New Dictionary(Of String, RootResolvedEntry)(StringComparer.OrdinalIgnoreCase)
        Public Property ImportByRel As Dictionary(Of String, RootResolvedEntry) = New Dictionary(Of String, RootResolvedEntry)(StringComparer.OrdinalIgnoreCase)
        Public Property RawByRel As Dictionary(Of String, RootResolvedEntry) = New Dictionary(Of String, RootResolvedEntry)(StringComparer.OrdinalIgnoreCase)
        Public Property AllRelativePaths As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Public Property OnlineRootsCount As Integer = 0
        Public Property OfflineRoots As List(Of String) = New List(Of String)()
    End Class

    ''' <summary>
    ''' 管理台帳の欠損データ補完・修復処理の結果件数を保持するモデル。
    ''' </summary>
    Public Class BackfillHealResult
        Public Property ScannedRelativeCount As Integer = 0
        Public Property AddedNewRowCount As Integer = 0
        Public Property FilledBlankCellCount As Integer = 0
        Public Property HealedBrokenLinkCount As Integer = 0
        Public Property DateRepairedCount As Integer = 0
        Public Property CategoryClearedCount As Integer = 0
        Public Property PreservedOfflineCount As Integer = 0
        Public Property TotalRowsAfter As Integer = 0
        Public Property ViewerCopySynced As Boolean = False
        Public Property Messages As List(Of String) = New List(Of String)()
    End Class

End Namespace
