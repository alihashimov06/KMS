using ClosedXML.Excel;
using KMS.Infrastructure.Workload;
using Xunit;

namespace KMS.IntegrationTests;

public class WorkloadWorkbookTests
{
    [Fact]
    public void FractionalExamUsesTheReferenceFormula()
    {
        var row = new FormRow(Guid.NewGuid(), ["G1", "az", "31", "Fənn", "30", "30",
            "", "", "", "", "15", "", "", "", "", "", "", "1", "", ""], "Mənbə", null);
        var six = WorkloadForms.ConvertRows([row]);
        Assert.Equal(31m / 3m, WorkloadForms.Number(six[0].Cells[24]));
        var state = WorkloadState.Empty with { Rows = [row], Six = six, Converted = true };
        var periods = new Dictionary<(string, string), WorkloadState> { [("spring", "b")] = state };
        using var book = new XLWorkbook(new MemoryStream(AnnualWorkloadWorkbook.Create("2026/27", periods)));
        Assert.Equal("D4/3", book.Worksheet("F6_b_y").Cell("Y4").FormulaA1);
    }

    [Fact]
    public void AnnualBookCountsSharedLectureOnceAndLeavesUnreportedPeriodsBlank()
    {
        var rows = new[] { "6326a1", "6326a2" }.Select(group => new FormRow(Guid.NewGuid(),
            [group, "az", "30", "Kompüterin arxitekturası", "45", "30", "-", "15", "", "",
                "15", "", "", "", "", "3", "1", "10", "", ""], "Cədvəl 1", "T1-S7")).ToList();
        var state = WorkloadState.Empty with
        {
            Rows = rows,
            Six = WorkloadForms.ConvertRows(rows),
            Checked = true,
            Converted = true,
            SixChecked = true
        };
        var periods = new Dictionary<(string, string), WorkloadState> { [("spring", "b")] = state };
        using var workbook = new XLWorkbook(new MemoryStream(AnnualWorkloadWorkbook.Create("2026/27", periods)));
        Assert.Equal(new[] { "F6_b_p", "F6_b_y", "F6_m_p", "F6_m_y", "F6_Ümumi" }, workbook.Worksheets.Select(w => w.Name));
        var spring = workbook.Worksheet("F6_b_y");
        Assert.Equal(56, spring.Cell("AE4").GetDouble());
        Assert.Equal(26, spring.Cell("AE5").GetDouble());
        Assert.Equal(30, spring.Cell("F6").GetDouble());
        var summary = workbook.Worksheet("F6_Ümumi");
        Assert.Equal(82, summary.Cell("C3").GetDouble());
        Assert.Equal(60, summary.Cell("D3").GetDouble());
        Assert.Equal(22, summary.Cell("E3").GetDouble());
        Assert.Equal(82, summary.Cell("F3").GetDouble());
        Assert.True(summary.Cell("G3").IsEmpty());
        Assert.True(summary.Cell("C2").IsEmpty());
        Assert.Equal("", summary.Cell("C6").GetString());
    }
}
