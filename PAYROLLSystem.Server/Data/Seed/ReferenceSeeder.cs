using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// Seeds the reference data every installation needs: company settings, leave types,
/// pay components, work schedules and the holiday calendar.
/// </summary>
public static class ReferenceSeeder
{
    public static async Task SeedAsync(PayrollDbContext db, CancellationToken ct = default)
    {
        await SeedSettingsAsync(db, ct);
        await SeedLeaveTypesAsync(db, ct);
        await SeedAllowanceDefinitionsAsync(db, ct);
        await SeedDeductionDefinitionsAsync(db, ct);
        await SeedWorkSchedulesAsync(db, ct);
        await SeedHolidaysAsync(db, ct);
    }

    private static async Task SeedSettingsAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (!await db.PayrollSettings.AnyAsync(ct))
        {
            // Defaults per the approved plan: semi-monthly cycle, 313-day factor,
            // contributions taken on the second payroll of the month.
            db.PayrollSettings.Add(new PayrollSetting());
        }

        if (!await db.CompanyProfiles.AnyAsync(ct))
        {
            db.CompanyProfiles.Add(new CompanyProfile
            {
                Name = "Your Company Name, Inc.",
                City = "Manila",
                Province = "Metro Manila"
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedLeaveTypesAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.LeaveTypes.AnyAsync(ct))
        {
            return;
        }

        var types = new LeaveType[]
        {
            new()
            {
                Code = "SIL", Name = "Service Incentive Leave", DefaultDaysPerYear = 5m,
                IsPaid = true, IsConvertibleToCash = true, CarryOverAllowed = false,
                Description = "Statutory minimum of 5 days per year after one year of service (Art. 95)."
            },
            new()
            {
                Code = "VL", Name = "Vacation Leave", DefaultDaysPerYear = 0m,
                IsPaid = true, CarryOverAllowed = true, MaxCarryOverDays = 5m,
                Description = "Company-granted. Set the annual credit to match your policy."
            },
            new()
            {
                Code = "SL", Name = "Sick Leave", DefaultDaysPerYear = 0m,
                IsPaid = true, RequiresAttachment = true,
                Description = "Company-granted. Medical certificate required beyond two consecutive days."
            },
            new()
            {
                Code = "ML", Name = "Maternity Leave", DefaultDaysPerYear = 105m,
                IsPaid = true, IsStatutory = true, RequiresAttachment = true,
                Description = "105 days under RA 11210; benefit is reimbursed by SSS."
            },
            new()
            {
                Code = "PL", Name = "Paternity Leave", DefaultDaysPerYear = 7m,
                IsPaid = true, IsStatutory = true,
                Description = "7 days for the first four deliveries of the legal spouse (RA 8187)."
            },
            new()
            {
                Code = "SPL", Name = "Solo Parent Leave", DefaultDaysPerYear = 7m,
                IsPaid = true, IsStatutory = true, RequiresAttachment = true,
                Description = "7 days per year for a qualified solo parent (RA 8972, as amended by RA 11861)."
            },
            new()
            {
                Code = "MCW", Name = "Special Leave for Women", DefaultDaysPerYear = 60m,
                IsPaid = true, IsStatutory = true, RequiresAttachment = true,
                Description = "Up to 2 months following gynaecological surgery (RA 9710)."
            },
            new()
            {
                Code = "VAWC", Name = "VAWC Leave", DefaultDaysPerYear = 10m,
                IsPaid = true, IsStatutory = true, RequiresAttachment = true,
                Description = "10 days for victims of violence against women and children (RA 9262)."
            },
            new()
            {
                Code = "BL", Name = "Bereavement Leave", DefaultDaysPerYear = 3m,
                IsPaid = true,
                Description = "Company-granted, on the death of an immediate family member."
            },
            new()
            {
                Code = "LWOP", Name = "Leave Without Pay", DefaultDaysPerYear = 0m,
                IsPaid = false,
                Description = "Recorded as an absence; produces no earning line."
            }
        };

        db.LeaveTypes.AddRange(types);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedAllowanceDefinitionsAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.AllowanceDefinitions.AnyAsync(ct))
        {
            return;
        }

        // De-minimis caps per RR 11-2018. Amounts above the cap fall into the
        // "other benefits" pool tested against the ₱90,000 annual exclusion.
        var definitions = new AllowanceDefinition[]
        {
            new()
            {
                Code = "COLA", Name = "Cost of Living Allowance",
                IsTaxable = true, IsPartOfContributionBase = true, IsProratedByAttendance = true,
                Description = "Wage-related allowance mandated by regional wage orders."
            },
            new()
            {
                Code = "RICE", Name = "Rice Subsidy",
                IsTaxable = false, IsDeMinimis = true, DeMinimisMonthlyCap = 2_000m,
                Description = "De-minimis up to ₱2,000 per month."
            },
            new()
            {
                Code = "UNIFORM", Name = "Uniform and Clothing Allowance",
                IsTaxable = false, IsDeMinimis = true, DeMinimisMonthlyCap = 500m,
                Description = "De-minimis up to ₱6,000 per year (₱500 per month)."
            },
            new()
            {
                Code = "LAUNDRY", Name = "Laundry Allowance",
                IsTaxable = false, IsDeMinimis = true, DeMinimisMonthlyCap = 300m,
                Description = "De-minimis up to ₱300 per month."
            },
            new()
            {
                Code = "MEDICAL", Name = "Medical Cash Allowance for Dependents",
                IsTaxable = false, IsDeMinimis = true, DeMinimisMonthlyCap = 250m,
                Description = "De-minimis up to ₱1,500 per semester (₱250 per month)."
            },
            new()
            {
                Code = "MEAL", Name = "Meal Allowance",
                IsTaxable = true, IsProratedByAttendance = true,
                Description = "Taxable unless furnished for the employer's convenience during overtime."
            },
            new()
            {
                Code = "TRANSPO", Name = "Transportation Allowance",
                IsTaxable = true, IsProratedByAttendance = true
            },
            new()
            {
                Code = "COMM", Name = "Communication Allowance",
                IsTaxable = true
            }
        };

        db.AllowanceDefinitions.AddRange(definitions);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedDeductionDefinitionsAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.DeductionDefinitions.AnyAsync(ct))
        {
            return;
        }

