using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class LeaveRequest : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid LeaveTypeId { get; set; }
    public LeaveType LeaveType { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>Working days consumed — excludes rest days and holidays in the span. Half days allowed.</summary>
    public decimal Days { get; set; }

    public bool IsHalfDay { get; set; }
    public string? Reason { get; set; }
    public string? AttachmentPath { get; set; }

    /// <summary>
    /// Snapshotted at filing time from the leave type, so later reclassification of the
    /// type does not silently change how an already-approved leave was paid.
    /// </summary>
    public bool IsPaid { get; set; }

    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public DateTimeOffset FiledOn { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? DecidedOn { get; set; }
    public string? DecisionRemarks { get; set; }
}
