using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Data;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Attendance.Import;

/// <summary>
/// Applies a parsed DTR file to the database. Employees are matched on employee number;
/// anything unmatched is reported rather than guessed at, because writing one person's
/// hours onto another's record is the worst outcome available here.
/// </summary>
public class DtrImportService
{
    private readonly PayrollDbContext _db;
    private readonly AttendanceService _attendance;

    public DtrImportService(PayrollDbContext db, AttendanceService attendance)
    {
        _db = db;
        _attendance = attendance;
    }

    /// <summary>Reads .xlsx through ClosedXML and anything else as delimited text.</summary>
    public static List<string[]> ReadFile(Stream stream, string fileName)
    {
        if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return ReadWorkbook(stream);
        }

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return DelimitedTextReader.Read(reader.ReadToEnd());
    }

    private static List<string[]> ReadWorkbook(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var used = sheet.RangeUsed();

        if (used is null)
        {
            return [];
        }

        var rows = new List<string[]>();

        foreach (var row in used.Rows())
        {
            var cells = row.Cells(1, used.ColumnCount())
                .Select(RenderCell)
                .ToArray();

            rows.Add(cells);
        }

        return rows;
    }

    /// <summary>
    /// Renders a cell as text the parser can read unambiguously. A spreadsheet stores
    /// real dates and times as typed values, so they are written back in ISO order
    /// rather than through <c>ToString()</c> — otherwise a genuine 5 August cell would
    /// arrive as "8/5/2026" and be indistinguishable from 8 May.
    /// </summary>
    private static string RenderCell(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return string.Empty;
        }

        var value = cell.Value;

        if (value.IsTimeSpan)
        {
            var span = value.GetTimeSpan();
            return $"{(int)span.TotalHours:D2}:{span.Minutes:D2}:{span.Seconds:D2}";
        }

        if (value.IsDateTime)
        {
            var moment = value.GetDateTime();

            // Excel keeps a time-only value as a fraction of its 1900 epoch day,
            // which surfaces here as a date in 1899 or 1900.
            if (moment.Year <= 1900)
            {
                return moment.ToString("HH:mm:ss");
            }

            return moment.TimeOfDay == TimeSpan.Zero
                ? moment.ToString("yyyy-MM-dd")
                : moment.ToString("yyyy-MM-dd HH:mm:ss");
        }

        return value.ToString().Trim();
    }

    /// <summary>
    /// Writes the parsed days onto attendance records. With <paramref name="dryRun"/> set,
    /// nothing is saved — the caller sees exactly what would happen first, which matters
    /// when a mis-mapped column would overwrite a month of punches.
    /// </summary>
    public async Task<DtrImportResult> ApplyAsync(
        DtrParseResult parsed, bool dryRun, CancellationToken ct)
    {
        if (parsed.Rows.Count == 0)
        {
            return new DtrImportResult
            {
                DryRun = dryRun,
                Layout = parsed.Layout,
                DateFormatUsed = parsed.DateFormatUsed,
                DateOrderIsAmbiguous = parsed.DateOrderIsAmbiguous,
                LinesRead = parsed.LinesRead,
                Issues = parsed.Issues,
                Headers = parsed.Headers
            };
        }

        var keys = parsed.Rows.Select(r => r.EmployeeKey).Distinct().ToList();

        var employees = await _db.Employees
            .Where(e => keys.Contains(e.EmployeeNo))
            .Select(e => new { e.Id, e.EmployeeNo })
            .ToListAsync(ct);

        var byNumber = employees.ToDictionary(
            e => e.EmployeeNo, e => e.Id, StringComparer.OrdinalIgnoreCase);

        var unmatched = keys
            .Where(key => !byNumber.ContainsKey(key))
            .OrderBy(key => key)
            .ToList();

        var applicable = parsed.Rows
            .Where(r => byNumber.ContainsKey(r.EmployeeKey))
            .ToList();

        var employeeIds = applicable.Select(r => byNumber[r.EmployeeKey]).Distinct().ToList();
        var minDate = applicable.Min(r => r.Date);
        var maxDate = applicable.Max(r => r.Date);

        var existing = await _db.AttendanceRecords
            .Where(a => employeeIds.Contains(a.EmployeeId) && a.Date >= minDate && a.Date <= maxDate)
            .ToListAsync(ct);

        var index = existing.ToDictionary(a => (a.EmployeeId, a.Date));
        var holidays = await _attendance.HolidayLookupAsync(minDate, maxDate, ct);

        var schedules = await _db.Employees
            .Where(e => employeeIds.Contains(e.Id))
            .Include(e => e.WorkSchedule)!
            .ThenInclude(w => w!.Days)
            .ToDictionaryAsync(e => e.Id, e => e.WorkSchedule, ct);

        var issues = parsed.Issues.ToList();
        var applied = 0;
        var skippedLocked = 0;

        foreach (var row in applicable)
        {
            var employeeId = byNumber[row.EmployeeKey];

            if (!index.TryGetValue((employeeId, row.Date), out var record))
            {
                // The file may cover days nobody generated yet; create them rather
                // than discarding real punches.
                var scheduleDay = schedules.GetValueOrDefault(employeeId)?.Days
                    .FirstOrDefault(d => d.DayOfWeek == row.Date.DayOfWeek);

                holidays.TryGetValue(row.Date, out var holidayType);

                record = new AttendanceRecord
                {
                    EmployeeId = employeeId,
                    Date = row.Date,
                    IsRestDay = scheduleDay?.IsRestDay ?? false,
                    HolidayType = holidayType
                };

                _db.AttendanceRecords.Add(record);
                index[(employeeId, row.Date)] = record;
            }

            if (record.IsLocked)
            {
                skippedLocked++;
                issues.Add(new DtrImportIssue(
                    row.SourceLines.FirstOrDefault(),
                    "date",
                    row.Date.ToString("yyyy-MM-dd"),
                    $"{row.EmployeeKey} on {row.Date:yyyy-MM-dd} is locked by a posted payroll run and was left unchanged."));

                continue;
            }

            record.TimeIn = row.TimeIn;
            record.TimeOut = row.TimeOut;
            record.BreakOut = row.BreakOut;
            record.BreakIn = row.BreakIn;
            record.Source = AttendanceSource.Import;

            if (row.TimeIn is not null || row.TimeOut is not null)
            {
                record.Status = AttendanceStatus.Present;
            }

            await _attendance.RecomputeAsync(record, ct);
            applied++;
        }

        if (dryRun)
        {
            // Drop every tracked change so a preview can never write.
            _db.ChangeTracker.Clear();
        }
        else
        {
            await _db.SaveChangesAsync(ct);
        }

        return new DtrImportResult
        {
            DryRun = dryRun,
            Layout = parsed.Layout,
            DateFormatUsed = parsed.DateFormatUsed,
            DateOrderIsAmbiguous = parsed.DateOrderIsAmbiguous,
            LinesRead = parsed.LinesRead,
            DaysParsed = parsed.Rows.Count,
            DaysApplied = applied,
            DaysSkippedLocked = skippedLocked,
            DaysSkippedNoRecord = parsed.Rows.Count - applicable.Count,
            UnmatchedEmployees = unmatched,
            Issues = issues,
            Headers = parsed.Headers
        };
    }
}
