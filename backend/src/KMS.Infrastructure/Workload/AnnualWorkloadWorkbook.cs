using ClosedXML.Excel;

namespace KMS.Infrastructure.Workload;

public static class AnnualWorkloadWorkbook
{
    static readonly (string Term, string Degree, string Sheet, string Label)[] Periods =
    [
        ("autumn", "b", "F6_b_p", "Bakalavr · payız"),
        ("spring", "b", "F6_b_y", "Bakalavr · yaz"),
        ("autumn", "m", "F6_m_p", "Magistratura · payız"),
        ("spring", "m", "F6_m_y", "Magistratura · yaz")
    ];

    public static byte[] Create(string year, IReadOnlyDictionary<(string, string), WorkloadState> states)
    {
        using var book = new XLWorkbook();
        var totals = new List<(string Sheet, int Row, WorkloadState? State, string Label)>();
        foreach (var period in Periods)
        {
            var sheet = book.AddWorksheet(period.Sheet);
            states.TryGetValue((period.Term, period.Degree), out var state);
            var rows = state?.Six ?? [];
            var sourceRows = state?.Rows.ToDictionary(r => r.Id);
            sheet.Cell(1, 1).Value = $"{year} · {period.Label}";
            sheet.Range("A1:AE1").Merge();
            sheet.Range("G2:I2").Merge().Value = "Məşğələ";
            sheet.Range("J2:L2").Merge().Value = "Laboratoriya";
            for (int i = 0; i < WorkloadForms.SixHeaders.Length; i++)
                sheet.Cell(3, i + 1).Value = WorkloadForms.SixHeaders[i];
            sheet.Cell(3, 32).Value = "Mənbə";
            sheet.Cell(3, 33).Value = "Patok";
            int line = 4;
            foreach (var row in rows)
            {
                for (int i = 0; i < 30; i++)
                {
                    var value = row.Cells[i];
                    if (i == 3) sheet.Cell(line, i + 1).Value = (double)WorkloadForms.Number(value);
                    else if (i < 5) sheet.Cell(line, i + 1).Value = value;
                    else if (!string.IsNullOrWhiteSpace(value))
                        sheet.Cell(line, i + 1).Value = (double)WorkloadForms.Number(value);
                }
                sheet.Cell(line, 9).FormulaA1 = $"G{line}";
                sheet.Cell(line, 12).FormulaA1 = $"J{line}";
                if (state is { Review: false } && sourceRows!.TryGetValue(row.Id, out var source) && WorkloadForms.Number(source.Cells[17]) > 0)
                    sheet.Cell(line, 25).FormulaA1 = $"D{line}/3";
                sheet.Cell(line, 31).FormulaA1 = $"F{line}+I{line}+L{line}+SUM(M{line}:AD{line})";
                sheet.Cell(line, 32).Value = row.Source;
                sheet.Cell(line, 33).Value = row.Lecture ?? "";
                line++;
            }
            sheet.Cell(line, 2).Value = rows.Count == 0 ? "Hazırlanmayıb" : "Cəmi";
            if (rows.Count > 0)
                foreach (var i in WorkloadForms.HourColumns.Append(30))
                {
                    var col = XLHelper.GetColumnLetterFromNumber(i + 1);
                    sheet.Cell(line, i + 1).FormulaA1 = $"SUM({col}4:{col}{line - 1})";
                }
            sheet.Range("A1:AG3").Style.Font.Bold = true;
            sheet.Columns(1, 33).Width = 17;
            sheet.Column(2).Width = 43;
            sheet.Column(32).Width = 32;
            sheet.Row(3).Style.Alignment.WrapText = true;
            sheet.Row(3).Height = 54;
            sheet.SheetView.Freeze(3, 3);
            totals.Add((period.Sheet, line, state, period.Label));
        }

        var summary = book.AddWorksheet("F6_Ümumi");
        string[] headers = ["Dövr", "Vəziyyət", "Ümumi yük", "Auditoriya yükü", "Auditoriyadan kənar yük", "Bölüşdürülən yük", "Saat hesabı fondu"];
        for (int i = 0; i < headers.Length; i++) summary.Cell(1, i + 1).Value = headers[i];
        for (int i = 0; i < totals.Count; i++)
        {
            var (sheet, row, state, label) = totals[i];
            var n = i + 2;
            summary.Cell(n, 1).Value = label;
            summary.Cell(n, 2).Value = state is not { Converted: true } ? "Hazırlanmayıb"
                : state.Review ? "Yenidən yoxlanmalıdır" : state.SixChecked ? "Yoxlanılıb" : "Qaralama";
            if (state is not { Converted: true }) continue;
            string Ref(string column) => $"'{sheet}'!{column}{row}";
            summary.Cell(n, 3).FormulaA1 = Ref("AE");
            summary.Cell(n, 4).FormulaA1 = $"{Ref("F")}+{Ref("I")}+{Ref("L")}";
            summary.Cell(n, 5).FormulaA1 = $"C{n}-D{n}";
            summary.Cell(n, 6).FormulaA1 = $"D{n}+{Ref("N")}+{Ref("O")}+{Ref("W")}+{Ref("X")}+{Ref("Y")}";
            if (state.Fund.HasValue) summary.Cell(n, 7).Value = (double)state.Fund.Value;
        }
        summary.Cell(6, 1).Value = "İllik cəm";
        summary.Cell(6, 2).Value = totals.All(p => p.State is { SixChecked: true, Review: false }) ? "Yoxlanılıb" : "Dövrlərin yoxlanması gözlənilir";
        foreach (var column in "CDEFG")
            summary.Cell($"{column}6").FormulaA1 = $"IF(COUNT({column}2:{column}5)=4,SUM({column}2:{column}5),\"\")";
        summary.Row(1).Style.Font.Bold = true;
        summary.Row(6).Style.Font.Bold = true;
        summary.ColumnsUsed().AdjustToContents();
        summary.SheetView.FreezeRows(1);
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }
}
