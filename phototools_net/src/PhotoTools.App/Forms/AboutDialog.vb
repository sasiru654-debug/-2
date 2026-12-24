Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 AboutDialog.vb
'   バージョン情報・ライセンス・更新履歴の表示および GitHub Releases からの最新版チェック・ダウンロード更新を行うバージョン情報ダイアログ。
' ============================================================================

Imports System
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports PhotoTools.App.Infrastructure
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Services

Namespace Forms

    ''' <summary>
    ''' PhotoTools バージョン情報 ＆ GitHubアップデート確認・直接更新ダイアログ。
    ''' 考案: さーしる / 開発: Google AI Studio / お問合せ: @sa__siru
    ''' </summary>
    Public Class AboutDialog
        Inherits Form

        Public Const ContactXHandle As String = "@sa__siru"
        Public Const ContactXUrl As String = "https://x.com/sa__siru"

        Private ReadOnly _pnlHeader As New Panel()
        Private ReadOnly _picIcon As New PictureBox()
        Private ReadOnly _lblAppName As New Label()
        Private ReadOnly _lblAppSubtitle As New Label()
        Private ReadOnly _lblVersionLine As New Label()

        Private ReadOnly _grpCredits As New GroupBox()
        Private ReadOnly _lnkContact As New LinkLabel()
        Private ReadOnly _btnCopyHandle As New Button()

        Private ReadOnly _grpUpdate As New GroupBox()
        Private ReadOnly _txtRepo As New TextBox()
        Private ReadOnly _btnSaveRepo As New Button()
        Private ReadOnly _lblRepoNote As New Label()
        Private ReadOnly _lblUpdateStatus As New Label()
        Private ReadOnly _lnkReleasePage As New LinkLabel()
        Private ReadOnly _txtReleaseNotes As New TextBox()
        Private ReadOnly _pbDownload As New ProgressBar()

        Private ReadOnly _grpLicense As New GroupBox()
        Private ReadOnly _lblDisclaimer As New Label()
        Private ReadOnly _txtLicenseInfo As New TextBox()

        Private ReadOnly _pnlFooter As New Panel()
        Private ReadOnly _btnCheckUpdate As New Button()
        Private ReadOnly _btnApplyUpdate As New Button()
        Private ReadOnly _btnHelp As New Button()
        Private ReadOnly _btnCopyInfo As New Button()
        Private ReadOnly _btnClose As New Button()

        Private _lastCheckResult As GitHubUpdateCheckResult = Nothing
        Private _cts As CancellationTokenSource = Nothing
        Private _isBusy As Boolean = False
        Private ReadOnly _startDownloadOnShown As Boolean = False

        ''' <summary>
        ''' AboutDialog のインスタンスを初期化する（引数: preCheckedResult、startDownloadOnShown）。
        ''' </summary>
        Public Sub New(Optional preCheckedResult As GitHubUpdateCheckResult = Nothing, Optional startDownloadOnShown As Boolean = False)
            _lastCheckResult = preCheckedResult
            _startDownloadOnShown = startDownloadOnShown
            InitializeUi()
            BindEvents()
            LoadInitialValues()
            HelpCenterForm.AttachF1Help(Me, HelpContentService.TopicAboutUpdate)
            UiToolTipService.Attach(Me)
        End Sub

        ''' <summary>
        ''' UIについて初期化して構築する。
        ''' </summary>
        Private Sub InitializeUi()
            Me.Text = PhotoTools.Core.Models.AppConfig.FormatWindowTitle("PhotoTools バージョン情報", ConfigService.Load())
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.StartPosition = FormStartPosition.CenterParent
            Me.ClientSize = New Size(610, 650)
            Me.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            Me.BackColor = Color.FromArgb(248, 250, 252)

            Dim appIcon As Icon = OsRegistrationService.TryLoadEmbeddedIcon(OsRegistrationService.PhotoToolsIconFileName)
            If appIcon IsNot Nothing Then
                Me.Icon = appIcon
            End If

            ' Top dark header band
            _pnlHeader.Dock = DockStyle.Top
            _pnlHeader.Height = 88
            _pnlHeader.BackColor = Color.FromArgb(30, 41, 59)

            _picIcon.Location = New Point(18, 18)
            _picIcon.Size = New Size(52, 52)
            _picIcon.SizeMode = PictureBoxSizeMode.Zoom
            If appIcon IsNot Nothing Then
                _picIcon.Image = appIcon.ToBitmap()
            End If

            _lblAppName.AutoSize = True
            _lblAppName.Location = New Point(84, 14)
            _lblAppName.Font = New Font("Yu Gothic UI", 15.0F, FontStyle.Bold)
            _lblAppName.ForeColor = Color.White
            _lblAppName.Text = "PhotoTools"

            _lblAppSubtitle.AutoSize = True
            _lblAppSubtitle.Location = New Point(86, 42)
            _lblAppSubtitle.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)
            _lblAppSubtitle.ForeColor = Color.FromArgb(203, 213, 225)
            _lblAppSubtitle.Text = "写真整理・送付ワークフロー管理ツール"

            _lblVersionLine.AutoSize = True
            _lblVersionLine.Location = New Point(86, 62)
            _lblVersionLine.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _lblVersionLine.ForeColor = Color.FromArgb(125, 211, 252)

            _pnlHeader.Controls.Add(_picIcon)
            _pnlHeader.Controls.Add(_lblAppName)
            _pnlHeader.Controls.Add(_lblAppSubtitle)
            _pnlHeader.Controls.Add(_lblVersionLine)

            ' Credits & Contact card
            _grpCredits.Text = "クレジット・お問合せ"
            _grpCredits.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _grpCredits.ForeColor = Color.FromArgb(30, 41, 59)
            _grpCredits.Location = New Point(16, 102)
            _grpCredits.Size = New Size(578, 118)
            _grpCredits.BackColor = Color.White

            Dim lblIdeaKey As New Label() With {
                .Text = "考案",
                .Location = New Point(18, 28),
                .Size = New Size(86, 22),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            Dim lblIdeaVal As New Label() With {
                .Text = "さーしる",
                .Location = New Point(110, 28),
                .Size = New Size(440, 22),
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(15, 23, 42)
            }

            Dim lblDevKey As New Label() With {
                .Text = "開発",
                .Location = New Point(18, 56),
                .Size = New Size(86, 22),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            Dim lblDevVal As New Label() With {
                .Text = "Google AI Studio",
                .Location = New Point(110, 56),
                .Size = New Size(440, 22),
                .Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(15, 23, 42)
            }

            Dim lblContactKey As New Label() With {
                .Text = "お問合せ",
                .Location = New Point(18, 84),
                .Size = New Size(86, 22),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            Dim lblXPrefix As New Label() With {
                .Text = "X (Twitter)",
                .AutoSize = True,
                .Location = New Point(110, 85),
                .Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(51, 65, 85)
            }

            _lnkContact.Text = ContactXHandle
            _lnkContact.AutoSize = True
            _lnkContact.Location = New Point(184, 85)
            _lnkContact.Font = New Font("Yu Gothic UI", 9.5F, FontStyle.Bold)
            _lnkContact.LinkColor = Color.FromArgb(29, 78, 216)
            _lnkContact.ActiveLinkColor = Color.FromArgb(30, 64, 175)
            _lnkContact.LinkBehavior = LinkBehavior.HoverUnderline

            _btnCopyHandle.Text = "コピー"
            _btnCopyHandle.Location = New Point(276, 81)
            _btnCopyHandle.Size = New Size(66, 25)
            _btnCopyHandle.FlatStyle = FlatStyle.Flat
            _btnCopyHandle.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
            _btnCopyHandle.BackColor = Color.FromArgb(241, 245, 249)
            _btnCopyHandle.ForeColor = Color.FromArgb(30, 41, 59)
            _btnCopyHandle.Cursor = Cursors.Hand

            Dim lblContactHint As New Label() With {
                .Text = "クリックでプロフィールを開きます",
                .AutoSize = True,
                .Location = New Point(352, 86),
                .Font = New Font("Yu Gothic UI", 8.25F, FontStyle.Regular),
                .ForeColor = Color.FromArgb(100, 116, 139)
            }

            _grpCredits.Controls.AddRange(New Control() {
                lblIdeaKey, lblIdeaVal, lblDevKey, lblDevVal,
                lblContactKey, lblXPrefix, _lnkContact, _btnCopyHandle, lblContactHint
            })

            ' GitHub Update card (dedicated github_update.json)
            _grpUpdate.Text = "GitHub アップデート確認（専用ファイル管理: github_update.json）"
            _grpUpdate.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _grpUpdate.ForeColor = Color.FromArgb(30, 41, 59)
            _grpUpdate.Location = New Point(16, 232)
            _grpUpdate.Size = New Size(578, 206)
            _grpUpdate.BackColor = Color.White

            Dim lblRepoKey As New Label() With {
                .Text = "リポジトリ:",
                .Location = New Point(16, 30),
                .Size = New Size(74, 22),
                .Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(71, 85, 105)
            }
            _txtRepo.Location = New Point(94, 26)
            _txtRepo.Size = New Size(388, 25)
            _txtRepo.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Regular)

            _btnSaveRepo.Text = "保存"
            _btnSaveRepo.Location = New Point(490, 25)
            _btnSaveRepo.Size = New Size(72, 27)
            _btnSaveRepo.FlatStyle = FlatStyle.Flat
            _btnSaveRepo.BackColor = Color.FromArgb(241, 245, 249)
            _btnSaveRepo.ForeColor = Color.FromArgb(30, 41, 59)
            _btnSaveRepo.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnSaveRepo.Cursor = Cursors.Hand

            _lblRepoNote.Location = New Point(94, 54)
            _lblRepoNote.Size = New Size(468, 18)
            _lblRepoNote.Font = New Font("Yu Gothic UI", 8.0F, FontStyle.Regular)
            _lblRepoNote.ForeColor = Color.FromArgb(100, 116, 139)
            _lblRepoNote.Text = "※ settings.ini とは分離した専用ファイルに保存されます（既定: " & GitHubUpdateService.DefaultRepository & "）"

            _lblUpdateStatus.Location = New Point(16, 78)
            _lblUpdateStatus.Size = New Size(420, 22)
            _lblUpdateStatus.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _lblUpdateStatus.ForeColor = Color.FromArgb(30, 41, 59)
            _lblUpdateStatus.Text = "「GitHubで更新確認」を押すと最新リリースを照会します。"

            _lnkReleasePage.Text = "リリースページを開く"
            _lnkReleasePage.AutoSize = True
            _lnkReleasePage.Location = New Point(442, 79)
            _lnkReleasePage.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Bold)
            _lnkReleasePage.LinkColor = Color.FromArgb(29, 78, 216)
            _lnkReleasePage.Visible = False

            _txtReleaseNotes.Location = New Point(16, 104)
            _txtReleaseNotes.Size = New Size(546, 66)
            _txtReleaseNotes.Multiline = True
            _txtReleaseNotes.ReadOnly = True
            _txtReleaseNotes.ScrollBars = ScrollBars.Vertical
            _txtReleaseNotes.BackColor = Color.FromArgb(248, 250, 252)
            _txtReleaseNotes.ForeColor = Color.FromArgb(51, 65, 85)
            _txtReleaseNotes.Font = New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
            _txtReleaseNotes.Text = "更新確認を行うと、最新リリース情報や変更概要がここに表示されます。"

            _pbDownload.Location = New Point(16, 178)
            _pbDownload.Size = New Size(546, 16)
            _pbDownload.Minimum = 0
            _pbDownload.Maximum = 100
            _pbDownload.Value = 0
            _pbDownload.Visible = False

            _grpUpdate.Controls.AddRange(New Control() {
                lblRepoKey, _txtRepo, _btnSaveRepo, _lblRepoNote,
                _lblUpdateStatus, _lnkReleasePage, _txtReleaseNotes, _pbDownload
            })

            ' Disclaimer & OSS Licenses card
            _grpLicense.Text = "免責事項・ライセンス（無償配布）"
            _grpLicense.Font = New Font("Yu Gothic UI", 9.0F, FontStyle.Bold)
            _grpLicense.ForeColor = Color.FromArgb(30, 41, 59)
            _grpLicense.Location = New Point(16, 446)
            _grpLicense.Size = New Size(578, 140)
            _grpLicense.BackColor = Color.White

            _lblDisclaimer.Location = New Point(14, 22)
            _lblDisclaimer.Size = New Size(550, 20)
            _lblDisclaimer.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _lblDisclaimer.ForeColor = Color.FromArgb(153, 27, 27)
            _lblDisclaimer.Text = "※ 本ソフトの利用によって生じた損害について作者は一切の責任を負いません。"

            _txtLicenseInfo.Name = "txtLicenseInfo"
            _txtLicenseInfo.Location = New Point(14, 46)
            _txtLicenseInfo.Size = New Size(550, 84)
            _txtLicenseInfo.Multiline = True
            _txtLicenseInfo.ReadOnly = True
            _txtLicenseInfo.ScrollBars = ScrollBars.Vertical
            _txtLicenseInfo.BackColor = Color.FromArgb(248, 250, 252)
            _txtLicenseInfo.ForeColor = Color.FromArgb(51, 65, 85)
            _txtLicenseInfo.Font = New Font("Yu Gothic UI", 8.25F, FontStyle.Regular)
            _txtLicenseInfo.Text =
                "【無償配布・免責事項】" & Environment.NewLine &
                "本ソフトウェアは無償（フリーウェア）で配布しています。本ソフトの利用によって生じた損害について作者は一切の責任を負いません。" & Environment.NewLine &
                "大切な写真データのバックアップを取ったうえで自己責任にてご利用ください。外部サービスの仕様変更等により一部機能が動作しなくなる場合があります。" & Environment.NewLine &
                Environment.NewLine &
                "【個人情報・APIキーの保護】" & Environment.NewLine &
                "APIキー・トークン・設定・データベース等の個人データは配布物に含まれず、利用者PCのローカル領域のみに保存されます（APIキー類はWindows DPAPIでユーザー専用暗号化）。" & Environment.NewLine &
                Environment.NewLine &
                "【ライセンス・使用オープンソースライブラリ】" & Environment.NewLine &
                "・本ソフト著作権: さーしる（無断での商用再販・作者偽称はご遠慮ください）" & Environment.NewLine &
                "・Microsoft.Data.Sqlite (v9.0.0) — MIT License (Copyright (c) .NET Foundation and Contributors)" & Environment.NewLine &
                "・SQLitePCLRaw.bundle_e_sqlite3 — Apache License 2.0 (Copyright (c) Eric Sink / SourceGear, LLC)" & Environment.NewLine &
                "・SQLite — Public Domain" & Environment.NewLine &
                "・.NET Desktop Runtime — MIT License (Copyright (c) .NET Foundation and Contributors)" & Environment.NewLine &
                "・ZXing.Net / ZXing.Net.Bindings.Windows.Compatibility — Apache License 2.0 (過去フォルダ発掘ツールで使用)" & Environment.NewLine &
                "・記載の各種サービス名・製品名・商標（Windows / Excel / Google Gemini / Discord / X / GitHub / ギガファイル便 / Picolin 等）は各権利者に帰属します。"

            _grpLicense.Controls.AddRange(New Control() {
                _lblDisclaimer, _txtLicenseInfo
            })

            ' Footer action bar
            _pnlFooter.Dock = DockStyle.Bottom
            _pnlFooter.Height = 54
            _pnlFooter.BackColor = Color.FromArgb(241, 245, 249)

            _btnCheckUpdate.Text = "GitHubで更新確認"
            _btnCheckUpdate.Location = New Point(16, 11)
            _btnCheckUpdate.Size = New Size(134, 32)
            _btnCheckUpdate.FlatStyle = FlatStyle.Flat
            _btnCheckUpdate.BackColor = Color.FromArgb(37, 99, 235)
            _btnCheckUpdate.ForeColor = Color.White
            _btnCheckUpdate.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnCheckUpdate.Cursor = Cursors.Hand

            _btnApplyUpdate.Text = "GitHubから更新"
            _btnApplyUpdate.Location = New Point(156, 11)
            _btnApplyUpdate.Size = New Size(124, 32)
            _btnApplyUpdate.FlatStyle = FlatStyle.Flat
            _btnApplyUpdate.BackColor = Color.FromArgb(22, 163, 74)
            _btnApplyUpdate.ForeColor = Color.White
            _btnApplyUpdate.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnApplyUpdate.Cursor = Cursors.Hand
            _btnApplyUpdate.Enabled = False

            _btnHelp.Text = "? ヘルプ"
            _btnHelp.Location = New Point(288, 11)
            _btnHelp.Size = New Size(86, 32)
            _btnHelp.FlatStyle = FlatStyle.Flat
            _btnHelp.BackColor = Color.FromArgb(239, 246, 255)
            _btnHelp.ForeColor = Color.FromArgb(30, 64, 175)
            _btnHelp.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnHelp.Cursor = Cursors.Hand

            _btnCopyInfo.Text = "情報コピー"
            _btnCopyInfo.Location = New Point(382, 11)
            _btnCopyInfo.Size = New Size(104, 32)
            _btnCopyInfo.FlatStyle = FlatStyle.Flat
            _btnCopyInfo.BackColor = Color.White
            _btnCopyInfo.ForeColor = Color.FromArgb(30, 41, 59)
            _btnCopyInfo.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnCopyInfo.Cursor = Cursors.Hand

            _btnClose.Text = "閉じる"
            _btnClose.Location = New Point(496, 11)
            _btnClose.Size = New Size(98, 32)
            _btnClose.FlatStyle = FlatStyle.Flat
            _btnClose.BackColor = Color.FromArgb(71, 85, 105)
            _btnClose.ForeColor = Color.White
            _btnClose.Font = New Font("Yu Gothic UI", 8.75F, FontStyle.Bold)
            _btnClose.Cursor = Cursors.Hand

            _pnlFooter.Controls.AddRange(New Control() {
                _btnCheckUpdate, _btnApplyUpdate, _btnHelp, _btnCopyInfo, _btnClose
            })

            Me.Controls.Add(_grpCredits)
            Me.Controls.Add(_grpUpdate)
            Me.Controls.Add(_grpLicense)
            Me.Controls.Add(_pnlFooter)
            Me.Controls.Add(_pnlHeader)

            Me.AcceptButton = _btnClose
            Me.CancelButton = _btnClose
        End Sub

        ''' <summary>
        ''' Eventsについてデータを画面コントロールへバインド表示する。
        ''' </summary>
        Private Sub BindEvents()
            AddHandler _lnkContact.LinkClicked, Sub(s, e)
                                                    If Not GitHubUpdateService.OpenUrlInBrowser(ContactXUrl) Then
                                                        MessageBox.Show(Me, "ブラウザで X プロフィールを開けませんでした:" & Environment.NewLine & ContactXUrl,
                                                                        "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                    End If
                                                End Sub

            AddHandler _btnCopyHandle.Click, Sub(s, e)
                                                 Try
                                                     Clipboard.SetText(ContactXHandle)
                                                     SetStatusText(ContactXHandle & " をクリップボードへコピーしました。", Color.FromArgb(15, 118, 110))
                                                 Catch ex As Exception
                                                     MessageBox.Show(Me, "コピーに失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                                 End Try
                                             End Sub

            AddHandler _btnSaveRepo.Click, AddressOf OnSaveRepositoryClick
            AddHandler _btnCheckUpdate.Click, AddressOf OnCheckUpdateClick
            AddHandler _btnApplyUpdate.Click, AddressOf OnApplyUpdateClick
            AddHandler _lnkReleasePage.LinkClicked, Sub(s, e)
                                                        Dim url As String = If(_lastCheckResult IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_lastCheckResult.ReleasePageUrl),
                                                                               _lastCheckResult.ReleasePageUrl,
                                                                               "https://github.com/" & GitHubUpdateService.LoadRepository(True) & "/releases")
                                                        GitHubUpdateService.OpenUrlInBrowser(url)
                                                    End Sub
            AddHandler _btnHelp.Click, Sub(s, e)
                                           HelpCenterForm.ShowTopic(HelpContentService.TopicAboutUpdate, False, Me)
                                       End Sub
            AddHandler _btnCopyInfo.Click, AddressOf OnCopyDiagnosticsClick
            AddHandler _btnClose.Click, Sub(s, e) Me.Close()
            AddHandler Me.Shown, AddressOf OnAboutShown
            AddHandler Me.FormClosing, AddressOf OnAboutFormClosing
        End Sub

        ''' <summary>
        ''' Initial・Valuesについて読み込み、画面または内部状態へ反映する。
        ''' </summary>
        Private Sub LoadInitialValues()
            Dim verText As String = GitHubUpdateService.FormatVersionShort(GitHubUpdateService.GetCurrentRunningVersion())
            Dim fwText As String = RuntimeInformation.FrameworkDescription
            _lblVersionLine.Text = String.Format("バージョン: v{0}  （{1}）", verText, fwText)

            Dim repo As String = GitHubUpdateService.LoadRepository(True)
            _txtRepo.Text = repo

            If _lastCheckResult IsNot Nothing Then
                ApplyCheckResultToUi(_lastCheckResult)
            End If
        End Sub

        ''' <summary>
        ''' About・Shownについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Async Sub OnAboutShown(sender As Object, e As EventArgs)
            If _startDownloadOnShown AndAlso _lastCheckResult IsNot Nothing AndAlso _lastCheckResult.HasUpdate Then
                Await ExecuteGitHubUpdateAsync()
            End If
        End Sub

        ''' <summary>
        ''' About・フォーム・Closingについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnAboutFormClosing(sender As Object, e As FormClosingEventArgs)
            Try
                If _cts IsNot Nothing Then
                    _cts.Cancel()
                    _cts.Dispose()
                    _cts = Nothing
                End If
            Catch
            End Try
        End Sub

        ''' <summary>
        ''' Save・リポジトリ・Clickについてイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Sub OnSaveRepositoryClick(sender As Object, e As EventArgs)
            Try
                Dim saved As String = GitHubUpdateService.SaveRepository(_txtRepo.Text)
                _txtRepo.Text = saved
                SetStatusText("リポジトリを専用ファイルへ保存しました: " & saved, Color.FromArgb(15, 118, 110))
            Catch ex As Exception
                MessageBox.Show(Me, ex.Message, "リポジトリ設定エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' チェック状態・更新・Clickについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Async Sub OnCheckUpdateClick(sender As Object, e As EventArgs)
            If _isBusy Then Return

            Dim repoNorm As String = GitHubUpdateService.NormalizeRepository(_txtRepo.Text)
            If String.IsNullOrWhiteSpace(repoNorm) Then
                MessageBox.Show(Me, "GitHubリポジトリは「owner/repo」または「https://github.com/owner/repo」形式で入力してください。",
                                "入力確認", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                _txtRepo.Focus()
                Return
            End If

            Try
                GitHubUpdateService.SaveRepository(repoNorm)
                _txtRepo.Text = repoNorm
            Catch
            End Try

            SetBusy(True)
            _pbDownload.Visible = False
            _lnkReleasePage.Visible = False
            _btnApplyUpdate.Enabled = False
            SetStatusText("GitHub Releases を確認しています...", Color.FromArgb(37, 99, 235))

            _cts = New CancellationTokenSource()
            Try
                Dim res As GitHubUpdateCheckResult = Await GitHubUpdateService.CheckLatestReleaseAsync(repoNorm, _cts.Token)
                If IsDisposed Then Return
                _lastCheckResult = res
                ApplyCheckResultToUi(res)
            Finally
                If Not IsDisposed Then
                    SetBusy(False)
                End If
            End Try
        End Sub

        ''' <summary>
        ''' チェック状態・結果・UIについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Sub ApplyCheckResultToUi(res As GitHubUpdateCheckResult)
            If res Is Nothing Then Return

            If res.Success Then
                If res.HasUpdate Then
                    SetStatusText(res.StatusMessage, Color.FromArgb(22, 163, 74))
                    _btnApplyUpdate.Enabled = True
                    _btnApplyUpdate.Text = If(res.HasDownloadableInstaller, "GitHubから更新", "リリースを開く")
                Else
                    SetStatusText(res.StatusMessage, Color.FromArgb(15, 118, 110))
                    _btnApplyUpdate.Enabled = False
                    _btnApplyUpdate.Text = "GitHubから更新"
                End If

                _lnkReleasePage.Visible = Not String.IsNullOrWhiteSpace(res.ReleasePageUrl)

                Dim sb As New StringBuilder()
                If Not String.IsNullOrWhiteSpace(res.ReleaseName) Then
                    sb.AppendLine("リリース: " & res.ReleaseName & If(String.IsNullOrWhiteSpace(res.PublishedAtLocalText), "", " (" & res.PublishedAtLocalText & ")"))
                ElseIf Not String.IsNullOrWhiteSpace(res.LatestTag) Then
                    sb.AppendLine("タグ: " & res.LatestTag & If(String.IsNullOrWhiteSpace(res.PublishedAtLocalText), "", " (" & res.PublishedAtLocalText & ")"))
                End If

                If res.HasDownloadableInstaller Then
                    Dim mb As Double = res.AssetSizeBytes / (1024.0 * 1024.0)
                    sb.AppendLine(String.Format("更新ファイル: {0} ({1:0.0} MB)", res.AssetName, mb))
                Else
                    sb.AppendLine("更新ファイル: インストーラーEXEの添付なし（リリースページから手動取得）")
                End If

                If Not String.IsNullOrWhiteSpace(res.ReleaseNotes) Then
                    sb.AppendLine("---")
                    sb.Append(res.ReleaseNotes.Trim())
                End If
                _txtReleaseNotes.Text = sb.ToString()
            Else
                SetStatusText(res.StatusMessage, Color.FromArgb(185, 28, 28))
                _btnApplyUpdate.Enabled = False
                _lnkReleasePage.Visible = Not String.IsNullOrWhiteSpace(res.ReleasePageUrl)
                Dim detail As String = res.StatusMessage
                If Not String.IsNullOrWhiteSpace(res.ErrorDetail) Then
                    detail &= Environment.NewLine & "詳細: " & res.ErrorDetail
                End If
                _txtReleaseNotes.Text = detail
            End If
        End Sub

        ''' <summary>
        ''' Apply・更新・Clickについて非同期でイベント発生時の後続処理を実行する。
        ''' </summary>
        Private Async Sub OnApplyUpdateClick(sender As Object, e As EventArgs)
            If _isBusy OrElse _lastCheckResult Is Nothing Then Return
            Await ExecuteGitHubUpdateAsync()
        End Sub

        ''' <summary>
        ''' GitHub・更新について非同期でメイン処理を実行する（エラー時はログ記録）。
        ''' </summary>
        Private Async Function ExecuteGitHubUpdateAsync() As Task
            If _lastCheckResult Is Nothing Then Return

            If Not _lastCheckResult.HasDownloadableInstaller Then
                If Not GitHubUpdateService.OpenUrlInBrowser(_lastCheckResult.ReleasePageUrl) Then
                    MessageBox.Show(Me, "GitHubリリースページを開けませんでした。", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
                Return
            End If

            Dim confirmMsg As String = String.Format(
                "GitHub から最新バージョン (v{0}) のインストーラーをダウンロードして更新を開始しますか？{1}{1}ファイル: {2}{1}※ ダウンロード完了後、PhotoTools を終了してインストーラーを起動します。",
                GitHubUpdateService.FormatVersionShort(_lastCheckResult.LatestVersion),
                Environment.NewLine,
                _lastCheckResult.AssetName)
            If MessageBox.Show(Me, confirmMsg, "GitHubからアップデート", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
                Return
            End If

            SetBusy(True)
            _pbDownload.Visible = True
            _pbDownload.Style = ProgressBarStyle.Continuous
            _pbDownload.Value = 0
            SetStatusText("GitHub からインストーラーをダウンロードしています...", Color.FromArgb(37, 99, 235))

            _cts = New CancellationTokenSource()
            Dim prog As New Progress(Of GitHubDownloadProgress)(
                Sub(p)
                    If IsDisposed Then Return
                    If p.TotalBytes > 0 Then
                        _pbDownload.Style = ProgressBarStyle.Continuous
                        _pbDownload.Value = Math.Max(0, Math.Min(100, p.Percent))
                    Else
                        _pbDownload.Style = ProgressBarStyle.Marquee
                    End If
                    SetStatusText(p.StatusText, Color.FromArgb(37, 99, 235))
                End Sub)

            Try
                Dim downloadedExe As String = Await GitHubUpdateService.DownloadInstallerAsync(_lastCheckResult, prog, _cts.Token)
                If IsDisposed Then Return

                _pbDownload.Style = ProgressBarStyle.Continuous
                _pbDownload.Value = 100
                SetStatusText("ダウンロード完了。インストーラーを起動しています...", Color.FromArgb(22, 163, 74))

                If GitHubUpdateService.LaunchInstaller(downloadedExe) Then
                    AppWindowManager.RequestFullExit()
                Else
                    MessageBox.Show(Me, "ダウンロードしたインストーラーを起動できませんでした:" & Environment.NewLine & downloadedExe,
                                    "起動エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Catch ex As OperationCanceledException
                If Not IsDisposed Then
                    SetStatusText("ダウンロードをキャンセルしました。", Color.FromArgb(100, 116, 139))
                End If
            Catch ex As Exception
                AppLogger.WriteError("AboutDialog", ex, "GitHubインストーラーDLエラー")
                If Not IsDisposed Then
                    SetStatusText("ダウンロードに失敗しました。リリースページから手動更新をお試しください。", Color.FromArgb(185, 28, 28))
                    MessageBox.Show(Me, "GitHubからのダウンロードに失敗しました:" & Environment.NewLine & ex.Message,
                                    "ダウンロードエラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                End If
            Finally
                If Not IsDisposed Then
                    SetBusy(False)
                End If
            End Try
        End Function

        ''' <summary>
        ''' Copy・Diagnostics・Clickについてイベント発生時の後続処理を実行する（クリップボード操作を行う）。
        ''' </summary>
        Private Sub OnCopyDiagnosticsClick(sender As Object, e As EventArgs)
            Try
                Dim verText As String = GitHubUpdateService.FormatVersionShort(GitHubUpdateService.GetCurrentRunningVersion())
                Dim repo As String = GitHubUpdateService.LoadRepository(False)
                Dim sb As New StringBuilder()
                sb.AppendLine("PhotoTools バージョン情報")
                sb.AppendLine("バージョン: v" & verText)
                sb.AppendLine("考案: さーしる")
                sb.AppendLine("開発: Google AI Studio")
                sb.AppendLine("お問合せ: X " & ContactXHandle)
                sb.AppendLine("更新リポジトリ: " & repo)
                sb.AppendLine("OS: " & RuntimeInformation.OSDescription)
                sb.AppendLine("ランタイム: " & RuntimeInformation.FrameworkDescription)
                Clipboard.SetText(sb.ToString())
                SetStatusText("バージョン情報をクリップボードへコピーしました。", Color.FromArgb(15, 118, 110))
            Catch ex As Exception
                MessageBox.Show(Me, "コピーに失敗しました: " & ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Sub

        ''' <summary>
        ''' ステータス・文字列について対象の値を設定する。
        ''' </summary>
        Private Sub SetStatusText(msg As String, col As Color)
            _lblUpdateStatus.Text = msg
            _lblUpdateStatus.ForeColor = col
        End Sub

        ''' <summary>
        ''' 処理中状態について対象の値を設定する。
        ''' </summary>
        Private Sub SetBusy(busy As Boolean)
            _isBusy = busy
            _btnCheckUpdate.Enabled = Not busy
            _btnSaveRepo.Enabled = Not busy
            _txtRepo.Enabled = Not busy
            If busy Then
                _btnApplyUpdate.Enabled = False
            ElseIf _lastCheckResult IsNot Nothing AndAlso _lastCheckResult.Success AndAlso _lastCheckResult.HasUpdate Then
                _btnApplyUpdate.Enabled = True
            End If
            Me.Cursor = If(busy, Cursors.WaitCursor, Cursors.Default)
        End Sub

    End Class

End Namespace
