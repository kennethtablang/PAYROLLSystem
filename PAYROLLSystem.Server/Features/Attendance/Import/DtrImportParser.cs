using System.Globalization;

namespace PAYROLLSystem.Server.Features.Attendance.Import;

/// <summary>
/// Turns a spreadsheet or CSV export into employee-days. Pure: it never touches the
/// database, so it can be tested against the shapes real biometric devices produce.
/// </summary>
public static class DtrImportParser
{
    // Header aliases seen across common biometric and spreadsheet exports.
    private static readonly string[] EmployeeAliases =
        ["employeeno", "employeenumber", "employeeid", "empno", "empid", "acno", "ac-no",
         "userid", "user", "personid", "badge", "biometricid", "idno", "id"];

    private static readonly string[] DateAliases =
        ["date", "workdate", "attendancedate", "dutydate", "day"];

    private static readonly string[] TimeInAliases =
        ["timein", "in", "checkin", "clockin", "amin", "starttime", "start", "logtimein"];

    private static readonly string[] TimeOutAliases =
        ["timeout", "out", "checkout", "clockout", "pmout", "endtime", "end", "logtimeout"];

    private static readonly string[] BreakOutAliases =
        ["breakout", "lunchout", "amout", "breakstart"];

    private static readonly string[] BreakInAliases =
        ["breakin", "lunchin", "pmin", "breakend"];

    private static readonly string[] TimestampAliases =
        ["timestamp", "datetime", "punchtime", "logtime", "transactiontime", "eventtime", "punch"];

    private static readonly string[] NullMarkers =
        ["", "-", "--", "--:--", "n/a", "na", "null", "none", "absent"];

    public static DtrParseResult Parse(List<string[]> rows, DtrColumnMap? overrides = null)
    {
        if (rows.Count < 2)
        {
            return new DtrParseResult
            {
                Issues = [new DtrImportIssue(0, "file", "", "The file has no data rows.")]
            };
        }

        var headers = rows[0].Select(h => h.Trim()).ToArray();
        var map = Merge(Detect(headers), overrides);

        if (!map.IsUsable)
        {
            return new DtrParseResult
            {
                Headers = headers,
                Map = map,
                Issues =
                [
                    new DtrImportIssue(1, "headers", string.Join(", ", headers),
                        "Could not find an employee column plus either a date with times, " +
                        "or a combined timestamp. Map the columns explicitly and retry.")
                ]
            };
        }

        var body = rows.Skip(1).ToList();
        var issues = new List<DtrImportIssue>();

        var (dateFormat, ambiguous) = DetermineDateOrder(body, map, issues);

        var parsed = map.Layout == DtrLayout.PunchLog
            ? ParsePunchLog(body, map, dateFormat, issues)
            : ParseDaily(body, map, dateFormat, issues);

        return new DtrParseResult
        {
            Layout = map.Layout,
            Map = map,
            Headers = headers,
            Rows = parsed,
            Issues = issues,
            LinesRead = body.Count,
            DateFormatUsed = dateFormat,
            DateOrderIsAmbiguous = ambiguous
        };
    }

    // ---- column detection ------------------------------------------------

    private static DtrColumnMap Detect(string[] headers)
    {
        int? Find(string[] aliases) =>
            headers
                .Select((header, index) => (Key: Normalize(header), Index: (int?)index))
                .Where(entry => aliases.Contains(entry.Key))
                .Select(entry => entry.Index)
                .FirstOrDefault();

        var timeIn = Find(TimeInAliases);
        var timeOut = Find(TimeOutAliases);
        var timestamp = Find(TimestampAliases);

        // A bare "time" column alongside a date, with no in/out pair, is a punch log.
        if (timestamp is null && timeIn is null && timeOut is null)
        {
            timestamp = headers
                .Select((header, index) => (Key: Normalize(header), Index: (int?)index))
                .Where(entry => entry.Key == "time")
                .Select(entry => entry.Index)
                .FirstOrDefault();
        }

        return new DtrColumnMap
        {
            EmployeeColumn = Find(EmployeeAliases),
            DateColumn = Find(DateAliases),
            TimeInColumn = timeIn,
            TimeOutColumn = timeOut,
            BreakOutColumn = Find(BreakOutAliases),
            BreakInColumn = Find(BreakInAliases),
            TimestampColumn = timestamp
        };
    }

