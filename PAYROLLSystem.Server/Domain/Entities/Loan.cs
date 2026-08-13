using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class Loan : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public LoanType Type { get; set; }

    /// <summary>Reference number issued by SSS / Pag-IBIG, or the company's own voucher number.</summary>
    public string? ReferenceNumber { get; set; }

    public decimal PrincipalAmount { get; set; }

    /// <summary>Total interest and fees over the life of the loan, if any.</summary>
    public decimal InterestAmount { get; set; }

    public decimal TotalAmountDue => PrincipalAmount + InterestAmount;

    public int TermMonths { get; set; }

    /// <summary>Amount deducted per payroll run. Set explicitly rather than derived, because
    /// SSS and Pag-IBIG publish the amortisation figure directly on the loan voucher.</summary>
    public decimal AmortizationPerPeriod { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    /// <summary>Deduct on the first payroll of the month, the second, or every run.</summary>
    public ContributionSchedule DeductionSchedule { get; set; } = ContributionSchedule.SecondPayrollOnly;

    public decimal TotalPaid { get; set; }
    public decimal OutstandingBalance { get; set; }

    public LoanStatus Status { get; set; } = LoanStatus.Active;
    public string? Remarks { get; set; }

    public ICollection<LoanPayment> Payments { get; set; } = [];
}

/// <summary>
/// One row per amortisation actually taken, always tied to the payslip that took it —
/// so a cancelled payroll run can reverse the ledger cleanly.
/// </summary>
public class LoanPayment : AuditableEntity
{
    public Guid LoanId { get; set; }
    public Loan Loan { get; set; } = null!;

    public Guid? PayslipId { get; set; }
    public Payslip? Payslip { get; set; }

    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }

    /// <summary>Loan balance after this payment, for statement reconstruction.</summary>
    public decimal BalanceAfter { get; set; }

    /// <summary>Set for payments recorded outside payroll (e.g. cash settlement).</summary>
    public bool IsManualPayment { get; set; }

    public string? Remarks { get; set; }
}
