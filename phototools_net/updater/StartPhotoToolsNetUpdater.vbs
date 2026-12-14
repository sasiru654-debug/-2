Option Explicit
Dim fso, sh, scriptDir, ps1Path, logPath, psExe, cmd, exitCode, errText, ts

Set fso = CreateObject("Scripting.FileSystemObject")
Set sh = CreateObject("WScript.Shell")

scriptDir = fso.GetParentFolderName(WScript.ScriptFullName)
ps1Path = fso.BuildPath(scriptDir, "PhotoToolsNetUpdater.ps1")
logPath = fso.BuildPath(sh.ExpandEnvironmentStrings("%TEMP%"), "PhotoToolsNetUpdater_launch.log")

If Not fso.FileExists(ps1Path) Then
    MsgBox "PhotoToolsNetUpdater.ps1 was not found:" & vbCrLf & ps1Path, vbCritical, "PhotoTools VB.NET Updater"
    WScript.Quit 1
End If

On Error Resume Next
If fso.FileExists(logPath) Then fso.DeleteFile logPath, True
Err.Clear

psExe = sh.ExpandEnvironmentStrings("%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe")
If Not fso.FileExists(psExe) Then psExe = "powershell.exe"

cmd = "cmd.exe /c " & Chr(34) & Chr(34) & psExe & Chr(34) & " -NoProfile -ExecutionPolicy Bypass -STA -File " & Chr(34) & ps1Path & Chr(34) & " > " & Chr(34) & logPath & Chr(34) & " 2>&1" & Chr(34)

exitCode = sh.Run(cmd, 0, True)
If Err.Number <> 0 Then
    MsgBox "Failed to launch PowerShell updater:" & vbCrLf & Err.Description & " (0x" & Hex(Err.Number) & ")", vbCritical, "PhotoTools VB.NET Updater"
    WScript.Quit 1
End If
On Error GoTo 0

If exitCode <> 0 Then
    errText = ""
    If fso.FileExists(logPath) Then
        On Error Resume Next
        Set ts = fso.OpenTextFile(logPath, 1, False)
        If Err.Number = 0 Then
            If Not ts.AtEndOfStream Then errText = ts.ReadAll
            ts.Close
        End If
        Err.Clear
        On Error GoTo 0
    End If
    If Len(Trim(errText)) = 0 Then
        errText = "(No output captured / ExitCode=" & exitCode & ")"
    End If
    MsgBox "PhotoTools VB.NET Updater exited with error (ExitCode=" & exitCode & "):" & vbCrLf & vbCrLf & Left(errText, 1500), vbCritical, "PhotoTools VB.NET Updater"
    WScript.Quit exitCode
End If
