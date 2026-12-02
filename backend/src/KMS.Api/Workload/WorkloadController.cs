using System.Security.Claims;
using System.Text.Json;
using ClosedXML.Excel;
using KMS.Domain.Academic;
using KMS.Domain.Organization;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Organization;
using KMS.Infrastructure.Persistence;
using KMS.Infrastructure.Workload;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KMS.Api.Workload;

public sealed record WorkloadCommand(int Version, string Action, List<FormRow>? Rows, Guid? FileId,
    int? RestoreVersion, List<Allocation>? Assignments, decimal? Fund);
public sealed record RevisionSummary(int Version, string Operation, string Actor, DateTimeOffset At,
    decimal Hours, decimal AssignedHours, bool Review);

[ApiController, Authorize(Roles = "DepartmentHead"), Route("api/v1/workload/{year:guid}/{term}/{level}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WorkloadController(KmsDbContext db, OrganizationDirectory directory, IConfiguration config, TimeProvider clock) : ControllerBase
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    async Task<(Guid Department, AcademicYear Year)?> Scope(Guid year, string term, string level, CancellationToken ct)
    {
        if (term is not ("autumn" or "spring") || level is not ("b" or "m")) return null;
        var department = await directory.Departments(Actor, false).SingleOrDefaultAsync(ct);
        var universities = directory.Universities(Actor, false).Select(u => u.Id);
        var y = await db.Set<AcademicYear>().SingleOrDefaultAsync(y => y.Id == year && universities.Contains(y.UniversityId), ct);
        return department is null || y is null ? null : (department.Id, y);
    }
    IQueryable<WorkloadEdition> Editions(Guid department, Guid year, string term, string level) =>
        db.Set<WorkloadEdition>().AsNoTracking().Where(v => v.DepartmentId == department && v.YearId == year && v.Term == term && v.Level == level).OrderByDescending(v => v.Version);
    bool Closed(AcademicYear y) => y.IsReadOnly(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById("Asia/Baku")).DateTime));
    static WorkloadState State(WorkloadEdition? edition) => edition is null ? WorkloadState.Empty : JsonSerializer.Deserialize<WorkloadState>(edition.Payload, Json)!;
    IConfigurationSection Rules(Guid department, Guid year, string term, string level) =>
        config.GetSection($"Workload:Rules:{department}:{year}:{term}:{level}");
    [HttpGet("rules")]
    public async Task<IActionResult> GetRules(Guid year, string term, string level, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        var rules = Rules(s.Department, year, term, level);
        return Ok(new
        {
            partialColumns = rules.GetSection("PartialColumns").Get<int[]>() ?? [],
            targets = rules.GetSection("TeacherTargets").Get<Dictionary<string, decimal>>() ?? [],
            warningHours = rules.GetSection("WarningHours").Get<Dictionary<string, decimal>>() ?? []
        });
    }
    [HttpGet]
    public async Task<IActionResult> Get(Guid year, string term, string level, int? version, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        var q = Editions(s.Department, year, term, level);
        var e = await q.FirstOrDefaultAsync(x => version == null || x.Version == version, ct);
        if (version.HasValue && e is null) return NotFound();
        var history = await db.Database.SqlQuery<RevisionSummary>($"""
            SELECT e.Version, e.Operation, e.Actor, e.[At], e.Hours,
                   COALESCE((SELECT SUM(a.Hours) FROM OPENJSON(e.Payload, '$.assignments')
                             WITH (Hours decimal(20,6) '$.hours') a), 0) AS AssignedHours,
                   CAST(CASE WHEN JSON_VALUE(e.Payload, '$.review') = 'true' THEN 1 ELSE 0 END AS bit) AS Review
            FROM WorkloadEdition e
            WHERE e.DepartmentId = {s.Department} AND e.YearId = {year} AND e.Term = {term} AND e.Level = {level}
            """).OrderByDescending(v => v.Version).ToListAsync(ct);
        return Ok(new { version = e?.Version ?? 0, state = State(e), history });
    }
    [HttpPost("import"), RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> Import(Guid year, string term, string level, IFormFile file, int? version, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        if (Closed(s.Year)) return Conflict("Tədris ili bağlıdır.");
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (file.Length is <= 0 or > 10_000_000 || ext is not (".doc" or ".docx")) return BadRequest("10 MB-a qədər DOC və ya DOCX seçin.");
        using var buffer = new MemoryStream(); await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        try
        {
            var rows = await AssignmentDocument.Read(bytes, ext == ".doc", term, DocConverter(), ct);
            var item = new WorkloadFile { Id = Guid.NewGuid(), DepartmentId = s.Department, Name = Path.GetFileName(file.FileName), Content = bytes };
            var info = new ImportFile(item.Id, item.Name, bytes.Length);
            if (version is null) return Ok(new { rows, file = info });
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            var y = await db.Set<AcademicYear>().AsNoTracking().SingleAsync(y => y.Id == year, ct);
            if (Closed(y)) return Conflict("Tədris ili bağlanıb.");
            var latest = await Editions(s.Department, year, term, level).FirstOrDefaultAsync(ct);
            if ((latest?.Version ?? 0) != version) return Conflict("Versiya dəyişib. Son versiyanı açın.");
            var previous = State(latest);
            var state = previous with { Rows = rows, File = info, Checked = false, SixChecked = false, Review = previous.Converted };
            db.Add(item);
            var edition = Record(s.Department, year, term, level, version.Value + 1, "import", state);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            return Ok(new { version = edition.Version, state });
        }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
        catch (System.Xml.XmlException) { return BadRequest("Word sənədinin XML quruluşu pozulub."); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 or 1205 }) { return Conflict("Versiya dəyişib. Son versiyanı açın."); }
    }
    string? DocConverter() => config["Workload:DocConverter"] ??
        (OperatingSystem.IsWindows() && HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft Office", "root", "Office16", "wordconv.exe") : null);
    [HttpGet("source/{id:guid}/rows")]
    public async Task<IActionResult> Preview(Guid year, string term, string level, Guid id, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        var f = await db.Set<WorkloadFile>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.DepartmentId == s.Department, ct);
        if (f is null) return NotFound();
        try { return Ok(await AssignmentDocument.Read(f.Content, Path.GetExtension(f.Name).Equals(".doc", StringComparison.OrdinalIgnoreCase), term, DocConverter(), ct)); }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
    }
    [HttpGet("source/{id:guid}")]
    public async Task<IActionResult> Source(Guid year, string term, string level, Guid id, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        var f = await db.Set<WorkloadFile>().AsNoTracking().SingleOrDefaultAsync(f => f.Id == id && f.DepartmentId == s.Department, ct);
        return f is null ? NotFound() : File(f.Content, "application/octet-stream", f.Name);
    }
    [HttpPost, RequestSizeLimit(12_000_000)]
    public async Task<IActionResult> Update(Guid year, string term, string level, WorkloadCommand command, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await Scope(year, term, level, ct) is not { } scope) return NotFound();
        if (Closed(scope.Year)) return Conflict("Tədris ili bağlıdır.");
        var versions = Editions(scope.Department, year, term, level);
        var latest = await versions.FirstOrDefaultAsync(ct);
        if ((latest?.Version ?? 0) != command.Version) return Conflict("Başqa istifadəçi dəyişiklik edib. Son versiyanı yenidən açın.");
        var s = State(latest);
        try
        {
            switch (command.Action)
            {
                case "edit":
                    var rows = command.Rows ?? throw new InvalidDataException("Sətirlər təqdim edilməyib.");
                    WorkloadForms.Shape(rows, 20);
                    ImportFile? info = null;
                    if (command.FileId.HasValue)
                    {
                        info = await db.Set<WorkloadFile>().Where(f => f.DepartmentId == scope.Department && f.Id == command.FileId)
                            .Select(f => new ImportFile(f.Id, f.Name, f.Content.Length)).SingleOrDefaultAsync(ct);
                        if (info is null) return NotFound();
                    }
                    s = s with { Rows = rows, File = info, Checked = false, Review = s.Converted, SixChecked = false };
                    break;
                case "validate2":
                    WorkloadForms.Validate(s.Rows); s = s with { Checked = true }; break;
                case "convert":
                    if (!s.Checked) return Conflict("Əvvəl Forma 2 məlumatlarını yoxlayın.");
                    s = s with { Six = WorkloadForms.ConvertRows(s.Rows), Converted = true, Review = false, SixChecked = false, Assignments = [], Fund = null }; break;
                case "edit6":
                    if (!s.Converted || s.Review) return Conflict("Forma 6 yenidən hazırlanmalıdır.");
                    var updated = command.Rows ?? throw new InvalidDataException("Forma 6 sətirləri tələb olunur.");
                    WorkloadForms.Shape(updated, 31);
                    if (!updated.Select(r => r.Id).SequenceEqual(s.Six.Select(r => r.Id))) return BadRequest("Mənbə sətirləri uyğun gəlmir.");
                    for (int i = 0; i < updated.Count; i++)
                    {
                        var cells = updated[i].Cells; var old = s.Six[i];
                        if (!cells.Take(6).SequenceEqual(old.Cells.Take(6)) || old.Source != updated[i].Source || old.Lecture != updated[i].Lecture)
                            return BadRequest("Mənbə sahələrini Forma 2-də dəyişin.");
                        for (int j = 6; j < 30; j++) WorkloadForms.Number(cells[j]);
                        // The supplied workbook has I=G and L=J, without subgroup multipliers.
                        cells[8] = cells[6];
                        cells[11] = cells[9];
                        cells[24] = old.Cells[24];
                        WorkloadForms.Recalculate(cells);
                    }
                    if (command.Fund < 0 || command.Fund > updated.Sum(r => WorkloadForms.Number(r.Cells[30]))) return BadRequest("Saat hesabı fondu ümumi yük həddində olmalıdır.");
                    s = s with { Six = updated, SixChecked = false, Assignments = [], Fund = command.Fund }; break;
                case "validate6":
                    if (s.Review || !s.Converted) return Conflict("Əvvəl cari Forma 2-dən Forma 6 yaradın.");
                    for (int i = 0; i < s.Rows.Count; i++)
                    {
                        var p = s.Rows[i].Cells; var f = s.Six[i].Cells;
                        if (WorkloadForms.Number(p[8]) > 0 && WorkloadForms.Number(f[13]) + WorkloadForms.Number(f[14]) == 0 ||
                           WorkloadForms.Number(p[9]) > 0 && WorkloadForms.Number(f[16]) == 0 ||
                           WorkloadForms.Number(p[4]) > 0 && WorkloadForms.Number(f[30]) == 0)
                            return BadRequest(s.Rows[i].Source + " · Əlavə yükün kateqoriyasını və saatlarını dəqiqləşdirin.");
                    }
                    s = s with { SixChecked = true }; break;
                case "trial":
                    if (!s.SixChecked || s.Review) return Conflict("Cari Forma 6 yoxlanmalıdır.");
                    var trial = command.Assignments ?? [];
                    var teachers = await db.Set<Teacher>().Where(t => t.DepartmentId == scope.Department && t.EmploymentStatus == "Active").Select(t => t.Id).ToListAsync(ct);
                    var six = s.Six.ToDictionary(r => r.Id);
                    var partial = Rules(scope.Department, year, term, level).GetSection("PartialColumns").Get<int[]>() ?? [];
                    if (trial.Count > 30000 || trial.Any(a => a is null || !teachers.Contains(a.TeacherId) || !six.ContainsKey(a.RowId) ||
                        !WorkloadForms.DistributableColumns.Contains(a.Column) || a.Hours <= 0 || a.Hours > WorkloadForms.Number(six[a.RowId].Cells[a.Column])) ||
                        trial.GroupBy(a => (a.RowId, a.Column, a.TeacherId)).Any(g => g.Count() > 1)) return BadRequest("Təyinatda təkrar, yanlış müəllim və ya saat var.");
                    foreach (var g in trial.GroupBy(a => (a.RowId, a.Column)))
                    {
                        var available = WorkloadForms.Number(six[g.Key.RowId].Cells[g.Key.Column]);
                        if (g.Sum(a => a.Hours) > available || (!partial.Contains(g.Key.Column) && (g.Count() != 1 || g.Sum(a => a.Hours) != available)))
                            return BadRequest("Seçilmiş saat bölgüsü bu dərs növü üçün icazəli deyil.");
                    }
                    s = s with { Assignments = trial }; break;
                case "restore":
                    var previous = await versions.FirstOrDefaultAsync(v => v.Version == command.RestoreVersion, ct);
                    if (previous is null) return NotFound();
                    s = State(previous); s = s with { Checked = false, SixChecked = false, Review = s.Converted }; break;
                default: return BadRequest("Əməliyyat dəstəklənmir.");
            }
            var e = Record(scope.Department, year, term, level, command.Version + 1, command.Action, s);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            return Ok(new { version = e.Version, state = s });
        }
        catch (InvalidDataException e) { return BadRequest(e.Message); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 or 1205 }) { return Conflict("Versiya artıq dəyişib. Məlumatları yeniləyin."); }
    }
    WorkloadEdition Record(Guid department, Guid year, string term, string level, int version, string operation, WorkloadState state)
    {
        var edition = new WorkloadEdition
        {
            DepartmentId = department,
            YearId = year,
            Term = term,
            Level = level,
            Version = version,
            Operation = operation,
            Actor = User.Identity!.Name!,
            At = clock.GetUtcNow(),
            Hours = state.Six.Sum(r => WorkloadForms.Number(r.Cells[30])),
            Payload = JsonSerializer.Serialize(state, Json)
        };
        db.Add(edition); return edition;
    }
    [HttpGet("export/{form}")]
    public async Task<IActionResult> Export(Guid year, string term, string level, string form, int? version, CancellationToken ct)
    {
        if (await Scope(year, term, level, ct) is not { } s) return NotFound();
        if (form == "annual")
        {
            var editions = db.Set<WorkloadEdition>().AsNoTracking().Where(x => x.DepartmentId == s.Department && x.YearId == year);
            var latest = await editions.Where(x => !editions.Any(next => next.Term == x.Term && next.Level == x.Level && next.Version > x.Version)).ToListAsync(ct);
            var states = latest.ToDictionary(x => (x.Term, x.Level), State);
            if (!states.Values.Any(v => v.Converted)) return Conflict("İllik ixrac üçün ən azı bir Forma 6 hazırlanmalıdır.");
            return File(AnnualWorkloadWorkbook.Create(s.Year.Name, states), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"KMS-Forma6-{year}.xlsx");
        }
        var e = await Editions(s.Department, year, term, level).FirstOrDefaultAsync(x => version == null || x.Version == version, ct);
        if (e is null) return NotFound();
        var state = State(e);
        using var book = new XLWorkbook();
        if (form is "2" or "6")
        {
            if (form == "6" && !state.Converted) return Conflict("Forma 6 hazırlanmayıb.");
            var sheet = book.AddWorksheet("Forma " + form);
            var head = form == "2" ? WorkloadForms.TwoHeaders : WorkloadForms.SixHeaders;
            var rows = form == "2" ? state.Rows : state.Six;
            for (int c = 0; c < head.Length; c++) sheet.Cell(1, c + 1).Value = head[c];
            for (int r = 0; r < rows.Count; r++) for (int c = 0; c < head.Length; c++)
            {
                var value = rows[r].Cells[c];
                if (form == "6" && c >= 5 && decimal.TryParse(value.Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var n)) sheet.Cell(r + 2, c + 1).Value = (double)n;
                else sheet.Cell(r + 2, c + 1).Value = value;
            }
            sheet.Cell(1, head.Length + 1).Value = "Mənbə"; sheet.Cell(1, head.Length + 2).Value = "Patok";
            for (int r = 0; r < rows.Count; r++) { sheet.Cell(r + 2, head.Length + 1).Value = rows[r].Source; sheet.Cell(r + 2, head.Length + 2).Value = rows[r].Lecture ?? ""; }
        }
        else if (form == "allocation")
        {
            var sheet = book.AddWorksheet("Sınaq bölgüsü");
            var labels = new[] { "Müəllim", "Fənn", "Qrup", "Dərsin növü", "Saat" }; for (int c = 0; c < labels.Length; c++) sheet.Cell(1, c + 1).Value = labels[c];
            var teachers = await db.Set<Teacher>().Where(t => t.DepartmentId == s.Department).ToDictionaryAsync(t => t.Id, t => t.FirstName + " " + t.LastName, ct);
            var six = state.Six.ToDictionary(r => r.Id); int line = 2;
            foreach (var a in state.Assignments) { var r = six[a.RowId]; sheet.Cell(line, 1).Value = teachers.GetValueOrDefault(a.TeacherId, "—"); sheet.Cell(line, 2).Value = r.Cells[1]; sheet.Cell(line, 3).Value = r.Cells[2]; sheet.Cell(line, 4).Value = WorkloadForms.SixHeaders[a.Column]; sheet.Cell(line++, 5).Value = (double)a.Hours; }
        }
        else return NotFound();
        var ws = book.Worksheets.First(); ws.Row(1).Style.Font.Bold = true; ws.SheetView.FreezeRows(1); ws.ColumnsUsed().AdjustToContents(1, Math.Min(100, ws.LastRowUsed()!.RowNumber()));
        using var output = new MemoryStream(); book.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"KMS-{form}-{term}-v{e.Version}.xlsx");
    }
}
