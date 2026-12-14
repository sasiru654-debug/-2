#requires -Version 5.1
# ==============================================================================
# SampleImageHelper.ps1 - PS版 サンプル画像取得・非ロックEXIF補正読込・拡大ビューア (UTF-8 BOM / CRLF)
# ==============================================================================

$script:SamplePreviewExts = @(".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff")
$script:SampleRawExts     = @(".cr3", ".cr2", ".crw", ".arw", ".nef", ".nrw", ".dng", ".raf", ".orf", ".rw2", ".pef", ".srw")

function Get-NaturalSortKey {
    param([string]$Text)
    if ([string]::IsNullOrEmpty($Text)) { return "" }
    return [System.Text.RegularExpressions.Regex]::Replace($Text, '\d+', {
        param($m)
        $m.Value.PadLeft(12, '0')
    })
}

function Get-SampleImagesInDirectory {
    param([string]$DirPath)
    $result = @{
        Images   = New-Object System.Collections.Generic.List[string]
        RawCount = 0
    }
    if ([string]::IsNullOrWhiteSpace($DirPath) -or -not (Test-Path -LiteralPath $DirPath -PathType Container)) {
        return $result
    }

    $scanOne = {
        param([string]$d)
        try {
            $files = [System.IO.Directory]::EnumerateFiles($d)
            foreach ($f in $files) {
                $ext = [System.IO.Path]::GetExtension($f)
                if ([string]::IsNullOrEmpty($ext)) { continue }
                $low = $ext.ToLowerInvariant()
                if ($script:SamplePreviewExts -contains $low) {
                    [void]$result.Images.Add($f)
                } elseif ($script:SampleRawExts -contains $low) {
                    $result.RawCount++
                }
            }
        } catch {}
    }

    & $scanOne $DirPath

    if ($result.Images.Count -eq 0) {
        try {
            foreach ($sub in [System.IO.Directory]::EnumerateDirectories($DirPath)) {
                try {
                    $di = New-Object System.IO.DirectoryInfo($sub)
                    if (($di.Attributes -band [System.IO.FileAttributes]::Hidden) -ne 0) { continue }
                    if (($di.Attributes -band [System.IO.FileAttributes]::System) -ne 0) { continue }
                    & $scanOne $sub
                } catch {}
            }
        } catch {}
    }

    if ($result.Images.Count -gt 1) {
        $sorted = @($result.Images | Sort-Object { Get-NaturalSortKey ([System.IO.Path]::GetFileName($_)) })
        $result.Images = New-Object System.Collections.Generic.List[string]
        foreach ($p in $sorted) { [void]$result.Images.Add([string]$p) }
    }
    return $result
}

function Resolve-SampleImageDualSources {
    param(
        $PairedObj,
        [string]$FallbackFolder = ""
    )
    $devDir = ""
    $impDir = ""
    $fbDir  = ""

    if ($null -ne $PairedObj) {
        if (-not [string]::IsNullOrWhiteSpace([string]$PairedObj.DevFolder)) {
            $devDir = ([string]$PairedObj.DevFolder).Trim().Trim('"').TrimEnd('\')
        }
        if (-not [string]::IsNullOrWhiteSpace([string]$PairedObj.ImportFolder)) {
            $impDir = ([string]$PairedObj.ImportFolder).Trim().Trim('"').TrimEnd('\')
        }
        if (-not [string]::IsNullOrWhiteSpace([string]$PairedObj.Target)) {
            $fbDir = ([string]$PairedObj.Target).Trim().Trim('"').TrimEnd('\')
        }
    }
    if ([string]::IsNullOrWhiteSpace($fbDir) -and -not [string]::IsNullOrWhiteSpace($FallbackFolder)) {
        $fbDir = $FallbackFolder.Trim().Trim('"').TrimEnd('\')
    }

    $devExists = (-not [string]::IsNullOrWhiteSpace($devDir)) -and (Test-Path -LiteralPath $devDir -PathType Container)
    $impExists = (-not [string]::IsNullOrWhiteSpace($impDir)) -and (Test-Path -LiteralPath $impDir -PathType Container)
    $sameDevImp = $devExists -and $impExists -and [string]::Equals($devDir, $impDir, [System.StringComparison]::OrdinalIgnoreCase)

    $devCol = @{
        SourceLabel     = "現像後"
        SourceDirectory = if ($devExists) { $devDir } else { "" }
        ImagePaths      = @()
        RawFileCount    = 0
    }
    if ($devExists) {
        $scanDev = Get-SampleImagesInDirectory -DirPath $devDir
        $devCol.ImagePaths   = @($scanDev.Images.ToArray())
        $devCol.RawFileCount = [int]$scanDev.RawCount
    }

    $impCol = @{
        SourceLabel     = "取込元"
        SourceDirectory = if ($impExists -and -not $sameDevImp) { $impDir } else { "" }
        ImagePaths      = @()
        RawFileCount    = 0
    }
    if ($impExists -and -not $sameDevImp) {
        $scanImp = Get-SampleImagesInDirectory -DirPath $impDir
        $impCol.ImagePaths   = @($scanImp.Images.ToArray())
        $impCol.RawFileCount = [int]$scanImp.RawCount
    }

    $fbCol = @{
        SourceLabel     = "対象フォルダ"
        SourceDirectory = ""
        ImagePaths      = @()
        RawFileCount    = 0
    }
    $fbExists = (-not [string]::IsNullOrWhiteSpace($fbDir)) -and (Test-Path -LiteralPath $fbDir -PathType Container)
    if ($fbExists) {
        $isDup = ($devExists -and [string]::Equals($fbDir, $devDir, [System.StringComparison]::OrdinalIgnoreCase)) -or
                 ($impExists -and [string]::Equals($fbDir, $impDir, [System.StringComparison]::OrdinalIgnoreCase))
        if (-not $isDup) {
            $scanFb = Get-SampleImagesInDirectory -DirPath $fbDir
            $fbCol.SourceDirectory = $fbDir
            $fbCol.ImagePaths      = @($scanFb.Images.ToArray())
            $fbCol.RawFileCount    = [int]$scanFb.RawCount
        }
    }

    $defaultKey = "Fallback"
    if ($devCol.ImagePaths.Count -gt 0) {
        $defaultKey = "Dev"
    } elseif ($impCol.ImagePaths.Count -gt 0) {
        $defaultKey = "Import"
    } elseif ($fbCol.ImagePaths.Count -gt 0) {
        $defaultKey = "Fallback"
    } elseif ($devExists -and ($devCol.RawFileCount -ge $impCol.RawFileCount -or -not ($impExists -and -not $sameDevImp))) {
        $defaultKey = "Dev"
    } elseif ($impExists -and -not $sameDevImp) {
        $defaultKey = "Import"
    }

    return @{
        DevCollection      = $devCol
        ImportCollection   = $impCol
        FallbackCollection = $fbCol
        DevExists          = $devExists
        ImportExists       = ($impExists -and -not $sameDevImp)
        DefaultSourceKey   = $defaultKey
    }
}

function Get-SampleDualCollectionByKey {
    param(
        $DualSources,
        [string]$SourceKey
    )
    if ($null -eq $DualSources) {
        return @{ SourceLabel = ""; SourceDirectory = ""; ImagePaths = @(); RawFileCount = 0 }
    }
    switch ($SourceKey) {
        "Dev"    { return $DualSources.DevCollection }
        "Import" { return $DualSources.ImportCollection }
        default  {
            if ($null -ne $DualSources.FallbackCollection -and -not [string]::IsNullOrWhiteSpace([string]$DualSources.FallbackCollection.SourceDirectory)) {
                return $DualSources.FallbackCollection
            }
            if ($DualSources.DevExists) { return $DualSources.DevCollection }
            if ($DualSources.ImportExists) { return $DualSources.ImportCollection }
            return $DualSources.FallbackCollection
        }
    }
}

function Resolve-SampleImageCollection {
    param(
        $PairedObj,
        [string]$FallbackFolder = ""
    )
    $dual = Resolve-SampleImageDualSources -PairedObj $PairedObj -FallbackFolder $FallbackFolder
    $col = Get-SampleDualCollectionByKey -DualSources $dual -SourceKey $dual.DefaultSourceKey
    if ($null -eq $col) {
        return @{
            SourceLabel     = ""
            SourceDirectory = ""
            ImagePaths      = @()
            RawFileCount    = 0
        }
    }
    return $col
}

function Format-SampleFileSize {
    param([long]$Bytes)
    if ($Bytes -ge 1048576L) { return ("{0:0.0} MB" -f ($Bytes / 1048576.0)) }
    if ($Bytes -ge 1024L)    { return ("{0:0} KB" -f ($Bytes / 1024.0)) }
    return ("{0} B" -f $Bytes)
}

function Invoke-ApplyExifOrientation {
    param([System.Drawing.Image]$Img)
    if ($null -eq $Img) { return }
    try {
        if ($null -ne $Img.PropertyIdList -and ($Img.PropertyIdList -contains 0x0112)) {
            $prop = $Img.GetPropertyItem(0x0112)
            if ($null -ne $prop -and $null -ne $prop.Value -and $prop.Value.Length -ge 2) {
                $ori = [System.BitConverter]::ToUInt16($prop.Value, 0)
                switch ($ori) {
                    2 { $Img.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipX) }
                    3 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate180FlipNone) }
                    4 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate180FlipX) }
                    5 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate90FlipX) }
                    6 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate90FlipNone) }
                    7 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate270FlipX) }
                    8 { $Img.RotateFlip([System.Drawing.RotateFlipType]::Rotate270FlipNone) }
                }
            }
        }
    } catch {}
}

