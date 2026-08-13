using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Organization;

/// <summary>
/// Departments, positions and work schedules. Read is open to the back office because
/// every employee screen needs them for its dropdowns; writes are Admin or HR.
///
/// Nothing here is ever hard-deleted — a department is stamped on historical payslips,
/// so it is deactivated instead and simply stops appearing in pickers.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = AppRoles.BackOffice)]
public class OrganizationController : ControllerBase
{
    private readonly PayrollDbContext _db;

    public OrganizationController(PayrollDbContext db)
    {
        _db = db;
    }

    // ---- Departments -----------------------------------------------------

    [HttpGet("departments")]
    public async Task<ActionResult<IReadOnlyCollection<DepartmentDto>>> ListDepartments(
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var query = _db.Departments.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(d => d.IsActive);
        }

        var items = await query
            .OrderBy(d => d.Code)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                Description = d.Description,
                CostCenter = d.CostCenter,
                IsActive = d.IsActive,
                EmployeeCount = d.Employees.Count(e => e.SeparationDate == null)
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("departments")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment(
        DepartmentWriteRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _db.Departments.AnyAsync(d => d.Code == code, ct))
        {
            ModelState.AddModelError("code", "A department already uses this code.");
            return ValidationProblem(ModelState);
        }

        var department = new Department
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = Trim(request.Description),
            CostCenter = Trim(request.CostCenter),
            IsActive = request.IsActive
        };

        _db.Departments.Add(department);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ListDepartments), null, Map(department, 0));
    }

    [HttpPut("departments/{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<DepartmentDto>> UpdateDepartment(
        Guid id, DepartmentWriteRequest request, CancellationToken ct)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

        if (department is null)
        {
            return NotFound();
        }

        var code = request.Code.Trim().ToUpperInvariant();

        if (await _db.Departments.AnyAsync(d => d.Code == code && d.Id != id, ct))
        {
            ModelState.AddModelError("code", "A department already uses this code.");
            return ValidationProblem(ModelState);
        }

        department.Code = code;
        department.Name = request.Name.Trim();
        department.Description = Trim(request.Description);
        department.CostCenter = Trim(request.CostCenter);
        department.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        var headcount = await _db.Employees
            .CountAsync(e => e.DepartmentId == id && e.SeparationDate == null, ct);

        return Ok(Map(department, headcount));
    }

    [HttpDelete("departments/{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> DeactivateDepartment(Guid id, CancellationToken ct)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

        if (department is null)
        {
            return NotFound();
        }

        var assigned = await _db.Employees
            .CountAsync(e => e.DepartmentId == id && e.SeparationDate == null, ct);

        if (assigned > 0)
        {
            return Problem(
                detail: $"{assigned} active employee(s) are still in this department. " +
                        "Move them first.",
                statusCode: StatusCodes.Status409Conflict);
        }

        department.IsActive = false;
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // ---- Positions -------------------------------------------------------

    [HttpGet("positions")]
    public async Task<ActionResult<IReadOnlyCollection<PositionDto>>> ListPositions(
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var query = _db.Positions.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        var items = await query
            .OrderBy(p => p.Title)
            .Select(p => new PositionDto
            {
                Id = p.Id,
                Code = p.Code,
                Title = p.Title,
                Description = p.Description,
                MinimumRate = p.MinimumRate,
                MaximumRate = p.MaximumRate,
                IsManagerial = p.IsManagerial,
                IsActive = p.IsActive,
                EmployeeCount = p.Employees.Count(e => e.SeparationDate == null)
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("positions")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<PositionDto>> CreatePosition(
        PositionWriteRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _db.Positions.AnyAsync(p => p.Code == code, ct))
        {
            ModelState.AddModelError("code", "A position already uses this code.");
            return ValidationProblem(ModelState);
        }

        var position = new Position
        {
            Code = code,
            Title = request.Title.Trim(),
            Description = Trim(request.Description),
            MinimumRate = request.MinimumRate,
            MaximumRate = request.MaximumRate,
            IsManagerial = request.IsManagerial,
            IsActive = request.IsActive
        };

        _db.Positions.Add(position);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ListPositions), null, Map(position, 0));
    }

    [HttpPut("positions/{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<PositionDto>> UpdatePosition(
        Guid id, PositionWriteRequest request, CancellationToken ct)
    {
        var position = await _db.Positions.FirstOrDefaultAsync(p => p.Id == id, ct);

        if (position is null)
        {
            return NotFound();
        }

        var code = request.Code.Trim().ToUpperInvariant();

        if (await _db.Positions.AnyAsync(p => p.Code == code && p.Id != id, ct))
        {
            ModelState.AddModelError("code", "A position already uses this code.");
            return ValidationProblem(ModelState);
        }

        position.Code = code;
        position.Title = request.Title.Trim();
        position.Description = Trim(request.Description);
        position.MinimumRate = request.MinimumRate;
        position.MaximumRate = request.MaximumRate;
        position.IsManagerial = request.IsManagerial;
        position.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);

        var headcount = await _db.Employees
            .CountAsync(e => e.PositionId == id && e.SeparationDate == null, ct);

        return Ok(Map(position, headcount));
    }

    [HttpDelete("positions/{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> DeactivatePosition(Guid id, CancellationToken ct)
    {
        var position = await _db.Positions.FirstOrDefaultAsync(p => p.Id == id, ct);

        if (position is null)
        {
            return NotFound();
        }

        var assigned = await _db.Employees
            .CountAsync(e => e.PositionId == id && e.SeparationDate == null, ct);

        if (assigned > 0)
        {
            return Problem(
                detail: $"{assigned} active employee(s) still hold this position. Reassign them first.",
                statusCode: StatusCodes.Status409Conflict);
        }

        position.IsActive = false;
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    // ---- Work schedules --------------------------------------------------

    [HttpGet("work-schedules")]
    public async Task<ActionResult<IReadOnlyCollection<WorkScheduleDto>>> ListWorkSchedules(
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var query = _db.WorkSchedules.AsNoTracking().Include(w => w.Days);

        var items = await query
            .Where(w => includeInactive || w.IsActive)
            .OrderBy(w => w.Name)
            .Select(w => new WorkScheduleDto
            {
                Id = w.Id,
                Name = w.Name,
                Description = w.Description,
                StandardHoursPerDay = w.StandardHoursPerDay,
                GracePeriodMinutes = w.GracePeriodMinutes,
                IsFlexible = w.IsFlexible,
                IsActive = w.IsActive,
                EmployeeCount = w.Employees.Count(e => e.SeparationDate == null),
                Days = w.Days
                    .OrderBy(d => d.DayOfWeek)
                    .Select(d => new WorkScheduleDayDto
                    {
                        DayOfWeek = d.DayOfWeek,
                        IsRestDay = d.IsRestDay,
                        StartTime = d.StartTime,
                        EndTime = d.EndTime,
                        BreakMinutes = d.BreakMinutes
                    })
                    .ToList()
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    // ---- helpers ---------------------------------------------------------

    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DepartmentDto Map(Department d, int headcount) => new()
    {
        Id = d.Id,
        Code = d.Code,
        Name = d.Name,
        Description = d.Description,
        CostCenter = d.CostCenter,
        IsActive = d.IsActive,
        EmployeeCount = headcount
    };

    private static PositionDto Map(Position p, int headcount) => new()
    {
        Id = p.Id,
        Code = p.Code,
        Title = p.Title,
        Description = p.Description,
        MinimumRate = p.MinimumRate,
        MaximumRate = p.MaximumRate,
        IsManagerial = p.IsManagerial,
        IsActive = p.IsActive,
        EmployeeCount = headcount
    };
}
