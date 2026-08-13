using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Employees;

[ApiController]
[Route("api/v1/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly PayrollDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public EmployeesController(PayrollDbContext db, ICurrentUser currentUser, TimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.BackOffice)]
    public async Task<ActionResult<PagedResult<EmployeeListItem>>> List(
        [FromQuery] EmployeeQuery query, CancellationToken ct)
    {
        var employees = _db.Employees.AsNoTracking();

        if (!query.IncludeSeparated)
        {
            employees = employees.Where(e => e.SeparationDate == null);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();

            employees = employees.Where(e =>
                EF.Functions.Like(e.EmployeeNo, $"%{term}%")
                || EF.Functions.Like(e.FirstName, $"%{term}%")
                || EF.Functions.Like(e.LastName, $"%{term}%")
                || (e.MiddleName != null && EF.Functions.Like(e.MiddleName, $"%{term}%")));
        }

        if (query.DepartmentId is { } departmentId)
        {
            employees = employees.Where(e => e.DepartmentId == departmentId);
        }

        if (query.PositionId is { } positionId)
        {
            employees = employees.Where(e => e.PositionId == positionId);
        }

        if (query.EmploymentStatus is { } status)
        {
            employees = employees.Where(e => e.EmploymentStatus == status);
        }

        employees = Sort(employees, query.Sort);

        var loginEmployeeIds = _db.Users
            .Where(u => u.EmployeeId != null)
            .Select(u => u.EmployeeId!.Value);

        var projected = employees.Select(e => new EmployeeListItem
        {
            Id = e.Id,
            EmployeeNo = e.EmployeeNo,
            FullName = e.LastName + ", " + e.FirstName + (e.MiddleName == null ? "" : " " + e.MiddleName),
            DepartmentName = e.Department == null ? null : e.Department.Name,
            PositionTitle = e.Position == null ? null : e.Position.Title,
            EmploymentStatus = e.EmploymentStatus,
            PayType = e.PayType,
            BaseRate = e.BaseRate,
            HireDate = e.HireDate,
            SeparationDate = e.SeparationDate,
            IsActive = e.SeparationDate == null,
            HasLogin = loginEmployeeIds.Contains(e.Id)
        });

        return Ok(await projected.ToPagedResultAsync(query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployeeDetail>> Get(Guid id, CancellationToken ct)
    {
        // A self-service caller may read exactly one employee: their own. The check
        // uses the token's claim, never a value from the request.
        if (!_currentUser.CanAccessAllEmployees && _currentUser.EmployeeId != id)
        {
            return Forbid();
        }

        var employee = await _db.Employees
            .AsNoTracking()
            .Include(e => e.Department)
            .Include(e => e.Position)
            .Include(e => e.WorkSchedule)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
        {
            return NotFound();
        }

        var hasLogin = await _db.Users.AnyAsync(u => u.EmployeeId == id, ct);
        return Ok(ToDetail(employee, hasLogin));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<EmployeeDetail>> Create(EmployeeWriteRequest request, CancellationToken ct)
    {
        if (await ConflictingIdentifierAsync(request, employeeId: null, ct) is { } conflict)
        {
            return conflict;
        }

        var employee = new Employee { EmployeeNo = await NextEmployeeNoAsync(ct) };
        Apply(request, employee);

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        await _db.Entry(employee).Reference(e => e.Department).LoadAsync(ct);
        await _db.Entry(employee).Reference(e => e.Position).LoadAsync(ct);
        await _db.Entry(employee).Reference(e => e.WorkSchedule).LoadAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = employee.Id }, ToDetail(employee, hasLogin: false));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<EmployeeDetail>> Update(
        Guid id, EmployeeWriteRequest request, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Position)
            .Include(e => e.WorkSchedule)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
        {
            return NotFound();
        }

        if (await ConflictingIdentifierAsync(request, id, ct) is { } conflict)
        {
            return conflict;
        }

        Apply(request, employee);
        await _db.SaveChangesAsync(ct);

        var hasLogin = await _db.Users.AnyAsync(u => u.EmployeeId == id, ct);
        return Ok(ToDetail(employee, hasLogin));
    }

    [HttpPost("{id:guid}/separate")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Separate(Guid id, SeparateEmployeeRequest request, CancellationToken ct)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
        {
            return NotFound();
        }

        if (employee.SeparationDate is not null)
        {
            return Problem(
                detail: "This employee is already separated.",
                statusCode: StatusCodes.Status409Conflict);
        }

        if (request.SeparationDate < employee.HireDate)
        {
            return Problem(
                detail: "The separation date cannot precede the hire date.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        employee.SeparationDate = request.SeparationDate;
        employee.SeparationReason = request.Reason;

        // The login goes dormant with the employee; the records themselves stay put,
        // because payroll history and BIR 2316 must survive a departure.
        var login = await _db.Users.FirstOrDefaultAsync(u => u.EmployeeId == id, ct);

        if (login is not null)
        {
            login.IsActive = false;
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reinstate")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Reinstate(Guid id, CancellationToken ct)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);

        if (employee is null)
        {
            return NotFound();
        }

        employee.SeparationDate = null;
        employee.SeparationReason = null;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---- helpers ---------------------------------------------------------

    private static IQueryable<Employee> Sort(IQueryable<Employee> query, string? sort)
    {
        var descending = sort?.StartsWith('-') == true;
        var field = sort?.TrimStart('-').ToLowerInvariant();

        return (field, descending) switch
        {
            ("name", false) => query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName),
            ("name", true) => query.OrderByDescending(e => e.LastName).ThenByDescending(e => e.FirstName),
            ("hiredate", false) => query.OrderBy(e => e.HireDate),
            ("hiredate", true) => query.OrderByDescending(e => e.HireDate),
            ("baserate", false) => query.OrderBy(e => e.BaseRate),
            ("baserate", true) => query.OrderByDescending(e => e.BaseRate),
            ("employeeno", true) => query.OrderByDescending(e => e.EmployeeNo),
            _ => query.OrderBy(e => e.EmployeeNo)
        };
    }

    /// <summary>
    /// Government identifiers are unique per person nationally, so a duplicate almost
    /// always means the same employee was entered twice. Caught here with a readable
    /// message rather than surfacing as a unique-index violation.
    /// </summary>
    private async Task<ActionResult?> ConflictingIdentifierAsync(
        EmployeeWriteRequest request, Guid? employeeId, CancellationToken ct)
    {
        // Compared in the same digits-only form they are stored in.
        var checks = new (string Field, string? Value, string Label)[]
        {
            (nameof(request.Tin), Digits(request.Tin), "TIN"),
            (nameof(request.SssNumber), Digits(request.SssNumber), "SSS number")
        };

        foreach (var (field, value, label) in checks)
        {
            if (value is null)
            {
                continue;
            }

            var taken = field == nameof(request.Tin)
                ? await _db.Employees.AnyAsync(e => e.Tin == value && e.Id != employeeId, ct)
                : await _db.Employees.AnyAsync(e => e.SssNumber == value && e.Id != employeeId, ct);

            if (taken)
            {
                ModelState.AddModelError(
                    char.ToLowerInvariant(field[0]) + field[1..],
                    $"Another employee already has this {label}.");

                return ValidationProblem(ModelState);
            }
        }

        return null;
    }

    private async Task<string> NextEmployeeNoAsync(CancellationToken ct)
    {
        var last = await _db.Employees
            .Where(e => e.EmployeeNo.StartsWith("EMP-"))
            .OrderByDescending(e => e.EmployeeNo)
            .Select(e => e.EmployeeNo)
            .FirstOrDefaultAsync(ct);

        var next = 1;

        if (last is not null && int.TryParse(last[4..], out var parsed))
        {
            next = parsed + 1;
        }

        return $"EMP-{next:D4}";
    }

    private void Apply(EmployeeWriteRequest request, Employee employee)
    {
        employee.FirstName = request.FirstName.Trim();
        employee.MiddleName = Normalize(request.MiddleName);
        employee.LastName = request.LastName.Trim();
        employee.Suffix = Normalize(request.Suffix);

        employee.BirthDate = request.BirthDate;
        employee.Sex = request.Sex;
        employee.CivilStatus = request.CivilStatus;

        employee.Email = Normalize(request.Email);
        employee.MobileNumber = Normalize(request.MobileNumber);
        employee.AddressLine = Normalize(request.AddressLine);
        employee.City = Normalize(request.City);
        employee.Province = Normalize(request.Province);
        employee.PostalCode = Normalize(request.PostalCode);

        employee.HireDate = request.HireDate;
        employee.RegularizationDate = request.RegularizationDate;
        employee.EmploymentStatus = request.EmploymentStatus;

        employee.DepartmentId = request.DepartmentId;
        employee.PositionId = request.PositionId;
        employee.WorkScheduleId = request.WorkScheduleId;

        employee.PayType = request.PayType;
        employee.PayFrequency = request.PayFrequency;
        employee.BaseRate = request.BaseRate;

        employee.IsMinimumWageEarner = request.IsMinimumWageEarner;
        employee.IsExemptFromSss = request.IsExemptFromSss;
        employee.IsExemptFromPhilHealth = request.IsExemptFromPhilHealth;
        employee.IsExemptFromPagIbig = request.IsExemptFromPagIbig;

        // Digits only, so "123-456-789" and "123456789" are recognised as the same
        // TIN rather than slipping past the duplicate check as two different people.
        employee.Tin = Digits(request.Tin);
        employee.SssNumber = Digits(request.SssNumber);
        employee.PhilHealthNumber = Digits(request.PhilHealthNumber);
        employee.PagIbigNumber = Digits(request.PagIbigNumber);

        employee.BankName = Normalize(request.BankName);
        employee.BankAccountNumber = Normalize(request.BankAccountNumber);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Strips separators from a government identifier, keeping the digits only.</summary>
    private static string? Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 0 ? null : digits;
    }

    private static EmployeeDetail ToDetail(Employee e, bool hasLogin) => new()
    {
        Id = e.Id,
        EmployeeNo = e.EmployeeNo,
        FullName = e.FullName,
        FirstName = e.FirstName,
        MiddleName = e.MiddleName,
        LastName = e.LastName,
        Suffix = e.Suffix,
        BirthDate = e.BirthDate,
        Sex = e.Sex,
        CivilStatus = e.CivilStatus,
        Email = e.Email,
        MobileNumber = e.MobileNumber,
        AddressLine = e.AddressLine,
        City = e.City,
        Province = e.Province,
        PostalCode = e.PostalCode,
        HireDate = e.HireDate,
        RegularizationDate = e.RegularizationDate,
        SeparationDate = e.SeparationDate,
        SeparationReason = e.SeparationReason,
        EmploymentStatus = e.EmploymentStatus,
        DepartmentId = e.DepartmentId,
        DepartmentName = e.Department?.Name,
        PositionId = e.PositionId,
        PositionTitle = e.Position?.Title,
        WorkScheduleId = e.WorkScheduleId,
        WorkScheduleName = e.WorkSchedule?.Name,
        PayType = e.PayType,
        PayFrequency = e.PayFrequency,
        BaseRate = e.BaseRate,
        IsMinimumWageEarner = e.IsMinimumWageEarner,
        IsExemptFromSss = e.IsExemptFromSss,
        IsExemptFromPhilHealth = e.IsExemptFromPhilHealth,
        IsExemptFromPagIbig = e.IsExemptFromPagIbig,
        Tin = e.Tin,
        SssNumber = e.SssNumber,
        PhilHealthNumber = e.PhilHealthNumber,
        PagIbigNumber = e.PagIbigNumber,
        BankName = e.BankName,
        BankAccountNumber = e.BankAccountNumber,
        IsActive = e.SeparationDate is null,
        HasLogin = hasLogin
    };
}
