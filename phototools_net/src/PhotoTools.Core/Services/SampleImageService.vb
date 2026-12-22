Option Strict On
Option Explicit On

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

    Public Class SampleImageCollection
        Public Property SourceLabel As String = ""
        Public Property SourceDirectory As String = ""
        Public Property ImagePaths As List(Of String) = New List(Of String)()
        Public Property RawFileCount As Integer = 0
    End Class

    Public Class SampleImageLoadResult
        Implements IDisposable

        Public Property Bitmap As Bitmap
        Public Property OriginalWidth As Integer
        Public Property OriginalHeight As Integer
        Public Property FileSizeBytes As Long

        Public Sub Dispose() Implements IDisposable.Dispose
            If Bitmap IsNot Nothing Then
                Bitmap.Dispose()
                Bitmap = Nothing
            End If
        End Sub
    End Class

    Public Class DualSampleSourceCollection
        Public Property DevCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "現像後"}
        Public Property ImportCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "取込元"}
        Public Property FallbackCollection As SampleImageCollection = New SampleImageCollection() With {.SourceLabel = "対象フォルダ"}
        Public Property DevExists As Boolean = False
        Public Property ImportExists As Boolean = False
        Public Property DefaultSourceKey As String = "Dev"

        Public Function GetCollectionByKey(sourceKey As String) As SampleImageCollection
            If String.Equals(sourceKey, "Import", StringComparison.OrdinalIgnoreCase) Then
                Return ImportCollection
            ElseIf String.Equals(sourceKey, "Fallback", StringComparison.OrdinalIgnoreCase) Then
                Return FallbackCollection
            End If
            Return DevCollection
        End Function
    End Class

    Public NotInheritable Class SampleImageService

        Private Shared ReadOnly PreviewExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff"
        }

        Private Shared ReadOnly RawExtensions As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            ".cr3", ".cr2", ".crw", ".arw", ".nef", ".nrw", ".dng", ".raf", ".orf", ".rw2", ".pef", ".srw"
        }

        Private Sub New()
        End Sub

        ''' <summary>
        ''' 現像後・取込元の両フォルダを同時にスキャンし、切替表示可能なコレクションを返す。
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
                Dim devImgs As List(Of String) = CollectImagesInDirectory(devDir, devRaw)
                res.DevCollection = New SampleImageCollection() With {
                    .SourceLabel = "現像後",
                    .SourceDirectory = devDir,
                    .ImagePaths = devImgs,
                    .RawFileCount = devRaw
                }
            End If

            If Not String.IsNullOrWhiteSpace(impDir) AndAlso Directory.Exists(impDir) AndAlso
               Not String.Equals(impDir, devDir, StringComparison.OrdinalIgnoreCase) Then
                res.ImportExists = True
                Dim impRaw As Integer = 0
                Dim impImgs As List(Of String) = CollectImagesInDirectory(impDir, impRaw)
                res.ImportCollection = New SampleImageCollection() With {
                    .SourceLabel = "取込元",
                    .SourceDirectory = impDir,
                    .ImagePaths = impImgs,
                    .RawFileCount = impRaw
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
                Dim fbImgs As List(Of String) = CollectImagesInDirectory(extraDir, fbRaw)
                res.FallbackCollection = New SampleImageCollection() With {
                    .SourceLabel = "対象フォルダ",
                    .SourceDirectory = extraDir,
                    .ImagePaths = fbImgs,
                    .RawFileCount = fbRaw
                }
            End If

            ' 既定表示ソース: 現像後優先 → 取込元 → 対象フォルダ
            If res.DevCollection.ImagePaths.Count > 0 Then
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

        Private Shared Function CollectImagesInDirectory(dirPath As String, ByRef rawCount As Integer) As List(Of String)
            rawCount = 0
            Dim result As New List(Of String)()
            If String.IsNullOrWhiteSpace(dirPath) OrElse Not Directory.Exists(dirPath) Then Return result

            Try
                ScanSingleDir(dirPath, result, rawCount)
                If result.Count = 0 Then
                    For Each subDir In Directory.EnumerateDirectories(dirPath)
                        Try
                            Dim di As New DirectoryInfo(subDir)
                            If (di.Attributes And FileAttributes.Hidden) = FileAttributes.Hidden Then Continue For
                            If (di.Attributes And FileAttributes.System) = FileAttributes.System Then Continue For
                            ScanSingleDir(subDir, result, rawCount)
                        Catch
                            ' アクセス不可サブフォルダは無視
                        End Try
                    Next
                End If
            Catch
                ' ディレクトリ列挙失敗時は空返却
            End Try

            If result.Count > 1 Then
                result.Sort(AddressOf CompareNaturalPaths)
            End If
            Return result
        End Function

        Private Shared Sub ScanSingleDir(dirPath As String, previewList As List(Of String), ByRef rawCount As Integer)
            For Each f In Directory.EnumerateFiles(dirPath)
                Dim ext As String = Path.GetExtension(f)
                If String.IsNullOrEmpty(ext) Then Continue For
                If PreviewExtensions.Contains(ext) Then
                    previewList.Add(f)
                ElseIf RawExtensions.Contains(ext) Then
                    rawCount += 1
                End If
            Next
        End Sub

        ''' <summary>
        ''' ファイルをロックせずメモリ経由で画像を読み込み、EXIF Orientation を補正した縮小 Bitmap を返す。
        ''' </summary>
        Public Shared Function LoadOrientedPreviewBitmap(filePath As String, Optional maxEdgePx As Integer = 900, Optional fastMode As Boolean = False) As SampleImageLoadResult
            If String.IsNullOrWhiteSpace(filePath) OrElse Not File.Exists(filePath) Then Return Nothing

            Dim ext As String = Path.GetExtension(filePath)
            If Not String.IsNullOrEmpty(ext) AndAlso RawExtensions.Contains(ext) Then
                Dim shellBmp As Bitmap = TryLoadShellThumbnailBitmap(filePath, Math.Max(256, maxEdgePx), cacheOnly:=False)
                If shellBmp Is Nothing Then Return Nothing
                Return New SampleImageLoadResult() With {
                    .Bitmap = shellBmp,
                    .OriginalWidth = shellBmp.Width,
                    .OriginalHeight = shellBmp.Height,
                    .FileSizeBytes = 0
                }
            End If

            Dim bytes As Byte() = ReadAllBytesNonLocking(filePath)
            If bytes Is Nothing OrElse bytes.Length = 0 Then Return Nothing
            Using ms As New MemoryStream(bytes)
                Using src As Image = Image.FromStream(ms, False, False)
                    ApplyExifOrientation(src)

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
                        .FileSizeBytes = bytes.LongLength
                    }
                End Using
            End Using
        End Function

        <StructLayout(LayoutKind.Sequential)>
        Private Structure NativeSize
            Public Width As Integer
            Public Height As Integer
        End Structure

        <ComImport(), Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
        Private Interface IShellItemImageFactory
            <PreserveSig()>
            Function GetImage(size As NativeSize, flags As Integer, <Out()> ByRef phbm As IntPtr) As Integer
        End Interface

        <DllImport("shell32.dll", CharSet:=CharSet.Unicode, PreserveSig:=True)>
        Private Shared Function SHCreateItemFromParsingName(pszPath As String, pbc As IntPtr, ByRef riid As Guid, <Out()> ByRef ppv As IShellItemImageFactory) As Integer
        End Function

        <DllImport("gdi32.dll")>
        Private Shared Function DeleteObject(hObject As IntPtr) As Boolean
        End Function

        Private Shared ReadOnly ShellItemImageFactoryGuid As New Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")
        Private Const SiigbfBiggerSizeOk As Integer = &H1
        Private Const SiigbfInCacheOnly As Integer = &H8
        Private Const SiigbfThumbnailOnly As Integer = &H10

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
                ' RAW専用ショットはシェルサムネイル取得（RAWコーデック導入環境対応）のみ試み、GDI+フォールバックしない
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
        ''' 1) Windows Explorer キャッシュ (非ロック・0.5ms) -> 2) JPEG EXIF 埋込サムネイル (非ロック・1〜2ms) -> 3) 高速 GDI+ フォールバック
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

        Private Shared Function ReadUInt16BE(buf As Byte(), offset As Integer) As Integer
            Return (CInt(buf(offset)) << 8) Or CInt(buf(offset + 1))
        End Function

        Private Shared Function ReadUInt16LE(buf As Byte(), offset As Integer) As Integer
            Return CInt(buf(offset)) Or (CInt(buf(offset + 1)) << 8)
        End Function

        Private Shared Function ReadInt32BE(buf As Byte(), offset As Integer) As Integer
            Return (CInt(buf(offset)) << 24) Or (CInt(buf(offset + 1)) << 16) Or (CInt(buf(offset + 2)) << 8) Or CInt(buf(offset + 3))
        End Function

        Private Shared Function ReadInt32LE(buf As Byte(), offset As Integer) As Integer
            Return CInt(buf(offset)) Or (CInt(buf(offset + 1)) << 8) Or (CInt(buf(offset + 2)) << 16) Or (CInt(buf(offset + 3)) << 24)
        End Function

        Private Shared Function ReadTiffUInt16(buf As Byte(), offset As Integer, littleEndian As Boolean) As Integer
            Return If(littleEndian, ReadUInt16LE(buf, offset), ReadUInt16BE(buf, offset))
        End Function

        Private Shared Function ReadTiffInt32(buf As Byte(), offset As Integer, littleEndian As Boolean) As Integer
            Return If(littleEndian, ReadInt32LE(buf, offset), ReadInt32BE(buf, offset))
        End Function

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

        Private Shared Sub ApplyExifOrientation(img As Image)
            Const OrientationTagId As Integer = &H112
            Try
                If img Is Nothing OrElse img.PropertyIdList Is Nothing Then Return
                If Array.IndexOf(img.PropertyIdList, OrientationTagId) < 0 Then Return
                Dim prop As PropertyItem = img.GetPropertyItem(OrientationTagId)
                If prop Is Nothing OrElse prop.Value Is Nothing OrElse prop.Value.Length < 2 Then Return
                Dim orientation As UShort = BitConverter.ToUInt16(prop.Value, 0)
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
            Catch
                ' EXIF 読取失敗時はそのまま表示
            End Try
        End Sub

        Public Shared Function FormatFileSize(bytes As Long) As String
            If bytes >= 1048576L Then
                Return (CDbl(bytes) / 1048576.0).ToString("0.0") & " MB"
            ElseIf bytes >= 1024L Then
                Return (CDbl(bytes) / 1024.0).ToString("0") & " KB"
            End If
            Return bytes.ToString() & " B"
        End Function

        Private Shared Function CompareNaturalPaths(a As String, b As String) As Integer
            Return ImportSortService.NaturalCompareStrings(a, b)
        End Function

    End Class

End Namespace
