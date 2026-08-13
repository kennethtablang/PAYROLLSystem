using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class Holiday : AuditableEntity
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public HolidayType Type { get; set; }

    /// <summary>Clear for local holidays; <see cref="Location"/> then names the city or province.</summary>
    public bool IsNationwide { get; set; } = true;
    public string? Location { get; set; }

    /// <summary>
    /// Movable holidays (Eid, and dates moved by proclamation) are declared annually,
    /// so each year gets its own row rather than a recurring rule.
    /// </summary>
    public bool IsMovable { get; set; }

    public string? Remarks { get; set; }
}
