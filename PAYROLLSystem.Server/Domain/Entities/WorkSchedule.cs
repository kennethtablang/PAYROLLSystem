namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// A named weekly shift pattern (e.g. "Regular Office 8-5, Mon-Fri").
/// Which days are rest days is part of the pattern, not the employee.
/// </summary>
public class WorkSchedule : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Paid hours in a full working day. Drives the hourly rate derivation.</summary>
    public decimal StandardHoursPerDay { get; set; } = 8m;

    /// <summary>Grace period before a late arrival becomes deductible.</summary>
    public int GracePeriodMinutes { get; set; }

    public bool IsFlexible { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<WorkScheduleDay> Days { get; set; } = [];
    public ICollection<Employee> Employees { get; set; } = [];
}

public class WorkScheduleDay : AuditableEntity
{
    public Guid WorkScheduleId { get; set; }
    public WorkSchedule WorkSchedule { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public bool IsRestDay { get; set; }

    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }

    /// <summary>Unpaid break, subtracted from hours worked.</summary>
    public int BreakMinutes { get; set; } = 60;
}
