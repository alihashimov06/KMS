using ClosedXML.Excel;
using UglyToad.PdfPig;

internal static class DownloadedReports
{
    public static void Verify(string folder)
    {
        foreach (var (kind, title, owner) in new[] {
            ("scientific-activities", "İnformatika tədqiqatı", "Aysel Əliyeva") })
        {
            using var book = new XLWorkbook(Path.Combine(folder, kind + ".xlsx"));
            var sheet = book.Worksheet(1);
            if (sheet.Cell(1, 1).GetString() != "İnformatika kafedrası" ||
                sheet.Cell(1, 3).GetValue<int>() != 1 || sheet.LastRowUsed()?.RowNumber() != 3 ||
                sheet.Cell(3, 1).GetString() != title || sheet.Cell(3, 2).GetString() != owner)
                throw new InvalidDataException($"Unexpected {kind} workbook rows.");

            using var pdf = PdfDocument.Open(Path.Combine(folder, kind + ".pdf"));
            var text = string.Concat(pdf.GetPages().Select(p => p.Text)).Replace(" ", "");
            foreach (var expected in new[] { "İnformatika kafedrası", title, owner })
                if (!text.Contains(expected.Replace(" ", "")))
                    throw new InvalidDataException($"Missing {kind} PDF value: {expected}.");
            if (text.Contains("ForeignOnly")) throw new InvalidDataException("Foreign PDF row.");
        }
    }
}
