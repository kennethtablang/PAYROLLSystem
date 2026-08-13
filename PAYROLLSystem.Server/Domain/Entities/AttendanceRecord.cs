using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// One row per employee per calendar day — the daily time record. The raw punches are
/// kept alongside the derived hour buckets so a disputed payslip can be traced back
/// to the clock data it came from.
/// </summary>
public class AttendanceRecord : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public DateOnly Date { get; set; }

    // ---- Raw punches ----------------------------------------------------
    public TimeOnly? TimeIn { get; set; }
    public TimeOnly? TimeOut { get; set; }
    public TimeOnly? BreakOut { get; set; }
    public TimeOnly? BreakIn { get; set; }

    /// <summary>Set when TimeOut falls on the following calendar day (graveyard shift).</summary>
    public bool CrossesMidnight { get; set; }

    // ---- Day classification ---------------------------------------------
    /// <summary>Null on an ordinary working day.</summary>
    public HolidayType? HolidayType { get; set; }

    /// <summary>
    /// Rest day per the employee's schedule. Combined with <see cref="HolidayType"/>
    /// this selects the premium multiplier.
    /// </summary>
    public bool IsRestDay { get; set; }

    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public AttendanceSource Source { get; set; } = AttendanceSource.Manual;

    // ---- Derived hour buckets -------------------------------------------
    public decimal RegularHours { get; set; }
    public decimal LateMinutes { get; set; }
    public decimal UndertimeMinutes { get; set; }

    /// <summary>Hours between 22:00 and 06:00, entitled to the night differential.</summary>
    public decimal NightDifferentialHours { get; set; }

    /// <summary>Rendered overtime, whether or not approved.</summary>
    public decimal OvertimeHoursRendered { get; set; }

    /// <summary>
    /// Overtime that carries an approved <see cref="OvertimeRequest"/>. Only this
    /// figure is paid — rendered-but-unapproved overtime is recorded, not compensated.
    /// </summary>
    public decimal OvertimeHoursApproved { get; set; }

    public bool IsHalfDay { get; set; }
    public string? Remarks { get; set; }

    /// <summary>Set once a posted payroll run has consumed this record.</summary>
    public bool IsLocked { get; set; }
}
