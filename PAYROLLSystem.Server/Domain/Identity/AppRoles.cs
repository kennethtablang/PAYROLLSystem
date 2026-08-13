namespace PAYROLLSystem.Server.Domain.Identity;

/// <summary>
/// The four roles the system recognises. Referenced by name in
/// <c>[Authorize(Roles = …)]</c>, so they are constants rather than an enum.
/// </summary>
public static class AppRoles
{
    /// <summary>Everything, including user management and statutory table edits.</summary>
    public const string Admin = "Admin";

    /// <summary>Employees, attendance, leave and approvals. Read-only on payroll.</summary>
    public const string HRManager = "HRManager";

    /// <summary>Pay periods, payroll runs, loans and reports. Read-only on employees.</summary>
    public const string PayrollOfficer = "PayrollOfficer";

    /// <summary>Self-service only: own payslips and DTR, filing leave and overtime.</summary>
    public const string Employee = "Employee";

    public static readonly IReadOnlyDictionary<string, string> Descriptions =
        new Dictionary<string, string>
        {
            [Admin] = "Full access, including user management and statutory configuration.",
            [HRManager] = "Manages employees, attendance and leave. Read-only on payroll.",
            [PayrollOfficer] = "Runs payroll, manages loans and reports. Read-only on employees.",
            [Employee] = "Self-service access to own records only."
        };

    public static readonly string[] All = [Admin, HRManager, PayrollOfficer, Employee];

    // ---- Common policy groupings ----------------------------------------
    public const string AdminOnly = Admin;
    public const string AdminOrHr = $"{Admin},{HRManager}";
    public const string AdminOrPayroll = $"{Admin},{PayrollOfficer}";
    public const string BackOffice = $"{Admin},{HRManager},{PayrollOfficer}";
}
