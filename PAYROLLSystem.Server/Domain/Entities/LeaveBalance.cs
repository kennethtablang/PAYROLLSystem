namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>One ledger row per employee, per leave type, per calendar year.</summary>
public class LeaveBalance : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid LeaveTypeId { get; set; }
    public LeaveType LeaveType { get; set; } = null!;

    public int Year { get; set; }

    /// <summary>Days carried over from the previous year.</summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>Credits granted this year (pro-rated for mid-year hires).</summary>
    public decimal Credited { get; set; }

    public decimal Used { get; set; }

    /// <summary>Manual correction, positive or negative, with the reason recorded.</summary>
    public decimal Adjustment { get; set; }
    public string? AdjustmentReason { get; set; }

    /// <summary>Days paid out as cash rather than taken.</summary>
    public decimal ConvertedToCash { get; set; }

    public decimal Remaining => OpeningBalance + Credited + Adjustment - Used - ConvertedToCash;
}
