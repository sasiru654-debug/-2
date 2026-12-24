Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 CanonNameNormalizer.vb
'   RAW/JPEG 間のペア照合のため、ファイル名から拡張子やリサイズ/編集サフィックスを除いたコア名を正規化するヘルパー。
' ============================================================================

Imports System
Imports System.IO
Imports System.Text.RegularExpressions

Namespace Infrastructure

    ''' <summary>
    ''' Canon カメラ命名規則（IMG_2650 vs IMG_2650_1 など先頭8文字ベース名一致）のコア名正規化
    ''' </summary>
    Public NotInheritable Class CanonNameNormalizer
        ''' <summary>
        ''' CanonNameNormalizer のインスタンスを既定設定で初期化する。
        ''' </summary>
        Private Sub New()
        End Sub

        Private Shared ReadOnly _canonRegex As New Regex("^([A-Za-z0-9_]{4}\d{4})(?:[_\-\s].*)?$", RegexOptions.Compiled)
        Private Shared ReadOnly _trailingCopyIndexRegex As New Regex("^(.+\d)(?:[_\-]\d{1,2}|\s*\(\d{1,2}\))+$", RegexOptions.Compiled)

        ''' <summary>
        ''' 中核・画像・名称について対象の値または情報を取得する。
        ''' </summary>
        Public Shared Function GetCoreImageName(fileNameOrPath As String) As String
            If String.IsNullOrWhiteSpace(fileNameOrPath) Then Return String.Empty
            Dim baseName As String = Path.GetFileNameWithoutExtension(fileNameOrPath).Trim()
            If String.IsNullOrWhiteSpace(baseName) Then Return String.Empty

            Dim m As Match = _canonRegex.Match(baseName)
            If m.Success Then
                Return m.Groups(1).Value.ToUpperInvariant()
            End If

            Dim usIdx As Integer = baseName.IndexOf("_"c)
            If baseName.Length > 8 AndAlso usIdx = 8 Then
                Return baseName.Substring(0, 8).ToUpperInvariant()
            End If

            Dim mIdx As Match = _trailingCopyIndexRegex.Match(baseName)
            If mIdx.Success Then
                Return mIdx.Groups(1).Value.ToUpperInvariant()
            End If

            Return baseName.ToUpperInvariant()
        End Function
    End Class

End Namespace