    private static DtrColumnMap Merge(DtrColumnMap detected, DtrColumnMap? overrides) =>
        overrides is null
            ? detected
            : new DtrColumnMap
            {
                EmployeeColumn = overrides.EmployeeColumn ?? detected.EmployeeColumn,
                DateColumn = overrides.DateColumn ?? detected.DateColumn,
                TimeInColumn = overrides.TimeInColumn ?? detected.TimeInColumn,
                TimeOutColumn = overrides.TimeOutColumn ?? detected.TimeOutColumn,
                BreakOutColumn = overrides.BreakOutColumn ?? detected.BreakOutColumn,
                BreakInColumn = overrides.BreakInColumn ?? detected.BreakInColumn,
                TimestampColumn = overrides.TimestampColumn ?? detected.TimestampColumn
            };

    private static string Normalize(string header) =>
        new(header.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    // ---- date order ------------------------------------------------------

    /// <summary>
    /// Decides whether the file writes dates day-first or month-first by scanning every
    /// date in it. A value above 12 in either position settles the question. When nothing
    /// settles it — a file where every date could be read both ways — the caller is told,
    /// because guessing wrong silently moves attendance into the wrong month.
    /// </summary>
    private static (string Format, bool Ambiguous) DetermineDateOrder(
        List<string[]> rows, DtrColumnMap map, List<DtrImportIssue> issues)
    {
        var column = map.Layout == DtrLayout.PunchLog ? map.TimestampColumn : map.DateColumn;

        if (column is not { } index)
        {
            return ("yyyy-MM-dd", false);
        }

        var firstPartExceedsTwelve = false;
        var secondPartExceedsTwelve = false;
        var sawSeparated = false;

        foreach (var row in rows)
        {
            var raw = Field(row, index);

            if (IsNull(raw))
            {
                continue;
            }

            var datePart = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? raw;
            var parts = datePart.Split('/', '-', '.');

            if (parts.Length != 3)
            {
                continue;
            }

            // A four-digit leading part is a year: the file is already unambiguous.
            if (parts[0].Length == 4)
            {
                continue;
            }

            if (!int.TryParse(parts[0], out var first) || !int.TryParse(parts[1], out var second))
            {
                continue;
            }

            sawSeparated = true;

            if (first > 12) firstPartExceedsTwelve = true;
            if (second > 12) secondPartExceedsTwelve = true;
        }

        if (!sawSeparated)
        {
            return ("yyyy-MM-dd", false);
        }

        if (firstPartExceedsTwelve && secondPartExceedsTwelve)
        {
            issues.Add(new DtrImportIssue(0, "date", "",
                "Some dates read only as day-first and others only as month-first. " +
                "The file mixes two date formats and cannot be imported safely."));

            return ("dd/MM/yyyy", true);
        }

        if (firstPartExceedsTwelve)
        {
            return ("dd/MM/yyyy", false);
        }

        if (secondPartExceedsTwelve)
        {
            return ("MM/dd/yyyy", false);
        }

        // Every date works both ways — assume month-first, and say so loudly.
        return ("MM/dd/yyyy", true);
    }

    // ---- row parsing -----------------------------------------------------

    private static List<ParsedDtrRow> ParseDaily(
        List<string[]> rows, DtrColumnMap map, string dateFormat, List<DtrImportIssue> issues)
    {
        var parsed = new List<ParsedDtrRow>();

        for (var i = 0; i < rows.Count; i++)
        {
            var line = i + 2; // 1-based, plus the header row
            var row = rows[i];

            var key = Field(row, map.EmployeeColumn).Trim();

            if (IsNull(key))
            {
                continue;
            }

            var rawDate = Field(row, map.DateColumn);

            if (!TryParseDate(rawDate, dateFormat, out var date))
            {
                issues.Add(new DtrImportIssue(line, "date", rawDate, "Not a date this file's format explains."));
                continue;
            }

            parsed.Add(new ParsedDtrRow
            {
                EmployeeKey = key,
                Date = date,
                TimeIn = ReadTime(row, map.TimeInColumn, line, "timeIn", issues),
                TimeOut = ReadTime(row, map.TimeOutColumn, line, "timeOut", issues),
                BreakOut = ReadTime(row, map.BreakOutColumn, line, "breakOut", issues),
                BreakIn = ReadTime(row, map.BreakInColumn, line, "breakIn", issues),
                SourceLines = [line]
            });
        }

        return parsed;
    }

    /// <summary>
    /// Groups raw punches into days. Punches are assigned to the calendar date they
    /// carry, so a shift running past midnight arrives as two part-days — those need
    /// correcting after import, or a daily-layout file instead.
    /// </summary>
    private static List<ParsedDtrRow> ParsePunchLog(
        List<string[]> rows, DtrColumnMap map, string dateFormat, List<DtrImportIssue> issues)
    {
        var punches = new List<(string Key, DateOnly Date, TimeOnly Time, int Line)>();

        for (var i = 0; i < rows.Count; i++)
        {
            var line = i + 2;
            var row = rows[i];

            var key = Field(row, map.EmployeeColumn).Trim();

            if (IsNull(key))
            {
                continue;
            }

            var raw = Field(row, map.TimestampColumn).Trim();

            if (IsNull(raw))
            {
                continue;
            }

            var pieces = raw.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var datePiece = pieces.ElementAtOrDefault(0) ?? string.Empty;
            var timePiece = pieces.ElementAtOrDefault(1) ?? string.Empty;

            // A separate date column alongside a bare time column is still a punch log.
            if (string.IsNullOrWhiteSpace(timePiece) && map.DateColumn is not null)
            {
                datePiece = Field(row, map.DateColumn).Trim();
                timePiece = raw;
            }

            if (!TryParseDate(datePiece, dateFormat, out var date))
            {
                issues.Add(new DtrImportIssue(line, "timestamp", raw, "Could not read a date from this punch."));
                continue;
            }

            if (!TryParseTime(timePiece, out var time))
            {
                issues.Add(new DtrImportIssue(line, "timestamp", raw, "Could not read a time from this punch."));
                continue;
            }

            punches.Add((key, date, time, line));
        }

        var parsed = new List<ParsedDtrRow>();

        foreach (var group in punches.GroupBy(p => (p.Key, p.Date)))
        {
            var ordered = group.OrderBy(p => p.Time).ToList();
            var lines = ordered.Select(p => p.Line).ToArray();

            if (ordered.Count == 1)
            {
                issues.Add(new DtrImportIssue(lines[0], "punches", ordered[0].Time.ToString("HH:mm"),
                    $"Only one punch on {group.Key.Date:yyyy-MM-dd} — recorded as a time in, " +
                    "with no time out. Check for a shift crossing midnight."));

                parsed.Add(new ParsedDtrRow
                {
                    EmployeeKey = group.Key.Key,
                    Date = group.Key.Date,
                    TimeIn = ordered[0].Time,
                    SourceLines = lines
                });

                continue;
            }

            // Four punches is the usual in / break out / break in / out pattern.
            var hasBreak = ordered.Count >= 4;

            parsed.Add(new ParsedDtrRow
            {
                EmployeeKey = group.Key.Key,
                Date = group.Key.Date,
                TimeIn = ordered[0].Time,
                TimeOut = ordered[^1].Time,
                BreakOut = hasBreak ? ordered[1].Time : null,
                BreakIn = hasBreak ? ordered[2].Time : null,
                SourceLines = lines
            });

            if (ordered.Count == 3)
            {
                issues.Add(new DtrImportIssue(lines[1], "punches", ordered[1].Time.ToString("HH:mm"),
                    "Three punches on this day: the middle one was ignored because a break " +
                    "needs both an out and an in."));
            }
        }

        return parsed;
    }

    // ---- field helpers ---------------------------------------------------

    private static TimeOnly? ReadTime(
        string[] row, int? column, int line, string field, List<DtrImportIssue> issues)
    {
        var raw = Field(row, column);

        if (IsNull(raw))
        {
            return null;
        }

        if (TryParseTime(raw, out var time))
        {
            return time;
        }

        issues.Add(new DtrImportIssue(line, field, raw, "Not a time this file's format explains."));
        return null;
    }

    private static string Field(string[] row, int? column) =>
        column is { } index && index >= 0 && index < row.Length ? row[index] : string.Empty;

    private static bool IsNull(string? value) =>
        value is null || NullMarkers.Contains(value.Trim().ToLowerInvariant());

    private static bool TryParseDate(string raw, string preferredFormat, out DateOnly date)
    {
        raw = raw.Trim();

        var formats = new[]
        {
            "yyyy-MM-dd", "yyyy/MM/dd", "yyyyMMdd",
            preferredFormat,
            preferredFormat.Replace('/', '-'),
            preferredFormat.Replace('/', '.'),
            preferredFormat.Replace("dd", "d").Replace("MM", "M"),
            preferredFormat.Replace('/', '-').Replace("dd", "d").Replace("MM", "M")
        };

        foreach (var format in formats.Distinct())
        {
            if (DateOnly.TryParseExact(raw, format, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date))
            {
                return true;
            }
        }

        date = default;
        return false;
    }

    private static bool TryParseTime(string raw, out TimeOnly time)
    {
        raw = raw.Trim().ToUpperInvariant().Replace(".", string.Empty);

        string[] formats =
        [
            "HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss",
            "hh:mm tt", "h:mm tt", "hh:mm:ss tt", "h:mm:ss tt",
            "HHmm", "HHmmss"
        ];

        foreach (var format in formats)
        {
            if (TimeOnly.TryParseExact(raw, format, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out time))
            {
                return true;
            }
        }

        time = default;
        return false;
    }
}
