#requires -Version 5.1
# ==============================================================================
# LegacyMergerCore.ps1 - 旧撮影DB（イベント／併せ）2段階変換・統合エンジン
# ・既存 PhotoTools (PS版 / VB.NET版) には一切依存しない単独完結モジュール
# ・Excel COM 非依存の OpenXML マルチシート読込＆22列台帳書込 (PhotoTools 100%互換)
# ・settings.ini 全8ルート検索 + 日付単位／個別フォルダ手動解決
# ・既存優先・空欄補完マージ + 自動バックアップ + OS排他Mutex + _閲覧用.xlsx 同期
# ==============================================================================
Set-StrictMode -Version Latest

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Xml

if (-not ([System.Management.Automation.PSTypeName]'PhotoToolsLegacyXlsxEngine').Type) {
    $csharpSource = @'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

public class LegacySheetInfo
{
    public string Name { get; set; }
    public string SheetId { get; set; }
    public string TargetPath { get; set; }
}

public static class PhotoToolsLegacyXlsxEngine
{
    public static readonly string[] Headers22 = new string[]
    {
        "撮影日", "撮影区分", "催事・場所名", "衣装・キャラ名", "モデル名",
        "Xアカウント", "X_URL", "複数フォルダ", "データ送付状況", "コメント",
        "MEGAリンク", "ギガファイル便リンク", "相対パス", "フォルダ名",
        "取込フォルダ", "現像後フォルダ", "RAWフォルダ", "人物連番",
        "最終更新日時", "取込リンク", "現像後リンク", "RAWリンク"
    };

    private static readonly double[] ColWidths22 = new double[]
    {
        13, 11, 24, 24, 18,
        18, 28, 12, 13, 28,
        30, 30, 26, 18,
        24, 24, 24, 10,
        20, 36, 36, 36
    };

    private static string CopyToTempRead(string srcPath)
    {
        string tempFile = Path.Combine(Path.GetTempPath(), "pt_leg_" + Guid.NewGuid().ToString("N") + Path.GetExtension(srcPath));
        using (FileStream src = new FileStream(srcPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (FileStream dst = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            src.CopyTo(dst);
        }
        return tempFile;
    }

    public static List<LegacySheetInfo> GetWorkbookSheets(string xlsxPath)
    {
        List<LegacySheetInfo> list = new List<LegacySheetInfo>();
        if (string.IsNullOrWhiteSpace(xlsxPath) || !File.Exists(xlsxPath)) return list;
        string temp = CopyToTempRead(xlsxPath);
        try
        {
            using (ZipArchive zip = ZipFile.OpenRead(temp))
            {
                Dictionary<string, string> relMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                ZipArchiveEntry relsEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
                if (relsEntry != null)
                {
                    using (Stream sr = relsEntry.Open())
                    {
                        XmlDocument rdoc = new XmlDocument();
                        rdoc.Load(sr);
                        XmlNamespaceManager rns = new XmlNamespaceManager(rdoc.NameTable);
                        rns.AddNamespace("r", "http://schemas.openxmlformats.org/package/2006/relationships");
                        XmlNodeList relNodes = rdoc.SelectNodes("//r:Relationship", rns);
                        if (relNodes != null)
                        {
                            foreach (XmlNode rn in relNodes)
                            {
                                string id = rn.Attributes["Id"] != null ? rn.Attributes["Id"].Value : "";
                                string target = rn.Attributes["Target"] != null ? rn.Attributes["Target"].Value : "";
                                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
                                {
                                    string normTarget = target.Replace('\\', '/').TrimStart('/');
                                    if (!normTarget.StartsWith("xl/", StringComparison.OrdinalIgnoreCase))
                                    {
                                        normTarget = "xl/" + normTarget;
                                    }
                                    relMap[id] = normTarget;
                                }
                            }
                        }
                    }
                }

                ZipArchiveEntry wbEntry = zip.GetEntry("xl/workbook.xml");
                if (wbEntry != null)
                {
                    using (Stream sr = wbEntry.Open())
                    {
                        XmlDocument wdoc = new XmlDocument();
                        wdoc.Load(sr);
                        XmlNamespaceManager wns = new XmlNamespaceManager(wdoc.NameTable);
                        wns.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                        wns.AddNamespace("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                        XmlNodeList sheetNodes = wdoc.SelectNodes("//x:sheets/x:sheet", wns);
                        if (sheetNodes != null)
                        {
                            int idx = 1;
                            foreach (XmlNode sn in sheetNodes)
                            {
                                string name = sn.Attributes["name"] != null ? sn.Attributes["name"].Value : ("Sheet" + idx);
                                string sid = sn.Attributes["sheetId"] != null ? sn.Attributes["sheetId"].Value : idx.ToString();
                                string rid = "";
                                if (sn.Attributes["r:id"] != null) rid = sn.Attributes["r:id"].Value;
                                else if (sn.Attributes["id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships"] != null)
                                    rid = sn.Attributes["id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships"].Value;

                                string targetPath = "";
                                if (!string.IsNullOrEmpty(rid) && relMap.ContainsKey(rid))
                                {
                                    targetPath = relMap[rid];
                                }
                                else
                                {
                                    targetPath = "xl/worksheets/sheet" + idx + ".xml";
                                }

                                list.Add(new LegacySheetInfo
                                {
                                    Name = name,
                                    SheetId = sid,
                                    TargetPath = targetPath
                                });
                                idx++;
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
        return list;
    }

    private static bool IsDateNumFmtId(int numFmtId, Dictionary<int, string> customFmts)
    {
        if ((numFmtId >= 14 && numFmtId <= 22) || (numFmtId >= 27 && numFmtId <= 36) ||
            (numFmtId >= 45 && numFmtId <= 47) || (numFmtId >= 50 && numFmtId <= 58))
        {
            return true;
        }
        string code;
        if (customFmts.TryGetValue(numFmtId, out code) && !string.IsNullOrEmpty(code))
        {
            string cleaned = Regex.Replace(code, "\"[^\"]*\"|\\[[^\\]]*\\]", "");
            if (Regex.IsMatch(cleaned, "[yYdD]") && Regex.IsMatch(cleaned, "[mM]"))
            {
                return true;
            }
        }
        return false;
    }

    private static string GetZeroPadFormat(int numFmtId, Dictionary<int, string> customFmts)
    {
        string code;
        if (customFmts.TryGetValue(numFmtId, out code) && !string.IsNullOrEmpty(code))
        {
            string firstSection = code.Split(';')[0].Trim();
            if (Regex.IsMatch(firstSection, "^0{2,4}$"))
            {
                return firstSection;
            }
        }
        return null;
    }

    public static List<string[]> ReadSheetMatrix(string xlsxPath, string targetPath, int maxCols)
    {
        List<string[]> rows = new List<string[]>();
        if (string.IsNullOrWhiteSpace(xlsxPath) || !File.Exists(xlsxPath)) return rows;
        if (maxCols < 1) maxCols = 32;

        string temp = CopyToTempRead(xlsxPath);
        try
        {
            using (ZipArchive zip = ZipFile.OpenRead(temp))
            {
                List<string> sharedStrings = new List<string>();
                ZipArchiveEntry sstEntry = zip.GetEntry("xl/sharedStrings.xml");
                if (sstEntry != null)
                {
                    using (Stream sr = sstEntry.Open())
                    {
                        XmlDocument sdoc = new XmlDocument();
                        sdoc.Load(sr);
                        XmlNamespaceManager sns = new XmlNamespaceManager(sdoc.NameTable);
                        sns.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                        XmlNodeList siNodes = sdoc.SelectNodes("//x:si", sns);
                        if (siNodes != null)
                        {
                            foreach (XmlNode si in siNodes)
                            {
                                StringBuilder sb = new StringBuilder();
                                XmlNodeList tNodes = si.SelectNodes("./x:t | ./x:r/x:t", sns);
                                if (tNodes != null)
                                {
                                    foreach (XmlNode tn in tNodes)
                                    {
                                        sb.Append(tn.InnerText);
                                    }
                                }
                                sharedStrings.Add(sb.ToString());
                            }
                        }
                    }
                }

                Dictionary<int, string> customFmts = new Dictionary<int, string>();
                List<int> xfNumFmtIds = new List<int>();
                ZipArchiveEntry stylesEntry = zip.GetEntry("xl/styles.xml");
                if (stylesEntry != null)
                {
                    try
                    {
                        using (Stream sr = stylesEntry.Open())
                        {
                            XmlDocument stDoc = new XmlDocument();
                            stDoc.Load(sr);
                            XmlNamespaceManager stNs = new XmlNamespaceManager(stDoc.NameTable);
                            stNs.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                            XmlNodeList nfNodes = stDoc.SelectNodes("//x:numFmts/x:numFmt", stNs);
                            if (nfNodes != null)
                            {
                                foreach (XmlNode nf in nfNodes)
                                {
                                    int id;
                                    string code = nf.Attributes["formatCode"] != null ? nf.Attributes["formatCode"].Value : "";
                                    if (nf.Attributes["numFmtId"] != null && int.TryParse(nf.Attributes["numFmtId"].Value, out id))
                                    {
                                        customFmts[id] = code;
                                    }
                                }
                            }
                            XmlNodeList xfNodes = stDoc.SelectNodes("//x:cellXfs/x:xf", stNs);
                            if (xfNodes != null)
                            {
                                foreach (XmlNode xf in xfNodes)
                                {
                                    int id = 0;
                                    if (xf.Attributes["numFmtId"] != null)
                                    {
                                        int.TryParse(xf.Attributes["numFmtId"].Value, out id);
                                    }
                                    xfNumFmtIds.Add(id);
                                }
                            }
                        }
                    }
                    catch { }
                }

                ZipArchiveEntry sheetEntry = zip.GetEntry(targetPath);
                if (sheetEntry == null)
                {
                    foreach (ZipArchiveEntry e in zip.Entries)
                    {
                        if (string.Equals(e.FullName, targetPath, StringComparison.OrdinalIgnoreCase))
                        {
                            sheetEntry = e;
                            break;
                        }
                    }
                }
                if (sheetEntry == null) return rows;

                using (Stream sr = sheetEntry.Open())
                {
                    XmlDocument xdoc = new XmlDocument();
                    xdoc.Load(sr);
                    XmlNamespaceManager nsm = new XmlNamespaceManager(xdoc.NameTable);
                    nsm.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    XmlNodeList rowNodes = xdoc.SelectNodes("//x:sheetData/x:row", nsm);
                    if (rowNodes != null)
                    {
                        foreach (XmlNode rowNode in rowNodes)
                        {
                            string[] cells = new string[maxCols];
                            for (int i = 0; i < maxCols; i++) cells[i] = "";

                            int colFallback = 1;
                            XmlNodeList cNodes = rowNode.SelectNodes("./x:c", nsm);
                            if (cNodes != null)
                            {
                                foreach (XmlNode cNode in cNodes)
                                {
                                    int colIdx = colFallback;
                                    XmlAttribute rAttr = cNode.Attributes["r"];
                                    if (rAttr != null && !string.IsNullOrEmpty(rAttr.Value))
                                    {
                                        int parsedCol = ParseColIndex(rAttr.Value);
                                        if (parsedCol > 0) colIdx = parsedCol;
                                    }
                                    colFallback = colIdx + 1;
                                    if (colIdx < 1 || colIdx > maxCols) continue;

                                    string cellType = cNode.Attributes["t"] != null ? cNode.Attributes["t"].Value : "";
                                    int styleIdx = -1;
                                    if (cNode.Attributes["s"] != null)
                                    {
                                        int.TryParse(cNode.Attributes["s"].Value, out styleIdx);
                                    }

                                    string val = "";
                                    if (cellType == "inlineStr")
                                    {
                                        XmlNodeList tNodes = cNode.SelectNodes("./x:is/x:t | ./x:is/x:r/x:t", nsm);
                                        if (tNodes != null)
                                        {
                                            StringBuilder sb = new StringBuilder();
                                            foreach (XmlNode tn in tNodes) sb.Append(tn.InnerText);
                                            val = sb.ToString();
                                        }
                                    }
                                    else
                                    {
                                        XmlNode vNode = cNode.SelectSingleNode("./x:v", nsm);
                                        if (vNode != null)
                                        {
                                            val = vNode.InnerText ?? "";
                                            int sIdx;
                                            if (cellType == "s" && int.TryParse(val, out sIdx) && sIdx >= 0 && sIdx < sharedStrings.Count)
                                            {
                                                val = sharedStrings[sIdx];
                                            }
                                            else if ((cellType == "" || cellType == "n") && styleIdx >= 0 && styleIdx < xfNumFmtIds.Count)
                                            {
                                                int nfId = xfNumFmtIds[styleIdx];
                                                double dVal;
                                                if (double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out dVal))
                                                {
                                                    if (IsDateNumFmtId(nfId, customFmts) && dVal >= 20000 && dVal <= 80000)
                                                    {
                                                        DateTime dt = new DateTime(1899, 12, 30).AddDays(dVal);
                                                        val = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                                                    }
                                                    else
                                                    {
                                                        string padFmt = GetZeroPadFormat(nfId, customFmts);
                                                        if (padFmt != null && Math.Abs(dVal - Math.Round(dVal)) < 0.0001)
                                                        {
                                                            val = ((int)Math.Round(dVal)).ToString(padFmt, CultureInfo.InvariantCulture);
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    cells[colIdx - 1] = val;
                                }
                            }
                            rows.Add(cells);
                        }
                    }
                }
            }
        }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
        return rows;
    }

    public static List<string[]> ReadDelimitedTextMatrix(string filePath, int maxCols)
    {
        List<string[]> rows = new List<string[]>();
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return rows;
        if (maxCols < 1) maxCols = 32;

        byte[] raw = File.ReadAllBytes(filePath);
        string text = DecodeTextAuto(raw);
        if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);

        // Delimiter detection (TSV vs CSV) using first non-empty line outside quotes
        char delim = ',';
        int firstNl = text.IndexOf('\n');
        string sample = firstNl > 0 ? text.Substring(0, Math.Min(firstNl, 4000)) : text.Substring(0, Math.Min(text.Length, 4000));
        int tabCount = 0;
        int commaCount = 0;
        for (int i = 0; i < sample.Length; i++)
        {
            if (sample[i] == '\t') tabCount++;
            else if (sample[i] == ',') commaCount++;
        }
        if (tabCount > commaCount && tabCount >= 3) delim = '\t';

        List<string> cur = new List<string>();
        StringBuilder field = new StringBuilder();
        bool inQuotes = false;
        int len = text.Length;
        for (int i = 0; i < len; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < len && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (c == '"' && field.Length == 0)
                {
                    inQuotes = true;
                }
                else if (c == delim)
                {
                    cur.Add(field.ToString());
                    field.Length = 0;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < len && text[i + 1] == '\n') i++;
                    cur.Add(field.ToString());
                    field.Length = 0;
                    rows.Add(PadRow(cur, maxCols));
                    cur.Clear();
                }
                else
                {
                    field.Append(c);
                }
            }
        }
        if (field.Length > 0 || cur.Count > 0)
        {
            cur.Add(field.ToString());
            rows.Add(PadRow(cur, maxCols));
        }
        return rows;
    }

    private static string[] PadRow(List<string> src, int maxCols)
    {
        string[] arr = new string[maxCols];
        for (int i = 0; i < maxCols; i++)
        {
            arr[i] = i < src.Count ? (src[i] ?? "") : "";
        }
        return arr;
    }

    public static string ReadTextFileAuto(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return "";
        return DecodeTextAuto(File.ReadAllBytes(filePath));
    }

    private static string DecodeTextAuto(byte[] raw)
    {
        if (raw == null || raw.Length == 0) return "";
        if (raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(raw, 3, raw.Length - 3);
        }
        try
        {
            UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
            return strictUtf8.GetString(raw);
        }
        catch
        {
            return Encoding.GetEncoding(932).GetString(raw);
        }
    }

    public static void WriteLedger22Xlsx(string destPath, List<string[]> rows19, bool readOnlyRecommended)
    {
        if (File.Exists(destPath)) File.Delete(destPath);
        Encoding utf8NoBom = new UTF8Encoding(false);

        using (ZipArchive zip = ZipFile.Open(destPath, ZipArchiveMode.Create))
        {
            WriteZipText(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "</Types>", utf8NoBom);

            WriteZipText(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>", utf8NoBom);

            WriteZipText(zip, "xl/_rels/workbook.xml.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>", utf8NoBom);

            string sharingTag = readOnlyRecommended ? "<fileSharing readOnlyRecommended=\"1\"/>" : "";
            WriteZipText(zip, "xl/workbook.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                sharingTag +
                "<sheets><sheet name=\"写真管理一覧\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                "</workbook>", utf8NoBom);

            WriteZipText(zip, "xl/styles.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                "<fonts count=\"3\">" +
                "<font><sz val=\"10\"/><name val=\"Yu Gothic UI\"/></font>" +
                "<font><b/><sz val=\"10\"/><color rgb=\"FFFFFFFF\"/><name val=\"Yu Gothic UI\"/></font>" +
                "<font><u/><sz val=\"10\"/><color rgb=\"FF0563C1\"/><name val=\"Yu Gothic UI\"/></font>" +
                "</fonts>" +
                "<fills count=\"3\">" +
                "<fill><patternFill patternType=\"none\"/></fill>" +
                "<fill><patternFill patternType=\"gray125\"/></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF1E293B\"/></patternFill></fill>" +
                "</fills>" +
                "<borders count=\"2\">" +
                "<border><left/><right/><top/><bottom/><diagonal/></border>" +
                "<border><left style=\"thin\"><color rgb=\"FFD9E1EC\"/></left><right style=\"thin\"><color rgb=\"FFD9E1EC\"/></right><top style=\"thin\"><color rgb=\"FFD9E1EC\"/></top><bottom style=\"thin\"><color rgb=\"FFD9E1EC\"/></bottom><diagonal/></border>" +
                "</borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                "<cellXfs count=\"4\">" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\"/>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\"/>" +
                "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyBorder=\"1\"/>" +
                "</cellXfs>" +
                "</styleSheet>", utf8NoBom);

            ZipArchiveEntry sheetEntry = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.Fastest);
            using (Stream stream = sheetEntry.Open())
            {
                XmlWriterSettings xws = new XmlWriterSettings { Encoding = utf8NoBom, Indent = false };
                using (XmlWriter xw = XmlWriter.Create(stream, xws))
                {
                    xw.WriteStartDocument(true);
                    xw.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    xw.WriteStartElement("sheetViews");
                    xw.WriteStartElement("sheetView");
                    xw.WriteAttributeString("workbookViewId", "0");
                    xw.WriteStartElement("pane");
                    xw.WriteAttributeString("ySplit", "1");
                    xw.WriteAttributeString("topLeftCell", "A2");
                    xw.WriteAttributeString("activePane", "bottomLeft");
                    xw.WriteAttributeString("state", "frozen");
                    xw.WriteEndElement();
                    xw.WriteEndElement();
                    xw.WriteEndElement();

                    xw.WriteStartElement("cols");
                    for (int c = 1; c <= 22; c++)
                    {
                        xw.WriteStartElement("col");
                        xw.WriteAttributeString("min", c.ToString(CultureInfo.InvariantCulture));
                        xw.WriteAttributeString("max", c.ToString(CultureInfo.InvariantCulture));
                        xw.WriteAttributeString("width", ColWidths22[c - 1].ToString(CultureInfo.InvariantCulture));
                        xw.WriteAttributeString("customWidth", "1");
                        xw.WriteEndElement();
                    }
                    xw.WriteEndElement();

                    xw.WriteStartElement("sheetData");

                    xw.WriteStartElement("row");
                    xw.WriteAttributeString("r", "1");
                    for (int c = 1; c <= 22; c++)
                    {
                        WriteInlineStrCell(xw, GetColName(c) + "1", Headers22[c - 1], "1");
                    }
                    xw.WriteEndElement();

                    int rowNum = 2;
                    if (rows19 != null)
                    {
                        foreach (string[] vals in rows19)
                        {
                            xw.WriteStartElement("row");
                            xw.WriteAttributeString("r", rowNum.ToString(CultureInfo.InvariantCulture));
                            for (int c = 1; c <= 19; c++)
                            {
                                string v = (vals != null && c - 1 < vals.Length) ? (vals[c - 1] ?? "") : "";
                                WriteInlineStrCell(xw, GetColName(c) + rowNum.ToString(CultureInfo.InvariantCulture), v, "2");
                            }
                            string relVal = (vals != null && vals.Length > 12) ? (vals[12] ?? "") : "";
                            string impVal = (vals != null && vals.Length > 14) ? (vals[14] ?? "") : "";
                            string devVal = (vals != null && vals.Length > 15) ? (vals[15] ?? "") : "";
                            string rawVal = (vals != null && vals.Length > 16) ? (vals[16] ?? "") : "";

                            WriteFormulaCell(xw, "T" + rowNum, BuildHyperlinkFormula("O", "M", rowNum), JoinBaseAndRel(impVal, relVal), "3");
                            WriteFormulaCell(xw, "U" + rowNum, BuildHyperlinkFormula("P", "M", rowNum), JoinBaseAndRel(devVal, relVal), "3");
                            WriteFormulaCell(xw, "V" + rowNum, BuildHyperlinkFormula("Q", "M", rowNum), JoinBaseAndRel(rawVal, relVal), "3");
                            xw.WriteEndElement();
                            rowNum++;
                        }
                    }

                    xw.WriteEndElement();
                    xw.WriteStartElement("autoFilter");
                    xw.WriteAttributeString("ref", "A1:V" + Math.Max(1, rowNum - 1).ToString(CultureInfo.InvariantCulture));
                    xw.WriteEndElement();
                    xw.WriteEndElement();
                    xw.WriteEndDocument();
                }
            }
        }
    }

    private static string BuildHyperlinkFormula(string baseCol, string relCol, int rowNum)
    {
        string bRef = baseCol + rowNum.ToString(CultureInfo.InvariantCulture);
        string rRef = relCol + rowNum.ToString(CultureInfo.InvariantCulture);
        string combined = "IF(RIGHT(" + bRef + ",1)=\"\\\"," + bRef + "," + bRef + "&\"\\\")&" + rRef;
        return "IF(AND(" + bRef + "<>\"\"," + rRef + "<>\"\"),HYPERLINK(" + combined + "," + combined + "),\"\")";
    }

    private static string JoinBaseAndRel(string basePath, string relPath)
    {
        string b = (basePath ?? "").Trim();
        string r = (relPath ?? "").Trim().TrimStart('\\', '/');
        if (string.IsNullOrWhiteSpace(b) || string.IsNullOrWhiteSpace(r)) return "";
        return b.EndsWith("\\") ? (b + r) : (b + "\\" + r);
    }

    private static void WriteZipText(ZipArchive zip, string entryName, string content, Encoding enc)
    {
        ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Fastest);
        using (StreamWriter sw = new StreamWriter(entry.Open(), enc))
        {
            sw.Write(content);
        }
    }

    private static void WriteInlineStrCell(XmlWriter xw, string cellRef, string value, string styleIdx)
    {
        xw.WriteStartElement("c");
        xw.WriteAttributeString("r", cellRef);
        xw.WriteAttributeString("s", styleIdx);
        xw.WriteAttributeString("t", "inlineStr");
        xw.WriteStartElement("is");
        xw.WriteStartElement("t");
        string safe = CleanXmlText(value);
        if (safe.StartsWith(" ") || safe.EndsWith(" "))
        {
            xw.WriteAttributeString("xml", "space", null, "preserve");
        }
        xw.WriteString(safe);
        xw.WriteEndElement();
        xw.WriteEndElement();
        xw.WriteEndElement();
    }

    private static void WriteFormulaCell(XmlWriter xw, string cellRef, string formula, string cachedValue, string styleIdx)
    {
        xw.WriteStartElement("c");
        xw.WriteAttributeString("r", cellRef);
        xw.WriteAttributeString("s", styleIdx);
        xw.WriteAttributeString("t", "str");
        xw.WriteElementString("f", CleanXmlText(formula));
        xw.WriteElementString("v", CleanXmlText(cachedValue));
        xw.WriteEndElement();
    }

    public static string CleanXmlText(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        StringBuilder sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            int code = (int)c;
            if ((code < 0x20 && c != '\t' && c != '\n' && c != '\r') || code == 0xFFFE || code == 0xFFFF)
            {
                i++;
                continue;
            }
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    sb.Append(c);
                    sb.Append(text[i + 1]);
                    i += 2;
                    continue;
                }
                i++;
                continue;
            }
            if (char.IsLowSurrogate(c))
            {
                i++;
                continue;
            }
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    public static string GetColName(int colIndex1Based)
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

    public static int ParseColIndex(string cellRef)
    {
        if (string.IsNullOrWhiteSpace(cellRef)) return 0;
        int sum = 0;
        for (int i = 0; i < cellRef.Length; i++)
        {
            char ch = cellRef[i];
            if (ch >= 'A' && ch <= 'Z') sum = sum * 26 + (ch - 64);
            else if (ch >= 'a' && ch <= 'z') sum = sum * 26 + (ch - 96);
            else break;
        }
        return sum;
    }
}
'@
    Add-Type -TypeDefinition $csharpSource -ReferencedAssemblies @("System.IO.Compression", "System.IO.Compression.FileSystem", "System.Xml")
}

# ==============================================================================
# 共通正規化ユーティリティ
# ==============================================================================
function Normalize-LegacyDirPath {
    param([string]$PathText)
    if ([string]::IsNullOrWhiteSpace($PathText)) { return "" }
    $p = $PathText.Trim().Replace('/', '\')
    while ($p.Length -gt 3 -and $p.EndsWith('\')) {
        $p = $p.Substring(0, $p.Length - 1)
    }
    return $p
}

function Normalize-LegacyDateText {
    param([string]$RawDate)
    if ([string]::IsNullOrWhiteSpace($RawDate)) { return "" }
    $s = $RawDate.Trim()
    if ($s -match '^(\d{4})[-_/.年](\d{1,2})[-_/.月](\d{1,2})日?') {
        $yy = [int]$Matches[1]
        $mo = [int]$Matches[2]
        $dy = [int]$Matches[3]
        if ($yy -ge 1990 -and $yy -le 2100 -and $mo -ge 1 -and $mo -le 12 -and $dy -ge 1 -and $dy -le 31) {
            return ("{0:D4}_{1:D2}_{2:D2}" -f $yy, $mo, $dy)
        }
    }
    if ($s -match '^(\d{4})(\d{2})(\d{2})$') {
        return ("{0}_{1}_{2}" -f $Matches[1], $Matches[2], $Matches[3])
    }
    $numVal = 0.0
    if ([double]::TryParse($s, [System.Globalization.NumberStyles]::Any, [System.Globalization.CultureInfo]::InvariantCulture, [ref]$numVal)) {
        if ($numVal -ge 20000 -and $numVal -le 80000) {
            try {
                $dt = ([datetime]::new(1899, 12, 30)).AddDays($numVal)
                return $dt.ToString("yyyy_MM_dd")
            }
            catch { }
        }
    }
    return ""
}

function Normalize-LegacyXAccount {
    param([string]$RawAccount)
    if ([string]::IsNullOrWhiteSpace($RawAccount)) { return "" }
    $s = $RawAccount.Trim()
    # 全角＠を半角@へ正規化
    $s = $s.Replace([char]0xFF20, '@')
    # URL形式が混入していた場合はハンドル抽出
    if ($s -match '(?:https?:/*)?(?:twitter\.com|x\.com)/@?([A-Za-z0-9_]+)') {
        $s = '@' + $Matches[1]
    }
    $s = $s.Trim()
    if ([string]::IsNullOrWhiteSpace($s)) { return "" }
    if (-not $s.StartsWith('@')) {
        $s = '@' + $s
    }
    # 末尾空白や余計な@重複を除去
    $handle = $s.TrimStart('@').Trim()
    if ([string]::IsNullOrWhiteSpace($handle)) { return "" }
    return '@' + $handle
}

function Build-LegacyXUrl {
    param([string]$NormalizedAccount)
    if ([string]::IsNullOrWhiteSpace($NormalizedAccount)) { return "" }
    $handle = $NormalizedAccount.Trim().TrimStart('@')
    if ([string]::IsNullOrWhiteSpace($handle)) { return "" }
    return "https://x.com/$handle"
}

function Strip-LegacyRelativeSuffix {
    param([string]$RawPath, [string]$RelPath)
    if ([string]::IsNullOrWhiteSpace($RawPath)) { return "" }
    $norm = Normalize-LegacyDirPath $RawPath
    if ([string]::IsNullOrWhiteSpace($RelPath)) { return $norm }
    $suffix = "\" + $RelPath.Trim().Trim('\', '/')
    if ($norm.EndsWith($suffix, [System.StringComparison]::OrdinalIgnoreCase)) {
        $basePart = $norm.Substring(0, $norm.Length - $suffix.Length)
        return Normalize-LegacyDirPath $basePart
    }
    return $norm
}

function Extract-DateFolderFromPath {
    param([string]$FullPath)
    if ([string]::IsNullOrWhiteSpace($FullPath)) { return $null }
    $norm = Normalize-LegacyDirPath $FullPath
    if ([string]::IsNullOrWhiteSpace($norm)) { return $null }
    $isUnc = $norm.StartsWith("\\")
    $trimmed = if ($isUnc) { $norm.TrimStart('\') } else { $norm }
    $segs = @($trimmed.Split('\', [System.StringSplitOptions]::RemoveEmptyEntries))
    $startIdx = if ($isUnc) { 2 } else { 1 }
    for ($i = $startIdx; $i -lt $segs.Count; $i++) {
        if ($segs[$i] -match '^\d{4}[-_]\d{2}[-_]\d{2}') {
            $baseParts = New-Object 'System.Collections.Generic.List[string]'
            for ($j = 0; $j -lt $i; $j++) { [void]$baseParts.Add($segs[$j]) }
            $relParts = New-Object 'System.Collections.Generic.List[string]'
            for ($j = $i; $j -lt $segs.Count; $j++) { [void]$relParts.Add($segs[$j]) }
            if ($baseParts.Count -gt 0 -and $relParts.Count -gt 0) {
                $baseJoined = [string]::Join('\', $baseParts.ToArray())
                if ($isUnc) { $baseJoined = '\\' + $baseJoined }
                return [PSCustomObject]@{
                    BaseFolder   = Normalize-LegacyDirPath $baseJoined
                    RelativePath = [string]::Join('\', $relParts.ToArray())
                    DateFolder   = $segs[$i]
                }
            }
        }
    }
    # 日付パターンがパスに含まれない場合は親フォルダをベース、末尾フォルダ名を相対パスとする
    $parent = [System.IO.Path]::GetDirectoryName($norm)
    $leaf = [System.IO.Path]::GetFileName($norm)
    if (-not [string]::IsNullOrWhiteSpace($parent) -and -not [string]::IsNullOrWhiteSpace($leaf)) {
        return [PSCustomObject]@{
            BaseFolder   = Normalize-LegacyDirPath $parent
            RelativePath = $leaf
            DateFolder   = $leaf
        }
    }
    return $null
}

# ==============================================================================
# settings.ini 読み込み ＆ 全8ルートスキャナ
# ==============================================================================
function Read-LegacySettingsIni {
    param([string]$IniPath)
    $cfg = [PSCustomObject]@{
        IniPath              = $IniPath
        ImportRoot1          = "G:\写真\eos"
        ImportRoot2          = "H:\写真作業用\eos"
        ImportArchiveRoot    = "J:\写真2\eos"
        DevelopedRoot        = "G:\写真\現像後"
        DevelopedArchiveRoot = "J:\写真2\現像後"
        RawSaveRoot          = "G:\写真raw"
        RawSaveRoot2         = "H:\写真作業用\作業用RAW"
        RawArchiveRoot       = "L:\"
        ExcelPath            = "G:\写真\現像後\写真管理一覧.xlsx"
        LoadedFromFile       = $false
    }
    if ([string]::IsNullOrWhiteSpace($IniPath) -or -not (Test-Path -LiteralPath $IniPath -PathType Leaf)) {
        return $cfg
    }
    $rawText = [PhotoToolsLegacyXlsxEngine]::ReadTextFileAuto($IniPath)
    if ([string]::IsNullOrEmpty($rawText)) { return $cfg }
    $lines = $rawText -split "`r?`n"
    $inPaths = $false
    foreach ($line in @($lines)) {
        $t = $line.Trim()
        if ([string]::IsNullOrWhiteSpace($t) -or $t.StartsWith(';') -or $t.StartsWith('#')) { continue }
        if ($t -match '^\[(.+)\]$') {
            $inPaths = ($Matches[1].Trim() -ieq 'Paths')
            continue
        }
        if (-not $inPaths) { continue }
        $eq = $t.IndexOf('=')
        if ($eq -le 0) { continue }
        $k = $t.Substring(0, $eq).Trim()
        $v = $t.Substring($eq + 1).Trim()
        switch -Exact ($k) {
            'ImportRoot1'          { $cfg.ImportRoot1 = $v }
            'ImportRoot2'          { $cfg.ImportRoot2 = $v }
            'ImportArchiveRoot'    { $cfg.ImportArchiveRoot = $v }
            'DevelopedRoot'        { $cfg.DevelopedRoot = $v }
            'DevelopedArchiveRoot' { $cfg.DevelopedArchiveRoot = $v }
            'RawSaveRoot'          { $cfg.RawSaveRoot = $v }
            'RawSaveRoot2'         { $cfg.RawSaveRoot2 = $v }
            'RawArchiveRoot'       { $cfg.RawArchiveRoot = $v }
            'ExcelPath'            { $cfg.ExcelPath = $v }
        }
    }
    $cfg.LoadedFromFile = $true
    return $cfg
}

function Get-SafeSubDirs {
    param([string]$DirPath)
    if ([string]::IsNullOrWhiteSpace($DirPath)) { return @() }
    try {
        if (-not [System.IO.Directory]::Exists($DirPath)) { return @() }
        return @([System.IO.Directory]::GetDirectories($DirPath))
    }
    catch {
        return @()
    }
}

function Build-AllRootsSearchIndex {
    param(
        [PSCustomObject]$Config,
        [scriptblock]$LogCallback = $null
    )
    $index = [PSCustomObject]@{
        DevExact      = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        ImportExact   = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        RawExact      = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        DevByDate     = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        ImportByDate  = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        RawByDate     = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
        OnlineRoots   = New-Object 'System.Collections.Generic.List[string]'
        OfflineRoots  = New-Object 'System.Collections.Generic.List[string]'
        TotalFolders  = 0
    }
    if ($null -eq $Config) { return $index }

    $specs = @(
        @{ Path = $Config.DevelopedRoot;        Kind = "Dev";    IsArchive = $false; Prio = 10 },
        @{ Path = $Config.DevelopedArchiveRoot; Kind = "Dev";    IsArchive = $true;  Prio = 20 },
        @{ Path = $Config.ImportRoot2;          Kind = "Import"; IsArchive = $false; Prio = 10 },
        @{ Path = $Config.ImportRoot1;          Kind = "Import"; IsArchive = $false; Prio = 20 },
        @{ Path = $Config.ImportArchiveRoot;    Kind = "Import"; IsArchive = $true;  Prio = 30 },
        @{ Path = $Config.RawSaveRoot2;         Kind = "Raw";    IsArchive = $false; Prio = 10 },
        @{ Path = $Config.RawSaveRoot;          Kind = "Raw";    IsArchive = $false; Prio = 20 },
        @{ Path = $Config.RawArchiveRoot;       Kind = "Raw";    IsArchive = $true;  Prio = 30 }
    )

    foreach ($spec in $specs) {
        $rootPath = Normalize-LegacyDirPath $spec.Path
        if ([string]::IsNullOrWhiteSpace($rootPath)) { continue }
        if (-not [System.IO.Directory]::Exists($rootPath)) {
            [void]$index.OfflineRoots.Add("[$($spec.Kind)] $rootPath")
            continue
        }
        [void]$index.OnlineRoots.Add("[$($spec.Kind)] $rootPath")
        if ($null -ne $LogCallback) {
            & $LogCallback ("スキャン中 [$($spec.Kind)]: $rootPath")
        }

        $exactDict = if ($spec.Kind -eq "Dev") { $index.DevExact } elseif ($spec.Kind -eq "Import") { $index.ImportExact } else { $index.RawExact }
        $dateDict  = if ($spec.Kind -eq "Dev") { $index.DevByDate } elseif ($spec.Kind -eq "Import") { $index.ImportByDate } else { $index.RawByDate }

        $baseDirs = New-Object 'System.Collections.Generic.List[string]'
        if ($spec.IsArchive) {
            $addedDirect = $false
            foreach ($yDir in (Get-SafeSubDirs $rootPath)) {
                $yn = [System.IO.Path]::GetFileName($yDir)
                if ($yn -match '^\d{4}年$') {
                    $foundPeriod = $false
                    foreach ($pDir in (Get-SafeSubDirs $yDir)) {
                        $pn = [System.IO.Path]::GetFileName($pDir)
                        if ($pn -match '^\d+期$') {
                            [void]$baseDirs.Add($pDir)
                            $foundPeriod = $true
                        }
                        elseif ($pn -match '^\d{4}[-_]\d{2}[-_]\d{2}') {
                            if (-not $foundPeriod) {
                                [void]$baseDirs.Add($yDir)
                                $foundPeriod = $true
                            }
                        }
                    }
                }
                elseif ($yn -match '^\d{4}[-_]\d{2}[-_]\d{2}' -and -not $addedDirect) {
                    [void]$baseDirs.Add($rootPath)
                    $addedDirect = $true
                }
            }
            if ($baseDirs.Count -eq 0) {
                [void]$baseDirs.Add($rootPath)
            }
        }
        else {
            [void]$baseDirs.Add($rootPath)
        }

        foreach ($bDir in $baseDirs) {
            $normBase = Normalize-LegacyDirPath $bDir
            foreach ($dateDir in (Get-SafeSubDirs $normBase)) {
                $dateFolderName = [System.IO.Path]::GetFileName($dateDir)
                if ($dateFolderName -notmatch '^(\d{4})[-_](\d{2})[-_](\d{2})(.*)$') { continue }
                $dateKey = ("{0}_{1}_{2}" -f $Matches[1], $Matches[2], $Matches[3])
                $suffixText = $Matches[4]
                $isExactDateName = [string]::IsNullOrEmpty($suffixText)

                $entry = [PSCustomObject]@{
                    RelativePath    = $dateFolderName
                    BaseFolder      = $normBase
                    FullFolderPath  = $dateDir
                    DateKey         = $dateKey
                    IsExactDateName = $isExactDateName
                    Priority        = $spec.Prio
                }

                # 厳密キー登録（日付フォルダ名）
                $prev = $null
                if (-not $exactDict.TryGetValue($dateFolderName, [ref]$prev) -or $spec.Prio -lt $prev.Priority) {
                    $exactDict[$dateFolderName] = $entry
                }
                $index.TotalFolders++

                # 日付キー候補リスト登録（改名フォルダ 2024_03_20_ラブライブ併せ 等も含む）
                $candList = $null
                if (-not $dateDict.TryGetValue($dateKey, [ref]$candList)) {
                    $candList = New-Object 'System.Collections.Generic.List[object]'
                    $dateDict[$dateKey] = $candList
                }
                [void]$candList.Add($entry)

                # サブフォルダ（01, 02, ... 等）登録
                foreach ($subDir in (Get-SafeSubDirs $dateDir)) {
                    $subName = [System.IO.Path]::GetFileName($subDir)
                    $subRel = "$dateFolderName\$subName"
                    $subEntry = [PSCustomObject]@{
                        RelativePath    = $subRel
                        BaseFolder      = $normBase
                        FullFolderPath  = $subDir
                        DateKey         = $dateKey
                        IsExactDateName = $isExactDateName
                        Priority        = $spec.Prio
                    }
                    $prevSub = $null
                    if (-not $exactDict.TryGetValue($subRel, [ref]$prevSub) -or $spec.Prio -lt $prevSub.Priority) {
                        $exactDict[$subRel] = $subEntry
                    }
                    # 日付フォルダが改名されている場合でも「2024_08_11\01」で引けるよう補助登録
                    if (-not $isExactDateName) {
                        $canonSubRel = "$dateKey\$subName"
                        $prevCanon = $null
                        if (-not $exactDict.TryGetValue($canonSubRel, [ref]$prevCanon) -or ($spec.Prio + 50) -lt $prevCanon.Priority) {
                            $exactDict[$canonSubRel] = [PSCustomObject]@{
                                RelativePath    = $subRel
                                BaseFolder      = $normBase
                                FullFolderPath  = $subDir
                                DateKey         = $dateKey
                                IsExactDateName = $false
                                Priority        = ($spec.Prio + 50)
                            }
                        }
                    }
                    $index.TotalFolders++
                }
            }
        }
    }

    return $index
}

# ==============================================================================
# 旧Excel / CSV シート自動検出 ＆ パース
# ==============================================================================
function Inspect-LegacyInputSource {
    param([string]$InputPath)
    $result = New-Object 'System.Collections.Generic.List[object]'
    if ([string]::IsNullOrWhiteSpace($InputPath) -or -not (Test-Path -LiteralPath $InputPath -PathType Leaf)) {
        return ,$result
    }
    $ext = [System.IO.Path]::GetExtension($InputPath).ToLowerInvariant()
    if ($ext -eq '.xlsx') {
        $sheets = [PhotoToolsLegacyXlsxEngine]::GetWorkbookSheets($InputPath)
        foreach ($sh in $sheets) {
            $matrix = [PhotoToolsLegacyXlsxEngine]::ReadSheetMatrix($InputPath, $sh.TargetPath, 26)
            $det = Detect-LegacySheetFormat -Matrix $matrix -SheetName $sh.Name
            [void]$result.Add([PSCustomObject]@{
                SheetName        = $sh.Name
                TargetPath       = $sh.TargetPath
                FormatType       = $det.FormatType
                DefaultCategory  = $det.DefaultCategory
                HeaderRowIndex   = $det.HeaderRowIndex
                EstimatedRows    = $det.EstimatedRows
                SelectedByDefault = ($det.FormatType -eq 'Event' -or $det.FormatType -eq 'Awase')
                Matrix           = $matrix
            })
        }
    }
    else {
        $matrix = [PhotoToolsLegacyXlsxEngine]::ReadDelimitedTextMatrix($InputPath, 26)
        $baseName = [System.IO.Path]::GetFileNameWithoutExtension($InputPath)
        $det = Detect-LegacySheetFormat -Matrix $matrix -SheetName $baseName
        [void]$result.Add([PSCustomObject]@{
            SheetName        = $baseName
            TargetPath       = ""
            FormatType       = $det.FormatType
            DefaultCategory  = $det.DefaultCategory
            HeaderRowIndex   = $det.HeaderRowIndex
            EstimatedRows    = $det.EstimatedRows
            SelectedByDefault = ($det.FormatType -eq 'Event' -or $det.FormatType -eq 'Awase')
            Matrix           = $matrix
        })
    }
    return ,$result
}

function Detect-LegacySheetFormat {
    param(
        $Matrix,
        [string]$SheetName = ""
    )
    $headerIdx = -1
    $formatType = "Unknown"
    $defaultCat = ""
    $maxScan = [Math]::Min(30, $Matrix.Count - 1)

    for ($r = 0; $r -le $maxScan; $r++) {
        $row = $Matrix[$r]
        $joined = (@($row) | ForEach-Object { ([string]$_).Trim() }) -join "|"
        if ($joined -match '併せ内容' -or ($joined -match '作品名' -and $joined -match 'アカウント名') -or ($joined -match '日付' -and $joined -match 'Xアドレス')) {
            $headerIdx = $r
            $formatType = "Awase"
            $defaultCat = "併せ"
            break
        }
        if (($joined -match '撮影日' -and ($joined -match '被写体' -or $joined -match 'イベント名')) -or ($joined -match 'イベント名' -and $joined -match 'アカウント')) {
            $headerIdx = $r
            $formatType = "Event"
            $defaultCat = "イベント"
            break
        }
    }

    if ($formatType -eq "Event" -and $SheetName -match '併せ') {
        $defaultCat = "併せ"
    }
    elseif ($formatType -eq "Awase" -and $SheetName -match 'イベント') {
        $defaultCat = "イベント"
    }

    $estRows = 0
    if ($headerIdx -ge 0) {
        for ($r = $headerIdx + 1; $r -lt $Matrix.Count; $r++) {
            $c = $Matrix[$r]
            if ($formatType -eq "Event") {
                $d = if ($c.Length -gt 2) { ([string]$c[2]).Trim() } else { "" }
                $sub = if ($c.Length -gt 8) { ([string]$c[8]).Trim() } else { "" }
                $mdl = if ($c.Length -gt 4) { ([string]$c[4]).Trim() } else { "" }
                if (-not [string]::IsNullOrWhiteSpace($d) -or -not [string]::IsNullOrWhiteSpace($sub) -or -not [string]::IsNullOrWhiteSpace($mdl)) {
                    $estRows++
                }
            }
            elseif ($formatType -eq "Awase") {
                $d = if ($c.Length -gt 0) { ([string]$c[0]).Trim() } else { "" }
                if (-not [string]::IsNullOrWhiteSpace($d)) {
                    $estRows++
                }
            }
        }
    }

    return [PSCustomObject]@{
        FormatType      = $formatType
        DefaultCategory = $defaultCat
        HeaderRowIndex  = $headerIdx
        EstimatedRows   = $estRows
    }
}

function Find-HeaderColIndex {
    param(
        [string[]]$HeaderRow,
        [string[]]$CandidateNames,
        [int]$FallbackIndex = -1,
        [int]$StartAt = 0
    )
    if ($null -ne $HeaderRow) {
        for ($i = $StartAt; $i -lt $HeaderRow.Length; $i++) {
            $h = ([string]$HeaderRow[$i]).Trim()
            foreach ($cand in $CandidateNames) {
                if ($h -eq $cand) { return $i }
            }
        }
    }
    return $FallbackIndex
}

function Parse-LegacySheetRecords {
    param(
        [PSCustomObject]$SheetMeta,
        [string]$OverrideCategory = "",
        [bool]$SkipBlankAwaseSlots = $true
    )
    $records = New-Object 'System.Collections.Generic.List[object]'
    if ($null -eq $SheetMeta -or $SheetMeta.HeaderRowIndex -lt 0) { return ,$records }

    $matrix = $SheetMeta.Matrix
    $hIdx = $SheetMeta.HeaderRowIndex
    $header = $matrix[$hIdx]
    $category = if (-not [string]::IsNullOrWhiteSpace($OverrideCategory)) { $OverrideCategory.Trim() } else { $SheetMeta.DefaultCategory }
    $nowStr = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")

    if ($SheetMeta.FormatType -eq "Event") {
        $colDate  = Find-HeaderColIndex $header @("撮影日", "日付") 2
        $colEvent = Find-HeaderColIndex $header @("イベント名", "催事名", "催事・場所名") 3
        $colModel = Find-HeaderColIndex $header @("被写体", "モデル名", "アカウント名") 4
        $colXAcc  = Find-HeaderColIndex $header @("アカウント", "Xアカウント", "Xアドレス") 5
        $colDateF = 7
        $colSubF  = Find-HeaderColIndex $header @("フォルダ", "フォルダ名") 8 2
        $colChar  = Find-HeaderColIndex $header @("キャラ名", "衣装・キャラ名") 9
        $colGiga  = Find-HeaderColIndex $header @("ギガファイルURL", "ギガファイル便リンク") 13
        $colSent  = Find-HeaderColIndex $header @("送付", "データ送付状況") 18

        for ($r = $hIdx + 1; $r -lt $matrix.Count; $r++) {
            $c = $matrix[$r]
            $rawDate = if ($colDate -ge 0 -and $colDate -lt $c.Length) { ([string]$c[$colDate]).Trim() } else { "" }
            $subFold = if ($colSubF -ge 0 -and $colSubF -lt $c.Length) { ([string]$c[$colSubF]).Trim() } else { "" }
            $modelNm = if ($colModel -ge 0 -and $colModel -lt $c.Length) { ([string]$c[$colModel]).Trim() } else { "" }
            if ([string]::IsNullOrWhiteSpace($rawDate) -and [string]::IsNullOrWhiteSpace($subFold) -and [string]::IsNullOrWhiteSpace($modelNm)) {
                continue
            }

            $shootDate = Normalize-LegacyDateText $rawDate
            $dateFoldRaw = if ($colDateF -ge 0 -and $colDateF -lt $c.Length) { ([string]$c[$colDateF]).Trim() } else { "" }
            $dateFold = Normalize-LegacyDateText $dateFoldRaw
            if ([string]::IsNullOrWhiteSpace($dateFold)) { $dateFold = $shootDate }
            if ([string]::IsNullOrWhiteSpace($shootDate)) { $shootDate = $dateFold }
            if ([string]::IsNullOrWhiteSpace($shootDate)) { continue }

            $eventNm = if ($colEvent -ge 0 -and $colEvent -lt $c.Length) { ([string]$c[$colEvent]).Trim() } else { "" }
            $charNm  = if ($colChar -ge 0 -and $colChar -lt $c.Length) { ([string]$c[$colChar]).Trim() } else { "" }
            $rawX    = if ($colXAcc -ge 0 -and $colXAcc -lt $c.Length) { ([string]$c[$colXAcc]).Trim() } else { "" }
            $normX   = Normalize-LegacyXAccount $rawX
            $xUrl    = Build-LegacyXUrl $normX
            $gigaUrl = if ($colGiga -ge 0 -and $colGiga -lt $c.Length) { ([string]$c[$colGiga]).Trim() } else { "" }
            $sentRaw = if ($colSent -ge 0 -and $colSent -lt $c.Length) { ([string]$c[$colSent]).Trim() } else { "" }
            $sentStatus = if ($sentRaw -eq '●' -or $sentRaw -eq '送付済み' -or $sentRaw -eq '送付済') { "送付済み" } else { "未送付" }

            $relPath = if (-not [string]::IsNullOrWhiteSpace($subFold)) { "$dateFold\$subFold" } else { $dateFold }
            $folderName = if (-not [string]::IsNullOrWhiteSpace($subFold)) { $subFold } else { $dateFold }

            [void]$records.Add([PSCustomObject]@{
                SourceSheet     = $SheetMeta.SheetName
                SourceType      = "Event"
                SourceRowNum    = ($r + 1)
                DateGroupKey    = "Event|$shootDate|$eventNm"
                OriginalDateKey = $shootDate
                OriginalSubName = $subFold
                ShootDate       = $shootDate
                Category        = $category
                EventName       = $eventNm
                CostumeOrChar   = $charNm
                ModelName       = $modelNm
                XAccount        = $normX
                XUrl            = $xUrl
                MultiFolder     = ""
                SentStatus      = $sentStatus
                Comment         = ""
                MegaLink        = ""
                GigaFileLink    = $gigaUrl
                RelativePath    = $relPath
                FolderName      = $folderName
                ImportBaseFolder = ""
                DevBaseFolder    = ""
                RawBaseFolder    = ""
                PersonIndex     = "1"
                UpdatedAt       = $nowStr
                MatchNote       = ""
            })
        }
    }
    elseif ($SheetMeta.FormatType -eq "Awase") {
        $colDate  = Find-HeaderColIndex $header @("日付", "撮影日") 0
        $colTitle = Find-HeaderColIndex $header @("併せ内容", "イベント名", "催事・場所名") 1
        $colWork  = Find-HeaderColIndex $header @("作品名") 2
        $colChar  = Find-HeaderColIndex $header @("キャラ名", "衣装・キャラ名") 3
        $colModel = Find-HeaderColIndex $header @("アカウント名", "被写体", "モデル名") 4
        $colXAcc  = Find-HeaderColIndex $header @("Xアドレス", "アカウント", "Xアカウント") 5
        $colDateF = Find-HeaderColIndex $header @("日付変換") 8

        # 日付ごとに人物あり行が存在するか先に判定（全員空欄の日付は1行だけ残すため）
        $dateHasNamed = New-Object 'System.Collections.Generic.Dictionary[string, bool]' ([System.StringComparer]::OrdinalIgnoreCase)
        $rawList = New-Object 'System.Collections.Generic.List[object]'

        for ($r = $hIdx + 1; $r -lt $matrix.Count; $r++) {
            $c = $matrix[$r]
            $rawDate = if ($colDate -ge 0 -and $colDate -lt $c.Length) { ([string]$c[$colDate]).Trim() } else { "" }
            $shootDate = Normalize-LegacyDateText $rawDate
            $dateFoldRaw = if ($colDateF -ge 0 -and $colDateF -lt $c.Length) { ([string]$c[$colDateF]).Trim() } else { "" }
            $dateFold = Normalize-LegacyDateText $dateFoldRaw
            if ([string]::IsNullOrWhiteSpace($dateFold)) { $dateFold = $shootDate }
            if ([string]::IsNullOrWhiteSpace($shootDate)) { $shootDate = $dateFold }
            if ([string]::IsNullOrWhiteSpace($shootDate)) { continue }

            $awaseTitle = if ($colTitle -ge 0 -and $colTitle -lt $c.Length) { ([string]$c[$colTitle]).Trim() } else { "" }
            $workName   = if ($colWork -ge 0 -and $colWork -lt $c.Length) { ([string]$c[$colWork]).Trim() } else { "" }
            $charNm     = if ($colChar -ge 0 -and $colChar -lt $c.Length) { ([string]$c[$colChar]).Trim() } else { "" }
            $modelNm    = if ($colModel -ge 0 -and $colModel -lt $c.Length) { ([string]$c[$colModel]).Trim() } else { "" }
            $rawX       = if ($colXAcc -ge 0 -and $colXAcc -lt $c.Length) { ([string]$c[$colXAcc]).Trim() } else { "" }
            $normX      = Normalize-LegacyXAccount $rawX
            $isEmptySlot = ([string]::IsNullOrWhiteSpace($charNm) -and [string]::IsNullOrWhiteSpace($modelNm) -and [string]::IsNullOrWhiteSpace($normX))

            if (-not $isEmptySlot) {
                $dateHasNamed[$shootDate] = $true
            }
            elseif (-not $dateHasNamed.ContainsKey($shootDate)) {
                $dateHasNamed[$shootDate] = $false
            }

            $eventDisplay = if (-not [string]::IsNullOrWhiteSpace($awaseTitle)) { $awaseTitle } else { $workName }
            $commentText = ""
            if (-not [string]::IsNullOrWhiteSpace($workName) -and -not [string]::Equals($workName, $eventDisplay, [System.StringComparison]::OrdinalIgnoreCase)) {
                $commentText = "作品: $workName"
            }

            [void]$rawList.Add([PSCustomObject]@{
                SourceSheet     = $SheetMeta.SheetName
                SourceType      = "Awase"
                SourceRowNum    = ($r + 1)
                DateGroupKey    = "Awase|$shootDate|$eventDisplay"
                OriginalDateKey = $shootDate
                OriginalSubName = ""
                ShootDate       = $shootDate
                Category        = $category
                EventName       = $eventDisplay
                CostumeOrChar   = $charNm
                ModelName       = $modelNm
                XAccount        = $normX
                XUrl            = (Build-LegacyXUrl $normX)
                MultiFolder     = ""
                SentStatus      = "未送付"
                Comment         = $commentText
                MegaLink        = ""
                GigaFileLink    = ""
                RelativePath    = $dateFold
                FolderName      = $dateFold
                ImportBaseFolder = ""
                DevBaseFolder    = ""
                RawBaseFolder    = ""
                PersonIndex     = "1"
                UpdatedAt       = $nowStr
                MatchNote       = ""
                IsEmptySlot     = $isEmptySlot
            })
        }

        $keptEmptyForDate = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
        foreach ($item in $rawList) {
            if ($SkipBlankAwaseSlots -and $item.IsEmptySlot) {
                if ($dateHasNamed[$item.ShootDate]) {
                    continue
                }
                if ($keptEmptyForDate.Contains($item.ShootDate)) {
                    continue
                }
                [void]$keptEmptyForDate.Add($item.ShootDate)
            }
            [void]$records.Add($item)
        }
    }

    Recalculate-PersonIndicesAndMultiFlag -Records $records
    return ,$records
}

function Recalculate-PersonIndicesAndMultiFlag {
    param($Records)
    $groups = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($rec in $Records) {
        $key = "$($rec.SourceType)|$($rec.RelativePath)"
        $list = $null
        if (-not $groups.TryGetValue($key, [ref]$list)) {
            $list = New-Object 'System.Collections.Generic.List[object]'
            $groups[$key] = $list
        }
        [void]$list.Add($rec)
    }
    foreach ($kv in $groups.GetEnumerator()) {
        $list = $kv.Value
        $isMulti = ($list.Count -gt 1)
        for ($i = 0; $i -lt $list.Count; $i++) {
            $list[$i].PersonIndex = ($i + 1).ToString()
            $list[$i].MultiFolder = if ($isMulti) { "複数" } else { "" }
        }
    }
}

# ==============================================================================
# Step 1: 全8ルート自動検索 ＆ 手動フォルダ指定の適用
# ==============================================================================
function Pick-BestDateCandidate {
    param(
        $CandList,
        [string]$SourceType,
        [string]$EventName
    )
    if ($null -eq $CandList -or $CandList.Count -eq 0) { return $null }
    if ($CandList.Count -eq 1) { return $CandList[0] }

    # 催事名・併せ名を含むフォルダ名があれば最優先（同日イベント／併せ衝突対策）
    if (-not [string]::IsNullOrWhiteSpace($EventName)) {
        $evKey = $EventName.Trim()
        $namedHits = @($CandList | Where-Object { $_.RelativePath.IndexOf($evKey, [System.StringComparison]::OrdinalIgnoreCase) -ge 0 })
        if ($namedHits.Count -gt 0) {
            return ($namedHits | Sort-Object Priority | Select-Object -First 1)
        }
    }
    if ($SourceType -eq "Awase") {
        $awaseHits = @($CandList | Where-Object { $_.RelativePath -match '併せ' })
        if ($awaseHits.Count -gt 0) {
            return ($awaseHits | Sort-Object Priority | Select-Object -First 1)
        }
    }
    # 完全一致日付名（2024_08_11 など）を優先
    $exactHits = @($CandList | Where-Object { $_.IsExactDateName })
    if ($exactHits.Count -gt 0) {
        return ($exactHits | Sort-Object Priority | Select-Object -First 1)
    }
    return ($CandList | Sort-Object Priority | Select-Object -First 1)
}

function Apply-AllRootsAutoSearch {
    param(
        $Records,
        [PSCustomObject]$SearchIndex
    )
    if ($null -eq $Records -or $null -eq $SearchIndex) { return }

    foreach ($rec in $Records) {
        $rec.ImportBaseFolder = ""
        $rec.DevBaseFolder    = ""
        $rec.RawBaseFolder    = ""
        $rec.MatchNote        = ""

        $dateKey = $rec.OriginalDateKey
        $subName = $rec.OriginalSubName
        $canonRel = if (-not [string]::IsNullOrWhiteSpace($subName)) { "$dateKey\$subName" } else { $dateKey }
        $resolvedRel = ""

        # Dev / Import / Raw それぞれ検索
        $devEntry = $null
        $impEntry = $null
        $rawEntry = $null

        if ($rec.SourceType -eq "Event" -and -not [string]::IsNullOrWhiteSpace($subName)) {
            [void]$SearchIndex.DevExact.TryGetValue($canonRel, [ref]$devEntry)
            [void]$SearchIndex.ImportExact.TryGetValue($canonRel, [ref]$impEntry)
            [void]$SearchIndex.RawExact.TryGetValue($canonRel, [ref]$rawEntry)
            if ($subName -match '^\d$') {
                $padRel = "$dateKey\0$subName"
                if ($null -eq $devEntry) { [void]$SearchIndex.DevExact.TryGetValue($padRel, [ref]$devEntry) }
                if ($null -eq $impEntry) { [void]$SearchIndex.ImportExact.TryGetValue($padRel, [ref]$impEntry) }
                if ($null -eq $rawEntry) { [void]$SearchIndex.RawExact.TryGetValue($padRel, [ref]$rawEntry) }
            }
        }
        else {
            # 併せ（日付フォルダ単位）
            $candsDev = $null
            if ($SearchIndex.DevByDate.TryGetValue($dateKey, [ref]$candsDev)) {
                $devEntry = Pick-BestDateCandidate -CandList $candsDev -SourceType $rec.SourceType -EventName $rec.EventName
            }
            $candsImp = $null
            if ($SearchIndex.ImportByDate.TryGetValue($dateKey, [ref]$candsImp)) {
                $impEntry = Pick-BestDateCandidate -CandList $candsImp -SourceType $rec.SourceType -EventName $rec.EventName
            }
            $candsRaw = $null
            if ($SearchIndex.RawByDate.TryGetValue($dateKey, [ref]$candsRaw)) {
                $rawEntry = Pick-BestDateCandidate -CandList $candsRaw -SourceType $rec.SourceType -EventName $rec.EventName
            }
        }

        if ($null -ne $devEntry) {
            $rec.DevBaseFolder = $devEntry.BaseFolder
            if ([string]::IsNullOrWhiteSpace($resolvedRel)) { $resolvedRel = $devEntry.RelativePath }
        }
        if ($null -ne $impEntry) {
            $rec.ImportBaseFolder = $impEntry.BaseFolder
            if ([string]::IsNullOrWhiteSpace($resolvedRel)) { $resolvedRel = $impEntry.RelativePath }
        }
        if ($null -ne $rawEntry) {
            $rec.RawBaseFolder = $rawEntry.BaseFolder
            if ([string]::IsNullOrWhiteSpace($resolvedRel)) { $resolvedRel = $rawEntry.RelativePath }
        }

        if (-not [string]::IsNullOrWhiteSpace($resolvedRel)) {
            $rec.RelativePath = $resolvedRel
            $rec.FolderName = [System.IO.Path]::GetFileName($resolvedRel)
        }
        else {
            $rec.RelativePath = $canonRel
            $rec.FolderName = if (-not [string]::IsNullOrWhiteSpace($subName)) { $subName } else { $dateKey }
        }

        Update-RecordMatchNote -Record $rec
    }
    Recalculate-PersonIndicesAndMultiFlag -Records $Records
}

function Update-RecordMatchNote {
    param([PSCustomObject]$Record)
    $found = New-Object 'System.Collections.Generic.List[string]'
    $miss  = New-Object 'System.Collections.Generic.List[string]'
    if (-not [string]::IsNullOrWhiteSpace($Record.DevBaseFolder))    { [void]$found.Add("現像後") } else { [void]$miss.Add("現像後") }
    if (-not [string]::IsNullOrWhiteSpace($Record.ImportBaseFolder)) { [void]$found.Add("取込") }   else { [void]$miss.Add("取込") }
    if (-not [string]::IsNullOrWhiteSpace($Record.RawBaseFolder))    { [void]$found.Add("RAW") }    else { [void]$miss.Add("RAW") }

    if ($miss.Count -eq 0) {
        $Record.MatchNote = "全検出(現像/取込/RAW)"
    }
    elseif ($found.Count -eq 0) {
        $Record.MatchNote = "全未検出"
    }
    else {
        $Record.MatchNote = "一部未検出(" + ([string]::Join("/", $miss.ToArray())) + "なし)"
    }
}

function Apply-ManualDateFolderOverride {
    param(
        $Records,
        [string]$DateGroupKey,
        [string]$Kind, # "Dev" | "Import" | "Raw"
        [string]$SelectedDateFolderPath
    )
    $normDir = Normalize-LegacyDirPath $SelectedDateFolderPath
    if ([string]::IsNullOrWhiteSpace($normDir) -or -not [System.IO.Directory]::Exists($normDir)) {
        return 0
    }
    $parentBase = Normalize-LegacyDirPath ([System.IO.Path]::GetDirectoryName($normDir))
    $dateFolderName = [System.IO.Path]::GetFileName($normDir)
    $updated = 0

    foreach ($rec in $Records) {
        if ($rec.DateGroupKey -ne $DateGroupKey) { continue }

        if ($rec.SourceType -eq "Event" -and -not [string]::IsNullOrWhiteSpace($rec.OriginalSubName)) {
            $subFull = [System.IO.Path]::Combine($normDir, $rec.OriginalSubName)
            if ([System.IO.Directory]::Exists($subFull)) {
                $newRel = "$dateFolderName\$($rec.OriginalSubName)"
                $rec.RelativePath = $newRel
                $rec.FolderName = $rec.OriginalSubName
                if ($Kind -eq "Dev")        { $rec.DevBaseFolder = $parentBase }
                elseif ($Kind -eq "Import") { $rec.ImportBaseFolder = $parentBase }
                elseif ($Kind -eq "Raw")    { $rec.RawBaseFolder = $parentBase }
                Update-RecordMatchNote -Record $rec
                $updated++
            }
        }
        else {
            # 併せ（日付フォルダ直下）
            $rec.RelativePath = $dateFolderName
            $rec.FolderName = $dateFolderName
            if ($Kind -eq "Dev")        { $rec.DevBaseFolder = $parentBase }
            elseif ($Kind -eq "Import") { $rec.ImportBaseFolder = $parentBase }
            elseif ($Kind -eq "Raw")    { $rec.RawBaseFolder = $parentBase }
            Update-RecordMatchNote -Record $rec
            $updated++
        }
    }
    Recalculate-PersonIndicesAndMultiFlag -Records $Records
    return $updated
}

function Apply-ManualSingleFolderOverride {
    param(
        $Records,
        [string]$SourceType,
        [string]$CurrentRelativePath,
        [string]$Kind, # "Dev" | "Import" | "Raw"
        [string]$SelectedFolderPath
    )
    $normDir = Normalize-LegacyDirPath $SelectedFolderPath
    if ([string]::IsNullOrWhiteSpace($normDir) -or -not [System.IO.Directory]::Exists($normDir)) {
        return 0
    }
    $parsed = Extract-DateFolderFromPath $normDir
    if ($null -eq $parsed) { return 0 }

    $updated = 0
    foreach ($rec in $Records) {
        if ($rec.SourceType -ne $SourceType) { continue }
        if (-not [string]::Equals($rec.RelativePath, $CurrentRelativePath, [System.StringComparison]::OrdinalIgnoreCase)) { continue }

        # 既存に他種別が未設定、または同名相対パスの場合に相対パスも新フォルダへ更新
        if ([string]::IsNullOrWhiteSpace($rec.DevBaseFolder) -and [string]::IsNullOrWhiteSpace($rec.ImportBaseFolder) -and [string]::IsNullOrWhiteSpace($rec.RawBaseFolder)) {
            $rec.RelativePath = $parsed.RelativePath
            $rec.FolderName = [System.IO.Path]::GetFileName($parsed.RelativePath)
        }
        else {
            # 他種別がある場合でも新フォルダの末尾が同じ相対パスならそのまま、異なる場合はベースと相対パスを整合
            $checkFull = [System.IO.Path]::Combine($parsed.BaseFolder, $rec.RelativePath)
            if (-not [string]::Equals((Normalize-LegacyDirPath $checkFull), $normDir, [System.StringComparison]::OrdinalIgnoreCase)) {
                $rec.RelativePath = $parsed.RelativePath
                $rec.FolderName = [System.IO.Path]::GetFileName($parsed.RelativePath)
            }
        }

        if ($Kind -eq "Dev")        { $rec.DevBaseFolder = $parsed.BaseFolder }
        elseif ($Kind -eq "Import") { $rec.ImportBaseFolder = $parsed.BaseFolder }
        elseif ($Kind -eq "Raw")    { $rec.RawBaseFolder = $parsed.BaseFolder }
        Update-RecordMatchNote -Record $rec
        $updated++
    }
    Recalculate-PersonIndicesAndMultiFlag -Records $Records
    return $updated
}

function Clear-FolderKindOverride {
    param(
        $Records,
        [string]$DateGroupKey,
        [string]$SourceType,
        [string]$RelativePath,
        [string]$Kind,
        [bool]$IsDateLevel
    )
    $updated = 0
    foreach ($rec in $Records) {
        $match = if ($IsDateLevel) {
            $rec.DateGroupKey -eq $DateGroupKey
        } else {
            ($rec.SourceType -eq $SourceType) -and ([string]::Equals($rec.RelativePath, $RelativePath, [System.StringComparison]::OrdinalIgnoreCase))
        }
        if (-not $match) { continue }
        if ($Kind -eq "Dev")        { $rec.DevBaseFolder = "" }
        elseif ($Kind -eq "Import") { $rec.ImportBaseFolder = "" }
        elseif ($Kind -eq "Raw")    { $rec.RawBaseFolder = "" }
        elseif ($Kind -eq "All") {
            $rec.DevBaseFolder = ""
            $rec.ImportBaseFolder = ""
            $rec.RawBaseFolder = ""
        }
        Update-RecordMatchNote -Record $rec
        $updated++
    }
    return $updated
}

function Build-MissingFolderSummary {
    param(
        $Records,
        [bool]$GroupByDate = $true
    )
    $list = New-Object 'System.Collections.Generic.List[object]'
    $map = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)

    foreach ($rec in $Records) {
        $key = if ($GroupByDate) { $rec.DateGroupKey } else { "$($rec.SourceType)|$($rec.RelativePath)" }
        $agg = $null
        if (-not $map.TryGetValue($key, [ref]$agg)) {
            $agg = [PSCustomObject]@{
                Key          = $key
                DateGroupKey = $rec.DateGroupKey
                SourceType   = $rec.SourceType
                Category     = $rec.Category
                ShootDate    = $rec.ShootDate
                EventName    = $rec.EventName
                RelativePath = if ($GroupByDate) { $rec.OriginalDateKey } else { $rec.RelativePath }
                RowCount     = 0
                FolderSet    = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
                DevFound     = 0
                ImpFound     = 0
                RawFound     = 0
                DevMiss      = 0
                ImpMiss      = 0
                RawMiss      = 0
                SampleDev    = ""
                SampleImp    = ""
                SampleRaw    = ""
            }
            $map[$key] = $agg
            [void]$list.Add($agg)
        }
        $agg.RowCount++
        [void]$agg.FolderSet.Add($rec.RelativePath)
        if (-not [string]::IsNullOrWhiteSpace($rec.DevBaseFolder)) {
            $agg.DevFound++
            if ([string]::IsNullOrWhiteSpace($agg.SampleDev)) { $agg.SampleDev = $rec.DevBaseFolder }
        } else { $agg.DevMiss++ }

        if (-not [string]::IsNullOrWhiteSpace($rec.ImportBaseFolder)) {
            $agg.ImpFound++
            if ([string]::IsNullOrWhiteSpace($agg.SampleImp)) { $agg.SampleImp = $rec.ImportBaseFolder }
        } else { $agg.ImpMiss++ }

        if (-not [string]::IsNullOrWhiteSpace($rec.RawBaseFolder)) {
            $agg.RawFound++
            if ([string]::IsNullOrWhiteSpace($agg.SampleRaw)) { $agg.SampleRaw = $rec.RawBaseFolder }
        } else { $agg.RawMiss++ }
    }

    $out = New-Object 'System.Collections.Generic.List[object]'
    foreach ($agg in $list) {
        $missTags = New-Object 'System.Collections.Generic.List[string]'
        if ($agg.DevMiss -gt 0) { [void]$missTags.Add("現像後($($agg.DevMiss)件未)") }
        if ($agg.ImpMiss -gt 0) { [void]$missTags.Add("取込($($agg.ImpMiss)件未)") }
        if ($agg.RawMiss -gt 0) { [void]$missTags.Add("RAW($($agg.RawMiss)件未)") }
        $statusText = if ($missTags.Count -eq 0) { "全検出済" } else { [string]::Join(" / ", $missTags.ToArray()) }

        [void]$out.Add([PSCustomObject]@{
            Key           = $agg.Key
            DateGroupKey  = $agg.DateGroupKey
            SourceType    = $agg.SourceType
            Category      = $agg.Category
            ShootDate     = $agg.ShootDate
            EventName     = $agg.EventName
            RelativePath  = $agg.RelativePath
            FolderCount   = $agg.FolderSet.Count
            RowCount      = $agg.RowCount
            HasMissing    = ($missTags.Count -gt 0)
            AllMissing    = ($agg.DevFound -eq 0 -and $agg.ImpFound -eq 0 -and $agg.RawFound -eq 0)
            MissingStatus = $statusText
            DevStatus     = if ($agg.DevMiss -eq 0) { "OK ($($agg.SampleDev))" } elseif ($agg.DevFound -gt 0) { "一部 ($($agg.DevFound)/$($agg.RowCount))" } else { "未検出" }
            ImpStatus     = if ($agg.ImpMiss -eq 0) { "OK ($($agg.SampleImp))" } elseif ($agg.ImpFound -gt 0) { "一部 ($($agg.ImpFound)/$($agg.RowCount))" } else { "未検出" }
            RawStatus     = if ($agg.RawMiss -eq 0) { "OK ($($agg.SampleRaw))" } elseif ($agg.RawFound -gt 0) { "一部 ($($agg.RawFound)/$($agg.RowCount))" } else { "未検出" }
        })
    }
    return ,$out
}

# ==============================================================================
# 22列台帳 読み書き ＆ Mutex排他・自動バックアップ・閲覧用コピー同期
# ==============================================================================
function Read-Ledger22Rows {
    param([string]$XlsxPath)
    $rows = New-Object 'System.Collections.Generic.List[object]'
    if ([string]::IsNullOrWhiteSpace($XlsxPath) -or -not (Test-Path -LiteralPath $XlsxPath -PathType Leaf)) {
        return ,$rows
    }
    $sheets = [PhotoToolsLegacyXlsxEngine]::GetWorkbookSheets($XlsxPath)
    $targetPath = if ($sheets.Count -gt 0) { $sheets[0].TargetPath } else { "xl/worksheets/sheet1.xml" }
    $matrix = [PhotoToolsLegacyXlsxEngine]::ReadSheetMatrix($XlsxPath, $targetPath, 22)
    if ($matrix.Count -le 1) { return ,$rows }

    $header = $matrix[0]
    $isLegacy18 = ([string]::IsNullOrWhiteSpace($header[16]) -or $header[16] -eq "人物連番")

    for ($r = 1; $r -lt $matrix.Count; $r++) {
        $c = $matrix[$r]
        $allBlank = $true
        for ($i = 0; $i -lt 19; $i++) {
            if (-not [string]::IsNullOrWhiteSpace($c[$i])) { $allBlank = $false; break }
        }
        if ($allBlank) { continue }

        $rel = ([string]$c[12]).Trim().Trim('\', '/')
        $shootDateRaw = ([string]$c[0]).Trim()
        $normDate = Normalize-LegacyDateText $shootDateRaw
        $shootDate = if (-not [string]::IsNullOrWhiteSpace($normDate)) { $normDate } else { $shootDateRaw }

        if ($isLegacy18) {
            $impBase = Strip-LegacyRelativeSuffix $c[14] $rel
            $devBase = Strip-LegacyRelativeSuffix $c[15] $rel
            $rawBase = ""
            $pIdx = if ([string]::IsNullOrWhiteSpace($c[16])) { "1" } else { ([string]$c[16]).Trim() }
            $updAt = ([string]$c[17]).Trim()
        }
        else {
            $impBase = Strip-LegacyRelativeSuffix $c[14] $rel
            $devBase = Strip-LegacyRelativeSuffix $c[15] $rel
            $rawBase = Strip-LegacyRelativeSuffix $c[16] $rel
            $pIdx = if ([string]::IsNullOrWhiteSpace($c[17])) { "1" } else { ([string]$c[17]).Trim() }
            $updAt = ([string]$c[18]).Trim()
        }

        [void]$rows.Add([PSCustomObject]@{
            ShootDate        = $shootDate
            Category         = ([string]$c[1]).Trim()
            EventName        = ([string]$c[2]).Trim()
            CostumeOrChar    = ([string]$c[3]).Trim()
            ModelName        = ([string]$c[4]).Trim()
            XAccount         = ([string]$c[5]).Trim()
            XUrl             = ([string]$c[6]).Trim()
            MultiFolder      = ([string]$c[7]).Trim()
            SentStatus       = if ([string]::IsNullOrWhiteSpace($c[8])) { "未送付" } else { ([string]$c[8]).Trim() }
            Comment          = ([string]$c[9]).Trim()
            MegaLink         = ([string]$c[10]).Trim()
            GigaFileLink     = ([string]$c[11]).Trim()
            RelativePath     = $rel
            FolderName       = ([string]$c[13]).Trim()
            ImportBaseFolder = $impBase
            DevBaseFolder    = $devBase
            RawBaseFolder    = $rawBase
            PersonIndex      = $pIdx
            UpdatedAt        = $updAt
        })
    }
    return ,$rows
}

function Convert-RecordsToStringArrays19 {
    param($Rows)
    $list = New-Object 'System.Collections.Generic.List[string[]]'
    foreach ($r in $Rows) {
        $arr = [string[]]@(
            [string]$r.ShootDate,
            [string]$r.Category,
            [string]$r.EventName,
            [string]$r.CostumeOrChar,
            [string]$r.ModelName,
            [string]$r.XAccount,
            [string]$r.XUrl,
            [string]$r.MultiFolder,
            $(if ([string]::IsNullOrWhiteSpace($r.SentStatus)) { "未送付" } else { [string]$r.SentStatus }),
            [string]$r.Comment,
            [string]$r.MegaLink,
            [string]$r.GigaFileLink,
            [string]$r.RelativePath,
            [string]$r.FolderName,
            [string]$r.ImportBaseFolder,
            [string]$r.DevBaseFolder,
            [string]$r.RawBaseFolder,
            $(if ([string]::IsNullOrWhiteSpace($r.PersonIndex)) { "1" } else { [string]$r.PersonIndex }),
            [string]$r.UpdatedAt
        )
        [void]$list.Add($arr)
    }
    return ,$list
}

function Export-ConvertedLedger22 {
    param(
        [string]$OutputPath,
        $Records
    )
    $dir = [System.IO.Path]::GetDirectoryName($OutputPath)
    if (-not [string]::IsNullOrWhiteSpace($dir) -and -not [System.IO.Directory]::Exists($dir)) {
        [void][System.IO.Directory]::CreateDirectory($dir)
    }
    $arrList = Convert-RecordsToStringArrays19 -Rows $Records
    [PhotoToolsLegacyXlsxEngine]::WriteLedger22Xlsx($OutputPath, $arrList, $false)
}

function Get-LedgerMutexName {
    param([string]$XlsxPath)
    $normKey = $XlsxPath
    try { $normKey = [System.IO.Path]::GetFullPath($XlsxPath).ToLowerInvariant() }
    catch { $normKey = $XlsxPath.ToLowerInvariant() }
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($normKey))
        $hex = ([System.BitConverter]::ToString($bytes).Replace("-", "")).Substring(0, 16)
        return "Local\PhotoToolsLedger_$hex"
    }
    finally {
        $sha.Dispose()
    }
}

function Get-LedgerViewerCopyPath {
    param([string]$XlsxPath)
    if ([string]::IsNullOrWhiteSpace($XlsxPath)) { return "" }
    $dir = [System.IO.Path]::GetDirectoryName($XlsxPath)
    $base = [System.IO.Path]::GetFileNameWithoutExtension($XlsxPath)
    $ext = [System.IO.Path]::GetExtension($XlsxPath)
    if ([string]::IsNullOrWhiteSpace($ext)) { $ext = ".xlsx" }
    if ($base.EndsWith("_閲覧用", [System.StringComparison]::OrdinalIgnoreCase)) { return "" }
    $vf = "${base}_閲覧用${ext}"
    if ([string]::IsNullOrWhiteSpace($dir)) { return $vf }
    return [System.IO.Path]::Combine($dir, $vf)
}

function Write-ProductionLedgerSafe {
    param(
        [string]$XlsxPath,
        $MergedRows
    )
    if ([string]::IsNullOrWhiteSpace($XlsxPath)) {
        throw "出力先の写真管理一覧.xlsx パスが空です。"
    }
    $dir = [System.IO.Path]::GetDirectoryName($XlsxPath)
    if (-not [string]::IsNullOrWhiteSpace($dir) -and -not [System.IO.Directory]::Exists($dir)) {
        [void][System.IO.Directory]::CreateDirectory($dir)
    }

    # 1. 自動バックアップ作成（既存ファイルがある場合）
    $backupPath = ""
    if (Test-Path -LiteralPath $XlsxPath -PathType Leaf) {
        $baseName = [System.IO.Path]::GetFileNameWithoutExtension($XlsxPath)
        $ext = [System.IO.Path]::GetExtension($XlsxPath)
        $ts = (Get-Date).ToString("yyyyMMdd_HHmmss")
        $backupPath = [System.IO.Path]::Combine($dir, "${baseName}_backup_${ts}${ext}")
        [System.IO.File]::Copy($XlsxPath, $backupPath, $true)
    }

    # 2. OS名前付きMutex（PhotoTools PS版／VB.NET版と同一名）で排他書込
    $mutexName = Get-LedgerMutexName $XlsxPath
    $mtx = New-Object System.Threading.Mutex($false, $mutexName)
    $acquired = $false
    $viewerSynced = $false
    $tempOut = [System.IO.Path]::Combine($(if ($dir) { $dir } else { [System.IO.Path]::GetTempPath() }), ".tmp_leg_" + [Guid]::NewGuid().ToString("N") + ".xlsx")

    try {
        try {
            $acquired = $mtx.WaitOne(15000)
        }
        catch [System.Threading.AbandonedMutexException] {
            $acquired = $true
        }
        if (-not $acquired) {
            throw "別の PhotoTools 処理がExcel台帳を更新中のため待機タイムアウトしました: $XlsxPath"
        }

        $arrList = Convert-RecordsToStringArrays19 -Rows $MergedRows
        [PhotoToolsLegacyXlsxEngine]::WriteLedger22Xlsx($tempOut, $arrList, $true)

        $maxAttempts = 10
        $lastErr = $null
        for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
            try {
                [System.IO.File]::Copy($tempOut, $XlsxPath, $true)
                $lastErr = $null
                break
            }
            catch [System.IO.IOException] {
                $lastErr = $_.Exception
                if ($attempt -lt $maxAttempts) {
                    $waitMs = [Math]::Min(3000, 200 * $attempt)
                    [System.Threading.Thread]::Sleep($waitMs)
                }
            }
        }
        if ($null -ne $lastErr) {
            throw "写真管理一覧.xlsx が他アプリ（Excel等）でロックされているため書き込みできませんでした。Excelを閉じてから再実行してください。($($lastErr.Message))"
        }

        # 3. _閲覧用.xlsx 自動同期
        $viewerPath = Get-LedgerViewerCopyPath $XlsxPath
        if (-not [string]::IsNullOrWhiteSpace($viewerPath)) {
            try {
                [System.IO.File]::Copy($XlsxPath, $viewerPath, $true)
                $viewerSynced = $true
            }
            catch {
                $viewerSynced = $false
            }
        }
    }
    finally {
        try { if (Test-Path -LiteralPath $tempOut) { [System.IO.File]::Delete($tempOut) } } catch { }
        if ($acquired) {
            try { $mtx.ReleaseMutex() } catch { }
        }
        $mtx.Dispose()
    }

    return [PSCustomObject]@{
        BackupPath   = $backupPath
        ViewerSynced = $viewerSynced
        TotalRows    = $MergedRows.Count
    }
}

# ==============================================================================
# Step 2: 既存優先・空欄補完ドライラン＆マージエンジン
# ==============================================================================
function Clone-LedgerRow {
    param([PSCustomObject]$Src)
    return [PSCustomObject]@{
        ShootDate        = [string]$Src.ShootDate
        Category         = [string]$Src.Category
        EventName        = [string]$Src.EventName
        CostumeOrChar    = [string]$Src.CostumeOrChar
        ModelName        = [string]$Src.ModelName
        XAccount         = [string]$Src.XAccount
        XUrl             = [string]$Src.XUrl
        MultiFolder      = [string]$Src.MultiFolder
        SentStatus       = if ([string]::IsNullOrWhiteSpace($Src.SentStatus)) { "未送付" } else { [string]$Src.SentStatus }
        Comment          = [string]$Src.Comment
        MegaLink         = [string]$Src.MegaLink
        GigaFileLink     = [string]$Src.GigaFileLink
        RelativePath     = [string]$Src.RelativePath
        FolderName       = [string]$Src.FolderName
        ImportBaseFolder = [string]$Src.ImportBaseFolder
        DevBaseFolder    = [string]$Src.DevBaseFolder
        RawBaseFolder    = [string]$Src.RawBaseFolder
        PersonIndex      = if ([string]::IsNullOrWhiteSpace($Src.PersonIndex)) { "1" } else { [string]$Src.PersonIndex }
        UpdatedAt        = [string]$Src.UpdatedAt
    }
}

function Test-IsBlankPersonRow {
    param([PSCustomObject]$Row)
    return ([string]::IsNullOrWhiteSpace($Row.ModelName) -and
            [string]::IsNullOrWhiteSpace($Row.XAccount) -and
            [string]::IsNullOrWhiteSpace($Row.CostumeOrChar))
}

function Merge-RowBlankFieldsOnly {
    param(
        [PSCustomObject]$Target,
        [PSCustomObject]$Incoming,
        [string]$NowStr
    )
    $filledCols = New-Object 'System.Collections.Generic.List[string]'

    $fieldSpecs = @(
        @{ Prop = "ShootDate";        Label = "撮影日" },
        @{ Prop = "Category";         Label = "撮影区分" },
        @{ Prop = "EventName";        Label = "催事・場所名" },
        @{ Prop = "CostumeOrChar";    Label = "衣装・キャラ名" },
        @{ Prop = "ModelName";        Label = "モデル名" },
        @{ Prop = "XAccount";         Label = "Xアカウント" },
        @{ Prop = "XUrl";             Label = "X_URL" },
        @{ Prop = "Comment";          Label = "コメント" },
        @{ Prop = "MegaLink";         Label = "MEGAリンク" },
        @{ Prop = "GigaFileLink";     Label = "ギガファイル便リンク" },
        @{ Prop = "FolderName";       Label = "フォルダ名" },
        @{ Prop = "ImportBaseFolder"; Label = "取込フォルダ" },
        @{ Prop = "DevBaseFolder";    Label = "現像後フォルダ" },
        @{ Prop = "RawBaseFolder";    Label = "RAWフォルダ" }
    )

    foreach ($sp in $fieldSpecs) {
        $pName = $sp.Prop
        $curVal = ([string]$Target.$pName).Trim()
        $inVal  = ([string]$Incoming.$pName).Trim()
        if ([string]::IsNullOrWhiteSpace($curVal) -and -not [string]::IsNullOrWhiteSpace($inVal)) {
            $Target.$pName = $inVal
            [void]$filledCols.Add($sp.Label)
        }
    }

    # データ送付状況：既存が「送付済み」なら維持、既存が未送付/空欄かつ新規が「送付済み」なら昇格
    $curSent = ([string]$Target.SentStatus).Trim()
    $inSent  = ([string]$Incoming.SentStatus).Trim()
    if (($curSent -ne "送付済み" -and $curSent -ne "送付済") -and ($inSent -eq "送付済み" -or $inSent -eq "送付済")) {
        $Target.SentStatus = "送付済み"
        [void]$filledCols.Add("データ送付状況(→送付済み)")
    }

    if ($filledCols.Count -gt 0) {
        $Target.UpdatedAt = $NowStr
    }
    return ,$filledCols
}

function Compute-LedgerMergePlan {
    param(
        $ExistingRows,
        $IncomingRows
    )
    $nowStr = (Get-Date).ToString("yyyy/MM/dd HH:mm:ss")
    $merged = New-Object 'System.Collections.Generic.List[object]'
    $byRel  = New-Object 'System.Collections.Generic.Dictionary[string, object]' ([System.StringComparer]::OrdinalIgnoreCase)

    $existingRelSet = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($er in $ExistingRows) {
        $cloned = Clone-LedgerRow $er
        [void]$merged.Add($cloned)
        $rk = ([string]$cloned.RelativePath).Trim().Trim('\', '/')
        if (-not [string]::IsNullOrWhiteSpace($rk)) {
            [void]$existingRelSet.Add($rk)
            $bucket = $null
            if (-not $byRel.TryGetValue($rk, [ref]$bucket)) {
                $bucket = New-Object 'System.Collections.Generic.List[object]'
                $byRel[$rk] = $bucket
            }
            [void]$bucket.Add($cloned)
        }
    }

    $previewItems = New-Object 'System.Collections.Generic.List[object]'
    $usedExisting = New-Object 'System.Collections.Generic.HashSet[object]'

    $cntFill = 0
    $cntNew  = 0
    $cntMultiAdd = 0
    $cntNoChange = 0

    foreach ($inc in $IncomingRows) {
        $rk = ([string]$inc.RelativePath).Trim().Trim('\', '/')
        $bucket = $null
        $hasBucket = (-not [string]::IsNullOrWhiteSpace($rk)) -and $byRel.TryGetValue($rk, [ref]$bucket)

        $matchedTarget = $null
        if ($hasBucket) {
            $incX = (Normalize-LegacyXAccount $inc.XAccount).ToLowerInvariant()
            $incM = ([string]$inc.ModelName).Trim().ToLowerInvariant()
            $incC = ([string]$inc.CostumeOrChar).Trim().ToLowerInvariant()
            $incBlank = Test-IsBlankPersonRow $inc

            # 1) 厳密一致: (Xアカウント + 衣装・キャラ) または (モデル名 + 衣装・キャラ)
            if (-not $incBlank) {
                foreach ($cand in $bucket) {
                    if ($usedExisting.Contains($cand)) { continue }
                    $cX = (Normalize-LegacyXAccount $cand.XAccount).ToLowerInvariant()
                    $cM = ([string]$cand.ModelName).Trim().ToLowerInvariant()
                    $cC = ([string]$cand.CostumeOrChar).Trim().ToLowerInvariant()

                    if (-not [string]::IsNullOrWhiteSpace($incX) -and $incX -eq $cX) {
                        if ([string]::IsNullOrWhiteSpace($incC) -or [string]::IsNullOrWhiteSpace($cC) -or $incC -eq $cC) {
                            $matchedTarget = $cand
                            break
                        }
                    }
                    if (-not [string]::IsNullOrWhiteSpace($incM) -and $incM -eq $cM) {
                        if ([string]::IsNullOrWhiteSpace($incC) -or [string]::IsNullOrWhiteSpace($cC) -or $incC -eq $cC) {
                            $matchedTarget = $cand
                            break
                        }
                    }
                }
            }

            # 2) 既存が空メタデータのスキャン行（プレースホルダ）なら1人目として補完対象にする
            if ($null -eq $matchedTarget) {
                foreach ($cand in $bucket) {
                    if ($usedExisting.Contains($cand)) { continue }
                    if (Test-IsBlankPersonRow $cand) {
                        $matchedTarget = $cand
                        break
                    }
                }
            }

            # 3) 変換側も空欄行で、既存台帳に既にフォルダ行がある場合は先頭行で空欄補完（重複空行を増やさない）
            if ($null -eq $matchedTarget -and $incBlank -and $existingRelSet.Contains($rk) -and $bucket.Count -gt 0) {
                $matchedTarget = $bucket[0]
            }
        }

        if ($null -ne $matchedTarget) {
            [void]$usedExisting.Add($matchedTarget)
            $filledCols = Merge-RowBlankFieldsOnly -Target $matchedTarget -Incoming $inc -NowStr $nowStr
            if ($filledCols.Count -gt 0) {
                $action = "既存補完"
                $detail = "補完: " + ([string]::Join(", ", $filledCols.ToArray()))
                $cntFill++
            }
            else {
                $action = "変更なし"
                $detail = "既存値を優先維持（空欄なし）"
                $cntNoChange++
            }
            [void]$previewItems.Add([PSCustomObject]@{
                Action        = $action
                ShootDate     = $matchedTarget.ShootDate
                Category      = $matchedTarget.Category
                EventName     = $matchedTarget.EventName
                RelativePath  = $matchedTarget.RelativePath
                ModelName     = $matchedTarget.ModelName
                CostumeOrChar = $matchedTarget.CostumeOrChar
                XAccount      = $matchedTarget.XAccount
                SentStatus    = $matchedTarget.SentStatus
                Detail        = $detail
            })
        }
        else {
            # 新規追加（既存フォルダに2人目以降として追加する場合は「複数名追加」）
            $newRow = Clone-LedgerRow $inc
            $newRow.UpdatedAt = $nowStr

            $isExistingMultiAdd = $false
            if ($hasBucket -and $bucket.Count -gt 0) {
                $isExistingMultiAdd = $existingRelSet.Contains($rk)
                # 同一フォルダの既存行が持つベースパスを空欄側へ継承
                $refRow = $bucket[0]
                if ([string]::IsNullOrWhiteSpace($newRow.ImportBaseFolder) -and -not [string]::IsNullOrWhiteSpace($refRow.ImportBaseFolder)) {
                    $newRow.ImportBaseFolder = $refRow.ImportBaseFolder
                }
                if ([string]::IsNullOrWhiteSpace($newRow.DevBaseFolder) -and -not [string]::IsNullOrWhiteSpace($refRow.DevBaseFolder)) {
                    $newRow.DevBaseFolder = $refRow.DevBaseFolder
                }
                if ([string]::IsNullOrWhiteSpace($newRow.RawBaseFolder) -and -not [string]::IsNullOrWhiteSpace($refRow.RawBaseFolder)) {
                    $newRow.RawBaseFolder = $refRow.RawBaseFolder
                }
                $newRow.PersonIndex = ($bucket.Count + 1).ToString()
            }
            else {
                $newRow.PersonIndex = "1"
            }

            [void]$merged.Add($newRow)
            [void]$usedExisting.Add($newRow)
            if (-not [string]::IsNullOrWhiteSpace($rk)) {
                if (-not $byRel.TryGetValue($rk, [ref]$bucket)) {
                    $bucket = New-Object 'System.Collections.Generic.List[object]'
                    $byRel[$rk] = $bucket
                }
                [void]$bucket.Add($newRow)
            }

            if ($isExistingMultiAdd) {
                $action = "複数名追加"
                $detail = "既存フォルダへ人物連番 #$($newRow.PersonIndex) として追加"
                $cntMultiAdd++
            }
            else {
                $action = "新規追加"
                $detail = if ([int]$newRow.PersonIndex -gt 1) { "新規フォルダへ人物連番 #$($newRow.PersonIndex) として追加" } else { "未登録フォルダとして新規追加" }
                $cntNew++
            }
            [void]$previewItems.Add([PSCustomObject]@{
                Action        = $action
                ShootDate     = $newRow.ShootDate
                Category      = $newRow.Category
                EventName     = $newRow.EventName
                RelativePath  = $newRow.RelativePath
                ModelName     = $newRow.ModelName
                CostumeOrChar = $newRow.CostumeOrChar
                XAccount      = $newRow.XAccount
                SentStatus    = $newRow.SentStatus
                Detail        = $detail
            })
        }
    }

    # 最終整合：同一相対パスの人物連番(1..N)と「複数フォルダ」フラグを全行整合
    foreach ($kv in $byRel.GetEnumerator()) {
        $bucket = $kv.Value
        $isMulti = ($bucket.Count -gt 1)
        for ($i = 0; $i -lt $bucket.Count; $i++) {
            $wantIdx = ($i + 1).ToString()
            $wantMulti = if ($isMulti) { "複数" } else { "" }
            if ($bucket[$i].PersonIndex -ne $wantIdx) { $bucket[$i].PersonIndex = $wantIdx }
            if ($bucket[$i].MultiFolder -ne $wantMulti) { $bucket[$i].MultiFolder = $wantMulti }
        }
    }

    return [PSCustomObject]@{
        MergedRows    = $merged
        PreviewItems  = $previewItems
        ExistingCount = $ExistingRows.Count
        IncomingCount = $IncomingRows.Count
        FillCount     = $cntFill
        NewCount      = $cntNew
        MultiAddCount = $cntMultiAdd
        NoChangeCount = $cntNoChange
        FinalRowCount = $merged.Count
    }
}