function Load-SamplePreviewBitmap {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [int]$MaxEdgePx = 900
    )
    if ([string]::IsNullOrWhiteSpace($FilePath) -or -not (Test-Path -LiteralPath $FilePath -PathType Leaf)) {
        return $null
    }

    $fi = New-Object System.IO.FileInfo($FilePath)
    $bytes = [System.IO.File]::ReadAllBytes($FilePath)
    $ms = New-Object System.IO.MemoryStream(, $bytes)
    $src = $null
    try {
        $src = [System.Drawing.Image]::FromStream($ms, $true, $true)
        Invoke-ApplyExifOrientation -Img $src

        $origW = [int]$src.Width
        $origH = [int]$src.Height
        $tw = $origW
        $th = $origH
        if ($MaxEdgePx -gt 0 -and ($origW -gt $MaxEdgePx -or $origH -gt $MaxEdgePx)) {
            $scale = [Math]::Min(([double]$MaxEdgePx / [double]$origW), ([double]$MaxEdgePx / [double]$origH))
            $tw = [Math]::Max(1, [int][Math]::Round($origW * $scale))
            $th = [Math]::Max(1, [int][Math]::Round($origH * $scale))
        }

        $bmp = New-Object System.Drawing.Bitmap($tw, $th, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        try {
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
            $g.InterpolationMode  = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.SmoothingMode      = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.PixelOffsetMode    = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.DrawImage($src, (New-Object System.Drawing.Rectangle(0, 0, $tw, $th)))
        } finally {
            $g.Dispose()
        }

        return @{
            Bitmap         = $bmp
            OriginalWidth  = $origW
            OriginalHeight = $origH
            FileSizeBytes  = [long]$fi.Length
        }
    } finally {
        if ($null -ne $src) { $src.Dispose() }
        $ms.Dispose()
    }
}

