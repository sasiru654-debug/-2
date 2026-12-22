Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Infrastructure
Imports PhotoTools.Core.Models

Namespace Services

    Public NotInheritable Class ConfigService
        Private Sub New()
        End Sub

        Private Shared ReadOnly _dateDelimRegex As New Regex("(\d{4})[-._/年](\d{1,2})[-._/月](\d{1,2})", RegexOptions.Compiled)
        Private Shared ReadOnly _dateCompactRegex As New Regex("(\d{4})(\d{2})(\d{2})", RegexOptions.Compiled)

        Public Shared Function GetPersistentAppDataDir() As String
            Dim localAppData As String = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            If String.IsNullOrWhiteSpace(localAppData) Then
                Return "D:\PhotoTools"
            End If
            Return Path.Combine(localAppData, "PhotoTools_Net")
        End Function

        Public Shared Function IsClickOnceExecution() As Boolean
            Dim envFlag As String = Environment.GetEnvironmentVariable("ClickOnce_IsNetworkDeployed")
            If String.Equals(envFlag, "true", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
            Dim baseDir As String = If(AppDomain.CurrentDomain.BaseDirectory, "")
            Return baseDir.IndexOf("\Apps\2.0\", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   baseDir.IndexOf("/Apps/2.0/", StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        Public Shared Function IsStandardInstalledExecution() As Boolean
            Try
                Dim baseDir As String = If(AppDomain.CurrentDomain.BaseDirectory, "")
                If String.IsNullOrWhiteSpace(baseDir) OrElse Not Directory.Exists(baseDir) Then Return False
                If File.Exists(Path.Combine(baseDir, SingleFileInstallerService.ManifestFileName)) Then Return True
                Return Directory.EnumerateFiles(baseDir, "install_manifest_*.json").Any()
            Catch
                Return False
            End Try
        End Function

        Private Shared Function IsDirectoryWritableSafe(dirPath As String) As Boolean
            Try
                If String.IsNullOrWhiteSpace(dirPath) Then Return False
                Dim norm As String = dirPath.TrimEnd("\"c)
                Dim progFiles As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                Dim progFilesX86 As String = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
                If Not String.IsNullOrWhiteSpace(progFiles) AndAlso norm.StartsWith(progFiles, StringComparison.OrdinalIgnoreCase) Then Return False
                If Not String.IsNullOrWhiteSpace(progFilesX86) AndAlso norm.StartsWith(progFilesX86, StringComparison.OrdinalIgnoreCase) Then Return False
                If Not Directory.Exists(norm) Then Return False
                Dim probe As String = Path.Combine(norm, ".pt_write_probe_" & Guid.NewGuid().ToString("N"))
                File.WriteAllText(probe, "")
                File.Delete(probe)
                Return True
            Catch
                Return False
            End Try
        End Function

        Public Shared Function ResolveDefaultIniPath() As String
            Dim baseDir As String = AppDomain.CurrentDomain.BaseDirectory
            Dim localIni As String = Path.Combine(baseDir, "settings.ini")
            Dim isClickOnce As Boolean = IsClickOnceExecution()
            Dim isStandardInstalled As Boolean = IsStandardInstalledExecution()

            If Not isClickOnce Then
                If File.Exists(localIni) Then Return localIni

                If Not isStandardInstalled Then
                    Dim parentDir As DirectoryInfo = Directory.GetParent(baseDir.TrimEnd("\"c, "/"c))
                    For i As Integer = 0 To 3
                        If parentDir Is Nothing Then Exit For
                        Dim cand As String = Path.Combine(parentDir.FullName, "settings.ini")
                        If File.Exists(cand) Then Return cand
                        parentDir = parentDir.Parent
                    Next
                End If
            End If

            ' 既存の D:\PhotoTools\settings.ini がある場合は最優先で引き継ぐ
            Dim defaultDirIni As String = "D:\PhotoTools\settings.ini"
            If File.Exists(defaultDirIni) Then Return defaultDirIni

            Dim persistentIni As String = Path.Combine(GetPersistentAppDataDir(), "settings.ini")
            If File.Exists(persistentIni) Then Return persistentIni

            ' D:\PhotoTools 等の書き込み可能な標準インストール先なら同フォルダ直下を既定にする
            If Not isClickOnce AndAlso isStandardInstalled AndAlso IsDirectoryWritableSafe(baseDir) Then
                Return localIni
            End If

            If isClickOnce OrElse isStandardInstalled Then
                Return persistentIni
            End If
            Return localIni
        End Function

        Public Shared Function Load(Optional iniPath As String = "", Optional rootDir As String = "") As AppConfig
            Dim cfg As New AppConfig()
            Dim resolvedIni As String = If(String.IsNullOrWhiteSpace(iniPath), ResolveDefaultIniPath(), iniPath)
            Dim resolvedRoot As String = rootDir
            If String.IsNullOrWhiteSpace(resolvedRoot) Then
                Dim p As String = Path.GetDirectoryName(resolvedIni)
                resolvedRoot = If(String.IsNullOrWhiteSpace(p), "D:\PhotoTools", p)
            End If

            cfg.RootDir = resolvedRoot.TrimEnd("\"c)
            cfg.IniPath = resolvedIni
            cfg.DataDir = Path.Combine(cfg.RootDir, "data")
            cfg.XHistoryPath = Path.Combine(cfg.DataDir, "x_history.json")
            cfg.SceneHistoryPath = Path.Combine(cfg.DataDir, "scene_history.json")
            cfg.GigaFileScriptPath = Path.Combine(cfg.RootDir, "gigafile\send_to_gigafile.ps1")
            cfg.MegaLogPath = Path.Combine(cfg.DataDir, "logs\mega_debug.log")
            cfg.MegaCmdPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MEGAcmd\mega-export.bat")

            Dim flat As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            If File.Exists(resolvedIni) Then
                Dim lines As String() = EncodingHelper.ReadAllTextUtf8(resolvedIni).Split(New String() {ControlChars.CrLf, ControlChars.Lf}, StringSplitOptions.None)
                For Each rawLine In lines
                    Dim line As String = rawLine.Trim()
                    If String.IsNullOrEmpty(line) OrElse line.StartsWith(";") OrElse line.StartsWith("#") OrElse (line.StartsWith("[") AndAlso line.EndsWith("]")) Then
                        Continue For
                    End If
                    Dim eqIdx As Integer = line.IndexOf("="c)
                    If eqIdx > 0 Then
                        Dim k As String = line.Substring(0, eqIdx).Trim()
                        Dim v As String = line.Substring(eqIdx + 1).Trim()
                        flat(k) = v
                    End If
                Next
            End If

            cfg.ImportRoot1 = NormalizeDirPath(Pick(flat, New String() {"ImportRoot1", "ImportRoot", "RawRootPath"}, cfg.ImportRoot1))
            cfg.ImportRoot2 = NormalizeDirPath(Pick(flat, New String() {"ImportRoot2"}, cfg.ImportRoot2))
            cfg.RawSaveRoot = NormalizeDirPath(Pick(flat, New String() {"RawSaveRoot", "WorkRawRoot"}, cfg.RawSaveRoot))
            cfg.RawSaveRoot2 = NormalizeDirPath(Pick(flat, New String() {"RawSaveRoot2", "WorkRawRoot2"}, cfg.RawSaveRoot2))
            cfg.DevelopedRoot = NormalizeDirPath(Pick(flat, New String() {"DevelopedRoot", "DevelopedRootPath", "DevRoot", "DevRootDir"}, cfg.DevelopedRoot))
            cfg.RawArchiveRoot = NormalizeDirPath(Pick(flat, New String() {"RawArchiveRoot"}, cfg.RawArchiveRoot))
            cfg.DevelopedArchiveRoot = NormalizeDirPath(Pick(flat, New String() {"DevelopedArchiveRoot"}, cfg.DevelopedArchiveRoot))
            cfg.ImportArchiveRoot = NormalizeDirPath(Pick(flat, New String() {"ImportArchiveRoot", "PhotoArchiveRoot"}, cfg.ImportArchiveRoot))
            cfg.DataDir = NormalizeDirPath(Pick(flat, New String() {"DataDir"}, cfg.DataDir))
            cfg.LedgerFileName = Pick(flat, New String() {"LedgerFileName"}, cfg.LedgerFileName)

            Dim excelRaw As String = Pick(flat, New String() {"ExcelPath", "ExcelLedgerPath"}, "")
            cfg.ExcelPath = If(String.IsNullOrWhiteSpace(excelRaw), Path.Combine(cfg.DevelopedRoot, cfg.LedgerFileName), excelRaw)
            cfg.XHistoryPath = Pick(flat, New String() {"XHistoryPath", "HistoryPath"}, Path.Combine(cfg.DataDir, "x_history.json"))
            cfg.SceneHistoryPath = Pick(flat, New String() {"SceneHistoryPath"}, Path.Combine(cfg.DataDir, "scene_history.json"))
            cfg.GigaFileScriptPath = Pick(flat, New String() {"GigaFileScriptPath", "GigaScriptPath"}, cfg.GigaFileScriptPath)
            cfg.MegaSyncRootPath = NormalizeDirPath(Pick(flat, New String() {"MegaSyncRootPath"}, ""))
            cfg.PsToolsRootDir = NormalizeDirPath(Pick(flat, New String() {"PsToolsRootDir", "PsRootDir"}, ""))
            cfg.DevelopOutputFolder = NormalizeDirPath(Pick(flat, New String() {"DevelopOutputFolder", "DevelopExportFolder"}, ""))
            cfg.LuminarNeoExePath = Pick(flat, New String() {"LuminarNeoExePath", "LuminarNeoPath"}, "").Trim().Trim(""""c)

            cfg.Q1Months = ParseMonths(Pick(flat, New String() {"Q1_Months"}, "1,2,3"), New Integer() {1, 2, 3})
            cfg.Q2Months = ParseMonths(Pick(flat, New String() {"Q2_Months"}, "4,5,6"), New Integer() {4, 5, 6})
            cfg.Q3Months = ParseMonths(Pick(flat, New String() {"Q3_Months"}, "7,8,9"), New Integer() {7, 8, 9})
            cfg.Q4Months = ParseMonths(Pick(flat, New String() {"Q4_Months"}, "10,11,12"), New Integer() {10, 11, 12})

            cfg.RawExtensions = ParseExtensions(Pick(flat, New String() {"RawExtensions"}, ".ARW,.CR2,.CR3,.NEF,.RAF,.ORF,.RW2,.DNG"))
            cfg.ImageExtensions = ParseExtensions(Pick(flat, New String() {"ImageExtensions"}, ".JPG,.JPEG,.PNG,.TIF,.TIFF"))

            cfg.MegaCmdPath = Pick(flat, New String() {"MegaCmdPath"}, cfg.MegaCmdPath)
            cfg.MegaRemoteRoot = Pick(flat, New String() {"MegaRemoteRoot"}, cfg.MegaRemoteRoot)
            cfg.MegaImportRemoteRoot = Pick(flat, New String() {"MegaImportRemoteRoot"}, cfg.MegaImportRemoteRoot).Trim()
            cfg.MegaLogPath = Pick(flat, New String() {"MegaLogPath"}, Path.Combine(cfg.DataDir, "logs\mega_debug.log"))

            cfg.RenamePattern = Pick(flat, New String() {"RenamePattern"}, "NameAndCharacter")
            cfg.RenameMultiPersonMode = Pick(flat, New String() {"RenameMultiPersonMode"}, "FirstPerson")
            cfg.RenameKeepNumberPrefix = ParseBool(Pick(flat, New String() {"RenameKeepNumberPrefix"}, "False"), False)
            cfg.RenameUseEventNameForChild = ParseBool(Pick(flat, New String() {"RenameUseEventNameForChild"}, "True"), True)
            cfg.RenameOnEditorSave = ParseBool(Pick(flat, New String() {"RenameOnEditorSave"}, "False"), False)

            cfg.AutoMoveFromOutputFolder = ParseBool(Pick(flat, New String() {"AutoMoveFromOutputFolder"}, "False"), False)
            cfg.ExportIdleFallbackSeconds = ParseIntClamped(Pick(flat, New String() {"ExportIdleFallbackSeconds"}, "90"), 90, 15, 600)
            cfg.ExportSoundSettleSeconds = ParseIntClamped(Pick(flat, New String() {"ExportSoundSettleSeconds"}, "8"), 8, 3, 60)
            cfg.ExportPowerCountdownSeconds = ParseIntClamped(Pick(flat, New String() {"ExportPowerCountdownSeconds"}, "60"), 60, 10, 300)
            cfg.ExportAbortPowerOnUnsorted = ParseBool(Pick(flat, New String() {"ExportAbortPowerOnUnsorted"}, "True"), True)

            cfg.DiscordEnabled = ParseBool(Pick(flat, New String() {"DiscordEnabled"}, "False"), False)
            cfg.DiscordChannelId = Pick(flat, New String() {"DiscordChannelId"}, "").Trim()
            cfg.DiscordAllowedUserId = Pick(flat, New String() {"DiscordAllowedUserId"}, "").Trim()
            cfg.DiscordRemoteTimeoutMinutes = ParseIntClamped(Pick(flat, New String() {"DiscordRemoteTimeoutMinutes"}, "30"), 30, 5, 180)
            cfg.DiscordClientId = Pick(flat, New String() {"DiscordClientId"}, "").Trim()

            Dim retRaw As String = Pick(flat, New String() {"LogRetentionDays"}, "30")
            Dim retDays As Integer = 30
            If Integer.TryParse(retRaw, retDays) Then
                cfg.LogRetentionDays = Math.Max(0, Math.Min(3650, retDays))
            Else
                cfg.LogRetentionDays = 30
            End If

            cfg.EnableFolderInfoTip = ParseBool(Pick(flat, New String() {"EnableFolderInfoTip"}, "True"), True)

            cfg.EnableResidentMode = ParseBool(Pick(flat, New String() {"EnableResidentMode"}, "True"), True)
            cfg.StartWithWindows = ParseBool(Pick(flat, New String() {"StartWithWindows"}, "True"), True)
            cfg.ShowTrayBalloon = ParseBool(Pick(flat, New String() {"ShowTrayBalloon"}, "True"), True)
            cfg.WorkingAutoRefreshCooldownSeconds = ParseIntClamped(Pick(flat, New String() {"WorkingAutoRefreshCooldownSeconds"}, "30"), 30, 5, 300)

            cfg.XBrowserType = Pick(flat, New String() {"XBrowserType"}, "Auto").Trim()
            cfg.XBrowserExePath = Pick(flat, New String() {"XBrowserExePath"}, "").Trim().Trim(""""c)
            cfg.XBrowserDebugPort = ParseIntClamped(Pick(flat, New String() {"XBrowserDebugPort"}, "9322"), 9322, 1024, 65535)

            AppLogger.Configure(cfg.LogDir, cfg.LogRetentionDays)
            Return cfg
        End Function

        Public Shared Sub Save(cfg As AppConfig, Optional targetIniPath As String = "")
            If cfg Is Nothing Then Throw New ArgumentNullException(NameOf(cfg))
            Dim savePath As String = If(String.IsNullOrWhiteSpace(targetIniPath), cfg.IniPath, targetIniPath)
            Dim sb As New StringBuilder()
            sb.AppendLine("[Paths]")
            sb.AppendLine("ImportRoot1=" & If(cfg.ImportRoot1, ""))
            sb.AppendLine("ImportRoot2=" & If(cfg.ImportRoot2, ""))
            sb.AppendLine("RawSaveRoot=" & If(cfg.RawSaveRoot, ""))
            sb.AppendLine("RawSaveRoot2=" & If(cfg.RawSaveRoot2, ""))
            sb.AppendLine("DevelopedRoot=" & If(cfg.DevelopedRoot, ""))
            sb.AppendLine("RawArchiveRoot=" & If(cfg.RawArchiveRoot, ""))
            sb.AppendLine("DevelopedArchiveRoot=" & If(cfg.DevelopedArchiveRoot, ""))
            sb.AppendLine("ImportArchiveRoot=" & If(cfg.ImportArchiveRoot, ""))
            sb.AppendLine("DataDir=" & If(cfg.DataDir, ""))
            sb.AppendLine("LedgerFileName=" & If(cfg.LedgerFileName, "写真管理一覧.xlsx"))
            sb.AppendLine("ExcelPath=" & If(cfg.ExcelPath, ""))
            sb.AppendLine("XHistoryPath=" & If(cfg.XHistoryPath, ""))
            sb.AppendLine("SceneHistoryPath=" & If(cfg.SceneHistoryPath, ""))
            sb.AppendLine("GigaFileScriptPath=" & If(cfg.GigaFileScriptPath, ""))
            sb.AppendLine("MegaSyncRootPath=" & If(cfg.MegaSyncRootPath, ""))
            sb.AppendLine("PsToolsRootDir=" & If(cfg.PsToolsRootDir, ""))
            sb.AppendLine("DevelopOutputFolder=" & If(cfg.DevelopOutputFolder, ""))
            sb.AppendLine("LuminarNeoExePath=" & If(cfg.LuminarNeoExePath, ""))
            sb.AppendLine()
            sb.AppendLine("[ArchivePeriod]")
            sb.AppendLine("Q1_Months=" & String.Join(",", cfg.Q1Months))
            sb.AppendLine("Q2_Months=" & String.Join(",", cfg.Q2Months))
            sb.AppendLine("Q3_Months=" & String.Join(",", cfg.Q3Months))
            sb.AppendLine("Q4_Months=" & String.Join(",", cfg.Q4Months))
            sb.AppendLine()
            sb.AppendLine("[Extensions]")
            sb.AppendLine("RawExtensions=" & String.Join(",", cfg.RawExtensions))
            sb.AppendLine("ImageExtensions=" & String.Join(",", cfg.ImageExtensions))
            sb.AppendLine()
            sb.AppendLine("[Mega]")
            sb.AppendLine("MegaCmdPath=" & If(cfg.MegaCmdPath, ""))
            sb.AppendLine("MegaRemoteRoot=" & If(cfg.MegaRemoteRoot, "/写真1/現像後"))
            sb.AppendLine("MegaImportRemoteRoot=" & If(cfg.MegaImportRemoteRoot, ""))
            sb.AppendLine("MegaLogPath=" & If(cfg.MegaLogPath, ""))
            sb.AppendLine()
            sb.AppendLine("[FolderRename]")
            sb.AppendLine("RenamePattern=" & If(String.IsNullOrWhiteSpace(cfg.RenamePattern), "NameAndCharacter", cfg.RenamePattern.Trim()))
            sb.AppendLine("RenameMultiPersonMode=" & If(String.IsNullOrWhiteSpace(cfg.RenameMultiPersonMode), "FirstPerson", cfg.RenameMultiPersonMode.Trim()))
            sb.AppendLine("RenameKeepNumberPrefix=" & If(cfg.RenameKeepNumberPrefix, "True", "False"))
            sb.AppendLine("RenameUseEventNameForChild=" & If(cfg.RenameUseEventNameForChild, "True", "False"))
            sb.AppendLine("RenameOnEditorSave=" & If(cfg.RenameOnEditorSave, "True", "False"))
            sb.AppendLine()
            sb.AppendLine("[Step3]")
            sb.AppendLine("AutoMoveFromOutputFolder=" & If(cfg.AutoMoveFromOutputFolder, "True", "False"))
            sb.AppendLine("ExportIdleFallbackSeconds=" & Math.Max(15, Math.Min(600, cfg.ExportIdleFallbackSeconds)).ToString())
            sb.AppendLine("ExportSoundSettleSeconds=" & Math.Max(3, Math.Min(60, cfg.ExportSoundSettleSeconds)).ToString())
            sb.AppendLine("ExportPowerCountdownSeconds=" & Math.Max(10, Math.Min(300, cfg.ExportPowerCountdownSeconds)).ToString())
            sb.AppendLine("ExportAbortPowerOnUnsorted=" & If(cfg.ExportAbortPowerOnUnsorted, "True", "False"))
            sb.AppendLine()
            sb.AppendLine("[Discord]")
            sb.AppendLine("DiscordEnabled=" & If(cfg.DiscordEnabled, "True", "False"))
            sb.AppendLine("DiscordChannelId=" & If(cfg.DiscordChannelId, "").Trim())
            sb.AppendLine("DiscordAllowedUserId=" & If(cfg.DiscordAllowedUserId, "").Trim())
            sb.AppendLine("DiscordRemoteTimeoutMinutes=" & Math.Max(5, Math.Min(180, cfg.DiscordRemoteTimeoutMinutes)).ToString())
            sb.AppendLine("DiscordClientId=" & If(cfg.DiscordClientId, "").Trim())
            sb.AppendLine()
            sb.AppendLine("[Logging]")
            sb.AppendLine("LogRetentionDays=" & Math.Max(0, Math.Min(3650, cfg.LogRetentionDays)).ToString())
            sb.AppendLine()
            sb.AppendLine("[Explorer]")
            sb.AppendLine("EnableFolderInfoTip=" & If(cfg.EnableFolderInfoTip, "True", "False"))
            sb.AppendLine()
            sb.AppendLine("[Resident]")
            sb.AppendLine("EnableResidentMode=" & If(cfg.EnableResidentMode, "True", "False"))
            sb.AppendLine("StartWithWindows=" & If(cfg.StartWithWindows, "True", "False"))
            sb.AppendLine("ShowTrayBalloon=" & If(cfg.ShowTrayBalloon, "True", "False"))
            sb.AppendLine("WorkingAutoRefreshCooldownSeconds=" & Math.Max(5, Math.Min(300, cfg.WorkingAutoRefreshCooldownSeconds)).ToString())
            sb.AppendLine()
            sb.AppendLine("[XBrowser]")
            sb.AppendLine("XBrowserType=" & If(String.IsNullOrWhiteSpace(cfg.XBrowserType), "Auto", cfg.XBrowserType.Trim()))
            sb.AppendLine("XBrowserExePath=" & If(cfg.XBrowserExePath, "").Trim())
            sb.AppendLine("XBrowserDebugPort=" & Math.Max(1024, Math.Min(65535, cfg.XBrowserDebugPort)).ToString())

            EncodingHelper.WriteAllTextUtf8BomCrlf(savePath, sb.ToString())
            cfg.IniPath = savePath
        End Sub

        Public Shared Function NormalizeDirPath(rawPath As String) As String
            If String.IsNullOrWhiteSpace(rawPath) Then Return String.Empty
            Dim p As String = rawPath.Trim().Replace("/"c, "\"c)
            If Regex.IsMatch(p, "^[A-Za-z]:\\?$") Then
                Return p.Substring(0, 2) & "\"
            End If
            Return p.TrimEnd("\"c)
        End Function

        Public Shared Function ResolveDateFromFolderName(folderName As String) As DateTime?
            If String.IsNullOrWhiteSpace(folderName) Then Return Nothing
            Dim m1 As Match = _dateDelimRegex.Match(folderName)
            If m1.Success Then
                Try
                    Return New DateTime(Integer.Parse(m1.Groups(1).Value), Integer.Parse(m1.Groups(2).Value), Integer.Parse(m1.Groups(3).Value))
                Catch
                    Return Nothing
                End Try
            End If
            Dim m2 As Match = _dateCompactRegex.Match(folderName)
            If m2.Success Then
                Try
                    Return New DateTime(Integer.Parse(m2.Groups(1).Value), Integer.Parse(m2.Groups(2).Value), Integer.Parse(m2.Groups(3).Value))
                Catch
                    Return Nothing
                End Try
            End If
            Return Nothing
        End Function

        Public Shared Function IsDateFolderName(folderName As String) As Boolean
            Return ResolveDateFromFolderName(folderName).HasValue
        End Function

        Public Shared Function GetArchivePeriodLabel(month As Integer, cfg As AppConfig) As String
            Dim qNum As Integer = 1
            If cfg IsNot Nothing Then
                If cfg.Q1Months.Contains(month) Then
                    qNum = 1
                ElseIf cfg.Q2Months.Contains(month) Then
                    qNum = 2
                ElseIf cfg.Q3Months.Contains(month) Then
                    qNum = 3
                ElseIf cfg.Q4Months.Contains(month) Then
                    qNum = 4
                Else
                    qNum = ((Math.Max(1, Math.Min(12, month)) - 1) \ 3) + 1
                End If
            Else
                qNum = ((Math.Max(1, Math.Min(12, month)) - 1) \ 3) + 1
            End If
            Return String.Format("{0}期", qNum)
        End Function

        Public Shared Function GetArchiveSubPathForDate(targetDate As DateTime, cfg As AppConfig) As String
            Return String.Format("{0}年\{1}", targetDate.Year, GetArchivePeriodLabel(targetDate.Month, cfg))
        End Function

        Private Shared Function Pick(flat As Dictionary(Of String, String), keys As String(), defaultValue As String) As String
            For Each k In keys
                Dim v As String = Nothing
                If flat.TryGetValue(k, v) AndAlso Not String.IsNullOrWhiteSpace(v) Then
                    Return v.Trim()
                End If
            Next
            Return defaultValue
        End Function

        Private Shared Function ParseMonths(raw As String, defaults As Integer()) As List(Of Integer)
            Dim result As New List(Of Integer)()
            If Not String.IsNullOrWhiteSpace(raw) Then
                For Each tok In raw.Split(New Char() {","c, " "c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                    Dim n As Integer
                    If Integer.TryParse(tok.Trim(), n) AndAlso n >= 1 AndAlso n <= 12 AndAlso Not result.Contains(n) Then
                        result.Add(n)
                    End If
                Next
            End If
            If result.Count = 0 Then result.AddRange(defaults)
            Return result
        End Function

        Private Shared Function ParseExtensions(raw As String) As List(Of String)
            Dim result As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(raw) Then
                For Each tok In raw.Split(New Char() {","c, " "c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                    Dim s As String = tok.Trim().ToUpperInvariant()
                    If Not s.StartsWith(".") Then s = "." & s
                    If Not result.Contains(s) Then result.Add(s)
                Next
            End If
            Return result
        End Function

        Private Shared Function ParseBool(raw As String, defaultValue As Boolean) As Boolean
            If String.IsNullOrWhiteSpace(raw) Then Return defaultValue
            Dim s As String = raw.Trim().ToLowerInvariant()
            If s = "true" OrElse s = "1" OrElse s = "yes" OrElse s = "on" Then Return True
            If s = "false" OrElse s = "0" OrElse s = "no" OrElse s = "off" Then Return False
            Return defaultValue
        End Function

        Private Shared Function ParseIntClamped(raw As String, defaultValue As Integer, minVal As Integer, maxVal As Integer) As Integer
            Dim v As Integer = defaultValue
            If Not String.IsNullOrWhiteSpace(raw) AndAlso Integer.TryParse(raw.Trim(), v) Then
                Return Math.Max(minVal, Math.Min(maxVal, v))
            End If
            Return Math.Max(minVal, Math.Min(maxVal, defaultValue))
        End Function
    End Class

End Namespace
