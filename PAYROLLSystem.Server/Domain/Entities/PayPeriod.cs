using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class PayPeriod : AuditableEntity
{
    /// <summary>Human-readable identifier, e.g. <c>2026-08-B</c> for the second half of August.</summary>
    public string Code { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>Date the money reaches the employee. Selects which statutory rates apply.</summary>
    public DateOnly PayDate { get; set; }

    public PayFrequency Frequency { get; set; } = PayFrequency.SemiMonthly;

    /// <summary>
    /// Ordinal of this period within its month (1 or 2 for semi-monthly). Drives the
    /// contribution schedule — monthly contributions are typically taken on period 2.
    /// </summary>
    public int PeriodOfMonth { get; set; } = 1;

    public int Year { get; set; }
    public int Month { get; set; }

    public PayPeriodStatus Status { get; set; } = PayPeriodStatus.Open;

    public ICollection<PayrollRun> PayrollRuns { get; set; } = [];
}