function Initialize-PhotoToolsFastThumbEngine {
    if (([System.Management.Automation.PSTypeName]'PhotoToolsFastThumbV1').Type) {
        return $true
    }
    $csCode = @'
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

public sealed class PhotoToolsThumbResult
{
    public int Index;
    public Bitmap Bitmap;
    public int OriginalWidth;
    public int OriginalHeight;
    public long FileSizeBytes;
}

public static class PhotoToolsFastThumbV1
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Width;
        public int Height;
    }

    [ComImport]
    [Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(
        string pszPath,
        IntPtr pbc,
        ref Guid riid,
        out IShellItemImageFactory ppv);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private static readonly Guid ShellFactoryGuid = new Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B");
    private const int SIIGBF_BIGGERSIZEOK = 0x1;
    private const int SIIGBF_INCACHEONLY = 0x8;
    private const int SIIGBF_THUMBNAILONLY = 0x10;

    private sealed class FastHeaderInfo
    {
        public int RawWidth;
        public int RawHeight;
        public int OrientedWidth;
        public int OrientedHeight;
        public int ExifOrientation = 1;
        public byte[] ExifThumbBytes;
    }

    public static PhotoToolsThumbResult CreateLetterboxedThumbnail(string filePath, int thumbWidth, int thumbHeight)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return null;
        int w = Math.Max(32, thumbWidth);
        int h = Math.Max(32, thumbHeight);

        FileInfo fi = new FileInfo(filePath);
        long fileSize = fi.Length;
        FastHeaderInfo hdr = ReadFastHeader(filePath);
        int origW = (hdr != null && hdr.OrientedWidth > 0) ? hdr.OrientedWidth : 0;
        int origH = (hdr != null && hdr.OrientedHeight > 0) ? hdr.OrientedHeight : 0;

        bool isLarge = (origW == 0 || origW > 480 || origH > 480);

        if (isLarge)
        {
            Bitmap shellBmp = TryLoadShellCachedThumbnail(filePath, Math.Max(w, h));
            if (shellBmp != null)
            {
                try
                {
                    Bitmap canvas = RenderLetterbox(shellBmp, w, h);
                    PhotoToolsThumbResult r1 = new PhotoToolsThumbResult();
                    r1.Bitmap = canvas;
                    r1.OriginalWidth = origW;
                    r1.OriginalHeight = origH;
                    r1.FileSizeBytes = fileSize;
                    return r1;
                }
                finally
                {
                    shellBmp.Dispose();
                }
            }
        }

        if (isLarge && hdr != null && hdr.ExifThumbBytes != null && hdr.ExifThumbBytes.Length > 128)
        {
            try
            {
                using (MemoryStream msT = new MemoryStream(hdr.ExifThumbBytes))
                using (Image tImg = Image.FromStream(msT, false, false))
                {
                    if (Math.Max(tImg.Width, tImg.Height) >= 80)
                    {
                        if (hdr.ExifOrientation >= 2 && hdr.ExifOrientation <= 8)
                        {
                            bool needRot = true;
                            if (hdr.RawWidth > 0 && hdr.RawHeight > 0 && hdr.RawWidth != hdr.RawHeight && tImg.Width != tImg.Height)
                            {
                                needRot = ((hdr.RawWidth > hdr.RawHeight) == (tImg.Width > tImg.Height));
                            }
                            if (needRot) ApplyOrientationValue(tImg, hdr.ExifOrientation);
                        }
                        Bitmap canvas = RenderLetterbox(tImg, w, h);
                        PhotoToolsThumbResult r2 = new PhotoToolsThumbResult();
                        r2.Bitmap = canvas;
                        r2.OriginalWidth = origW;
                        r2.OriginalHeight = origH;
                        r2.FileSizeBytes = fileSize;
                        return r2;
                    }
                }
            }
            catch { }
        }

        byte[] bytes = ReadAllBytesNonLocking(filePath);
        if (bytes == null || bytes.Length == 0) return null;
        using (MemoryStream ms = new MemoryStream(bytes))
        using (Image src = Image.FromStream(ms, false, false))
        {
            ApplyExifOrientationFromImage(src);
            origW = src.Width;
            origH = src.Height;
            if (origW <= 0 || origH <= 0) return null;
            Bitmap canvas = RenderLetterbox(src, w, h);
            PhotoToolsThumbResult r3 = new PhotoToolsThumbResult();
            r3.Bitmap = canvas;
            r3.OriginalWidth = origW;
            r3.OriginalHeight = origH;
            r3.FileSizeBytes = fileSize;
            return r3;
        }
    }

    private static byte[] ReadAllBytesNonLocking(string filePath)
    {
        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            int len = (int)Math.Min((long)int.MaxValue, fs.Length);
            byte[] buf = new byte[len];
            int offset = 0;
            while (offset < len)
            {
                int r = fs.Read(buf, offset, len - offset);
                if (r <= 0) break;
                offset += r;
            }
            if (offset == len) return buf;
            byte[] trimmed = new byte[offset];
            Buffer.BlockCopy(buf, 0, trimmed, 0, offset);
            return trimmed;
        }
    }

    private static Bitmap TryLoadShellCachedThumbnail(string filePath, int maxEdge)
    {
        IShellItemImageFactory factory = null;
        IntPtr hBmp = IntPtr.Zero;
        try
        {
            Guid iid = ShellFactoryGuid;
            int hr = SHCreateItemFromParsingName(filePath, IntPtr.Zero, ref iid, out factory);
            if (hr != 0 || factory == null) return null;

            int req = Math.Max(128, Math.Min(256, maxEdge));
            NativeSize sz = new NativeSize();
            sz.Width = req;
            sz.Height = req;
            int flags = SIIGBF_INCACHEONLY | SIIGBF_THUMBNAILONLY | SIIGBF_BIGGERSIZEOK;
            hr = factory.GetImage(sz, flags, out hBmp);
            if (hr != 0 || hBmp == IntPtr.Zero) return null;

            using (Bitmap tmp = Image.FromHbitmap(hBmp))
            {
                if (tmp.Width < 32 || tmp.Height < 32) return null;
                return new Bitmap(tmp);
            }
        }
        catch
        {
            return null;
        }
        finally
        {
            if (hBmp != IntPtr.Zero) { try { DeleteObject(hBmp); } catch { } }
            if (factory != null) { try { Marshal.ReleaseComObject(factory); } catch { } }
        }
    }

    private static Bitmap RenderLetterbox(Image src, int w, int h)
    {
        int sw = Math.Max(1, src.Width);
        int sh = Math.Max(1, src.Height);
        int innerW = Math.Max(1, w - 6);
        int innerH = Math.Max(1, h - 6);
        double scale = Math.Min((double)innerW / (double)sw, (double)innerH / (double)sh);
        int drawW = Math.Max(1, (int)Math.Round(sw * scale));
        int drawH = Math.Max(1, (int)Math.Round(sh * scale));
        int drawX = (w - drawW) / 2;
        int drawY = (h - drawH) / 2;

        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        using (Pen borderPen = new Pen(Color.FromArgb(71, 85, 105), 1f))
        {
            g.Clear(Color.FromArgb(30, 41, 59));
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.SmoothingMode = SmoothingMode.HighSpeed;
            g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            g.DrawImage(src, new Rectangle(drawX, drawY, drawW, drawH));
            g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
        }
        return bmp;
    }

    private static FastHeaderInfo ReadFastHeader(string filePath)
    {
        FastHeaderInfo info = new FastHeaderInfo();
        try
        {
            byte[] buf;
            int bytesRead;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                int toRead = (int)Math.Min(131072L, fs.Length);
                if (toRead < 10) return info;
                buf = new byte[toRead];
                bytesRead = fs.Read(buf, 0, toRead);
            }
            if (bytesRead < 10) return info;

            if (bytesRead >= 24 && buf[0] == 0x89 && buf[1] == 0x50 && buf[2] == 0x4E && buf[3] == 0x47)
            {
                int pw = ReadInt32BE(buf, 16);
                int ph = ReadInt32BE(buf, 20);
                if (pw > 0 && ph > 0) { info.RawWidth = pw; info.RawHeight = ph; info.OrientedWidth = pw; info.OrientedHeight = ph; }
                return info;
            }
            if (bytesRead >= 26 && buf[0] == 0x42 && buf[1] == 0x4D)
            {
                int bw = ReadInt32LE(buf, 18);
                int bh = Math.Abs(ReadInt32LE(buf, 22));
                if (bw > 0 && bh > 0) { info.RawWidth = bw; info.RawHeight = bh; info.OrientedWidth = bw; info.OrientedHeight = bh; }
                return info;
            }
            if (bytesRead >= 10 && buf[0] == 0x47 && buf[1] == 0x49 && buf[2] == 0x46)
            {
                int gw = ReadUInt16LE(buf, 6);
                int gh = ReadUInt16LE(buf, 8);
                if (gw > 0 && gh > 0) { info.RawWidth = gw; info.RawHeight = gh; info.OrientedWidth = gw; info.OrientedHeight = gh; }
                return info;
            }
            if (buf[0] == 0xFF && buf[1] == 0xD8)
            {
                int pos = 2;
                while (pos + 4 <= bytesRead)
                {
                    while (pos < bytesRead && buf[pos] != 0xFF) pos++;
                    while (pos < bytesRead && buf[pos] == 0xFF) pos++;
                    if (pos >= bytesRead) break;
                    byte marker = buf[pos++];
                    if (marker == 0xD9 || marker == 0xDA) break;
                    if (marker == 0x00 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD8)) continue;
                    if (pos + 2 > bytesRead) break;

                    int segLen = ReadUInt16BE(buf, pos);
                    if (segLen < 2) break;
                    int segData = pos + 2;
                    int segEnd = pos + segLen;

                    if (marker == 0xE1 && segData + 14 <= bytesRead && segEnd <= bytesRead)
                    {
                        if (buf[segData] == 0x45 && buf[segData + 1] == 0x78 &&
                            buf[segData + 2] == 0x69 && buf[segData + 3] == 0x66 &&
                            buf[segData + 4] == 0 && buf[segData + 5] == 0)
                        {
                            ParseExifApp1(buf, segData + 6, segEnd, info);
                        }
                    }
                    else if ((marker >= 0xC0 && marker <= 0xC3) || (marker >= 0xC9 && marker <= 0xCB))
                    {
                        if (segData + 5 <= bytesRead)
                        {
                            int jh = ReadUInt16BE(buf, segData + 1);
                            int jw = ReadUInt16BE(buf, segData + 3);
                            if (jw > 0 && jh > 0) { info.RawWidth = jw; info.RawHeight = jh; }
                        }
                    }

                    if (segEnd > bytesRead) break;
                    pos = segEnd;
                    if (info.RawWidth > 0 && info.ExifThumbBytes != null) break;
                }
                if (info.RawWidth > 0 && info.RawHeight > 0)
                {
                    if (info.ExifOrientation >= 5 && info.ExifOrientation <= 8)
                    {
                        info.OrientedWidth = info.RawHeight;
                        info.OrientedHeight = info.RawWidth;
                    }
                    else
                    {
                        info.OrientedWidth = info.RawWidth;
                        info.OrientedHeight = info.RawHeight;
                    }
                }
            }
        }
        catch { }
        return info;
    }

    private static void ParseExifApp1(byte[] buf, int tiffStart, int segEnd, FastHeaderInfo info)
    {
        if (tiffStart + 8 > segEnd) return;
        bool le;
        if (buf[tiffStart] == 0x49 && buf[tiffStart + 1] == 0x49) le = true;
        else if (buf[tiffStart] == 0x4D && buf[tiffStart + 1] == 0x4D) le = false;
        else return;

        int ifd0Rel = ReadTiffInt32(buf, tiffStart + 4, le);
        if (ifd0Rel < 8 || tiffStart + ifd0Rel + 2 > segEnd) return;
        int ifd0Pos = tiffStart + ifd0Rel;
        int cnt = ReadTiffUInt16(buf, ifd0Pos, le);
        int pos = ifd0Pos + 2;
        for (int i = 0; i < cnt; i++)
        {
            if (pos + 12 > segEnd) break;
            int tag = ReadTiffUInt16(buf, pos, le);
            if (tag == 0x0112)
            {
                int o = ReadTiffUInt16(buf, pos + 8, le);
                if (o >= 1 && o <= 8) info.ExifOrientation = o;
            }
            pos += 12;
        }
        if (pos + 4 > segEnd) return;
        int ifd1Rel = ReadTiffInt32(buf, pos, le);
        if (ifd1Rel <= 0 || tiffStart + ifd1Rel + 2 > segEnd) return;

        int ifd1Pos = tiffStart + ifd1Rel;
        int cnt1 = ReadTiffUInt16(buf, ifd1Pos, le);
        int p1 = ifd1Pos + 2;
        int tOff = 0;
        int tLen = 0;
        for (int i = 0; i < cnt1; i++)
        {
            if (p1 + 12 > segEnd) break;
            int tag = ReadTiffUInt16(buf, p1, le);
            if (tag == 0x0201) tOff = ReadTiffInt32(buf, p1 + 8, le);
            else if (tag == 0x0202) tLen = ReadTiffInt32(buf, p1 + 8, le);
            p1 += 12;
        }
        if (tOff > 0 && tLen > 128)
        {
            int absStart = tiffStart + tOff;
            if (absStart >= tiffStart && absStart + tLen <= segEnd && buf[absStart] == 0xFF && buf[absStart + 1] == 0xD8)
            {
                byte[] tb = new byte[tLen];
                Buffer.BlockCopy(buf, absStart, tb, 0, tLen);
                info.ExifThumbBytes = tb;
            }
        }
    }

    private static int ReadUInt16BE(byte[] b, int o) { return (b[o] << 8) | b[o + 1]; }
    private static int ReadUInt16LE(byte[] b, int o) { return b[o] | (b[o + 1] << 8); }
    private static int ReadInt32BE(byte[] b, int o) { return (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]; }
    private static int ReadInt32LE(byte[] b, int o) { return b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24); }
    private static int ReadTiffUInt16(byte[] b, int o, bool le) { return le ? ReadUInt16LE(b, o) : ReadUInt16BE(b, o); }
    private static int ReadTiffInt32(byte[] b, int o, bool le) { return le ? ReadInt32LE(b, o) : ReadInt32BE(b, o); }

    private static void ApplyExifOrientationFromImage(Image img)
    {
        try
        {
            if (img == null || img.PropertyIdList == null) return;
            if (Array.IndexOf(img.PropertyIdList, 0x0112) < 0) return;
            PropertyItem prop = img.GetPropertyItem(0x0112);
            if (prop == null || prop.Value == null || prop.Value.Length < 2) return;
            int o = BitConverter.ToUInt16(prop.Value, 0);
            ApplyOrientationValue(img, o);
        }
        catch { }
    }

    private static void ApplyOrientationValue(Image img, int orientation)
    {
        switch (orientation)
        {
            case 2: img.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
            case 3: img.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
            case 4: img.RotateFlip(RotateFlipType.Rotate180FlipX); break;
            case 5: img.RotateFlip(RotateFlipType.Rotate90FlipX); break;
            case 6: img.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
            case 7: img.RotateFlip(RotateFlipType.Rotate270FlipX); break;
            case 8: img.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
        }
    }
}

public sealed class PhotoToolsAsyncThumbLoader : IDisposable
{
    private readonly ConcurrentQueue<PhotoToolsThumbResult> _queue = new ConcurrentQueue<PhotoToolsThumbResult>();
    private CancellationTokenSource _cts;
    private volatile bool _isDone = false;
    private int _completed = 0;
    private int _total = 0;

    public bool IsDone { get { return _isDone; } }
    public int CompletedCount { get { return _completed; } }
    public int TotalCount { get { return _total; } }

