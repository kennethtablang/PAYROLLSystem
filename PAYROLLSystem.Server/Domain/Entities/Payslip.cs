using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// A single employee's pay for a single run. Carries a snapshot of the rates and
/// identifiers used at computation time, so a reprint years later reproduces the
/// original figures even after the employee's rate, department or name has changed.
/// </summary>
public class Payslip : AuditableEntity
{
    public Guid PayrollRunId { get; set; }
    public PayrollRun PayrollRun { get; set; } = null!;

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public string PayslipNumber { get; set; } = string.Empty;

    // ---- Snapshot at computation time -----------------------------------
    public string EmployeeNoSnapshot { get; set; } = string.Empty;
    public string EmployeeNameSnapshot { get; set; } = string.Empty;
    public string? DepartmentSnapshot { get; set; }
    public string? PositionSnapshot { get; set; }

    public PayType PayTypeSnapshot { get; set; }
    public decimal BaseRateSnapshot { get; set; }
    public decimal DailyRateSnapshot { get; set; }
    public decimal HourlyRateSnapshot { get; set; }

    /// <summary>SSS Monthly Salary Credit the contribution was computed on.</summary>
    public decimal MonthlySalaryCreditSnapshot { get; set; }

    // ---- Attendance summary ---------------------------------------------
    public decimal DaysWorked { get; set; }
    public decimal RegularHours { get; set; }
    public decimal OvertimeHours { get; set; }
    public decimal NightDifferentialHours { get; set; }
    public decimal LateMinutes { get; set; }
    public decimal UndertimeMinutes { get; set; }
    public decimal AbsentDays { get; set; }
    public decimal PaidLeaveDays { get; set; }
    public decimal UnpaidLeaveDays { get; set; }

    // ---- Money totals (each the sum of its rounded lines) ----------------
    public decimal BasicPay { get; set; }
    public decimal GrossPay { get; set; }

    /// <summary>Gross less non-taxable components — the base the tax table is applied to.</summary>
    public decimal TaxableIncome { get; set; }
    public decimal NonTaxableIncome { get; set; }

    public decimal TotalEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalEmployeeContributions { get; set; }
    public decimal TotalEmployerContributions { get; set; }
    public decimal WithholdingTax { get; set; }
    public decimal TotalLoanPayments { get; set; }
    public decimal NetPay { get; set; }

    // ---- Year-to-date, as of this payslip -------------------------------
    public decimal YtdGrossPay { get; set; }
    public decimal YtdTaxableIncome { get; set; }
    public decimal YtdWithholdingTax { get; set; }
    public decimal YtdEmployeeContributions { get; set; }

    public string? Remarks { get; set; }

    public ICollection<PayslipLine> Lines { get; set; } = [];
    public ICollection<LoanPayment> LoanPayments { get; set; } = [];
}
