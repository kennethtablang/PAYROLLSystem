namespace PAYROLLSystem.Server.Domain.Entities.Statutory;

/// <summary>
/// PhilHealth premium is a straight percentage of monthly basic salary, clamped between
/// an income floor and ceiling, then split between employee and employer.
/// </summary>
public class PhilHealthRate : AuditableEntity
{
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Total premium rate as a fraction, e.g. 0.05 for 5%.</summary>
    public decimal PremiumRate { get; set; }

    /// <summary>Salaries at or below the floor pay the floor premium.</summary>
    public decimal IncomeFloor { get; set; }

    /// <summary>Salaries at or above the ceiling pay the ceiling premium.</summary>
    public decimal IncomeCeiling { get; set; }

    /// <summary>Employee's portion of the total premium, e.g. 0.5 for an even split.</summary>
    public decimal EmployeeSharePercent { get; set; } = 0.5m;

    public string? CircularReference { get; set; }
}