    public void Start(string[] paths, int thumbWidth, int thumbHeight)
    {
        CancelAndDrain();
        if (paths == null || paths.Length == 0)
        {
            _total = 0;
            _completed = 0;
            _isDone = true;
            return;
        }
        _total = paths.Length;
        _completed = 0;
        _isDone = false;
        CancellationTokenSource cts = new CancellationTokenSource();
        _cts = cts;
        CancellationToken token = cts.Token;
        int maxWorkers = Math.Min(6, Math.Max(2, Environment.ProcessorCount));

        Task.Factory.StartNew(delegate
        {
            try
            {
                ParallelOptions opts = new ParallelOptions();
                opts.MaxDegreeOfParallelism = maxWorkers;
                opts.CancellationToken = token;
                Parallel.For(0, paths.Length, opts, delegate(int idx)
                {
                    if (token.IsCancellationRequested) return;
                    PhotoToolsThumbResult item = null;
                    try
                    {
                        item = PhotoToolsFastThumbV1.CreateLetterboxedThumbnail(paths[idx], thumbWidth, thumbHeight);
                    }
                    catch { item = null; }
                    if (token.IsCancellationRequested)
                    {
                        if (item != null && item.Bitmap != null) { try { item.Bitmap.Dispose(); } catch { } }
                        return;
                    }
                    if (item == null)
                    {
                        item = new PhotoToolsThumbResult();
                    }
                    item.Index = idx;
                    _queue.Enqueue(item);
                    Interlocked.Increment(ref _completed);
                });
            }
            catch (OperationCanceledException) { }
            catch { }
            finally
            {
                _isDone = true;
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public PhotoToolsThumbResult[] DrainBatch(int maxCount)
    {
        List<PhotoToolsThumbResult> list = new List<PhotoToolsThumbResult>(Math.Min(32, Math.Max(1, maxCount)));
        PhotoToolsThumbResult item;
        while (list.Count < maxCount && _queue.TryDequeue(out item))
        {
            list.Add(item);
        }
        return list.ToArray();
    }

    public void CancelAndDrain()
    {
        CancellationTokenSource old = _cts;
        _cts = null;
        if (old != null)
        {
            try { old.Cancel(); } catch { }
            try { old.Dispose(); } catch { }
        }
        PhotoToolsThumbResult leftover;
        while (_queue.TryDequeue(out leftover))
        {
            if (leftover != null && leftover.Bitmap != null)
            {
                try { leftover.Bitmap.Dispose(); } catch { }
            }
        }
        _isDone = true;
    }

    public void Dispose()
    {
        CancelAndDrain();
    }
}
'@
    try {
        Add-Type -TypeDefinition $csCode -ReferencedAssemblies @('System.Drawing', 'System.Core') -ErrorAction Stop | Out-Null
        return $true
    } catch {
        return $false
    }
}

function New-SampleLetterboxedThumbnail {
    param(
        [Parameter(Mandatory = $true)][string]$FilePath,
        [int]$ThumbWidth = 176,
        [int]$ThumbHeight = 132
    )
    if ([string]::IsNullOrWhiteSpace($FilePath) -or -not (Test-Path -LiteralPath $FilePath -PathType Leaf)) {
        return $null
    }

    if (Initialize-PhotoToolsFastThumbEngine) {
        try {
            $fast = [PhotoToolsFastThumbV1]::CreateLetterboxedThumbnail($FilePath, $ThumbWidth, $ThumbHeight)
            if ($null -ne $fast -and $null -ne $fast.Bitmap) {
                return @{
                    Bitmap         = $fast.Bitmap
                    OriginalWidth  = [int]$fast.OriginalWidth
                    OriginalHeight = [int]$fast.OriginalHeight
                    FileSizeBytes  = [long]$fast.FileSizeBytes
                }
            }
        } catch {}
    }

    $w = [Math]::Max(32, $ThumbWidth)
    $h = [Math]::Max(32, $ThumbHeight)
    $fi = New-Object System.IO.FileInfo($FilePath)
    $bytes = [System.IO.File]::ReadAllBytes($FilePath)
    $ms = New-Object System.IO.MemoryStream(, $bytes)
    $src = $null
    try {
        $src = [System.Drawing.Image]::FromStream($ms, $false, $false)
        Invoke-ApplyExifOrientation -Img $src

        $origW = [int]$src.Width
        $origH = [int]$src.Height
        $innerW = [Math]::Max(1, $w - 6)
        $innerH = [Math]::Max(1, $h - 6)
        $scale = [Math]::Min(([double]$innerW / [double][Math]::Max(1, $origW)), ([double]$innerH / [double][Math]::Max(1, $origH)))
        $drawW = [Math]::Max(1, [int][Math]::Round($origW * $scale))
        $drawH = [Math]::Max(1, [int][Math]::Round($origH * $scale))
        $drawX = [int](($w - $drawW) / 2)
        $drawY = [int](($h - $drawH) / 2)

        $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(71, 85, 105), 1)
        try {
            $g.Clear([System.Drawing.Color]::FromArgb(30, 41, 59))
            $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighSpeed
            $g.InterpolationMode  = [System.Drawing.Drawing2D.InterpolationMode]::Bilinear
            $g.SmoothingMode      = [System.Drawing.Drawing2D.SmoothingMode]::HighSpeed
            $g.PixelOffsetMode    = [System.Drawing.Drawing2D.PixelOffsetMode]::HighSpeed
            $g.DrawImage($src, (New-Object System.Drawing.Rectangle($drawX, $drawY, $drawW, $drawH)))
            $g.DrawRectangle($borderPen, 0, 0, $w - 1, $h - 1)
        } finally {
            $borderPen.Dispose()
            $g.Dispose()
        }

        return @{
            Bitmap         = $bmp
            OriginalWidth  = $origW
            OriginalHeight = $origH
            FileSizeBytes  = [long]$fi.Length
        }
    } finally {
        if ($null -ne $src) { $src.Dispose() }
        $ms.Dispose()
    }
}

function New-SamplePlaceholderThumbnail {
    param(
        [int]$ThumbWidth = 176,
        [int]$ThumbHeight = 132,
        [string]$LabelText = "読込中..."
    )
    $w = [Math]::Max(32, $ThumbWidth)
    $h = [Math]::Max(32, $ThumbHeight)
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(51, 65, 85), 1)
    $brush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(148, 163, 184))
    $font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
    try {
        $g.Clear([System.Drawing.Color]::FromArgb(30, 41, 59))
        $g.DrawRectangle($borderPen, 0, 0, $w - 1, $h - 1)
        if (-not [string]::IsNullOrWhiteSpace($LabelText)) {
            $rw = [float]([Math]::Max(1, $w - 8))
            $rh = [float]([Math]::Max(1, $h - 8))
            $rect = New-Object System.Drawing.RectangleF(4, 4, $rw, $rh)
            $g.DrawString($LabelText, $font, $brush, $rect, $sf)
        }
    } finally {
        $sf.Dispose()
        $font.Dispose()
        $brush.Dispose()
        $borderPen.Dispose()
        $g.Dispose()
    }
    return $bmp
}

