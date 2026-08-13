namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// Catalogue of pay components on top of basic salary (rice subsidy, meal, transport,
/// COLA, hazard pay…). Whether a component is taxable, and whether it enjoys a
/// de-minimis exemption up to a monthly cap, is defined here once.
/// </summary>
public class AllowanceDefinition : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public bool IsTaxable { get; set; } = true;

    /// <summary>
    /// De-minimis benefits are exempt up to <see cref="DeMinimisMonthlyCap"/>;
    /// the excess is added to the "other benefits" pool tested against the ₱90,000 threshold.
    /// </summary>
    public bool IsDeMinimis { get; set; }
    public decimal? DeMinimisMonthlyCap { get; set; }

    /// <summary>Included in the basis for 13th month pay (basic-salary components only).</summary>
    public bool IsPartOfThirteenthMonthBase { get; set; }

    /// <summary>Included in the compensation basis for SSS / PhilHealth / Pag-IBIG.</summary>
    public bool IsPartOfContributionBase { get; set; }

    /// <summary>Prorated when the employee has unpaid absences in the period.</summary>
    public bool IsProratedByAttendance { get; set; }

    public bool IsActive { get; set; } = true;
}

public class EmployeeAllowance : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid AllowanceDefinitionId { get; set; }
    public AllowanceDefinition AllowanceDefinition { get; set; } = null!;

    /// <summary>Amount per payroll run of the employee's pay frequency.</summary>
    public decimal Amount { get; set; }

    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    public string? Remarks { get; set; }
}
