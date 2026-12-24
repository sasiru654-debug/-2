Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 ApplyPreviewDialog.vb
'   発掘・確定した Xアカウントおよび被写体情報を SQLite DB・写真情報.txt へ書き戻す前の差分確認・一括反映ダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.Core.Models
Imports PhotoTools.LegacyScanner.Models
Imports PhotoTools.LegacyScanner.Services

Namespace Forms

    ''' <summary>
    ''' 発掘・確定した Xアカウントおよび被写体情報を SQLite DB・写真情報.txt へ書き戻す前の差分確認・一括反映ダイアログ。
    ''' </summary>
    Public Class ApplyPreviewDialog

        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _session As LegacyScanSession
        Private ReadOnly _items As List(Of ApplyPreviewItem)
        Private _isBinding As Boolean = False
        Private _isLoaded As Boolean = False
        <Browsable(False)>
        <DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
        Public Property AppliedCount As Integer = 0

        ''' <summary>
        ''' ApplyPreviewDialog のインスタンスを初期化する（引数: cfg、session、items）。
        ''' </summary>
        Public Sub New(cfg As AppConfig, session As LegacyScanSession, items As List(Of ApplyPreviewItem))
            _cfg = cfg
            _session = session
            _items = If(items, New List(Of ApplyPreviewItem)())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' フォームの初回読み込み時に初期データ設定と表示準備を行う。
        ''' </summary>
        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            BindItems()
            _isLoaded = True
            PhotoTools.Core.Infrastructure.UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' Itemsについてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindItems()
            _isBinding = True
            lvPreview.BeginUpdate()
            Try
                lvPreview.Items.Clear()
                For Each item In _items
                    If item Is Nothing Then Continue For
                    Dim lvi As New ListViewItem(item.FolderKey) With {
                        .Checked = item.Selected,
                        .Tag = item
                    }
                    lvi.SubItems.Add(item.ActionSummary)
                    lvi.SubItems.Add(item.ExistingSummary)
                    lvi.SubItems.Add(item.NewSummary)
                    lvi.SubItems.Add(item.TargetTxtPath)
                    lvPreview.Items.Add(lvi)
                Next
            Finally
                lvPreview.EndUpdate()
                _isBinding = False
            End Try
            UpdateSummaryLabel()
        End Sub

        ''' <summary>
        ''' サマリー・ラベルについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateSummaryLabel()
            If IsDisposed OrElse Disposing Then Return
            If lblSummary Is Nothing OrElse btnExecuteApply Is Nothing OrElse _items Is Nothing Then Return
            Dim checkedCnt As Integer = _items.Where(Function(x) x IsNot Nothing AndAlso x.Selected).Count()
            lblSummary.Text = String.Format("反映対象: {0} / {1}件（実行前に phototools.db の自動バックアップを作成します）", checkedCnt, _items.Count)
            btnExecuteApply.Enabled = (checkedCnt > 0)
        End Sub

        ''' <summary>
        ''' ログについて末尾へ追記する。
        ''' </summary>
        Private Sub AppendLog(msg As String)
            If IsDisposed OrElse Disposing Then Return
            If InvokeRequired Then
                BeginInvoke(New Action(Of String)(AddressOf AppendLog), msg)
                Return
            End If
            txtLog.AppendText(String.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, msg, ControlChars.CrLf))
        End Sub

        ''' <summary>
        ''' プレビュー（lvPreview）の一覧項目チェック変更時イベントを処理する。
        ''' </summary>
        Private Sub lvPreview_ItemChecked(sender As Object, e As ItemCheckedEventArgs) Handles lvPreview.ItemChecked
            If _isBinding OrElse Not _isLoaded OrElse e Is Nothing OrElse e.Item Is Nothing Then Return
            Dim item As ApplyPreviewItem = TryCast(e.Item.Tag, ApplyPreviewItem)
            If item IsNot Nothing Then item.Selected = e.Item.Checked
            UpdateSummaryLabel()
        End Sub

        ''' <summary>
        ''' Select・全体（btnSelectAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSelectAll_Click(sender As Object, e As EventArgs) Handles btnSelectAll.Click
            SetAllItemsChecked(True)
        End Sub

        ''' <summary>
        ''' Clear・全体（btnClearAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClearAll_Click(sender As Object, e As EventArgs) Handles btnClearAll.Click
            SetAllItemsChecked(False)
        End Sub

        ''' <summary>
        ''' 全体・Items・Checkedについて対象の値を設定する。
        ''' </summary>
        Private Sub SetAllItemsChecked(isChecked As Boolean)
            _isBinding = True
            lvPreview.BeginUpdate()
            Try
                For Each item In _items
                    If item IsNot Nothing Then item.Selected = isChecked
                Next
                For Each lvi As ListViewItem In lvPreview.Items
                    If lvi IsNot Nothing Then lvi.Checked = isChecked
                Next
            Finally
                lvPreview.EndUpdate()
                _isBinding = False
            End Try
            UpdateSummaryLabel()
        End Sub

        ''' <summary>
        ''' Execute・Apply（btnExecuteApply）のクリック時イベントを処理する。
        ''' </summary>
        Private Async Sub btnExecuteApply_Click(sender As Object, e As EventArgs) Handles btnExecuteApply.Click
            Dim selectedCount As Integer = _items.Where(Function(x) x.Selected).Count()
            If selectedCount = 0 Then Return

            Dim ans As DialogResult = MessageBox.Show(
                Me,
                String.Format("選択した {0} フォルダを phototools.db{1} へ反映します。{2}実行前に自動バックアップを作成します。よろしいですか？",
                              selectedCount,
                              If(chkWritePhotoInfoTxt.Checked, " および 写真情報.txt", ""),
                              Environment.NewLine),
                "一括反映の確認",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question)
            If ans <> DialogResult.Yes Then Return

            btnExecuteApply.Enabled = False
            btnSelectAll.Enabled = False
            btnClearAll.Enabled = False
            lvPreview.Enabled = False
            txtLog.Clear()

            Dim writeTxt As Boolean = chkWritePhotoInfoTxt.Checked
            Dim syncAll As Boolean = chkSyncAllStageTxt.Checked

            Try
                ' UIフリーズを防ぐため重い処理をバックグラウンドスレッドで非同期実行する
                Dim res As ApplyExecutionResult = Await Task.Run(Function() LegacyDbApplyService.ExecuteApply(
                                                                     _cfg, _session, _items, writeTxt, syncAll, AddressOf AppendLog))
                AppliedCount = res.AppliedCount
                MessageBox.Show(
                    Me,
                    String.Format("反映処理が完了しました。{0}成功: {1}件 / 失敗: {2}件 / スキップ: {3}件",
                                  Environment.NewLine, res.AppliedCount, res.FailedCount, res.SkippedCount),
                    "反映完了",
                    MessageBoxButtons.OK,
                    If(res.FailedCount > 0, MessageBoxIcon.Warning, MessageBoxIcon.Information))
                DialogResult = DialogResult.OK
            Catch ex As Exception
                AppendLog("[致命的エラー] " & ex.Message)
                MessageBox.Show(Me, "反映中にエラーが発生しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
                btnExecuteApply.Enabled = True
                btnSelectAll.Enabled = True
                btnClearAll.Enabled = True
                lvPreview.Enabled = True
            End Try
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

    End Class

End Namespace