function Show-SampleImageLightbox {
    param(
        [Parameter(Mandatory = $true)][string[]]$ImagePaths,
        [int]$InitialIndex = 0,
        [string]$SourceLabel = "",
        [string]$RootDir = "D:\PhotoTools",
        [System.Windows.Forms.Form]$OwnerForm = $null
    )
    if ($null -eq $ImagePaths -or $ImagePaths.Count -eq 0) { return $InitialIndex }

    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = "サンプル画像 拡大プレビュー"
    $dlg.Size = New-Object System.Drawing.Size(980, 760)
    $dlg.MinimumSize = New-Object System.Drawing.Size(640, 480)
    $dlg.StartPosition = if ($null -ne $OwnerForm) { "CenterParent" } else { "CenterScreen" }
    $dlg.BackColor = [System.Drawing.Color]::FromArgb(11, 17, 32)
    $dlg.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0)
    $dlg.KeyPreview = $true
    if (Get-Command Set-PhotoToolsWindowIcon -ErrorAction SilentlyContinue) {
        Set-PhotoToolsWindowIcon -Form $dlg -RootDir $RootDir
    }

    $pnlTop = New-Object System.Windows.Forms.Panel
    $pnlTop.Dock = "Top"
    $pnlTop.Height = 44
    $pnlTop.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $dlg.Controls.Add($pnlTop)

    $lblBadge = New-Object System.Windows.Forms.Label
    $lblBadge.Location = New-Object System.Drawing.Point(14, 11)
    $lblBadge.Size = New-Object System.Drawing.Size(76, 22)
    $lblBadge.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5, [System.Drawing.FontStyle]::Bold)
    $lblBadge.ForeColor = [System.Drawing.Color]::White
    $lblBadge.TextAlign = "MiddleCenter"
    if ([string]::IsNullOrWhiteSpace($SourceLabel)) {
        $lblBadge.Visible = $false
    } else {
        $lblBadge.Text = $SourceLabel
        $lblBadge.BackColor = if ($SourceLabel -eq "現像後") {
            [System.Drawing.Color]::FromArgb(15, 118, 110)
        } else {
            [System.Drawing.Color]::FromArgb(37, 99, 235)
        }
    }
    $pnlTop.Controls.Add($lblBadge)

    $lblTitle = New-Object System.Windows.Forms.Label
    $lblTitle.Location = New-Object System.Drawing.Point(98, 10)
    $lblTitle.Size = New-Object System.Drawing.Size(540, 24)
    $lblTitle.Anchor = "Top, Left, Right"
    $lblTitle.AutoEllipsis = $true
    $lblTitle.Font = New-Object System.Drawing.Font("Yu Gothic UI", 10.0, [System.Drawing.FontStyle]::Bold)
    $lblTitle.ForeColor = [System.Drawing.Color]::White
    $lblTitle.TextAlign = "MiddleLeft"
    $pnlTop.Controls.Add($lblTitle)

    $lblMeta = New-Object System.Windows.Forms.Label
    $lblMeta.Location = New-Object System.Drawing.Point(646, 10)
    $lblMeta.Size = New-Object System.Drawing.Size(306, 24)
    $lblMeta.Anchor = "Top, Right"
    $lblMeta.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0)
    $lblMeta.ForeColor = [System.Drawing.Color]::FromArgb(203, 213, 225)
    $lblMeta.TextAlign = "MiddleRight"
    $pnlTop.Controls.Add($lblMeta)

    $pnlBottom = New-Object System.Windows.Forms.Panel
    $pnlBottom.Dock = "Bottom"
    $pnlBottom.Height = 56
    $pnlBottom.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $dlg.Controls.Add($pnlBottom)

    $btnPrev = New-Object System.Windows.Forms.Button
    $btnPrev.Text = "◀ 前へ (←)"
    $btnPrev.Location = New-Object System.Drawing.Point(16, 11)
    $btnPrev.Size = New-Object System.Drawing.Size(124, 34)
    $btnPrev.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $btnPrev.ForeColor = [System.Drawing.Color]::White
    $btnPrev.FlatStyle = "Flat"
    $btnPrev.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $btnPrev.Enabled = ($ImagePaths.Count -gt 1)
    $pnlBottom.Controls.Add($btnPrev)

    $btnNext = New-Object System.Windows.Forms.Button
    $btnNext.Text = "次へ ▶ (→)"
    $btnNext.Location = New-Object System.Drawing.Point(150, 11)
    $btnNext.Size = New-Object System.Drawing.Size(124, 34)
    $btnNext.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $btnNext.ForeColor = [System.Drawing.Color]::White
    $btnNext.FlatStyle = "Flat"
    $btnNext.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.5, [System.Drawing.FontStyle]::Bold)
    $btnNext.Enabled = ($ImagePaths.Count -gt 1)
    $pnlBottom.Controls.Add($btnNext)

    $btnOpenExt = New-Object System.Windows.Forms.Button
    $btnOpenExt.Text = "既定アプリで開く"
    $btnOpenExt.Location = New-Object System.Drawing.Point(694, 11)
    $btnOpenExt.Size = New-Object System.Drawing.Size(146, 34)
    $btnOpenExt.Anchor = "Top, Right"
    $btnOpenExt.BackColor = [System.Drawing.Color]::FromArgb(30, 64, 175)
    $btnOpenExt.ForeColor = [System.Drawing.Color]::White
    $btnOpenExt.FlatStyle = "Flat"
    $btnOpenExt.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $pnlBottom.Controls.Add($btnOpenExt)

    $btnClose = New-Object System.Windows.Forms.Button
    $btnClose.Text = "閉じる (Esc)"
    $btnClose.Location = New-Object System.Drawing.Point(848, 11)
    $btnClose.Size = New-Object System.Drawing.Size(102, 34)
    $btnClose.Anchor = "Top, Right"
    $btnClose.BackColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $btnClose.ForeColor = [System.Drawing.Color]::White
    $btnClose.FlatStyle = "Flat"
    $btnClose.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $pnlBottom.Controls.Add($btnClose)

    $pnlCanvas = New-Object System.Windows.Forms.Panel
    $pnlCanvas.Dock = "Fill"
    $pnlCanvas.Padding = New-Object System.Windows.Forms.Padding(12)
    $pnlCanvas.BackColor = [System.Drawing.Color]::FromArgb(11, 17, 32)
    $dlg.Controls.Add($pnlCanvas)
    $pnlCanvas.BringToFront()

    $pic = New-Object System.Windows.Forms.PictureBox
    $pic.Dock = "Fill"
    $pic.SizeMode = "Zoom"
    $pic.BackColor = [System.Drawing.Color]::FromArgb(11, 17, 32)
    $pnlCanvas.Controls.Add($pic)

    $lblStatus = New-Object System.Windows.Forms.Label
    $lblStatus.Dock = "Fill"
    $lblStatus.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
    $lblStatus.Font = New-Object System.Drawing.Font("Yu Gothic UI", 10.5)
    $lblStatus.TextAlign = "MiddleCenter"
    $lblStatus.Visible = $false
    $pnlCanvas.Controls.Add($lblStatus)
    $lblStatus.BringToFront()

    $lbCtx = @{
        ImagePaths = @($ImagePaths)
        Index      = [Math]::Max(0, [Math]::Min($InitialIndex, $ImagePaths.Count - 1))
        Dialog     = $dlg
        Pic        = $pic
        LblTitle   = $lblTitle
        LblMeta    = $lblMeta
        LblStatus  = $lblStatus
    }

    $lbCtx.ReplaceImg = {
        param($ctx, $newImg)
        $old = $ctx.Pic.Image
        $ctx.Pic.Image = $newImg
        if ($null -ne $old) { try { $old.Dispose() } catch {} }
    }

    $lbCtx.ShowCurrent = {
        param($ctx)
        $paths = @($ctx.ImagePaths)
        if ($paths.Count -eq 0) { return }
        $idx = [int]$ctx.Index
        $p = [string]$paths[$idx]
        $fn = [System.IO.Path]::GetFileName($p)
        $ctx.LblTitle.Text = $fn
        $ctx.Dialog.Text = ("サンプル画像 拡大プレビュー ({0}/{1}) - {2}" -f ($idx + 1), $paths.Count, $fn)
        try {
            $loaded = Load-SamplePreviewBitmap -FilePath $p -MaxEdgePx 1920
            if ($null -ne $loaded -and $null -ne $loaded.Bitmap) {
                & $ctx.ReplaceImg $ctx $loaded.Bitmap
                $ctx.LblStatus.Visible = $false
                $ctx.LblMeta.Text = ("{0} / {1}  |  {2}×{3}  |  {4}" -f ($idx + 1), $paths.Count, $loaded.OriginalWidth, $loaded.OriginalHeight, (Format-SampleFileSize $loaded.FileSizeBytes))
            } else {
                & $ctx.ReplaceImg $ctx $null
                $ctx.LblStatus.Text = "画像を読み込めませんでした。"
                $ctx.LblStatus.Visible = $true
                $ctx.LblMeta.Text = ("{0} / {1}" -f ($idx + 1), $paths.Count)
            }
        } catch {
            & $ctx.ReplaceImg $ctx $null
            $ctx.LblStatus.Text = "画像を読み込めませんでした:`n$($_.Exception.Message)"
            $ctx.LblStatus.Visible = $true
            $ctx.LblMeta.Text = ("{0} / {1}" -f ($idx + 1), $paths.Count)
        }
    }

    $lbCtx.NavDelta = {
        param($ctx, [int]$delta)
        $cnt = @($ctx.ImagePaths).Count
        if ($cnt -le 1) { return }
        $ctx.Index = ([int]$ctx.Index + $delta + $cnt) % $cnt
        & $ctx.ShowCurrent $ctx
    }

    $dlg.Tag = $lbCtx
    $btnPrev.Tag = $lbCtx
    $btnNext.Tag = $lbCtx
    $btnOpenExt.Tag = $lbCtx
    $btnClose.Tag = $lbCtx

    $btnPrev.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { & $ctx.NavDelta $ctx -1 }
    })
    $btnNext.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { & $ctx.NavDelta $ctx 1 }
    })
    $btnClose.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { $ctx.Dialog.Close() }
    })
    $btnOpenExt.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx) { return }
        $paths = @($ctx.ImagePaths)
        $idx = [int]$ctx.Index
        if ($idx -ge 0 -and $idx -lt $paths.Count) {
            $p = [string]$paths[$idx]
            if (Test-Path -LiteralPath $p) {
                try { Start-Process -FilePath $p } catch {}
            }
        }
    })
    $dlg.Add_KeyDown({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Escape) { $sender.Close(); $e.Handled = $true }
        elseif ($null -ne $ctx -and $e.KeyCode -eq [System.Windows.Forms.Keys]::Left) { & $ctx.NavDelta $ctx -1; $e.Handled = $true }
        elseif ($null -ne $ctx -and $e.KeyCode -eq [System.Windows.Forms.Keys]::Right) { & $ctx.NavDelta $ctx 1; $e.Handled = $true }
    })
    $dlg.Add_Shown({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { & $ctx.ShowCurrent $ctx }
    })
    $dlg.Add_FormClosed({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { & $ctx.ReplaceImg $ctx $null }
    })

    try {
        if ($null -ne $OwnerForm) { [void]$dlg.ShowDialog($OwnerForm) } else { [void]$dlg.ShowDialog() }
    } finally {
        & $lbCtx.ReplaceImg $lbCtx $null
        $dlg.Dispose()
    }
    return [int]$lbCtx.Index
}

