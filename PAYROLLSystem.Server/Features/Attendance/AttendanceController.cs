using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;
using PAYROLLSystem.Server.Domain.Identity;
using PAYROLLSystem.Server.Features.Attendance.Import;

namespace PAYROLLSystem.Server.Features.Attendance;

[ApiController]
[Route("api/v1/attendance")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly PayrollDbContext _db;
    private readonly AttendanceService _attendance;
    private readonly ICurrentUser _currentUser;

    public AttendanceController(
        PayrollDbContext db, AttendanceService attendance, ICurrentUser currentUser)
    {
        _db = db;
        _attendance = attendance;
        _currentUser = currentUser;
    }

    /// <summary>Daily time records for one employee over a date range.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AttendanceRecordDto>>> List(
        [FromQuery] Guid? employeeId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct)
    {
        var scoped = ResolveEmployeeScope(employeeId);

        if (scoped.Denied)
        {
            return Forbid();
        }

        if (to.DayNumber - from.DayNumber > 366)
        {
            return Problem(
                detail: "Request at most one year of attendance at a time.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var query = _db.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.Date >= from && a.Date <= to);

        if (scoped.EmployeeId is { } id)
        {
            query = query.Where(a => a.EmployeeId == id);
        }

        var records = await query
            .OrderBy(a => a.Employee.EmployeeNo)
            .ThenBy(a => a.Date)
            .Select(a => new AttendanceRecordDto
            {
                Id = a.Id,
                EmployeeId = a.EmployeeId,
                EmployeeNo = a.Employee.EmployeeNo,
                EmployeeName = a.Employee.LastName + ", " + a.Employee.FirstName,
                Date = a.Date,
                TimeIn = a.TimeIn,
                TimeOut = a.TimeOut,
                BreakOut = a.BreakOut,
                BreakIn = a.BreakIn,
                IsRestDay = a.IsRestDay,
                HolidayType = a.HolidayType,
                Status = a.Status,
                Source = a.Source,
                RegularHours = a.RegularHours,
                OvertimeHoursRendered = a.OvertimeHoursRendered,
                OvertimeHoursApproved = a.OvertimeHoursApproved,
                NightDifferentialHours = a.NightDifferentialHours,
                LateMinutes = a.LateMinutes,
                UndertimeMinutes = a.UndertimeMinutes,
                CrossesMidnight = a.CrossesMidnight,
                IsLocked = a.IsLocked,
                Remarks = a.Remarks
            })
            .ToListAsync(ct);

        // Attach holiday names in one pass rather than joining per row.
        var names = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.Date >= from && h.Date <= to)
            .ToDictionaryAsync(h => h.Date, h => h.Name, ct);

        return Ok(records
            .Select(r => r.HolidayType is null || !names.TryGetValue(r.Date, out var name)
                ? r
                : r with { HolidayName = name })
            .ToList());
    }

    [HttpGet("summary")]
    public async Task<ActionResult<AttendanceSummary>> Summary(
        [FromQuery] Guid employeeId,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken ct)
    {
        var scoped = ResolveEmployeeScope(employeeId);

        if (scoped.Denied)
        {
            return Forbid();
        }

        var records = await _db.AttendanceRecords
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.Date >= from && a.Date <= to)
            .ToListAsync(ct);

        return Ok(new AttendanceSummary
        {
            DaysPresent = records.Count(a => a.Status == AttendanceStatus.Present),
            DaysAbsent = records.Count(a => a.Status == AttendanceStatus.Absent),
            RegularHours = records.Sum(a => a.RegularHours),
            OvertimeApproved = records.Sum(a => a.OvertimeHoursApproved),
            NightDifferentialHours = records.Sum(a => a.NightDifferentialHours),
            LateMinutes = records.Sum(a => a.LateMinutes),
            UndertimeMinutes = records.Sum(a => a.UndertimeMinutes)
        });
    }

    /// <summary>Generates the missing rows for a range so a period starts from a complete sheet.</summary>
    [HttpPost("generate")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Generate(GenerateAttendanceRequest request, CancellationToken ct)
    {
        var employeeIds = request.EmployeeId is { } single
            ? [single]
            : await _db.Employees
                .Where(e => e.SeparationDate == null)
                .Select(e => e.Id)
                .ToListAsync(ct);

        var created = 0;

        foreach (var employeeId in employeeIds)
        {
            created += await _attendance.GenerateAsync(employeeId, request.From, request.To, ct);
        }

        return Ok(new { employees = employeeIds.Count, recordsCreated = created });
    }

    /// <summary>
    /// Imports a biometric or spreadsheet DTR export (.csv, .txt, .tsv or .xlsx).
    /// Columns are detected from the headers and can be overridden.
    ///
    /// Defaults to a preview: nothing is written until <c>dryRun=false</c>, so a
    /// mis-mapped column cannot quietly overwrite a month of punches.
    /// </summary>
    [HttpPost("import")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<DtrImportResult>> Import(
        IFormFile file,
        [FromServices] DtrImportService importer,
        [FromQuery] bool dryRun = true,
        [FromQuery] int? employeeColumn = null,
        [FromQuery] int? dateColumn = null,
        [FromQuery] int? timeInColumn = null,
        [FromQuery] int? timeOutColumn = null,
        [FromQuery] int? breakOutColumn = null,
        [FromQuery] int? breakInColumn = null,
        [FromQuery] int? timestampColumn = null,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
        {
            return Problem(detail: "Attach a file to import.", statusCode: StatusCodes.Status400BadRequest);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (extension is not (".csv" or ".txt" or ".tsv" or ".xlsx"))
        {
            return Problem(
                detail: "Import a .csv, .txt, .tsv or .xlsx file. Older .xls workbooks need saving as .xlsx first.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        List<string[]> rows;

        try
        {
            await using var stream = file.OpenReadStream();
            rows = DtrImportService.ReadFile(stream, file.FileName);
        }
        catch (Exception exception)
        {
            return Problem(
                detail: $"Could not read the file: {exception.Message}",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var overrides = new DtrColumnMap
        {
            EmployeeColumn = employeeColumn,
            DateColumn = dateColumn,
            TimeInColumn = timeInColumn,
            TimeOutColumn = timeOutColumn,
            BreakOutColumn = breakOutColumn,
            BreakInColumn = breakInColumn,
            TimestampColumn = timestampColumn
        };

        var hasOverrides = overrides != new DtrColumnMap();
        var parsed = DtrImportParser.Parse(rows, hasOverrides ? overrides : null);

        // A file whose dates read equally well both ways must be confirmed before it
        // is written — the wrong reading moves attendance into a different month.
        if (parsed.DateOrderIsAmbiguous && !dryRun)
        {
            return Problem(
                detail: $"Every date in this file reads both as day-first and month-first. " +
                        $"It was interpreted as {parsed.DateFormatUsed}. Preview it, confirm the " +
                        "dates are what you expect, then re-import.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return Ok(await importer.ApplyAsync(parsed, dryRun, ct));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<AttendanceRecordDto>> Update(
        Guid id, AttendanceWriteRequest request, CancellationToken ct)
    {
        var record = await _db.AttendanceRecords
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (record is null)
        {
            return NotFound();
        }

        // Once a posted payroll run has consumed a day, changing it would make the
        // payslip disagree with the record it was computed from.
        if (record.IsLocked)
        {
            return Problem(
                detail: "This day is locked by a posted payroll run. Correct it with an adjustment run.",
                statusCode: StatusCodes.Status409Conflict);
        }

        record.TimeIn = request.TimeIn;
        record.TimeOut = request.TimeOut;
        record.BreakOut = request.BreakOut;
        record.BreakIn = request.BreakIn;
        record.Status = request.Status;
        record.Remarks = request.Remarks;
        record.Source = AttendanceSource.Manual;

        await _attendance.RecomputeAsync(record, ct);
        await _db.SaveChangesAsync(ct);

        return Ok(new AttendanceRecordDto
        {
            Id = record.Id,
            EmployeeId = record.EmployeeId,
            EmployeeNo = record.Employee.EmployeeNo,
            EmployeeName = record.Employee.LastName + ", " + record.Employee.FirstName,
            Date = record.Date,
            TimeIn = record.TimeIn,
            TimeOut = record.TimeOut,
            BreakOut = record.BreakOut,
            BreakIn = record.BreakIn,
            IsRestDay = record.IsRestDay,
            HolidayType = record.HolidayType,
            Status = record.Status,
            Source = record.Source,
            RegularHours = record.RegularHours,
            OvertimeHoursRendered = record.OvertimeHoursRendered,
            OvertimeHoursApproved = record.OvertimeHoursApproved,
            NightDifferentialHours = record.NightDifferentialHours,
            LateMinutes = record.LateMinutes,
            UndertimeMinutes = record.UndertimeMinutes,
            CrossesMidnight = record.CrossesMidnight,
            IsLocked = record.IsLocked,
            Remarks = record.Remarks
        });
    }

    /// <summary>
    /// Resolves which employee the caller may see. Self-service callers are pinned to
    /// their own record regardless of what they asked for.
    /// </summary>
    private (Guid? EmployeeId, bool Denied) ResolveEmployeeScope(Guid? requested)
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
}

[ApiController]
[Route("api/v1/holidays")]
[Authorize]
public class HolidaysController : ControllerBase
{
    private readonly PayrollDbContext _db;

    public HolidaysController(PayrollDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<HolidayDto>>> List(
        [FromQuery] int? year, CancellationToken ct)
    {
        var query = _db.Holidays.AsNoTracking();

        if (year is { } value)
        {
            query = query.Where(h => h.Date.Year == value);
        }

        var items = await query
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto
            {
                Id = h.Id,
                Date = h.Date,
                Name = h.Name,
                Type = h.Type,
                IsNationwide = h.IsNationwide,
                Location = h.Location,
                IsMovable = h.IsMovable,
                Remarks = h.Remarks
            })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<ActionResult<HolidayDto>> Create(HolidayWriteRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim();

        if (await _db.Holidays.AnyAsync(
                h => h.Date == request.Date && h.Name == name && h.Location == location, ct))
        {
            return Problem(
                detail: "That holiday is already on the calendar for this date.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var holiday = new Holiday
        {
            Date = request.Date,
            Name = name,
            Type = request.Type,
            IsNationwide = request.IsNationwide,
            Location = location,
            IsMovable = request.IsMovable,
            Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim()
        };

        _db.Holidays.Add(holiday);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(List), null, new HolidayDto
        {
            Id = holiday.Id,
            Date = holiday.Date,
            Name = holiday.Name,
            Type = holiday.Type,
            IsNationwide = holiday.IsNationwide,
            Location = holiday.Location,
            IsMovable = holiday.IsMovable,
            Remarks = holiday.Remarks
        });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.AdminOrHr)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var holiday = await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id, ct);

        if (holiday is null)
        {
            return NotFound();
        }

        // Attendance already classified against this date keeps its classification;
        // removing a holiday only affects days generated from here on.
        _db.Holidays.Remove(holiday);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
