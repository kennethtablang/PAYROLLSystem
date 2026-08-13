using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class PayrollRun : AuditableEntity
{
    public Guid PayPeriodId { get; set; }
    public PayPeriod PayPeriod { get; set; } = null!;

    public string RunNumber { get; set; } = string.Empty;
    public PayrollRunType RunType { get; set; } = PayrollRunType.Regular;
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;

    public string? Description { get; set; }

    // ---- Lifecycle trail ------------------------------------------------
    public string? CalculatedBy { get; set; }
    public DateTimeOffset? CalculatedOn { get; set; }

    /// <summary>
    /// Separation of duties: by default the approver must differ from
    /// <see cref="CalculatedBy"/>. Enforced in the service, configurable in settings.
    /// </summary>
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedOn { get; set; }

    public string? PostedBy { get; set; }
    public DateTimeOffset? PostedOn { get; set; }

    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledOn { get; set; }
    public string? CancellationReason { get; set; }

    // ---- Roll-up totals (sum of the payslips) ---------------------------
    public int EmployeeCount { get; set; }
    public decimal TotalGrossPay { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPay { get; set; }
    public decimal TotalEmployerContributions { get; set; }
    public decimal TotalWithholdingTax { get; set; }

    public ICollection<Payslip> Payslips { get; set; } = [];
}
