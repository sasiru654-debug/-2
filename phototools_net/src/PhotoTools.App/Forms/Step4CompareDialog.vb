Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 Step4CompareDialog.vb
'   Step 6（取込元と現像後の枚数・ファイル比較）ダイアログ。未現像ファイルや差分をツリー表示し、不要ファイルの安全な削除や確認を支援する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Drawing
Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' Step 6（取込元と現像後の枚数・ファイル比較）ダイアログ。未現像ファイルや差分をツリー表示し、不要ファイルの安全な削除や確認を支援する。
    ''' </summary>
    Public Class Step4CompareDialog

        ''' <summary>
        ''' Step6（取込・現像後比較）・ツリーノード・Tag（Step4NodeTag）を表すクラス。
        ''' </summary>
        Private NotInheritable Class Step4NodeTag
            Public Property IsFolder As Boolean
            Public Property CanCheck As Boolean
            Public Property Group As Step4FolderCompareGroup
            Public Property Entry As Step4CompareEntry
        End Class

        Private Const TVIF_STATE As Integer = &H8
        Private Const TVIS_STATEIMAGEMASK As Integer = &HF000
        Private Const TVM_SETITEMW As Integer = &H113F

        ''' <summary>
        ''' TVITEM（TVITEM）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Auto)>
        Private Structure TVITEM
            Public mask As Integer
            Public hItem As IntPtr
            Public state As Integer
            Public stateMask As Integer
            Public pszText As IntPtr
            Public cchTextMax As Integer
            Public iImage As Integer
            Public iSelectedImage As Integer
            Public cChildren As Integer
            Public lParam As IntPtr
        End Structure

        ''' <summary>
        ''' Windows ネイティブ API「SendMessage」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("user32.dll", CharSet:=CharSet.Auto)>
        Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, ByRef lParam As TVITEM) As IntPtr
        End Function

        Private ReadOnly _importDateFolder As String
        Private ReadOnly _devDateFolder As String
        Private ReadOnly _cfg As AppConfig
        Private _suppressTreeCheck As Boolean = False
        Private _folderBoldFont As Font

        ''' <summary>
        ''' Step4CompareDialog のインスタンスを既定設定で初期化する。
        ''' </summary>
        Public Sub New()
            _importDateFolder = ""
            _devDateFolder = ""
            _cfg = If(LicenseManager.UsageMode = LicenseUsageMode.Designtime, New AppConfig(), ConfigService.Load())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' Step4CompareDialog のインスタンスを初期化する（引数: importDateFolder、devDateFolder、cfg）。
        ''' </summary>
        Public Sub New(importDateFolder As String, devDateFolder As String, cfg As AppConfig)
            _importDateFolder = If(importDateFolder, "")
            _devDateFolder = If(devDateFolder, "")
            _cfg = If(cfg, ConfigService.Load())
            InitializeComponent()
        End Sub

        ''' <summary>
        ''' Step4CompareDialog 画面の読み込み時に UI 初期化・設定反映・初期データの表示を行う。
        ''' </summary>
        Private Sub Step4CompareDialog_Load(sender As Object, e As EventArgs) Handles MyBase.Load
            Try
                _folderBoldFont = New Font("Yu Gothic UI", 9.5!, FontStyle.Bold, GraphicsUnit.Point)
            Catch
                _folderBoldFont = Nothing
            End Try
            lblImpPath.Text = "取込元フォルダ： " & If(String.IsNullOrWhiteSpace(_importDateFolder), "（未設定）", _importDateFolder)
            lblDevPath.Text = "現像側フォルダ： " & If(String.IsNullOrWhiteSpace(_devDateFolder), "（未設定）", _devDateFolder)
            UiToolTipService.Attach(Me)
            RunCompare()
        End Sub

        ''' <summary>
        ''' Step4CompareDialog 画面の初回表示完了時に後続の初期処理を実行する。
        ''' </summary>
        Private Sub Step4CompareDialog_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
            HideNonCheckableCheckBoxes()
        End Sub

        ''' <summary>
        ''' ツリーノード・チェック状態・Boxについて表示要素を非表示にする。
        ''' </summary>
        Private Sub HideNodeCheckBox(node As TreeNode)
            If node Is Nothing OrElse tvCompare Is Nothing OrElse tvCompare.IsDisposed Then Return
            If Not tvCompare.IsHandleCreated Then Return
            Try
                If node.Handle = IntPtr.Zero Then Return
                Dim tvi As New TVITEM() With {
                    .mask = TVIF_STATE,
                    .hItem = node.Handle,
                    .stateMask = TVIS_STATEIMAGEMASK,
                    .state = 0
                }
                SendMessage(tvCompare.Handle, TVM_SETITEMW, IntPtr.Zero, tvi)
            Catch
                ' チェックボックス非表示の補助処理失敗時は比較表示自体は継続する
            End Try
        End Sub

        ''' <summary>
        ''' Non・Checkable・チェック状態・Boxesについて表示要素を非表示にする。
        ''' </summary>
        Private Sub HideNonCheckableCheckBoxes()
            If tvCompare Is Nothing OrElse tvCompare.IsDisposed OrElse Not tvCompare.IsHandleCreated Then Return
            For Each fNode As TreeNode In tvCompare.Nodes
                Dim fTag As Step4NodeTag = TryCast(fNode.Tag, Step4NodeTag)
                If fTag Is Nothing OrElse Not fTag.CanCheck Then
                    HideNodeCheckBox(fNode)
                End If
                For Each cNode As TreeNode In fNode.Nodes
                    Dim cTag As Step4NodeTag = TryCast(cNode.Tag, Step4NodeTag)
                    If cTag Is Nothing OrElse Not cTag.CanCheck Then
                        HideNodeCheckBox(cNode)
                    End If
                Next
            Next
        End Sub

        ''' <summary>
        ''' Compareについて処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Private Sub RunCompare()
            Dim treeRes As Step4CompareTreeResult
            Try
                treeRes = WorkflowStepsService.ExecuteStep4FolderTreeCompare(_importDateFolder, _devDateFolder, _cfg)
            Catch ex As Exception
                AppLogger.WriteError("Step4CompareDialog", ex, "RunCompare")
                treeRes = New Step4CompareTreeResult()
                MessageBox.Show(Me, "フォルダ比較中にエラーが発生しました: " & ex.Message, "比較エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try

            _suppressTreeCheck = True
            tvCompare.BeginUpdate()
            Try
                tvCompare.Nodes.Clear()

                If treeRes.Groups.Count = 0 Then
                    Dim emptyNode As New TreeNode("（比較対象の画像ファイルが見つかりませんでした）") With {
                        .ForeColor = Color.FromArgb(100, 116, 139),
                        .Checked = False,
                        .Tag = New Step4NodeTag() With {
                            .IsFolder = False,
                            .CanCheck = False
                        }
                    }
                    tvCompare.Nodes.Add(emptyNode)
                Else
                    For Each grp In treeRes.Groups
                        Dim canCheckFolder As Boolean = (grp.DuplicateCount > 0)
                        Dim folderText As String = String.Format("📁 フォルダ: {0} (現像側: {1}件 / 取込元: {2}件 / 重複: {3}件)",
                            grp.DisplayLabel, grp.DevCount, grp.ImportCount, grp.DuplicateCount)
                        Dim fNode As New TreeNode(folderText) With {
                            .ForeColor = Color.FromArgb(15, 23, 42),
                            .Checked = canCheckFolder,
                            .Tag = New Step4NodeTag() With {
                                .IsFolder = True,
                                .CanCheck = canCheckFolder,
                                .Group = grp
                            }
                        }
                        If _folderBoldFont IsNot Nothing Then
                            fNode.NodeFont = _folderBoldFont
                        End If

                        For Each ent In grp.Entries
                            Dim nodeText As String
                            Dim nodeColor As Color
                            Dim canCheckLeaf As Boolean = False

                            Select Case ent.Status
                                Case Step4EntryStatus.Duplicate
                                    nodeText = String.Format("⚠️ 現像側：{0} ➔ 取込元：{1} (重複・削除対象)", ent.DevFileName, ent.ImportFileName)
                                    nodeColor = Color.FromArgb(180, 83, 9)
                                    canCheckLeaf = True
                                Case Step4EntryStatus.DevOnly
                                    nodeText = String.Format("✓ 現像側：{0} ➔ 取込元：なし (現像済み)", ent.DevFileName)
                                    nodeColor = Color.FromArgb(4, 120, 87)
                                Case Else
                                    nodeText = String.Format("📦 現像側：なし ➔ 取込元：{0} [取込のみ]", ent.ImportFileName)
                                    nodeColor = Color.FromArgb(3, 105, 161)
                            End Select

                            Dim cNode As New TreeNode(nodeText) With {
                                .ForeColor = nodeColor,
                                .Checked = canCheckLeaf,
                                .Tag = New Step4NodeTag() With {
                                    .IsFolder = False,
                                    .CanCheck = canCheckLeaf,
                                    .Group = grp,
                                    .Entry = ent
                                }
                            }
                            fNode.Nodes.Add(cNode)
                        Next

                        tvCompare.Nodes.Add(fNode)
                    Next
                End If

                tvCompare.ExpandAll()
                If tvCompare.Nodes.Count > 0 AndAlso tvCompare.IsHandleCreated Then
                    tvCompare.Nodes(0).EnsureVisible()
                End If
            Finally
                tvCompare.EndUpdate()
                _suppressTreeCheck = False
            End Try

            If tvCompare.IsHandleCreated Then
                HideNonCheckableCheckBoxes()
            End If

            lblSummary.Text = String.Format("全体集計 ➔ 現像側: {0}件 / 取込元: {1}件 / 重複(削除対象): {2}件",
                treeRes.TotalDevCount, treeRes.TotalImportCount, treeRes.TotalDuplicateCount)

            UpdateActionButtons()
        End Sub

        ''' <summary>
        ''' Checked・重複・Pathsについて対象データを収集する。
        ''' </summary>
        Private Function CollectCheckedDuplicatePaths() As List(Of String)
            Dim paths As New List(Of String)()
            For Each fNode As TreeNode In tvCompare.Nodes
                For Each cNode As TreeNode In fNode.Nodes
                    Dim tag As Step4NodeTag = TryCast(cNode.Tag, Step4NodeTag)
                    If tag IsNot Nothing AndAlso Not tag.IsFolder AndAlso tag.CanCheck AndAlso cNode.Checked AndAlso tag.Entry IsNot Nothing Then
                        If Not String.IsNullOrWhiteSpace(tag.Entry.ImportFullPath) Then
                            paths.Add(tag.Entry.ImportFullPath)
                        End If
                    End If
                Next
            Next
            Return paths
        End Function

        ''' <summary>
        ''' 全体・重複・Nodesについて対象件数を集計する。
        ''' </summary>
        Private Function CountAllDuplicateNodes() As Integer
            Dim total As Integer = 0
            For Each fNode As TreeNode In tvCompare.Nodes
                For Each cNode As TreeNode In fNode.Nodes
                    Dim tag As Step4NodeTag = TryCast(cNode.Tag, Step4NodeTag)
                    If tag IsNot Nothing AndAlso Not tag.IsFolder AndAlso tag.CanCheck Then
                        total += 1
                    End If
                Next
            Next
            Return total
        End Function

        ''' <summary>
        ''' アクション・Buttonsについて状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateActionButtons()
            Dim checkedCount As Integer = CollectCheckedDuplicatePaths().Count
            Dim totalDupCount As Integer = CountAllDuplicateNodes()

            btnSelectAll.Enabled = (totalDupCount > 0)
            btnUnselectAll.Enabled = (totalDupCount > 0)

            btnDeleteChecked.Text = String.Format("チェックした重複取込ファイル ({0} 件) を削除", checkedCount)
            If checkedCount > 0 Then
                btnDeleteChecked.Enabled = True
                btnDeleteChecked.BackColor = Color.FromArgb(185, 28, 28)
            Else
                btnDeleteChecked.Enabled = False
                btnDeleteChecked.BackColor = Color.FromArgb(156, 163, 175)
            End If
        End Sub

        ''' <summary>
        ''' tv・Compare・Before・チェック状態に関する処理を実行する。
        ''' </summary>
        Private Sub tvCompare_BeforeCheck(sender As Object, e As TreeViewCancelEventArgs) Handles tvCompare.BeforeCheck
            If _suppressTreeCheck Then Return
            Dim tag As Step4NodeTag = TryCast(e.Node.Tag, Step4NodeTag)
            If tag Is Nothing OrElse Not tag.CanCheck Then
                e.Cancel = True
                HideNodeCheckBox(e.Node)
            End If
        End Sub

        ''' <summary>
        ''' tv・Compare・After・チェック状態に関する処理を実行する。
        ''' </summary>
        Private Sub tvCompare_AfterCheck(sender As Object, e As TreeViewEventArgs) Handles tvCompare.AfterCheck
            If _suppressTreeCheck Then Return
            Dim tag As Step4NodeTag = TryCast(e.Node.Tag, Step4NodeTag)
            If tag Is Nothing OrElse Not tag.CanCheck Then Return

            _suppressTreeCheck = True
            Try
                If tag.IsFolder Then
                    For Each child As TreeNode In e.Node.Nodes
                        Dim cTag As Step4NodeTag = TryCast(child.Tag, Step4NodeTag)
                        If cTag IsNot Nothing AndAlso cTag.CanCheck Then
                            child.Checked = e.Node.Checked
                        Else
                            child.Checked = False
                            HideNodeCheckBox(child)
                        End If
                    Next
                ElseIf e.Node.Parent IsNot Nothing Then
                    Dim pNode As TreeNode = e.Node.Parent
                    Dim pTag As Step4NodeTag = TryCast(pNode.Tag, Step4NodeTag)
                    If pTag IsNot Nothing AndAlso pTag.CanCheck Then
                        Dim anyChecked As Boolean = False
                        For Each sibling As TreeNode In pNode.Nodes
                            Dim sTag As Step4NodeTag = TryCast(sibling.Tag, Step4NodeTag)
                            If sTag IsNot Nothing AndAlso sTag.CanCheck AndAlso sibling.Checked Then
                                anyChecked = True
                                Exit For
                            End If
                        Next
                        pNode.Checked = anyChecked
                    End If
                End If
            Finally
                _suppressTreeCheck = False
            End Try

            UpdateActionButtons()
        End Sub

        ''' <summary>
        ''' tv・Compare・After・Expandに関する処理を実行する。
        ''' </summary>
        Private Sub tvCompare_AfterExpand(sender As Object, e As TreeViewEventArgs) Handles tvCompare.AfterExpand
            HideNonCheckableCheckBoxes()
        End Sub

        ''' <summary>
        ''' 選択中項目・Foldersについて対象パスや設定値を解決する。
        ''' </summary>
        Private Sub ResolveSelectedFolders(ByRef impPath As String, ByRef devPath As String)
            impPath = _importDateFolder
            devPath = _devDateFolder

            Dim sel As TreeNode = tvCompare.SelectedNode
            If sel Is Nothing Then Return
            Dim tag As Step4NodeTag = TryCast(sel.Tag, Step4NodeTag)
            If tag Is Nothing OrElse tag.Group Is Nothing Then Return

            If Not String.IsNullOrWhiteSpace(tag.Group.ImportFolderPath) AndAlso Directory.Exists(tag.Group.ImportFolderPath) Then
                impPath = tag.Group.ImportFolderPath
            End If
            If Not String.IsNullOrWhiteSpace(tag.Group.DevFolderPath) AndAlso Directory.Exists(tag.Group.DevFolderPath) Then
                devPath = tag.Group.DevFolderPath
            End If
        End Sub

        ''' <summary>
        ''' エクスプローラー・フォルダについて対象フォルダ・画面・外部ツールを開く（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub OpenExplorerFolder(folderPath As String, labelName As String)
            If String.IsNullOrWhiteSpace(folderPath) OrElse Not Directory.Exists(folderPath) Then
                MessageBox.Show(Me, String.Format("{0}が見つかりません:{1}{2}", labelName, Environment.NewLine, folderPath),
                    "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Try
                Process.Start(New ProcessStartInfo("explorer.exe", """" & folderPath & """") With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show(Me, String.Format("{0}を開けませんでした:{1}{2}", labelName, Environment.NewLine, ex.Message),
                    "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        ''' <summary>
        ''' Open・Imp（btnOpenImp）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenImp_Click(sender As Object, e As EventArgs) Handles btnOpenImp.Click
            Dim impPath As String = ""
            Dim devPath As String = ""
            ResolveSelectedFolders(impPath, devPath)
            OpenExplorerFolder(impPath, "取込元フォルダ")
        End Sub

        ''' <summary>
        ''' Open・現像後（btnOpenDev）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnOpenDev_Click(sender As Object, e As EventArgs) Handles btnOpenDev.Click
            Dim impPath As String = ""
            Dim devPath As String = ""
            ResolveSelectedFolders(impPath, devPath)
            OpenExplorerFolder(devPath, "現像側フォルダ")
        End Sub

        ''' <summary>
        ''' Open・Both（btnOpenBoth）のクリック時イベントを処理する（外部アプリまたはエクスプローラーを起動）。
        ''' </summary>
        Private Sub btnOpenBoth_Click(sender As Object, e As EventArgs) Handles btnOpenBoth.Click
            Dim impPath As String = ""
            Dim devPath As String = ""
            ResolveSelectedFolders(impPath, devPath)

            Dim opened As Integer = 0
            Dim missing As New List(Of String)()

            If Not String.IsNullOrWhiteSpace(impPath) AndAlso Directory.Exists(impPath) Then
                Try
                    Process.Start(New ProcessStartInfo("explorer.exe", """" & impPath & """") With {.UseShellExecute = True})
                    opened += 1
                Catch ex As Exception
                    missing.Add("取込元: " & ex.Message)
                End Try
            Else
                missing.Add("取込元フォルダが見つかりません: " & impPath)
            End If

            If Not String.IsNullOrWhiteSpace(devPath) AndAlso Directory.Exists(devPath) Then
                Try
                    Process.Start(New ProcessStartInfo("explorer.exe", """" & devPath & """") With {.UseShellExecute = True})
                    opened += 1
                Catch ex As Exception
                    missing.Add("現像側: " & ex.Message)
                End Try
            Else
                missing.Add("現像側フォルダが見つかりません: " & devPath)
            End If

            If missing.Count > 0 Then
                Dim icon As MessageBoxIcon = If(opened = 0, MessageBoxIcon.Warning, MessageBoxIcon.Information)
                MessageBox.Show(Me, String.Join(Environment.NewLine, missing), "フォルダ確認", MessageBoxButtons.OK, icon)
            End If
        End Sub

        ''' <summary>
        ''' Rescan（btnRescan）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnRescan_Click(sender As Object, e As EventArgs) Handles btnRescan.Click
            RunCompare()
        End Sub

        ''' <summary>
        ''' 全体・Duplicates・Checkedについて対象の値を設定する。
        ''' </summary>
        Private Sub SetAllDuplicatesChecked(isChecked As Boolean)
            _suppressTreeCheck = True
            tvCompare.BeginUpdate()
            Try
                For Each fNode As TreeNode In tvCompare.Nodes
                    Dim fTag As Step4NodeTag = TryCast(fNode.Tag, Step4NodeTag)
                    If fTag IsNot Nothing AndAlso fTag.CanCheck Then
                        fNode.Checked = isChecked
                    End If
                    For Each cNode As TreeNode In fNode.Nodes
                        Dim cTag As Step4NodeTag = TryCast(cNode.Tag, Step4NodeTag)
                        If cTag IsNot Nothing AndAlso cTag.CanCheck Then
                            cNode.Checked = isChecked
                        End If
                    Next
                Next
            Finally
                tvCompare.EndUpdate()
                _suppressTreeCheck = False
            End Try
            HideNonCheckableCheckBoxes()
            UpdateActionButtons()
        End Sub

        ''' <summary>
        ''' Select・全体（btnSelectAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnSelectAll_Click(sender As Object, e As EventArgs) Handles btnSelectAll.Click
            SetAllDuplicatesChecked(True)
        End Sub

        ''' <summary>
        ''' Unselect・全体（btnUnselectAll）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnUnselectAll_Click(sender As Object, e As EventArgs) Handles btnUnselectAll.Click
            SetAllDuplicatesChecked(False)
        End Sub

        ''' <summary>
        ''' Delete・Checked（btnDeleteChecked）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnDeleteChecked_Click(sender As Object, e As EventArgs) Handles btnDeleteChecked.Click
            Dim targets As List(Of String) = CollectCheckedDuplicatePaths()
            If targets.Count = 0 Then
                MessageBox.Show(Me, "削除する重複項目にチェックを入れてください。", "確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If

            Dim ans As DialogResult = MessageBox.Show(Me,
                String.Format("チェックした取込元重複ファイル {0} 件を削除します。{1}（現像済みファイルは保持されます。読み取り専用属性も自動解除して削除します）{1}よろしいですか？",
                    targets.Count, Environment.NewLine),
                "一括安全削除の確認", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
            If ans <> DialogResult.Yes Then Return

            Dim delRes As Step4DeleteResult = WorkflowStepsService.DeleteStep4Files(targets)
            RunCompare()

            If delRes.FailedCount > 0 Then
                Dim errText As String = String.Join(Environment.NewLine, delRes.Errors)
                MessageBox.Show(Me,
                    String.Format("{0} 件の重複ファイルを削除しましたが、{1} 件の削除に失敗しました。{2}{2}{3}",
                        delRes.DeletedCount, delRes.FailedCount, Environment.NewLine, errText),
                    "削除完了（一部失敗）", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            ElseIf delRes.DeletedCount = 0 AndAlso delRes.SkippedMissingCount > 0 Then
                MessageBox.Show(Me,
                    String.Format("対象ファイル ({0} 件) はすでに存在しませんでした。", delRes.SkippedMissingCount),
                    "確認", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Else
                MessageBox.Show(Me,
                    String.Format("{0} 件の重複ファイルを削除しました。", delRes.DeletedCount),
                    "削除完了", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        End Sub

        ''' <summary>
        ''' Close（btnClose）のクリック時イベントを処理する。
        ''' </summary>
        Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
            Close()
        End Sub

    End Class

End Namespace
