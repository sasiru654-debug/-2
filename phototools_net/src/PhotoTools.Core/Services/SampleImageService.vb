Option Strict On
Option Explicit On
' ============================================================================
' 【ファイル概要】 SampleImageService.vb
'   フォルダ内の代表画像収集、JPEG 非存在時の RAW 内蔵プレビュー高速抽出（EXIF回転補正付き）、およびサムネイル生成を行う画像サービス。
' ============================================================================

Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text.RegularExpressions
Imports PhotoTools.Core.Models

Namespace Services

    ''' <summary>
    ''' 指定フォルダから収集した代表画像（またはRAWフォールバック）のパス一覧と取得元情報。
    ''' </summary>
    Public Class SampleImageCollection
        Public Property SourceLabel As String = ""
        Public Property SourceDirectory As String = ""
        Public Property ImagePaths As List(Of String) = New List(Of String)()
        Public Property RawFileCount As Integer = 0
        Public Property IsRawFallback As Boolean = False
    End Class

    ''' <summary>
    ''' サンプル画像・画像・Load・結果（SampleImageLoadResult）を表すクラス。
    ''' </summary>
    Public Class SampleImageLoadResult
        Implements IDisposable

        Public Property Bitmap As Bitmap
        Public Property OriginalWidth As Integer
        Public Property OriginalHeight As Integer
        Public Property FileSizeBytes As Long

        ''' <summary>
        ''' 使用中のコントロール・タイマー・イベント購読・アンマネージリソースを安全に解放する。
        ''' </summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            If Bitmap IsNot Nothing Then
                Bitmap.Dispose()
                Bitmap = Nothing
            End If
        End Sub
    End Class

    ''' <summary>
    ''' Dual・サンプル画像・取得元・Collection（DualSampleSourceCollection）を表すクラス。
    ''' </summary>
    Public Class DualSampleSourceCollection
        Public Property DevCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "現像後"}
        Public Property ImportCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "取込元"}
        Public Property FallbackCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "対象フォルダ"}
        Public Property DevExists As Boolean = False
        Public Property ImportExists As Boolean = False
        Public Property DefaultSourceKey As String = "Dev"

        ''' <summary>
        ''' Collection・キーについて対象の値または情報を取得する。
        ''' </summary>
        Public Function GetCollectionByKey(sourceKey As String) As SampleImageCollection
            If String.Equals(sourceKey, "Import", StringComparison.OrdinalIgnoreCase) Then
                Return ImportCollection
            ElseIf String.Equals(sourceKey, "Fallback", StringComparison.OrdinalIgnoreCase) Then
                Return FallbackCollection
            End If
            Return DevCollection
        End Function
    End Class

    ''' <summary>
    ''' フォルダ内の代表画像収集、JPEG 非存在時の RAW 内蔵プレビュー高速抽出（EXIF回転補正付き）、およびサムネイル生成を行う画像サービス。
    ''' </summary>
    Public NotInheritable Class SampleImageService

        Private Shared ReadOnly PreviewExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff"
        }

        Private Shared ReadOnly RawExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".cr3", ".cr2", ".crw", ".arw", ".nef", ".nrw", ".dng", ".raf", ".orf", ".rw2", ".pef", ".srw"
        }

        ''' <summary>
        ''' 静的ユーティリティクラス SampleImageService の外部インスタンス生成を防ぐプライベートコンストラクタ。
        ''' </summary>
        Private Sub New()
        End Sub

        ''' <summary>
        ''' RAW・ファイルが条件を満たすかどうかを判定する。
        ''' </summary>
        Public Shared Function IsRawFile(filePath As String) As Boolean
            If String.IsNullOrWhiteSpace(filePath) Then Return False
            Dim ext As String = Path.GetExtension(filePath)
            Return (Not String.IsNullOrEmpty(ext)) AndAlso RawExtensions.Contains(ext)
        End Function

        ''' <summary>
        ''' 現像後・取込元の両フォルダを同時にスキャンし、切替表示可能なコレクションを返す。
        ''' JPEG等の通常画像が存在する場合はそれらのみを対象とし、通常画像が無い場合のみ RAW を表示対象にする。
        ''' </summary>
        Public Shared Function ResolveBothSources(pair As FolderPair, Optional fallbackFolder As String = "") As DualSampleSourceCollection
            Dim res As New DualSampleSourceCollection()

            Dim devDir As String = If(pair IsNot Nothing, ConfigService.NormalizeDirPath(pair.DevFolder), "")
            Dim impDir As String = If(pair IsNot Nothing, ConfigService.NormalizeDirPath(pair.ImportFolder), "")
            Dim tgtDir As String = If(pair IsNot Nothing, ConfigService.NormalizeDirPath(pair.TargetFolder), "")
            Dim fbDir As String = ConfigService.NormalizeDirPath(fallbackFolder)

            If Not String.IsNullOrWhiteSpace(devDir) AndAlso Directory.Exists(devDir) Then
                res.DevExists = True
                Dim devRaw As Integer = 0
                Dim devIsRaw As Boolean = False
                Dim devImgs As List(Of String) = CollectImagesInDirectory(devDir, devRaw, devIsRaw)
                res.DevCollection = New SampleImageCollection() With {
                    .SourceLabel = "現像後",
                    .SourceDirectory = devDir,
                    .ImagePaths = devImgs,
                    .RawFileCount = devRaw,
                    .IsRawFallback = devIsRaw
                }
            End If

            If Not String.IsNullOrWhiteSpace(impDir) AndAlso Directory.Exists(impDir) AndAlso
               Not String.Equals(impDir, devDir, StringComparison.OrdinalIgnoreCase) Then
                res.ImportExists = True
                Dim impRaw As Integer = 0
                Dim impIsRaw As Boolean = False
                Dim impImgs As List(Of String) = CollectImagesInDirectory(impDir, impRaw, impIsRaw)
                res.ImportCollection = New SampleImageCollection() With {
                    .SourceLabel = "取込元",
                    .SourceDirectory = impDir,
                    .ImagePaths = impImgs,
                    .RawFileCount = impRaw,
                    .IsRawFallback = impIsRaw
                }
            End If

            Dim extraDir As String = ""
            If Not String.IsNullOrWhiteSpace(tgtDir) AndAlso Directory.Exists(tgtDir) AndAlso
               Not String.Equals(tgtDir, devDir, StringComparison.OrdinalIgnoreCase) AndAlso
               Not String.Equals(tgtDir, impDir, StringComparison.OrdinalIgnoreCase) Then
                extraDir = tgtDir
            ElseIf Not String.IsNullOrWhiteSpace(fbDir) AndAlso Directory.Exists(fbDir) AndAlso
                   Not String.Equals(fbDir, devDir, StringComparison.OrdinalIgnoreCase) AndAlso
                   Not String.Equals(fbDir, impDir, StringComparison.OrdinalIgnoreCase) Then
                extraDir = fbDir
            End If

            If Not String.IsNullOrWhiteSpace(extraDir) Then
                Dim fbRaw As Integer = 0
                Dim fbIsRaw As Boolean = False
                Dim fbImgs As List(Of String) = CollectImagesInDirectory(extraDir, fbRaw, fbIsRaw)
                res.FallbackCollection = New SampleImageCollection() With {
                    .SourceLabel = "対象フォルダ",
                    .SourceDirectory = extraDir,
                    .ImagePaths = fbImgs,
                    .RawFileCount = fbRaw,
                    .IsRawFallback = fbIsRaw
                }
            End If

            ' 既定表示ソース: 通常画像あり（現像後 → 取込元 → 対象フォルダ）を最優先し、
            ' いずれにも通常画像が無い場合のみ RAW フォールバック（現像後 → 取込元 → 対象フォルダ）を選択
            If res.DevCollection.ImagePaths.Count > 0 AndAlso Not res.DevCollection.IsRawFallback Then
                res.DefaultSourceKey = "Dev"
            ElseIf res.ImportCollection.ImagePaths.Count > 0 AndAlso Not res.ImportCollection.IsRawFallback Then
                res.DefaultSourceKey = "Import"
            ElseIf res.FallbackCollection.ImagePaths.Count > 0 AndAlso Not res.FallbackCollection.IsRawFallback Then
                res.DefaultSourceKey = "Fallback"
            ElseIf res.DevCollection.ImagePaths.Count > 0 Then
                res.DefaultSourceKey = "Dev"
            ElseIf res.ImportCollection.ImagePaths.Count > 0 Then
                res.DefaultSourceKey = "Import"
            ElseIf res.FallbackCollection.ImagePaths.Count > 0 Then
                res.DefaultSourceKey = "Fallback"
            ElseIf res.DevExists Then
                res.DefaultSourceKey = "Dev"
            ElseIf res.ImportExists Then
                res.DefaultSourceKey = "Import"
            Else
                res.DefaultSourceKey = "Fallback"
            End If

            Return res
        End Function

        ''' <summary>
        ''' 現像後フォルダを優先し、対象画像が無ければ取込元フォルダから自動取得する。
        ''' 直下に画像が無い場合のみ、1階層下のサブフォルダも確認する。
        ''' </summary>
        Public Shared Function ResolveForFolderPair(pair As FolderPair, Optional fallbackFolder As String = "") As SampleImageCollection
            Dim both As DualSampleSourceCollection = ResolveBothSources(pair, fallbackFolder)
            Dim chosen As SampleImageCollection = both.GetCollectionByKey(both.DefaultSourceKey)
            If chosen.ImagePaths.Count > 0 Then Return chosen

            ' 画像が 0 枚の場合は RAW 件数が最大のソース情報を返す
            Dim best As SampleImageCollection = chosen
            For Each c In New SampleImageCollection() {both.DevCollection, both.ImportCollection, both.FallbackCollection}
                If c IsNot Nothing AndAlso c.RawFileCount > best.RawFileCount Then
                    best = c
                End If
            Next
            Return best
        End Function

        ''' <summary>
        ''' 画像群・ディレクトリについて対象データを収集する。
        ''' </summary>
        Private Shared Function CollectImagesInDirectory(dirPath As String, ByRef rawCount As Integer, ByRef isRawFallback As Boolean) As List(Of String)
            rawCount = 0
            isRawFallback = False
            Dim previewList As New List(Of String)()
            Dim rawList As New List(Of String)()
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return previewList

            Try
                ScanSingleDir(dirPath, previewList, rawList)
                If previewList.Count = 0 Then
                    For Each subDir In Directory.EnumerateDirectories(dirPath)
                        Try
                            Dim di As New DirectoryInfo(subDir)
                            If (di.Attributes And FileAttributes.Hidden) = FileAttributes.Hidden Then Continue For
                            If (di.Attributes And FileAttributes.System) = FileAttributes.System Then Continue For
                            ScanSingleDir(subDir, previewList, rawList)
                        Catch
                            ' アクセス不可サブフォルダは無視
                        End Try
                    Next
                End If
            Catch
                ' ディレクトリ列挙失敗時は空返却
            End Try

            rawCount = rawList.Count
            If previewList.Count > 0 Then
                If previewList.Count > 1 Then
                    previewList.Sort(AddressOf CompareNaturalPaths)
                End If
                Return previewList
            End If

            If rawList.Count > 0 Then
                isRawFallback = True
                If rawList.Count > 1 Then
                    rawList.Sort(AddressOf CompareNaturalPaths)
                End If
                Return rawList
            End If

            Return previewList
        End Function

        ''' <summary>
        ''' 単体・ディレクトリについてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Private Shared Sub ScanSingleDir(dirPath As String, previewList As List(Of String), rawList As List(Of String))
            For Each f In Directory.EnumerateFiles(dirPath)
                Dim ext As String = Path.GetExtension(f)
                If String.IsNullOrEmpty(ext) Then Continue For
                If PreviewExtensions.Contains(ext) Then
                    previewList.Add(f)
                ElseIf RawExtensions.Contains(ext) Then
                    rawList.Add(f)
                End If
            Next
        End Sub

        ''' <summary>
        ''' ファイルをロックせずメモリ経由で画像を読み込み、EXIF Orientation を補正した縮小 Bitmap を返す。
        ''' RAW ファイルは内蔵プレビュー JPEG を優先抽出し、取得不可時のみ Windows Shell サムネイルへフォールバックする。
        ''' </summary>
        Public Shared Function LoadOrientedPreviewBitmap(filePath As String, Optional maxEdgePx As Integer = 900, Optional fastMode As Boolean = False) As SampleImageLoadResult
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return Nothing

            Dim ext As String = Path.GetExtension(filePath)
            If Not String.IsNullOrEmpty(ext) AndAlso RawExtensions.Contains(ext) Then
                Dim rawFileLen As Long = 0
                Try
                    rawFileLen = New FileInfo(filePath).Length
                Catch
                End Try

                Dim embeddedRes As SampleImageLoadResult = TryLoadEmbeddedRawPreviewBitmap(filePath, maxEdgePx, fastMode, rawFileLen)
                If embeddedRes IsNot Nothing Then Return embeddedRes

                Dim shellBmp As Bitmap = TryLoadShellThumbnailBitmap(filePath, Math.Max(256, maxEdgePx), cacheOnly:=False)
                If shellBmp Is Nothing Then Return Nothing
                Return New SampleImageLoadResult() With {
                    .Bitmap = shellBmp,
                    .OriginalWidth = shellBmp.Width,
                    .OriginalHeight = shellBmp.Height,
                    .FileSizeBytes = rawFileLen
                }
            End If

            Dim bytes As Byte() = ReadAllBytesNonLocking(filePath)
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
            Return DecodeAndResizeImageBytes(bytes, 1, maxEdgePx, fastMode, bytes.LongLength)
        End Function

        ''' <summary>
        ''' Resize・画像・バイト列についてバイナリ・画像データをデコードする。
        ''' </summary>
        Private Shared Function DecodeAndResizeImageBytes(bytes As Byte(), outerOrientation As Integer, maxEdgePx As Integer, fastMode As Boolean, fileSizeBytes As Long) As SampleImageLoadResult
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
            Using ms As New MemoryStream(bytes)
                Using src As Image = Image.FromStream(ms, False, False)
                    ApplyExifOrOuterOrientation(src, outerOrientation)

                    Dim origW As Integer = src.Width
                    Dim origH As Integer = src.Height
                    Dim targetW As Integer = origW
                    Dim targetH As Integer = origH

                    If maxEdgePx > 0 AndAlso (origW > maxEdgePx OrElse origH > maxEdgePx) Then
                        Dim scale As Double = Math.Min(CDbl(maxEdgePx) / CDbl(origW), CDbl(maxEdgePx) / CDbl(origH))
                        targetW = Math.Max(1, CInt(Math.Round(origW * scale)))
                        targetH = Math.Max(1, CInt(Math.Round(origH * scale)))
                    End If

                    Dim bmp As New Bitmap(targetW, targetH, PixelFormat.Format32bppArgb)
                    Using g As Graphics = Graphics.FromImage(bmp)
                        If fastMode Then
                            g.CompositingQuality = CompositingQuality.HighSpeed
                            g.InterpolationMode = InterpolationMode.Bilinear
                            g.SmoothingMode = SmoothingMode.HighSpeed
                            g.PixelOffsetMode = PixelOffsetMode.HighSpeed
                        Else
                            g.CompositingQuality = CompositingQuality.HighQuality
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic
                            g.SmoothingMode = SmoothingMode.HighQuality
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality
                        End If
                        g.DrawImage(src, New Rectangle(0, 0, targetW, targetH))
                    End Using

                    Return New SampleImageLoadResult() With {
                        .Bitmap = bmp,
                        .OriginalWidth = origW,
                        .OriginalHeight = origH,
                        .FileSizeBytes = fileSizeBytes
                    }
                End Using
            End Using
        End Function

        ''' <summary>
        ''' ネイティブ・サイズ（NativeSize）を表す構造体。
        ''' </summary>
        <StructLayout(LayoutKind.Sequential)>
        Private Structure NativeSize
            Public Width As Integer
            Public Height As Integer
        End Structure

        ''' <summary>
        ''' I・シェル・項目・画像・ファクトリ（IShellItemImageFactory）を表すインターフェース。
        ''' </summary>
        <ComImport(), Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IShellItemImageFactory
            <PreserveSig()>
            Function GetImage(size As NativeSize, flags As Integer, <Out()> ByRef phbm As IntPtr) As Integer
        End Interface

        ''' <summary>
        ''' Windows ネイティブ API「SHCreateItemFromParsingName」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("shell32.dll", CharSet:=CharSet.Unicode, PreserveSig:=True)>
        Private Shared Function SHCreateItemFromParsingName(pszPath As String, pbc As IntPtr, ByRef riid As Guid, <Out()> ByRef ppv As IShellItemImageFactory) As Integer
        End Function

        ''' <summary>
        ''' Windows ネイティブ API「DeleteObject」を呼び出す P/Invoke 定義。
        ''' </summary>
        <DllImport("gdi32.dll")>
        Private Shared Function DeleteObject(hObject As IntPtr) As Boolean
        End Function

        Private Shared ReadOnly ShellItemImageFactoryGuid As New Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")
        Private Const SiigbfBiggerSizeOk As Integer = &H1
        Private Const SiigbfInCacheOnly As Integer = &H8
        Private Const SiigbfThumbnailOnly As Integer = &H10

        ''' <summary>
        ''' Fast・画像・ヘッダー・写真情報（FastImageHeaderInfo）を表すクラス。
        ''' </summary>
        Private Class FastImageHeaderInfo
            Public Property RawWidth As Integer = 0
            Public Property RawHeight As Integer = 0
            Public Property OrientedWidth As Integer = 0
            Public Property OrientedHeight As Integer = 0
            Public Property ExifOrientation As Integer = 1
            Public Property ExifThumbBytes As Byte() = Nothing
        End Class

        ''' <summary>
        ''' 仕分け一覧向けの最速サムネイル生成（サイズ/解像度取得を省略し、キャッシュヒット時はファイルを開かない）。
        ''' RAW専用ショットは Windows Shell サムネイルのみ使用し、GDI+ への大容量全読込を行わない。
        ''' </summary>
        Public Shared Function CreateFastThumbnailForSort(filePath As String, thumbWidth As Integer, thumbHeight As Integer) As Bitmap
            If String.IsNullOrWhiteSpace(filePath) Then Return Nothing
            Dim w As Integer = Math.Max(32, thumbWidth)
            Dim h As Integer = Math.Max(32, thumbHeight)
            Dim ext As String = Path.GetExtension(filePath)
            Dim isRaw As Boolean = (Not String.IsNullOrEmpty(ext) AndAlso RawExtensions.Contains(ext))

            ' Tier 1: Windows Explorer サムネイルキャッシュ参照（元ファイルを開かず超高速）
            Dim cachedThumb As Bitmap = TryRenderShellThumbnail(filePath, w, h, cacheOnly:=True)
            If cachedThumb IsNot Nothing Then Return cachedThumb

            If isRaw Then
                ' RAW はまずファイル内の埋込 JPEG プレビューを高速抽出（Windows RAW拡張機能なしでも表示可能）
                Dim rawOw As Integer = 0
                Dim rawOh As Integer = 0
                Dim embeddedRawThumb As Bitmap = TryRenderEmbeddedRawThumbnail(filePath, w, h, rawOw, rawOh)
                If embeddedRawThumb IsNot Nothing Then Return embeddedRawThumb
                ' 取得できない形式のみ Windows Shell サムネイルへフォールバック
                Return TryRenderShellThumbnail(filePath, w, h, cacheOnly:=False)
            End If

            ' Tier 2: JPEG EXIF 埋込サムネイル（先頭128KBのみ読込・1〜2ms）
            If String.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase) Then
                Dim hdr As FastImageHeaderInfo = ReadFastImageHeaderInfo(filePath)
                Dim exifThumb As Bitmap = TryRenderExifEmbeddedThumbnail(hdr, w, h)
                If exifThumb IsNot Nothing Then Return exifThumb
            End If

            ' Tier 3: 非ロック高速 GDI+ デコード
            If Not File.Exists(filePath) Then Return Nothing
            Dim bytes As Byte() = ReadAllBytesNonLocking(filePath)
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
            Using ms As New MemoryStream(bytes)
                Using src As Image = Image.FromStream(ms, False, False)
                    ApplyExifOrientation(src)
                    If src.Width <= 0 OrElse src.Height <= 0 Then Return Nothing
                    Return RenderLetterboxedFromImage(src, w, h)
                End Using
            End Using
        End Function

        ''' <summary>
        ''' 非ロック・EXIF向き補正済みで、アスペクト比を維持して中央配置したサムネイル Bitmap を高速生成する。
        ''' 1) Windows Explorer キャッシュ (非ロック・0.5ms) -> 2) RAW埋込JPEG / JPEG EXIF埋込サムネイル -> 3) 高速 GDI+ / Shell フォールバック
        ''' </summary>
        Public Shared Function CreateLetterboxedThumbnail(filePath As String, thumbWidth As Integer, thumbHeight As Integer, Optional ByRef origWidth As Integer = 0, Optional ByRef origHeight As Integer = 0, Optional ByRef fileSizeBytes As Long = 0) As Bitmap
            origWidth = 0
            origHeight = 0
            fileSizeBytes = 0
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return Nothing
            Dim w As Integer = Math.Max(32, thumbWidth)
            Dim h As Integer = Math.Max(32, thumbHeight)

            Dim fi As New FileInfo(filePath)
            fileSizeBytes = fi.Length

            Dim ext As String = fi.Extension
            If Not String.IsNullOrEmpty(ext) AndAlso RawExtensions.Contains(ext) Then
                Dim cachedRaw As Bitmap = TryRenderShellThumbnail(filePath, w, h, cacheOnly:=True)
                If cachedRaw IsNot Nothing Then Return cachedRaw

                Dim embeddedRaw As Bitmap = TryRenderEmbeddedRawThumbnail(filePath, w, h, origWidth, origHeight)
                If embeddedRaw IsNot Nothing Then Return embeddedRaw

                Return TryRenderShellThumbnail(filePath, w, h, cacheOnly:=False)
            End If

            Dim hdr As FastImageHeaderInfo = ReadFastImageHeaderInfo(filePath)
            If hdr IsNot Nothing AndAlso hdr.OrientedWidth > 0 AndAlso hdr.OrientedHeight > 0 Then
                origWidth = hdr.OrientedWidth
                origHeight = hdr.OrientedHeight
            End If

            Dim isLargeSource As Boolean = (origWidth = 0 OrElse origWidth > 480 OrElse origHeight > 480)

            ' Tier 1: Windows Explorer サムネイルキャッシュのみ参照（元ファイルを開かないため非ロック・超高速）
            If isLargeSource Then
                Dim shellThumb As Bitmap = TryRenderShellThumbnail(filePath, w, h, cacheOnly:=True)
                If shellThumb IsNot Nothing Then Return shellThumb
            End If

            ' Tier 2: JPEG EXIF 埋込サムネイルを先頭128KBのみから直接デコード（非ロック・1〜2ms）
            If isLargeSource Then
                Dim exifThumb As Bitmap = TryRenderExifEmbeddedThumbnail(hdr, w, h)
                If exifThumb IsNot Nothing Then Return exifThumb
            End If

            ' Tier 3: 非ロック高速 GDI+ デコード（Bilinear + HighSpeed）
            Dim bytes As Byte() = ReadAllBytesNonLocking(filePath)
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
            Using ms As New MemoryStream(bytes)
                Using src As Image = Image.FromStream(ms, False, False)
                    ApplyExifOrientation(src)
                    origWidth = src.Width
                    origHeight = src.Height
                    If origWidth <= 0 OrElse origHeight <= 0 Then Return Nothing
                    Return RenderLetterboxedFromImage(src, w, h)
                End Using
            End Using
        End Function

        ''' <summary>
        ''' Render・EXIF情報・Embedded・サムネイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryRenderExifEmbeddedThumbnail(hdr As FastImageHeaderInfo, w As Integer, h As Integer) As Bitmap
            If hdr Is Nothing OrElse hdr.ExifThumbBytes Is Nothing OrElse hdr.ExifThumbBytes.Length <= 128 Then Return Nothing
            Try
                Using msThumb As New MemoryStream(hdr.ExifThumbBytes)
                    Using thumbImg As Image = Image.FromStream(msThumb, False, False)
                        If Math.Max(thumbImg.Width, thumbImg.Height) >= 80 Then
                            If hdr.ExifOrientation >= 2 AndAlso hdr.ExifOrientation <= 8 Then
                                Dim needRotate As Boolean = True
                                If hdr.RawWidth > 0 AndAlso hdr.RawHeight > 0 AndAlso hdr.RawWidth <> hdr.RawHeight AndAlso thumbImg.Width <> thumbImg.Height Then
                                    Dim rawLandscape As Boolean = (hdr.RawWidth > hdr.RawHeight)
                                    Dim thumbLandscape As Boolean = (thumbImg.Width > thumbImg.Height)
                                    needRotate = (rawLandscape = thumbLandscape)
                                End If
                                If needRotate Then
                                    ApplyOrientationValue(thumbImg, hdr.ExifOrientation)
                                End If
                            End If
                            Return RenderLetterboxedFromImage(thumbImg, w, h)
                        End If
                    End Using
                End Using
            Catch
                ' EXIF サムネイル破損時は上位でフォールバック
            End Try
            Return Nothing
        End Function

        ''' <summary>
        ''' 全体・バイト列・Non・Lockingについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadAllBytesNonLocking(filePath As String) As Byte()
            Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                Dim len As Integer = CInt(Math.Min(Integer.MaxValue, fs.Length))
                Dim buf(len - 1) As Byte
                Dim offset As Integer = 0
                While offset < len
                    Dim read As Integer = fs.Read(buf, offset, len - offset)
                    If read <= 0 Then Exit While
                    offset += read
                End While
                If offset = len Then Return buf
                Dim trimmed(offset - 1) As Byte
                Buffer.BlockCopy(buf, 0, trimmed, 0, offset)
                Return trimmed
            End Using
        End Function

        ''' <summary>
        ''' Render・シェル・サムネイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryRenderShellThumbnail(filePath As String, w As Integer, h As Integer, cacheOnly As Boolean) As Bitmap
            Dim factory As IShellItemImageFactory = Nothing
            Dim hBmp As IntPtr = IntPtr.Zero
            Try
                Dim iid As Guid = ShellItemImageFactoryGuid
                Dim hr As Integer = SHCreateItemFromParsingName(filePath, IntPtr.Zero, iid, factory)
                If hr <> 0 OrElse factory Is Nothing Then Return Nothing

                Dim reqSize As Integer = Math.Max(128, Math.Min(256, Math.Max(w, h)))
                Dim sz As New NativeSize() With {.Width = reqSize, .Height = reqSize}
                Dim flags As Integer = SiigbfThumbnailOnly Or SiigbfBiggerSizeOk
                If cacheOnly Then flags = flags Or SiigbfInCacheOnly
                hr = factory.GetImage(sz, flags, hBmp)
                If hr <> 0 OrElse hBmp = IntPtr.Zero Then Return Nothing

                Using fromH As Bitmap = Image.FromHbitmap(hBmp)
                    If fromH.Width < 32 OrElse fromH.Height < 32 Then Return Nothing
                    Return RenderLetterboxedFromImage(fromH, w, h)
                End Using
            Catch
                Return Nothing
            Finally
                If hBmp <> IntPtr.Zero Then
                    Try
                        DeleteObject(hBmp)
                    Catch
                    End Try
                End If
                If factory IsNot Nothing Then
                    Try
                        Marshal.ReleaseComObject(factory)
                    Catch
                    End Try
                End If
            End Try
        End Function

        ''' <summary>
        ''' Load・シェル・サムネイル・ビットマップ画像について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryLoadShellThumbnailBitmap(filePath As String, maxEdge As Integer, cacheOnly As Boolean) As Bitmap
            Dim factory As IShellItemImageFactory = Nothing
            Dim hBmp As IntPtr = IntPtr.Zero
            Try
                Dim iid As Guid = ShellItemImageFactoryGuid
                Dim hr As Integer = SHCreateItemFromParsingName(filePath, IntPtr.Zero, iid, factory)
                If hr <> 0 OrElse factory Is Nothing Then Return Nothing

                Dim reqSize As Integer = Math.Max(128, Math.Min(1024, maxEdge))
                Dim sz As New NativeSize() With {.Width = reqSize, .Height = reqSize}
                Dim flags As Integer = SiigbfThumbnailOnly Or SiigbfBiggerSizeOk
                If cacheOnly Then flags = flags Or SiigbfInCacheOnly
                hr = factory.GetImage(sz, flags, hBmp)
                If hr <> 0 OrElse hBmp = IntPtr.Zero Then Return Nothing

                Using fromH As Bitmap = Image.FromHbitmap(hBmp)
                    If fromH.Width < 32 OrElse fromH.Height < 32 Then Return Nothing
                    Return New Bitmap(fromH)
                End Using
            Catch
                Return Nothing
            Finally
                If hBmp <> IntPtr.Zero Then
                    Try
                        DeleteObject(hBmp)
                    Catch
                    End Try
                End If
                If factory IsNot Nothing Then
                    Try
                        Marshal.ReleaseComObject(factory)
                    Catch
                    End Try
                End If
            End Try
        End Function

        ''' <summary>
        ''' Letterboxed・画像について画面要素やプレビューを描画する。
        ''' </summary>
        Private Shared Function RenderLetterboxedFromImage(src As Image, w As Integer, h As Integer) As Bitmap
            Dim sw As Integer = Math.Max(1, src.Width)
            Dim sh As Integer = Math.Max(1, src.Height)
            Dim pad As Integer = 3
            Dim availW As Integer = Math.Max(1, w - pad * 2)
            Dim availH As Integer = Math.Max(1, h - pad * 2)
            Dim scale As Double = Math.Min(CDbl(availW) / CDbl(sw), CDbl(availH) / CDbl(sh))
            Dim drawW As Integer = Math.Max(1, CInt(Math.Round(sw * scale)))
            Dim drawH As Integer = Math.Max(1, CInt(Math.Round(sh * scale)))
            Dim drawX As Integer = (w - drawW) \ 2
            Dim drawY As Integer = (h - drawH) \ 2

            Dim canvas As New Bitmap(w, h, PixelFormat.Format32bppArgb)
            Using g As Graphics = Graphics.FromImage(canvas)
                g.Clear(Color.FromArgb(30, 41, 59))
                g.CompositingQuality = CompositingQuality.HighSpeed
                g.InterpolationMode = InterpolationMode.Bilinear
                g.SmoothingMode = SmoothingMode.HighSpeed
                g.PixelOffsetMode = PixelOffsetMode.HighSpeed
                g.DrawImage(src, New Rectangle(drawX, drawY, drawW, drawH))
                Using borderPen As New Pen(Color.FromArgb(71, 85, 105), 1.0F)
                    g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1)
                End Using
            End Using
            Return canvas
        End Function

        ''' <summary>
        ''' Fast・画像・ヘッダー・写真情報についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadFastImageHeaderInfo(filePath As String) As FastImageHeaderInfo
            Dim info As New FastImageHeaderInfo()
            Try
                Dim buf As Byte()
                Dim bytesRead As Integer
                Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    Dim toRead As Integer = CInt(Math.Min(131072L, fs.Length))
                    If toRead < 10 Then Return info
                    ReDim buf(toRead - 1)
                    bytesRead = fs.Read(buf, 0, toRead)
                End Using
                If bytesRead < 10 Then Return info

                ' PNG (IHDR at offset 16..23)
                If bytesRead >= 24 AndAlso buf(0) = &H89 AndAlso buf(1) = &H50 AndAlso buf(2) = &H4E AndAlso buf(3) = &H47 Then
                    Dim pw As Integer = ReadInt32BE(buf, 16)
                    Dim ph As Integer = ReadInt32BE(buf, 20)
                    If pw > 0 AndAlso ph > 0 Then
                        info.RawWidth = pw
                        info.RawHeight = ph
                        info.OrientedWidth = pw
                        info.OrientedHeight = ph
                    End If
                    Return info
                End If

                ' BMP
                If bytesRead >= 26 AndAlso buf(0) = &H42 AndAlso buf(1) = &H4D Then
                    Dim bw As Integer = ReadInt32LE(buf, 18)
                    Dim bh As Integer = Math.Abs(ReadInt32LE(buf, 22))
                    If bw > 0 AndAlso bh > 0 Then
                        info.RawWidth = bw
                        info.RawHeight = bh
                        info.OrientedWidth = bw
                        info.OrientedHeight = bh
                    End If
                    Return info
                End If

                ' GIF
                If bytesRead >= 10 AndAlso buf(0) = &H47 AndAlso buf(1) = &H49 AndAlso buf(2) = &H46 Then
                    Dim gw As Integer = ReadUInt16LE(buf, 6)
                    Dim gh As Integer = ReadUInt16LE(buf, 8)
                    If gw > 0 AndAlso gh > 0 Then
                        info.RawWidth = gw
                        info.RawHeight = gh
                        info.OrientedWidth = gw
                        info.OrientedHeight = gh
                    End If
                    Return info
                End If

                ' JPEG (SOI = FF D8)
                If buf(0) = &HFF AndAlso buf(1) = &HD8 Then
                    Dim pos As Integer = 2
                    While pos + 4 <= bytesRead
                        While pos < bytesRead AndAlso buf(pos) <> &HFF
                            pos += 1
                        End While
                        While pos < bytesRead AndAlso buf(pos) = &HFF
                            pos += 1
                        End While
                        If pos >= bytesRead Then Exit While

                        Dim marker As Byte = buf(pos)
                        pos += 1
                        If marker = &HD9 OrElse marker = &HDA Then Exit While
                        If marker = &H0 OrElse marker = &H1 OrElse (marker >= &HD0 AndAlso marker <= &HD8) Then Continue While
                        If pos + 2 > bytesRead Then Exit While

                        Dim segLen As Integer = ReadUInt16BE(buf, pos)
                        If segLen < 2 Then Exit While
                        Dim segDataStart As Integer = pos + 2
                        Dim segEnd As Integer = pos + segLen

                        If marker = &HE1 AndAlso segDataStart + 14 <= bytesRead AndAlso segEnd <= bytesRead Then
                            ' APP1 Exif
                            If buf(segDataStart) = &H45 AndAlso buf(segDataStart + 1) = &H78 AndAlso
                               buf(segDataStart + 2) = &H69 AndAlso buf(segDataStart + 3) = &H66 AndAlso
                               buf(segDataStart + 4) = 0 AndAlso buf(segDataStart + 5) = 0 Then
                                ParseExifApp1(buf, segDataStart + 6, segEnd, info)
                            End If
                        ElseIf (marker >= &HC0 AndAlso marker <= &HC3) OrElse (marker >= &HC9 AndAlso marker <= &HCB) Then
                            If segDataStart + 5 <= bytesRead Then
                                Dim jh As Integer = ReadUInt16BE(buf, segDataStart + 1)
                                Dim jw As Integer = ReadUInt16BE(buf, segDataStart + 3)
                                If jw > 0 AndAlso jh > 0 Then
                                    info.RawWidth = jw
                                    info.RawHeight = jh
                                End If
                            End If
                        End If

                        If segEnd > bytesRead Then Exit While
                        pos = segEnd
                        If info.RawWidth > 0 AndAlso info.ExifThumbBytes IsNot Nothing Then Exit While
                    End While

                    If info.RawWidth > 0 AndAlso info.RawHeight > 0 Then
                        If info.ExifOrientation >= 5 AndAlso info.ExifOrientation <= 8 Then
                            info.OrientedWidth = info.RawHeight
                            info.OrientedHeight = info.RawWidth
                        Else
                            info.OrientedWidth = info.RawWidth
                            info.OrientedHeight = info.RawHeight
                        End If
                    End If
                End If
            Catch
            End Try
            Return info
        End Function

        ''' <summary>
        ''' EXIF情報・アプリ・1について文字列やデータを解析して構造化する。
        ''' </summary>
        Private Shared Sub ParseExifApp1(buf As Byte(), tiffStart As Integer, segEnd As Integer, info As FastImageHeaderInfo)
            If tiffStart + 8 > segEnd Then Return
            Dim littleEndian As Boolean
            If buf(tiffStart) = &H49 AndAlso buf(tiffStart + 1) = &H49 Then
                littleEndian = True
            ElseIf buf(tiffStart) = &H4D AndAlso buf(tiffStart + 1) = &H4D Then
                littleEndian = False
            Else
                Return
            End If

            Dim ifd0Rel As Integer = ReadTiffInt32(buf, tiffStart + 4, littleEndian)
            If ifd0Rel < 8 OrElse tiffStart + ifd0Rel + 2 > segEnd Then Return

            Dim ifd0Pos As Integer = tiffStart + ifd0Rel
            Dim entryCount As Integer = ReadTiffUInt16(buf, ifd0Pos, littleEndian)
            Dim pos As Integer = ifd0Pos + 2
            For i As Integer = 0 To entryCount - 1
                If pos + 12 > segEnd Then Exit For
                Dim tag As Integer = ReadTiffUInt16(buf, pos, littleEndian)
                If tag = &H112 Then
                    Dim orient As Integer = ReadTiffUInt16(buf, pos + 8, littleEndian)
                    If orient >= 1 AndAlso orient <= 8 Then info.ExifOrientation = orient
                End If
                pos += 12
            Next

            If pos + 4 > segEnd Then Return
            Dim ifd1Rel As Integer = ReadTiffInt32(buf, pos, littleEndian)
            If ifd1Rel <= 0 OrElse tiffStart + ifd1Rel + 2 > segEnd Then Return

            Dim ifd1Pos As Integer = tiffStart + ifd1Rel
            Dim ifd1Count As Integer = ReadTiffUInt16(buf, ifd1Pos, littleEndian)
            Dim p1 As Integer = ifd1Pos + 2
            Dim thumbOffset As Integer = 0
            Dim thumbLen As Integer = 0
            For i As Integer = 0 To ifd1Count - 1
                If p1 + 12 > segEnd Then Exit For
                Dim tag As Integer = ReadTiffUInt16(buf, p1, littleEndian)
                If tag = &H201 Then
                    thumbOffset = ReadTiffInt32(buf, p1 + 8, littleEndian)
                ElseIf tag = &H202 Then
                    thumbLen = ReadTiffInt32(buf, p1 + 8, littleEndian)
                End If
                p1 += 12
            Next

            If thumbOffset > 0 AndAlso thumbLen > 128 Then
                Dim absStart As Integer = tiffStart + thumbOffset
                If absStart >= tiffStart AndAlso absStart + thumbLen <= segEnd Then
                    If buf(absStart) = &HFF AndAlso buf(absStart + 1) = &HD8 Then
                        Dim thumbBuf(thumbLen - 1) As Byte
                        Buffer.BlockCopy(buf, absStart, thumbBuf, 0, thumbLen)
                        info.ExifThumbBytes = thumbBuf
                    End If
                End If
            End If
        End Sub

        ''' <summary>
        ''' U・整数・16・BEについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadUInt16BE(buf As Byte(), offset As Integer) As Integer
            Return (CInt(buf(offset)) << 8) Or CInt(buf(offset + 1))
        End Function

        ''' <summary>
        ''' U・整数・16・LEについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadUInt16LE(buf As Byte(), offset As Integer) As Integer
            Return CInt(buf(offset)) Or (CInt(buf(offset + 1)) << 8)
        End Function

        ''' <summary>
        ''' 整数・32・BEについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadInt32BE(buf As Byte(), offset As Integer) As Integer
            Return (CInt(buf(offset)) << 24) Or (CInt(buf(offset + 1)) << 16) Or (CInt(buf(offset + 2)) << 8) Or CInt(buf(offset + 3))
        End Function

        ''' <summary>
        ''' 整数・32・LEについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadInt32LE(buf As Byte(), offset As Integer) As Integer
            Return CInt(buf(offset)) Or (CInt(buf(offset + 1)) << 8) Or (CInt(buf(offset + 2)) << 16) Or (CInt(buf(offset + 3)) << 24)
        End Function

        ''' <summary>
        ''' Tiff・U・整数・16についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadTiffUInt16(buf As Byte(), offset As Integer, littleEndian As Boolean) As Integer
            Return If(littleEndian, ReadUInt16LE(buf, offset), ReadUInt16BE(buf, offset))
        End Function

        ''' <summary>
        ''' Tiff・整数・32についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadTiffInt32(buf As Byte(), offset As Integer, littleEndian As Boolean) As Integer
            Return If(littleEndian, ReadInt32LE(buf, offset), ReadInt32BE(buf, offset))
        End Function

        ''' <summary>
        ''' 回転向き・値について設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyOrientationValue(img As Image, orientation As Integer)
            Select Case orientation
                Case 2
                    img.RotateFlip(RotateFlipType.RotateNoneFlipX)
                Case 3
                    img.RotateFlip(RotateFlipType.Rotate180FlipNone)
                Case 4
                    img.RotateFlip(RotateFlipType.Rotate180FlipX)
                Case 5
                    img.RotateFlip(RotateFlipType.Rotate90FlipX)
                Case 6
                    img.RotateFlip(RotateFlipType.Rotate90FlipNone)
                Case 7
                    img.RotateFlip(RotateFlipType.Rotate270FlipX)
                Case 8
                    img.RotateFlip(RotateFlipType.Rotate270FlipNone)
            End Select
        End Sub

        ''' <summary>読込中／読込失敗時に表示する軽量プレースホルダーサムネイルを生成する。</summary>
        Public Shared Function CreatePlaceholderThumbnail(thumbWidth As Integer, thumbHeight As Integer, Optional labelText As String = "読込中...") As Bitmap
            Dim w As Integer = Math.Max(32, thumbWidth)
            Dim h As Integer = Math.Max(32, thumbHeight)
            Dim canvas As New Bitmap(w, h, PixelFormat.Format32bppArgb)
            Using g As Graphics = Graphics.FromImage(canvas)
                g.Clear(Color.FromArgb(30, 41, 59))
                Using borderPen As New Pen(Color.FromArgb(51, 65, 85), 1.0F)
                    g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1)
                End Using
                Using font As New Font("Yu Gothic UI", 8.5F, FontStyle.Regular)
                    Using br As New SolidBrush(Color.FromArgb(148, 163, 184))
                        Using sf As New StringFormat() With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
                            g.DrawString(If(labelText, ""), font, br, New RectangleF(4, 4, w - 8, h - 8), sf)
                        End Using
                    End Using
                End Using
            End Using
            Return canvas
        End Function

        Private Const MinRawEmbeddedJpegBytes As Integer = 1024
        Private Const MaxRawEmbeddedJpegBytes As Integer = 24 * 1024 * 1024

        ''' <summary>
        ''' Embedded・Jpeg・候補（EmbeddedJpegCandidate）を表す構造体。
        ''' </summary>
        Private Structure EmbeddedJpegCandidate
            Public Offset As Long
            Public Length As Integer
        End Structure

        ''' <summary>
        ''' RAW・プレビュー・Extract・結果（RawPreviewExtractResult）を表すクラス。
        ''' </summary>
        Private Class RawPreviewExtractResult
            Public Property JpegBytes As Byte() = Nothing
            Public Property OuterOrientation As Integer = 1
        End Class

        ''' <summary>
        ''' Load・Embedded・RAW・プレビュー・ビットマップ画像について例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryLoadEmbeddedRawPreviewBitmap(filePath As String, maxEdgePx As Integer, fastMode As Boolean, fileSizeBytes As Long) As SampleImageLoadResult
            Try
                Dim extracted As RawPreviewExtractResult = TryExtractRawEmbeddedJpeg(filePath, preferLarge:=True)
                If extracted Is Nothing OrElse extracted.JpegBytes Is Nothing OrElse extracted.JpegBytes.Length < MinRawEmbeddedJpegBytes Then
                    Return Nothing
                End If
                Return DecodeAndResizeImageBytes(extracted.JpegBytes, extracted.OuterOrientation, maxEdgePx, fastMode, fileSizeBytes)
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' Render・Embedded・RAW・サムネイルについて例外を抑止しつつ安全に取得・実行を試みる。
        ''' </summary>
        Private Shared Function TryRenderEmbeddedRawThumbnail(filePath As String, w As Integer, h As Integer, ByRef origWidth As Integer, ByRef origHeight As Integer) As Bitmap
            Try
                Dim extracted As RawPreviewExtractResult = TryExtractRawEmbeddedJpeg(filePath, preferLarge:=False)
                If extracted Is Nothing OrElse extracted.JpegBytes Is Nothing OrElse extracted.JpegBytes.Length < MinRawEmbeddedJpegBytes Then
                    Return Nothing
                End If
                Using ms As New MemoryStream(extracted.JpegBytes)
                    Using src As Image = Image.FromStream(ms, False, False)
                        ApplyExifOrOuterOrientation(src, extracted.OuterOrientation)
                        If src.Width <= 0 OrElse src.Height <= 0 Then Return Nothing
                        origWidth = src.Width
                        origHeight = src.Height
                        Return RenderLetterboxedFromImage(src, w, h)
                    End Using
                End Using
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' 主要カメラ RAW（TIFF系 ARW/CR2/NEF/DNG/ORF/RW2/PEF/SRW、Fujifilm RAF、Canon CR3 等）から
        ''' 内蔵プレビュー JPEG を非ロック・最小読込で抽出する。
        ''' </summary>
        Private Shared Function TryExtractRawEmbeddedJpeg(filePath As String, preferLarge As Boolean) As RawPreviewExtractResult
            Using fs As New FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                Dim fileLen As Long = fs.Length
                If fileLen < 64 Then Return Nothing

                Dim head As Byte() = ReadStreamAt(fs, 0, CInt(Math.Min(64L, fileLen)))
                If head Is Nothing OrElse head.Length < 16 Then Return Nothing

                Dim candidates As New List(Of EmbeddedJpegCandidate)()
                Dim outerOrient As Integer = 1

                ' 1) Fujifilm RAF ("FUJIFILMCCD-RAW ")
                If fileLen >= 96 AndAlso head(0) = &H46 AndAlso head(1) = &H55 AndAlso head(2) = &H4A AndAlso head(3) = &H49 AndAlso
                   head(4) = &H46 AndAlso head(5) = &H49 AndAlso head(6) = &H4C AndAlso head(7) = &H4D Then
                    Dim rafHdr As Byte() = ReadStreamAt(fs, 84, 8)
                    If rafHdr IsNot Nothing AndAlso rafHdr.Length = 8 Then
                        Dim jOff As Long = ReadUInt32BEAsLong(rafHdr, 0)
                        Dim jLenLong As Long = ReadUInt32BEAsLong(rafHdr, 4)
                        AddValidatedCandidate(fs, fileLen, jOff, jLenLong, candidates)
                    End If

                ' 2) Canon CR3 (ISO BMFF / ftyp)
                ElseIf head(4) = &H66 AndAlso head(5) = &H74 AndAlso head(6) = &H79 AndAlso head(7) = &H70 Then
                    ScanIsoBmffBoxes(fs, 0, fileLen, 0, candidates, outerOrient)

                ' 3) TIFF 系 RAW (CR2 / ARW / NEF / NRW / DNG / ORF / RW2 / PEF / SRW)
                Else
                    Dim isTiffLE As Boolean = (head(0) = &H49 AndAlso head(1) = &H49) AndAlso
                                              ((head(2) = &H2A AndAlso head(3) = &H0) OrElse
                                               (head(2) = &H52 AndAlso head(3) = &H4F) OrElse
                                               (head(2) = &H52 AndAlso head(3) = &H53) OrElse
                                               (head(2) = &H55 AndAlso head(3) = &H0))
                    Dim isTiffBE As Boolean = (head(0) = &H4D AndAlso head(1) = &H4D AndAlso head(2) = &H0 AndAlso head(3) = &H2A)
                    If isTiffLE OrElse isTiffBE Then
                        Dim firstIfdOff As Long = If(isTiffLE, ReadUInt32LEAsLong(head, 4), ReadUInt32BEAsLong(head, 4))
                        Dim visited As New HashSet(Of Long)()
                        ParseTiffIfdChainFromStream(fs, 0, fileLen, firstIfdOff, isTiffLE, 0, visited, candidates, outerOrient)
                    End If
                End If

                ' 4) 構造解析で候補が見つからない場合は先頭領域から JPEG マーカー走査でフォールバック
                If candidates.Count = 0 Then
                    Dim scanLimit As Integer = If(preferLarge, 8 * 1024 * 1024, 3 * 1024 * 1024)
                    ScanForEmbeddedJpegsInPrefix(fs, fileLen, scanLimit, candidates)
                End If

                If candidates.Count = 0 Then Return Nothing

                Dim chosen As EmbeddedJpegCandidate = PickBestJpegCandidate(candidates, preferLarge)
                Dim jpegBytes As Byte() = ReadStreamAt(fs, chosen.Offset, chosen.Length)
                If jpegBytes Is Nothing OrElse jpegBytes.Length < MinRawEmbeddedJpegBytes Then Return Nothing
                If jpegBytes(0) <> &HFF OrElse jpegBytes(1) <> &HD8 Then Return Nothing

                Return New RawPreviewExtractResult() With {
                    .JpegBytes = jpegBytes,
                    .OuterOrientation = outerOrient
                }
            End Using
        End Function

        ''' <summary>
        ''' Pick・Best・Jpeg・候補に関する処理を実行する。
        ''' </summary>
        Private Shared Function PickBestJpegCandidate(candidates As List(Of EmbeddedJpegCandidate), preferLarge As Boolean) As EmbeddedJpegCandidate
            Dim best As EmbeddedJpegCandidate = candidates(0)
            If preferLarge Then
                For i As Integer = 1 To candidates.Count - 1
                    If candidates(i).Length > best.Length Then
                        best = candidates(i)
                    End If
                Next
                Return best
            End If

            ' サムネイル用途: 16KB 以上の候補があればその中で最小（高速かつ鮮明）、無ければ最大候補を採用
            Const IdealThumbMinBytes As Integer = 16384
            Dim hasIdeal As Boolean = False
            Dim idealBest As EmbeddedJpegCandidate = candidates(0)
            Dim largest As EmbeddedJpegCandidate = candidates(0)

            For i As Integer = 0 To candidates.Count - 1
                Dim c As EmbeddedJpegCandidate = candidates(i)
                If c.Length > largest.Length Then largest = c
                If c.Length >= IdealThumbMinBytes Then
                    If Not hasIdeal OrElse c.Length < idealBest.Length Then
                        idealBest = c
                        hasIdeal = True
                    End If
                End If
            Next

            Return If(hasIdeal, idealBest, largest)
        End Function

        ''' <summary>
        ''' Validated・候補について項目を追加する。
        ''' </summary>
        Private Shared Sub AddValidatedCandidate(fs As FileStream, fileLen As Long, offset As Long, lengthLong As Long, candidates As List(Of EmbeddedJpegCandidate))
            If offset < 0 OrElse lengthLong < MinRawEmbeddedJpegBytes OrElse lengthLong > MaxRawEmbeddedJpegBytes Then Return
            If offset + lengthLong > fileLen Then Return
            Dim sig As Byte() = ReadStreamAt(fs, offset, 3)
            If sig Is Nothing OrElse sig.Length < 3 Then Return
            If sig(0) <> &HFF OrElse sig(1) <> &HD8 OrElse sig(2) <> &HFF Then Return

            Dim lenInt As Integer = CInt(lengthLong)
            For i As Integer = 0 To candidates.Count - 1
                If candidates(i).Offset = offset AndAlso candidates(i).Length = lenInt Then Return
            Next
            candidates.Add(New EmbeddedJpegCandidate() With {.Offset = offset, .Length = lenInt})
        End Sub

        ''' <summary>
        ''' Tiff・Ifd・Chain・ストリームについて文字列やデータを解析して構造化する。
        ''' </summary>
        Private Shared Sub ParseTiffIfdChainFromStream(fs As FileStream, tiffBase As Long, sectionEnd As Long, startRelOffset As Long, littleEndian As Boolean, depth As Integer, visited As HashSet(Of Long), candidates As List(Of EmbeddedJpegCandidate), ByRef outerOrient As Integer)
            If depth > 3 Then Return
            Dim relOff As Long = startRelOffset
            Dim ifdIdx As Integer = 0

            While relOff >= 8 AndAlso ifdIdx < 16
                Dim absPos As Long = tiffBase + relOff
                If absPos + 2 > sectionEnd Then Exit While
                If visited.Contains(absPos) Then Exit While
                visited.Add(absPos)

                Dim cntBuf As Byte() = ReadStreamAt(fs, absPos, 2)
                If cntBuf Is Nothing Then Exit While
                Dim entryCount As Integer = ReadTiffUInt16(cntBuf, 0, littleEndian)
                If entryCount <= 0 OrElse entryCount > 512 Then Exit While

                Dim entriesBytesLen As Integer = entryCount * 12
                If absPos + 2 + entriesBytesLen > sectionEnd Then Exit While
                Dim entriesBuf As Byte() = ReadStreamAt(fs, absPos + 2, entriesBytesLen)
                If entriesBuf Is Nothing Then Exit While

                Dim jpegOffset As Long = -1
                Dim jpegLen As Long = 0
                Dim compression As Long = 0
                Dim stripOffset As Long = -1
                Dim stripLen As Long = 0
                Dim stripCount As Long = 0
                Dim subIfdOffsets As New List(Of Long)()

                For i As Integer = 0 To entryCount - 1
                    Dim p As Integer = i * 12
                    Dim tag As Integer = ReadTiffUInt16(entriesBuf, p, littleEndian)
                    Dim fieldType As Integer = ReadTiffUInt16(entriesBuf, p + 2, littleEndian)
                    Dim countVal As Long = ReadTiffUInt32AsLong(entriesBuf, p + 4, littleEndian)

                    Select Case tag
                        Case &H112 ' Orientation
                            If depth = 0 AndAlso ifdIdx = 0 AndAlso outerOrient = 1 Then
                                Dim orient As Long = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                                If orient >= 1 AndAlso orient <= 8 Then outerOrient = CInt(orient)
                            End If
                        Case &H103 ' Compression
                            compression = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                        Case &H201 ' JPEGInterchangeFormat
                            jpegOffset = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                        Case &H202 ' JPEGInterchangeFormatLength
                            jpegLen = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                        Case &H111 ' StripOffsets
                            stripCount = countVal
                            If countVal = 1 Then
                                stripOffset = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                            End If
                        Case &H117 ' StripByteCounts
                            If countVal = 1 Then
                                stripLen = ReadTiffSingleIntValue(entriesBuf, p, fieldType, littleEndian)
                            End If
                        Case &H2E ' Panasonic RW2 JpgFromRaw
                            If countVal >= MinRawEmbeddedJpegBytes AndAlso countVal <= MaxRawEmbeddedJpegBytes Then
                                Dim rw2Off As Long = ReadTiffUInt32AsLong(entriesBuf, p + 8, littleEndian)
                                AddValidatedCandidate(fs, sectionEnd, tiffBase + rw2Off, countVal, candidates)
                            End If
                        Case &H14A ' SubIFDs
                            If countVal = 1 Then
                                Dim subOff As Long = ReadTiffUInt32AsLong(entriesBuf, p + 8, littleEndian)
                                If subOff >= 8 Then subIfdOffsets.Add(subOff)
                            ElseIf countVal > 1 AndAlso countVal <= 8 Then
                                Dim arrRel As Long = ReadTiffUInt32AsLong(entriesBuf, p + 8, littleEndian)
                                Dim arrBuf As Byte() = ReadStreamAt(fs, tiffBase + arrRel, CInt(countVal) * 4)
                                If arrBuf IsNot Nothing Then
                                    For sIdx As Integer = 0 To CInt(countVal) - 1
                                        Dim subOff As Long = ReadTiffUInt32AsLong(arrBuf, sIdx * 4, littleEndian)
                                        If subOff >= 8 Then subIfdOffsets.Add(subOff)
                                    Next
                                End If
                            End If
                    End Select
                Next

                If jpegOffset >= 0 AndAlso jpegLen >= MinRawEmbeddedJpegBytes Then
                    AddValidatedCandidate(fs, sectionEnd, tiffBase + jpegOffset, jpegLen, candidates)
                End If
                If (compression = 6 OrElse compression = 7) AndAlso stripCount = 1 AndAlso stripOffset >= 0 AndAlso stripLen >= MinRawEmbeddedJpegBytes Then
                    AddValidatedCandidate(fs, sectionEnd, tiffBase + stripOffset, stripLen, candidates)
                End If

                For Each subOff In subIfdOffsets
                    ParseTiffIfdChainFromStream(fs, tiffBase, sectionEnd, subOff, littleEndian, depth + 1, visited, candidates, outerOrient)
                Next

                Dim nextBuf As Byte() = ReadStreamAt(fs, absPos + 2 + entriesBytesLen, 4)
                If nextBuf Is Nothing Then Exit While
                relOff = ReadTiffUInt32AsLong(nextBuf, 0, littleEndian)
                ifdIdx += 1
            End While
        End Sub

        ''' <summary>
        ''' Iso・Bmff・Boxesについてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Private Shared Sub ScanIsoBmffBoxes(fs As FileStream, startPos As Long, endPos As Long, depth As Integer, candidates As List(Of EmbeddedJpegCandidate), ByRef outerOrient As Integer)
            If depth > 6 Then Return
            Dim pos As Long = startPos
            Dim guard As Integer = 0

            While pos + 8 <= endPos AndAlso guard < 128
                guard += 1
                Dim hdr As Byte() = ReadStreamAt(fs, pos, 8)
                If hdr Is Nothing Then Exit While

                Dim boxSize As Long = ReadUInt32BEAsLong(hdr, 0)
                Dim boxType As String = System.Text.Encoding.ASCII.GetString(hdr, 4, 4)
                Dim headerSize As Long = 8

                If boxSize = 1 Then
                    If pos + 16 > endPos Then Exit While
                    Dim extHdr As Byte() = ReadStreamAt(fs, pos + 8, 8)
                    If extHdr Is Nothing Then Exit While
                    boxSize = ReadInt64BE(extHdr, 0)
                    headerSize = 16
                ElseIf boxSize = 0 Then
                    boxSize = endPos - pos
                End If

                If boxSize < headerSize OrElse pos + boxSize > endPos Then Exit While

                Dim payloadStart As Long = pos + headerSize
                Dim boxEnd As Long = pos + boxSize
                Dim payloadLen As Long = boxEnd - payloadStart

                If String.Equals(boxType, "moov", StringComparison.Ordinal) OrElse
                   String.Equals(boxType, "trak", StringComparison.Ordinal) OrElse
                   String.Equals(boxType, "mdia", StringComparison.Ordinal) Then
                    ScanIsoBmffBoxes(fs, payloadStart, boxEnd, depth + 1, candidates, outerOrient)

                ElseIf String.Equals(boxType, "uuid", StringComparison.Ordinal) AndAlso payloadLen > 24 Then
                    ' Canon CR3 uuid ボックス内（16バイト UUID の後ろに子ボックスまたは PRVW プレビューが格納される）
                    Dim uuidStart As Long = payloadStart + 16
                    Dim probeLen As Integer = CInt(Math.Min(64L, boxEnd - uuidStart))
                    Dim probe As Byte() = ReadStreamAt(fs, uuidStart, probeLen)
                    If probe IsNot Nothing Then
                        Dim prvwPos As Integer = FindAsciiTag(probe, "PRVW")
                        If prvwPos >= 4 AndAlso prvwPos + 4 <= probe.Length Then
                            Dim prvwStart As Long = uuidStart + prvwPos - 4
                            ScanIsoBmffBoxes(fs, prvwStart, boxEnd, depth + 1, candidates, outerOrient)
                        Else
                            ScanIsoBmffBoxes(fs, uuidStart, boxEnd, depth + 1, candidates, outerOrient)
                        End If
                    End If

                ElseIf String.Equals(boxType, "PRVW", StringComparison.Ordinal) OrElse
                       String.Equals(boxType, "THMB", StringComparison.Ordinal) Then
                    ' PRVW / THMB ペイロード先頭付近にある JPEG SOI (FF D8 FF) を検出
                    Dim probeLen As Integer = CInt(Math.Min(64L, payloadLen))
                    Dim probe As Byte() = ReadStreamAt(fs, payloadStart, probeLen)
                    If probe IsNot Nothing Then
                        For idx As Integer = 0 To probe.Length - 3
                            If probe(idx) = &HFF AndAlso probe(idx + 1) = &HD8 AndAlso probe(idx + 2) = &HFF Then
                                AddValidatedCandidate(fs, endPos, payloadStart + idx, payloadLen - idx, candidates)
                                Exit For
                            End If
                        Next
                    End If

                ElseIf String.Equals(boxType, "CMT1", StringComparison.Ordinal) AndAlso outerOrient = 1 AndAlso payloadLen >= 16 Then
                    ' Canon CR3 IFD0 (TIFF 形式) から Orientation を取得
                    Dim cmtHead As Byte() = ReadStreamAt(fs, payloadStart, 8)
                    If cmtHead IsNot Nothing Then
                        Dim le As Boolean = (cmtHead(0) = &H49 AndAlso cmtHead(1) = &H49)
                        Dim be As Boolean = (cmtHead(0) = &H4D AndAlso cmtHead(1) = &H4D)
                        If le OrElse be Then
                            Dim ifd0 As Long = If(le, ReadUInt32LEAsLong(cmtHead, 4), ReadUInt32BEAsLong(cmtHead, 4))
                            Dim visited As New HashSet(Of Long)()
                            Dim dummy As New List(Of EmbeddedJpegCandidate)()
                            ParseTiffIfdChainFromStream(fs, payloadStart, boxEnd, ifd0, le, 0, visited, dummy, outerOrient)
                        End If
                    End If
                End If

                pos = boxEnd
            End While
        End Sub

        ''' <summary>
        ''' Ascii・Tagが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindAsciiTag(buf As Byte(), tag As String) As Integer
            If buf Is Nothing OrElse String.IsNullOrEmpty(tag) OrElse buf.Length < tag.Length Then Return -1
            Dim tb As Byte() = System.Text.Encoding.ASCII.GetBytes(tag)
            For i As Integer = 0 To buf.Length - tb.Length
                Dim matched As Boolean = True
                For j As Integer = 0 To tb.Length - 1
                    If buf(i + j) <> tb(j) Then
                        matched = False
                        Exit For
                    End If
                Next
                If matched Then Return i
            Next
            Return -1
        End Function

        ''' <summary>
        ''' Embedded・Jpegs・Prefixについてフォルダやデータを走査・スキャンする。
        ''' </summary>
        Private Shared Sub ScanForEmbeddedJpegsInPrefix(fs As FileStream, fileLen As Long, maxScanBytes As Integer, candidates As List(Of EmbeddedJpegCandidate))
            Dim toRead As Integer = CInt(Math.Min(CLng(maxScanBytes), fileLen))
            If toRead < MinRawEmbeddedJpegBytes Then Return
            Dim buf As Byte() = ReadStreamAt(fs, 0, toRead)
            If buf Is Nothing Then Return

            Dim i As Integer = 0
            While i < buf.Length - 4
                If buf(i) = &HFF AndAlso buf(i + 1) = &HD8 AndAlso buf(i + 2) = &HFF Then
                    Dim nextMarker As Byte = buf(i + 3)
                    If nextMarker = &HE0 OrElse nextMarker = &HE1 OrElse nextMarker = &HDB OrElse nextMarker = &HC0 OrElse nextMarker = &HC4 Then
                        Dim jpegEnd As Integer = FindCompleteJpegEnd(buf, i)
                        If jpegEnd > i Then
                            Dim len As Integer = jpegEnd - i
                            If len >= MinRawEmbeddedJpegBytes AndAlso len <= MaxRawEmbeddedJpegBytes Then
                                candidates.Add(New EmbeddedJpegCandidate() With {.Offset = CLng(i), .Length = len})
                                i = jpegEnd
                                Continue While
                            End If
                        End If
                    End If
                End If
                i += 1
            End While
        End Sub

        ''' <summary>
        ''' Complete・Jpeg・Endが条件に一致する項目を検索して取得する。
        ''' </summary>
        Private Shared Function FindCompleteJpegEnd(buf As Byte(), startIdx As Integer) As Integer
            Dim pos As Integer = startIdx + 2
            Dim sawSos As Boolean = False

            While pos + 1 < buf.Length
                If Not sawSos Then
                    If buf(pos) <> &HFF Then Return -1
                    While pos < buf.Length AndAlso buf(pos) = &HFF
                        pos += 1
                    End While
                    If pos >= buf.Length Then Return -1
                    Dim marker As Byte = buf(pos)
                    pos += 1
                    If marker = &HD9 Then Return pos
                    If marker = &H0 OrElse marker = &H1 OrElse (marker >= &HD0 AndAlso marker <= &HD8) Then Continue While
                    If pos + 2 > buf.Length Then Return -1
                    Dim segLen As Integer = ReadUInt16BE(buf, pos)
                    If segLen < 2 OrElse pos + segLen > buf.Length Then Return -1
                    pos += segLen
                    If marker = &HDA Then
                        sawSos = True
                    End If
                Else
                    If buf(pos) = &HFF Then
                        Dim nextB As Byte = buf(pos + 1)
                        If nextB = &HD9 Then
                            Return pos + 2
                        ElseIf nextB = &H0 OrElse (nextB >= &HD0 AndAlso nextB <= &HD7) Then
                            pos += 1
                        End If
                    End If
                    pos += 1
                End If
            End While
            Return -1
        End Function

        ''' <summary>
        ''' ストリームについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadStreamAt(fs As FileStream, offset As Long, count As Integer) As Byte()
            If offset < 0 OrElse count <= 0 OrElse offset + count > fs.Length Then Return Nothing
            fs.Seek(offset, SeekOrigin.Begin)
            Dim buf(count - 1) As Byte
            Dim totalRead As Integer = 0
            While totalRead < count
                Dim n As Integer = fs.Read(buf, totalRead, count - totalRead)
                If n <= 0 Then Return Nothing
                totalRead += n
            End While
            Return buf
        End Function

        ''' <summary>
        ''' U・整数・32・LE・Asについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadUInt32LEAsLong(buf As Byte(), offset As Integer) As Long
            Return CLng(buf(offset)) Or (CLng(buf(offset + 1)) << 8) Or (CLng(buf(offset + 2)) << 16) Or (CLng(buf(offset + 3)) << 24)
        End Function

        ''' <summary>
        ''' U・整数・32・BE・Asについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadUInt32BEAsLong(buf As Byte(), offset As Integer) As Long
            Return (CLng(buf(offset)) << 24) Or (CLng(buf(offset + 1)) << 16) Or (CLng(buf(offset + 2)) << 8) Or CLng(buf(offset + 3))
        End Function

        ''' <summary>
        ''' 整数・64・BEについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadInt64BE(buf As Byte(), offset As Integer) As Long
            Dim hi As Long = ReadUInt32BEAsLong(buf, offset)
            Dim lo As Long = ReadUInt32BEAsLong(buf, offset + 4)
            Return (hi << 32) Or lo
        End Function

        ''' <summary>
        ''' Tiff・U・整数・32・Asについてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadTiffUInt32AsLong(buf As Byte(), offset As Integer, littleEndian As Boolean) As Long
            Return If(littleEndian, ReadUInt32LEAsLong(buf, offset), ReadUInt32BEAsLong(buf, offset))
        End Function

        ''' <summary>
        ''' Tiff・単体・整数・値についてデータを読み取る。
        ''' </summary>
        Private Shared Function ReadTiffSingleIntValue(entriesBuf As Byte(), entryPos As Integer, fieldType As Integer, littleEndian As Boolean) As Long
            If fieldType = 3 Then ' SHORT
                Return CLng(ReadTiffUInt16(entriesBuf, entryPos + 8, littleEndian))
            ElseIf fieldType = 4 Then ' LONG
                Return ReadTiffUInt32AsLong(entriesBuf, entryPos + 8, littleEndian)
            End If
            Return ReadTiffUInt32AsLong(entriesBuf, entryPos + 8, littleEndian)
        End Function

        ''' <summary>
        ''' EXIF情報・Outer・回転向きについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyExifOrOuterOrientation(img As Image, outerOrientation As Integer)
            Dim innerOrient As Integer = GetExifOrientationValue(img)
            If innerOrient >= 2 AndAlso innerOrient <= 8 Then
                ApplyOrientationValue(img, innerOrient)
                Return
            End If
            If outerOrientation >= 2 AndAlso outerOrientation <= 8 Then
                If (outerOrientation >= 5 AndAlso outerOrientation <= 8 AndAlso img.Width >= img.Height) OrElse
                   (outerOrientation >= 2 AndAlso outerOrientation <= 4) Then
                    ApplyOrientationValue(img, outerOrientation)
                End If
            End If
        End Sub

        ''' <summary>
        ''' EXIF情報・回転向き・値について対象の値または情報を取得する。
        ''' </summary>
        Private Shared Function GetExifOrientationValue(img As Image) As Integer
            Const OrientationTagId As Integer = &H112
            Try
                If img Is Nothing OrElse img.PropertyIdList Is Nothing Then Return 1
                If Array.IndexOf(img.PropertyIdList, OrientationTagId) < 0 Then Return 1
                Dim prop As PropertyItem = img.GetPropertyItem(OrientationTagId)
                If prop Is Nothing OrElse prop.Value Is Nothing OrElse prop.Value.Length < 2 Then Return 1
                Dim orientation As Integer = CInt(BitConverter.ToUInt16(prop.Value, 0))
                If orientation >= 1 AndAlso orientation <= 8 Then Return orientation
            Catch
            End Try
            Return 1
        End Function

        ''' <summary>
        ''' EXIF情報・回転向きについて設定や変更内容を反映・適用する。
        ''' </summary>
        Private Shared Sub ApplyExifOrientation(img As Image)
            Dim orientation As Integer = GetExifOrientationValue(img)
            If orientation >= 2 AndAlso orientation <= 8 Then
                ApplyOrientationValue(img, orientation)
            End If
        End Sub

        ''' <summary>
        ''' ファイル・サイズについて表示用・出力用の書式へ整形する。
        ''' </summary>
        Public Shared Function FormatFileSize(bytes As Long) As String
            If bytes >= 1048576L Then
                Return (CDbl(bytes) / 1048576.0).ToString("0.0") & " MB"
            ElseIf bytes >= 1024L Then
                Return (CDbl(bytes) / 1024.0).ToString("0") & " KB"
            End If
            Return bytes.ToString() & " B"
        End Function

        ''' <summary>
        ''' Natural・Pathsについて対象同士の差分を比較する。
        ''' </summary>
        Private Shared Function CompareNaturalPaths(a As String, b As String) As Integer
            Return ImportSortService.NaturalCompareStrings(a, b)
        End Function

    End Class

End Namespace
