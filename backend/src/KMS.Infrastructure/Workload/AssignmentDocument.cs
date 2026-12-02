using System.Diagnostics;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace KMS.Infrastructure.Workload;

public static class AssignmentDocument
{
    static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    static readonly SemaphoreSlim ConversionSlots = new(2);
    static string Text(XElement element) => string.Join(" ", element.Descendants(W + "p").Select(p =>
        string.Concat(p.Descendants(W + "t").Select(t => t.Value)).Trim()).Where(s => s.Length > 0));
    public static async Task<List<FormRow>> Read(byte[] bytes, bool legacy, string term, string? converter, CancellationToken ct)
    {
        if (legacy) bytes = await ToOpenXml(bytes, converter, ct);
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var entry = zip.GetEntry("word/document.xml") ?? throw new InvalidDataException("Word sənədinin əsas cədvəli tapılmadı.");
        if (entry.Length > 40_000_000) throw new InvalidDataException("Sənədin açılmış həcmi çox böyükdür.");
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { MaxCharactersInDocument = 40_000_000, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var body = XDocument.Load(reader).Root?.Element(W + "body") ?? throw new InvalidDataException("Sənəd oxunmadı.");
        var result = new List<FormRow>();
        int table = 0;
        string? season = null;
        bool inForm = false;
        string[] previous = new string[20];
        string? link = null;
        foreach (var block in body.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (block.Name == W + "p")
            {
                var title = string.Concat(block.Descendants(W + "t").Select(v => v.Value)).ToLowerInvariant();
                if (title.Contains("payız semestr")) { season = "autumn"; inForm = false; }
                if (title.Contains("yaz semestr")) { season = "spring"; inForm = false; }
                continue;
            }
            if (block.Name != W + "tbl") continue;
            table++;
            if (season != term) continue;
            var rows = block.Elements(W + "tr").ToList();
            var header = rows.FindIndex(r => r.Elements(W + "tc").Select(Text).SequenceEqual(Enumerable.Range(1, 20).Select(n => n.ToString())));
            if (header >= 0) { previous = new string[20]; link = null; inForm = true; }
            else if (!inForm || rows.Any(r => r.Elements(W + "tc").Count() != 20))
                throw new InvalidDataException($"Cədvəl {table} · 20 sütunlu tapşırıq müəyyən edilmədi.");
            for (int i = header + 1; i < rows.Count; i++)
            {
                var cells = rows[i].Elements(W + "tc").ToArray();
                var source = $"Cədvəl {table} · sətir {i + 1}";
                if (cells.All(c => string.IsNullOrWhiteSpace(Text(c)))) continue;
                if (cells.Length != 20) throw new InvalidDataException(source + " · Qeyri-standart sətir quruluşu. Sənədi yoxlayın.");
                var values = cells.Select(Text).ToArray();
                for (int j = 0; j < 20; j++)
                {
                    var merge = cells[j].Element(W + "tcPr")?.Element(W + "vMerge");
                    bool restart = (string?)merge?.Attribute(W + "val") == "restart";
                    if (j == 5 && restart) link = $"T{table}-S{i + 1}";
                    if (j == 5 && merge is null) link = null;
                    if (merge is not null && !restart) values[j] = previous[j] ?? "";
                }
                if (values[3].Contains('«') && !values[3].Any(char.IsLetterOrDigit)) values[3] = previous[3] ?? "";
                result.Add(new(Guid.NewGuid(), values, source, link));
                previous = values;
            }
        }
        if (result.Count == 0) throw new InvalidDataException("Seçilmiş semestr üçün Forma 2 cədvəli tapılmadı. Semestri və 1–20 sütun nömrələrini yoxlayın.");
        WorkloadForms.Shape(result, 20);
        return result;
    }
    static async Task<byte[]> ToOpenXml(byte[] input, string? converter, CancellationToken ct)
    {
        if (!input.AsSpan().StartsWith(new byte[] { 0xd0, 0xcf, 0x11, 0xe0, 0xa1, 0xb1, 0x1a, 0xe1 }))
            throw new InvalidDataException("Fayl DOC formatına uyğun deyil.");
        if (string.IsNullOrWhiteSpace(converter) || !File.Exists(converter))
            throw new InvalidDataException("Bu serverdə DOC çeviricisi sazlanmayıb. Word-də DOCX kimi saxlayıb yenidən seçin.");
        await ConversionSlots.WaitAsync(ct);
        var dir = Path.Combine(Path.GetTempPath(), "kms-import-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var src = Path.Combine(dir, "source.doc"); var dst = Path.Combine(dir, "source.docx");
            await File.WriteAllBytesAsync(src, input, ct);
            var start = new ProcessStartInfo(converter) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir };
            string[] args = Path.GetFileName(converter).Equals("wordconv.exe", StringComparison.OrdinalIgnoreCase)
                ? ["-oice", "-nme", src, dst]
                : ["-env:UserInstallation=" + new Uri(Path.Combine(dir, "profile")).AbsoluteUri, "--headless", "--convert-to", "docx", "--outdir", dir, src];
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start) ?? throw new InvalidDataException("DOC çeviricisi başlamadı.");
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(TimeSpan.FromSeconds(40));
            try { await process.WaitForExitAsync(limit.Token); }
            catch (OperationCanceledException) { if (!process.HasExited) process.Kill(true); await process.WaitForExitAsync(); ct.ThrowIfCancellationRequested(); throw new InvalidDataException("Sənəd ayrılmış vaxtda açılmadı."); }
            if (process.ExitCode != 0 || !File.Exists(dst) || new FileInfo(dst).Length > 20_000_000)
                throw new InvalidDataException("DOC sənədi çevrilmədi. DOCX nüsxəsini seçin.");
            return await File.ReadAllBytesAsync(dst, ct);
        }
        finally { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } finally { ConversionSlots.Release(); } }
    }
}
