using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// Single-row entity holding the company's payroll policy choices. These are the knobs
/// that differ legitimately between Philippine employers, so they are configuration
/// rather than constants in the engine.
/// </summary>
public class PayrollSetting : AuditableEntity
{
    // ---- Rate derivation -------------------------------------------------
    /// <summary>
    /// Divisor in <c>DailyRate = MonthlyRate × 12 ÷ FactorDays</c>.
    /// 313 = 6-day week less Sundays; 261 = 5-day week; 365 = all days paid;
    /// 393.5 = 5-day week with rest days and holidays factored in.
    /// </summary>
    public decimal WorkingDaysFactor { get; set; } = 313m;

    public decimal StandardHoursPerDay { get; set; } = 8m;

    // ---- Night differential ---------------------------------------------
    public TimeOnly NightDifferentialStart { get; set; } = new(22, 0);
    public TimeOnly NightDifferentialEnd { get; set; } = new(6, 0);

    // ---- Pay cycle -------------------------------------------------------
    public PayFrequency DefaultPayFrequency { get; set; } = PayFrequency.SemiMonthly;

    /// <summary>When monthly statutory contributions are taken on a semi-monthly cycle.</summary>
    public ContributionSchedule ContributionSchedule { get; set; } = ContributionSchedule.SecondPayrollOnly;

    // ---- Tax -------------------------------------------------------------
    /// <summary>
    /// Combined 13th month pay and other benefits are exempt up to this amount;
    /// the excess is taxable. ₱90,000 under the TRAIN law.
    /// </summary>
    public decimal ThirteenthMonthTaxExemptionCap { get; set; } = 90_000m;

    /// <summary>Re-compute tax on an annualised basis in the final run of the year.</summary>
    public bool AnnualizeTaxOnFinalPeriod { get; set; } = true;

    // ---- Controls --------------------------------------------------------
    /// <summary>Require the approver of a payroll run to differ from whoever calculated it.</summary>
    public bool EnforceSeparationOfDuties { get; set; } = true;

    /// <summary>Deduct late and undertime from pay, rather than tracking them for discipline only.</summary>
    public bool DeductLateAndUndertime { get; set; } = true;

    public string CurrencyCode { get; set; } = "PHP";
}
