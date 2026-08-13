namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>
/// Base for every persisted entity. The audit columns are populated by a
/// <c>SaveChanges</c> interceptor rather than by callers.
/// </summary>
public abstract class AuditableEntity
{
    /// <summary>
    /// Version 7 GUIDs are time-ordered, so they cluster well as a primary key
    /// instead of fragmenting the index the way random GUIDs do.
    /// </summary>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedOn { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? ModifiedOn { get; set; }
    public string? ModifiedBy { get; set; }
}
