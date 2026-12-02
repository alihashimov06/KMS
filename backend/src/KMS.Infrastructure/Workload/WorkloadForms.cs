using System.Globalization;

namespace KMS.Infrastructure.Workload;

public sealed record FormRow(Guid Id, string[] Cells, string Source, string? Lecture);
public sealed record ImportFile(Guid Id, string Name, int Size);
public sealed record Allocation(Guid RowId, int Column, Guid TeacherId, decimal Hours);
public sealed record WorkloadState(List<FormRow> Rows, List<FormRow> Six, ImportFile? File,
    bool Checked, bool Converted, bool Review, bool SixChecked, List<Allocation> Assignments, decimal? Fund = null)
{
    public static WorkloadState Empty => new([], [], null, false, false, false, false, []);
}
public static class WorkloadForms
{
    public static readonly string[] TwoHeaders = ["Qrup", "Tədris dili", "Tələbələrin sayı", "Fənnin adı", "Cəmi", "Mühazirə", "Məşğələ", "Laboratoriya", "Kurs işi / kurs layihəsi", "Diplom layihəsi", "Həftələrin sayı", "Başlanğıc tarixi", "Bitmə tarixi", "Sessiyanın başlanğıcı", "Sessiyanın sonu", "Həftəlik saat sayı", "Məsləhət", "İmtahan", "İmtahan suallarının hazırlanması", "Kursun tamamlanma vəziyyəti"];
    public static readonly string[] SixHeaders = ["Sıra", "Fənnin adı", "Qrupun nömrəsi", "Tələbələrin sayı", "Birləşmələrin işarəsi", "Mühazirə", "Məşğələ · plan", "Məşğələ · yarımqruplar", "Məşğələ · cəmi", "Laboratoriya · plan", "Laboratoriya · yarımqruplar", "Laboratoriya · cəmi", "Seminar", "Kurs işi", "Kurs layihəsi", "Təcrübəyə rəhbərlik", "Buraxılış işinə rəhbərlik", "Buraxılış işinə rəy", "Magistr dissertasiyasına rəhbərlik", "Magistr dissertasiyasına məsləhət", "Magistr proqramına rəhbərlik", "Referat", "Məqbul", "Məsləhət", "İmtahan", "DAK", "Kafedraya rəhbərlik", "Doktorantura", "Magistr dissertasiyasına rəy", "Digər dərs yükü", "Cəmi"];
    public static readonly int[] HourColumns = [5, 8, 11, .. Enumerable.Range(12, 18)];
    public static readonly int[] DistributableColumns = [5, 8, 11, 13, 14, 22, 23, 24];
    static readonly int[] PlanNumbers = [2, 4, 5, 6, 7, 8, 9, 10, 15, 16, 17, 18];
    public static decimal Number(string value)
    {
        var clean = value.Trim().Replace(',', '.');
        if (clean is "" or "-" or "–" or "—") return 0;
        if (!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
            || number > 1000000) throw new InvalidDataException("Saat və say sahəsinə müsbət ədəd və ya sıfır daxil edin.");
        return number;
    }
    public static void Shape(List<FormRow> rows, int width)
    {
        if (rows.Count > 5000 || rows.Any(r => r is null || r.Id == Guid.Empty || r.Cells?.Length != width ||
            r.Source is null || r.Source.Length > 300 || r.Lecture?.Length > 150 || r.Cells.Any(c => c is null || c.Length > 2000)) ||
            rows.Select(r => r.Id).Distinct().Count() != rows.Count)
            throw new InvalidDataException("Sətir sayı, identifikator və ya xana quruluşu düzgün deyil.");
    }
    public static void Validate(List<FormRow> rows)
    {
        Shape(rows, 20);
        if (rows.Count == 0) throw new InvalidDataException("Ən azı bir fənn sətri daxil edin.");
        foreach (var row in rows)
        {
            var c = row.Cells;
            if (new[] { 0, 1, 2, 3, 4 }.Any(i => string.IsNullOrWhiteSpace(c[i])))
                throw new InvalidDataException(row.Source + " · Qrup, dil, tələbə sayı, fənn və plan cəmi tələb olunur.");
            try { foreach (var i in PlanNumbers) Number(c[i]); }
            catch (InvalidDataException e) { throw new InvalidDataException(row.Source + " · " + e.Message); }
            if (Number(c[2]) != decimal.Truncate(Number(c[2]))) throw new InvalidDataException(row.Source + " · Tələbə sayı tam olmalıdır.");
        }
        foreach (var g in rows.Where(r => !string.IsNullOrWhiteSpace(r.Lecture)).GroupBy(r => r.Lecture))
            if (g.Select(r => Number(r.Cells[5])).Distinct().Count() > 1)
                throw new InvalidDataException(g.First().Source + " · Patokun mühazirə saatları uyğun gəlmir.");
    }
    public static List<FormRow> ConvertRows(List<FormRow> rows)
    {
        Validate(rows);
        var seen = new HashSet<string>();
        return rows.Select((r, index) =>
        {
            var p = r.Cells;
            var s = Enumerable.Repeat("", 31).ToArray();
            s[0] = (index + 1).ToString(); s[1] = p[3]; s[2] = p[0]; s[3] = p[2]; s[4] = r.Lecture ?? "";
            s[5] = r.Lecture is null || seen.Add(r.Lecture) ? p[5] : "";
            s[6] = p[6]; s[8] = p[6]; s[9] = p[7]; s[11] = p[7];
            s[23] = p[16];
            // Populated exam rows in the official workbook use column D / 3.
            s[24] = Number(p[17]) > 0 ? (Number(p[2]) / 3m).ToString(CultureInfo.InvariantCulture) : p[17];
            s[29] = p[18];
            Recalculate(s);
            return new FormRow(r.Id, s, r.Source, r.Lecture);
        }).ToList();
    }
    public static void Recalculate(string[] cells) =>
        cells[30] = HourColumns.Sum(i => Number(cells[i])).ToString(CultureInfo.InvariantCulture);
}
