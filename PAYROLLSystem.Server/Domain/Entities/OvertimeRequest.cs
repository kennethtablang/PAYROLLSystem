using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class OvertimeRequest : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public DateOnly Date { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }

    public decimal RequestedHours { get; set; }

    /// <summary>May be trimmed by the approver to the hours actually credited.</summary>
    public decimal ApprovedHours { get; set; }

    public string? Reason { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTimeOffset FiledOn { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? DecidedOn { get; set; }
    public string? DecisionRemarks { get; set; }
}
