namespace PAYROLLSystem.Server.Domain.Entities;

public class Position : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Indicative salary band; the employee's actual rate lives on the employee record.</summary>
    public decimal? MinimumRate { get; set; }
    public decimal? MaximumRate { get; set; }

    /// <summary>
    /// Managerial and supervisory staff are not entitled to overtime, night differential
    /// or premium pay under the Labor Code.
    /// </summary>
    public bool IsManagerial { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = [];
}
