namespace PAYROLLSystem.Server.Domain.Enums;

public enum PayPeriodStatus
{
    Open = 1,
    Processing = 2,
    Closed = 3
}

public enum PayrollRunType
{
    Regular = 1,
    ThirteenthMonth = 2,
    FinalPay = 3,
    Adjustment = 4,
    Bonus = 5
}

/// <summary>
/// A run is recomputable while Draft or Calculated, and immutable from Approved onward.
/// Corrections after approval go through a separate <see cref="PayrollRunType.Adjustment"/> run.
/// </summary>
public enum PayrollRunStatus
{
    Draft = 1,
    Calculated = 2,
    Approved = 3,
    Posted = 4,
    Paid = 5,
    Cancelled = 6
}

public enum PayslipLineCategory
{
    Earning = 1,
    Deduction = 2,
    /// <summary>Employer share — never affects net pay, but required for remittance reports.</summary>
    EmployerContribution = 3,
    /// <summary>Reference figures only (e.g. YTD totals, taxable base).</summary>
    Informational = 4
}

/// <summary>
/// On a semi-monthly cycle the statutory contributions are computed monthly,
/// then applied to payroll runs according to this strategy.
/// </summary>
public enum ContributionSchedule
{
    SecondPayrollOnly = 1,
    FirstPayrollOnly = 2,
    SplitEvenly = 3
}