function Show-PhotoThumbnailGallery {
    param(
        $PairedObj,
        [string]$FallbackFolder = "",
        [string]$InitialSourceKey = "",
        [int]$InitialIndex = 0,
        [string]$TitleSuffix = "",
        [string]$RootDir = "D:\PhotoTools",
        [System.Windows.Forms.Form]$OwnerForm = $null
    )

    $fastEngineReady = Initialize-PhotoToolsFastThumbEngine

    $dlg = New-Object System.Windows.Forms.Form
    $dlg.Text = "写真サムネイル一覧"
    $dlg.Size = New-Object System.Drawing.Size(1080, 760)
    $dlg.MinimumSize = New-Object System.Drawing.Size(760, 520)
    $dlg.StartPosition = if ($null -ne $OwnerForm) { "CenterParent" } else { "CenterScreen" }
    $dlg.BackColor = [System.Drawing.Color]::FromArgb(11, 17, 32)
    $dlg.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0)
    $dlg.KeyPreview = $true
    if (Get-Command Set-PhotoToolsWindowIcon -ErrorAction SilentlyContinue) {
        Set-PhotoToolsWindowIcon -Form $dlg -RootDir $RootDir
    }

    # --- Top toolbar ---
    $pnlToolbar = New-Object System.Windows.Forms.Panel
    $pnlToolbar.Dock = "Top"
    $pnlToolbar.Height = 50
    $pnlToolbar.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $dlg.Controls.Add($pnlToolbar)

    $btnSourceDev = New-Object System.Windows.Forms.Button
    $btnSourceDev.Text = "現像後 (0枚)"
    $btnSourceDev.Location = New-Object System.Drawing.Point(12, 9)
    $btnSourceDev.Size = New-Object System.Drawing.Size(150, 32)
    $btnSourceDev.FlatStyle = "Flat"
    $btnSourceDev.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $btnSourceDev.ForeColor = [System.Drawing.Color]::White
    $btnSourceDev.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
    $pnlToolbar.Controls.Add($btnSourceDev)

    $btnSourceImport = New-Object System.Windows.Forms.Button
    $btnSourceImport.Text = "取込元 (0枚)"
    $btnSourceImport.Location = New-Object System.Drawing.Point(168, 9)
    $btnSourceImport.Size = New-Object System.Drawing.Size(150, 32)
    $btnSourceImport.FlatStyle = "Flat"
    $btnSourceImport.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $btnSourceImport.ForeColor = [System.Drawing.Color]::White
    $btnSourceImport.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $pnlToolbar.Controls.Add($btnSourceImport)

    $lblSize = New-Object System.Windows.Forms.Label
    $lblSize.Text = "サイズ:"
    $lblSize.Location = New-Object System.Drawing.Point(336, 14)
    $lblSize.Size = New-Object System.Drawing.Size(52, 22)
    $lblSize.ForeColor = [System.Drawing.Color]::FromArgb(203, 213, 225)
    $lblSize.TextAlign = "MiddleRight"
    $pnlToolbar.Controls.Add($lblSize)

    $cmbSize = New-Object System.Windows.Forms.ComboBox
    $cmbSize.Location = New-Object System.Drawing.Point(392, 12)
    $cmbSize.Size = New-Object System.Drawing.Size(134, 24)
    $cmbSize.DropDownStyle = "DropDownList"
    $cmbSize.BackColor = [System.Drawing.Color]::FromArgb(30, 41, 59)
    $cmbSize.ForeColor = [System.Drawing.Color]::White
    [void]$cmbSize.Items.Add("小 (128×96)")
    [void]$cmbSize.Items.Add("中 (176×132)")
    [void]$cmbSize.Items.Add("大 (240×180)")
    $cmbSize.SelectedIndex = 1
    $pnlToolbar.Controls.Add($cmbSize)

    $btnRefresh = New-Object System.Windows.Forms.Button
    $btnRefresh.Text = "↻ 再読込"
    $btnRefresh.Location = New-Object System.Drawing.Point(812, 9)
    $btnRefresh.Size = New-Object System.Drawing.Size(96, 32)
    $btnRefresh.Anchor = "Top, Right"
    $btnRefresh.FlatStyle = "Flat"
    $btnRefresh.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $btnRefresh.ForeColor = [System.Drawing.Color]::White
    $btnRefresh.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
    $pnlToolbar.Controls.Add($btnRefresh)

    $btnOpenFolder = New-Object System.Windows.Forms.Button
    $btnOpenFolder.Text = "フォルダを開く"
    $btnOpenFolder.Location = New-Object System.Drawing.Point(914, 9)
    $btnOpenFolder.Size = New-Object System.Drawing.Size(138, 32)
    $btnOpenFolder.Anchor = "Top, Right"
    $btnOpenFolder.FlatStyle = "Flat"
    $btnOpenFolder.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $btnOpenFolder.ForeColor = [System.Drawing.Color]::White
    $btnOpenFolder.BackColor = [System.Drawing.Color]::FromArgb(30, 64, 175)
    $pnlToolbar.Controls.Add($btnOpenFolder)

    # --- Bottom status bar ---
    $pnlStatus = New-Object System.Windows.Forms.Panel
    $pnlStatus.Dock = "Bottom"
    $pnlStatus.Height = 46
    $pnlStatus.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $dlg.Controls.Add($pnlStatus)

    $lblProgress = New-Object System.Windows.Forms.Label
    $lblProgress.Location = New-Object System.Drawing.Point(14, 12)
    $lblProgress.Size = New-Object System.Drawing.Size(360, 22)
    $lblProgress.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $lblProgress.ForeColor = [System.Drawing.Color]::FromArgb(226, 232, 240)
    $lblProgress.TextAlign = "MiddleLeft"
    $lblProgress.Text = "読込中..."
    $pnlStatus.Controls.Add($lblProgress)

    $lblFolderPath = New-Object System.Windows.Forms.Label
    $lblFolderPath.Location = New-Object System.Drawing.Point(380, 12)
    $lblFolderPath.Size = New-Object System.Drawing.Size(552, 22)
    $lblFolderPath.Anchor = "Top, Left, Right"
    $lblFolderPath.AutoEllipsis = $true
    $lblFolderPath.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    $lblFolderPath.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
    $lblFolderPath.TextAlign = "MiddleRight"
    $pnlStatus.Controls.Add($lblFolderPath)

    $btnClose = New-Object System.Windows.Forms.Button
    $btnClose.Text = "閉じる (Esc)"
    $btnClose.Location = New-Object System.Drawing.Point(940, 7)
    $btnClose.Size = New-Object System.Drawing.Size(112, 32)
    $btnClose.Anchor = "Top, Right"
    $btnClose.FlatStyle = "Flat"
    $btnClose.Font = New-Object System.Drawing.Font("Yu Gothic UI", 9.0, [System.Drawing.FontStyle]::Bold)
    $btnClose.ForeColor = [System.Drawing.Color]::White
    $btnClose.BackColor = [System.Drawing.Color]::FromArgb(71, 85, 105)
    $pnlStatus.Controls.Add($btnClose)

    # --- Body ---
    $pnlBody = New-Object System.Windows.Forms.Panel
    $pnlBody.Dock = "Fill"
    $pnlBody.Padding = New-Object System.Windows.Forms.Padding(10)
    $pnlBody.BackColor = [System.Drawing.Color]::FromArgb(11, 17, 32)
    $dlg.Controls.Add($pnlBody)
    $pnlBody.BringToFront()

    $lv = New-Object System.Windows.Forms.ListView
    $lv.Dock = "Fill"
    $lv.View = [System.Windows.Forms.View]::LargeIcon
    $lv.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $lv.ForeColor = [System.Drawing.Color]::White
    $lv.BorderStyle = [System.Windows.Forms.BorderStyle]::None
    $lv.MultiSelect = $false
    $lv.HideSelection = $false
    $lv.ShowItemToolTips = $true
    $lv.Cursor = [System.Windows.Forms.Cursors]::Hand
    $lv.Font = New-Object System.Drawing.Font("Yu Gothic UI", 8.5)
    try {
        $dbProp = [System.Windows.Forms.Control].GetProperty("DoubleBuffered", [System.Reflection.BindingFlags]"Instance,NonPublic")
        if ($null -ne $dbProp) { $dbProp.SetValue($lv, $true, $null) }
    } catch {}
    $pnlBody.Controls.Add($lv)

    $lblEmpty = New-Object System.Windows.Forms.Label
    $lblEmpty.Dock = "Fill"
    $lblEmpty.BackColor = [System.Drawing.Color]::FromArgb(15, 23, 42)
    $lblEmpty.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
    $lblEmpty.Font = New-Object System.Drawing.Font("Yu Gothic UI", 10.5)
    $lblEmpty.TextAlign = "MiddleCenter"
    $lblEmpty.Text = "画像を検索しています..."
    $lblEmpty.Visible = $false
    $pnlBody.Controls.Add($lblEmpty)
    $lblEmpty.BringToFront()

    $loadTimer = New-Object System.Windows.Forms.Timer
    $loadTimer.Interval = 30

    # WinForms イベントハンドラの動的スコープ衝突（呼出元の $state 等）を完全に防ぐため、
    # 全状態とコントロール参照を専用のハッシュテーブルに集約し各コントロールの .Tag 経由で参照する
    $gCtx = @{
        PairedObj       = $PairedObj
        FallbackFolder  = $FallbackFolder
        TitleSuffix     = $TitleSuffix
        RootDir         = $RootDir
        DualSources     = $null
        SourceKey       = $InitialSourceKey
        SelectedIndex   = [Math]::Max(0, $InitialIndex)
        ThumbWidth      = 176
        ThumbHeight     = 132
        ImageList       = $null
        ActivePaths     = @()
        ActiveLabel     = ""
        ActiveDir       = ""
        LoadCursor      = 0
        LoadedCount     = 0
        SuppressSize    = $true
        FastEngineReady = $fastEngineReady
        AsyncLoader     = $null
        Dialog          = $dlg
        ListView        = $lv
        BtnSourceDev    = $btnSourceDev
        BtnSourceImport = $btnSourceImport
        CmbSize         = $cmbSize
        BtnOpenFolder   = $btnOpenFolder
        LblProgress     = $lblProgress
        LblFolderPath   = $lblFolderPath
        LblEmpty        = $lblEmpty
        LoadTimer       = $loadTimer
    }

    if ($fastEngineReady) {
        try {
            $gCtx.AsyncLoader = New-Object PhotoToolsAsyncThumbLoader
        } catch {
            $gCtx.AsyncLoader = $null
            $gCtx.FastEngineReady = $false
        }
    }

    $gCtx.StopAndDisposeImageList = {
        param($ctx)
        if ($null -ne $ctx.LoadTimer) { $ctx.LoadTimer.Stop() }
        if ($null -ne $ctx.AsyncLoader) {
            try { $ctx.AsyncLoader.CancelAndDrain() } catch {}
        }
        $ctx.ListView.LargeImageList = $null
        if ($null -ne $ctx.ImageList) {
            try { $ctx.ImageList.Images.Clear() } catch {}
            try { $ctx.ImageList.Dispose() } catch {}
            $ctx.ImageList = $null
        }
    }

    $gCtx.UpdateSourceButtons = {
        param($ctx)
        $dual = $ctx.DualSources
        if ($null -eq $dual) { return }
        $devCnt = @($dual.DevCollection.ImagePaths).Count
        $impCnt = @($dual.ImportCollection.ImagePaths).Count

        $ctx.BtnSourceDev.Text = ("現像後 ({0}枚)" -f $devCnt)
        $ctx.BtnSourceImport.Text = ("取込元 ({0}枚)" -f $impCnt)

        $isDev = ($ctx.SourceKey -ieq "Dev")
        $isImp = ($ctx.SourceKey -ieq "Import")

        $ctx.BtnSourceDev.Enabled = ($dual.DevExists -or $devCnt -gt 0 -or $isDev)
        $ctx.BtnSourceImport.Enabled = ($dual.ImportExists -or $impCnt -gt 0 -or $isImp)

        if ($isDev) {
            $ctx.BtnSourceDev.BackColor = [System.Drawing.Color]::FromArgb(15, 118, 110)
            $ctx.BtnSourceDev.FlatAppearance.BorderColor = [System.Drawing.Color]::FromArgb(45, 212, 191)
        } else {
            $ctx.BtnSourceDev.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
            $ctx.BtnSourceDev.FlatAppearance.BorderColor = [System.Drawing.Color]::FromArgb(100, 116, 139)
        }

        if ($isImp) {
            $ctx.BtnSourceImport.BackColor = [System.Drawing.Color]::FromArgb(37, 99, 235)
            $ctx.BtnSourceImport.FlatAppearance.BorderColor = [System.Drawing.Color]::FromArgb(96, 165, 250)
        } else {
            $ctx.BtnSourceImport.BackColor = [System.Drawing.Color]::FromArgb(51, 65, 85)
            $ctx.BtnSourceImport.FlatAppearance.BorderColor = [System.Drawing.Color]::FromArgb(100, 116, 139)
        }
    }

    $gCtx.RenderActiveSource = {
        param($ctx)
        & $ctx.StopAndDisposeImageList $ctx

        $col = Get-SampleDualCollectionByKey -DualSources $ctx.DualSources -SourceKey $ctx.SourceKey
        $paths = @($col.ImagePaths)
        $srcLabel = if ([string]::IsNullOrWhiteSpace([string]$col.SourceLabel)) { "対象フォルダ" } else { [string]$col.SourceLabel }
        $srcDir = [string]$col.SourceDirectory

        $ctx.ActivePaths = $paths
        $ctx.ActiveLabel = $srcLabel
        $ctx.ActiveDir   = $srcDir
        $ctx.LoadCursor  = 0
        $ctx.LoadedCount = 0

        $titleHead = if ([string]::IsNullOrWhiteSpace($ctx.TitleSuffix)) { "写真サムネイル一覧" } else { "写真サムネイル一覧 - $($ctx.TitleSuffix)" }
        $ctx.Dialog.Text = ("{0} [{1}: {2}枚]" -f $titleHead, $srcLabel, $paths.Count)
        $ctx.LblFolderPath.Text = $srcDir
        $ctx.BtnOpenFolder.Enabled = (-not [string]::IsNullOrWhiteSpace($srcDir)) -and (Test-Path -LiteralPath $srcDir -PathType Container)

        $lvRef = $ctx.ListView
        $lvRef.BeginUpdate()
        $lvRef.Items.Clear()

        if ($paths.Count -eq 0) {
            $lvRef.EndUpdate()
            $ctx.SelectedIndex = 0
            $hintOther = ""
            if ($ctx.SourceKey -ieq "Dev" -and $null -ne $ctx.DualSources -and @($ctx.DualSources.ImportCollection.ImagePaths).Count -gt 0) {
                $hintOther = "`r`n※「取込元」フォルダに $(@($ctx.DualSources.ImportCollection.ImagePaths).Count) 枚の画像があります。上のボタンで切替できます。"
            } elseif ($ctx.SourceKey -ieq "Import" -and $null -ne $ctx.DualSources -and @($ctx.DualSources.DevCollection.ImagePaths).Count -gt 0) {
                $hintOther = "`r`n※「現像後」フォルダに $(@($ctx.DualSources.DevCollection.ImagePaths).Count) 枚の画像があります。上のボタンで切替できます。"
            }

            if ([int]$col.RawFileCount -gt 0) {
                $ctx.LblEmpty.Text = ("RAWファイルのみ検出されました ({0}件)`r`n（JPG/PNG等を書き出すとここに一覧表示されます）{1}" -f [int]$col.RawFileCount, $hintOther)
            } else {
                $ctx.LblEmpty.Text = ("「{0}」に表示可能な画像がありません。{1}" -f $srcLabel, $hintOther)
            }
            $ctx.LblEmpty.Visible = $true
            $ctx.LblProgress.Text = ("{0}: 0 枚" -f $srcLabel)
            return
        }

        $ctx.LblEmpty.Visible = $false
        $imgList = New-Object System.Windows.Forms.ImageList
        $imgList.ColorDepth = [System.Windows.Forms.ColorDepth]::Depth32Bit
        $imgList.ImageSize = New-Object System.Drawing.Size($ctx.ThumbWidth, $ctx.ThumbHeight)
        [void]$imgList.Handle
        $ph = New-SamplePlaceholderThumbnail -ThumbWidth $ctx.ThumbWidth -ThumbHeight $ctx.ThumbHeight -LabelText "読込中..."
        try {
            [void]$imgList.Images.Add($ph)
        } finally {
            if ($null -ne $ph -and $imgList.HandleCreated) { $ph.Dispose() }
        }
        $ctx.ImageList = $imgList
        $lvRef.LargeImageList = $imgList

        foreach ($p in $paths) {
            $fn = [System.IO.Path]::GetFileName([string]$p)
            $lvi = New-Object System.Windows.Forms.ListViewItem($fn, 0)
            $lvi.Tag = [string]$p
            $lvi.ToolTipText = $fn
            [void]$lvRef.Items.Add($lvi)
        }
        $lvRef.EndUpdate()

        if ($ctx.SelectedIndex -ge $paths.Count) { $ctx.SelectedIndex = 0 }
        if ($ctx.SelectedIndex -ge 0 -and $ctx.SelectedIndex -lt $lvRef.Items.Count) {
            $lvRef.Items[$ctx.SelectedIndex].Selected = $true
            $lvRef.Items[$ctx.SelectedIndex].Focused = $true
            $lvRef.EnsureVisible($ctx.SelectedIndex)
        }

        $ctx.LblProgress.Text = ("サムネイル読込中... 0 / {0} 枚" -f $paths.Count)

        if ($null -ne $ctx.AsyncLoader) {
            [string[]]$strPaths = @($paths | ForEach-Object { [string]$_ })
            $ctx.AsyncLoader.Start($strPaths, [int]$ctx.ThumbWidth, [int]$ctx.ThumbHeight)
        }
        $ctx.LoadTimer.Start()
    }

    $gCtx.ReloadSources = {
        param($ctx, [bool]$PreserveSource)
        if ($null -ne $ctx.LoadTimer) { $ctx.LoadTimer.Stop() }
        $ctx.DualSources = Resolve-SampleImageDualSources -PairedObj $ctx.PairedObj -FallbackFolder $ctx.FallbackFolder
        if (-not $PreserveSource -or [string]::IsNullOrWhiteSpace($ctx.SourceKey)) {
            $ctx.SourceKey = [string]$ctx.DualSources.DefaultSourceKey
        } else {
            $chosen = Get-SampleDualCollectionByKey -DualSources $ctx.DualSources -SourceKey $ctx.SourceKey
            if ($null -eq $chosen -or (@($chosen.ImagePaths).Count -eq 0 -and [string]::IsNullOrWhiteSpace([string]$chosen.SourceDirectory))) {
                $ctx.SourceKey = [string]$ctx.DualSources.DefaultSourceKey
            }
        }
        & $ctx.UpdateSourceButtons $ctx
        & $ctx.RenderActiveSource $ctx
    }

    $gCtx.OpenLightboxAt = {
        param($ctx, [int]$Idx)
        $paths = @($ctx.ActivePaths)
        if ($paths.Count -eq 0 -or $Idx -lt 0 -or $Idx -ge $paths.Count) { return }
        $ctx.SelectedIndex = $Idx
        $synced = Show-SampleImageLightbox -ImagePaths $paths -InitialIndex $Idx -SourceLabel $ctx.ActiveLabel -RootDir $ctx.RootDir -OwnerForm $ctx.Dialog
        $lvRef = $ctx.ListView
        if ($synced -ge 0 -and $synced -lt $lvRef.Items.Count) {
            $ctx.SelectedIndex = $synced
            $lvRef.SelectedItems.Clear()
            $lvRef.Items[$synced].Selected = $true
            $lvRef.Items[$synced].Focused = $true
            $lvRef.EnsureVisible($synced)
        }
    }

    # 全イベントソースの .Tag に $gCtx をバインド（スコープ非依存）
    $dlg.Tag = $gCtx
    $loadTimer.Tag = $gCtx
    $btnSourceDev.Tag = $gCtx
    $btnSourceImport.Tag = $gCtx
    $cmbSize.Tag = $gCtx
    $btnRefresh.Tag = $gCtx
    $btnOpenFolder.Tag = $gCtx
    $btnClose.Tag = $gCtx
    $lv.Tag = $gCtx

    $loadTimer.Add_Tick({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx) { $sender.Stop(); return }
        $paths = @($ctx.ActivePaths)
        $total = $paths.Count
        $imgList = $ctx.ImageList
        $lvRef = $ctx.ListView

        if ($null -eq $imgList -or $total -eq 0) {
            $sender.Stop()
            return
        }

        if ($null -ne $ctx.AsyncLoader) {
            $batch = $ctx.AsyncLoader.DrainBatch(16)
            if ($null -ne $batch -and $batch.Length -gt 0) {
                $lvRef.BeginUpdate()
                try {
                    [void]$imgList.Handle
                    foreach ($res in $batch) {
                        $ctx.LoadedCount = [int]$ctx.LoadedCount + 1
                        if ($null -ne $res -and $null -ne $res.Bitmap) {
                            try {
                                $imgIdx = $imgList.Images.Count
                                [void]$imgList.Images.Add($res.Bitmap)
                                $idx = [int]$res.Index
                                if ($idx -ge 0 -and $idx -lt $lvRef.Items.Count) {
                                    $lvRef.Items[$idx].ImageIndex = $imgIdx
                                    $fn = [System.IO.Path]::GetFileName([string]$paths[$idx])
                                    if ([int]$res.OriginalWidth -gt 0 -and [int]$res.OriginalHeight -gt 0) {
                                        $lvRef.Items[$idx].ToolTipText = ("{0}`r`n{1}×{2}  |  {3}" -f $fn, [int]$res.OriginalWidth, [int]$res.OriginalHeight, (Format-SampleFileSize ([long]$res.FileSizeBytes)))
                                    } else {
                                        $lvRef.Items[$idx].ToolTipText = ("{0}`r`n{1}" -f $fn, (Format-SampleFileSize ([long]$res.FileSizeBytes)))
                                    }
                                }
                            } finally {
                                if ($imgList.HandleCreated) {
                                    try { $res.Bitmap.Dispose() } catch {}
                                }
                            }
                        }
                    }
                } finally {
                    $lvRef.EndUpdate()
                }
            }

            if ($ctx.AsyncLoader.IsDone -and ([int]$ctx.LoadedCount -ge $total -or ($null -eq $batch -or $batch.Length -eq 0))) {
                $sender.Stop()
                $ctx.LblProgress.Text = ("{0}: {1} 枚 （クリックで拡大 / ←→キーで前後送り）" -f $ctx.ActiveLabel, $total)
            } else {
                $ctx.LblProgress.Text = ("サムネイル読込中... {0} / {1} 枚" -f [Math]::Min($total, [int]$ctx.LoadedCount), $total)
            }
            return
        }

        # フォールバック経路（C#コンパイル不可環境のみ）
        if ([int]$ctx.LoadCursor -ge $total) {
            $sender.Stop()
            $ctx.LblProgress.Text = ("{0}: {1} 枚 （クリックで拡大 / ←→キーで前後送り）" -f $ctx.ActiveLabel, $total)
            return
        }

        $batchEnd = [Math]::Min($total, [int]$ctx.LoadCursor + 4)
        $lvRef.BeginUpdate()
        try {
            [void]$imgList.Handle
            for ($i = [int]$ctx.LoadCursor; $i -lt $batchEnd; $i++) {
                $p = [string]$paths[$i]
                try {
                    $res = New-SampleLetterboxedThumbnail -FilePath $p -ThumbWidth $ctx.ThumbWidth -ThumbHeight $ctx.ThumbHeight
                    if ($null -ne $res -and $null -ne $res.Bitmap) {
                        try {
                            $imgIdx = $imgList.Images.Count
                            [void]$imgList.Images.Add($res.Bitmap)
                            if ($i -lt $lvRef.Items.Count) {
                                $lvRef.Items[$i].ImageIndex = $imgIdx
                                $lvRef.Items[$i].ToolTipText = ("{0}`r`n{1}×{2}  |  {3}" -f [System.IO.Path]::GetFileName($p), $res.OriginalWidth, $res.OriginalHeight, (Format-SampleFileSize $res.FileSizeBytes))
                            }
                        } finally {
                            if ($imgList.HandleCreated) { $res.Bitmap.Dispose() }
                        }
                    }
                } catch {}
            }
        } finally {
            $lvRef.EndUpdate()
        }
        $ctx.LoadCursor = $batchEnd
        if ([int]$ctx.LoadCursor -ge $total) {
            $sender.Stop()
            $ctx.LblProgress.Text = ("{0}: {1} 枚 （クリックで拡大 / ←→キーで前後送り）" -f $ctx.ActiveLabel, $total)
        } else {
            $ctx.LblProgress.Text = ("サムネイル読込中... {0} / {1} 枚" -f $ctx.LoadCursor, $total)
        }
    })

    $btnSourceDev.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx -or $ctx.SourceKey -ieq "Dev") { return }
        $ctx.SourceKey = "Dev"
        $ctx.SelectedIndex = 0
        & $ctx.UpdateSourceButtons $ctx
        & $ctx.RenderActiveSource $ctx
    })

    $btnSourceImport.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx -or $ctx.SourceKey -ieq "Import") { return }
        $ctx.SourceKey = "Import"
        $ctx.SelectedIndex = 0
        & $ctx.UpdateSourceButtons $ctx
        & $ctx.RenderActiveSource $ctx
    })

    $cmbSize.Add_SelectedIndexChanged({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx -or $ctx.SuppressSize) { return }
        switch ($sender.SelectedIndex) {
            0 { $ctx.ThumbWidth = 128; $ctx.ThumbHeight = 96 }
            2 { $ctx.ThumbWidth = 240; $ctx.ThumbHeight = 180 }
            default { $ctx.ThumbWidth = 176; $ctx.ThumbHeight = 132 }
        }
        if ($null -ne $ctx.DualSources) {
            & $ctx.RenderActiveSource $ctx
        }
    })

    $btnRefresh.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { & $ctx.ReloadSources $ctx $true }
    })

    $btnOpenFolder.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx -and -not [string]::IsNullOrWhiteSpace($ctx.ActiveDir) -and (Test-Path -LiteralPath $ctx.ActiveDir -PathType Container)) {
            try { Start-Process "explorer.exe" -ArgumentList "`"$($ctx.ActiveDir)`"" } catch {}
        }
    })

    $btnClose.Add_Click({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) { $ctx.Dialog.Close() }
    })

    $lv.Add_MouseClick({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -eq $ctx -or $e.Button -ne [System.Windows.Forms.MouseButtons]::Left) { return }
        $hit = $sender.HitTest($e.Location)
        if ($null -ne $hit -and $null -ne $hit.Item) {
            & $ctx.OpenLightboxAt $ctx $hit.Item.Index
        }
    })

    $lv.Add_KeyDown({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx -and $e.KeyCode -eq [System.Windows.Forms.Keys]::Enter -and $sender.SelectedIndices.Count -gt 0) {
            & $ctx.OpenLightboxAt $ctx $sender.SelectedIndices[0]
            $e.Handled = $true
            $e.SuppressKeyPress = $true
        }
    })

    $lv.Add_SelectedIndexChanged({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx -and $sender.SelectedIndices.Count -gt 0) {
            $ctx.SelectedIndex = [int]$sender.SelectedIndices[0]
        }
    })

    $dlg.Add_KeyDown({
        param($sender, $e)
        if ($e.KeyCode -eq [System.Windows.Forms.Keys]::Escape) {
            $sender.Close()
            $e.Handled = $true
        }
    })

    $dlg.Add_Shown({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) {
            $ctx.SuppressSize = $false
            & $ctx.ReloadSources $ctx (-not [string]::IsNullOrWhiteSpace($ctx.SourceKey))
        }
    })

    $dlg.Add_FormClosed({
        param($sender, $e)
        $ctx = $sender.Tag
        if ($null -ne $ctx) {
            & $ctx.StopAndDisposeImageList $ctx
        }
    })

    try {
        if ($null -ne $OwnerForm) { [void]$dlg.ShowDialog($OwnerForm) } else { [void]$dlg.ShowDialog() }
    } finally {
        & $gCtx.StopAndDisposeImageList $gCtx
        if ($null -ne $gCtx.AsyncLoader) {
            try { $gCtx.AsyncLoader.Dispose() } catch {}
            $gCtx.AsyncLoader = $null
        }
        $loadTimer.Dispose()
        $dlg.Dispose()
    }

    return @{
        SourceKey     = [string]$gCtx.SourceKey
        SelectedIndex = [int]$gCtx.SelectedIndex
    }
}

