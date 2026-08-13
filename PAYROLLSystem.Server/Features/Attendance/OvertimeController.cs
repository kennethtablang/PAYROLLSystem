using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Features.Attendance;

[ApiController]
[Route("api/v1/overtime-requests")]
[Authorize]
public class OvertimeController : ControllerBase
{
    private readonly PayrollDbContext _db;
    private readonly AttendanceService _attendance;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;

    public OvertimeController(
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

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<OvertimeRequestDto>>> List(
        [FromQuery] Guid? employeeId,
        [FromQuery] ApprovalStatus? status,
        CancellationToken ct)
    {
        var query = _db.OvertimeRequests.AsNoTracking().AsQueryable();

        if (!_currentUser.CanAccessAllEmployees)
        {
            if (_currentUser.EmployeeId is not { } own)
            {
                return Forbid();
            }

            if (employeeId is not null && employeeId != own)
            {
                return Forbid();
            }

            query = query.Where(o => o.EmployeeId == own);
        }
        else if (employeeId is { } requested)
        {
            query = query.Where(o => o.EmployeeId == requested);
        }

        if (status is { } value)
        {
            query = query.Where(o => o.Status == value);
        }

        var items = await query
            .OrderByDescending(o => o.Date)
            .Select(o => new OvertimeRequestDto
            {
                Id = o.Id,
                EmployeeId = o.EmployeeId,
                EmployeeName = o.Employee.LastName + ", " + o.Employee.FirstName,
                Date = o.Date,
                StartTime = o.StartTime,
                EndTime = o.EndTime,
                RequestedHours = o.RequestedHours,
                ApprovedHours = o.ApprovedHours,
                Reason = o.Reason,
                Status = o.Status,
                FiledOn = o.FiledOn,
                ApprovedBy = o.ApprovedBy,
                DecisionRemarks = o.DecisionRemarks
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> File(FileOvertimeRequest request, CancellationToken ct)
    {
        var employeeId = _currentUser.CanAccessAllEmployees
            ? request.EmployeeId ?? _currentUser.EmployeeId
            : _currentUser.EmployeeId;

        if (employeeId is not { } id)
        {
            return Problem(
                detail: "This account is not linked to an employee, so it cannot file overtime.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var duplicate = await _db.OvertimeRequests.AnyAsync(
            o => o.EmployeeId == id
                && o.Date == request.Date
                && o.Status == ApprovalStatus.Pending,
            ct);

        if (duplicate)
        {
            return Problem(
                detail: "An overtime request for this date is already awaiting a decision.",
                statusCode: StatusCodes.Status409Conflict);
        }

        _db.OvertimeRequests.Add(new OvertimeRequest
        {
            EmployeeId = id,
            Date = request.Date,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            RequestedHours = request.RequestedHours,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            Status = ApprovalStatus.Pending,
            FiledOn = _clock.GetUtcNow()
        });

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/decide")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Decide(Guid id, DecideRequest request, CancellationToken ct)
    {
        var overtime = await _db.OvertimeRequests.FirstOrDefaultAsync(o => o.Id == id, ct);

        if (overtime is null)
        {
            return NotFound();
        }

        if (overtime.Status != ApprovalStatus.Pending)
        {
            return Problem(
                detail: $"This request was already {overtime.Status.ToString().ToLowerInvariant()}.",
                statusCode: StatusCodes.Status409Conflict);
        }

        overtime.Status = request.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;

        // An approver may credit fewer hours than were claimed, never more.
        overtime.ApprovedHours = request.Approve
            ? Math.Min(request.ApprovedHours ?? overtime.RequestedHours, overtime.RequestedHours)
            : 0m;

        overtime.ApprovedBy = _currentUser.UserName;
        overtime.DecidedOn = _clock.GetUtcNow();
        overtime.DecisionRemarks = request.Remarks;

        // The day's paid overtime follows from the approval, so recompute it now
        // rather than waiting for the payroll run to notice.
        var record = await _db.AttendanceRecords.FirstOrDefaultAsync(
            a => a.EmployeeId == overtime.EmployeeId && a.Date == overtime.Date, ct);

        if (record is not null && !record.IsLocked)
        {
            await _db.SaveChangesAsync(ct);
            await _attendance.RecomputeAsync(record, ct);
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
