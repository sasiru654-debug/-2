Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 EncodingHelper.vb
'   改行コード（CRLF）の正規化と UTF-8（BOM付き/なし）ファイル読み書きを一貫処理する文字コード基盤。
' ============================================================================

Imports System
Imports System.IO
Imports System.Text

Namespace Infrastructure

    ''' <summary>
    ''' CRLF 改行正規化および UTF-8 テキスト読み書きを提供するユーティリティクラス。
    ''' </summary>
    Public NotInheritable Class EncodingHelper
        ''' <summary>
        ''' EncodingHelper のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        Public Shared ReadOnly Utf8Bom As New UTF8Encoding(True)
        Public Shared ReadOnly Utf8NoBom As New UTF8Encoding(False)

        ''' <summary>
        ''' CRLF改行について表記ゆれ・パス形式を正規化する。
        ''' </summary>
        Public Shared Function NormalizeCrlf(text As String) As String
            If String.IsNullOrEmpty(text) Then Return String.Empty
            Dim cleaned As String = text.TrimStart(ChrW(&HFEFF))
            cleaned = cleaned.Replace(ControlChars.CrLf, ControlChars.Lf).Replace(ControlChars.Cr, ControlChars.Lf)
            Return cleaned.Replace(ControlChars.Lf, ControlChars.CrLf)
        End Function

        ''' <summary>
        ''' 全体・文字列・UTF-8・Bom・CRLF改行についてデータを書き出す。
        ''' </summary>
        Public Shared Sub WriteAllTextUtf8BomCrlf(filePath As String, content As String)
            Dim dir As String = Path.GetDirectoryName(filePath)
            If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                Directory.CreateDirectory(dir)
            End If
            Dim normalized As String = NormalizeCrlf(content)
            File.WriteAllText(filePath, normalized, Utf8Bom)
        End Sub

        ''' <summary>
        ''' 全体・文字列・UTF-8についてデータを読み取る。
        ''' </summary>
        Public Shared Function ReadAllTextUtf8(filePath As String) As String
            If Not File.Exists(filePath) Then Return String.Empty
            Dim raw As String = File.ReadAllText(filePath, Encoding.UTF8)
            Return raw.TrimStart(ChrW(&HFEFF))
        End Function
    End Class

End Namespace
