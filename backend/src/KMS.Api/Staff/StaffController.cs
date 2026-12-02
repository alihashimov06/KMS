using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json.Serialization;
using KMS.Infrastructure.Identity;
using KMS.Domain.Teachers;
using KMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KMS.Api.Staff;

public sealed record StaffMember(Guid Id, string Kind, string Name, string Email, string Role, string Position,
    DateOnly? BirthDate, DateOnly? EmploymentStart);
public sealed record StaffEdit([MaxLength(300)] string? Name, DateOnly? BirthDate, DateOnly? EmploymentStart);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class NewStaff
{
    [Required, MaxLength(100)] public required string FirstName { get; init; }
    [Required, MaxLength(100)] public required string LastName { get; init; }
    [Required, EmailAddress, MaxLength(256)] public required string Email { get; init; }
    [Required, RegularExpression("^(Teacher|DepartmentSecretary)$")] public required string Role { get; init; }
}

[ApiController, Authorize(Roles = "DepartmentHead"), Route("api/v1/staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StaffController(KmsDbContext db, AccountAdministration accounts) : ControllerBase
{
    private Task<Guid?> Department(CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return db.Users.Where(u => u.Id == actor).Select(u => u.DepartmentId).SingleAsync(ct);
    }

    [HttpPost]
    public async Task<IActionResult> Add(NewStaff input, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await accounts.AddStaff(actor, input.FirstName.Trim(), input.LastName.Trim(),
            input.Email.Trim(), input.Role, ct);
        return result.Result switch
        {
            AccountResult.Saved => StatusCode(201, new { accountId = result.Id }),
            AccountResult.Missing => NotFound(),
            AccountResult.Conflict => Conflict(),
            _ => BadRequest()
        };
    }

    [HttpGet]
    public async Task<List<StaffMember>> Get(CancellationToken ct)
    {
        var department = await Department(ct);
        if (department == null) return [];
        var profiles = db.Set<Teacher>().Where(t => t.DepartmentId == department);
        var members = await profiles.Select(t => new StaffMember(t.Id, "profile", (t.FirstName + " " + t.LastName).Trim(), t.Email,
            "Teacher", t.Position, t.BirthDate, t.EmploymentStart)).ToListAsync(ct);
        var accounts = await (from u in db.Users
            join ur in db.UserRoles on u.Id equals ur.UserId
            join r in db.Roles on ur.RoleId equals r.Id
            where u.DepartmentId == department
            select new { u.Id, u.StaffName, u.Email, Role = r.Name, u.BirthDate, u.EmploymentStart }).ToListAsync(ct);
        var linked = await profiles.Where(t => t.ApplicationUserId.HasValue)
            .Select(t => new { t.Id, UserId = t.ApplicationUserId!.Value }).ToDictionaryAsync(t => t.UserId, t => t.Id, ct);
        foreach (var a in accounts)
        {
            if (linked.TryGetValue(a.Id, out var profileId))
            {
                var index = members.FindIndex(m => m.Id == profileId);
                members[index] = members[index] with { Role = a.Role! };
            }
            else members.Add(new(a.Id, "account", a.StaffName ?? "", a.Email ?? "", a.Role!, "", a.BirthDate, a.EmploymentStart));
        }
        return members.OrderBy(m => string.IsNullOrEmpty(m.Name) ? m.Email : m.Name).ToList();
    }

    [HttpPut("{kind}/{id:guid}")]
    public async Task<IActionResult> Update(string kind, Guid id, StaffEdit edit, CancellationToken ct)
    {
        var department = await Department(ct);
        if (department == null) return NotFound();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(4));
        if (edit.BirthDate > today || edit.EmploymentStart > today || edit.BirthDate >= edit.EmploymentStart) return BadRequest();
        if (kind == "profile")
        {
            var teacher = await db.Set<Teacher>().SingleOrDefaultAsync(t => t.DepartmentId == department && t.Id == id, ct);
            if (teacher == null) return NotFound();
            teacher.BirthDate = edit.BirthDate;
            teacher.EmploymentStart = edit.EmploymentStart;
        }
        else if (kind == "account")
        {
            var user = await db.Users.SingleOrDefaultAsync(u => u.DepartmentId == department && u.Id == id, ct);
            if (user == null) return NotFound();
            user.StaffName = edit.Name?.Trim();
            user.BirthDate = edit.BirthDate;
            user.EmploymentStart = edit.EmploymentStart;
        }
        else return NotFound();
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
