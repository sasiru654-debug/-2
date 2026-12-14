Option Strict On
Option Explicit On

Imports System
Imports System.IO
Imports System.Text

Namespace Infrastructure

    Public NotInheritable Class EncodingHelper
        Private Sub New()
        End Sub

        Public Shared ReadOnly Utf8Bom As New UTF8Encoding(True)
        Public Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)

        Public Shared Function NormalizeCrlf(text As String) As String
            If String.IsNullOrEmpty(text) Then Return String.Empty
            Dim cleaned As String = text.TrimStart(ChrW(&HFEFF))
            cleaned = cleaned.Replace(ControlChars.CrLf, ControlChars.Lf).Replace(ControlChars.Cr, ControlChars.Lf)
            Return cleaned.Replace(ControlChars.Lf, ControlChars.CrLf)
        End Function

        Public Shared Sub WriteAllTextUtf8BomCrlf(filePath As String, content As String)
            Dim dir As String = Path.GetDirectoryName(filePath)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Dim normalized As String = NormalizeCrlf(content)
            File.WriteAllText(filePath, normalized, Utf8Bom)
        End Sub

        Public Shared Function ReadAllTextUtf8(filePath As String) As String
            If Not File.Exists(filePath) Then Return String.Empty
            Dim raw As String = File.ReadAllText(filePath, Encoding.UTF8)
            Return raw.TrimStart(ChrW(&HFEFF))
        End Function
    End Class

End Namespace
