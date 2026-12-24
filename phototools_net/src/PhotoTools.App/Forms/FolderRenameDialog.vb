Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 FolderRenameDialog.vb
'   日付フォルダ配下の子・孫フォルダ名変更プレビューを表示し、取込・RAW・現像後・Excel台帳・DB への一括連動リネームを実行するダイアログ。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' 日付フォルダ配下の子・孫フォルダ名変更プレビューを表示し、取込・RAW・現像後・Excel台帳・DB への一括連動リネームを実行するダイアログ。
    ''' </summary>
    Partial Public Class FolderRenameDialog
        Inherits Form

        ''' <summary>
        ''' コンボボックス・オプション・項目（ComboOptionItem）を表すクラス。
        ''' </summary>
        Private Class ComboOptionItem
            Public Property Label As String = ""
            Public Property Value As Object
            ''' <summary>
            ''' デバッグや一覧表示向けの文字列表現を返す。
            ''' </summary>
            Public Overrides Function ToString() As String
                Return Label
            End Function
        End Class

        Private ReadOnly _dateKey As String
        Private ReadOnly _importDateDir As String
        Private ReadOnly _rawDateDir As String
        Private ReadOnly _devDateDir As String
        Private ReadOnly _cfg As AppConfig
        Private ReadOnly _isSingleMode As Boolean
        Private ReadOnly _plans As List(Of FolderRenamePlanItem)
        Private _isBinding As Boolean = True
        Private _executionResult As FolderRenameBatchResult = Nothing

        Public ReadOnly Property ExecutionResult As FolderRenameBatchResult
            Get
                Return _executionResult
            End Get
        End Property

        ''' <summary>
        ''' FolderRenameDialog のインスタンスを初期化する（引数: dateKey、importDateDir、rawDateDir、devDateDir）。
        ''' </summary>
        Public Sub New(dateKey As String,
                       importDateDir As String,
                       rawDateDir As String,
                       devDateDir As String,
                       plans As List(Of FolderRenamePlanItem),
                       cfg As AppConfig,
                       Optional isSingleMode As Boolean = False)
            InitializeComponent()
            Try
                Dim appIcon As System.Drawing.Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If appIcon IsNot Nothing Then Me.Icon = appIcon
            Catch
            End Try

            _dateKey = If(dateKey, "").Trim()
            _importDateDir = If(importDateDir, "").Trim()
            _rawDateDir = If(rawDateDir, "").Trim()
            _devDateDir = If(devDateDir, "").Trim()
            _cfg = cfg
            _isSingleMode = isSingleMode
            _plans = If(plans, New List(Of FolderRenamePlanItem)())

            If _isSingleMode Then
                Me.ClientSize = New Size(900, 316)
                Me.MinimumSize = New Size(780, 290)
                Me.Text = "フォルダ名変更の確認（名前／キャラ名・3ルート連動）"
                pnlBatchBar.Visible = False
                btnReapplyAll.Text = "ルールで再生成"
                If _plans.Count = 1 Then
                    lblBanner.Text = String.Format("対象: {0}\{1}  （取込・現像後・RAW・Excel台帳を連動更新／※日付フォルダは対象外）",
                                                   _dateKey, _plans(0).RelativeSubPath)
                End If
            Else
                lblBanner.Text = String.Format("日付フォルダ「{0}」配下の子・孫フォルダ一括変更（取込・現像後・RAW・Excel台帳を連動更新／※日付フォルダは対象外）", _dateKey)
            End If

            InitOptionControls()
            BindPlansToGrid()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' オプション・コントロール群について初期化する。
        ''' </summary>
        Private Sub InitOptionControls()
            _isBinding = True
            Try
                Dim savedOpts As FolderRenameOptions = FolderRenameService.CreateOptionsFromConfig(_cfg)

                cmbPattern.Items.Clear()
                cmbPattern.Items.Add(New ComboOptionItem() With {.Label = "名前のみ", .Value = FolderRenamePattern.NameOnly})
                cmbPattern.Items.Add(New ComboOptionItem() With {.Label = "キャラクター名のみ", .Value = FolderRenamePattern.CharacterOnly})
                cmbPattern.Items.Add(New ComboOptionItem() With {.Label = "名前_キャラクター名", .Value = FolderRenamePattern.NameAndCharacter})
                cmbPattern.Items.Add(New ComboOptionItem() With {.Label = "キャラクター名_名前", .Value = FolderRenamePattern.CharacterAndName})

                Dim patIdx As Integer = 2
                For i As Integer = 0 To cmbPattern.Items.Count - 1
                    Dim it As ComboOptionItem = DirectCast(cmbPattern.Items(i), ComboOptionItem)
                    If DirectCast(it.Value, FolderRenamePattern) = savedOpts.Pattern Then
                        patIdx = i
                        Exit For
                    End If
                Next
                cmbPattern.SelectedIndex = patIdx

                cmbMultiPerson.Items.Clear()
                cmbMultiPerson.Items.Add(New ComboOptionItem() With {.Label = "1人目のみ（既定）", .Value = Tuple.Create(FolderRenameMultiPersonMode.FirstPerson, 0)})
                cmbMultiPerson.Items.Add(New ComboOptionItem() With {.Label = "全員を連結（A_B）", .Value = Tuple.Create(FolderRenameMultiPersonMode.AllJoined, 0)})

                ' 単一モードで複数人登録されている場合は、特定の人物を直接選べる項目も追加
                If _isSingleMode AndAlso _plans.Count = 1 AndAlso _plans(0).Persons IsNot Nothing AndAlso _plans(0).Persons.Count > 1 Then
                    Dim persons As List(Of PersonEntry) = _plans(0).Persons
                    For pi As Integer = 0 To persons.Count - 1
                        Dim p As PersonEntry = persons(pi)
                        Dim nm As String = If(p.Name, "").Trim()
                        Dim ch As String = If(p.CostumeOrChar, "").Trim()
                        Dim disp As String = If(Not String.IsNullOrEmpty(nm) AndAlso Not String.IsNullOrEmpty(ch), nm & " / " & ch,
                                             If(Not String.IsNullOrEmpty(nm), nm, If(Not String.IsNullOrEmpty(ch), ch, "(未入力)")))
                        cmbMultiPerson.Items.Add(New ComboOptionItem() With {
                            .Label = String.Format("{0}人目を指定: {1}", pi + 1, disp),
                            .Value = Tuple.Create(FolderRenameMultiPersonMode.SpecificIndex, pi)
                        })
                    Next
                End If

                cmbMultiPerson.SelectedIndex = If(savedOpts.MultiPersonMode = FolderRenameMultiPersonMode.AllJoined, 1, 0)
                chkKeepNumberPrefix.Checked = savedOpts.KeepNumberPrefix
                chkUseEventNameForChild.Checked = savedOpts.UseEventNameForChildFolder
            Finally
                _isBinding = False
            End Try
        End Sub

        ''' <summary>
        ''' 現在選択中・オプション設定について対象の値または情報を取得する。
        ''' </summary>
        Private Function GetCurrentOptions() As FolderRenameOptions
            Dim opts As New FolderRenameOptions() With {
                .KeepNumberPrefix = chkKeepNumberPrefix.Checked,
                .UseEventNameForChildFolder = chkUseEventNameForChild.Checked
            }

            Dim patItem As ComboOptionItem = TryCast(cmbPattern.SelectedItem, ComboOptionItem)
            If patItem IsNot Nothing Then
                opts.Pattern = DirectCast(patItem.Value, FolderRenamePattern)
            End If

            Dim mpItem As ComboOptionItem = TryCast(cmbMultiPerson.SelectedItem, ComboOptionItem)
            If mpItem IsNot Nothing Then
                Dim tup As Tuple(Of FolderRenameMultiPersonMode, Integer) = DirectCast(mpItem.Value, Tuple(Of FolderRenameMultiPersonMode, Integer))
                opts.MultiPersonMode = tup.Item1
                opts.SpecificPersonIndex = tup.Item2
            End If

            Return opts
        End Function

        ''' <summary>
        ''' 変更計画一覧・一覧グリッドについてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindPlansToGrid()
            _isBinding = True
            Try
                FolderRenameService.ValidatePlanList(_plans, _importDateDir, _rawDateDir, _devDateDir)
                dgvPlans.Rows.Clear()

                For Each item In _plans
                    Dim lvlText As String = If(item.Depth <= 1, "子", If(item.Depth = 2, "孫", String.Format("{0}階層", item.Depth)))
                    Dim rowIdx As Integer = dgvPlans.Rows.Add(
                        item.IsSelected,
                        lvlText,
                        item.RelativeSubPath,
                        item.ProposedLeafName,
                        item.PersonsSummary,
                        item.RootBadge,
                        item.StatusMessage
                    )
                    Dim row As DataGridViewRow = dgvPlans.Rows(rowIdx)
                    row.Tag = item
                    ApplyRowStyle(row, item)
                Next
            Finally
                _isBinding = False
            End Try
            UpdateSummaryAndButton()
        End Sub

        ''' <summary>
        ''' 一覧グリッド・Rows・Placeについて表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshGridRowsInPlace()
            If _plans Is Nothing OrElse dgvPlans Is Nothing Then Return
            _isBinding = True
            Try
                FolderRenameService.ValidatePlanList(_plans, _importDateDir, _rawDateDir, _devDateDir)
                For i As Integer = 0 To Math.Min(dgvPlans.Rows.Count, _plans.Count) - 1
                    Dim item As FolderRenamePlanItem = _plans(i)
                    Dim row As DataGridViewRow = dgvPlans.Rows(i)
                    row.Cells(colSelect.Index).Value = item.IsSelected
                    row.Cells(colProposedLeaf.Index).Value = item.ProposedLeafName
                    row.Cells(colPersons.Index).Value = item.PersonsSummary
                    row.Cells(colStatus.Index).Value = item.StatusMessage
                    ApplyRowStyle(row, item)
                Next
            Finally
                _isBinding = False
            End Try
            UpdateSummaryAndButton()
        End Sub

        ''' <summary>
        ''' 行・書式スタイルについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyRowStyle(row As DataGridViewRow, item As FolderRenamePlanItem)
            row.Cells(colProposedLeaf.Index).Style.BackColor = Color.FromArgb(254, 252, 232)
            row.Cells(colProposedLeaf.Index).Style.ForeColor = Color.FromArgb(15, 23, 42)

            Select Case item.Status
                Case FolderRenameStatus.Ready
                    row.Cells(colStatus.Index).Style.ForeColor = Color.FromArgb(4, 120, 87)
                    row.Cells(colStatus.Index).Style.BackColor = Color.FromArgb(236, 253, 245)
                Case FolderRenameStatus.Conflict, FolderRenameStatus.InvalidName, FolderRenameStatus.DateRootExcluded
                    row.Cells(colStatus.Index).Style.ForeColor = Color.FromArgb(185, 28, 28)
                    row.Cells(colStatus.Index).Style.BackColor = Color.FromArgb(254, 242, 242)
                Case Else
                    row.Cells(colStatus.Index).Style.ForeColor = Color.FromArgb(100, 116, 139)
                    row.Cells(colStatus.Index).Style.BackColor = Color.FromArgb(248, 250, 252)
            End Select
        End Sub

        ''' <summary>
        ''' サマリー・ボタンについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateSummaryAndButton()
            Dim readyChecked As Integer = 0
            Dim problemChecked As Integer = 0
            Dim totalReady As Integer = 0

            For Each item In _plans
                If item.Status = FolderRenameStatus.Ready Then totalReady += 1
                If item.IsSelected Then
                    If item.Status = FolderRenameStatus.Ready Then
                        readyChecked += 1
                    Else
                        problemChecked += 1
                    End If
                End If
            Next

            If _plans.Count = 0 Then
                lblSummary.Text = "変更対象となる子・孫フォルダがありません（日付フォルダは対象外です）。"
                btnExecute.Enabled = False
                Return
            End If

            If problemChecked > 0 Then
                lblSummary.Text = String.Format("実行対象: {0} 件（変更可 {1} 件中） / ※選択中にエラー・変更なしが {2} 件あります",
                                                readyChecked, totalReady, problemChecked)
            Else
                lblSummary.Text = String.Format("実行対象: {0} 件（変更可 {1} 件中） — 取込・現像後・RAW・Excel台帳を連動更新します",
                                                readyChecked, totalReady)
            End If
            btnExecute.Enabled = (readyChecked > 0)
        End Sub

        ''' <summary>
        ''' Pattern（cmbPattern）の選択項目変更時イベントを処理する。
        ''' </summary>
        Private Sub OnOptionChanged(sender As Object, e As EventArgs) Handles cmbPattern.SelectedIndexChanged, cmbMultiPerson.SelectedIndexChanged, chkKeepNumberPrefix.CheckedChanged, chkUseEventNameForChild.CheckedChanged
            If _isBinding OrElse _plans Is Nothing OrElse dgvPlans Is Nothing Then Return
            Dim opts As FolderRenameOptions = GetCurrentOptions()
            FolderRenameService.RegenerateProposedNames(_plans, opts, _importDateDir, _rawDateDir, _devDateDir, overwriteManuallyEdited:=False)
            If _isSingleMode AndAlso _plans.Count = 1 Then
                _plans(0).IsSelected = (_plans(0).Status = FolderRenameStatus.Ready)
            ElseIf Object.ReferenceEquals(sender, chkUseEventNameForChild) Then
                For Each item In _plans
                    If item IsNot Nothing AndAlso item.Depth = 1 AndAlso Not String.IsNullOrWhiteSpace(item.EventName) AndAlso Not item.IsManuallyEdited Then
                        item.IsSelected = (item.Status = FolderRenameStatus.Ready)
                    End If
                Next
            End If
            RefreshGridRowsInPlace()
        End Sub

        ''' <summary>
        ''' Reapply・全体（btnReapplyAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnReapplyAll_Click(sender As Object, e As EventArgs) Handles btnReapplyAll.Click
            Dim opts As FolderRenameOptions = GetCurrentOptions()
            FolderRenameService.RegenerateProposedNames(_plans, opts, _importDateDir, _rawDateDir, _devDateDir, overwriteManuallyEdited:=True)
            For Each item In _plans
                item.IsSelected = (item.Status = FolderRenameStatus.Ready)
            Next
            RefreshGridRowsInPlace()
        End Sub

        ''' <summary>
        ''' Select・Ready（btnSelectReady）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSelectReady_Click(sender As Object, e As EventArgs) Handles btnSelectReady.Click
            FolderRenameService.ValidatePlanList(_plans, _importDateDir, _rawDateDir, _devDateDir)
            For Each item In _plans
                item.IsSelected = (item.Status = FolderRenameStatus.Ready)
            Next
            RefreshGridRowsInPlace()
        End Sub

        ''' <summary>
        ''' Unselect・全体（btnUnselectAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnUnselectAll_Click(sender As Object, e As EventArgs) Handles btnUnselectAll.Click
            For Each item In _plans
                item.IsSelected = False
            Next
            RefreshGridRowsInPlace()
        End Sub

        ''' <summary>
        ''' dgv・変更計画一覧・現在選択中・セル・Dirtyに関する処理を実行する。
        ''' </summary>
        Private Sub dgvPlans_CurrentCellDirtyStateChanged(sender As Object, e As EventArgs) Handles dgvPlans.CurrentCellDirtyStateChanged
            If _isBinding Then Return
            If dgvPlans.IsCurrentCellDirty AndAlso dgvPlans.CurrentCell IsNot Nothing AndAlso dgvPlans.CurrentCell.ColumnIndex = colSelect.Index Then
                dgvPlans.CommitEdit(DataGridViewDataErrorContexts.Commit)
            End If
        End Sub

        ''' <summary>
        ''' 変更計画一覧（dgvPlans）のセル値変更時イベントを処理する。
        ''' </summary>
        Private Sub dgvPlans_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles dgvPlans.CellValueChanged
            If _isBinding OrElse e.RowIndex < 0 OrElse e.RowIndex >= _plans.Count Then Return
            Dim item As FolderRenamePlanItem = _plans(e.RowIndex)

            If e.ColumnIndex = colSelect.Index Then
                Dim rawVal As Object = dgvPlans.Rows(e.RowIndex).Cells(colSelect.Index).Value
                item.IsSelected = (rawVal IsNot Nothing AndAlso CBool(rawVal))
                UpdateSummaryAndButton()
            ElseIf e.ColumnIndex = colProposedLeaf.Index Then
                Dim rawText As Object = dgvPlans.Rows(e.RowIndex).Cells(colProposedLeaf.Index).Value
                Dim newText As String = If(rawText IsNot Nothing, rawText.ToString().Trim(), "")
                item.ProposedLeafName = newText
                item.IsManuallyEdited = True
                FolderRenameService.ValidatePlanList(_plans, _importDateDir, _rawDateDir, _devDateDir)
                If item.Status = FolderRenameStatus.Ready Then
                    item.IsSelected = True
                ElseIf item.Status = FolderRenameStatus.Unchanged Then
                    item.IsSelected = False
                End If
                RefreshGridRowsInPlace()
            End If
        End Sub

        ''' <summary>
        ''' Execute（btnExecute）のクリック時イベントを処理する（settings.ini へ保存・エラー時はログ記録）。
        ''' </summary>
        Private Sub btnExecute_Click(sender As Object, e As EventArgs) Handles btnExecute.Click
            dgvPlans.EndEdit()
            FolderRenameService.ValidatePlanList(_plans, _importDateDir, _rawDateDir, _devDateDir)
            RefreshGridRowsInPlace()

            Dim readyTargets As List(Of FolderRenamePlanItem) = _plans.Where(Function(p) p.IsSelected AndAlso p.Status = FolderRenameStatus.Ready).ToList()
            If readyTargets.Count = 0 Then
                MessageBox.Show(Me, "実行可能な変更対象が選択されていません。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            ' 命名オプション設定を settings.ini に保存（次回起動時に引き継ぐ）
            If _cfg IsNot Nothing Then
                Try
                    Dim opts As FolderRenameOptions = GetCurrentOptions()
                    FolderRenameService.ApplyOptionsToConfig(opts, _cfg)
                    ConfigService.Save(_cfg)
                Catch ex As Exception
                    AppLogger.WriteError("FolderRenameDialog", ex, "SaveOptions")
                End Try
            End If

            btnExecute.Enabled = False
            btnCancel.Enabled = False
            Me.Cursor = Cursors.WaitCursor
            Try
                AppLogger.Write("FolderRenameDialog", String.Format("一括リネーム実行開始: Date={0}, TargetCount={1}", _dateKey, readyTargets.Count))
                _executionResult = FolderRenameService.ExecuteBatchRename(
                    _dateKey,
                    _plans,
                    _importDateDir,
                    _rawDateDir,
                    _devDateDir,
                    _cfg)
                AppLogger.Write("FolderRenameDialog", String.Format("一括リネーム完了: Date={0}, Renamed={1}, LedgerUpdated={2}", _dateKey, _executionResult.RenamedItems.Count, _executionResult.LedgerUpdatedRows))
            Catch ex As Exception
                AppLogger.WriteError("FolderRenameDialog", ex, "ExecuteBatchRename")
                PhotoTools.Core.Forms.ErrorReportDialog.ShowError(Me, "フォルダ名変更エラー", "フォルダ名変更中にエラーが発生しました。", ex, "FolderRenameDialog.ExecuteBatchRename")
                btnExecute.Enabled = True
                btnCancel.Enabled = True
                Me.Cursor = Cursors.Default
                Return
            Finally
                Me.Cursor = Cursors.Default
            End Try

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

End Namespace
