using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Domain.Entities;

public class Employee : AuditableEntity
{
    // ---- Identification -------------------------------------------------
    public string EmployeeNo { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? Suffix { get; set; }

    public string FullName => string.Join(' ', new[]
    {
        FirstName,
        MiddleName,
        LastName,
        Suffix
    }.Where(part => !string.IsNullOrWhiteSpace(part)));

    // ---- Personal -------------------------------------------------------
    public DateOnly? BirthDate { get; set; }
    public Sex? Sex { get; set; }
    public CivilStatus? CivilStatus { get; set; }

    public string? Email { get; set; }
    public string? MobileNumber { get; set; }
    public string? AddressLine { get; set; }
    public string? City { get; set; }
    public string? Province { get; set; }
    public string? PostalCode { get; set; }

    // ---- Employment -----------------------------------------------------
    public DateOnly HireDate { get; set; }
    public DateOnly? RegularizationDate { get; set; }
    public DateOnly? SeparationDate { get; set; }
    public string? SeparationReason { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Probationary;

    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public Guid? PositionId { get; set; }
    public Position? Position { get; set; }

    public Guid? WorkScheduleId { get; set; }
    public WorkSchedule? WorkSchedule { get; set; }

    // ---- Compensation ---------------------------------------------------
    public PayType PayType { get; set; } = PayType.Monthly;
    public PayFrequency PayFrequency { get; set; } = PayFrequency.SemiMonthly;

    /// <summary>Base rate expressed in the unit given by <see cref="PayType"/>.</summary>
    public decimal BaseRate { get; set; }

    /// <summary>
    /// Minimum wage earners are exempt from income tax on basic pay, holiday pay,
    /// overtime, night differential and hazard pay (RA 9504).
    /// </summary>
    public bool IsMinimumWageEarner { get; set; }

    /// <summary>Set when the employee is excluded from statutory contributions (e.g. consultants).</summary>
    public bool IsExemptFromSss { get; set; }
    public bool IsExemptFromPhilHealth { get; set; }
    public bool IsExemptFromPagIbig { get; set; }

    // ---- Government IDs -------------------------------------------------
    // Note: no TaxStatus field. The TRAIN law (RA 10963) removed personal and
    // additional exemptions, so withholding no longer depends on civil status
    // or number of dependants.
    public string? Tin { get; set; }
    public string? SssNumber { get; set; }
    public string? PhilHealthNumber { get; set; }
    public string? PagIbigNumber { get; set; }

    // ---- Payout ---------------------------------------------------------
    public string? BankName { get; set; }
    public string? BankAccountNumber { get; set; }

    // The link to a self-service login lives on AppUser.EmployeeId — one column,
    // so the two sides cannot disagree.

    public bool IsActive => SeparationDate is null;

    // ---- Navigation -----------------------------------------------------
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<OvertimeRequest> OvertimeRequests { get; set; } = [];
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = [];
    public ICollection<Loan> Loans { get; set; } = [];
    public ICollection<EmployeeAllowance> Allowances { get; set; } = [];
    public ICollection<EmployeeDeduction> Deductions { get; set; } = [];
    public ICollection<Payslip> Payslips { get; set; } = [];
}
