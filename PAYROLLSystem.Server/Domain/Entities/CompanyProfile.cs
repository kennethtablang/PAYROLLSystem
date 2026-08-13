namespace PAYROLLSystem.Server.Domain.Entities;

/// <summary>Single-row entity. The employer identifiers here appear on every remittance report.</summary>
public class CompanyProfile : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? TradeName { get; set; }

    public string? Tin { get; set; }
    public string? RdoCode { get; set; }

    public string? SssEmployerNumber { get; set; }
    public string? PhilHealthEmployerNumber { get; set; }
    public string? PagIbigEmployerNumber { get; set; }

    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? Province { get; set; }
    public string? PostalCode { get; set; }
    public string? ContactNumber { get; set; }
    public string? Email { get; set; }

    /// <summary>Signatory printed on BIR 2316 and remittance forms.</summary>
    public string? AuthorizedSignatory { get; set; }
    public string? SignatoryPosition { get; set; }

    public string? LogoPath { get; set; }
}
