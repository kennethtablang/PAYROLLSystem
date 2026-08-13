using System.Reflection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Entities.Statutory;
using PAYROLLSystem.Server.Domain.Identity;

namespace PAYROLLSystem.Server.Data;

/// <summary>
/// Single database context for the payroll system, including ASP.NET Identity.
/// Entity mappings live in <c>Data/Configurations</c> as
/// <see cref="IEntityTypeConfiguration{TEntity}"/> implementations and are
/// discovered by assembly scan below.
/// </summary>
public class PayrollDbContext : IdentityDbContext<AppUser, AppRole, Guid>
{
    public PayrollDbContext(DbContextOptions<PayrollDbContext> options)
        : base(options)
    {
    }

    // ---- Identity --------------------------------------------------------
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // ---- Organisation ----------------------------------------------------
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<WorkSchedule> WorkSchedules => Set<WorkSchedule>();
    public DbSet<WorkScheduleDay> WorkScheduleDays => Set<WorkScheduleDay>();
    public DbSet<Employee> Employees => Set<Employee>();

    // ---- Attendance ------------------------------------------------------
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<OvertimeRequest> OvertimeRequests => Set<OvertimeRequest>();

    // ---- Leave -----------------------------------------------------------
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

    // ---- Compensation components ----------------------------------------
    public DbSet<AllowanceDefinition> AllowanceDefinitions => Set<AllowanceDefinition>();
    public DbSet<EmployeeAllowance> EmployeeAllowances => Set<EmployeeAllowance>();
    public DbSet<DeductionDefinition> DeductionDefinitions => Set<DeductionDefinition>();
    public DbSet<EmployeeDeduction> EmployeeDeductions => Set<EmployeeDeduction>();

    // ---- Loans -----------------------------------------------------------
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanPayment> LoanPayments => Set<LoanPayment>();

    // ---- Payroll ---------------------------------------------------------
    public DbSet<PayPeriod> PayPeriods => Set<PayPeriod>();
    public DbSet<PayrollRun> PayrollRuns => Set<PayrollRun>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<PayslipLine> PayslipLines => Set<PayslipLine>();

    // ---- Statutory reference data ---------------------------------------
    public DbSet<SssContributionBracket> SssContributionBrackets => Set<SssContributionBracket>();
    public DbSet<PhilHealthRate> PhilHealthRates => Set<PhilHealthRate>();
    public DbSet<PagIbigRate> PagIbigRates => Set<PagIbigRate>();
    public DbSet<WithholdingTaxBracket> WithholdingTaxBrackets => Set<WithholdingTaxBracket>();
    public DbSet<PremiumRate> PremiumRates => Set<PremiumRate>();

    // ---- Settings --------------------------------------------------------
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<PayrollSetting> PayrollSettings => Set<PayrollSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Every money value in this system is decimal(18,4). Computation happens at
        // 4 dp; rounding to 2 dp is applied deliberately at the payslip-line level.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);

        // Sensible default column width; free-text fields widen this individually.
        configurationBuilder.Properties<string>().HaveMaxLength(256);
    }
}
