using PAYROLLSystem.Server.Common;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Features.Employees;

public record EmployeeListItem
{
    public Guid Id { get; init; }
    public string EmployeeNo { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? DepartmentName { get; init; }
    public string? PositionTitle { get; init; }
    public EmploymentStatus EmploymentStatus { get; init; }
    public PayType PayType { get; init; }
    public decimal BaseRate { get; init; }
    public DateOnly HireDate { get; init; }
    public DateOnly? SeparationDate { get; init; }
    public bool IsActive { get; init; }
    public bool HasLogin { get; init; }
}

public record EmployeeDetail : EmployeeListItem
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public string? Suffix { get; init; }

    public DateOnly? BirthDate { get; init; }
    public Sex? Sex { get; init; }
    public CivilStatus? CivilStatus { get; init; }

    public string? Email { get; init; }
    public string? MobileNumber { get; init; }
    public string? AddressLine { get; init; }
    public string? City { get; init; }
    public string? Province { get; init; }
    public string? PostalCode { get; init; }

    public DateOnly? RegularizationDate { get; init; }
    public string? SeparationReason { get; init; }

    public Guid? DepartmentId { get; init; }
    public Guid? PositionId { get; init; }
    public Guid? WorkScheduleId { get; init; }
    public string? WorkScheduleName { get; init; }

    public PayFrequency PayFrequency { get; init; }
    public bool IsMinimumWageEarner { get; init; }
    public bool IsExemptFromSss { get; init; }
    public bool IsExemptFromPhilHealth { get; init; }
    public bool IsExemptFromPagIbig { get; init; }

    public string? Tin { get; init; }
    public string? SssNumber { get; init; }
    public string? PhilHealthNumber { get; init; }
    public string? PagIbigNumber { get; init; }

    public string? BankName { get; init; }
    public string? BankAccountNumber { get; init; }
}

/// <summary>
/// Create and update share a shape. <c>EmployeeNo</c> is not on it: the server issues
/// the number on create and it never changes afterwards, so it is not the client's to set.
/// </summary>
public record EmployeeWriteRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public string? Suffix { get; init; }

    public DateOnly? BirthDate { get; init; }
    public Sex? Sex { get; init; }
    public CivilStatus? CivilStatus { get; init; }

    public string? Email { get; init; }
    public string? MobileNumber { get; init; }
    public string? AddressLine { get; init; }
    public string? City { get; init; }
    public string? Province { get; init; }
    public string? PostalCode { get; init; }

    public DateOnly HireDate { get; init; }
    public DateOnly? RegularizationDate { get; init; }
    public EmploymentStatus EmploymentStatus { get; init; } = EmploymentStatus.Probationary;

    public Guid? DepartmentId { get; init; }
    public Guid? PositionId { get; init; }
    public Guid? WorkScheduleId { get; init; }

    public PayType PayType { get; init; } = PayType.Monthly;
    public PayFrequency PayFrequency { get; init; } = PayFrequency.SemiMonthly;
    public decimal BaseRate { get; init; }

    public bool IsMinimumWageEarner { get; init; }
    public bool IsExemptFromSss { get; init; }
    public bool IsExemptFromPhilHealth { get; init; }
    public bool IsExemptFromPagIbig { get; init; }

    public string? Tin { get; init; }
    public string? SssNumber { get; init; }
    public string? PhilHealthNumber { get; init; }
    public string? PagIbigNumber { get; init; }

    public string? BankName { get; init; }
    public string? BankAccountNumber { get; init; }
}

public record SeparateEmployeeRequest
{
    public DateOnly SeparationDate { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public record EmployeeQuery : PagedQuery
{
    /// <summary>Matches employee number, first, middle or last name.</summary>
    public string? Search { get; init; }

    public Guid? DepartmentId { get; init; }
    public Guid? PositionId { get; init; }
    public EmploymentStatus? EmploymentStatus { get; init; }

    /// <summary>Separated employees are hidden unless asked for — they stay in the database forever.</summary>
    public bool IncludeSeparated { get; init; }

    /// <summary>One of: employeeNo, name, hireDate, baseRate. Prefix with '-' to sort descending.</summary>
    public string? Sort { get; init; }
}
