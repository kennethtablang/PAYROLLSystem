using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// Sample organisation and employees, used to exercise the system during development.
/// Skipped outside the Development environment.
/// </summary>
public static class DemoSeeder
{
    public static async Task SeedAsync(PayrollDbContext db, CancellationToken ct = default)
    {
        if (await db.Employees.AnyAsync(ct))
        {
            return;
        }

        var departments = new Department[]
        {
            new() { Code = "ADM", Name = "Administration", CostCenter = "CC-100" },
            new() { Code = "FIN", Name = "Finance and Accounting", CostCenter = "CC-200" },
            new() { Code = "HR",  Name = "Human Resources", CostCenter = "CC-300" },
            new() { Code = "OPS", Name = "Operations", CostCenter = "CC-400" },
            new() { Code = "IT",  Name = "Information Technology", CostCenter = "CC-500" }
        };
        db.Departments.AddRange(departments);

        var positions = new Position[]
        {
            new() { Code = "PRES",   Title = "President",             IsManagerial = true,  MinimumRate = 150_000m, MaximumRate = 300_000m },
            new() { Code = "MGR",    Title = "Manager",               IsManagerial = true,  MinimumRate = 60_000m,  MaximumRate = 120_000m },
            new() { Code = "SUP",    Title = "Supervisor",            IsManagerial = true,  MinimumRate = 35_000m,  MaximumRate = 60_000m },
            new() { Code = "ACCT",   Title = "Accountant",            MinimumRate = 30_000m, MaximumRate = 55_000m },
            new() { Code = "HRO",    Title = "HR Officer",            MinimumRate = 25_000m, MaximumRate = 45_000m },
            new() { Code = "DEV",    Title = "Software Developer",    MinimumRate = 40_000m, MaximumRate = 90_000m },
            new() { Code = "ADMIN",  Title = "Administrative Assistant", MinimumRate = 18_000m, MaximumRate = 28_000m },
            new() { Code = "OPSTAFF",Title = "Operations Staff",      MinimumRate = 15_000m, MaximumRate = 25_000m }
        };
        db.Positions.AddRange(positions);

        await db.SaveChangesAsync(ct);

        var officeSchedule = await db.WorkSchedules
            .OrderBy(w => w.Name)
            .FirstAsync(ct);

        Department Dept(string code) => departments.First(d => d.Code == code);
        Position Pos(string code) => positions.First(p => p.Code == code);

        var employees = new Employee[]
        {
            Build("EMP-0001", "Maria",   "Santos",   "Cruz",     Dept("ADM"), Pos("PRES"),
                  new DateOnly(2015, 3, 2),  180_000m, EmploymentStatus.Regular),

            Build("EMP-0002", "Jose",    "Reyes",    "Bautista", Dept("FIN"), Pos("MGR"),
                  new DateOnly(2017, 6, 15),  85_000m, EmploymentStatus.Regular),

            Build("EMP-0003", "Ana",     "Lim",      "Garcia",   Dept("HR"),  Pos("HRO"),
                  new DateOnly(2019, 1, 7),   32_000m, EmploymentStatus.Regular),

            Build("EMP-0004", "Ramon",   "Delos",    "Reyes",    Dept("IT"),  Pos("DEV"),
                  new DateOnly(2021, 9, 1),   65_000m, EmploymentStatus.Regular),

            Build("EMP-0005", "Liza",    "Mendoza",  "Torres",   Dept("FIN"), Pos("ACCT"),
                  new DateOnly(2022, 4, 18),  38_000m, EmploymentStatus.Regular),

            Build("EMP-0006", "Carlo",   null,       "Villanueva", Dept("OPS"), Pos("SUP"),
                  new DateOnly(2020, 11, 3),  42_000m, EmploymentStatus.Regular),

            Build("EMP-0007", "Grace",   "Antonio",  "Ramos",    Dept("ADM"), Pos("ADMIN"),
                  new DateOnly(2024, 2, 12),  22_000m, EmploymentStatus.Regular),

            Build("EMP-0008", "Miguel",  null,       "Aquino",   Dept("OPS"), Pos("OPSTAFF"),
                  new DateOnly(2025, 8, 1),   18_000m, EmploymentStatus.Probationary),

            // Daily-rate earner, to exercise the non-monthly path in the engine.
            BuildDaily("EMP-0009", "Rosa", null, "Fernandez", Dept("OPS"), Pos("OPSTAFF"),
                  new DateOnly(2023, 5, 22),  645m),

            // Minimum wage earner — exempt from income tax on basic, holiday, OT and ND.
            BuildDaily("EMP-0010", "Pedro", "Cruz", "Domingo", Dept("OPS"), Pos("OPSTAFF"),
                  new DateOnly(2024, 7, 15),  610m, isMinimumWageEarner: true)
        };

        db.Employees.AddRange(employees);
        await db.SaveChangesAsync(ct);

        Employee Build(
            string number, string first, string? middle, string last,
            Department department, Position position, DateOnly hireDate,
            decimal monthlyRate, EmploymentStatus status) => new()
            {
                EmployeeNo = number,
                FirstName = first,
                MiddleName = middle,
                LastName = last,
                HireDate = hireDate,
                RegularizationDate = status == EmploymentStatus.Regular
                    ? hireDate.AddMonths(6)
                    : null,
                EmploymentStatus = status,
                DepartmentId = department.Id,
                PositionId = position.Id,
                WorkScheduleId = officeSchedule.Id,
                PayType = PayType.Monthly,
                PayFrequency = PayFrequency.SemiMonthly,
                BaseRate = monthlyRate,
                Email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}@example.com",
                City = "Manila",
                Province = "Metro Manila"
            };

        Employee BuildDaily(
            string number, string first, string? middle, string last,
            Department department, Position position, DateOnly hireDate,
            decimal dailyRate, bool isMinimumWageEarner = false) => new()
            {
                EmployeeNo = number,
                FirstName = first,
                MiddleName = middle,
                LastName = last,
                HireDate = hireDate,
                RegularizationDate = hireDate.AddMonths(6),
                EmploymentStatus = EmploymentStatus.Regular,
                DepartmentId = department.Id,
                PositionId = position.Id,
                WorkScheduleId = officeSchedule.Id,
                PayType = PayType.Daily,
                PayFrequency = PayFrequency.SemiMonthly,
                BaseRate = dailyRate,
                IsMinimumWageEarner = isMinimumWageEarner,
                Email = $"{first.ToLowerInvariant()}.{last.ToLowerInvariant()}@example.com",
                City = "Manila",
                Province = "Metro Manila"
            };
    }
}
