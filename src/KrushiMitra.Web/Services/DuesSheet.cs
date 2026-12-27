using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace KrushiMitra.Web.Services;

/// <summary>The small part of Excel the old-udhari upload needs: the first sheet of an .xlsx (or a UTF-8 .csv) as rows of text,
/// and writing rows back as an .xlsx. Cells are written as text, so nothing in them can run as a formula.</summary>
public static class DuesSheet
{
    public const int MaxRows = 1000;
    static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>Null when the file cannot be read: not an .xlsx, or a .csv that was not saved as UTF-8.</summary>
    public static List<string[]>? Read(Stream file, string fileName)
    {
        try
        {
            var rows = fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ? Xlsx(file)
                : fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? Csv(file) : null;
            return rows?.Where(r => r.Any(c => c.Trim().Length > 0)).Take(MaxRows + 2).ToList();
        }
        catch (Exception e) when (e is InvalidDataException or System.Xml.XmlException or DecoderFallbackException or FormatException or OverflowException) { return null; }
    }

    static XDocument? Part(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name); if (entry == null) return null;
        if (entry.Length > 10_000_000) throw new InvalidDataException("too big"); // a small upload must not unpack into a huge one
        using var s = entry.Open(); return XDocument.Load(s);
    }

    static List<string[]> Xlsx(Stream file)
    {
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        var shared = Part(zip, "xl/sharedStrings.xml")?.Root!.Elements(S + "si").Select(si => string.Concat(si.Descendants(S + "t").Select(t => t.Value))).ToList() ?? new();
        var first = zip.Entries.Select(e => e.FullName).Where(n => n.StartsWith("xl/worksheets/") && n.EndsWith(".xml")).OrderBy(n => n.Length).ThenBy(n => n).FirstOrDefault() ?? throw new InvalidDataException("no sheet");
        var rows = new List<string[]>();
        foreach (var row in Part(zip, first)!.Descendants(S + "row").Take(MaxRows * 2))
        {
            var cells = new string[5]; Array.Fill(cells, "");
            var next = 0;
            foreach (var c in row.Elements(S + "c"))
            {
                var letters = new string(((string?)c.Attribute("r") ?? "").TakeWhile(char.IsLetter).ToArray());
                var col = letters.Length == 0 ? next : letters.Aggregate(0, (n, ch) => n * 26 + (ch - 'A' + 1)) - 1;
                next = col + 1; if (col < 0 || col >= cells.Length) continue;
                var type = (string?)c.Attribute("t"); var v = c.Element(S + "v")?.Value ?? "";
                cells[col] = type == "s" ? shared.ElementAtOrDefault(int.Parse(v, CultureInfo.InvariantCulture)) ?? ""
                    : type == "inlineStr" ? string.Concat(c.Descendants(S + "t").Select(t => t.Value))
                    : type == null && v.Contains('E') ? decimal.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) // long numbers such as mobiles
                    : v;
            }
            rows.Add(cells);
        }
        return rows;
    }

    static List<string[]> Csv(Stream file)
    {
        using var reader = new StreamReader(file, new UTF8Encoding(false, throwOnInvalidBytes: true), detectEncodingFromByteOrderMarks: true);
        var text = reader.ReadToEnd();
        var rows = new List<string[]>(); var row = new List<string>(); var cell = new StringBuilder(); var quoted = false;
        void EndCell() { row.Add(cell.ToString()); cell.Clear(); }
        void EndRow() { EndCell(); while (row.Count < 5) row.Add(""); rows.Add(row.ToArray()); row.Clear(); }
        for (var i = 0; i < text.Length && rows.Count < MaxRows * 2; i++)
        {
            var ch = text[i];
            if (quoted) { if (ch != '"') cell.Append(ch); else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; }
            else if (ch == '"' && cell.Length == 0) quoted = true;
            else if (ch == ',') EndCell();
            else if (ch == '\n') EndRow();
            else if (ch != '\r') cell.Append(ch);
        }
        if (cell.Length > 0 || row.Count > 0) EndRow();
        return rows;
    }

    public static byte[] Write(IEnumerable<IEnumerable<string?>> rows)
    {
        XNamespace types = "http://schemas.openxmlformats.org/package/2006/content-types", rel = "http://schemas.openxmlformats.org/package/2006/relationships",
            doc = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Add(string name, XElement root) { using var s = zip.CreateEntry(name).Open(); new XDocument(root).Save(s); }
            XElement Type(string part, string kind) => new(types + "Override", new XAttribute("PartName", part), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml." + kind + "+xml"));
            XElement Rel(string kind, string target) => new(rel + "Relationships", new XElement(rel + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", doc.NamespaceName + "/" + kind), new XAttribute("Target", target)));
            Add("[Content_Types].xml", new XElement(types + "Types",
                new XElement(types + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(types + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                Type("/xl/workbook.xml", "sheet.main"), Type("/xl/worksheets/sheet1.xml", "worksheet")));
            Add("_rels/.rels", Rel("officeDocument", "xl/workbook.xml"));
            Add("xl/workbook.xml", new XElement(S + "workbook", new XAttribute(XNamespace.Xmlns + "r", doc.NamespaceName),
                new XElement(S + "sheets", new XElement(S + "sheet", new XAttribute("name", "Udhari"), new XAttribute("sheetId", 1), new XAttribute(doc + "id", "rId1")))));
            Add("xl/_rels/workbook.xml.rels", Rel("worksheet", "worksheets/sheet1.xml"));
            Add("xl/worksheets/sheet1.xml", new XElement(S + "worksheet",
                new XElement(S + "cols", new XElement(S + "col", new XAttribute("min", 1), new XAttribute("max", 6), new XAttribute("width", 22), new XAttribute("customWidth", 1))),
                new XElement(S + "sheetData", rows.Select(r => new XElement(S + "row", r.Select(v => new XElement(S + "c", new XAttribute("t", "inlineStr"),
                    new XElement(S + "is", new XElement(S + "t", new string((v ?? "").Where(System.Xml.XmlConvert.IsXmlChar).ToArray()))))))))));
        }
        return ms.ToArray();
    }
}
