Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 UiToolTipService.vb
'   全フォームへの詳細ツールチップ一括適用、グローバルON/OFF即時反映、無効コントロール上の非表示制御、既存ToolTipとの二重表示抑止を担う一元サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Reflection
Imports System.Windows.Forms

Namespace Infrastructure

    ''' <summary>
    ''' 全画面・全ダイアログのボタン・タブ・入力項目・一覧ヘッダー等へ詳細なツールチップ説明を一元適用するサービス。
    ''' ・グローバル ON/OFF（settings.ini [UI] EnableUiToolTips）に連動し、起動中の全フォームへ即時反映。
    ''' ・無効化（Enabled = False）されているコントロールには一切表示しない。
    ''' ・ラベルと入力欄の自動ペアリング、TabPage見出し、DataGridView列ヘッダー、ToolStrip項目まで網羅。
    ''' </summary>
    Public NotInheritable Class UiToolTipService
        ''' <summary>
        ''' UiToolTipService のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' フォーム単位のツールチップ管理状態（ManagedTip・既存ToolTip・ペア入力欄・Tab/Grid参照）を保持する内部クラス。
        ''' </summary>
        Private Class FormAttachment
            Public ReadOnly Form As Form
            Public ReadOnly ManagedTip As ToolTip
            Public ReadOnly ExistingTips As New List(Of ToolTip)()
            Public ReadOnly PairedTargets As New Dictionary(Of Control, Control)()
            Public ReadOnly TabControls As New List(Of TabControl)()
            Public ReadOnly DataGrids As New List(Of DataGridView)()
            Public ReadOnly ToolStrips As New List(Of ToolStrip)()
            Public ReadOnly ListViews As New List(Of ListView)()
            Public ReadOnly TreeViews As New List(Of TreeView)()

            ''' <summary>
            ''' FormAttachment のインスタンスを初期化する（引数: f）。
            ''' </summary>
            Public Sub New(f As Form)
                Me.Form = f
                Me.ManagedTip = New ToolTip() With {
                    .AutoPopDelay = 22000,
                    .InitialDelay = 420,
                    .ReshowDelay = 120,
                    .ShowAlways = True,
                    .UseAnimation = True,
                    .UseFading = True
                }
            End Sub
        End Class

        Private Shared ReadOnly _syncLock As New Object()
        Private Shared ReadOnly _attachments As New List(Of WeakReference(Of FormAttachment))()
        Private Shared _isEnabled As Boolean = True

        Public Shared ReadOnly Property IsEnabled As Boolean
            Get
                Return _isEnabled
            End Get
        End Property

        ''' <summary>
        ''' グローバルのツールチップ表示 ON/OFF を切り替え、現在開いている全フォームへ即時反映する。
        ''' </summary>
        Public Shared Sub SetGlobalEnabled(enabled As Boolean)
            _isEnabled = enabled
            Dim alive As New List(Of FormAttachment)()
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                For i As Integer = _attachments.Count - 1 To 0 Step -1
                    Dim att As FormAttachment = Nothing
                    If _attachments(i).TryGetTarget(att) AndAlso att IsNot Nothing AndAlso att.Form IsNot Nothing AndAlso Not att.Form.IsDisposed Then
                        alive.Add(att)
                    Else
                        _attachments.RemoveAt(i)
                    End If
                Next
            End SyncLock

            For Each att In alive
                Try
                    If att.Form.IsDisposed OrElse att.Form.Disposing Then Continue For
                    If att.Form.InvokeRequired Then
                        att.Form.BeginInvoke(Sub() ApplyEnabledStateToAttachment(att, enabled))
                    Else
                        ApplyEnabledStateToAttachment(att, enabled)
                    End If
                Catch
                End Try
            Next
        End Sub

        ''' <summary>
        ''' フォーム全体（全子コントロール・タブ見出し・表列ヘッダー・メニュー項目・入力欄ペアのラベル）へ詳細ツールチップを適用する。
        ''' </summary>
        Public Shared Sub Attach(frm As Form, Optional extraOverrides As IDictionary(Of String, String) = Nothing)
            If frm Is Nothing OrElse frm.IsDisposed Then Return

            Dim att As FormAttachment = FindOrCreateAttachment(frm)
            Dim formKey As String = frm.GetType().Name
            Dim formEntries As Dictionary(Of String, String) = UiToolTipCatalog.GetEntriesForForm(formKey)
            Dim sharedEntries As Dictionary(Of String, String) = UiToolTipCatalog.GetSharedEntries()

            ' フォーム上の既存 Designer ToolTip / フィールド名マップを収集
            Dim objToFieldName As New Dictionary(Of Object, String)()
            CollectReflectedFields(frm, att, objToFieldName)

            ' 既存 Designer ToolTip にグローバル ON/OFF ＆ 無効時非表示の Popup ガードを接続
            For Each extTip In att.ExistingTips
                RemoveHandler extTip.Popup, AddressOf OnManagedToolTipPopup
                AddHandler extTip.Popup, AddressOf OnManagedToolTipPopup
                extTip.AutoPopDelay = Math.Max(extTip.AutoPopDelay, 20000)
                extTip.Active = _isEnabled
            Next

            ' コントロールツリー全体を再帰走査して詳細ツールチップを設定
            ApplyToContainerRecursive(frm, att, formEntries, sharedEntries, extraOverrides, objToFieldName)

            ' コンテキストメニューがフォームのフィールドにのみある場合も適用
            ApplyToContextMenuFields(frm, att, formEntries, sharedEntries, extraOverrides, objToFieldName)

            ' 現在のグローバル ON/OFF 状態を最終反映
            ApplyEnabledStateToAttachment(att, _isEnabled)
        End Sub

        ''' <summary>
        ''' 個別コントロールへ手動で詳細ツールチップを設定する（動的追加コントロール向け）。
        ''' </summary>
        Public Shared Sub SetControlTip(frm As Form, ctrl As Control, tipText As String)
            If frm Is Nothing OrElse frm.IsDisposed OrElse ctrl Is Nothing Then Return
            Dim att As FormAttachment = FindOrCreateAttachment(frm)
            Dim formatted As String = FormatTipText(tipText)
            att.ManagedTip.SetToolTip(ctrl, formatted)
            For Each extTip In att.ExistingTips
                Try
                    If Not String.IsNullOrEmpty(extTip.GetToolTip(ctrl)) Then
                        extTip.SetToolTip(ctrl, "")
                    End If
                Catch
                End Try
            Next
        End Sub

        ''' <summary>
        ''' Create・フォーム管理情報が条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindOrCreateAttachment(frm As Form) As FormAttachment
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                For i As Integer = _attachments.Count - 1 To 0 Step -1
                    Dim existing As FormAttachment = Nothing
                    If _attachments(i).TryGetTarget(existing) AndAlso existing IsNot Nothing AndAlso existing.Form IsNot Nothing AndAlso Not existing.Form.IsDisposed Then
                        If Object.ReferenceEquals(existing.Form, frm) Then
                            Return existing
                        End If
                    Else
                        _attachments.RemoveAt(i)
                    End If
                Next

                Dim created As New FormAttachment(frm)
                AddHandler created.ManagedTip.Popup, AddressOf OnManagedToolTipPopup
                AddHandler frm.Disposed, Sub(s, ev)
                                             Try
                                                 created.ManagedTip.Dispose()
                                             Catch
                                             End Try
                                             RemoveAttachment(frm)
                                         End Sub
                _attachments.Add(New WeakReference(Of FormAttachment)(created))
                Return created
            End SyncLock
        End Function

        ''' <summary>
        ''' フォーム管理情報について対象を除外・削除する。
        ''' </summary>
        Private Shared Sub RemoveAttachment(frm As Form)
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                For i As Integer = _attachments.Count - 1 To 0 Step -1
                    Dim existing As FormAttachment = Nothing
                    If Not _attachments(i).TryGetTarget(existing) OrElse existing Is Nothing OrElse Object.ReferenceEquals(existing.Form, frm) Then
                        _attachments.RemoveAt(i)
                    End If
                Next
            End SyncLock
        End Sub

        ''' <summary>
        ''' フォーム管理情報・コントロールが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindAttachmentForControl(ctrl As Control) As FormAttachment
            If ctrl Is Nothing Then Return Nothing
            Dim topForm As Form = ctrl.FindForm()
            If topForm Is Nothing Then Return Nothing
            ' マルチスレッド競合を防ぐため排他ロックを取得する
            SyncLock _syncLock
                For i As Integer = _attachments.Count - 1 To 0 Step -1
                    Dim existing As FormAttachment = Nothing
                    If _attachments(i).TryGetTarget(existing) AndAlso existing IsNot Nothing AndAlso Object.ReferenceEquals(existing.Form, topForm) Then
                        Return existing
                    End If
                Next
            End SyncLock
            Return Nothing
        End Function

        ''' <summary>
        ''' ツールチップ表示直前フック：グローバルOFF、または対象コントロール（およびペアの入力欄）が無効な場合は表示をキャンセルする。
        ''' </summary>
        Private Shared Sub OnManagedToolTipPopup(sender As Object, e As PopupEventArgs)
            If Not _isEnabled Then
                e.Cancel = True
                Return
            End If
            Dim ctrl As Control = e.AssociatedControl
            If ctrl Is Nothing OrElse ctrl.IsDisposed OrElse Not ctrl.Visible OrElse Not ctrl.Enabled Then
                e.Cancel = True
                Return
            End If

            ' 入力欄にペアリングされた見出しラベルの場合、入力欄自体が無効ならラベル上でも表示しない
            Dim att As FormAttachment = FindAttachmentForControl(ctrl)
            If att IsNot Nothing Then
                Dim pairedTarget As Control = Nothing
                If att.PairedTargets.TryGetValue(ctrl, pairedTarget) AndAlso pairedTarget IsNot Nothing Then
                    If pairedTarget.IsDisposed OrElse Not pairedTarget.Visible OrElse Not pairedTarget.Enabled Then
                        e.Cancel = True
                        Return
                    End If
                End If

                ' フォームの既存 Designer ToolTip が動的に最新説明を設定している場合は、二重表示を防ぐため ManagedTip 側を譲る
                If Object.ReferenceEquals(sender, att.ManagedTip) Then
                    For Each extTip In att.ExistingTips
                        Try
                            If Not String.IsNullOrEmpty(extTip.GetToolTip(ctrl)) Then
                                e.Cancel = True
                                Return
                            End If
                        Catch
                        End Try
                    Next
                End If
            End If
        End Sub

        ''' <summary>
        ''' Enabled・状態・フォーム管理情報について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyEnabledStateToAttachment(att As FormAttachment, enabled As Boolean)
            If att Is Nothing OrElse att.Form Is Nothing OrElse att.Form.IsDisposed Then Return
            Try
                att.ManagedTip.Active = enabled
            Catch
            End Try
            For Each extTip In att.ExistingTips
                Try
                    extTip.Active = enabled
                Catch
                End Try
            Next
            For Each tc In att.TabControls
                Try
                    If Not tc.IsDisposed Then tc.ShowToolTips = enabled
                Catch
                End Try
            Next
            For Each dgv In att.DataGrids
                Try
                    If Not dgv.IsDisposed Then dgv.ShowCellToolTips = enabled
                Catch
                End Try
            Next
            For Each ts In att.ToolStrips
                Try
                    If Not ts.IsDisposed Then ts.ShowItemToolTips = enabled
                Catch
                End Try
            Next
            For Each lv In att.ListViews
                Try
                    If Not lv.IsDisposed Then lv.ShowItemToolTips = enabled
                Catch
                End Try
            Next
            For Each tv In att.TreeViews
                Try
                    If Not tv.IsDisposed Then tv.ShowNodeToolTips = enabled
                Catch
                End Try
            Next
        End Sub

        ''' <summary>
        ''' リフレクション収集・フィールド群について対象データを収集する。
        ''' </summary>
        Private Shared Sub CollectReflectedFields(frm As Form,
                                                  att As FormAttachment,
                                                  objToFieldName As Dictionary(Of Object, String))
            Dim t As Type = frm.GetType()
            While t IsNot Nothing AndAlso t IsNot GetType(Form) AndAlso t IsNot GetType(Object)
                Dim flags As BindingFlags = BindingFlags.Instance Or BindingFlags.Public Or BindingFlags.NonPublic Or BindingFlags.DeclaredOnly
                For Each fi As FieldInfo In t.GetFields(flags)
                    Try
                        Dim val As Object = fi.GetValue(frm)
                        If val Is Nothing Then Continue For
                        Dim fieldName As String = NormalizeFieldName(fi.Name)
                        If TypeOf val Is ToolTip Then
                            Dim tt As ToolTip = DirectCast(val, ToolTip)
                            If Not Object.ReferenceEquals(tt, att.ManagedTip) AndAlso Not att.ExistingTips.Contains(tt) Then
                                att.ExistingTips.Add(tt)
                            End If
                        ElseIf TypeOf val Is Control OrElse TypeOf val Is DataGridViewColumn OrElse TypeOf val Is ToolStripItem OrElse TypeOf val Is ToolStrip Then
                            If Not objToFieldName.ContainsKey(val) Then
                                objToFieldName(val) = fieldName
                            End If
                        End If
                    Catch
                    End Try
                Next
                t = t.BaseType
            End While
        End Sub

        ''' <summary>
        ''' フィールド・名称について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Private Shared Function NormalizeFieldName(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return ""
            Dim s As String = raw.Trim()
            If s.StartsWith("_") Then
                ' VB WithEvents backing field (_btnFoo) or private field (_btnFoo)
                Return s.Substring(1)
            End If
            Return s
        End Function

        ''' <summary>
        ''' コンテキスト・メニュー・フィールド群について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyToContextMenuFields(frm As Form,
                                                    att As FormAttachment,
                                                    formEntries As Dictionary(Of String, String),
                                                    sharedEntries As Dictionary(Of String, String),
                                                    extraOverrides As IDictionary(Of String, String),
                                                    objToFieldName As Dictionary(Of Object, String))
            For Each kvp In objToFieldName
                Dim ts As ToolStrip = TryCast(kvp.Key, ToolStrip)
                If ts IsNot Nothing Then
                    If Not att.ToolStrips.Contains(ts) Then att.ToolStrips.Add(ts)
                    ApplyToToolStripItems(ts.Items, formEntries, sharedEntries, extraOverrides, objToFieldName)
                End If
            Next
        End Sub

        ''' <summary>
        ''' コンテナ・Recursiveについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyToContainerRecursive(parent As Control,
                                                     att As FormAttachment,
                                                     formEntries As Dictionary(Of String, String),
                                                     sharedEntries As Dictionary(Of String, String),
                                                     extraOverrides As IDictionary(Of String, String),
                                                     objToFieldName As Dictionary(Of Object, String))
            If parent Is Nothing Then Return

            Dim inputTipsInParent As New List(Of Tuple(Of Control, String))()
            Dim labelsInParent As New List(Of Label)()

            For Each ctrl As Control In parent.Controls
                If ctrl Is Nothing OrElse ctrl.IsDisposed Then Continue For

                ' コンテキストメニューが紐付いていれば適用
                If ctrl.ContextMenuStrip IsNot Nothing Then
                    If Not att.ToolStrips.Contains(ctrl.ContextMenuStrip) Then
                        att.ToolStrips.Add(ctrl.ContextMenuStrip)
                    End If
                    ApplyToToolStripItems(ctrl.ContextMenuStrip.Items, formEntries, sharedEntries, extraOverrides, objToFieldName)
                End If

                ' 特殊コンテナ・一覧コントロール
                If TypeOf ctrl Is TabControl Then
                    Dim tc As TabControl = DirectCast(ctrl, TabControl)
                    If Not att.TabControls.Contains(tc) Then att.TabControls.Add(tc)
                    tc.ShowToolTips = _isEnabled
                    For Each tp As TabPage In tc.TabPages
                        Dim tabTip As String = ResolveTipForObject(tp, tp.Name, tp.Text, formEntries, sharedEntries, extraOverrides, objToFieldName, isTab:=True)
                        If Not String.IsNullOrWhiteSpace(tabTip) Then
                            tp.ToolTipText = FormatTipText(tabTip)
                        End If
                        ApplyToContainerRecursive(tp, att, formEntries, sharedEntries, extraOverrides, objToFieldName)
                    Next
                    Continue For
                End If

                If TypeOf ctrl Is DataGridView Then
                    Dim dgv As DataGridView = DirectCast(ctrl, DataGridView)
                    If Not att.DataGrids.Contains(dgv) Then att.DataGrids.Add(dgv)
                    dgv.ShowCellToolTips = _isEnabled
                    For Each col As DataGridViewColumn In dgv.Columns
                        Dim colTip As String = ResolveTipForObject(col, col.Name, col.HeaderText, formEntries, sharedEntries, extraOverrides, objToFieldName, isColumn:=True)
                        If Not String.IsNullOrWhiteSpace(colTip) Then
                            col.ToolTipText = FormatTipText(colTip)
                        End If
                    Next
                ElseIf TypeOf ctrl Is ToolStrip Then
                    Dim ts As ToolStrip = DirectCast(ctrl, ToolStrip)
                    If Not att.ToolStrips.Contains(ts) Then att.ToolStrips.Add(ts)
                    ts.ShowItemToolTips = _isEnabled
                    ApplyToToolStripItems(ts.Items, formEntries, sharedEntries, extraOverrides, objToFieldName)
                ElseIf TypeOf ctrl Is ListView Then
                    Dim lv As ListView = DirectCast(ctrl, ListView)
                    If Not att.ListViews.Contains(lv) Then att.ListViews.Add(lv)
                ElseIf TypeOf ctrl Is TreeView Then
                    Dim tv As TreeView = DirectCast(ctrl, TreeView)
                    If Not att.TreeViews.Contains(tv) Then att.TreeViews.Add(tv)
                End If

                If TypeOf ctrl Is Label Then
                    labelsInParent.Add(DirectCast(ctrl, Label))
                End If

                ' 通常の操作対象コントロールへツールチップを解決・設定
                If IsTipEligibleControl(ctrl) Then
                    Dim tip As String = ResolveTipForObject(ctrl, ctrl.Name, ctrl.Text, formEntries, sharedEntries, extraOverrides, objToFieldName)
                    If String.IsNullOrWhiteSpace(tip) Then
                        ' 既存 Designer ToolTip のテキストがあればそれを引き継ぎ、無ければ汎用フォールバック説明を生成
                        Dim existingText As String = GetExistingTipText(att, ctrl)
                        If Not String.IsNullOrWhiteSpace(existingText) Then
                            tip = existingText
                        Else
                            tip = BuildFallbackTip(ctrl)
                        End If
                    End If

                    If Not String.IsNullOrWhiteSpace(tip) Then
                        Dim formatted As String = FormatTipText(tip)
                        att.ManagedTip.SetToolTip(ctrl, formatted)
                        ClearExistingTipsOnControl(att, ctrl)
                        If IsInputControl(ctrl) Then
                            inputTipsInParent.Add(Tuple.Create(ctrl, formatted))
                        End If
                    End If
                End If

                ' 子コンテナを再帰処理（SplitContainer は Panel1/Panel2 を含む Controls を持つ）
                If ctrl.HasChildren AndAlso Not (TypeOf ctrl Is NumericUpDown) AndAlso Not (TypeOf ctrl Is DateTimePicker) AndAlso Not (TypeOf ctrl Is DataGridView) Then
                    ApplyToContainerRecursive(ctrl, att, formEntries, sharedEntries, extraOverrides, objToFieldName)
                End If
            Next

            ' 同一コンテナ内の見出し Label と入力欄をペアリングして、ラベル上ホバーでも同じ詳細説明を表示
            PairLabelsWithInputs(labelsInParent, inputTipsInParent, att, formEntries, sharedEntries, extraOverrides, objToFieldName)
        End Sub

        ''' <summary>
        ''' 3ルート対・Labels・Inputsに関する処理を実行する。
        ''' </summary>
        Private Shared Sub PairLabelsWithInputs(labelsInParent As List(Of Label),
                                                inputTipsInParent As List(Of Tuple(Of Control, String)),
                                                att As FormAttachment,
                                                formEntries As Dictionary(Of String, String),
                                                sharedEntries As Dictionary(Of String, String),
                                                extraOverrides As IDictionary(Of String, String),
                                                objToFieldName As Dictionary(Of Object, String))
            If labelsInParent.Count = 0 Then Return

            For Each lbl As Label In labelsInParent
                ' 1) 明示的にラベル自体へカタログ登録されている場合を優先
                Dim directTip As String = ResolveTipForObject(lbl, lbl.Name, "", formEntries, sharedEntries, extraOverrides, objToFieldName)
                If Not String.IsNullOrWhiteSpace(directTip) Then
                    att.ManagedTip.SetToolTip(lbl, FormatTipText(directTip))
                    ClearExistingTipsOnControl(att, lbl)
                    Continue For
                End If

                If inputTipsInParent.Count = 0 Then Continue For

                ' 2) 命名規則（lblFoo -> txtFoo / cmbFoo / numFoo / dtpFoo）で一致する入力欄を探す
                Dim lblKey As String = GetNormalizedControlKey(lbl, objToFieldName)
                Dim matchedPair As Tuple(Of Control, String) = Nothing
                If lblKey.StartsWith("lbl", StringComparison.OrdinalIgnoreCase) AndAlso lblKey.Length > 3 Then
                    Dim stem As String = lblKey.Substring(3)
                    For Each pair In inputTipsInParent
                        Dim inpKey As String = GetNormalizedControlKey(pair.Item1, objToFieldName)
                        If inpKey.Length > 3 AndAlso String.Equals(inpKey.Substring(3), stem, StringComparison.OrdinalIgnoreCase) Then
                            matchedPair = pair
                            Exit For
                        End If
                    Next
                End If

                ' 3) 命名規則で未一致なら、左隣（同一行・近いX距離）にある入力欄を空間的に対応付け
                If matchedPair Is Nothing AndAlso Not String.IsNullOrWhiteSpace(lbl.Text) Then
                    Dim lblTxt As String = lbl.Text.Trim()
                    If lblTxt.EndsWith(":") OrElse lblTxt.EndsWith("：") OrElse lblTxt.Length <= 22 Then
                        Dim bestDist As Integer = Integer.MaxValue
                        For Each pair In inputTipsInParent
                            Dim inp As Control = pair.Item1
                            Dim dy As Integer = Math.Abs((lbl.Top + lbl.Height \ 2) - (inp.Top + inp.Height \ 2))
                            Dim dx As Integer = inp.Left - lbl.Right
                            If dy <= 14 AndAlso dx >= -8 AndAlso dx <= 110 AndAlso dx < bestDist Then
                                bestDist = dx
                                matchedPair = pair
                            End If
                        Next
                    End If
                End If

                If matchedPair IsNot Nothing Then
                    att.ManagedTip.SetToolTip(lbl, matchedPair.Item2)
                    att.PairedTargets(lbl) = matchedPair.Item1
                    ClearExistingTipsOnControl(att, lbl)
                End If
            Next
        End Sub

        ''' <summary>
        ''' Tool・Strip・Itemsについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyToToolStripItems(items As ToolStripItemCollection,
                                                 formEntries As Dictionary(Of String, String),
                                                 sharedEntries As Dictionary(Of String, String),
                                                 extraOverrides As IDictionary(Of String, String),
                                                 objToFieldName As Dictionary(Of Object, String))
            If items Is Nothing Then Return
            For Each item As ToolStripItem In items
                If item Is Nothing OrElse TypeOf item Is ToolStripSeparator Then Continue For
                Dim tip As String = ResolveTipForObject(item, item.Name, item.Text, formEntries, sharedEntries, extraOverrides, objToFieldName)
                If Not String.IsNullOrWhiteSpace(tip) Then
                    item.ToolTipText = FormatTipText(tip)
                End If
                Dim dd As ToolStripDropDownItem = TryCast(item, ToolStripDropDownItem)
                If dd IsNot Nothing AndAlso dd.HasDropDownItems Then
                    ApplyToToolStripItems(dd.DropDownItems, formEntries, sharedEntries, extraOverrides, objToFieldName)
                End If
            Next
        End Sub

        ''' <summary>
        ''' Tip・Objectについて対象パスや設定値を解決する。
        ''' </summary>
        Private Shared Function ResolveTipForObject(obj As Object,
                                                    controlName As String,
                                                    displayText As String,
                                                    formEntries As Dictionary(Of String, String),
                                                    sharedEntries As Dictionary(Of String, String),
                                                    extraOverrides As IDictionary(Of String, String),
                                                    objToFieldName As Dictionary(Of Object, String),
                                                    Optional isTab As Boolean = False,
                                                    Optional isColumn As Boolean = False) As String
            Dim candidates As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(controlName) Then
                Dim n As String = controlName.Trim()
                candidates.Add(n)
                If n.StartsWith("_") Then candidates.Add(n.Substring(1))
            End If

            Dim reflectedName As String = Nothing
            If obj IsNot Nothing AndAlso objToFieldName.TryGetValue(obj, reflectedName) AndAlso Not String.IsNullOrWhiteSpace(reflectedName) Then
                candidates.Add(reflectedName)
                candidates.Add("_" & reflectedName)
            End If

            If isTab AndAlso Not String.IsNullOrWhiteSpace(displayText) Then
                candidates.Add("tab:" & displayText.Trim())
            ElseIf isColumn AndAlso Not String.IsNullOrWhiteSpace(displayText) Then
                candidates.Add("col:" & displayText.Trim())
            ElseIf Not String.IsNullOrWhiteSpace(displayText) Then
                Dim cleanText As String = displayText.Trim().Replace("&", "")
                If cleanText.Length > 0 AndAlso cleanText.Length <= 48 Then
                    candidates.Add("text:" & cleanText)
                End If
            End If

            Dim hit As String = Nothing
            For Each k In candidates
                If extraOverrides IsNot Nothing AndAlso extraOverrides.TryGetValue(k, hit) AndAlso Not String.IsNullOrWhiteSpace(hit) Then
                    Return hit
                End If
            Next
            For Each k In candidates
                If formEntries IsNot Nothing AndAlso formEntries.TryGetValue(k, hit) AndAlso Not String.IsNullOrWhiteSpace(hit) Then
                    Return hit
                End If
            Next
            For Each k In candidates
                If sharedEntries IsNot Nothing AndAlso sharedEntries.TryGetValue(k, hit) AndAlso Not String.IsNullOrWhiteSpace(hit) Then
                    Return hit
                End If
            Next

            Return ""
        End Function

        ''' <summary>
        ''' Normalized・コントロール・キーについて対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetNormalizedControlKey(ctrl As Control, objToFieldName As Dictionary(Of Object, String)) As String
            If ctrl Is Nothing Then Return ""
            If Not String.IsNullOrWhiteSpace(ctrl.Name) Then
                Return NormalizeFieldName(ctrl.Name)
            End If
            Dim f As String = Nothing
            If objToFieldName.TryGetValue(ctrl, f) Then Return f
            Return ""
        End Function

        ''' <summary>
        ''' Tip・Eligible・コントロールが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsTipEligibleControl(ctrl As Control) As Boolean
            Return TypeOf ctrl Is Button OrElse
                   TypeOf ctrl Is CheckBox OrElse
                   TypeOf ctrl Is RadioButton OrElse
                   TypeOf ctrl Is TextBoxBase OrElse
                   TypeOf ctrl Is ComboBox OrElse
                   TypeOf ctrl Is NumericUpDown OrElse
                   TypeOf ctrl Is DateTimePicker OrElse
                   TypeOf ctrl Is ListBox OrElse
                   TypeOf ctrl Is ListView OrElse
                   TypeOf ctrl Is TreeView OrElse
                   TypeOf ctrl Is LinkLabel OrElse
                   TypeOf ctrl Is PictureBox OrElse
                   TypeOf ctrl Is TrackBar OrElse
                   TypeOf ctrl Is CheckedListBox
        End Function

        ''' <summary>
        ''' Input・コントロールが条件を満たすかどうかを判定する。
        ''' </summary>
        Private Shared Function IsInputControl(ctrl As Control) As Boolean
            Return TypeOf ctrl Is TextBoxBase OrElse
                   TypeOf ctrl Is ComboBox OrElse
                   TypeOf ctrl Is NumericUpDown OrElse
                   TypeOf ctrl Is DateTimePicker
        End Function

        ''' <summary>
        ''' Existing・Tip・文字列について対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetExistingTipText(att As FormAttachment, ctrl As Control) As String
            For Each extTip In att.ExistingTips
                Try
                    Dim s As String = extTip.GetToolTip(ctrl)
                    If Not String.IsNullOrWhiteSpace(s) Then Return s
                Catch
                End Try
            Next
            Return ""
        End Function

        ''' <summary>
        ''' Existing・Tips・コントロールについて内容や選択状態をクリアする。
        ''' </summary>
        Private Shared Sub ClearExistingTipsOnControl(att As FormAttachment, ctrl As Control)
            For Each extTip In att.ExistingTips
                Try
                    If Not String.IsNullOrEmpty(extTip.GetToolTip(ctrl)) Then
                        extTip.SetToolTip(ctrl, "")
                    End If
                Catch
                End Try
            Next
        End Sub

        ''' <summary>
        ''' Fallback・Tipについて必要なデータ構造または文字列を組み立てる。
        ''' </summary>
        Private Shared Function BuildFallbackTip(ctrl As Control) As String
            If ctrl Is Nothing Then Return ""
            If TypeOf ctrl Is Button Then
                Dim t As String = If(ctrl.Text, "").Trim().Replace("&", "")
                If t.StartsWith("参照") Then
                    Return "フォルダまたはファイル選択ダイアログを開いて、左の入力欄へパスをセットします。" & ControlChars.CrLf &
                           "手入力の誤記を防ぎ、実在する場所を確実に指定できます。"
                End If
                If t.StartsWith("コピー") Then
                    Return "対象の内容をクリップボードへコピーします。" & ControlChars.CrLf &
                           "別のアプリやメッセージ入力欄へ Ctrl+V ですぐに貼り付けられます。"
                End If
                If t.StartsWith("閉じる") OrElse t.StartsWith("キャンセル") Then
                    Return "現在の画面を閉じます。" & ControlChars.CrLf &
                           "未保存の変更がある場合は保存せずに終了します。"
                End If
                If t.Contains("ヘルプ") Then
                    Return "この画面に対応したヘルプセンターを開きます（F1 キーでも開けます）。" & ControlChars.CrLf &
                           "簡易手順・詳細マニュアル・全文検索およびブラウザ印刷に対応しています。"
                End If
            End If
            Return ""
        End Function

        ''' <summary>
        ''' Tip・文字列について表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatTipText(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return ""
            Return raw.Replace(ControlChars.CrLf, ControlChars.Lf).Replace(ControlChars.Cr, ControlChars.Lf).Replace(ControlChars.Lf, ControlChars.CrLf).Trim()
        End Function
    End Class

End Namespace
