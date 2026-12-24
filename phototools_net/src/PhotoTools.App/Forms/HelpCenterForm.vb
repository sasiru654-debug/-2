Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 HelpCenterForm.vb
'   F1キーや各画面のヘルプボタンから開くアプリ内ヘルプセンター。クイックガイド・詳細解説の切替やトピック検索、ブラウザ完全版マニュアル起動を提供する。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' PhotoTools 2層ヘルプセンター（簡易ヘルプ ＋ 詳細マニュアル説明書 ＋ 全文検索 ＋ ブラウザHTML説明書出力）。
    ''' モードレス単一インスタンスで開き、元画面を操作しながら参照できる。
    ''' </summary>
    Public Class HelpCenterForm
        Inherits Form

        Private Shared _activeInstance As HelpCenterForm = Nothing

        Private ReadOnly _pnlHeader As New Panel()
        Private ReadOnly _lblHeaderTitle As New Label()
        Private ReadOnly _lblHeaderSub As New Label()
        Private ReadOnly _splitMain As New SplitContainer()
        Private ReadOnly _txtSearch As New TextBox()
        Private ReadOnly _btnClearSearch As New Button()
        Private ReadOnly _lstTopics As New ListBox()
        Private ReadOnly _lblTopicTitle As New Label()
        Private ReadOnly _tabContent As New TabControl()
        Private ReadOnly _tpQuick As New TabPage()
        Private ReadOnly _tpDetail As New TabPage()
        Private ReadOnly _rtbQuick As New RichTextBox()
        Private ReadOnly _rtbDetail As New RichTextBox()
        Private ReadOnly _pnlFooter As New Panel()
        Private ReadOnly _btnToggleMode As New Button()
        Private ReadOnly _btnOpenHtml As New Button()
        Private ReadOnly _lblFooterHint As New Label()
        Private ReadOnly _btnClose As New Button()

        Private _filteredTopics As List(Of HelpTopic) = New List(Of HelpTopic)()
        Private _currentTopic As HelpTopic = Nothing
        Private _suppressSelectionEvent As Boolean = False

        ''' <summary>
        ''' HelpCenterForm のインスタンスを初期化する（引数: initialTopicId、openDetailedTab）。
        ''' </summary>
        Public Sub New(Optional initialTopicId As String = HelpContentService.TopicOverview, Optional openDetailedTab As Boolean = False)
            InitializeUi()
            BindEvents()
            RefreshTopicList(initialTopicId)
            If openDetailedTab Then
                _tabContent.SelectedTab = _tpDetail
            Else
                _tabContent.SelectedTab = _tpQuick
            End If
            UpdateToggleButtonText()
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' 単一インスタンスでヘルプセンターを開き、指定トピックへジャンプする。
        ''' </summary>
        Public Shared Sub ShowTopic(
            Optional topicId As String = HelpContentService.TopicOverview,
            Optional openDetailedTab As Boolean = False,
            Optional owner As IWin32Window = Nothing)

            Try
                If _activeInstance IsNot Nothing AndAlso Not _activeInstance.IsDisposed Then
                    _activeInstance.NavigateToTopic(topicId, openDetailedTab)
                    If _activeInstance.WindowState = FormWindowState.Minimized Then
                        _activeInstance.WindowState = FormWindowState.Normal
                    End If
                    _activeInstance.Show()
                    _activeInstance.BringToFront()
                    _activeInstance.Activate()
                    Return
                End If

                Dim frm As New HelpCenterForm(topicId, openDetailedTab)
                _activeInstance = frm
                AddHandler frm.FormClosed, Sub(s, e)
                                               If Object.ReferenceEquals(_activeInstance, frm) Then
                                                   _activeInstance = Nothing
                                               End If
                                           End Sub
                If owner IsNot Nothing Then
                    frm.Show(owner)
                Else
                    frm.Show()
                End If
                frm.BringToFront()
                frm.Activate()
            Catch ex As Exception
                AppLogger.WriteError("HelpCenterForm", ex, "ヘルプ表示エラー")
                MessageBox.Show("ヘルプ画面を開けませんでした:" & Environment.NewLine & ex.Message,
                                "ヘルプエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' 任意の Form に F1 コンテキストヘルプを安全に組み込む。
        ''' </summary>
        Public Shared Sub AttachF1Help(targetForm As Form, topicId As String)
            If targetForm Is Nothing Then Return
            targetForm.KeyPreview = True
            AddHandler targetForm.KeyDown, Sub(sender, e)
                                               If e.KeyCode = Keys.F1 AndAlso Not e.Alt AndAlso Not e.Control AndAlso Not e.Shift Then
                                                   e.Handled = True
                                                   e.SuppressKeyPress = True
                                                   ShowTopic(topicId, False, targetForm)
                                               End If
                                           End Sub
        End Sub

        ''' <summary>
        ''' 各画面のツールバーやヘッダーに配置しやすい共通「? ヘルプ」ボタンを生成する。
        ''' </summary>
        Public Shared Function CreateContextHelpButton(
            ownerForm As Form,
            topicId As String,
            Optional buttonText As String = "? ヘルプ",
            Optional width As Integer = 84,
            Optional height As Integer = 28,
            Optional darkTheme As Boolean = False) As Button

            Dim btn As New Button() With {
                .Text = buttonText,
                .Size = New Size(width, height),
                .FlatStyle = FlatStyle.Flat,
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold),
                .Cursor = Cursors.Hand,
                .UseVisualStyleBackColor = False
            }
            If darkTheme Then
                btn.BackColor = Color.FromArgb(3, 105, 161)
                btn.ForeColor = Color.White
                btn.FlatAppearance.BorderColor = Color.FromArgb(56, 189, 248)
            Else
                btn.BackColor = Color.FromArgb(239, 246, 255)
                btn.ForeColor = Color.FromArgb(30, 64, 175)
                btn.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253)
            End If

            AddHandler btn.Click, Sub(s, e)
                                      ShowTopic(topicId, False, ownerForm)
                                  End Sub
            Return btn
        End Function

        ''' <summary>
        ''' トピックについて指定対象へ画面・選択位置を遷移させる。
        ''' </summary>
        Public Sub NavigateToTopic(topicId As String, Optional openDetailedTab As Boolean = False)
            If Not String.IsNullOrWhiteSpace(_txtSearch.Text) Then
                _txtSearch.Text = ""
            End If
            RefreshTopicList(topicId)
            _tabContent.SelectedTab = If(openDetailedTab, _tpDetail, _tpQuick)
            UpdateToggleButtonText()
        End Sub

        ''' <summary>
        ''' UIについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeUi()
            Me.Text = PhotoTools.Core.Models.AppConfig.FormatWindowTitle("PhotoTools ヘルプ・説明書（簡易ガイド ＆ 詳細マニュアル）", ConfigService.Load())
            Me.Size = New Size(980, 680)
            Me.MinimumSize = New Size(780, 520)
            Me.StartPosition = FormStartPosition.CenterScreen
            Me.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            Me.BackColor = Color.WhiteSmoke
            Me.KeyPreview = True

            Try
                Dim ico As Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
                If ico IsNot Nothing Then Me.Icon = ico
            Catch
            End Try

            ' Header
            _pnlHeader.Dock = DockStyle.Top
            _pnlHeader.Height = 58
            _pnlHeader.BackColor = Color.FromArgb(30, 41, 59)
            _pnlHeader.Padding = New Padding(16, 8, 16, 8)

            _lblHeaderTitle.AutoSize = True
            _lblHeaderTitle.Text = "PhotoTools ヘルプセンター"
            _lblHeaderTitle.Font = New Font("Yu Gothic UI", 12.5F, FontStyle.Bold)
            _lblHeaderTitle.ForeColor = Color.White
            _lblHeaderTitle.Location = New Point(16, 8)

            _lblHeaderSub.AutoSize = True
            _lblHeaderSub.Text = "要点だけすぐ確認できる「簡易ヘルプ」と、全機能の仕様・FAQまで網羅した「詳細マニュアル」を切り替えて閲覧できます（各画面 F1 キー対応）"
            _lblHeaderSub.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
            _lblHeaderSub.ForeColor = Color.FromArgb(203, 213, 225)
            _lblHeaderSub.Location = New Point(18, 34)

            _pnlHeader.Controls.Add(_lblHeaderTitle)
            _pnlHeader.Controls.Add(_lblHeaderSub)

            ' Footer
            _pnlFooter.Dock = DockStyle.Bottom
            _pnlFooter.Height = 52
            _pnlFooter.BackColor = Color.FromArgb(241, 245, 249)
            _pnlFooter.Padding = New Padding(12, 10, 12, 10)

            _btnToggleMode.Text = "詳細マニュアルを表示"
            _btnToggleMode.Size = New Size(168, 32)
            _btnToggleMode.Location = New Point(14, 10)
            _btnToggleMode.FlatStyle = FlatStyle.Flat
            _btnToggleMode.BackColor = Color.FromArgb(37, 99, 235)
            _btnToggleMode.ForeColor = Color.White
            _btnToggleMode.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _btnToggleMode.Cursor = Cursors.Hand

            _btnOpenHtml.Text = "ブラウザで全説明書を開く（印刷可）"
            _btnOpenHtml.Size = New Size(236, 32)
            _btnOpenHtml.Location = New Point(190, 10)
            _btnOpenHtml.FlatStyle = FlatStyle.Flat
            _btnOpenHtml.BackColor = Color.FromArgb(15, 118, 110)
            _btnOpenHtml.ForeColor = Color.White
            _btnOpenHtml.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _btnOpenHtml.Cursor = Cursors.Hand

            _lblFooterHint.AutoSize = True
            _lblFooterHint.Text = "※ 画面を開いたまま作業を続けられます"
            _lblFooterHint.ForeColor = Color.FromArgb(71, 85, 105)
            _lblFooterHint.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
            _lblFooterHint.Location = New Point(440, 18)

            _btnClose.Text = "閉じる"
            _btnClose.Size = New Size(96, 32)
            _btnClose.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            _btnClose.Location = New Point(Me.ClientSize.Width - 110, 10)
            _btnClose.FlatStyle = FlatStyle.Flat
            _btnClose.BackColor = Color.FromArgb(71, 85, 105)
            _btnClose.ForeColor = Color.White
            _btnClose.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _btnClose.Cursor = Cursors.Hand

            _pnlFooter.Controls.Add(_btnToggleMode)
            _pnlFooter.Controls.Add(_btnOpenHtml)
            _pnlFooter.Controls.Add(_lblFooterHint)
            _pnlFooter.Controls.Add(_btnClose)

            ' SplitContainer
            _splitMain.Dock = DockStyle.Fill
            _splitMain.SplitterDistance = 264
            _splitMain.FixedPanel = FixedPanel.Panel1
            _splitMain.BackColor = Color.FromArgb(226, 232, 240)
            _splitMain.SplitterWidth = 4

            ' Left pane (Search + Topic list)
            _splitMain.Panel1.BackColor = Color.White
            _splitMain.Panel1.Padding = New Padding(10)

            Dim pnlSearch As New Panel() With {
                .Dock = DockStyle.Top,
                .Height = 36,
                .Padding = New Padding(0, 0, 0, 6)
            }
            _txtSearch.Dock = DockStyle.Fill
            _txtSearch.PlaceholderText = "キーワード検索（例: MEGA, タイル, 期限）"
            _txtSearch.Font = New Font("Yu Gothic UI", 9.0F)

            _btnClearSearch.Dock = DockStyle.Right
            _btnClearSearch.Width = 28
            _btnClearSearch.Text = "×"
            _btnClearSearch.FlatStyle = FlatStyle.Flat
            _btnClearSearch.BackColor = Color.FromArgb(241, 245, 249)
            _btnClearSearch.ForeColor = Color.FromArgb(71, 85, 105)

            pnlSearch.Controls.Add(_txtSearch)
            pnlSearch.Controls.Add(_btnClearSearch)

            Dim lblTocHeader As New Label() With {
                .Dock = DockStyle.Top,
                .Height = 22,
                .Text = String.Format("目次（全{0}章）", HelpContentService.GetAllTopics().Count),
                .Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }

            _lstTopics.Dock = DockStyle.Fill
            _lstTopics.BorderStyle = BorderStyle.FixedSingle
            _lstTopics.Font = New Font("Yu Gothic UI", 9.25F, FontStyle.Regular)
            _lstTopics.ItemHeight = 26
            _lstTopics.DrawMode = DrawMode.OwnerDrawFixed
            _lstTopics.IntegralHeight = False

            _splitMain.Panel1.Controls.Add(_lstTopics)
            _splitMain.Panel1.Controls.Add(lblTocHeader)
            _splitMain.Panel1.Controls.Add(pnlSearch)

            ' Right pane (Topic title + 2-tier tabs)
            _splitMain.Panel2.BackColor = Color.White
            _splitMain.Panel2.Padding = New Padding(14, 10, 14, 10)

            _lblTopicTitle.Dock = DockStyle.Top
            _lblTopicTitle.Height = 34
            _lblTopicTitle.Font = New Font("Yu Gothic UI", 12.0F, FontStyle.Bold)
            _lblTopicTitle.ForeColor = Color.FromArgb(15, 23, 42)
            _lblTopicTitle.TextAlign = ContentAlignment.MiddleLeft

            _tabContent.Dock = DockStyle.Fill
            _tabContent.Font = New Font("Yu Gothic UI", 9.25F, FontStyle.Bold)

            _tpQuick.Text = "  簡易ヘルプ（要点・すぐわかる手順）  "
            _tpQuick.BackColor = Color.White
            _tpQuick.Padding = New Padding(6)

            _tpDetail.Text = "  詳細マニュアル（完全説明書）  "
            _tpDetail.BackColor = Color.White
            _tpDetail.Padding = New Padding(6)

            ConfigureRichTextBox(_rtbQuick)
            ConfigureRichTextBox(_rtbDetail)

            _tpQuick.Controls.Add(_rtbQuick)
            _tpDetail.Controls.Add(_rtbDetail)

            _tabContent.TabPages.Add(_tpQuick)
            _tabContent.TabPages.Add(_tpDetail)

            _splitMain.Panel2.Controls.Add(_tabContent)
            _splitMain.Panel2.Controls.Add(_lblTopicTitle)

            Me.Controls.Add(_splitMain)
            Me.Controls.Add(_pnlFooter)
            Me.Controls.Add(_pnlHeader)
            Me.CancelButton = _btnClose
        End Sub

        ''' <summary>
        ''' Rich・文字列・Boxについて設定値を構成・適用する。
        ''' </summary>
        Private Shared Sub ConfigureRichTextBox(rtb As RichTextBox)
            rtb.Dock = DockStyle.Fill
            rtb.ReadOnly = True
            rtb.BorderStyle = BorderStyle.None
            rtb.BackColor = Color.White
            rtb.ForeColor = Color.FromArgb(15, 23, 42)
            rtb.Font = New Font("Yu Gothic UI", 9.75F, FontStyle.Regular)
            rtb.ScrollBars = RichTextBoxScrollBars.Vertical
            rtb.DetectUrls = True
            rtb.WordWrap = True
        End Sub

        ''' <summary>
        ''' Eventsについてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindEvents()
            AddHandler _lstTopics.DrawItem, AddressOf OnTopicListDrawItem
            AddHandler _lstTopics.SelectedIndexChanged, AddressOf OnTopicSelected
            AddHandler _txtSearch.TextChanged, AddressOf OnSearchChanged
            AddHandler _btnClearSearch.Click, Sub(s, e)
                                                  _txtSearch.Text = ""
                                                  _txtSearch.Focus()
                                              End Sub
            AddHandler _tabContent.SelectedIndexChanged, Sub(s, e) UpdateToggleButtonText()
            AddHandler _btnToggleMode.Click, Sub(s, e)
                                                 If _tabContent.SelectedTab Is _tpQuick Then
                                                     _tabContent.SelectedTab = _tpDetail
                                                 Else
                                                     _tabContent.SelectedTab = _tpQuick
                                                 End If
                                                 UpdateToggleButtonText()
                                             End Sub
            AddHandler _btnOpenHtml.Click, AddressOf OnOpenHtmlManualClick
            AddHandler _btnClose.Click, Sub(s, e) Me.Close()
            AddHandler _rtbQuick.LinkClicked, AddressOf OnRichTextLinkClicked
            AddHandler _rtbDetail.LinkClicked, AddressOf OnRichTextLinkClicked
            AddHandler Me.KeyDown, Sub(s, e)
                                       If e.KeyCode = Keys.Escape Then
                                           Me.Close()
                                       End If
                                   End Sub
        End Sub

        ''' <summary>
        ''' トピック・一覧・Draw・項目についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnTopicListDrawItem(sender As Object, e As DrawItemEventArgs)
            If e.Index < 0 OrElse e.Index >= _lstTopics.Items.Count Then Return
            Dim isSelected As Boolean = (e.State And DrawItemState.Selected) = DrawItemState.Selected
            Dim bg As Color = If(isSelected, Color.FromArgb(219, 234, 254), Color.White)
            Dim fg As Color = If(isSelected, Color.FromArgb(30, 64, 175), Color.FromArgb(30, 41, 59))
            Using br As New SolidBrush(bg)
                e.Graphics.FillRectangle(br, e.Bounds)
            End Using
            Dim textStr As String = _lstTopics.Items(e.Index).ToString()
            Dim fnt As Font = If(isSelected, New Font(_lstTopics.Font, FontStyle.Bold), _lstTopics.Font)
            Dim textRect As New Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, e.Bounds.Width - 12, e.Bounds.Height - 4)
            TextRenderer.DrawText(e.Graphics, textStr, fnt, textRect, fg, TextFormatFlags.Left Or TextFormatFlags.EndEllipsis)
            If isSelected Then fnt.Dispose()
            e.DrawFocusRectangle()
        End Sub

        ''' <summary>
        ''' トピック・一覧について表示内容や一覧を最新状態へ再描画・更新する。
        ''' </summary>
        Private Sub RefreshTopicList(Optional selectTopicId As String = "")
            _suppressSelectionEvent = True
            Try
                Dim query As String = _txtSearch.Text.Trim()
                _filteredTopics = HelpContentService.SearchTopics(query)
                _lstTopics.BeginUpdate()
                _lstTopics.Items.Clear()
                For Each t As HelpTopic In _filteredTopics
                    _lstTopics.Items.Add(t)
                Next
                _lstTopics.EndUpdate()

                Dim targetId As String = selectTopicId
                If String.IsNullOrWhiteSpace(targetId) AndAlso _currentTopic IsNot Nothing Then
                    targetId = _currentTopic.Id
                End If

                Dim selIdx As Integer = -1
                If Not String.IsNullOrWhiteSpace(targetId) Then
                    For i As Integer = 0 To _filteredTopics.Count - 1
                        If String.Equals(_filteredTopics(i).Id, targetId, StringComparison.OrdinalIgnoreCase) Then
                            selIdx = i
                            Exit For
                        End If
                    Next
                End If
                If selIdx < 0 AndAlso _filteredTopics.Count > 0 Then
                    selIdx = 0
                End If

                If selIdx >= 0 Then
                    _lstTopics.SelectedIndex = selIdx
                    RenderTopic(_filteredTopics(selIdx))
                Else
                    _currentTopic = Nothing
                    _lblTopicTitle.Text = "該当するトピックがありません"
                    _rtbQuick.Clear()
                    _rtbQuick.AppendText("検索キーワードに一致するヘルプが見つかりませんでした。別の語句でお試しください。")
                    _rtbDetail.Clear()
                    _rtbDetail.AppendText("検索キーワードに一致する項目がありません。")
                End If
            Finally
                _suppressSelectionEvent = False
            End Try
        End Sub

        ''' <summary>
        ''' 検索・Changedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnSearchChanged(sender As Object, e As EventArgs)
            RefreshTopicList()
        End Sub

        ''' <summary>
        ''' トピック・選択中項目についてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnTopicSelected(sender As Object, e As EventArgs)
            If _suppressSelectionEvent Then Return
            Dim topic As HelpTopic = TryCast(_lstTopics.SelectedItem, HelpTopic)
            If topic Is Nothing Then Return
            RenderTopic(topic)
        End Sub

        ''' <summary>
        ''' トピックについて画面要素やプレビューを描画する。
        ''' </summary>
        Private Sub RenderTopic(topic As HelpTopic)
            _currentTopic = topic
            _lblTopicTitle.Text = If(String.IsNullOrWhiteSpace(topic.NumberLabel), topic.Title, topic.NumberLabel & " " & topic.Title)

            ' Quick Help Tab
            _rtbQuick.SuspendLayout()
            _rtbQuick.Clear()
            AppendHeading(_rtbQuick, "■ 概要", Color.FromArgb(30, 64, 175))
            AppendBody(_rtbQuick, topic.QuickSummary & Environment.NewLine & Environment.NewLine)

            If topic.QuickSteps.Count > 0 Then
                AppendHeading(_rtbQuick, "■ すぐわかる基本手順", Color.FromArgb(15, 118, 110))
                For i As Integer = 0 To topic.QuickSteps.Count - 1
                    AppendBoldPrefixBody(_rtbQuick, String.Format("  {0}. ", i + 1), topic.QuickSteps(i) & Environment.NewLine, Color.FromArgb(37, 99, 235))
                Next
                AppendBody(_rtbQuick, Environment.NewLine)
            End If

            If topic.QuickTips.Count > 0 Then
                AppendHeading(_rtbQuick, "■ ポイント・注意点", Color.FromArgb(180, 83, 9))
                For Each tip As String In topic.QuickTips
                    AppendBoldPrefixBody(_rtbQuick, "  ・", tip & Environment.NewLine, Color.FromArgb(180, 83, 9))
                Next
            End If
            _rtbQuick.SelectionStart = 0
            _rtbQuick.ScrollToCaret()
            _rtbQuick.ResumeLayout()

            ' Detailed Manual Tab
            _rtbDetail.SuspendLayout()
            _rtbDetail.Clear()
            AppendHeading(_rtbDetail, "■ 要点まとめ", Color.FromArgb(30, 64, 175))
            AppendBody(_rtbDetail, topic.QuickSummary & Environment.NewLine & Environment.NewLine)

            For Each sec As HelpDetailSection In topic.DetailedSections
                AppendHeading(_rtbDetail, "■ " & sec.Heading, Color.FromArgb(15, 23, 42))
                AppendBody(_rtbDetail, sec.Body & Environment.NewLine & Environment.NewLine)
            Next

            If topic.QuickSteps.Count > 0 Then
                AppendHeading(_rtbDetail, "■ 操作手順チェックリスト", Color.FromArgb(15, 118, 110))
                For i As Integer = 0 To topic.QuickSteps.Count - 1
                    AppendBoldPrefixBody(_rtbDetail, String.Format("  [{0}] ", i + 1), topic.QuickSteps(i) & Environment.NewLine, Color.FromArgb(15, 118, 110))
                Next
                AppendBody(_rtbDetail, Environment.NewLine)
            End If

            If topic.QuickTips.Count > 0 Then
                AppendHeading(_rtbDetail, "■ 補足メモ", Color.FromArgb(71, 85, 105))
                For Each tip As String In topic.QuickTips
                    AppendBody(_rtbDetail, "  ・" & tip & Environment.NewLine)
                Next
            End If

            _rtbDetail.SelectionStart = 0
            _rtbDetail.ScrollToCaret()
            _rtbDetail.ResumeLayout()
        End Sub

        ''' <summary>
        ''' Headingについて末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendHeading(rtb As RichTextBox, text As String, col As Color)
            rtb.SelectionStart = rtb.TextLength
            rtb.SelectionLength = 0
            rtb.SelectionColor = col
            rtb.SelectionFont = New Font("Yu Gothic UI", 10.5F, FontStyle.Bold)
            rtb.AppendText(text & Environment.NewLine)
        End Sub

        ''' <summary>
        ''' 本文について末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendBody(rtb As RichTextBox, text As String)
            rtb.SelectionStart = rtb.TextLength
            rtb.SelectionLength = 0
            rtb.SelectionColor = Color.FromArgb(30, 41, 59)
            rtb.SelectionFont = New Font("Yu Gothic UI", 9.75F, FontStyle.Regular)
            rtb.AppendText(text)
        End Sub

        ''' <summary>
        ''' Bold・Prefix・本文について末尾へ追記する。
        ''' </summary>
        Private Shared Sub AppendBoldPrefixBody(rtb As RichTextBox, prefix As String, body As String, prefixColor As Color)
            rtb.SelectionStart = rtb.TextLength
            rtb.SelectionLength = 0
            rtb.SelectionColor = prefixColor
            rtb.SelectionFont = New Font("Yu Gothic UI", 9.75F, FontStyle.Bold)
            rtb.AppendText(prefix)

            rtb.SelectionStart = rtb.TextLength
            rtb.SelectionLength = 0
            rtb.SelectionColor = Color.FromArgb(30, 41, 59)
            rtb.SelectionFont = New Font("Yu Gothic UI", 9.75F, FontStyle.Regular)
            rtb.AppendText(body)
        End Sub

        ''' <summary>
        ''' Toggle・ボタン・文字列について状態を最新の内容へ更新する。
        ''' </summary>
        Private Sub UpdateToggleButtonText()
            If _tabContent.SelectedTab Is _tpQuick Then
                _btnToggleMode.Text = "詳細マニュアルを表示"
            Else
                _btnToggleMode.Text = "簡易ヘルプを表示"
            End If
        End Sub

        ''' <summary>
        ''' Open・HTML・マニュアル・Clickについてイベント発生時の後続処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Private Sub OnOpenHtmlManualClick(sender As Object, e As EventArgs)
            Try
                Dim verText As String = GitHubUpdateService.FormatVersionShort(GitHubUpdateService.GetCurrentRunningVersion())
                HelpContentService.OpenFullManualInBrowser(verText)
            Catch ex As Exception
                AppLogger.WriteError("HelpCenterForm", ex, "HTML説明書出力エラー")
                MessageBox.Show(Me, "ブラウザで説明書を開けませんでした:" & Environment.NewLine & ex.Message,
                                "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' Rich・文字列・共有リンク・Clickedについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnRichTextLinkClicked(sender As Object, e As LinkClickedEventArgs)
            If e Is Nothing OrElse String.IsNullOrWhiteSpace(e.LinkText) Then Return
            GitHubUpdateService.OpenUrlInBrowser(e.LinkText)
        End Sub

    End Class

End Namespace