        var definitions = new DeductionDefinition[]
        {
            new() { Code = "HMO", Name = "HMO Employee Share" },
            new() { Code = "UNION", Name = "Union Dues" },
            new() { Code = "CANTEEN", Name = "Canteen Charges" },
            new() { Code = "UNIFORM_D", Name = "Uniform Deduction" },
            new() { Code = "TARDY_PEN", Name = "Disciplinary Penalty" },
            new()
            {
                Code = "RETIRE", Name = "Retirement Plan Employee Share",
                ReducesTaxableIncome = true,
                Description = "Deductible from taxable income only under a BIR-qualified plan."
            }
        };

        db.DeductionDefinitions.AddRange(definitions);
        await db.SaveChangesAsync(ct);
    }

    private static async Task SeedWorkSchedulesAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.WorkSchedules.AnyAsync(ct))
        {
            return;
        }

        var mondayToFriday = new WorkSchedule
        {
            Name = "Regular Office (Mon–Fri, 08:00–17:00)",
            Description = "Five-day week, one hour unpaid lunch, Saturday and Sunday rest days.",
            StandardHoursPerDay = 8m,
            GracePeriodMinutes = 15
        };

        var mondayToSaturday = new WorkSchedule
        {
            Name = "Six-Day (Mon–Sat, 08:00–17:00)",
            Description = "Six-day week, one hour unpaid lunch, Sunday rest day.",
            StandardHoursPerDay = 8m,
            GracePeriodMinutes = 15
        };

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var isWeekend = day is DayOfWeek.Saturday or DayOfWeek.Sunday;

            mondayToFriday.Days.Add(new WorkScheduleDay
            {
                DayOfWeek = day,
                IsRestDay = isWeekend,
                StartTime = isWeekend ? null : new TimeOnly(8, 0),
                EndTime = isWeekend ? null : new TimeOnly(17, 0),
                BreakMinutes = isWeekend ? 0 : 60
            });

            var isSunday = day == DayOfWeek.Sunday;

            mondayToSaturday.Days.Add(new WorkScheduleDay
            {
                DayOfWeek = day,
                IsRestDay = isSunday,
                StartTime = isSunday ? null : new TimeOnly(8, 0),
                EndTime = isSunday ? null : new TimeOnly(17, 0),
                BreakMinutes = isSunday ? 0 : 60
            });
        }

        db.WorkSchedules.AddRange(mondayToFriday, mondayToSaturday);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Philippine holidays for 2026. Movable dates and any additional special days
    /// are fixed each year by presidential proclamation — confirm against the
    /// proclamation for the year before running payroll over these dates.
    /// </summary>
    private static async Task SeedHolidaysAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.Holidays.AnyAsync(ct))
        {
            return;
        }

        var holidays = new (int Month, int Day, string Name, HolidayType Type, bool Movable)[]
        {
            (1,  1,  "New Year's Day",                  HolidayType.RegularHoliday,       false),
            (4,  2,  "Maundy Thursday",                 HolidayType.RegularHoliday,       true),
            (4,  3,  "Good Friday",                     HolidayType.RegularHoliday,       true),
            (4,  4,  "Black Saturday",                  HolidayType.SpecialNonWorkingDay, true),
            (4,  9,  "Araw ng Kagitingan",              HolidayType.RegularHoliday,       false),
            (5,  1,  "Labor Day",                       HolidayType.RegularHoliday,       false),
            (6,  12, "Independence Day",                HolidayType.RegularHoliday,       false),
            (8,  21, "Ninoy Aquino Day",                HolidayType.SpecialNonWorkingDay, false),
            (8,  31, "National Heroes Day",             HolidayType.RegularHoliday,       true),
            (11, 1,  "All Saints' Day",                 HolidayType.SpecialNonWorkingDay, false),
            (11, 30, "Bonifacio Day",                   HolidayType.RegularHoliday,       false),
            (12, 8,  "Feast of the Immaculate Conception", HolidayType.SpecialNonWorkingDay, false),
            (12, 25, "Christmas Day",                   HolidayType.RegularHoliday,       false),
            (12, 30, "Rizal Day",                       HolidayType.RegularHoliday,       false),
            (12, 31, "Last Day of the Year",            HolidayType.SpecialNonWorkingDay, false)
        };

        foreach (var (month, day, name, type, movable) in holidays)
        {
            db.Holidays.Add(new Holiday
            {
                Date = new DateOnly(2026, month, day),
                Name = name,
                Type = type,
                IsNationwide = true,
                IsMovable = movable,
                Remarks = movable
                    ? "Movable — confirm against the annual proclamation."
                    : null
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
