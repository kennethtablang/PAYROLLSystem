using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities.Statutory;

/// <summary>
/// A row of the BIR withholding tax table (RR 11-2018 Annex E, as amended by the TRAIN
/// law). One set of brackets per pay frequency, plus an Annual set used for the
/// year-end annualisation and BIR 2316.
/// </summary>
public class WithholdingTaxBracket : AuditableEntity
{
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Which table this row belongs to. Annual rows drive year-end annualisation.</summary>
    public PayFrequency? PayFrequency { get; set; }

    /// <summary>Null <see cref="PayFrequency"/> marks the annual table.</summary>
    public bool IsAnnualTable => PayFrequency is null;

    public decimal BracketFrom { get; set; }

    /// <summary>Null on the top, open-ended bracket.</summary>
    public decimal? BracketTo { get; set; }

    /// <summary>Fixed tax on the lower bound of this bracket.</summary>
    public decimal BaseTax { get; set; }

    /// <summary>Marginal rate applied to income above <see cref="BracketFrom"/>, e.g. 0.20 for 20%.</summary>
    public decimal RateOnExcess { get; set; }

    public string? Reference { get; set; }
}
