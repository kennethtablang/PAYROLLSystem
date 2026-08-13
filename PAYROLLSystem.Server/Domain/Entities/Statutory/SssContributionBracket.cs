namespace PAYROLLSystem.Server.Domain.Entities.Statutory;

/// <summary>
/// One row of the SSS contribution schedule. Peso amounts are stored rather than derived
/// from a rate, because remittance must match the published table exactly — SSS rounds
/// its own table in places a straight percentage would not.
/// </summary>
public class SssContributionBracket : AuditableEntity
{
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }

    /// <summary>Monthly compensation range this bracket applies to. Open-ended at the top.</summary>
    public decimal CompensationFrom { get; set; }
    public decimal? CompensationTo { get; set; }

    /// <summary>Total Monthly Salary Credit, regular plus WISP.</summary>
    public decimal MonthlySalaryCredit { get; set; }

    /// <summary>Portion of the MSC covered by the regular SS programme (capped).</summary>
    public decimal RegularMsc { get; set; }

    /// <summary>
    /// Portion above the regular cap, covered by the Worker's Investment and Savings
    /// Programme. Reported as its own line on the payslip and the remittance.
    /// </summary>
    public decimal WispMsc { get; set; }

    public decimal EmployeeContribution { get; set; }
    public decimal EmployerContribution { get; set; }

    public decimal EmployeeWispContribution { get; set; }
    public decimal EmployerWispContribution { get; set; }

    /// <summary>Employees' Compensation — employer only, never deducted from the employee.</summary>
    public decimal EmployerEcContribution { get; set; }

    public decimal TotalEmployeeShare => EmployeeContribution + EmployeeWispContribution;
    public decimal TotalEmployerShare =>
        EmployerContribution + EmployerWispContribution + EmployerEcContribution;
}
