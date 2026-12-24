Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 RelatedFoldersDialog.vb
'   同一被写体や関連する別撮影日のフォルダ一覧を提示し、ダブルクリックで即座に編集対象を切り替えられる関連フォルダ選択ダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Windows.Forms
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 同一被写体や関連する別撮影日のフォルダ一覧を提示し、ダブルクリックで即座に編集対象を切り替えられる関連フォルダ選択ダイアログ。
    ''' </summary>
    Public Class RelatedFoldersDialog

        Private ReadOnly _relatedFolders As List(Of RelatedModelFolder)
        Private ReadOnly _currentFolder As String

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property SelectedFolderPath As String = ""

        ''' <summary>
        ''' RelatedFoldersDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _relatedFolders = New List(Of RelatedModelFolder)()
            _currentFolder = ""
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' RelatedFoldersDialog のインスタンスを初期化する（引数: relatedFolders、currentFolder）。
        ''' </summary>
        Public Sub New(relatedFolders As List(Of RelatedModelFolder), currentFolder As String)
            _relatedFolders = If(relatedFolders, New List(Of RelatedModelFolder)())
            _currentFolder = If(currentFolder, "").TrimEnd("\"c)
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' RelatedFoldersDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub RelatedFoldersDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            lvRelated.BeginUpdate()
            Try
                lvRelated.Items.Clear()
                For Each rf In _relatedFolders
                    If rf Is Nothing OrElse String.IsNullOrWhiteSpace(rf.FolderPath) Then Continue For
                    Dim fp As String = rf.FolderPath.TrimEnd("\"c)
                    Dim isCurrent As Boolean = String.Equals(fp, _currentFolder, StringComparison.OrdinalIgnoreCase)
                    Dim lvi As New ListViewItem(If(isCurrent, "編集中", "関連")) With {.Tag = fp}
                    lvi.SubItems.Add(If(rf.CostumeOrChar, ""))
                    lvi.SubItems.Add(fp)
                    lvRelated.Items.Add(lvi)
                Next
                If lvRelated.Items.Count > 0 Then
                    lvRelated.Items(0).Selected = True
                End If
            Finally
                lvRelated.EndUpdate()
            End Try
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Switchについて実行前の確認ダイアログを表示して承諾を得る。
        ''' </summary>
        Private Sub ConfirmSwitch()
            If lvRelated.SelectedItems.Count = 0 Then Return
            Dim nextPath As String = TryCast(lvRelated.SelectedItems(0).Tag, String)
            If String.IsNullOrWhiteSpace(nextPath) Then Return
            SelectedFolderPath = nextPath
            DialogResult = DialogResult.OK
            Close()
        End Sub

        ''' <summary>
        ''' Switch（btnSwitch）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSwitch_Click(sender As Object, e As EventArgs) Handles btnSwitch.Click
            If lvRelated.SelectedItems.Count = 0 Then
                MessageBox.Show(Me, "切り替えるフォルダを一覧から選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            ConfirmSwitch()
        End Sub

        ''' <summary>
        ''' Related（lvRelated）のダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub lvRelated_DoubleClick(sender As Object, e As EventArgs) Handles lvRelated.DoubleClick
            ConfirmSwitch()
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
