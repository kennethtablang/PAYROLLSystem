namespace PAYROLLSystem.Server.Domain.Entities;

public class Department : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Optional cost centre used to group departments on the payroll register.</summary>
    public string? CostCenter { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = [];
}
