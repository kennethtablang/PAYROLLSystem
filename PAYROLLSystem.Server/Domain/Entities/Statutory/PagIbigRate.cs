namespace PAYROLLSystem.Server.Domain.Entities.Statutory;

/// <summary>
/// Pag-IBIG (HDMF) contribution. The employee rate steps up at a compensation threshold,
/// and both shares are computed on a capped "fund salary".
/// </summary>
public class PagIbigRate : AuditableEntity
{
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Compensation at or below this uses the lower employee rate.</summary>
    public decimal LowerCompensationThreshold { get; set; }

    public decimal EmployeeRateAtOrBelowThreshold { get; set; }
    public decimal EmployeeRateAboveThreshold { get; set; }
    public decimal EmployerRate { get; set; }

    /// <summary>
    /// Compensation above this is treated as if it were this amount, capping the
    /// mandatory contribution. Voluntary contributions above the cap are out of scope.
    /// </summary>
    public decimal MaximumFundSalary { get; set; }

    public string? CircularReference { get; set; }
}
