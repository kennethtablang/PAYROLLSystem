using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;
using PAYROLLSystem.Server.Domain.Identity;
using PAYROLLSystem.Server.Features.Attendance;

namespace PAYROLLSystem.Server.Features.Leave;

[ApiController]
[Route("api/v1")]
[Authorize]
public class LeaveController : ControllerBase
{
    private readonly PayrollDbContext _db;
    private readonly AttendanceService _attendance;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public LeaveController(
        PayrollDbContext db,
        AttendanceService attendance,
        ICurrentUser currentUser,
        TimeProvider clock)
    {
        _db = db;
        _attendance = attendance;
        _currentUser = currentUser;
        _clock = clock;
    }

    // ---- Leave types -----------------------------------------------------

    [HttpGet("leave-types")]
    public async Task<ActionResult<IReadOnlyCollection<LeaveTypeDto>>> ListTypes(
        [FromQuery] bool includeInactive, CancellationToken ct)
    {
        var items = await _db.LeaveTypes
            .AsNoTracking()
            .Where(t => includeInactive || t.IsActive)
            .OrderBy(t => t.Code)
            .Select(t => new LeaveTypeDto
            {
                Id = t.Id,
                Code = t.Code,
                Name = t.Name,
                Description = t.Description,
                IsPaid = t.IsPaid,
                DefaultDaysPerYear = t.DefaultDaysPerYear,
                CarryOverAllowed = t.CarryOverAllowed,
                MaxCarryOverDays = t.MaxCarryOverDays,
                IsConvertibleToCash = t.IsConvertibleToCash,
                IsStatutory = t.IsStatutory,
                RequiresAttachment = t.RequiresAttachment,
                IsActive = t.IsActive
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    // ---- Balances --------------------------------------------------------

    [HttpGet("leave-balances")]
    public async Task<ActionResult<IReadOnlyCollection<LeaveBalanceDto>>> ListBalances(
        [FromQuery] Guid? employeeId, [FromQuery] int? year, CancellationToken ct)
    {
        var scope = ResolveScope(employeeId);

        if (scope.Denied)
        {
            return Forbid();
        }

        var targetYear = year ?? _clock.GetUtcNow().Year;
        var query = _db.LeaveBalances.AsNoTracking().Where(b => b.Year == targetYear);

        if (scope.EmployeeId is { } id)
        {
            query = query.Where(b => b.EmployeeId == id);
        }

        var balances = await query
            .OrderBy(b => b.Employee.EmployeeNo)
            .ThenBy(b => b.LeaveType.Code)
            .Select(b => new LeaveBalanceDto
            {
                Id = b.Id,
                EmployeeId = b.EmployeeId,
                EmployeeNo = b.Employee.EmployeeNo,
                EmployeeName = b.Employee.LastName + ", " + b.Employee.FirstName,
                LeaveTypeId = b.LeaveTypeId,
                LeaveTypeCode = b.LeaveType.Code,
                LeaveTypeName = b.LeaveType.Name,
                Year = b.Year,
                OpeningBalance = b.OpeningBalance,
                Credited = b.Credited,
                Used = b.Used,
                Adjustment = b.Adjustment,
                ConvertedToCash = b.ConvertedToCash,

                // Remaining is computed in the domain, so it is projected here rather
                // than translated into SQL.
                Remaining = b.OpeningBalance + b.Credited + b.Adjustment - b.Used - b.ConvertedToCash
            })
            .ToListAsync(ct);

        return Ok(balances);
    }

    /// <summary>
    /// Credits the year's leave entitlement. Mid-year hires are pro-rated by the months
    /// they will actually have worked, and re-running only tops up the difference so an
    /// accidental second run does not double anyone's credits.
    /// </summary>
    [HttpPost("leave-balances/accrue")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Accrue(AccrueLeaveRequest request, CancellationToken ct)
    {
        var year = request.Year == 0 ? _clock.GetUtcNow().Year : request.Year;

        var employees = await _db.Employees
            .Where(e => e.SeparationDate == null)
            .Where(e => request.EmployeeId == null || e.Id == request.EmployeeId)
            .ToListAsync(ct);

        var types = await _db.LeaveTypes
            .Where(t => t.IsActive && t.DefaultDaysPerYear > 0 && !t.IsStatutory)
            .ToListAsync(ct);

        var existing = await _db.LeaveBalances
            .Where(b => b.Year == year)
            .ToListAsync(ct);

        var credited = 0;

        foreach (var employee in employees)
        {
            foreach (var type in types)
            {
                // Service Incentive Leave is only due after a year of service (Art. 95).
                if (type.Code == "SIL" && employee.HireDate.AddYears(1) > new DateOnly(year, 12, 31))
                {
                    continue;
                }

                var entitlement = ProrateForHireDate(type.DefaultDaysPerYear, employee.HireDate, year);

                if (entitlement <= 0)
                {
                    continue;
                }

                var balance = existing.FirstOrDefault(
                    b => b.EmployeeId == employee.Id && b.LeaveTypeId == type.Id);

                if (balance is null)
                {
                    _db.LeaveBalances.Add(new LeaveBalance
                    {
                        EmployeeId = employee.Id,
                        LeaveTypeId = type.Id,
                        Year = year,
                        Credited = entitlement
                    });

                    credited++;
                }
                else if (balance.Credited < entitlement)
                {
                    balance.Credited = entitlement;
                    credited++;
                }
            }
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { year, employees = employees.Count, balancesCredited = credited });
    }

    [HttpPost("leave-balances/{id:guid}/adjust")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> AdjustBalance(
        Guid id, AdjustBalanceRequest request, CancellationToken ct)
    {
        var balance = await _db.LeaveBalances.FirstOrDefaultAsync(b => b.Id == id, ct);

        if (balance is null)
        {
            return NotFound();
        }

        balance.Adjustment += request.Days;
        balance.AdjustmentReason = request.Reason.Trim();

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---- Requests --------------------------------------------------------

    [HttpGet("leave-requests")]
    public async Task<ActionResult<IReadOnlyCollection<LeaveRequestDto>>> ListRequests(
        [FromQuery] Guid? employeeId,
        [FromQuery] ApprovalStatus? status,
        [FromQuery] int? year,
        CancellationToken ct)
    {
        var scope = ResolveScope(employeeId);

        if (scope.Denied)
        {
            return Forbid();
        }

        var query = _db.LeaveRequests.AsNoTracking().AsQueryable();

        if (scope.EmployeeId is { } id)
        {
            query = query.Where(r => r.EmployeeId == id);
        }

        if (status is { } value)
        {
            query = query.Where(r => r.Status == value);
        }

        if (year is { } targetYear)
        {
            query = query.Where(r => r.StartDate.Year == targetYear);
        }

        var items = await query
            .OrderByDescending(r => r.FiledOn)
            .Select(Projection)
            .ToListAsync(ct);

        return Ok(items);
    }

    /// <summary>
    /// Files a leave request. Days are counted against the employee's own schedule and
    /// the holiday calendar, so rest days and holidays inside the span cost no credits.
    /// </summary>
    [HttpPost("leave-requests")]
    public async Task<ActionResult<LeaveRequestDto>> FileLeave(
        FileLeaveRequest request, CancellationToken ct)
    {
        var employeeId = _currentUser.CanAccessAllEmployees
            ? request.EmployeeId ?? _currentUser.EmployeeId
            : _currentUser.EmployeeId;

        if (employeeId is not { } id)
        {
            return Problem(
                detail: "This account is not linked to an employee, so it cannot file leave.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var leaveType = await _db.LeaveTypes.FirstOrDefaultAsync(t => t.Id == request.LeaveTypeId, ct);

        if (leaveType is null || !leaveType.IsActive)
        {
            ModelState.AddModelError("leaveTypeId", "Choose an active leave type.");
            return ValidationProblem(ModelState);
        }

        var overlapping = await _db.LeaveRequests.AnyAsync(
            r => r.EmployeeId == id
                && r.Status != ApprovalStatus.Rejected
                && r.Status != ApprovalStatus.Cancelled
                && r.StartDate <= request.EndDate
                && r.EndDate >= request.StartDate,
            ct);

        if (overlapping)
        {
            return Problem(
                detail: "These dates overlap a leave request that is already filed.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var days = await _attendance.CountLeaveDaysAsync(
            id, request.StartDate, request.EndDate, request.IsHalfDay, ct);

        if (days <= 0)
        {
            return Problem(
                detail: "Those dates are all rest days or holidays, so there is nothing to file.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = id,
            LeaveTypeId = leaveType.Id,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Days = days,
            IsHalfDay = request.IsHalfDay,

            // Snapshotted so later reclassification of the type cannot change how an
            // already-approved leave was paid.
            IsPaid = leaveType.IsPaid,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            Status = ApprovalStatus.Pending,
            FiledOn = _clock.GetUtcNow()
        };

        _db.LeaveRequests.Add(leaveRequest);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(ListRequests), null, await LoadRequestAsync(leaveRequest.Id, ct));
    }

    [HttpPost("leave-requests/{id:guid}/decide")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> DecideLeave(
        Guid id, DecideLeaveRequest request, CancellationToken ct)
    {
        var leaveRequest = await _db.LeaveRequests
            .Include(r => r.LeaveType)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (leaveRequest is null)
        {
            return NotFound();
        }

        if (leaveRequest.Status != ApprovalStatus.Pending)
        {
            return Problem(
                detail: $"This request was already {leaveRequest.Status.ToString().ToLowerInvariant()}.",
                statusCode: StatusCodes.Status409Conflict);
        }

        if (!request.Approve)
        {
            leaveRequest.Status = ApprovalStatus.Rejected;
            leaveRequest.ApprovedBy = _currentUser.UserName;
            leaveRequest.DecidedOn = _clock.GetUtcNow();
            leaveRequest.DecisionRemarks = request.Remarks;

            await _db.SaveChangesAsync(ct);
            return NoContent();
        }

        // Paid leave draws down credits; unpaid leave is recorded but costs nothing.
        if (leaveRequest.IsPaid)
        {
            var year = leaveRequest.StartDate.Year;

            var balance = await _db.LeaveBalances.FirstOrDefaultAsync(
                b => b.EmployeeId == leaveRequest.EmployeeId
                    && b.LeaveTypeId == leaveRequest.LeaveTypeId
                    && b.Year == year,
                ct);

            var remaining = balance is null
                ? 0m
                : balance.OpeningBalance + balance.Credited + balance.Adjustment
                  - balance.Used - balance.ConvertedToCash;

            if (remaining < leaveRequest.Days)
            {
                return Problem(
                    detail: $"Only {remaining:0.##} day(s) of {leaveRequest.LeaveType.Name} remain, " +
                            $"but this request is for {leaveRequest.Days:0.##}.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            balance!.Used += leaveRequest.Days;
        }

        leaveRequest.Status = ApprovalStatus.Approved;
        leaveRequest.ApprovedBy = _currentUser.UserName;
        leaveRequest.DecidedOn = _clock.GetUtcNow();
        leaveRequest.DecisionRemarks = request.Remarks;

        await MarkAttendanceAsLeaveAsync(leaveRequest, ct);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpPost("leave-requests/{id:guid}/cancel")]
    public async Task<IActionResult> CancelLeave(Guid id, CancellationToken ct)
    {
        var leaveRequest = await _db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

        if (leaveRequest is null)
        {
            return NotFound();
        }

        if (!_currentUser.CanAccessAllEmployees && leaveRequest.EmployeeId != _currentUser.EmployeeId)
        {
            return Forbid();
        }

        if (leaveRequest.Status == ApprovalStatus.Approved)
        {
            // Cancelling an approved leave has to give the credits back.
            var balance = await _db.LeaveBalances.FirstOrDefaultAsync(
                b => b.EmployeeId == leaveRequest.EmployeeId
                    && b.LeaveTypeId == leaveRequest.LeaveTypeId
                    && b.Year == leaveRequest.StartDate.Year,
                ct);

            if (balance is not null && leaveRequest.IsPaid)
            {
                balance.Used -= leaveRequest.Days;
            }
        }

        leaveRequest.Status = ApprovalStatus.Cancelled;
        leaveRequest.DecidedOn = _clock.GetUtcNow();

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---- helpers ---------------------------------------------------------

    /// <summary>Flags the covered working days on the DTR so payroll does not treat them as absences.</summary>
    private async Task MarkAttendanceAsLeaveAsync(LeaveRequest leaveRequest, CancellationToken ct)
    {
        var records = await _db.AttendanceRecords
            .Where(a => a.EmployeeId == leaveRequest.EmployeeId
                && a.Date >= leaveRequest.StartDate
                && a.Date <= leaveRequest.EndDate
                && !a.IsLocked
                && !a.IsRestDay
                && a.HolidayType == null)
            .ToListAsync(ct);

        foreach (var record in records)
        {
            record.Status = AttendanceStatus.OnLeave;
            record.Remarks = $"{leaveRequest.LeaveType?.Code ?? "Leave"} — approved";
        }
    }

    /// <summary>
    /// Pro-rates an annual entitlement by the months remaining after the hire date.
    /// Someone hired in October earns three months' worth, not a full year's.
    /// </summary>
    private static decimal ProrateForHireDate(decimal annualDays, DateOnly hireDate, int year)
    {
        if (hireDate.Year < year)
        {
            return annualDays;
        }

        if (hireDate.Year > year)
        {
            return 0m;
        }

        var monthsWorked = 13 - hireDate.Month;
        return Math.Round(annualDays * monthsWorked / 12m, 2, MidpointRounding.AwayFromZero);
    }

    private (Guid? EmployeeId, bool Denied) ResolveScope(Guid? requested)
    {
        if (_currentUser.CanAccessAllEmployees)
        {
            return (requested, false);
        }

        if (_currentUser.EmployeeId is not { } own)
        {
            return (null, true);
        }

        return requested is null || requested == own ? (own, false) : (null, true);
    }

    private async Task<LeaveRequestDto> LoadRequestAsync(Guid id, CancellationToken ct) =>
        await _db.LeaveRequests
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(Projection)
            .FirstAsync(ct);

    /// <summary>
    /// Held as an expression, not a method: EF Core can only translate the former into
    /// SQL. A method would be run client-side against unloaded navigations.
    /// </summary>
    private static readonly Expression<Func<LeaveRequest, LeaveRequestDto>> Projection = r => new LeaveRequestDto
    {
        Id = r.Id,
        EmployeeId = r.EmployeeId,
        EmployeeNo = r.Employee.EmployeeNo,
        EmployeeName = r.Employee.LastName + ", " + r.Employee.FirstName,
        LeaveTypeId = r.LeaveTypeId,
        LeaveTypeCode = r.LeaveType.Code,
        LeaveTypeName = r.LeaveType.Name,
        StartDate = r.StartDate,
        EndDate = r.EndDate,
        Days = r.Days,
        IsHalfDay = r.IsHalfDay,
        IsPaid = r.IsPaid,
        Reason = r.Reason,
        Status = r.Status,
        FiledOn = r.FiledOn,
        ApprovedBy = r.ApprovedBy,
        DecidedOn = r.DecidedOn,
        DecisionRemarks = r.DecisionRemarks
    };
}
