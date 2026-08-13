namespace PAYROLLSystem.Server.Domain.Entities;

public class LeaveType : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Unpaid leave still records the absence but produces no earning line.</summary>
    public bool IsPaid { get; set; } = true;

    /// <summary>Credits granted per calendar year, pro-rated for mid-year hires.</summary>
    public decimal DefaultDaysPerYear { get; set; }

    public bool CarryOverAllowed { get; set; }
    public decimal? MaxCarryOverDays { get; set; }

    /// <summary>Service Incentive Leave is convertible to cash if unused (Art. 95).</summary>
    public bool IsConvertibleToCash { get; set; }

    /// <summary>Statutory leaves (maternity, paternity, solo parent) are not company-granted credits.</summary>
    public bool IsStatutory { get; set; }

    public bool RequiresAttachment { get; set; }
    public bool IsActive { get; set; } = true;
}
