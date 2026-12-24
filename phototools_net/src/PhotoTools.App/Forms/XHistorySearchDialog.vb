Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 XHistorySearchDialog.vb
'   過去の X（旧Twitter）アカウント・被写体・作品キャラ履歴からキーワードや同日フィルタで素早く候補を検索・引用するダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 過去の X（旧Twitter）アカウント・被写体・作品キャラ履歴からキーワードや同日フィルタで素早く候補を検索・引用するダイアログ。
    ''' </summary>
    Public Class XHistorySearchDialog

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _filterDate As String
        Private _allItems As List(Of XHistoryEntry) = New List(Of XHistoryEntry)()
        Private _isInitialized As Boolean = False

        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property SelectedEntry As XHistoryEntry = Nothing

        ''' <summary>
        ''' XHistorySearchDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            _filterDate = ""
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' XHistorySearchDialog のインスタンスを初期化する（引数: cfg、filterDate）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, Optional filterDate As String = "")
            _cfg = If(cfg, ConfigService.Load())
            _filterDate = If(filterDate, "").Trim()
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' XHistorySearchDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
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
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
            txtQuery.Focus()
        End Sub

        ''' <summary>
        ''' 一覧について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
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

        ''' <summary>
        ''' 現在選択中・Closeについて項目を選択状態にする。
        ''' </summary>
        Private Sub SelectCurrentAndClose()
            If lvHistory.SelectedItems.Count = 0 Then Return
            Dim hit As XHistoryEntry = TryCast(lvHistory.SelectedItems(0).Tag, XHistoryEntry)
            If hit Is Nothing Then Return
            SelectedEntry = hit
            DialogResult = DialogResult.OK
            Close()
        End Sub

        ''' <summary>
        ''' 検索条件（txtQuery）の入力テキスト変更時イベントを処理する。
        ''' </summary>
        Private Sub txtQuery_TextChanged(sender As Object, e As EventArgs) Handles txtQuery.TextChanged
            If Not _isInitialized Then Return
            RefreshList()
        End Sub

        ''' <summary>
        ''' Same・撮影日（chkSameDate）のチェック状態変更時イベントを処理する。
        ''' </summary>
        Private Sub chkSameDate_CheckedChanged(sender As Object, e As EventArgs) Handles chkSameDate.CheckedChanged
            If Not _isInitialized Then Return
            RefreshList()
        End Sub

        ''' <summary>
        ''' 履歴（lvHistory）のダブルクリック時イベントを処理する。
        ''' </summary>
        Private Sub lvHistory_DoubleClick(sender As Object, e As EventArgs) Handles lvHistory.DoubleClick
            SelectCurrentAndClose()
        End Sub

        ''' <summary>
        ''' Select（btnSelect）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSelect_Click(sender As Object, e As EventArgs) Handles btnSelect.Click
            If lvHistory.SelectedItems.Count = 0 Then
                MessageBox.Show(Me, "反映する履歴を一覧から選択してください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If
            SelectCurrentAndClose()
        End Sub

        ''' <summary>
        ''' Cancel（btnCancel）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
            DialogResult = DialogResult.Cancel
            Close()
        End Sub

    End Class

End Namespace
