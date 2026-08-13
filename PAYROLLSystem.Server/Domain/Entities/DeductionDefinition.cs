namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// Catalogue of recurring non-statutory deductions (union dues, HMO share,
/// canteen, uniform). Statutory deductions and loans are modelled separately
/// because they carry their own computation and reporting rules.
/// </summary>
public class DeductionDefinition : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>
    /// Reduces the taxable base — true only for deductions the BIR recognises,
    /// such as the employee share of a qualified retirement plan.
    /// </summary>
    public bool ReducesTaxableIncome { get; set; }

    public bool IsActive { get; set; } = true;
}

public class EmployeeDeduction : AuditableEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public Guid DeductionDefinitionId { get; set; }
    public DeductionDefinition DeductionDefinition { get; set; } = null!;

    public decimal Amount { get; set; }

    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    public string? Remarks { get; set; }
}
