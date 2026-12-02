using System.Globalization;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace KMS.Infrastructure.Reports;

public static class ReportExport
{
    public static byte[] Pdf(DepartmentReport report) => Document.Create(document => document.Page(page =>
    {
        page.Size(PageSizes.A4.Landscape());
        page.Margin(28);
        page.DefaultTextStyle(s => s.FontSize(10));
        page.Header().PaddingBottom(12).Column(column =>
        {
            column.Item().Text(report.Title).Bold().FontSize(18);
            column.Item().Text($"{report.Department} · Qeyd sayı: {report.Rows.Count}");
        });
        page.Content().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var header in report.Headers)
                    columns.RelativeColumn(header == report.Headers[0] ? 2 : 1);
            });
            table.Header(header =>
            {
                foreach (var label in report.Headers)
                    header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(label).Bold();
            });
            foreach (var row in report.Rows)
                foreach (var value in row)
                    table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5)
                        .Text(value is DateOnly date ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : (string)value);
        });
        page.Footer().AlignRight().Text(text => text.CurrentPageNumber());
    })).GeneratePdf();

    public static byte[] Excel(DepartmentReport report)
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add(report.Title);
        sheet.Cell(1, 1).Value = report.Department;
        sheet.Cell(1, 2).Value = "Qeyd sayı";
        sheet.Cell(1, 3).Value = report.Rows.Count;
        for (var column = 0; column < report.Headers.Length; column++)
        {
            sheet.Cell(2, column + 1).Value = report.Headers[column];
            sheet.Column(column + 1).Width = column == 0 ? 48 : 26;
        }
        sheet.Range(2, 1, 2, report.Headers.Length).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(2);
        for (var i = 0; i < report.Rows.Count; i++)
        {
            var row = report.Rows[i];
            for (var j = 0; j < row.Length; j++)
            {
                var cell = sheet.Cell(i + 3, j + 1);
                if (row[j] is DateOnly date)
                {
                    cell.Value = date.ToDateTime(TimeOnly.MinValue);
                    cell.Style.DateFormat.Format = "yyyy-mm-dd";
                }
                else cell.Value = (string)row[j];
            }
        }
        sheet.RangeUsed()!.Style.Alignment.WrapText = true;
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}
