Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    Public Class XHistorySearchDialog

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _filterDate As String
        Private _allItems As List(Of XHistoryEntry) = New List(Of XHistoryEntry)()
        Private _isInitialized As Boolean = False

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property SelectedEntry As XHistoryEntry = Nothing

        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _filterDate = ""
            InitializeComponent()
        End Sub

        Public Sub New(cfg As AppConfig, Optional filterDate As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _filterDate = If(filterDate, "").Trim()
            InitializeComponent()
        End Sub

        Private Sub XHistorySearchDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            _allItems = XHistoryService.LoadHistory(_cfg.XHistoryPath)
            If String.IsNullOrWhiteSpace(_filterDate) Then
                chkSameDate.Text = "同日のみ絞り込み"
                chkSameDate.Enabled = False
            Else
                chkSameDate.Text = String.Format("同日のみ ({0})", _filterDate)
                chkSameDate.Enabled = True
            End If
            chkSameDate.Checked = False
            _isInitialized = True
            RefreshList()
            txtQuery.Focus()
        End Sub

        Private Sub RefreshList()
            If lvHistory Is Nothing Then Return
            lvHistory.BeginUpdate()
            Try
                lvHistory.Items.Clear()
                Dim q As String = If(txtQuery.Text, "").Trim()
                Dim onlySameDate As Boolean = chkSameDate.Checked AndAlso Not String.IsNullOrWhiteSpace(_filterDate)
                Dim shown As Integer = 0

                For Each entry In _allItems
                    If entry Is Nothing Then Continue For
                    Dim nm As String = If(entry.Name, "")
                    Dim acc As String = If(entry.XAccount, "")
                    Dim dispDate As String = If(entry.LastDate, "")

                    If onlySameDate Then
                        Dim hasDate As Boolean =
                            String.Equals(dispDate, _filterDate, StringComparison.OrdinalIgnoreCase) OrElse
                            (entry.Dates IsNot Nothing AndAlso entry.Dates.Any(Function(d) String.Equals(If(d, "").Trim(), _filterDate, StringComparison.OrdinalIgnoreCase)))
                        If Not hasDate Then Continue For
                        dispDate = _filterDate
                    End If

                    If Not String.IsNullOrWhiteSpace(q) Then
                        Dim hitNm As Boolean = nm.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        Dim hitAcc As Boolean = acc.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        If Not (hitNm OrElse hitAcc) Then Continue For
                    End If

                    Dim lvi As New ListViewItem(nm) With {.Tag = entry}
                    lvi.SubItems.Add(acc)
                    lvi.SubItems.Add(dispDate)
                    lvi.SubItems.Add(If(entry.UpdatedAt, ""))
                    lvHistory.Items.Add(lvi)
                    shown += 1
                Next

                lblCount.Text = String.Format("表示件数: {0} 件 / 全 {1} 件", shown, _allItems.Count)
            Finally
                lvHistory.EndUpdate()
            End Try
        End Sub

        Private Sub SelectCurrentAndClose()
            If lvHistory.SelectedItems.Count = 0 Then Return
            Dim hit As XHistoryEntry = TryCast(lvHistory.SelectedItems(0).Tag, XHistoryEntry)
            If hit Is Nothing Then Return
            SelectedEntry = hit
            DialogResult = DialogResult.OK
            Close()
        End Sub

        Private Sub txtQuery_TextChanged(sender As Object, e As EventArgs) Handles txtQuery.TextChanged
            If Not _isInitialized Then Return
            RefreshList()
        End Sub

        Private Sub chkSameDate_CheckedChanged(sender As Object, e As EventArgs) Handles chkSameDate.CheckedChanged
            If Not _isInitialized Then Return
            RefreshList()
        End Sub

        Private Sub lvHistory_DoubleClick(sender As Object, e As EventArgs) Handles lvHistory.DoubleClick
            SelectCurrentAndClose()
        End Sub

        Private Sub btnSelect_Click(sender As Object, e As EventArgs) Handles btnSelect.Click
            If lvHistory.SelectedItems.Count = 0 Then
                MessageBox.Show(Me, "反映する履歴を一覧から選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            SelectCurrentAndClose()
        End Sub

        Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
