namespace PAYROLLSystem.Server.Features.Attendance.Import;

/// <summary>
/// How the source file lays out attendance. Biometric devices export one or the other,
/// so both are supported rather than betting on a single vendor's format.
/// </summary>
public enum DtrLayout
{
    /// <summary>One row per employee per date, with separate in and out columns.</summary>
    Daily = 1,

    /// <summary>One row per punch — employee and a timestamp. Grouped into days on import.</summary>
    PunchLog = 2
}

/// <summary>Which source column feeds which field. Auto-detected, overridable by the caller.</summary>
public record DtrColumnMap
{
    public int? EmployeeColumn { get; init; }
    public int? DateColumn { get; init; }
    public int? TimeInColumn { get; init; }
    public int? TimeOutColumn { get; init; }
    public int? BreakOutColumn { get; init; }
    public int? BreakInColumn { get; init; }

    /// <summary>Combined date and time, for punch-log exports.</summary>
    public int? TimestampColumn { get; init; }

    public DtrLayout Layout =>
        TimestampColumn is not null && TimeInColumn is null && TimeOutColumn is null
            ? DtrLayout.PunchLog
            : DtrLayout.Daily;

    public bool IsUsable => EmployeeColumn is not null
        && (Layout == DtrLayout.PunchLog
            ? TimestampColumn is not null
            : DateColumn is not null && (TimeInColumn is not null || TimeOutColumn is not null));
}

/// <summary>One employee-day assembled from the file, before it touches the database.</summary>
public record ParsedDtrRow
{
    public string EmployeeKey { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public TimeOnly? TimeIn { get; init; }
    public TimeOnly? TimeOut { get; init; }
    public TimeOnly? BreakOut { get; init; }
    public TimeOnly? BreakIn { get; init; }

    /// <summary>Source line numbers this day was assembled from, for error reporting.</summary>
    public IReadOnlyCollection<int> SourceLines { get; init; } = [];
}

public record DtrImportIssue(int Line, string Field, string Value, string Problem);

public record DtrParseResult
{
    public DtrLayout Layout { get; init; }
    public DtrColumnMap Map { get; init; } = new();
    public IReadOnlyCollection<string> Headers { get; init; } = [];
    public IReadOnlyCollection<ParsedDtrRow> Rows { get; init; } = [];
    public IReadOnlyCollection<DtrImportIssue> Issues { get; init; } = [];

    public int LinesRead { get; init; }

    /// <summary>The date order the file was read with, e.g. <c>MM/dd/yyyy</c>.</summary>
    public string DateFormatUsed { get; init; } = string.Empty;

    /// <summary>
    /// Set when every date in the file could be read either day-first or month-first.
    /// The caller must confirm — reading 03/04 the wrong way moves a whole day's pay
    /// into a different month.
    /// </summary>
    public bool DateOrderIsAmbiguous { get; init; }
}

public record DtrImportResult
{
    public bool DryRun { get; init; }
    public DtrLayout Layout { get; init; }
    public string DateFormatUsed { get; init; } = string.Empty;
    public bool DateOrderIsAmbiguous { get; init; }

    public int LinesRead { get; init; }
    public int DaysParsed { get; init; }
    public int DaysApplied { get; init; }
    public int DaysSkippedLocked { get; init; }
    public int DaysSkippedNoRecord { get; init; }

    public IReadOnlyCollection<string> UnmatchedEmployees { get; init; } = [];
    public IReadOnlyCollection<DtrImportIssue> Issues { get; init; } = [];
    public IReadOnlyCollection<string> Headers { get; init; } = [];
}
