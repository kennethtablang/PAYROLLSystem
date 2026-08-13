using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// The itemised breakdown behind a payslip. Every figure on a payslip traces to a line
/// here showing its quantity and rate, which is what makes a disputed computation
/// answerable without re-running payroll.
/// </summary>
public class PayslipLine : AuditableEntity
{
    public Guid PayslipId { get; set; }
    public Payslip Payslip { get; set; } = null!;

    public PayslipLineCategory Category { get; set; }

    /// <summary>Stable identifier, e.g. <c>BASIC</c>, <c>OT_REG</c>, <c>SSS_EE</c>, <c>WTAX</c>.</summary>
    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Hours, days or units. Null for flat amounts.</summary>
    public decimal? Quantity { get; set; }

    /// <summary>Rate per unit, or the premium multiplier where one applies.</summary>
    public decimal? Rate { get; set; }
    public decimal? Multiplier { get; set; }

    /// <summary>Rounded to 2 dp. Header totals are the sum of these, so a payslip always adds up.</summary>
    public decimal Amount { get; set; }

    /// <summary>Drives the withholding-tax base for earning lines.</summary>
    public bool IsTaxable { get; set; }

    public int SortOrder { get; set; }
}
