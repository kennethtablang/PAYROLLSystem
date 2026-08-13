namespace PAYROLLSystem.Server.Domain.Enums;

/// <summary>
/// Philippine holiday classification. Combined with <c>AttendanceRecord.IsRestDay</c>
/// this composes the full DOLE premium-pay matrix — e.g. a regular holiday that also
/// falls on the employee's rest day.
/// </summary>
public enum HolidayType
{
    RegularHoliday = 1,
    SpecialNonWorkingDay = 2,
    SpecialWorkingDay = 3
}

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    OnLeave = 3,
    Holiday = 4,
    RestDay = 5,
    HalfDay = 6,
    Suspended = 7
}

public enum AttendanceSource
{
    Manual = 1,
    Import = 2,
    Biometric = 3,
    Generated = 4
}

/// <summary>Shared approval lifecycle for overtime and leave requests.</summary>
public enum ApprovalStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
