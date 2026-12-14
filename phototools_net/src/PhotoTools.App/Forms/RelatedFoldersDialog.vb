Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Windows.Forms
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class RelatedFoldersDialog

        Private ReadOnly _relatedFolders As List(Of RelatedModelFolder)
        Private ReadOnly _currentFolder As String

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property SelectedFolderPath As String = ""

        Public Sub New()
            _relatedFolders = New List(Of RelatedModelFolder)()
            _currentFolder = ""
            InitializeComponent()
        End Sub

        Public Sub New(relatedFolders As List(Of RelatedModelFolder), currentFolder As String)
            _relatedFolders = If(relatedFolders, New List(Of RelatedModelFolder)())
            _currentFolder = If(currentFolder, "").TrimEnd("\"c)
            InitializeComponent()
        End Sub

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
        End Sub

        Private Sub ConfirmSwitch()
            If lvRelated.SelectedItems.Count = 0 Then Return
            Dim nextPath As String = TryCast(lvRelated.SelectedItems(0).Tag, String)
            If String.IsNullOrWhiteSpace(nextPath) Then Return
            SelectedFolderPath = nextPath
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Sub btnSwitch_Click(sender As Object, e As EventArgs) Handles btnSwitch.Click
            If lvRelated.SelectedItems.Count = 0 Then
                MessageBox.Show(Me, "切り替えるフォルダを一覧から選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            ConfirmSwitch()
        End Sub

        Private Sub lvRelated_DoubleClick(sender As Object, e As EventArgs) Handles lvRelated.DoubleClick
            ConfirmSwitch()
        End Sub

        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
