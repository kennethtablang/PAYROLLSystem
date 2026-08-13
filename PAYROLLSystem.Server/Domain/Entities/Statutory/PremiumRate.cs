namespace PAYROLLSystem.Server.Domain.Entities.Statutory;

/// <summary>
/// The DOLE premium-pay matrix, held as data so a policy change or a company practice
/// more generous than the statutory minimum is a configuration edit, not a code change.
/// </summary>
public class PremiumRate : AuditableEntity
{
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Stable identifier, e.g. <c>OT_REG</c>, <c>HOL_REG_RD_OT</c>.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Multiplier applied to the hourly rate, e.g. 1.25 for ordinary overtime.</summary>
    public decimal Multiplier { get; set; }

    /// <summary>Set for the night differential, which adds to the applicable rate instead of replacing it.</summary>
    public bool IsAdditive { get; set; }

    public string? LegalBasis { get; set; }
    public bool IsActive { get; set; } = true;
}
