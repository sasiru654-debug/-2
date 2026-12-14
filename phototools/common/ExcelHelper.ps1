#requires -Version 5.1
# ==============================================================================
# ExcelHelper.ps1 - OpenXML直接読み書きによる Excel 管理台帳更新・ベースパス分離・HYPERLINK自動生成 (UTF-8 BOM / CRLF)
# ==============================================================================
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Xml

$script:UseFastXlsxEngine = $false
if (-not ([System.Management.Automation.PSTypeName]'PhotoToolsFastXlsxV3').Type) {
    try {
        $fastXlsxCs = @'
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;

public static class PhotoToolsFastXlsxV3
{
    private static readonly string[] ColCache = BuildColCache(64);

    private static string[] BuildColCache(int count)
    {
        string[] arr = new string[count + 1];
        arr[0] = "";
        for (int i = 1; i <= count; i++)
        {
            arr[i] = GetColNameCore(i);
        }
        return arr;
    }

    private static string GetColNameCore(int colIndex1Based)
    {
        string name = "";
        int n = colIndex1Based;
        while (n > 0)
        {
            int mod = (n - 1) % 26;
            name = (char)(65 + mod) + name;
            n = (n - 1) / 26;
        }
        return name;
    }

    public static string GetColName(int colIndex1Based)
    {
        if (colIndex1Based >= 1 && colIndex1Based < ColCache.Length)
        {
            return ColCache[colIndex1Based];
        }
        return GetColNameCore(colIndex1Based);
    }

    public static int ParseColIndex(string cellRef)
    {
        if (string.IsNullOrEmpty(cellRef)) return 0;
        int sum = 0;
        for (int i = 0; i < cellRef.Length; i++)
        {
            char ch = cellRef[i];
            if (ch >= 'A' && ch <= 'Z')
            {
                sum = sum * 26 + (ch - 64);
            }
            else if (ch >= 'a' && ch <= 'z')
            {
                sum = sum * 26 + (ch - 96);
            }
            else if (ch >= '0' && ch <= '9')
            {
                break;
            }
        }
        return sum;
    }

    public static string SanitizeXmlText(string text)
    {
        return CleanXmlText(text);
    }

    private static string CleanXmlText(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        int len = text.Length;
        bool needsClean = false;
        for (int i = 0; i < len; i++)
        {
            char c = text[i];
            if ((c < 0x20 && c != '\t' && c != '\n' && c != '\r') || c == 0xFFFE || c == 0xFFFF)
            {
                needsClean = true;
                break;
            }
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < len && char.IsLowSurrogate(text[i + 1]))
                {
                    i++;
                }
                else
                {
                    needsClean = true;
                    break;
                }
            }
            else if (char.IsLowSurrogate(c))
            {
                needsClean = true;
                break;
            }
        }
        if (!needsClean) return text;
        StringBuilder sb = new StringBuilder(len);
        for (int i = 0; i < len; i++)
        {
            char c = text[i];
            if ((c < 0x20 && c != '\t' && c != '\n' && c != '\r') || c == 0xFFFE || c == 0xFFFF)
            {
                continue;
            }
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < len && char.IsLowSurrogate(text[i + 1]))
                {
                    sb.Append(c);
                    sb.Append(text[i + 1]);
                    i++;
                }
                continue;
            }
            if (char.IsLowSurrogate(c))
            {
                continue;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string JoinBaseAndRel(string basePath, string relPath)
    {
        string b = (basePath != null) ? basePath.Trim() : "";
        string r = (relPath != null) ? relPath.Trim().TrimStart('\\', '/') : "";
        if (string.IsNullOrEmpty(b) || string.IsNullOrEmpty(r)) return "";
        if (b.EndsWith("\\")) return b + r;
        return b + "\\" + r;
    }

    private static string BuildHyperlinkFormula(string baseColLetter, string relColLetter, string rowNum)
    {
        string bRef = baseColLetter + rowNum;
        string rRef = relColLetter + rowNum;
        string combinedExpr = "IF(RIGHT(" + bRef + ",1)=\"\\\"," + bRef + "," + bRef + "&\"\\\")&" + rRef;
        return "IF(AND(" + bRef + "<>\"\"," + rRef + "<>\"\"),HYPERLINK(" + combinedExpr + "," + combinedExpr + "),\"\")";
    }

    public static string[][] ReadRows(string xlsxPath)
    {
        List<string[]> rows = new List<string[]>();
        using (FileStream fs = File.Open(xlsxPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            List<string> sharedStrings = new List<string>();
            ZipArchiveEntry ssEnt = zip.GetEntry("xl/sharedStrings.xml");
            if (ssEnt != null)
            {
                XmlReaderSettings ssSettings = new XmlReaderSettings();
                ssSettings.IgnoreWhitespace = false;
                ssSettings.DtdProcessing = DtdProcessing.Prohibit;
                ssSettings.CheckCharacters = false;
                using (Stream ssStream = ssEnt.Open())
                using (XmlReader xr = XmlReader.Create(ssStream, ssSettings))
                {
                    StringBuilder sb = new StringBuilder();
                    bool inSi = false;
                    bool inT = false;
                    bool inRPh = false;
                    while (xr.Read())
                    {
                        if (xr.NodeType == XmlNodeType.Element)
                        {
                            string ln = xr.LocalName;
                            if (ln == "si")
                            {
                                sb.Length = 0;
                                if (xr.IsEmptyElement)
                                {
                                    sharedStrings.Add("");
                                }
                                else
                                {
                                    inSi = true;
                                }
                            }
                            else if (inSi && ln == "rPh")
                            {
                                if (!xr.IsEmptyElement) inRPh = true;
                            }
                            else if (inSi && !inRPh && ln == "t")
                            {
                                if (!xr.IsEmptyElement) inT = true;
                            }
                        }
                        else if (inT && (xr.NodeType == XmlNodeType.Text || xr.NodeType == XmlNodeType.Whitespace || xr.NodeType == XmlNodeType.SignificantWhitespace || xr.NodeType == XmlNodeType.CDATA))
                        {
                            sb.Append(xr.Value);
                        }
                        else if (xr.NodeType == XmlNodeType.EndElement)
                        {
                            string ln = xr.LocalName;
                            if (ln == "t") inT = false;
                            else if (ln == "rPh") inRPh = false;
                            else if (ln == "si")
                            {
                                sharedStrings.Add(sb.ToString());
                                inSi = false;
                                inT = false;
                                inRPh = false;
                            }
                        }
                    }
                }
            }

            ZipArchiveEntry sheetEnt = zip.GetEntry("xl/worksheets/sheet1.xml");
            if (sheetEnt == null) return rows.ToArray();

            XmlReaderSettings shSettings = new XmlReaderSettings();
            shSettings.IgnoreWhitespace = false;
            shSettings.DtdProcessing = DtdProcessing.Prohibit;
            shSettings.CheckCharacters = false;
            using (Stream shStream = sheetEnt.Open())
            using (XmlReader xr = XmlReader.Create(shStream, shSettings))
            {
                Dictionary<int, string> rowMap = new Dictionary<int, string>();
                StringBuilder cellSb = new StringBuilder();
                int maxCol = 0;
                int curCol = 0;
                string curType = "";
                bool inRow = false;
                bool inCell = false;
                bool inVal = false;
                bool inT = false;

                while (xr.Read())
                {
                    if (xr.NodeType == XmlNodeType.Element)
                    {
                        string ln = xr.LocalName;
                        if (ln == "row")
                        {
                            rowMap.Clear();
                            maxCol = 0;
                            curCol = 0;
                            if (xr.IsEmptyElement)
                            {
                                rows.Add(new string[0]);
                            }
                            else
                            {
                                inRow = true;
                            }
                        }
                        else if (inRow && ln == "c")
                        {
                            string rAttr = xr.GetAttribute("r");
                            if (!string.IsNullOrEmpty(rAttr))
                            {
                                curCol = ParseColIndex(rAttr);
                            }
                            else
                            {
                                curCol++;
                            }
                            if (curCol > maxCol) maxCol = curCol;
                            string tAttr = xr.GetAttribute("t");
                            curType = (tAttr != null) ? tAttr : "";
                            cellSb.Length = 0;
                            inVal = false;
                            inT = false;
                            if (xr.IsEmptyElement)
                            {
                                rowMap[curCol] = "";
                            }
                            else
                            {
                                inCell = true;
                            }
                        }
                        else if (inCell && ln == "v")
                        {
                            if (!xr.IsEmptyElement) inVal = true;
                        }
                        else if (inCell && ln == "t")
                        {
                            if (!xr.IsEmptyElement) inT = true;
                        }
                    }
                    else if (inCell && (inVal || inT) && (xr.NodeType == XmlNodeType.Text || xr.NodeType == XmlNodeType.Whitespace || xr.NodeType == XmlNodeType.SignificantWhitespace || xr.NodeType == XmlNodeType.CDATA))
                    {
                        cellSb.Append(xr.Value);
                    }
                    else if (xr.NodeType == XmlNodeType.EndElement)
                    {
                        string ln = xr.LocalName;
                        if (ln == "v")
                        {
                            inVal = false;
                        }
                        else if (ln == "t")
                        {
                            inT = false;
                        }
                        else if (ln == "c" && inCell)
                        {
                            string val = cellSb.ToString();
                            if (curType == "s")
                            {
                                int ssIdx;
                                if (int.TryParse(val, out ssIdx) && ssIdx >= 0 && ssIdx < sharedStrings.Count)
                                {
                                    val = sharedStrings[ssIdx];
                                }
                                else
                                {
                                    val = "";
                                }
                            }
                            rowMap[curCol] = val;
                            inCell = false;
                            inVal = false;
                            inT = false;
                        }
                        else if (ln == "row" && inRow)
                        {
                            string[] arr = new string[maxCol];
                            for (int c = 1; c <= maxCol; c++)
                            {
                                string v;
                                arr[c - 1] = rowMap.TryGetValue(c, out v) ? v : "";
                            }
                            rows.Add(arr);
                            inRow = false;
                        }
                    }
                }
            }
        }
        return rows.ToArray();
    }

    public static void WriteRows(string tempPath, object[] rows, string contentTypes, string rootRels, string workbook, string wbRels, string styles)
    {
        UTF8Encoding utf8NoBom = new UTF8Encoding(false, false);
        int[] widths = new int[] { 13, 10, 24, 22, 18, 18, 28, 14, 14, 34, 32, 32, 26, 20, 24, 24, 24, 10, 20, 38, 38, 38 };

        // ヘッダー行からリンク列とベース/相対パス列の対応関係を検出 (1-based)
        int relCol = -1;
        int impCol = -1;
        int devCol = -1;
        int rawCol = -1;
        Dictionary<int, int> linkColToBaseCol = new Dictionary<int, int>();

        if (rows != null && rows.Length > 0)
        {
            IEnumerable hVals = rows[0] as IEnumerable;
            if (hVals != null && !(rows[0] is string))
            {
                List<string> headerNames = new List<string>();
                foreach (object hObj in hVals)
                {
                    headerNames.Add((hObj != null) ? hObj.ToString().Trim() : "");
                }
                for (int i = 0; i < headerNames.Count; i++)
                {
                    string hn = headerNames[i];
                    int col1 = i + 1;
                    if (hn == "相対パス") relCol = col1;
                    else if (hn == "取込フォルダ") impCol = col1;
                    else if (hn == "現像後フォルダ") devCol = col1;
                    else if (hn == "RAWフォルダ") rawCol = col1;
                }
                if (relCol > 0)
                {
                    for (int i = 0; i < headerNames.Count; i++)
                    {
                        string hn = headerNames[i];
                        int col1 = i + 1;
                        if (hn == "取込リンク" && impCol > 0) linkColToBaseCol[col1] = impCol;
                        else if (hn == "現像後リンク" && devCol > 0) linkColToBaseCol[col1] = devCol;
                        else if (hn == "RAWリンク" && rawCol > 0) linkColToBaseCol[col1] = rawCol;
                    }
                }
            }
        }

        string relColLetter = (relCol > 0) ? GetColName(relCol) : "";

        using (FileStream fs = File.Open(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            WriteZipTextEntry(zip, "[Content_Types].xml", contentTypes, utf8NoBom);
            WriteZipTextEntry(zip, "_rels/.rels", rootRels, utf8NoBom);
            WriteZipTextEntry(zip, "xl/workbook.xml", workbook, utf8NoBom);
            WriteZipTextEntry(zip, "xl/_rels/workbook.xml.rels", wbRels, utf8NoBom);
            WriteZipTextEntry(zip, "xl/styles.xml", styles, utf8NoBom);

            ZipArchiveEntry sheetEnt = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
            XmlWriterSettings xwSettings = new XmlWriterSettings();
            xwSettings.Encoding = utf8NoBom;
            xwSettings.OmitXmlDeclaration = false;
            xwSettings.Indent = false;
            xwSettings.CheckCharacters = false;

            using (Stream shStream = sheetEnt.Open())
            using (XmlWriter xw = XmlWriter.Create(shStream, xwSettings))
            {
                const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
                const string xmlNs = "http://www.w3.org/XML/1998/namespace";
                xw.WriteStartDocument(true);
                xw.WriteStartElement("worksheet", ns);
                xw.WriteStartElement("cols", ns);
                for (int w = 0; w < widths.Length; w++)
                {
                    string colNum = (w + 1).ToString();
                    xw.WriteStartElement("col", ns);
                    xw.WriteAttributeString("min", colNum);
                    xw.WriteAttributeString("max", colNum);
                    xw.WriteAttributeString("width", widths[w].ToString());
                    xw.WriteAttributeString("customWidth", "1");
                    xw.WriteEndElement();
                }
                xw.WriteEndElement();

                xw.WriteStartElement("sheetData", ns);
                if (rows != null)
                {
                    List<string> rowCells = new List<string>(24);
                    for (int r = 0; r < rows.Length; r++)
                    {
                        string rowNum = (r + 1).ToString();
                        string defaultStyleId = (r == 0) ? "1" : "2";
                        xw.WriteStartElement("row", ns);
                        xw.WriteAttributeString("r", rowNum);

                        IEnumerable vals = rows[r] as IEnumerable;
                        if (vals != null && !(rows[r] is string))
                        {
                            rowCells.Clear();
                            foreach (object cellObj in vals)
                            {
                                rowCells.Add((cellObj != null) ? CleanXmlText(cellObj.ToString()) : "");
                            }

                            string relVal = (r > 0 && relCol > 0 && relCol <= rowCells.Count) ? rowCells[relCol - 1] : "";

                            for (int i = 0; i < rowCells.Count; i++)
                            {
                                int c = i + 1;
                                string colRef = GetColName(c) + rowNum;
                                int baseColIdx;
                                if (r > 0 && linkColToBaseCol.TryGetValue(c, out baseColIdx))
                                {
                                    string baseVal = (baseColIdx > 0 && baseColIdx <= rowCells.Count) ? rowCells[baseColIdx - 1] : "";
                                    string cachedLink = JoinBaseAndRel(baseVal, relVal);
                                    string formulaStr = BuildHyperlinkFormula(GetColName(baseColIdx), relColLetter, rowNum);
                                    string linkStyleId = !string.IsNullOrEmpty(cachedLink) ? "3" : "2";

                                    xw.WriteStartElement("c", ns);
                                    xw.WriteAttributeString("r", colRef);
                                    xw.WriteAttributeString("s", linkStyleId);
                                    xw.WriteAttributeString("t", "str");
                                    xw.WriteStartElement("f", ns);
                                    xw.WriteString(formulaStr);
                                    xw.WriteEndElement();
                                    xw.WriteStartElement("v", ns);
                                    xw.WriteString(CleanXmlText(cachedLink));
                                    xw.WriteEndElement();
                                    xw.WriteEndElement();
                                }
                                else
                                {
                                    string valStr = rowCells[i];
                                    xw.WriteStartElement("c", ns);
                                    xw.WriteAttributeString("r", colRef);
                                    xw.WriteAttributeString("s", defaultStyleId);
                                    xw.WriteAttributeString("t", "inlineStr");
                                    xw.WriteStartElement("is", ns);
                                    xw.WriteStartElement("t", ns);
                                    xw.WriteAttributeString("xml", "space", xmlNs, "preserve");
                                    xw.WriteString(valStr);
                                    xw.WriteEndElement();
                                    xw.WriteEndElement();
                                    xw.WriteEndElement();
                                }
                            }
                        }
                        xw.WriteEndElement();
                    }
                }
                xw.WriteEndElement();
                xw.WriteEndElement();
                xw.WriteEndDocument();
            }
        }
    }

    private static void WriteZipTextEntry(ZipArchive zip, string entryName, string content, Encoding enc)
    {
        ZipArchiveEntry ent = zip.CreateEntry(entryName, CompressionLevel.Fastest);
        using (Stream s = ent.Open())
        using (StreamWriter sw = new StreamWriter(s, enc))
        {
            sw.Write(content);
        }
    }
}
'@
        Add-Type -ReferencedAssemblies @("System.Xml", "System.IO.Compression", "System.IO.Compression.FileSystem") -TypeDefinition $fastXlsxCs -ErrorAction Stop
    } catch {}
}
if ($null -ne ([System.Management.Automation.PSTypeName]'PhotoToolsFastXlsxV3').Type) {
    $script:UseFastXlsxEngine = $true
}

function Get-PhotoLedgerHeaders {
    return @(
        "撮影日",
        "撮影区分",
        "催事・場所名",
        "衣装・キャラ名",
        "モデル名",
        "Xアカウント",
        "X_URL",
        "複数フォルダ",
        "データ送付状況",
        "コメント",
        "MEGAリンク",
        "ギガファイル便リンク",
        "相対パス",
        "フォルダ名",
        "取込フォルダ",
        "現像後フォルダ",
        "RAWフォルダ",
        "人物連番",
        "最終更新日時",
        "取込リンク",
        "現像後リンク",
        "RAWリンク"
    )
}

function Normalize-LedgerDirPath {
    param([string]$Path)
    if ([string]::IsNullOrWhiteSpace($Path)) { return "" }
    $p = ($Path.Trim() -replace '/', '\')
    if ($p -match '^[A-Za-z]:\\?$') {
        return ($p.Substring(0, 2) + '\')
    }
    return $p.TrimEnd('\')
}

function Join-LedgerBaseAndRelPath {
    param(
        [string]$BasePath,
        [string]$RelPath
    )
    $b = Normalize-LedgerDirPath $BasePath
    $r = if ([string]::IsNullOrWhiteSpace($RelPath)) { "" } else { ($RelPath.Trim() -replace '/', '\').Trim('\') }
    if ([string]::IsNullOrWhiteSpace($b) -or [string]::IsNullOrWhiteSpace($r)) { return "" }
    if ($b.EndsWith('\')) { return ($b + $r) }
    return ($b + '\' + $r)
}

function Split-LedgerArchivePrefixFromRelPath {
    param([string]$RelPath)
    $r = if ([string]::IsNullOrWhiteSpace($RelPath)) { "" } else { ($RelPath.Trim() -replace '/', '\').Trim('\') }
    if ([string]::IsNullOrWhiteSpace($r)) {
        return @{ ArchivePrefix = ""; CleanRelPath = "" }
    }
    if ($r -match '^(\d{4}年(?:\\\d+期)?)\\(\d{4}[-_.]?\d{2}[-_.]?\d{2}.*)$') {
        return @{
            ArchivePrefix = $Matches[1].Trim('\')
            CleanRelPath  = $Matches[2].Trim('\')
        }
    }
    return @{ ArchivePrefix = ""; CleanRelPath = $r }
}

function ConvertTo-LedgerBasePath {
    param(
        [string]$FullOrBasePath,
        [string]$RelPath
    )
    $p = Normalize-LedgerDirPath $FullOrBasePath
    if ([string]::IsNullOrWhiteSpace($p)) { return "" }
    $r = if ([string]::IsNullOrWhiteSpace($RelPath)) { "" } else { ($RelPath.Trim() -replace '/', '\').Trim('\') }
    if ([string]::IsNullOrWhiteSpace($r)) { return $p }

    $suffix = '\' + $r
    if ($p.Length -gt $suffix.Length -and $p.EndsWith($suffix, [System.StringComparison]::OrdinalIgnoreCase)) {
        $stripped = $p.Substring(0, $p.Length - $suffix.Length)
        return (Normalize-LedgerDirPath $stripped)
    }
    return $p
}

function Get-LedgerCfgPath {
    param(
        [hashtable]$Config = @{},
        [string[]]$Keys = @()
    )
    if ($null -eq $Config) { return "" }
    foreach ($k in $Keys) {
        if ($Config.ContainsKey($k) -and -not [string]::IsNullOrWhiteSpace([string]$Config[$k])) {
            return (Normalize-LedgerDirPath ([string]$Config[$k]))
        }
        if ($Config.ContainsKey("Paths") -and ($Config["Paths"] -is [System.Collections.IDictionary]) -and $Config["Paths"].ContainsKey($k) -and -not [string]::IsNullOrWhiteSpace([string]$Config["Paths"][$k])) {
            return (Normalize-LedgerDirPath ([string]$Config["Paths"][$k]))
        }
    }
    return ""
}

function Test-LedgerPathUnderRoot {
    param([string]$TargetPath, [string]$BaseRoot)
    $t = Normalize-LedgerDirPath $TargetPath
    $b = Normalize-LedgerDirPath $BaseRoot
    if ([string]::IsNullOrWhiteSpace($t) -or [string]::IsNullOrWhiteSpace($b)) { return $false }
    if ($t -ieq $b) { return $true }
    $pfx = if ($b.EndsWith('\')) { $b } else { $b + '\' }
    return $t.StartsWith($pfx, [System.StringComparison]::OrdinalIgnoreCase)
}

function ConvertTo-ExcelColName {
    param([int]$ColIndex1Based)
    if ($script:UseFastXlsxEngine) { return [PhotoToolsFastXlsxV3]::GetColName($ColIndex1Based) }
    $name = ""
    $n = $ColIndex1Based
    while ($n -gt 0) {
        $mod = ($n - 1) % 26
        $name = [char](65 + $mod) + $name
        $n = [Math]::Floor(($n - 1) / 26)
    }
    return $name
}

function ConvertFrom-ExcelColName {
    param([string]$CellRef)
    if ($script:UseFastXlsxEngine) { return [PhotoToolsFastXlsxV3]::ParseColIndex($CellRef) }
    if ($CellRef -match '^([A-Za-z]+)') {
        $letters = $Matches[1].ToUpperInvariant()
        $sum = 0
        for ($i = 0; $i -lt $letters.Length; $i++) {
            $sum = ($sum * 26) + ([int][char]$letters[$i] - 64)
        }
        return $sum
    }
    return 0
}

function Escape-XmlText {
    param([string]$Text)
    if ($null -eq $Text) { return "" }
    $clean = ""
    if ($script:UseFastXlsxEngine) {
        $clean = [PhotoToolsFastXlsxV3]::SanitizeXmlText($Text)
    } else {
        $sbClean = New-Object System.Text.StringBuilder($Text.Length)
        for ($i = 0; $i -lt $Text.Length; $i++) {
            $ch = $Text[$i]
            $code = [int]$ch
            if (($code -lt 0x20 -and $code -ne 0x09 -and $code -ne 0x0A -and $code -ne 0x0D) -or $code -eq 0xFFFE -or $code -eq 0xFFFF) {
                continue
            }
            if ([char]::IsHighSurrogate($ch)) {
                if (($i + 1) -lt $Text.Length -and [char]::IsLowSurrogate($Text[$i + 1])) {
                    [void]$sbClean.Append($ch)
                    [void]$sbClean.Append($Text[$i + 1])
                    $i++
                }
                continue
            }
            if ([char]::IsLowSurrogate($ch)) { continue }
            [void]$sbClean.Append($ch)
        }
        $clean = $sbClean.ToString()
    }
    return [System.Security.SecurityElement]::Escape($clean)
}

function Read-XlsxRows {
    param([string]$XlsxPath)
    if ([string]::IsNullOrWhiteSpace($XlsxPath) -or -not (Test-Path -LiteralPath $XlsxPath)) { return @() }
    if ($script:UseFastXlsxEngine) {
        return ([object[]][PhotoToolsFastXlsxV3]::ReadRows($XlsxPath))
    }

    $rows = New-Object System.Collections.ArrayList
    $fs = [System.IO.File]::Open($XlsxPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
    try {
        $zip = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Read)
        try {
            $sharedStrings = New-Object System.Collections.Generic.List[string]
            $ssEntry = $zip.GetEntry("xl/sharedStrings.xml")
            if ($null -ne $ssEntry) {
                $sr = New-Object System.IO.StreamReader($ssEntry.Open(), [System.Text.Encoding]::UTF8)
                $ssXml = [xml]$sr.ReadToEnd()
                $sr.Dispose()
                foreach ($si in $ssXml.sst.si) {
                    if ($null -ne $si.t) {
                        if ($si.t -is [string]) { $sharedStrings.Add($si.t) }
                        else { $sharedStrings.Add([string]$si.t.InnerText) }
                    } elseif ($null -ne $si.r) {
                        $sb = New-Object System.Text.StringBuilder
                        foreach ($run in $si.r) {
                            if ($null -ne $run.t) {
                                if ($run.t -is [string]) { [void]$sb.Append($run.t) }
                                else { [void]$sb.Append([string]$run.t.InnerText) }
                            }
                        }
                        $sharedStrings.Add($sb.ToString())
                    } else {
                        $sharedStrings.Add("")
                    }
                }
            }

            $sheetEntry = $zip.GetEntry("xl/worksheets/sheet1.xml")
            if ($null -eq $sheetEntry) { return @() }
            $sr2 = New-Object System.IO.StreamReader($sheetEntry.Open(), [System.Text.Encoding]::UTF8)
            $sheetXml = [xml]$sr2.ReadToEnd()
            $sr2.Dispose()

            $nsMgr = New-Object System.Xml.XmlNamespaceManager($sheetXml.NameTable)
            $nsMgr.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")
            $rowNodes = $sheetXml.SelectNodes("//x:sheetData/x:row", $nsMgr)

            foreach ($rNode in $rowNodes) {
                $rowMap = @{}
                $maxCol = 0
                $cNodes = $rNode.SelectNodes("x:c", $nsMgr)
                foreach ($cNode in $cNodes) {
                    $ref = $cNode.GetAttribute("r")
                    $colIdx = ConvertFrom-ExcelColName $ref
                    if ($colIdx -gt $maxCol) { $maxCol = $colIdx }
                    $tAttr = $cNode.GetAttribute("t")
                    $val = ""
                    if ($tAttr -eq "s") {
                        $vNode = $cNode.SelectSingleNode("x:v", $nsMgr)
                        if ($null -ne $vNode) {
                            $idx = [int]$vNode.InnerText
                            if ($idx -ge 0 -and $idx -lt $sharedStrings.Count) {
                                $val = $sharedStrings[$idx]
                            }
                        }
                    } elseif ($tAttr -eq "inlineStr") {
                        $tNode = $cNode.SelectSingleNode("x:is/x:t", $nsMgr)
                        if ($null -ne $tNode) { $val = $tNode.InnerText }
                    } else {
                        $vNode = $cNode.SelectSingleNode("x:v", $nsMgr)
                        if ($null -ne $vNode) { $val = $vNode.InnerText }
                    }
                    $rowMap[$colIdx] = $val
                }
                $arr = New-Object string[] $maxCol
                for ($c = 1; $c -le $maxCol; $c++) {
                    if ($rowMap.ContainsKey($c)) { $arr[$c - 1] = $rowMap[$c] }
                    else { $arr[$c - 1] = "" }
                }
                [void]$rows.Add($arr)
            }
        } finally {
            $zip.Dispose()
        }
    } finally {
        $fs.Dispose()
    }
    return ([object[]]$rows.ToArray())
}

function Get-PhotoLedgerViewerCopyPath {
    param([string]$XlsxPath)
    if ([string]::IsNullOrWhiteSpace($XlsxPath)) { return "" }
    $dir  = Split-Path -Parent $XlsxPath
    $base = [System.IO.Path]::GetFileNameWithoutExtension($XlsxPath)
    $ext  = [System.IO.Path]::GetExtension($XlsxPath)
    if ([string]::IsNullOrWhiteSpace($ext)) { $ext = ".xlsx" }
    if ($base.EndsWith("_閲覧用", [System.StringComparison]::OrdinalIgnoreCase)) { return "" }
    $viewerName = "${base}_閲覧用${ext}"
    if ([string]::IsNullOrWhiteSpace($dir)) { return $viewerName }
    return (Join-Path $dir $viewerName)
}

function Invoke-WithPhotoLedgerLock {
    param(
        [Parameter(Mandatory = $true)][string]$XlsxPath,
        [Parameter(Mandatory = $true)][scriptblock]$ScriptBlock,
        [int]$TimeoutMs = 15000
    )
    $normKey = $XlsxPath
    try { $normKey = [System.IO.Path]::GetFullPath($XlsxPath).ToLowerInvariant() } catch { $normKey = $XlsxPath.ToLowerInvariant() }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($normKey)
        $hashBytes = $sha.ComputeHash($bytes)
        $hashHex = ([BitConverter]::ToString($hashBytes)).Replace("-", "").Substring(0, 16)
    } finally {
        $sha.Dispose()
    }

    $mutexName = "Local\PhotoToolsLedger_$hashHex"
    $mutex = $null
    $acquired = $false
    try {
        $mutex = New-Object System.Threading.Mutex($false, $mutexName)
        try {
            $acquired = $mutex.WaitOne($TimeoutMs)
        } catch [System.Threading.AbandonedMutexException] {
            $acquired = $true
        }
        if (-not $acquired) {
            throw "別の PhotoTools 処理がExcel台帳を更新中のため待機タイムアウトしました。しばらく待ってから再実行してください: $XlsxPath"
        }
        return (& $ScriptBlock)
    } finally {
        if ($acquired -and $null -ne $mutex) {
            try { $mutex.ReleaseMutex() } catch { }
        }
        if ($null -ne $mutex) {
            try { $mutex.Dispose() } catch { }
        }
    }
}

function Sync-PhotoLedgerViewerCopy {
    param([string]$XlsxPath)
    if ([string]::IsNullOrWhiteSpace($XlsxPath) -or -not (Test-Path -LiteralPath $XlsxPath)) { return $false }
    $viewerPath = Get-PhotoLedgerViewerCopyPath -XlsxPath $XlsxPath
    if ([string]::IsNullOrWhiteSpace($viewerPath)) { return $false }

    $tmpViewer = $viewerPath + ".tmp_" + [Guid]::NewGuid().ToString("N")
    try {
        [System.IO.File]::Copy($XlsxPath, $tmpViewer, $true)
        for ($i = 1; $i -le 3; $i++) {
            try {
                Move-Item -LiteralPath $tmpViewer -Destination $viewerPath -Force -ErrorAction Stop
                return $true
            } catch {
                if ($i -lt 3) { Start-Sleep -Milliseconds (150 * $i) }
            }
        }
        return $false
    } catch {
        return $false
    } finally {
        if (Test-Path -LiteralPath $tmpViewer) {
            Remove-Item -LiteralPath $tmpViewer -Force -ErrorAction SilentlyContinue
        }
    }
}

function Write-XlsxRows {
    param(
        [string]$XlsxPath,
        [object]$Rows,
        [switch]$SkipViewerCopy,
        [int]$MaxLockRetries = 10
    )
    if ($MaxLockRetries -lt 1) { $MaxLockRetries = 1 }
    $rowItems = New-Object System.Collections.ArrayList
    if ($null -ne $Rows) {
        foreach ($rItem in $Rows) {
            [void]$rowItems.Add($rItem)
        }
    }
    $parentDir = Split-Path -Parent $XlsxPath
    if (-not [string]::IsNullOrWhiteSpace($parentDir) -and -not (Test-Path -LiteralPath $parentDir)) {
        New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    }

    $tempPath = $XlsxPath + ".tmp_" + [Guid]::NewGuid().ToString("N")
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false, $false)

    $contentTypes = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
  <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
  <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
</Types>
'@

    $rootRels = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
</Relationships>
'@

    $workbook = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
  <fileSharing readOnlyRecommended="1"/>
  <sheets>
    <sheet name="写真管理一覧" sheetId="1" r:id="rId1"/>
  </sheets>
  <calcPr calcId="191029" fullCalcOnLoad="1"/>
</workbook>
'@

    $wbRels = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
  <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>
'@

    $styles = @'
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <fonts count="3">
    <font><sz val="11"/><name val="Yu Gothic UI"/></font>
    <font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Yu Gothic UI"/></font>
    <font><u/><sz val="11"/><color rgb="FF0563C1"/><name val="Yu Gothic UI"/></font>
  </fonts>
  <fills count="3">
    <fill><patternFill patternType="none"/></fill>
    <fill><patternFill patternType="gray125"/></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FF2B579A"/><bgColor indexed="64"/></patternFill></fill>
  </fills>
  <borders count="2">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border>
      <left style="thin"><color rgb="FFD9D9D9"/></left>
      <right style="thin"><color rgb="FFD9D9D9"/></right>
      <top style="thin"><color rgb="FFD9D9D9"/></top>
      <bottom style="thin"><color rgb="FFD9D9D9"/></bottom>
      <diagonal/>
    </border>
  </borders>
  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
  <cellXfs count="4">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
    <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1"/>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment wrapText="1" vertical="top"/></xf>
    <xf numFmtId="0" fontId="2" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment wrapText="1" vertical="top"/></xf>
  </cellXfs>
</styleSheet>
'@

    if ($script:UseFastXlsxEngine) {
        [PhotoToolsFastXlsxV3]::WriteRows($tempPath, ([object[]]$rowItems.ToArray()), $contentTypes, $rootRels, $workbook, $wbRels, $styles)
    } else {
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.AppendLine('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>')
        [void]$sb.AppendLine('<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">')
        [void]$sb.AppendLine('  <cols>')
        $widths = @(13, 10, 24, 22, 18, 18, 28, 14, 14, 34, 32, 32, 26, 20, 24, 24, 24, 10, 20, 38, 38, 38)
        for ($w = 0; $w -lt $widths.Count; $w++) {
            $colNum = $w + 1
            [void]$sb.AppendLine("    <col min=`"$colNum`" max=`"$colNum`" width=`"$($widths[$w])`" customWidth=`"1`"/>")
        }
        [void]$sb.AppendLine('  </cols>')
        [void]$sb.AppendLine('  <sheetData>')

        $colNameCache = New-Object string[] 64
        for ($ci = 0; $ci -lt 64; $ci++) { $colNameCache[$ci] = ConvertTo-ExcelColName ($ci + 1) }

        # ヘッダー行からリンク列とベース/相対パス列を検出 (0-based)
        $relColIdx = -1; $impColIdx = -1; $devColIdx = -1; $rawColIdx = -1
        $linkColMap = @{}
        if ($rowItems.Count -gt 0) {
            $hRow = $rowItems[0]
            for ($hi = 0; $hi -lt $hRow.Count; $hi++) {
                $hn = ([string]$hRow[$hi]).Trim()
                if ($hn -eq "相対パス") { $relColIdx = $hi }
                elseif ($hn -eq "取込フォルダ") { $impColIdx = $hi }
                elseif ($hn -eq "現像後フォルダ") { $devColIdx = $hi }
                elseif ($hn -eq "RAWフォルダ") { $rawColIdx = $hi }
            }
            if ($relColIdx -ge 0) {
                for ($hi = 0; $hi -lt $hRow.Count; $hi++) {
                    $hn = ([string]$hRow[$hi]).Trim()
                    if ($hn -eq "取込リンク" -and $impColIdx -ge 0) { $linkColMap[$hi] = $impColIdx }
                    elseif ($hn -eq "現像後リンク" -and $devColIdx -ge 0) { $linkColMap[$hi] = $devColIdx }
                    elseif ($hn -eq "RAWリンク" -and $rawColIdx -ge 0) { $linkColMap[$hi] = $rawColIdx }
                }
            }
        }
        $relColLetter = if ($relColIdx -ge 0) { $colNameCache[$relColIdx] } else { "" }

        for ($r = 0; $r -lt $rowItems.Count; $r++) {
            $rowNum = $r + 1
            $styleId = if ($r -eq 0) { "1" } else { "2" }
            [void]$sb.AppendLine("    <row r=`"$rowNum`">")
            $vals = $rowItems[$r]
            $relVal = if ($r -gt 0 -and $relColIdx -ge 0 -and $relColIdx -lt $vals.Count) { [string]$vals[$relColIdx] } else { "" }
            for ($c = 0; $c -lt $vals.Count; $c++) {
                $cName = if ($c -lt 64) { $colNameCache[$c] } else { ConvertTo-ExcelColName ($c + 1) }
                $colRef = $cName + $rowNum
                if ($r -gt 0 -and $linkColMap.ContainsKey($c)) {
                    $bIdx = [int]$linkColMap[$c]
                    $bLetter = if ($bIdx -lt 64) { $colNameCache[$bIdx] } else { ConvertTo-ExcelColName ($bIdx + 1) }
                    $bVal = if ($bIdx -ge 0 -and $bIdx -lt $vals.Count) { [string]$vals[$bIdx] } else { "" }
                    $cached = Join-LedgerBaseAndRelPath -BasePath $bVal -RelPath $relVal
                    $bRef = "$bLetter$rowNum"
                    $rRef = "$relColLetter$rowNum"
                    $combExpr = "IF(RIGHT($bRef,1)=`"\`",$bRef,$bRef&`"\`")&$rRef"
                    $fText = "IF(AND($bRef<>`"`",$rRef<>`"`"),HYPERLINK($combExpr,$combExpr),`"`")"
                    $escF = Escape-XmlText $fText
                    $escV = Escape-XmlText $cached
                    $lStyle = if (-not [string]::IsNullOrWhiteSpace($cached)) { "3" } else { "2" }
                    [void]$sb.AppendLine("      <c r=`"$colRef`" s=`"$lStyle`" t=`"str`"><f>$escF</f><v>$escV</v></c>")
                } else {
                    $valStr = [string]$vals[$c]
                    $escaped = Escape-XmlText $valStr
                    [void]$sb.AppendLine("      <c r=`"$colRef`" s=`"$styleId`" t=`"inlineStr`"><is><t xml:space=`"preserve`">$escaped</t></is></c>")
                }
            }
            [void]$sb.AppendLine('    </row>')
        }

        [void]$sb.AppendLine('  </sheetData>')
        [void]$sb.AppendLine('</worksheet>')

        $fs = [System.IO.File]::Open($tempPath, [System.IO.FileMode]::Create)
        try {
            $zip = New-Object System.IO.Compression.ZipArchive($fs, [System.IO.Compression.ZipArchiveMode]::Create)
            try {
                $entries = @{
                    "[Content_Types].xml"        = $contentTypes
                    "_rels/.rels"                = $rootRels
                    "xl/workbook.xml"            = $workbook
                    "xl/_rels/workbook.xml.rels" = $wbRels
                    "xl/styles.xml"              = $styles
                    "xl/worksheets/sheet1.xml"   = $sb.ToString()
                }
                foreach ($k in $entries.Keys) {
                    $ent = $zip.CreateEntry($k, [System.IO.Compression.CompressionLevel]::Fastest)
                    $sw = New-Object System.IO.StreamWriter($ent.Open(), $utf8NoBom)
                    $sw.Write($entries[$k])
                    $sw.Dispose()
                }
            } finally {
                $zip.Dispose()
            }
        } finally {
            $fs.Dispose()
        }
    }

    $lastErr = $null
    $replaced = $false
    for ($attempt = 1; $attempt -le $MaxLockRetries; $attempt++) {
        try {
            if (Test-Path -LiteralPath $XlsxPath) {
                Copy-Item -LiteralPath $XlsxPath -Destination ($XlsxPath + ".bak") -Force -ErrorAction SilentlyContinue
            }
            Move-Item -LiteralPath $tempPath -Destination $XlsxPath -Force -ErrorAction Stop
            $replaced = $true
            break
        } catch {
            $lastErr = $_.Exception.Message
            if ($attempt -lt $MaxLockRetries) {
                $waitMs = [Math]::Min(1200, 250 * $attempt)
                Start-Sleep -Milliseconds $waitMs
            }
        }
    }

    if (-not $replaced) {
        if (Test-Path -LiteralPath $tempPath) {
            Remove-Item -LiteralPath $tempPath -Force -ErrorAction SilentlyContinue
        }
        $viewerHint = Get-PhotoLedgerViewerCopyPath -XlsxPath $XlsxPath
        $hintPart = if (-not [string]::IsNullOrWhiteSpace($viewerHint)) { "（閲覧・検索は自動生成される閲覧用コピー「$(Split-Path -Leaf $viewerHint)」または読み取り専用で開くことを推奨します）" } else { "" }
        throw "Excel台帳ファイルの更新に失敗しました（Excelで編集モードのまま開かれている可能性があります。${MaxLockRetries}回待機リトライしましたがロック解除されませんでした）${hintPart}: $XlsxPath ($lastErr)"
    }

    if (-not $SkipViewerCopy) {
        [void](Sync-PhotoLedgerViewerCopy -XlsxPath $XlsxPath)
    }
}

function Get-ExcelLedgerPathFromConfig {
    param([hashtable]$Config = @{})
    if ($null -ne $Config) {
        if ($Config.ContainsKey("ExcelPath") -and -not [string]::IsNullOrWhiteSpace([string]$Config["ExcelPath"])) {
            return [string]$Config["ExcelPath"]
        }
        if ($Config.ContainsKey("Paths") -and $Config["Paths"] -is [hashtable]) {
            if ($Config["Paths"].ContainsKey("ExcelPath") -and -not [string]::IsNullOrWhiteSpace([string]$Config["Paths"]["ExcelPath"])) {
                return [string]$Config["Paths"]["ExcelPath"]
            }
            $dev = [string]$Config["Paths"]["DevelopedRoot"]
            $fn  = [string]$Config["Paths"]["LedgerFileName"]
            if (-not [string]::IsNullOrWhiteSpace($dev) -and -not [string]::IsNullOrWhiteSpace($fn)) {
                return (Join-Path $dev $fn)
            }
        }
    }
    return "G:\写真\現像後\写真管理一覧.xlsx"
}

function Get-ExcelRecVal {
    param([object]$Obj, [string]$Key, [string]$Fallback = "")
    if ($null -eq $Obj) { return $Fallback }
    if ($Obj -is [System.Collections.IDictionary]) {
        if ($Obj.Contains($Key) -and $null -ne $Obj[$Key]) { return [string]$Obj[$Key] }
    } else {
        $prop = $Obj.PSObject.Properties[$Key]
        if ($null -ne $prop -and $null -ne $prop.Value) { return [string]$prop.Value }
    }
    return $Fallback
}

function Normalize-LedgerRowPathsAndLinks {
    param([string[]]$RowVals)
    # 22列標準配列 (0..21) の相対パス・3ベースパス・3リンクキャッシュを正規化
    $rawRel = [string]$RowVals[12]
    $splitRel = Split-LedgerArchivePrefixFromRelPath -RelPath $rawRel
    $cleanRel = $splitRel.CleanRelPath
    $archPfx  = $splitRel.ArchivePrefix

    $RowVals[12] = $cleanRel
    if ([string]::IsNullOrWhiteSpace($RowVals[13]) -and -not [string]::IsNullOrWhiteSpace($cleanRel)) {
        $RowVals[13] = [System.IO.Path]::GetFileName($cleanRel)
    }

    # 旧形式フルパスや相対パス混入を取り除いてベースパスへ正規化
    foreach ($colIdx in @(14, 15, 16)) {
        $v = Normalize-LedgerDirPath ([string]$RowVals[$colIdx])
        if ([string]::IsNullOrWhiteSpace($v)) {
            $RowVals[$colIdx] = ""
            continue
        }
        $base = ConvertTo-LedgerBasePath -FullOrBasePath $v -RelPath $cleanRel
        # もともと相対パス側に年\期が入っていてベース側に無かった場合はベース側へ補完
        if (-not [string]::IsNullOrWhiteSpace($archPfx)) {
            $oldFullRel = "$archPfx\$cleanRel"
            if ($v.EndsWith("\$oldFullRel", [System.StringComparison]::OrdinalIgnoreCase)) {
                $base = ConvertTo-LedgerBasePath -FullOrBasePath $v -RelPath $cleanRel
            } elseif (-not $base.EndsWith("\$archPfx", [System.StringComparison]::OrdinalIgnoreCase) -and -not ($base -ieq $archPfx)) {
                $base = Join-LedgerBaseAndRelPath -BasePath $base -RelPath $archPfx
            }
        }
        $RowVals[$colIdx] = $base
    }

    # リンク列キャッシュ値を最新ベースパス＋相対パスから再計算
    $RowVals[19] = Join-LedgerBaseAndRelPath -BasePath $RowVals[14] -RelPath $cleanRel
    $RowVals[20] = Join-LedgerBaseAndRelPath -BasePath $RowVals[15] -RelPath $cleanRel
    $RowVals[21] = Join-LedgerBaseAndRelPath -BasePath $RowVals[16] -RelPath $cleanRel
}

function Update-PhotoExcelLedger {
    param(
        [object]$Records,
        [hashtable]$Config = @{}
    )
    if ($null -eq $Records) { return }
    $recList = @($Records)
    if ($recList.Count -eq 0) { return }

    $excelPath = Get-ExcelLedgerPathFromConfig -Config $Config
    Invoke-WithPhotoLedgerLock -XlsxPath $excelPath -ScriptBlock {
    $headers = Get-PhotoLedgerHeaders
    $colCount = $headers.Count

    $existingRows = @(Read-XlsxRows -XlsxPath $excelPath)
    $dataRows = New-Object System.Collections.ArrayList

    # ヘッダー列マッピングと O(1) 行インデックス辞書を事前構築
    $idxByRel     = @{}
    $idxByDev     = @{}
    $idxByDateFld = @{}

    $registerRowKeys = {
        param([int]$RowIndex, [string[]]$RowVals)
        $rIdx = if ([string]::IsNullOrWhiteSpace($RowVals[17])) { "1" } else { $RowVals[17] }
        if (-not [string]::IsNullOrWhiteSpace($RowVals[12])) {
            $kRel = "$($RowVals[12])|$rIdx"
            if (-not $idxByRel.ContainsKey($kRel)) { $idxByRel[$kRel] = $RowIndex }
        }
        $fullDev = Join-LedgerBaseAndRelPath -BasePath $RowVals[15] -RelPath $RowVals[12]
        if (-not [string]::IsNullOrWhiteSpace($fullDev)) {
            $kDev = "$fullDev|$rIdx"
            if (-not $idxByDev.ContainsKey($kDev)) { $idxByDev[$kDev] = $RowIndex }
        }
        if (-not [string]::IsNullOrWhiteSpace($RowVals[0]) -and -not [string]::IsNullOrWhiteSpace($RowVals[13])) {
            $kDf = "$($RowVals[0])|$($RowVals[13])|$rIdx"
            if (-not $idxByDateFld.ContainsKey($kDf)) { $idxByDateFld[$kDf] = $RowIndex }
        }
    }

    if ($existingRows.Count -gt 1) {
        $oldHeader = $existingRows[0]
        $colMap = New-Object int[] $colCount
        for ($c = 0; $c -lt $colCount; $c++) {
            $hName = $headers[$c]
            $oldIdx = [Array]::IndexOf($oldHeader, $hName)
            if ($oldIdx -lt 0 -and $hName -eq "催事・場所名") { $oldIdx = [Array]::IndexOf($oldHeader, "イベント名") }
            if ($oldIdx -lt 0 -and $hName -eq "催事・場所名") { $oldIdx = [Array]::IndexOf($oldHeader, "イベント・場所") }
            if ($oldIdx -lt 0 -and $hName -eq "モデル名")     { $oldIdx = [Array]::IndexOf($oldHeader, "名前") }
            if ($oldIdx -lt 0 -and $hName -eq "衣装・キャラ名") { $oldIdx = [Array]::IndexOf($oldHeader, "衣装・キャラ") }
            if ($oldIdx -lt 0 -and $hName -eq "人物連番")     { $oldIdx = [Array]::IndexOf($oldHeader, "枠番号") }
            if ($oldIdx -lt 0 -and $hName -eq "コメント")     { $oldIdx = [Array]::IndexOf($oldHeader, "メモ") }
            if ($oldIdx -lt 0 -and $hName -eq "ギガファイル便リンク") { $oldIdx = [Array]::IndexOf($oldHeader, "ギガファイル便URL") }
            if ($oldIdx -lt 0 -and $hName -eq "MEGAリンク")   { $oldIdx = [Array]::IndexOf($oldHeader, "MEGA共有URL") }
            if ($oldIdx -lt 0 -and $hName -eq "取込フォルダ") {
                foreach ($alias in @("取込フォルダパス", "カメラ取り込み元", "取込元フォルダ")) {
                    $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                    if ($oldIdx -ge 0) { break }
                }
            }
            if ($oldIdx -lt 0 -and $hName -eq "現像後フォルダ") {
                $oldIdx = [Array]::IndexOf($oldHeader, "現像後フォルダパス")
            }
            if ($oldIdx -lt 0 -and $hName -eq "RAWフォルダ") {
                foreach ($alias in @("RAWフォルダパス", "作業用RAW", "RAW保存先")) {
                    $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                    if ($oldIdx -ge 0) { break }
                }
            }
            if ($oldIdx -lt 0 -and $hName -eq "データ送付状況") {
                foreach ($alias in @("送付状況", "送付済み", "送付済", "データ送付済み", "データ送付済", "データ送付")) {
                    $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                    if ($oldIdx -ge 0) { break }
                }
            }
            $colMap[$c] = $oldIdx
        }
        $sentColIdx = [Array]::IndexOf($headers, "データ送付状況")

        for ($r = 1; $r -lt $existingRows.Count; $r++) {
            $oldRow = $existingRows[$r]
            $oldLen = $oldRow.Count
            $newRow = New-Object string[] $colCount
            for ($c = 0; $c -lt $colCount; $c++) {
                $oi = $colMap[$c]
                if ($oi -ge 0 -and $oi -lt $oldLen) {
                    $cellVal = [string]$oldRow[$oi]
                    if ($c -eq $sentColIdx -and $cellVal -eq "送付済") { $cellVal = "送付済み" }
                    $newRow[$c] = $cellVal
                } else {
                    $newRow[$c] = ""
                }
            }
            Normalize-LedgerRowPathsAndLinks -RowVals $newRow
            $rowPos = $dataRows.Add($newRow)
            & $registerRowKeys $rowPos $newRow
        }
    }

    $nowStr = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")

    foreach ($rec in $recList) {
        if ($rec -is [System.Collections.IDictionary]) {
            $dateStr      = if ($null -ne $rec["DateStr"]) { [string]$rec["DateStr"] } elseif ($null -ne $rec["ShootDate"]) { [string]$rec["ShootDate"] } else { "" }
            $category     = if ($null -ne $rec["Category"]) { [string]$rec["Category"] } else { "" }
            $eventName    = if ($null -ne $rec["EventName"]) { [string]$rec["EventName"] } else { "" }
            $costume      = if ($null -ne $rec["CostumeOrChar"]) { [string]$rec["CostumeOrChar"] } elseif ($null -ne $rec["Costume"]) { [string]$rec["Costume"] } else { "" }
            $name         = if ($null -ne $rec["Name"]) { [string]$rec["Name"] } else { "" }
            $xAccount     = if ($null -ne $rec["XAccount"]) { [string]$rec["XAccount"] } else { "" }
            $xUrl         = if ($null -ne $rec["XUrl"]) { [string]$rec["XUrl"] } else { "" }
            $multiFlag    = if ($null -ne $rec["MultiFolder"]) { [string]$rec["MultiFolder"] } elseif ($null -ne $rec["MultiFolderFlag"]) { [string]$rec["MultiFolderFlag"] } elseif ($null -ne $rec["MultipleFolders"]) { [string]$rec["MultipleFolders"] } else { "" }
            $sentStatus   = if ($null -ne $rec["SentStatus"]) { [string]$rec["SentStatus"] } else { "" }
            $comment      = if ($null -ne $rec["Comment"]) { [string]$rec["Comment"] } elseif ($null -ne $rec["Notes"]) { [string]$rec["Notes"] } else { "" }
            $megaLink     = if ($null -ne $rec["MegaLink"]) { [string]$rec["MegaLink"] } else { "" }
            $gigaLink     = if ($null -ne $rec["GigaFileLink"]) { [string]$rec["GigaFileLink"] } elseif ($null -ne $rec["ShareUrl"]) { [string]$rec["ShareUrl"] } else { "" }
            $relPath      = if ($null -ne $rec["RelPath"]) { [string]$rec["RelPath"] } else { "" }
            $folderName   = if ($null -ne $rec["FolderName"]) { [string]$rec["FolderName"] } else { "" }
            $importFolder = if ($null -ne $rec["ImportFolder"]) { [string]$rec["ImportFolder"] } else { "" }
            $devFolder    = if ($null -ne $rec["DevFolder"]) { [string]$rec["DevFolder"] } else { "" }
            $rawFolder    = if ($null -ne $rec["RawFolder"]) { [string]$rec["RawFolder"] } else { "" }
            $personIdx    = if ($null -ne $rec["PersonIndex"]) { [string]$rec["PersonIndex"] } else { "1" }
        } else {
            $dateStr      = Get-ExcelRecVal $rec "DateStr" (Get-ExcelRecVal $rec "ShootDate")
            $category     = Get-ExcelRecVal $rec "Category" ""
            $eventName    = Get-ExcelRecVal $rec "EventName"
            $costume      = Get-ExcelRecVal $rec "CostumeOrChar" (Get-ExcelRecVal $rec "Costume")
            $name         = Get-ExcelRecVal $rec "Name"
            $xAccount     = Get-ExcelRecVal $rec "XAccount"
            $xUrl         = Get-ExcelRecVal $rec "XUrl"
            $multiFlag    = Get-ExcelRecVal $rec "MultiFolder" (Get-ExcelRecVal $rec "MultiFolderFlag" (Get-ExcelRecVal $rec "MultipleFolders"))
            $sentStatus   = Get-ExcelRecVal $rec "SentStatus"
            $comment      = Get-ExcelRecVal $rec "Comment" (Get-ExcelRecVal $rec "Notes")
            $megaLink     = Get-ExcelRecVal $rec "MegaLink"
            $gigaLink     = Get-ExcelRecVal $rec "GigaFileLink" (Get-ExcelRecVal $rec "ShareUrl")
            $relPath      = Get-ExcelRecVal $rec "RelPath"
            $folderName   = Get-ExcelRecVal $rec "FolderName"
            $importFolder = Get-ExcelRecVal $rec "ImportFolder"
            $devFolder    = Get-ExcelRecVal $rec "DevFolder"
            $rawFolder    = Get-ExcelRecVal $rec "RawFolder"
            $personIdx    = Get-ExcelRecVal $rec "PersonIndex" "1"
        }
        if ([string]::IsNullOrWhiteSpace($xUrl) -and -not [string]::IsNullOrWhiteSpace($xAccount)) {
            $xUrl = "https://x.com/" + $xAccount.TrimStart('@')
        }
        if ($sentStatus -eq "送付済") { $sentStatus = "送付済み" }
        if ([string]::IsNullOrWhiteSpace($sentStatus)) {
            $sentStatus = if (-not [string]::IsNullOrWhiteSpace($gigaLink)) { "送付済み" } else { "未送付" }
        }
        if ([string]::IsNullOrWhiteSpace($personIdx)) { $personIdx = "1" }

        $rowArr = [string[]]@(
            $dateStr,
            $category,
            $eventName,
            $costume,
            $name,
            $xAccount,
            $xUrl,
            $multiFlag,
            $sentStatus,
            $comment,
            $megaLink,
            $gigaLink,
            $relPath,
            $folderName,
            $importFolder,
            $devFolder,
            $rawFolder,
            $personIdx,
            $nowStr,
            "",
            "",
            ""
        )
        Normalize-LedgerRowPathsAndLinks -RowVals $rowArr

        $cleanRel = $rowArr[12]
        $fullDevKey = Join-LedgerBaseAndRelPath -BasePath $rowArr[15] -RelPath $cleanRel
        $matchedIndex = -1
        if (-not [string]::IsNullOrWhiteSpace($cleanRel)) {
            $kRel = "$cleanRel|$personIdx"
            if ($idxByRel.ContainsKey($kRel)) { $matchedIndex = [int]$idxByRel[$kRel] }
        }
        if ($matchedIndex -lt 0 -and -not [string]::IsNullOrWhiteSpace($fullDevKey)) {
            $kDev = "$fullDevKey|$personIdx"
            if ($idxByDev.ContainsKey($kDev)) { $matchedIndex = [int]$idxByDev[$kDev] }
        }
        if ($matchedIndex -lt 0 -and -not [string]::IsNullOrWhiteSpace($dateStr) -and -not [string]::IsNullOrWhiteSpace($rowArr[13])) {
            $kDf = "$dateStr|$($rowArr[13])|$personIdx"
            if ($idxByDateFld.ContainsKey($kDf)) { $matchedIndex = [int]$idxByDateFld[$kDf] }
        }

        if ($matchedIndex -ge 0) {
            $existingArr = $dataRows[$matchedIndex]
            # 新レコード側で未指定のフォルダベースは既存行の値を保全（上書き欠落を防止）
            for ($bc = 14; $bc -le 16; $bc++) {
                if ([string]::IsNullOrWhiteSpace($rowArr[$bc]) -and -not [string]::IsNullOrWhiteSpace($existingArr[$bc])) {
                    $rowArr[$bc] = $existingArr[$bc]
                }
            }
            Normalize-LedgerRowPathsAndLinks -RowVals $rowArr
            $dataRows[$matchedIndex] = $rowArr
            & $registerRowKeys $matchedIndex $rowArr
        } else {
            $newPos = $dataRows.Add($rowArr)
            & $registerRowKeys $newPos $rowArr
        }
    }

    $outRows = New-Object System.Collections.ArrayList
    [void]$outRows.Add([string[]]$headers)
    foreach ($dr in $dataRows) {
        [void]$outRows.Add($dr)
    }

    Write-XlsxRows -XlsxPath $excelPath -Rows ([object[]]$outRows.ToArray())
    } | Out-Null
}

function Sync-RecordsToExcelLedger {
    param(
        [hashtable]$Config = @{},
        [object]$Records
    )
    if ($null -eq $Records) { return }
    $flatRecords = New-Object System.Collections.Generic.List[hashtable]

    $devRoot      = Get-LedgerCfgPath -Config $Config -Keys @("DevRoot", "DevelopedRoot", "DevRootDir")
    $devArchRoot  = Get-LedgerCfgPath -Config $Config -Keys @("DevelopedArchiveRoot")
    $impRoot1     = Get-LedgerCfgPath -Config $Config -Keys @("ImportRoot1", "ImportRoot")
    $impRoot2     = Get-LedgerCfgPath -Config $Config -Keys @("ImportRoot2")
    $impArchRoot  = Get-LedgerCfgPath -Config $Config -Keys @("ImportArchiveRoot")
    $rawRoot1     = Get-LedgerCfgPath -Config $Config -Keys @("RawSaveRoot", "WorkRawRoot")
    $rawRoot2     = Get-LedgerCfgPath -Config $Config -Keys @("RawSaveRoot2", "WorkRawRoot2")
    $rawArchRoot  = Get-LedgerCfgPath -Config $Config -Keys @("RawArchiveRoot")

    foreach ($item in @($Records)) {
        if ($null -eq $item) { continue }
        $folderPath = Normalize-LedgerDirPath (Get-ExcelRecVal $item "FolderPath")
        $devFolder  = Normalize-LedgerDirPath (Get-ExcelRecVal $item "DevFolder")
        $impFolder  = Normalize-LedgerDirPath (Get-ExcelRecVal $item "ImportFolder")
        $rawFolder  = Normalize-LedgerDirPath (Get-ExcelRecVal $item "RawFolder")

        if ([string]::IsNullOrWhiteSpace($devFolder) -and -not [string]::IsNullOrWhiteSpace($folderPath)) {
            $devFolder = $folderPath
        }
        $folderName = Get-ExcelRecVal $item "FolderName"
        if ([string]::IsNullOrWhiteSpace($folderName) -and -not [string]::IsNullOrWhiteSpace($folderPath)) {
            $folderName = Split-Path -Leaf $folderPath
        }

        $relPath = Get-ExcelRecVal $item "RelPath"
        $archPrefix = ""
        $isArchived = $false

        if ([string]::IsNullOrWhiteSpace($relPath) -and -not [string]::IsNullOrWhiteSpace($folderPath)) {
            $matchedRoot = ""
            foreach ($candRoot in @($devArchRoot, $devRoot, $impArchRoot, $impRoot2, $impRoot1, $rawArchRoot, $rawRoot2, $rawRoot1)) {
                if (-not [string]::IsNullOrWhiteSpace($candRoot) -and (Test-LedgerPathUnderRoot -TargetPath $folderPath -BaseRoot $candRoot)) {
                    $matchedRoot = $candRoot
                    if ($candRoot -ieq $devArchRoot -or $candRoot -ieq $impArchRoot -or $candRoot -ieq $rawArchRoot) {
                        $isArchived = $true
                    }
                    break
                }
            }
            if (-not [string]::IsNullOrWhiteSpace($matchedRoot)) {
                $rawRel = if ($folderPath.Length -gt $matchedRoot.Length) { $folderPath.Substring($matchedRoot.Length).TrimStart('\') } else { "" }
                $sp = Split-LedgerArchivePrefixFromRelPath -RelPath $rawRel
                $archPrefix = $sp.ArchivePrefix
                $relPath = $sp.CleanRelPath
            } else {
                $dt = Get-ExcelRecVal $item "DateStr" (Get-ExcelRecVal $item "ShootDate")
                $dtNorm = $dt.Replace('-', '_')
                $fnNorm = $folderName.Replace('-', '_')
                if (-not [string]::IsNullOrWhiteSpace($dt) -and -not ($fnNorm -ieq $dtNorm)) {
                    $relPath = "$dt\$folderName"
                } else {
                    $relPath = $folderName
                }
            }
        } else {
            $sp = Split-LedgerArchivePrefixFromRelPath -RelPath $relPath
            $archPrefix = $sp.ArchivePrefix
            $relPath = $sp.CleanRelPath
            if (-not [string]::IsNullOrWhiteSpace($devArchRoot) -and (Test-LedgerPathUnderRoot -TargetPath $devFolder -BaseRoot $devArchRoot)) {
                $isArchived = $true
                if ([string]::IsNullOrWhiteSpace($archPrefix)) {
                    $subFromArch = $devFolder.Substring($devArchRoot.Length).TrimStart('\')
                    $sp2 = Split-LedgerArchivePrefixFromRelPath -RelPath $subFromArch
                    $archPrefix = $sp2.ArchivePrefix
                }
            }
        }

        # 取込フォルダ・RAWフォルダが未指定の場合、実在する対応ルート（アーカイブ年\期横断含む）を自動解決
        if (-not [string]::IsNullOrWhiteSpace($relPath)) {
            $subWithArch = if (-not [string]::IsNullOrWhiteSpace($archPrefix)) { "$archPrefix\$relPath" } else { $relPath }
            if ([string]::IsNullOrWhiteSpace($impFolder)) {
                $impSearchRoots = if ($isArchived) {
                    @(@{ Root = $impArchRoot; Sub = $subWithArch }, @{ Root = $impArchRoot; Sub = $relPath }, @{ Root = $impRoot1; Sub = $relPath }, @{ Root = $impRoot2; Sub = $relPath })
                } else {
                    @(@{ Root = $impRoot2; Sub = $relPath }, @{ Root = $impRoot1; Sub = $relPath }, @{ Root = $impArchRoot; Sub = $subWithArch }, @{ Root = $impArchRoot; Sub = $relPath })
                }
                foreach ($cand in $impSearchRoots) {
                    if ([string]::IsNullOrWhiteSpace($cand.Root)) { continue }
                    $fullCand = Join-LedgerBaseAndRelPath -BasePath $cand.Root -RelPath $cand.Sub
                    if (-not [string]::IsNullOrWhiteSpace($fullCand) -and (Test-Path -LiteralPath $fullCand -PathType Container)) {
                        $impFolder = $fullCand
                        break
                    }
                }
                if ([string]::IsNullOrWhiteSpace($impFolder) -and -not [string]::IsNullOrWhiteSpace($impArchRoot)) {
                    $archHit = Find-LedgerRelPathInArchiveRoot -ArchiveRoot $impArchRoot -RelPath $relPath
                    if (-not [string]::IsNullOrWhiteSpace($archHit)) { $impFolder = $archHit }
                }
            }
            if ([string]::IsNullOrWhiteSpace($rawFolder)) {
                $rawSearchRoots = if ($isArchived) {
                    @(@{ Root = $rawArchRoot; Sub = $subWithArch }, @{ Root = $rawArchRoot; Sub = $relPath }, @{ Root = $rawRoot1; Sub = $relPath }, @{ Root = $rawRoot2; Sub = $relPath })
                } else {
                    @(@{ Root = $rawRoot2; Sub = $relPath }, @{ Root = $rawRoot1; Sub = $relPath }, @{ Root = $rawArchRoot; Sub = $subWithArch }, @{ Root = $rawArchRoot; Sub = $relPath })
                }
                foreach ($cand in $rawSearchRoots) {
                    if ([string]::IsNullOrWhiteSpace($cand.Root)) { continue }
                    $fullCand = Join-LedgerBaseAndRelPath -BasePath $cand.Root -RelPath $cand.Sub
                    if (-not [string]::IsNullOrWhiteSpace($fullCand) -and (Test-Path -LiteralPath $fullCand -PathType Container)) {
                        $rawFolder = $fullCand
                        break
                    }
                }
                if ([string]::IsNullOrWhiteSpace($rawFolder) -and -not [string]::IsNullOrWhiteSpace($rawArchRoot)) {
                    $archHitR = Find-LedgerRelPathInArchiveRoot -ArchiveRoot $rawArchRoot -RelPath $relPath
                    if (-not [string]::IsNullOrWhiteSpace($archHitR)) { $rawFolder = $archHitR }
                }
            }
        }

        $persons = $null
        if ($item -is [System.Collections.IDictionary] -and $item.Contains("Persons")) { $persons = $item["Persons"] }
        elseif ($null -ne $item.PSObject.Properties["Persons"]) { $persons = $item.Persons }

        if ($null -ne $persons -and @($persons).Count -gt 0) {
            $idx = 1
            foreach ($p in @($persons)) {
                $pX = Get-ExcelRecVal $p "XAccount"
                $pXUrl = Get-ExcelRecVal $p "XUrl"
                if ([string]::IsNullOrWhiteSpace($pXUrl) -and -not [string]::IsNullOrWhiteSpace($pX)) {
                    $pXUrl = "https://x.com/" + $pX.TrimStart('@')
                }
                $pCom = Get-ExcelRecVal $p "Comment"
                if ([string]::IsNullOrWhiteSpace($pCom)) {
                    $pCom = Get-ExcelRecVal $item "Notes" (Get-ExcelRecVal $item "Comment")
                }
                $flatRecords.Add(@{
                    DateStr       = Get-ExcelRecVal $item "DateStr" (Get-ExcelRecVal $item "ShootDate")
                    Category      = Get-ExcelRecVal $item "Category" ""
                    EventName     = Get-ExcelRecVal $item "EventName"
                    CostumeOrChar = Get-ExcelRecVal $p "CostumeOrChar" (Get-ExcelRecVal $item "CostumeOrChar")
                    Name          = Get-ExcelRecVal $p "Name"
                    XAccount      = $pX
                    XUrl          = $pXUrl
                    MultiFolder   = Get-ExcelRecVal $item "MultiFolder"
                    SentStatus    = Get-ExcelRecVal $item "SentStatus"
                    Comment       = $pCom
                    MegaLink      = Get-ExcelRecVal $item "MegaLink"
                    GigaFileLink  = Get-ExcelRecVal $item "GigaFileLink" (Get-ExcelRecVal $item "ShareUrl")
                    RelPath       = $relPath
                    FolderName    = $folderName
                    ImportFolder  = $impFolder
                    DevFolder     = $devFolder
                    RawFolder     = $rawFolder
                    PersonIndex   = [string]$idx
                })
                $idx++
            }
        } else {
            $flatRecords.Add(@{
                DateStr       = Get-ExcelRecVal $item "DateStr" (Get-ExcelRecVal $item "ShootDate")
                Category      = Get-ExcelRecVal $item "Category" ""
                EventName     = Get-ExcelRecVal $item "EventName"
                CostumeOrChar = Get-ExcelRecVal $item "CostumeOrChar"
                Name          = Get-ExcelRecVal $item "Name"
                XAccount      = Get-ExcelRecVal $item "XAccount"
                XUrl          = Get-ExcelRecVal $item "XUrl"
                MultiFolder   = Get-ExcelRecVal $item "MultiFolder"
                SentStatus    = Get-ExcelRecVal $item "SentStatus"
                Comment       = Get-ExcelRecVal $item "Comment" (Get-ExcelRecVal $item "Notes")
                MegaLink      = Get-ExcelRecVal $item "MegaLink"
                GigaFileLink  = Get-ExcelRecVal $item "GigaFileLink" (Get-ExcelRecVal $item "ShareUrl")
                RelPath       = $relPath
                FolderName    = $folderName
                ImportFolder  = $impFolder
                DevFolder     = $devFolder
                RawFolder     = $rawFolder
                PersonIndex   = Get-ExcelRecVal $item "PersonIndex" "1"
            })
        }
    }

    if ($flatRecords.Count -gt 0) {
        Update-PhotoExcelLedger -Records $flatRecords -Config $Config
    }
}

function Update-PhotoLedgerPathsAfterMoveBatch {
    param(
        [Parameter(Mandatory = $true)][object[]]$MoveItems,
        [hashtable]$Config = @{}
    )
    $validItems = @($MoveItems | Where-Object {
        $null -ne $_ -and
        -not [string]::IsNullOrWhiteSpace((Get-ExcelRecVal $_ "OldBasePath")) -and
        -not [string]::IsNullOrWhiteSpace((Get-ExcelRecVal $_ "NewBasePath"))
    })
    if ($validItems.Count -eq 0) { return 0 }

    $excelPath = Get-ExcelLedgerPathFromConfig -Config $Config
    if (-not (Test-Path -LiteralPath $excelPath)) { return 0 }

    return (Invoke-WithPhotoLedgerLock -XlsxPath $excelPath -ScriptBlock {
    $rows = @(Read-XlsxRows -XlsxPath $excelPath)
    if ($rows.Count -le 1) { return 0 }

    $header = $rows[0]
    $findCol = {
        param([string[]]$Names)
        foreach ($cn in $Names) {
            $idx = [Array]::IndexOf($header, $cn)
            if ($idx -ge 0) { return $idx }
        }
        return -1
    }
    $relIdx = & $findCol @("相対パス")
    $colIdxMap = @{
        "Developed" = (& $findCol @("現像後フォルダ", "現像後フォルダパス"))
        "Import"    = (& $findCol @("取込フォルダ", "取込フォルダパス", "カメラ取り込み元", "取込元フォルダ"))
        "RAW"       = (& $findCol @("RAWフォルダ", "RAWフォルダパス"))
    }
    $linkIdxMap = @{
        "Developed" = (& $findCol @("現像後リンク"))
        "Import"    = (& $findCol @("取込リンク"))
        "RAW"       = (& $findCol @("RAWリンク"))
    }

    $activeOpsByType = @{}
    foreach ($mi in $validItems) {
        $ct = Get-ExcelRecVal $mi "ColumnType" "Developed"
        if (-not $colIdxMap.ContainsKey($ct)) { continue }
        $cIdx = [int]$colIdxMap[$ct]
        if ($cIdx -lt 0) { continue }
        $oldNorm = Normalize-LedgerDirPath (Get-ExcelRecVal $mi "OldBasePath")
        $newNorm = Normalize-LedgerDirPath (Get-ExcelRecVal $mi "NewBasePath")
        if ([string]::IsNullOrWhiteSpace($oldNorm) -or [string]::IsNullOrWhiteSpace($newNorm) -or ($oldNorm -ieq $newNorm)) { continue }
        if (-not $activeOpsByType.ContainsKey($ct)) {
            $activeOpsByType[$ct] = New-Object System.Collections.ArrayList
        }
        $oldPfx = if ($oldNorm.EndsWith('\')) { $oldNorm } else { $oldNorm + '\' }
        [void]$activeOpsByType[$ct].Add(@{
            OldNorm   = $oldNorm
            OldPrefix = $oldPfx
            OldLen    = $oldNorm.Length
            NewNorm   = $newNorm
        })
    }
    if ($activeOpsByType.Count -eq 0) { return 0 }

    $updIdx  = [Array]::IndexOf($header, "最終更新日時")
    $nowStr  = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
    $updated = 0
    $activeTypes = @($activeOpsByType.Keys)

    for ($r = 1; $r -lt $rows.Count; $r++) {
        $row = $rows[$r]
        $rowLen = $row.Count
        $curRel = if ($relIdx -ge 0 -and $relIdx -lt $rowLen) { ([string]$row[$relIdx]).Trim().Trim('\') } else { "" }
        $rowChanged = $false

        foreach ($ct in $activeTypes) {
            $cIdx = [int]$colIdxMap[$ct]
            if ($cIdx -lt 0 -or $cIdx -ge $rowLen) { continue }
            $curCell = Normalize-LedgerDirPath ([string]$row[$cIdx])
            if ([string]::IsNullOrWhiteSpace($curCell)) { continue }

            # ベースパス格納形式（新22列）とフルパス格納形式（旧18列）の双方で実フルパスを復元して判定
            $isBaseOnly = $false
            $curFull = $curCell
            if (-not [string]::IsNullOrWhiteSpace($curRel)) {
                $relSuffix = '\' + $curRel
                if ($curCell.Length -gt $relSuffix.Length -and $curCell.EndsWith($relSuffix, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $curFull = $curCell
                    $isBaseOnly = $false
                } else {
                    $curFull = Join-LedgerBaseAndRelPath -BasePath $curCell -RelPath $curRel
                    $isBaseOnly = $true
                }
            }

            foreach ($op in $activeOpsByType[$ct]) {
                if (($curFull -ieq $op.OldNorm) -or $curFull.StartsWith($op.OldPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $tail = $curFull.Substring($op.OldLen).TrimStart('\')
                    $newFull = if ([string]::IsNullOrWhiteSpace($tail)) { $op.NewNorm } else { Join-LedgerBaseAndRelPath -BasePath $op.NewNorm -RelPath $tail }
                    $newBase = ConvertTo-LedgerBasePath -FullOrBasePath $newFull -RelPath $curRel
                    $row[$cIdx] = $newBase

                    $lIdx = [int]$linkIdxMap[$ct]
                    if ($lIdx -ge 0 -and $lIdx -lt $rowLen) {
                        $row[$lIdx] = Join-LedgerBaseAndRelPath -BasePath $newBase -RelPath $curRel
                    }
                    $rowChanged = $true
                    break
                }
            }
        }

        if ($rowChanged) {
            if ($updIdx -ge 0 -and $updIdx -lt $rowLen) {
                $row[$updIdx] = $nowStr
            }
            $updated++
        }
    }

    if ($updated -gt 0) {
        Write-XlsxRows -XlsxPath $excelPath -Rows $rows
    }
    return $updated
    })
}

function Update-PhotoLedgerPathsAfterMove {
    param(
        [Parameter(Mandatory=$true)][string]$OldBasePath,
        [Parameter(Mandatory=$true)][string]$NewBasePath,
        [Parameter(Mandatory=$true)][ValidateSet("Developed", "RAW", "Import")][string]$ColumnType,
        [hashtable]$Config = @{}
    )
    return (Update-PhotoLedgerPathsAfterMoveBatch -MoveItems @(
        @{ OldBasePath = $OldBasePath; NewBasePath = $NewBasePath; ColumnType = $ColumnType }
    ) -Config $Config)
}

function Update-PhotoLedgerAfterSubFolderRenameBatch {
    param(
        [Parameter(Mandatory = $true)][object[]]$RenameItems,
        [hashtable]$Config = @{}
    )
    $validItems = @($RenameItems | Where-Object { $null -ne $_ })
    if ($validItems.Count -eq 0) { return 0 }

    $excelPath = Get-ExcelLedgerPathFromConfig -Config $Config
    if (-not (Test-Path -LiteralPath $excelPath)) { return 0 }

    return (Invoke-WithPhotoLedgerLock -XlsxPath $excelPath -ScriptBlock {
    $rows = @(Read-XlsxRows -XlsxPath $excelPath)
    if ($rows.Count -le 1) { return 0 }

    $header = $rows[0]
    $relIdx  = [Array]::IndexOf($header, "相対パス")
    $fnIdx   = [Array]::IndexOf($header, "フォルダ名")
    $impIdx  = [Array]::IndexOf($header, "取込フォルダ")
    $devIdx  = [Array]::IndexOf($header, "現像後フォルダ")
    $rawIdx  = [Array]::IndexOf($header, "RAWフォルダ")
    if ($rawIdx -lt 0) { $rawIdx = [Array]::IndexOf($header, "RAWフォルダパス") }
    $updIdx  = [Array]::IndexOf($header, "最終更新日時")
    $impLIdx = [Array]::IndexOf($header, "取込リンク")
    $devLIdx = [Array]::IndexOf($header, "現像後リンク")
    $rawLIdx = [Array]::IndexOf($header, "RAWリンク")

    $ops = New-Object System.Collections.ArrayList
    foreach ($ri in $validItems) {
        $dn     = Get-ExcelRecVal $ri "DateName"
        $oldRel = Get-ExcelRecVal $ri "OldRelSubPath" (Get-ExcelRecVal $ri "OldName")
        $newRel = Get-ExcelRecVal $ri "NewRelSubPath" (Get-ExcelRecVal $ri "NewName")
        $oldFullRel = if (-not [string]::IsNullOrWhiteSpace($dn) -and -not [string]::IsNullOrWhiteSpace($oldRel)) { (Join-Path $dn $oldRel).TrimEnd('\') } else { "" }
        $newFullRel = if (-not [string]::IsNullOrWhiteSpace($dn) -and -not [string]::IsNullOrWhiteSpace($newRel)) { (Join-Path $dn $newRel).TrimEnd('\') } else { "" }
        $oldImp = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "OldImportPath")
        $newImp = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "NewImportPath")
        $oldDev = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "OldDevPath")
        $newDev = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "NewDevPath")
        $oldRaw = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "OldRawPath")
        $newRaw = Normalize-LedgerDirPath (Get-ExcelRecVal $ri "NewRawPath")
        [void]$ops.Add(@{
            OldFullRel    = $oldFullRel
            OldFullRelPfx = if ($oldFullRel) { $oldFullRel + "\" } else { "" }
            NewFullRel    = $newFullRel
            OldImp        = $oldImp
            OldImpPfx     = if ($oldImp) { $oldImp + "\" } else { "" }
            NewImp        = $newImp
            OldDev        = $oldDev
            OldDevPfx     = if ($oldDev) { $oldDev + "\" } else { "" }
            NewDev        = $newDev
            OldRaw        = $oldRaw
            OldRawPfx     = if ($oldRaw) { $oldRaw + "\" } else { "" }
            NewRaw        = $newRaw
        })
    }
    if ($ops.Count -eq 0) { return 0 }

    $nowStr  = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
    $updated = 0

    for ($r = 1; $r -lt $rows.Count; $r++) {
        $row = $rows[$r]
        $rowLen = $row.Count
        $rowChanged = $false

        foreach ($op in $ops) {
            $oldRelBefore = if ($relIdx -ge 0 -and $relIdx -lt $rowLen) { ([string]$row[$relIdx]).Trim().Trim('\') } else { "" }
            $newRelAfter = $oldRelBefore

            if ($relIdx -ge 0 -and $relIdx -lt $rowLen -and -not [string]::IsNullOrWhiteSpace($op.OldFullRel)) {
                if (-not [string]::IsNullOrWhiteSpace($oldRelBefore) -and (($oldRelBefore -ieq $op.OldFullRel) -or $oldRelBefore.StartsWith($op.OldFullRelPfx, [System.StringComparison]::OrdinalIgnoreCase))) {
                    $newRelAfter = $op.NewFullRel + $oldRelBefore.Substring($op.OldFullRel.Length)
                    $row[$relIdx] = $newRelAfter
                    if ($fnIdx -ge 0 -and $fnIdx -lt $rowLen) {
                        $row[$fnIdx] = [System.IO.Path]::GetFileName($newRelAfter)
                    }
                    $rowChanged = $true
                }
            }

            # 旧18列フルパス行だった場合も安全にベースパスへ正規化しつつ追従
            foreach ($pair in @(
                @{ Idx = $impIdx; OldP = $op.OldImp; OldPfx = $op.OldImpPfx; NewP = $op.NewImp },
                @{ Idx = $devIdx; OldP = $op.OldDev; OldPfx = $op.OldDevPfx; NewP = $op.NewDev },
                @{ Idx = $rawIdx; OldP = $op.OldRaw; OldPfx = $op.OldRawPfx; NewP = $op.NewRaw }
            )) {
                $ci = [int]$pair.Idx
                if ($ci -lt 0 -or $ci -ge $rowLen -or [string]::IsNullOrWhiteSpace($pair.OldP) -or [string]::IsNullOrWhiteSpace($pair.NewP)) { continue }
                $curV = Normalize-LedgerDirPath ([string]$row[$ci])
                if ([string]::IsNullOrWhiteSpace($curV)) { continue }
                if (($curV -ieq $pair.OldP) -or $curV.StartsWith($pair.OldPfx, [System.StringComparison]::OrdinalIgnoreCase)) {
                    $newFull = $pair.NewP + $curV.Substring($pair.OldP.Length)
                    $row[$ci] = ConvertTo-LedgerBasePath -FullOrBasePath $newFull -RelPath $newRelAfter
                    $rowChanged = $true
                }
            }
        }

        if ($rowChanged) {
            $curRelNow = if ($relIdx -ge 0 -and $relIdx -lt $rowLen) { [string]$row[$relIdx] } else { "" }
            if ($impLIdx -ge 0 -and $impLIdx -lt $rowLen -and $impIdx -ge 0 -and $impIdx -lt $rowLen) {
                $row[$impLIdx] = Join-LedgerBaseAndRelPath -BasePath ([string]$row[$impIdx]) -RelPath $curRelNow
            }
            if ($devLIdx -ge 0 -and $devLIdx -lt $rowLen -and $devIdx -ge 0 -and $devIdx -lt $rowLen) {
                $row[$devLIdx] = Join-LedgerBaseAndRelPath -BasePath ([string]$row[$devIdx]) -RelPath $curRelNow
            }
            if ($rawLIdx -ge 0 -and $rawLIdx -lt $rowLen -and $rawIdx -ge 0 -and $rawIdx -lt $rowLen) {
                $row[$rawLIdx] = Join-LedgerBaseAndRelPath -BasePath ([string]$row[$rawIdx]) -RelPath $curRelNow
            }
            if ($updIdx -ge 0 -and $updIdx -lt $rowLen) {
                $row[$updIdx] = $nowStr
            }
            $updated++
        }
    }

    if ($updated -gt 0) {
        Write-XlsxRows -XlsxPath $excelPath -Rows $rows
    }
    return $updated
    })
}

function Update-PhotoLedgerAfterSubFolderRename {
    param(
        [Parameter(Mandatory=$true)][string]$DateName,
        [Parameter(Mandatory=$true)][string]$OldRelSubPath,
        [Parameter(Mandatory=$true)][string]$NewRelSubPath,
        [string]$OldImportPath = "",
        [string]$NewImportPath = "",
        [string]$OldDevPath = "",
        [string]$NewDevPath = "",
        [string]$OldRawPath = "",
        [string]$NewRawPath = "",
        [hashtable]$Config = @{}
    )
    return (Update-PhotoLedgerAfterSubFolderRenameBatch -RenameItems @(
        @{
            DateName      = $DateName
            OldRelSubPath = $OldRelSubPath
            NewRelSubPath = $NewRelSubPath
            OldImportPath = $OldImportPath
            NewImportPath = $NewImportPath
            OldDevPath    = $OldDevPath
            NewDevPath    = $NewDevPath
            OldRawPath    = $OldRawPath
            NewRawPath    = $NewRawPath
        }
    ) -Config $Config)
}

# ==============================================================================
# 全8ルート横断スキャン＆台帳自動補完・リンク切れセルフヒーリング (REV-67)
# ==============================================================================
function Test-LedgerDateFolderName {
    param([string]$Name)
    if ([string]::IsNullOrWhiteSpace($Name)) { return $false }
    $n = $Name.Trim()
    return ($n -match '^\d{4}[-_]\d{2}[-_]\d{2}(?:[_\-\s].*)?$' -or $n -match '^\d{8}(?:[_\-\s].*)?$')
}

function Test-LedgerValidShootDate {
    param([string]$DateText)
    if ([string]::IsNullOrWhiteSpace($DateText)) { return $false }
    $s = $DateText.Trim()
    $m = [regex]::Match($s, '^(\d{4})[-_/.年](\d{1,2})[-_/.月](\d{1,2})日?$')
    if (-not $m.Success) {
        $m = [regex]::Match($s, '^(\d{4})(\d{2})(\d{2})$')
    }
    if (-not $m.Success) { return $false }
    $yy = [int]$m.Groups[1].Value
    $mo = [int]$m.Groups[2].Value
    $dy = [int]$m.Groups[3].Value
    if ($yy -lt 1990 -or $yy -gt 2100 -or $mo -lt 1 -or $mo -gt 12 -or $dy -lt 1 -or $dy -gt 31) { return $false }
    try {
        [void](New-Object System.DateTime($yy, $mo, $dy))
        return $true
    } catch {
        return $false
    }
}

function Resolve-LedgerDateFromRelPath {
    param([string]$RelPath)
    if ([string]::IsNullOrWhiteSpace($RelPath)) { return "" }
    $segs = $RelPath.Trim().Trim('\', '/') -split '[\\/]'
    foreach ($seg in $segs) {
        if ([string]::IsNullOrWhiteSpace($seg)) { continue }
        $m = [regex]::Match($seg.Trim(), '^(\d{4})[-_/.年](\d{1,2})[-_/.月](\d{1,2})(?!\d)')
        if (-not $m.Success) {
            $m = [regex]::Match($seg.Trim(), '^(\d{4})(\d{2})(\d{2})(?!\d)')
        }
        if ($m.Success) {
            $yy = [int]$m.Groups[1].Value
            $mo = [int]$m.Groups[2].Value
            $dy = [int]$m.Groups[3].Value
            if ($yy -ge 1990 -and $yy -le 2100 -and $mo -ge 1 -and $mo -le 12 -and $dy -ge 1 -and $dy -le 31) {
                try {
                    $dt = New-Object System.DateTime($yy, $mo, $dy)
                    return $dt.ToString("yyyy_MM_dd")
                } catch {}
            }
        }
    }
    return ""
}

function Resolve-LedgerDateFromAnyPath {
    param([string[]]$Paths = @())
    foreach ($p in $Paths) {
        if ([string]::IsNullOrWhiteSpace($p)) { continue }
        $found = Resolve-LedgerDateFromRelPath -RelPath $p
        if (-not [string]::IsNullOrWhiteSpace($found)) { return $found }
    }
    return ""
}

function Test-LedgerRowMetadataEmpty {
    param([string[]]$RowVals)
    if ($null -eq $RowVals -or $RowVals.Length -lt 12) { return $false }
    $sent = ([string]$RowVals[8]).Trim()
    if ($sent -eq "送付済み" -or $sent -eq "送付済") { return $false }
    foreach ($ci in @(2, 3, 4, 5, 6, 9, 10, 11)) {
        if (-not [string]::IsNullOrWhiteSpace([string]$RowVals[$ci])) { return $false }
    }
    return $true
}

function Resolve-LedgerBaseAndRelFromPath {
    param([string]$FullPath)
    $norm = Normalize-LedgerDirPath $FullPath
    if ([string]::IsNullOrWhiteSpace($norm)) { return $null }
    $isUnc = $norm.StartsWith("\\")
    $trimmed = if ($isUnc) { $norm.TrimStart('\') } else { $norm }
    $segs = @($trimmed -split '\\' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
    $startIdx = if ($isUnc) { 2 } else { 1 }
    for ($i = $startIdx; $i -lt $segs.Count; $i++) {
        $dtHit = Resolve-LedgerDateFromRelPath -RelPath $segs[$i]
        if (-not [string]::IsNullOrWhiteSpace($dtHit)) {
            $baseParts = @()
            for ($j = 0; $j -lt $i; $j++) { $baseParts += $segs[$j] }
            $relParts = @()
            for ($j = $i; $j -lt $segs.Count; $j++) { $relParts += $segs[$j] }
            if ($baseParts.Count -gt 0 -and $relParts.Count -gt 0) {
                $joinedBase = ($baseParts -join '\')
                if ($isUnc) { $joinedBase = "\\" + $joinedBase }
                return @{
                    BasePath = (Normalize-LedgerDirPath $joinedBase)
                    RelPath  = ($relParts -join '\')
                    DateStr  = $dtHit
                }
            }
        }
    }
    return $null
}

function Find-LedgerRelPathInArchiveRoot {
    param(
        [string]$ArchiveRoot,
        [string]$RelPath
    )
    $rootNorm = Normalize-LedgerDirPath $ArchiveRoot
    if ([string]::IsNullOrWhiteSpace($rootNorm) -or [string]::IsNullOrWhiteSpace($RelPath)) { return "" }
    if (-not (Test-Path -LiteralPath $rootNorm -PathType Container)) { return "" }

    $cleanRel = $RelPath.Trim().Trim('\')
    if ([string]::IsNullOrWhiteSpace($cleanRel)) { return "" }

    # 1) 直下チェック
    $direct = Join-LedgerBaseAndRelPath -BasePath $rootNorm -RelPath $cleanRel
    if (-not [string]::IsNullOrWhiteSpace($direct) -and (Test-Path -LiteralPath $direct -PathType Container)) {
        return $direct
    }

    # 2) YYYY年\N期 および YYYY年 直下を横断チェック
    $yearDirs = @(Get-ChildItem -LiteralPath $rootNorm -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^\d{4}年$' })
    foreach ($yd in $yearDirs) {
        $periodDirs = @(Get-ChildItem -LiteralPath $yd.FullName -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^\d+期$' })
        foreach ($pd in $periodDirs) {
            $cand = Join-LedgerBaseAndRelPath -BasePath $pd.FullName -RelPath $cleanRel
            if (Test-Path -LiteralPath $cand -PathType Container) { return $cand }
        }
        $candY = Join-LedgerBaseAndRelPath -BasePath $yd.FullName -RelPath $cleanRel
        if (Test-Path -LiteralPath $candY -PathType Container) { return $candY }
    }

    # 3) ルート直下の N期 フォルダも念のためチェック
    $topPeriodDirs = @(Get-ChildItem -LiteralPath $rootNorm -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^\d+期$' })
    foreach ($tpd in $topPeriodDirs) {
        $candP = Join-LedgerBaseAndRelPath -BasePath $tpd.FullName -RelPath $cleanRel
        if (Test-Path -LiteralPath $candP -PathType Container) { return $candP }
    }
    return ""
}

function Add-LedgerIndexEntry {
    param(
        [hashtable]$Map,
        [string]$RelPath,
        [string]$FullPath,
        [string]$BasePath,
        [int]$Priority,
        [bool]$HasTxt
    )
    if ([string]::IsNullOrWhiteSpace($RelPath)) { return }
    $k = $RelPath.Trim().Trim('\')
    if ([string]::IsNullOrWhiteSpace($k)) { return }
    if ($Map.ContainsKey($k)) {
        $cur = $Map[$k]
        if ($Priority -gt [int]$cur.Priority -or ($Priority -eq [int]$cur.Priority -and $HasTxt -and -not [bool]$cur.HasTxt)) {
            $Map[$k] = @{ FullPath = $FullPath; BasePath = $BasePath; Priority = $Priority; HasTxt = $HasTxt }
        }
    } else {
        $Map[$k] = @{ FullPath = $FullPath; BasePath = $BasePath; Priority = $Priority; HasTxt = $HasTxt }
    }
}

function Scan-LedgerDateTreeIntoIndex {
    param(
        [string]$RootPath,
        [bool]$IsArchive,
        [int]$BasePriority,
        [hashtable]$AllDirsMap,
        [hashtable]$CandidatesMap
    )
    $rootNorm = Normalize-LedgerDirPath $RootPath
    if ([string]::IsNullOrWhiteSpace($rootNorm) -or -not (Test-Path -LiteralPath $rootNorm -PathType Container)) { return 0 }

    $skipRegex = '^(System Volume Information|\$RECYCLE\.BIN|Recovery|Config\.Msi|logs|data|tests|common|editor|workflow|gigafile|updater|backup)$'
    $dateRoots = New-Object System.Collections.ArrayList

    $topDirs = @(Get-ChildItem -LiteralPath $rootNorm -Directory -ErrorAction SilentlyContinue)
    foreach ($td in $topDirs) {
        if ($td.Name -match $skipRegex -or $td.Name.StartsWith('.')) { continue }
        if (Test-LedgerDateFolderName -Name $td.Name) {
            [void]$dateRoots.Add(@{ DateDir = $td; BasePath = $rootNorm; Priority = $BasePriority })
        } elseif ($IsArchive -and $td.Name -match '^\d{4}年$') {
            $subYearDirs = @(Get-ChildItem -LiteralPath $td.FullName -Directory -ErrorAction SilentlyContinue)
            foreach ($syd in $subYearDirs) {
                if ($syd.Name -match $skipRegex -or $syd.Name.StartsWith('.')) { continue }
                if ($syd.Name -match '^\d+期$') {
                    $pDates = @(Get-ChildItem -LiteralPath $syd.FullName -Directory -ErrorAction SilentlyContinue)
                    foreach ($pd in $pDates) {
                        if ($pd.Name -match $skipRegex -or $pd.Name.StartsWith('.')) { continue }
                        if (Test-LedgerDateFolderName -Name $pd.Name) {
                            [void]$dateRoots.Add(@{ DateDir = $pd; BasePath = (Normalize-LedgerDirPath $syd.FullName); Priority = ($BasePriority + 5) })
                        }
                    }
                } elseif (Test-LedgerDateFolderName -Name $syd.Name) {
                    [void]$dateRoots.Add(@{ DateDir = $syd; BasePath = (Normalize-LedgerDirPath $td.FullName); Priority = ($BasePriority + 2) })
                }
            }
        } elseif ($IsArchive -and $td.Name -match '^\d+期$') {
            $pDates2 = @(Get-ChildItem -LiteralPath $td.FullName -Directory -ErrorAction SilentlyContinue)
            foreach ($pd2 in $pDates2) {
                if ($pd2.Name -match $skipRegex -or $pd2.Name.StartsWith('.')) { continue }
                if (Test-LedgerDateFolderName -Name $pd2.Name) {
                    [void]$dateRoots.Add(@{ DateDir = $pd2; BasePath = (Normalize-LedgerDirPath $td.FullName); Priority = ($BasePriority + 3) })
                }
            }
        }
    }

    $scannedCount = 0
    foreach ($dr in $dateRoots) {
        $dateDirObj = $dr.DateDir
        $baseP      = [string]$dr.BasePath
        $prio       = [int]$dr.Priority
        $baseTrim   = $baseP.TrimEnd('\')

        $treeDirs = New-Object System.Collections.ArrayList
        [void]$treeDirs.Add($dateDirObj)
        $descendants = @(Get-ChildItem -LiteralPath $dateDirObj.FullName -Directory -Recurse -ErrorAction SilentlyContinue)
        foreach ($dd in $descendants) {
            if ($dd.Name -match $skipRegex -or $dd.Name.StartsWith('.')) { continue }
            [void]$treeDirs.Add($dd)
        }

        foreach ($d in $treeDirs) {
            $scannedCount++
            $fullN = Normalize-LedgerDirPath $d.FullName
            $rel = if ($fullN.Length -gt $baseTrim.Length) { $fullN.Substring($baseTrim.Length).TrimStart('\') } else { $d.Name }
            if ([string]::IsNullOrWhiteSpace($rel)) { continue }

            $hasTxt = Test-Path -LiteralPath (Join-Path $fullN "写真情報.txt")
            Add-LedgerIndexEntry -Map $AllDirsMap -RelPath $rel -FullPath $fullN -BasePath $baseP -Priority $prio -HasTxt $hasTxt

            $childDirs = @(Get-ChildItem -LiteralPath $fullN -Directory -ErrorAction SilentlyContinue | Where-Object { -not ($_.Name -match $skipRegex -or $_.Name.StartsWith('.')) })
            $realFiles = @(Get-ChildItem -LiteralPath $fullN -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -notmatch '^(scene\.txt|desktop\.ini|thumbs\.db)$' })
            $hasRealFiles = ($realFiles.Count -gt 0)
            if ($hasTxt -or ($childDirs.Count -eq 0 -and $hasRealFiles)) {
                Add-LedgerIndexEntry -Map $CandidatesMap -RelPath $rel -FullPath $fullN -BasePath $baseP -Priority $prio -HasTxt $hasTxt
            }
        }
    }
    return $scannedCount
}

function Build-PhotoToolsAllRootsIndex {
    param(
        [hashtable]$Config = @{},
        [scriptblock]$OnProgress = $null
    )
    $emit = {
        param([string]$m)
        if ($null -ne $OnProgress) { & $OnProgress $m }
    }

    $devAll = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $devCan = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $impAll = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $impCan = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $rawAll = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $rawCan = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)

    $rootSpecs = @(
        @{ Type = "Dev"; Label = "現像後(完了後)";         Path = (Get-LedgerCfgPath -Config $Config -Keys @("DevRoot", "DevelopedRoot", "DevRootDir")); IsArchive = $false; Prio = 20 },
        @{ Type = "Dev"; Label = "現像後(長期アーカイブ)"; Path = (Get-LedgerCfgPath -Config $Config -Keys @("DevelopedArchiveRoot"));                     IsArchive = $true;  Prio = 10 },
        @{ Type = "Imp"; Label = "取込元(作業用)";         Path = (Get-LedgerCfgPath -Config $Config -Keys @("ImportRoot2"));                              IsArchive = $false; Prio = 30 },
        @{ Type = "Imp"; Label = "取込元(完了後)";         Path = (Get-LedgerCfgPath -Config $Config -Keys @("ImportRoot1", "ImportRoot"));                IsArchive = $false; Prio = 20 },
        @{ Type = "Imp"; Label = "取込元(長期アーカイブ)"; Path = (Get-LedgerCfgPath -Config $Config -Keys @("ImportArchiveRoot"));                        IsArchive = $true;  Prio = 10 },
        @{ Type = "Raw"; Label = "RAW(作業用)";            Path = (Get-LedgerCfgPath -Config $Config -Keys @("RawSaveRoot2", "WorkRawRoot2"));             IsArchive = $false; Prio = 30 },
        @{ Type = "Raw"; Label = "RAW(完了後)";            Path = (Get-LedgerCfgPath -Config $Config -Keys @("RawSaveRoot", "WorkRawRoot"));               IsArchive = $false; Prio = 20 },
        @{ Type = "Raw"; Label = "RAW(長期アーカイブ)";    Path = (Get-LedgerCfgPath -Config $Config -Keys @("RawArchiveRoot"));                           IsArchive = $true;  Prio = 10 }
    )

    $seenPaths = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    $scannedDev = 0; $scannedImp = 0; $scannedRaw = 0

    foreach ($rs in $rootSpecs) {
        $p = Normalize-LedgerDirPath ([string]$rs.Path)
        if ([string]::IsNullOrWhiteSpace($p)) { continue }
        $dedupKey = "$($rs.Type)|$p"
        if ($seenPaths.ContainsKey($dedupKey)) { continue }
        $seenPaths[$dedupKey] = $true

        if (-not (Test-Path -LiteralPath $p -PathType Container)) {
            & $emit "  [スキップ] $($rs.Label): $p (未接続または未作成)"
            continue
        }
        & $emit "  スキャン中 [$($rs.Label)]: $p"
        if ($rs.Type -eq "Dev") {
            $c = Scan-LedgerDateTreeIntoIndex -RootPath $p -IsArchive ([bool]$rs.IsArchive) -BasePriority ([int]$rs.Prio) -AllDirsMap $devAll -CandidatesMap $devCan
            $scannedDev += $c
        } elseif ($rs.Type -eq "Imp") {
            $c = Scan-LedgerDateTreeIntoIndex -RootPath $p -IsArchive ([bool]$rs.IsArchive) -BasePriority ([int]$rs.Prio) -AllDirsMap $impAll -CandidatesMap $impCan
            $scannedImp += $c
        } else {
            $c = Scan-LedgerDateTreeIntoIndex -RootPath $p -IsArchive ([bool]$rs.IsArchive) -BasePriority ([int]$rs.Prio) -AllDirsMap $rawAll -CandidatesMap $rawCan
            $scannedRaw += $c
        }
        & $emit "    -> 完了 ($($rs.Label): 走査 ${c} フォルダ)"
    }

    return [PSCustomObject]@{
        DevAll     = $devAll
        DevCan     = $devCan
        ImpAll     = $impAll
        ImpCan     = $impCan
        RawAll     = $rawAll
        RawCan     = $rawCan
        ScannedDev = $scannedDev
        ScannedImp = $scannedImp
        ScannedRaw = $scannedRaw
    }
}

function Invoke-PhotoLedgerFullBackfillAndHeal {
    param(
        [hashtable]$Config = @{},
        [scriptblock]$OnProgress = $null
    )
    $emit = {
        param([string]$m)
        if ($null -ne $OnProgress) { & $OnProgress $m }
    }

    $excelPath = Get-ExcelLedgerPathFromConfig -Config $Config
    & $emit "[1/3] 全ルート（現像後・取込元・RAW × 作業用/完了後/長期アーカイブ）を横断スキャン中..."
    $idx = Build-PhotoToolsAllRootsIndex -Config $Config -OnProgress $OnProgress

    # 全3系統の候補 RelPath の和集合を構築
    $unionSet = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($k in $idx.DevCan.Keys) { $unionSet[$k] = $true }
    foreach ($k in $idx.ImpCan.Keys) { $unionSet[$k] = $true }
    foreach ($k in $idx.RawCan.Keys) { $unionSet[$k] = $true }

    # 同一日付フォルダにサブフォルダ候補があるのに日付直下に写真情報.txtが無いケースを除外
    $parentDatesWithSubs = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($k in $unionSet.Keys) {
        if ($k.Contains('\')) {
            $topSeg = ($k -split '\\')[0]
            $parentDatesWithSubs[$topSeg] = $true
        }
    }

    $candKeys = New-Object System.Collections.Generic.List[string]
    foreach ($k in $unionSet.Keys) {
        if (-not $k.Contains('\') -and $parentDatesWithSubs.ContainsKey($k)) {
            $hasAnyTxt = ($idx.DevCan.ContainsKey($k) -and [bool]$idx.DevCan[$k].HasTxt) -or
                         ($idx.ImpCan.ContainsKey($k) -and [bool]$idx.ImpCan[$k].HasTxt) -or
                         ($idx.RawCan.ContainsKey($k) -and [bool]$idx.RawCan[$k].HasTxt)
            if (-not $hasAnyTxt) { continue }
        }
        [void]$candKeys.Add($k)
    }
    $candKeys.Sort([System.StringComparer]::OrdinalIgnoreCase)

    & $emit "[2/3] 抽出候補 $($candKeys.Count) フォルダ（現像後: $($idx.DevCan.Count) / 取込元: $($idx.ImpCan.Count) / RAW: $($idx.RawCan.Count)）のメタデータ解析中..."
    $hasReadPhotoInfo = ($null -ne (Get-Command Read-PhotoInfoTxt -ErrorAction SilentlyContinue))
    $flatRecords = New-Object System.Collections.Generic.List[hashtable]

    $ci = 0
    foreach ($rel in $candKeys) {
        $ci++
        if ($ci -eq 1 -or ($ci % 50 -eq 0) -or $ci -eq $candKeys.Count) {
            & $emit "  メタデータ解析進捗: $ci / $($candKeys.Count) フォルダ..."
        }

        $devEntry = if ($idx.DevAll.ContainsKey($rel)) { $idx.DevAll[$rel] } else { $null }
        $impEntry = if ($idx.ImpAll.ContainsKey($rel)) { $idx.ImpAll[$rel] } else { $null }
        $rawEntry = if ($idx.RawAll.ContainsKey($rel)) { $idx.RawAll[$rel] } else { $null }

        $devBase = if ($null -ne $devEntry) { [string]$devEntry.BasePath } else { "" }
        $impBase = if ($null -ne $impEntry) { [string]$impEntry.BasePath } else { "" }
        $rawBase = if ($null -ne $rawEntry) { [string]$rawEntry.BasePath } else { "" }

        # 写真情報.txt 読込元（テキストあり優先: 現像後 → 取込元 → RAW、なければフォルダ実体優先: 現像後 → 取込元 → RAW）
        $sourceFolder = ""
        if ($null -ne $devEntry -and [bool]$devEntry.HasTxt) { $sourceFolder = [string]$devEntry.FullPath }
        elseif ($null -ne $impEntry -and [bool]$impEntry.HasTxt) { $sourceFolder = [string]$impEntry.FullPath }
        elseif ($null -ne $rawEntry -and [bool]$rawEntry.HasTxt) { $sourceFolder = [string]$rawEntry.FullPath }
        elseif ($null -ne $devEntry) { $sourceFolder = [string]$devEntry.FullPath }
        elseif ($null -ne $impEntry) { $sourceFolder = [string]$impEntry.FullPath }
        elseif ($null -ne $rawEntry) { $sourceFolder = [string]$rawEntry.FullPath }

        $topDate = Resolve-LedgerDateFromRelPath -RelPath $rel
        if ([string]::IsNullOrWhiteSpace($topDate)) {
            $topDate = ($rel -split '\\')[0]
            if ($topDate -match '^(\d{4})[-_](\d{2})[-_](\d{2})') { $topDate = "$($Matches[1])_$($Matches[2])_$($Matches[3])" }
            elseif ($topDate -match '^(\d{4})(\d{2})(\d{2})') { $topDate = "$($Matches[1])_$($Matches[2])_$($Matches[3])" }
        }
        $leafName = [System.IO.Path]::GetFileName($rel)

        if ($hasReadPhotoInfo -and -not [string]::IsNullOrWhiteSpace($sourceFolder)) {
            $info = Read-PhotoInfoTxt -FolderPath $sourceFolder -Config $Config
            $dateVal = Get-ExcelRecVal $info "DateStr" $topDate
            if ([string]::IsNullOrWhiteSpace($dateVal) -or (-not (Test-LedgerValidShootDate -DateText $dateVal) -and (Test-LedgerValidShootDate -DateText $topDate))) {
                $dateVal = $topDate
            }

            $persons = $null
            if ($info -is [System.Collections.IDictionary] -and $info.Contains("Persons")) { $persons = $info["Persons"] }
            elseif ($null -ne $info.PSObject.Properties["Persons"]) { $persons = $info.Persons }

            if ($null -ne $persons -and @($persons).Count -gt 0) {
                $pIdx = 1
                foreach ($p in @($persons)) {
                    $pX = Get-ExcelRecVal $p "XAccount"
                    $pXUrl = Get-ExcelRecVal $p "XUrl"
                    if ([string]::IsNullOrWhiteSpace($pXUrl) -and -not [string]::IsNullOrWhiteSpace($pX)) {
                        $pXUrl = "https://x.com/" + $pX.TrimStart('@')
                    }
                    $pCom = Get-ExcelRecVal $p "Comment"
                    if ([string]::IsNullOrWhiteSpace($pCom)) { $pCom = Get-ExcelRecVal $info "Notes" (Get-ExcelRecVal $info "Comment") }
                    [void]$flatRecords.Add(@{
                        DateStr       = $dateVal
                        Category      = Get-ExcelRecVal $info "Category" ""
                        EventName     = Get-ExcelRecVal $info "EventName"
                        CostumeOrChar = Get-ExcelRecVal $p "CostumeOrChar" (Get-ExcelRecVal $info "CostumeOrChar")
                        Name          = Get-ExcelRecVal $p "Name"
                        XAccount      = $pX
                        XUrl          = $pXUrl
                        MultiFolder   = Get-ExcelRecVal $info "MultiFolder"
                        SentStatus    = Get-ExcelRecVal $info "SentStatus"
                        Comment       = $pCom
                        MegaLink      = Get-ExcelRecVal $info "MegaLink"
                        GigaFileLink  = Get-ExcelRecVal $info "GigaFileLink" (Get-ExcelRecVal $info "ShareUrl")
                        RelPath       = $rel
                        FolderName    = $leafName
                        ImportFolder  = $impBase
                        DevFolder     = $devBase
                        RawFolder     = $rawBase
                        PersonIndex   = [string]$pIdx
                    })
                    $pIdx++
                }
            } else {
                [void]$flatRecords.Add(@{
                    DateStr       = $dateVal
                    Category      = Get-ExcelRecVal $info "Category" ""
                    EventName     = Get-ExcelRecVal $info "EventName"
                    CostumeOrChar = Get-ExcelRecVal $info "CostumeOrChar"
                    Name          = Get-ExcelRecVal $info "Name"
                    XAccount      = Get-ExcelRecVal $info "XAccount"
                    XUrl          = Get-ExcelRecVal $info "XUrl"
                    MultiFolder   = Get-ExcelRecVal $info "MultiFolder"
                    SentStatus    = Get-ExcelRecVal $info "SentStatus"
                    Comment       = Get-ExcelRecVal $info "Comment" (Get-ExcelRecVal $info "Notes")
                    MegaLink      = Get-ExcelRecVal $info "MegaLink"
                    GigaFileLink  = Get-ExcelRecVal $info "GigaFileLink" (Get-ExcelRecVal $info "ShareUrl")
                    RelPath       = $rel
                    FolderName    = $leafName
                    ImportFolder  = $impBase
                    DevFolder     = $devBase
                    RawFolder     = $rawBase
                    PersonIndex   = "1"
                })
            }
        } else {
            [void]$flatRecords.Add(@{
                DateStr       = $topDate
                Category      = ""
                EventName     = ""
                CostumeOrChar = ""
                Name          = ""
                XAccount      = ""
                XUrl          = ""
                MultiFolder   = ""
                SentStatus    = "未送付"
                Comment       = ""
                MegaLink      = ""
                GigaFileLink  = ""
                RelPath       = $rel
                FolderName    = $leafName
                ImportFolder  = $impBase
                DevFolder     = $devBase
                RawFolder     = $rawBase
                PersonIndex   = "1"
            })
        }
    }

    & $emit "[3/3] 台帳のアップサート・既存行の空欄補完＆リンク切れ自動修復を実行中..."

    return (Invoke-WithPhotoLedgerLock -XlsxPath $excelPath -ScriptBlock {
        $headers = Get-PhotoLedgerHeaders
        $colCount = $headers.Count
        $existingRows = @(Read-XlsxRows -XlsxPath $excelPath)
        $dataRows = New-Object System.Collections.ArrayList

        $idxByRel     = @{}
        $idxByDev     = @{}
        $idxByDateFld = @{}
        $registerRowKeys = {
            param([int]$RowIndex, [string[]]$RowVals)
            $rIdx = if ([string]::IsNullOrWhiteSpace($RowVals[17])) { "1" } else { $RowVals[17] }
            if (-not [string]::IsNullOrWhiteSpace($RowVals[12])) {
                $kRel = "$($RowVals[12])|$rIdx"
                if (-not $idxByRel.ContainsKey($kRel)) { $idxByRel[$kRel] = $RowIndex }
            }
            $fullDev = Join-LedgerBaseAndRelPath -BasePath $RowVals[15] -RelPath $RowVals[12]
            if (-not [string]::IsNullOrWhiteSpace($fullDev)) {
                $kDev = "$fullDev|$rIdx"
                if (-not $idxByDev.ContainsKey($kDev)) { $idxByDev[$kDev] = $RowIndex }
            }
            if (-not [string]::IsNullOrWhiteSpace($RowVals[0]) -and -not [string]::IsNullOrWhiteSpace($RowVals[13])) {
                $kDf = "$($RowVals[0])|$($RowVals[13])|$rIdx"
                if (-not $idxByDateFld.ContainsKey($kDf)) { $idxByDateFld[$kDf] = $RowIndex }
            }
        }

        if ($existingRows.Count -gt 1) {
            $oldHeader = $existingRows[0]
            $colMap = New-Object int[] $colCount
            for ($c = 0; $c -lt $colCount; $c++) {
                $hName = $headers[$c]
                $oldIdx = [Array]::IndexOf($oldHeader, $hName)
                if ($oldIdx -lt 0 -and $hName -eq "催事・場所名") { $oldIdx = [Array]::IndexOf($oldHeader, "イベント名") }
                if ($oldIdx -lt 0 -and $hName -eq "催事・場所名") { $oldIdx = [Array]::IndexOf($oldHeader, "イベント・場所") }
                if ($oldIdx -lt 0 -and $hName -eq "モデル名")     { $oldIdx = [Array]::IndexOf($oldHeader, "名前") }
                if ($oldIdx -lt 0 -and $hName -eq "衣装・キャラ名") { $oldIdx = [Array]::IndexOf($oldHeader, "衣装・キャラ") }
                if ($oldIdx -lt 0 -and $hName -eq "人物連番")     { $oldIdx = [Array]::IndexOf($oldHeader, "枠番号") }
                if ($oldIdx -lt 0 -and $hName -eq "コメント")     { $oldIdx = [Array]::IndexOf($oldHeader, "メモ") }
                if ($oldIdx -lt 0 -and $hName -eq "ギガファイル便リンク") { $oldIdx = [Array]::IndexOf($oldHeader, "ギガファイル便URL") }
                if ($oldIdx -lt 0 -and $hName -eq "MEGAリンク")   { $oldIdx = [Array]::IndexOf($oldHeader, "MEGA共有URL") }
                if ($oldIdx -lt 0 -and $hName -eq "取込フォルダ") {
                    foreach ($alias in @("取込フォルダパス", "カメラ取り込み元", "取込元フォルダ")) {
                        $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                        if ($oldIdx -ge 0) { break }
                    }
                }
                if ($oldIdx -lt 0 -and $hName -eq "現像後フォルダ") { $oldIdx = [Array]::IndexOf($oldHeader, "現像後フォルダパス") }
                if ($oldIdx -lt 0 -and $hName -eq "RAWフォルダ") {
                    foreach ($alias in @("RAWフォルダパス", "作業用RAW", "RAW保存先")) {
                        $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                        if ($oldIdx -ge 0) { break }
                    }
                }
                if ($oldIdx -lt 0 -and $hName -eq "データ送付状況") {
                    foreach ($alias in @("送付状況", "送付済み", "送付済", "データ送付済み", "データ送付済", "データ送付")) {
                        $oldIdx = [Array]::IndexOf($oldHeader, $alias)
                        if ($oldIdx -ge 0) { break }
                    }
                }
                $colMap[$c] = $oldIdx
            }
            $sentColIdx = [Array]::IndexOf($headers, "データ送付状況")
            for ($r = 1; $r -lt $existingRows.Count; $r++) {
                $oldRow = $existingRows[$r]
                $oldLen = $oldRow.Count
                $newRow = New-Object string[] $colCount
                for ($c = 0; $c -lt $colCount; $c++) {
                    $oi = $colMap[$c]
                    if ($oi -ge 0 -and $oi -lt $oldLen) {
                        $cellVal = [string]$oldRow[$oi]
                        if ($c -eq $sentColIdx -and $cellVal -eq "送付済") { $cellVal = "送付済み" }
                        $newRow[$c] = $cellVal
                    } else {
                        $newRow[$c] = ""
                    }
                }
                Normalize-LedgerRowPathsAndLinks -RowVals $newRow
                $rowPos = $dataRows.Add($newRow)
                & $registerRowKeys $rowPos $newRow
            }
        }

        $nowStr = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
        $newRowsAdded = 0
        $existingRowsSynced = 0
        $impFilled = 0
        $devFilled = 0
        $rawFilled = 0
        $brokenRepaired = 0
        $dateRepaired = 0
        $categoryCleared = 0
        $unresolvedPaths = 0

        foreach ($rec in $flatRecords) {
            $dateStr      = [string]$rec["DateStr"]
            $category     = if ($null -ne $rec["Category"]) { ([string]$rec["Category"]).Trim() } else { "" }
            $eventName    = [string]$rec["EventName"]
            $costume      = [string]$rec["CostumeOrChar"]
            $name         = [string]$rec["Name"]
            $xAccount     = [string]$rec["XAccount"]
            $xUrl         = [string]$rec["XUrl"]
            if ([string]::IsNullOrWhiteSpace($xUrl) -and -not [string]::IsNullOrWhiteSpace($xAccount)) { $xUrl = "https://x.com/" + $xAccount.TrimStart('@') }
            $multiFlag    = [string]$rec["MultiFolder"]
            $sentStatus   = [string]$rec["SentStatus"]
            if ($sentStatus -eq "送付済") { $sentStatus = "送付済み" }
            $comment      = [string]$rec["Comment"]
            $megaLink     = [string]$rec["MegaLink"]
            $gigaLink     = [string]$rec["GigaFileLink"]
            if ([string]::IsNullOrWhiteSpace($sentStatus)) {
                $sentStatus = if (-not [string]::IsNullOrWhiteSpace($gigaLink)) { "送付済み" } else { "未送付" }
            }
            $relPath      = [string]$rec["RelPath"]
            $folderName   = [string]$rec["FolderName"]
            $importFolder = [string]$rec["ImportFolder"]
            $devFolder    = [string]$rec["DevFolder"]
            $rawFolder    = [string]$rec["RawFolder"]
            $personIdx    = if (-not [string]::IsNullOrWhiteSpace([string]$rec["PersonIndex"])) { [string]$rec["PersonIndex"] } else { "1" }

            $rowArr = [string[]]@(
                $dateStr, $category, $eventName, $costume, $name, $xAccount, $xUrl, $multiFlag,
                $sentStatus, $comment, $megaLink, $gigaLink, $relPath, $folderName,
                $importFolder, $devFolder, $rawFolder, $personIdx, $nowStr, "", "", ""
            )
            Normalize-LedgerRowPathsAndLinks -RowVals $rowArr

            $cleanRel = $rowArr[12]
            $fullDevKey = Join-LedgerBaseAndRelPath -BasePath $rowArr[15] -RelPath $cleanRel
            $matchedIndex = -1
            if (-not [string]::IsNullOrWhiteSpace($cleanRel)) {
                $kRel = "$cleanRel|$personIdx"
                if ($idxByRel.ContainsKey($kRel)) { $matchedIndex = [int]$idxByRel[$kRel] }
            }
            if ($matchedIndex -lt 0 -and -not [string]::IsNullOrWhiteSpace($fullDevKey)) {
                $kDev = "$fullDevKey|$personIdx"
                if ($idxByDev.ContainsKey($kDev)) { $matchedIndex = [int]$idxByDev[$kDev] }
            }
            if ($matchedIndex -lt 0 -and -not [string]::IsNullOrWhiteSpace($dateStr) -and -not [string]::IsNullOrWhiteSpace($rowArr[13])) {
                $kDf = "$dateStr|$($rowArr[13])|$personIdx"
                if ($idxByDateFld.ContainsKey($kDf)) { $matchedIndex = [int]$idxByDateFld[$kDf] }
            }

            if ($matchedIndex -ge 0) {
                $existingArr = $dataRows[$matchedIndex]
                if (-not (Test-LedgerValidShootDate -DateText ([string]$existingArr[0])) -and (Test-LedgerValidShootDate -DateText ([string]$rowArr[0]))) {
                    $dateRepaired++
                }
                # 新レコードにメタデータが無い（写真情報.txt未作成の未現像等）場合は既存台帳の手入力メタデータを保全
                for ($mc = 0; $mc -le 11; $mc++) {
                    if ([string]::IsNullOrWhiteSpace($rowArr[$mc]) -and -not [string]::IsNullOrWhiteSpace($existingArr[$mc])) {
                        if ($mc -eq 0 -and -not (Test-LedgerValidShootDate -DateText ([string]$existingArr[0]))) { continue }
                        if ($mc -eq 1 -and ([string]$existingArr[1]).Trim() -eq "イベント" -and (Test-LedgerRowMetadataEmpty -RowVals $existingArr)) {
                            $categoryCleared++
                            continue
                        }
                        $rowArr[$mc] = $existingArr[$mc]
                    }
                }
                if ($rowArr[8] -eq "未送付" -and $existingArr[8] -eq "送付済み" -and [string]::IsNullOrWhiteSpace([string]$rec["SentStatus"])) {
                    $rowArr[8] = "送付済み"
                }
                # フォルダベース列: 空欄補完・リンク切れ修復を正確に集計しつつ反映（未発見時は既存保全）
                for ($bc = 14; $bc -le 16; $bc++) {
                    $oldBase = Normalize-LedgerDirPath ([string]$existingArr[$bc])
                    $newBase = Normalize-LedgerDirPath ([string]$rowArr[$bc])
                    if ([string]::IsNullOrWhiteSpace($newBase)) {
                        if (-not [string]::IsNullOrWhiteSpace($oldBase)) {
                            $rowArr[$bc] = $oldBase
                        }
                    } elseif ([string]::IsNullOrWhiteSpace($oldBase)) {
                        if ($bc -eq 14) { $impFilled++ }
                        elseif ($bc -eq 15) { $devFilled++ }
                        else { $rawFilled++ }
                    } elseif (-not ($oldBase -ieq $newBase)) {
                        $oldFull = Join-LedgerBaseAndRelPath -BasePath $oldBase -RelPath $cleanRel
                        $oldAlive = (-not [string]::IsNullOrWhiteSpace($oldFull) -and (Test-Path -LiteralPath $oldFull -PathType Container))
                        if (-not $oldAlive) {
                            $brokenRepaired++
                        }
                    }
                }
                Normalize-LedgerRowPathsAndLinks -RowVals $rowArr
                $dataRows[$matchedIndex] = $rowArr
                & $registerRowKeys $matchedIndex $rowArr
                $existingRowsSynced++
            } else {
                $newPos = $dataRows.Add($rowArr)
                & $registerRowKeys $newPos $rowArr
                $newRowsAdded++
            }
        }

        # 全既存行の相対パス異常修復・撮影日誤記修復・空データ区分クリア＆リンク切れ自動修復（セルフヒーリング）
        $colSpecs = @(
            @{ ColIdx = 14; Map = $idx.ImpAll; Kind = "Imp" },
            @{ ColIdx = 15; Map = $idx.DevAll; Kind = "Dev" },
            @{ ColIdx = 16; Map = $idx.RawAll; Kind = "Raw" }
        )

        $repairedBrokenRelIndices = New-Object System.Collections.Generic.HashSet[int]
        for ($r = 0; $r -lt $dataRows.Count; $r++) {
            $row = $dataRows[$r]
            Normalize-LedgerRowPathsAndLinks -RowVals $row
            $rel = [string]$row[12]
            if ([string]::IsNullOrWhiteSpace($rel)) {
                $dt = ([string]$row[0]).Trim().Replace('-', '_')
                $fn = ([string]$row[13]).Trim()
                if (-not [string]::IsNullOrWhiteSpace($dt) -and -not [string]::IsNullOrWhiteSpace($fn)) {
                    $rel = if ($fn -ieq $dt) { $dt } else { "$dt\$fn" }
                    $row[12] = $rel
                }
            }

            $rowHealed = $false
            # 相対パスに日付が含まれない異常行（例: ベース列に日付＋フォルダ名が混入した行）をO/P/Q列から修復
            if ([string]::IsNullOrWhiteSpace((Resolve-LedgerDateFromRelPath -RelPath $rel))) {
                $extracted = $null
                foreach ($bCol in @(15, 14, 16)) {
                    $candPath = [string]$row[$bCol]
                    if (-not [string]::IsNullOrWhiteSpace($candPath)) {
                        $extracted = Resolve-LedgerBaseAndRelFromPath -FullPath $candPath
                        if ($null -ne $extracted) { break }
                    }
                }
                if ($null -ne $extracted) {
                    $rel = [string]$extracted.RelPath
                    $row[12] = $rel
                    $row[13] = [System.IO.Path]::GetFileName($rel)
                    foreach ($bCol in @(14, 15, 16)) {
                        $bv = Normalize-LedgerDirPath ([string]$row[$bCol])
                        if (-not [string]::IsNullOrWhiteSpace($bv)) {
                            $cleanedB = ConvertTo-LedgerBasePath -FullOrBasePath $bv -RelPath $rel
                            if ($cleanedB -ieq $bv) {
                                $ex2 = Resolve-LedgerBaseAndRelFromPath -FullPath $bv
                                if ($null -ne $ex2 -and ([string]$ex2.RelPath -ieq $rel)) {
                                    $cleanedB = [string]$ex2.BasePath
                                }
                            }
                            $row[$bCol] = $cleanedB
                        }
                    }
                    [void]$repairedBrokenRelIndices.Add($r)
                    $brokenRepaired++
                    $rowHealed = $true
                }
            }

            # 撮影日が空欄または不正（フォルダ名誤混入など）の場合は相対パス／ベースパスから自動修復
            $curDateText = [string]$row[0]
            if (-not (Test-LedgerValidShootDate -DateText $curDateText)) {
                $repairedDate = Resolve-LedgerDateFromRelPath -RelPath $rel
                if ([string]::IsNullOrWhiteSpace($repairedDate)) {
                    $repairedDate = Resolve-LedgerDateFromAnyPath -Paths @([string]$row[14], [string]$row[15], [string]$row[16])
                }
                if (-not [string]::IsNullOrWhiteSpace($repairedDate)) {
                    $row[0] = $repairedDate
                    $dateRepaired++
                    $rowHealed = $true
                }
            }

            # メタデータ未登録なのに撮影区分だけ「イベント」が仮入りしている既存行を空白へクリア
            if (([string]$row[1]).Trim() -eq "イベント" -and (Test-LedgerRowMetadataEmpty -RowVals $row)) {
                $row[1] = ""
                $categoryCleared++
                $rowHealed = $true
            }

            if (-not [string]::IsNullOrWhiteSpace($rel)) {
                foreach ($cs in $colSpecs) {
                    $ci = [int]$cs.ColIdx
                    $dirMap = $cs.Map
                    $curBase = Normalize-LedgerDirPath ([string]$row[$ci])

                    if ([string]::IsNullOrWhiteSpace($curBase)) {
                        if ($dirMap.ContainsKey($rel)) {
                            $row[$ci] = [string]$dirMap[$rel].BasePath
                            if ($cs.Kind -eq "Imp") { $impFilled++ }
                            elseif ($cs.Kind -eq "Dev") { $devFilled++ }
                            else { $rawFilled++ }
                            $rowHealed = $true
                        }
                    } else {
                        $curFull = Join-LedgerBaseAndRelPath -BasePath $curBase -RelPath $rel
                        $existsNow = (-not [string]::IsNullOrWhiteSpace($curFull) -and (Test-Path -LiteralPath $curFull -PathType Container))
                        if (-not $existsNow) {
                            if ($dirMap.ContainsKey($rel)) {
                                $newBase = [string]$dirMap[$rel].BasePath
                                if (-not ($newBase -ieq $curBase)) {
                                    $row[$ci] = $newBase
                                    $brokenRepaired++
                                    $rowHealed = $true
                                }
                            } else {
                                # 一時的な外付けドライブ未接続等に備え、既存パスは消去せず保全して未発見カウントのみ計上
                                $unresolvedPaths++
                            }
                        }
                    }
                }
            }

            if ($rowHealed) {
                Normalize-LedgerRowPathsAndLinks -RowVals $row
                $row[18] = $nowStr
            }
        }

        # 相対パス異常修復によって既存正規行と重複した空メタデータ行を安全統合
        if ($repairedBrokenRelIndices.Count -gt 0) {
            $canonicalByKey = New-Object System.Collections.Hashtable([System.StringComparer]::OrdinalIgnoreCase)
            for ($r = 0; $r -lt $dataRows.Count; $r++) {
                if ($repairedBrokenRelIndices.Contains($r)) { continue }
                $rw = $dataRows[$r]
                $rk = ([string]$rw[12]).Trim().Trim('\')
                $pi = if ([string]::IsNullOrWhiteSpace([string]$rw[17])) { "1" } else { ([string]$rw[17]).Trim() }
                if (-not [string]::IsNullOrWhiteSpace($rk)) {
                    $key = "$rk|$pi"
                    if (-not $canonicalByKey.ContainsKey($key)) { $canonicalByKey[$key] = $rw }
                }
            }
            $removeIndices = New-Object System.Collections.Generic.HashSet[int]
            foreach ($ri in $repairedBrokenRelIndices) {
                $repRow = $dataRows[$ri]
                $rk = ([string]$repRow[12]).Trim().Trim('\')
                $pi = if ([string]::IsNullOrWhiteSpace([string]$repRow[17])) { "1" } else { ([string]$repRow[17]).Trim() }
                $key = "$rk|$pi"
                if (-not [string]::IsNullOrWhiteSpace($rk) -and $canonicalByKey.ContainsKey($key) -and (Test-LedgerRowMetadataEmpty -RowVals $repRow)) {
                    $targetRow = $canonicalByKey[$key]
                    foreach ($bc in @(14, 15, 16)) {
                        if ([string]::IsNullOrWhiteSpace([string]$targetRow[$bc]) -and -not [string]::IsNullOrWhiteSpace([string]$repRow[$bc])) {
                            $targetRow[$bc] = $repRow[$bc]
                            Normalize-LedgerRowPathsAndLinks -RowVals $targetRow
                            $targetRow[18] = $nowStr
                        }
                    }
                    [void]$removeIndices.Add($ri)
                }
            }
            if ($removeIndices.Count -gt 0) {
                $filteredRows = New-Object System.Collections.ArrayList
                for ($r = 0; $r -lt $dataRows.Count; $r++) {
                    if (-not $removeIndices.Contains($r)) { [void]$filteredRows.Add($dataRows[$r]) }
                }
                $dataRows = $filteredRows
            }
        }

        $outRows = New-Object System.Collections.ArrayList
        [void]$outRows.Add([string[]]$headers)
        foreach ($dr in $dataRows) {
            [void]$outRows.Add($dr)
        }

        if ($dataRows.Count -gt 0 -or (Test-Path -LiteralPath $excelPath)) {
            Write-XlsxRows -XlsxPath $excelPath -Rows ([object[]]$outRows.ToArray())
        }
        $viewerPath = Get-PhotoLedgerViewerCopyPath -XlsxPath $excelPath
        $viewerExists = (-not [string]::IsNullOrWhiteSpace($viewerPath) -and (Test-Path -LiteralPath $viewerPath))

        return [PSCustomObject]@{
            ScannedDevDirs      = $idx.ScannedDev
            ScannedImpDirs      = $idx.ScannedImp
            ScannedRawDirs      = $idx.ScannedRaw
            CandidateCount      = $candKeys.Count
            NewRowsAdded        = $newRowsAdded
            ExistingRowsSynced  = $existingRowsSynced
            ImportFilled        = $impFilled
            DevFilled           = $devFilled
            RawFilled           = $rawFilled
            BrokenRepaired      = $brokenRepaired
            DateRepaired        = $dateRepaired
            CategoryCleared     = $categoryCleared
            UnresolvedPaths     = $unresolvedPaths
            TotalRows           = $dataRows.Count
            ExcelPath           = $excelPath
            ViewerCopyPath      = $viewerPath
            ViewerCopySynced    = $viewerExists
        }
    })
}
