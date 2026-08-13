using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Attendance;

/// <summary>
/// Builds and recomputes daily time records. The arithmetic lives in
/// <see cref="AttendanceCalculator"/>; this class supplies it with the schedule,
/// holiday calendar and settings, then persists the result.
/// </summary>
public class AttendanceService
{
    private readonly PayrollDbContext _db;

    public AttendanceService(PayrollDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Creates the missing rows for a date range so a period starts from a complete
    /// sheet: rest days and holidays already classified, working days awaiting punches.
    /// Existing rows are left alone — regenerating must never discard entered data.
    /// </summary>
    public async Task<int> GenerateAsync(
        Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.WorkSchedule)!
            .ThenInclude(w => w!.Days)
            .FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new InvalidOperationException("Employee not found.");

        var existing = await _db.AttendanceRecords
            .Where(a => a.EmployeeId == employeeId && a.Date >= from && a.Date <= to)
            .Select(a => a.Date)
            .ToListAsync(ct);

        var existingDates = existing.ToHashSet();
        var holidays = await HolidayLookupAsync(from, to, ct);
        var created = 0;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            if (existingDates.Contains(date))
            {
                continue;
            }

            // Days before hire or after separation are not this employee's to account for.
            if (date < employee.HireDate ||
                (employee.SeparationDate is { } separated && date > separated))
            {
                continue;
            }

            var scheduleDay = employee.WorkSchedule?.Days
                .FirstOrDefault(d => d.DayOfWeek == date.DayOfWeek);

            var isRestDay = scheduleDay?.IsRestDay ?? false;
            holidays.TryGetValue(date, out var holidayType);

            _db.AttendanceRecords.Add(new AttendanceRecord
            {
                EmployeeId = employeeId,
                Date = date,
                IsRestDay = isRestDay,
                HolidayType = holidayType,
                Status = (isRestDay, holidayType) switch
                {
                    (true, _) => AttendanceStatus.RestDay,
                    (_, not null) => AttendanceStatus.Holiday,
                    _ => AttendanceStatus.Absent
                },
                Source = AttendanceSource.Generated
            });

            created++;
        }

        await _db.SaveChangesAsync(ct);
        return created;
    }

    /// <summary>
    /// Recomputes the derived hour buckets on a record from its punches. Called after
    /// any edit, so the stored figures can never drift from the punches they came from.
    /// </summary>
    public async Task RecomputeAsync(AttendanceRecord record, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.WorkSchedule)!
            .ThenInclude(w => w!.Days)
            .FirstAsync(e => e.Id == record.EmployeeId, ct);

        var settings = await _db.PayrollSettings.FirstAsync(ct);

        var scheduleDay = employee.WorkSchedule?.Days
            .FirstOrDefault(d => d.DayOfWeek == record.Date.DayOfWeek);

        var schedule = new DaySchedule(
            Start: scheduleDay?.IsRestDay == true ? null : scheduleDay?.StartTime,
            End: scheduleDay?.IsRestDay == true ? null : scheduleDay?.EndTime,
            BreakMinutes: scheduleDay?.BreakMinutes ?? 0,
            IsRestDay: record.IsRestDay,
            GraceMinutes: employee.WorkSchedule?.GracePeriodMinutes ?? 0,
            StandardHours: employee.WorkSchedule?.StandardHoursPerDay ?? settings.StandardHoursPerDay);

        var computed = AttendanceCalculator.Compute(
            new PunchSet(record.TimeIn, record.TimeOut, record.BreakOut, record.BreakIn),
            schedule,
            settings.NightDifferentialStart,
            settings.NightDifferentialEnd);

        record.RegularHours = computed.RegularHours;
        record.OvertimeHoursRendered = computed.OvertimeHours;
        record.NightDifferentialHours = computed.NightDifferentialHours;
        record.LateMinutes = settings.DeductLateAndUndertime ? computed.LateMinutes : 0;
        record.UndertimeMinutes = settings.DeductLateAndUndertime ? computed.UndertimeMinutes : 0;
        record.CrossesMidnight = record.TimeIn is not null
            && record.TimeOut is not null
            && record.TimeOut <= record.TimeIn;

        // Rendered overtime is recorded either way, but only approved hours are paid.
        record.OvertimeHoursApproved = await ApprovedOvertimeHoursAsync(
            record.EmployeeId, record.Date, computed.OvertimeHours, ct);

        if (record.Status is AttendanceStatus.Absent or AttendanceStatus.Present)
        {
            record.Status = computed.WorkedHours > 0
                ? AttendanceStatus.Present
                : AttendanceStatus.Absent;
        }
    }

    /// <summary>
    /// Approved overtime for the day, never more than what was actually rendered —
    /// an approval cannot manufacture hours nobody worked.
    /// </summary>
    private async Task<decimal> ApprovedOvertimeHoursAsync(
        Guid employeeId, DateOnly date, decimal rendered, CancellationToken ct)
    {
        var approved = await _db.OvertimeRequests
            .Where(o => o.EmployeeId == employeeId
                && o.Date == date
                && o.Status == ApprovalStatus.Approved)
            .SumAsync(o => (decimal?)o.ApprovedHours, ct) ?? 0m;

        return Math.Min(approved, rendered);
    }

    public async Task<Dictionary<DateOnly, HolidayType?>> HolidayLookupAsync(
        DateOnly from, DateOnly to, CancellationToken ct)
    {
        var holidays = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.Date >= from && h.Date <= to)
            .ToListAsync(ct);

        // A regular holiday outranks a special day when both land on one date.
        return holidays
            .GroupBy(h => h.Date)
            .ToDictionary(
                group => group.Key,
                group => (HolidayType?)group
                    .OrderBy(h => h.Type == HolidayType.RegularHoliday ? 0 : 1)
                    .First()
                    .Type);
    }

    /// <summary>
    /// Working days consumed by a leave request: rest days and holidays inside the span
    /// are not deducted from the employee's credits, because they were never workdays.
    /// </summary>
    public async Task<decimal> CountLeaveDaysAsync(
        Guid employeeId, DateOnly from, DateOnly to, bool isHalfDay, CancellationToken ct)
    {
        var employee = await _db.Employees
            .Include(e => e.WorkSchedule)!
            .ThenInclude(w => w!.Days)
            .FirstAsync(e => e.Id == employeeId, ct);

        var holidays = await HolidayLookupAsync(from, to, ct);
        var days = 0m;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var scheduleDay = employee.WorkSchedule?.Days
                .FirstOrDefault(d => d.DayOfWeek == date.DayOfWeek);

            if (scheduleDay?.IsRestDay == true || holidays.ContainsKey(date))
            {
                continue;
            }

            days += 1m;
        }

        // A half day is only meaningful on a single-day request.
        return isHalfDay && from == to ? Math.Min(days, 0.5m) : days;
    }
}
