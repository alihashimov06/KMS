using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;
using UglyToad.PdfPig;

namespace KMS.Infrastructure.Research;

public sealed record ImportedWork(string Title, string Category, string ActivityDate, string Publisher, string Authors, string Description);

public static class ResearchFile
{
    private static readonly CultureInfo Az = CultureInfo.GetCultureInfo("az-Latn-AZ");
    private static string Key(string text) => text.Trim().ToLower(Az);
    private static string Field(string text) => Key(text) switch
    {
        "fəaliyyət" or "başlıq" or "əsərin adı" or "elmi əsərin adı" or "ad" or "title" => "title",
        "kateqoriya" or "category" or "növ" => "category",
        "çıxış tarixi" or "tarix" or "date" => "date",
        "nəşriyyat" or "publisher" => "publisher",
        "müəlliflər" or "həmmüəlliflər" or "müəllif" or "authors" => "authors",
        "təsvir" or "description" => "description",
        _ => ""
    };

    public static List<ImportedWork> Read(Stream stream, string ext)
    {
        var output = new List<ImportedWork>();
        if (ext == ".pdf") ReadPdf(stream, output);
        else
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, true);
            if (zip.Entries.Count > 2500 || zip.Entries.Sum(e => e.Length) > 40_000_000) throw new InvalidDataException();
            if (ext == ".docx")
            {
                using var part = zip.GetEntry("word/document.xml")!.Open();
                XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                var body = XDocument.Load(part).Descendants(w + "body").Single();
                string Text(XElement node) => string.Concat(node.Descendants(w + "t").Select(t => t.Value));
                var paragraphs = new List<string>();
                foreach (var block in body.Elements())
                {
                    if (block.Name == w + "tbl")
                        ReadRows(block.Elements(w + "tr").Select(r => r.Elements(w + "tc").Select(Text).ToArray()), output);
                    if (block.Name == w + "p" && Text(block).Trim() is { Length: > 0 } line)
                        paragraphs.Add(line);
                }
                ReadText(paragraphs, output);
            }
            else if (ext == ".xlsx")
            {
                stream.Position = 0;
                using var book = new XLWorkbook(stream);
                foreach (var sheet in book.Worksheets)
                {
                    var rows = sheet.RowsUsed().Take(204).ToList();
                    if (rows.Count > 203) throw new InvalidDataException();
                    ReadRows(rows.Select(r => {
                        int end = r.LastCellUsed()!.Address.ColumnNumber;
                        if (end > 100) throw new InvalidDataException();
                        return Enumerable.Range(1, end).Select(i => {
                            var c = r.Cell(i);
                            if (c.HasFormula) return c.CachedValue.ToString();
                            return c.DataType == XLDataType.DateTime ? c.GetDateTime().ToString("yyyy-MM-dd") : c.GetString();
                        }).ToArray();
                    }), output);
                }
            }
            else throw new InvalidDataException();
        }
        if (output.Count is 0 or > 200) throw new InvalidDataException();
        return output;
    }

    private static void ReadRows(IEnumerable<string[]> source, List<ImportedWork> output)
    {
        var rows = source.Where(r => r.Any(s => !string.IsNullOrWhiteSpace(s))).ToList();
        int header = rows.FindIndex(r => r.Any(s => Field(s) == "title"));
        var fields = header < 0 ? new[] { "title", "category", "date", "publisher", "authors", "description" }
            : rows[header].Select(Field).ToArray();
        foreach (var row in rows.Skip(header + 1))
        {
            string Get(string field) => row.ElementAtOrDefault(Array.IndexOf(fields, field))?.Trim() ?? "";
            var title = Get("title");
            var rawDate = Get("date");
            var date = DateOnly.TryParseExact(rawDate, ["yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day.ToString("yyyy-MM-dd") : "";
            output.Add(new(title, Get("category"), date, Get("publisher"), Get("authors"), Get("description")));
            if (output.Count > 200) throw new InvalidDataException();
        }
    }

    private static void ReadText(IEnumerable<string> lines, List<ImportedWork> output)
    {
        var fields = new[] { "title", "category", "date", "publisher", "authors", "description" };
        var labelled = new string[fields.Length];
        var plain = new List<string[]>();
        void Flush()
        {
            if (!labelled.Any(v => !string.IsNullOrWhiteSpace(v))) return;
            plain.Add(labelled.Select(v => v ?? "").ToArray());
            labelled = new string[fields.Length];
        }
        foreach (var line in lines)
        {
            var colon = line.IndexOf(':');
            var field = colon > 0 ? Array.IndexOf(fields, Field(line[..colon])) : -1;
            if (field < 0)
            {
                Flush();
                plain.Add(line.Split(line.Contains('\t') ? '\t' : '|'));
                continue;
            }
            if (field == 0) Flush();
            labelled[field] = line[(colon + 1)..].Trim();
        }
        Flush();
        ReadRows(plain, output);
    }

    private static void ReadPdf(Stream stream, List<ImportedWork> output)
    {
        using var pdf = PdfDocument.Open(stream);
        if (pdf.NumberOfPages > 100) throw new InvalidDataException();
        foreach (var page in pdf.GetPages())
        {
            var lines = page.GetWords().GroupBy(w => Math.Round(w.BoundingBox.Bottom / 3))
                .OrderByDescending(g => g.Key).Select(g => g.OrderBy(w => w.BoundingBox.Left).ToArray()).ToList();
            var header = lines.FindIndex(line => line.Any(w => Field(w.Text) == "title") && line.Any(w => Field(w.Text) == "category"));
            if (header < 0)
            {
                var text = lines.Select(l => string.Join(" ", l.Select(w => w.Text))).Where(l => !int.TryParse(l, out _));
                ReadText(text, output);
                continue;
            }
            var columns = lines[header].Where(w => Field(w.Text) != "" || Key(w.Text) == "çıxış")
                .Where(w => Key(w.Text) != "tarixi").ToArray();
            var rows = new List<string[]> { columns.Select(w => Key(w.Text) == "çıxış" ? "Tarix" : w.Text).ToArray() };
            var dateCol = Array.FindIndex(rows[0], c => Field(c) == "date");
            foreach (var line in lines.Skip(header + 1))
            {
                if (line.Length == 1 && int.TryParse(line[0].Text, out _)) continue;
                var values = Enumerable.Repeat("", columns.Length).ToArray();
                foreach (var word in line)
                {
                    int i = Array.FindLastIndex(columns, c => c.BoundingBox.Left <= word.BoundingBox.Left + 3);
                    if (i >= 0) values[i] = (values[i] + " " + word.Text).Trim();
                }
                if (rows.Count > 1 && dateCol >= 0 && values[dateCol] == "")
                    for (int i = 0; i < values.Length; i++) rows[^1][i] = (rows[^1][i] + " " + values[i]).Trim();
                else rows.Add(values);
            }
            ReadRows(rows, output);
        }
    }
}
