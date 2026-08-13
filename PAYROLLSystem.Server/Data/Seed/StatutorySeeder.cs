using Microsoft.EntityFrameworkCore;
using PAYROLLSystem.Server.Domain.Entities.Statutory;
using PAYROLLSystem.Server.Domain.Enums;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// Seeds the effective-dated statutory reference tables.
///
/// IMPORTANT — these values reflect the schedules known when this file was written.
/// Contribution rates and tax tables change by circular, sometimes mid-year. Before
/// running a real payroll, reconcile every table below against the current
/// SSS / PhilHealth / HDMF / BIR issuances. Because each table is effective-dated,
/// a rate change is a new row, not an edit — historical payroll stays correct.
/// </summary>
public static class StatutorySeeder
{
    /// <summary>Date the seeded schedules are treated as effective from.</summary>
    private static readonly DateOnly EffectiveFrom = new(2025, 1, 1);

    public static async Task SeedAsync(PayrollDbContext db, CancellationToken ct = default)
    {
        await SeedSssAsync(db, ct);
        await SeedPhilHealthAsync(db, ct);
        await SeedPagIbigAsync(db, ct);
        await SeedWithholdingTaxAsync(db, ct);
        await SeedPremiumRatesAsync(db, ct);
    }

    // ---------------------------------------------------------------------
    // SSS — Social Security System (RA 11199)
    // ---------------------------------------------------------------------

    private const decimal SssTotalRate = 0.15m;      // 15% total
    private const decimal SssEmployeeRate = 0.05m;   //  5% employee
    private const decimal SssEmployerRate = 0.10m;   // 10% employer
    private const decimal SssMscFloor = 5_000m;
    private const decimal SssMscCeiling = 35_000m;
    private const decimal SssMscStep = 500m;

    /// <summary>MSC above this is covered by WISP rather than the regular SS programme.</summary>
    private const decimal SssRegularMscCap = 20_000m;

    private static async Task SeedSssAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.SssContributionBrackets.AnyAsync(ct))
        {
            return;
        }

        var brackets = new List<SssContributionBracket>();

        for (var msc = SssMscFloor; msc <= SssMscCeiling; msc += SssMscStep)
        {
            var isFirst = msc == SssMscFloor;
            var isLast = msc == SssMscCeiling;

            var regularMsc = Math.Min(msc, SssRegularMscCap);
            var wispMsc = Math.Max(0m, msc - SssRegularMscCap);

            brackets.Add(new SssContributionBracket
            {
                EffectiveFrom = EffectiveFrom,

                // Each bracket spans the MSC ± half a step; the ends are open.
                CompensationFrom = isFirst ? 0m : msc - (SssMscStep / 2),
                CompensationTo = isLast ? null : msc + (SssMscStep / 2) - 0.01m,

                MonthlySalaryCredit = msc,
                RegularMsc = regularMsc,
                WispMsc = wispMsc,

                EmployeeContribution = regularMsc * SssEmployeeRate,
                EmployerContribution = regularMsc * SssEmployerRate,
                EmployeeWispContribution = wispMsc * SssEmployeeRate,
                EmployerWispContribution = wispMsc * SssEmployerRate,

                // Employees' Compensation: ₱10 below MSC 15,000, ₱30 at or above.
                EmployerEcContribution = msc < 15_000m ? 10m : 30m
            });
        }

        db.SssContributionBrackets.AddRange(brackets);
        await db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------------
    // PhilHealth — Universal Health Care Act (RA 11223)
    // ---------------------------------------------------------------------

    private static async Task SeedPhilHealthAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.PhilHealthRates.AnyAsync(ct))
        {
            return;
        }

        db.PhilHealthRates.Add(new PhilHealthRate
        {
            EffectiveFrom = EffectiveFrom,
            PremiumRate = 0.05m,
            IncomeFloor = 10_000m,
            IncomeCeiling = 100_000m,
            EmployeeSharePercent = 0.5m,
            CircularReference = "UHC Act premium schedule — VERIFY against the current PhilHealth Advisory"
        });

        await db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------------
    // Pag-IBIG / HDMF
    // ---------------------------------------------------------------------

    private static async Task SeedPagIbigAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.PagIbigRates.AnyAsync(ct))
        {
            return;
        }

        db.PagIbigRates.Add(new PagIbigRate
        {
            EffectiveFrom = EffectiveFrom,
            LowerCompensationThreshold = 1_500m,
            EmployeeRateAtOrBelowThreshold = 0.01m,
            EmployeeRateAboveThreshold = 0.02m,
            EmployerRate = 0.02m,

            // Maximum fund salary of ₱10,000 caps the mandatory share at ₱200 each.
            MaximumFundSalary = 10_000m,
            CircularReference = "HDMF Circular 460 (max fund salary ₱10,000) — VERIFY currency"
        });

        await db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------------
    // BIR withholding tax — TRAIN law (RA 10963), rates effective 2023 onward
    // ---------------------------------------------------------------------

    private static async Task SeedWithholdingTaxAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.WithholdingTaxBrackets.AnyAsync(ct))
        {
            return;
        }

        const string reference = "RR 11-2018 Annex E, TRAIN rates from 2023 — VERIFY";
        var taxEffectiveFrom = new DateOnly(2023, 1, 1);

        // (bracketFrom, bracketTo, baseTax, rateOnExcess)
        var annual = new (decimal From, decimal? To, decimal Base, decimal Rate)[]
        {
            (0m,          250_000m,   0m,           0.00m),
            (250_000m,    400_000m,   0m,           0.15m),
            (400_000m,    800_000m,   22_500m,      0.20m),
            (800_000m,    2_000_000m, 102_500m,     0.25m),
            (2_000_000m,  8_000_000m, 402_500m,     0.30m),
            (8_000_000m,  null,       2_202_500m,   0.35m)
        };

        var daily = new (decimal From, decimal? To, decimal Base, decimal Rate)[]
        {
            (0m,       685m,     0m,          0.00m),
            (685m,     1_096m,   0m,          0.15m),
            (1_096m,   2_192m,   61.65m,      0.20m),
            (2_192m,   5_479m,   280.85m,     0.25m),
            (5_479m,   21_918m,  1_102.60m,   0.30m),
            (21_918m,  null,     6_033.10m,   0.35m)
        };

        var weekly = new (decimal From, decimal? To, decimal Base, decimal Rate)[]
        {
            (0m,        4_808m,    0m,          0.00m),
            (4_808m,    7_692m,    0m,          0.15m),
            (7_692m,    15_385m,   432.60m,     0.20m),
            (15_385m,   38_462m,   1_971.20m,   0.25m),
            (38_462m,   153_846m,  7_740.45m,   0.30m),
            (153_846m,  null,      42_355.65m,  0.35m)
        };

        var semiMonthly = new (decimal From, decimal? To, decimal Base, decimal Rate)[]
        {
            (0m,        10_417m,   0m,          0.00m),
            (10_417m,   16_667m,   0m,          0.15m),
            (16_667m,   33_333m,   937.50m,     0.20m),
            (33_333m,   83_333m,   4_270.70m,   0.25m),
            (83_333m,   333_333m,  16_770.70m,  0.30m),
            (333_333m,  null,      91_770.70m,  0.35m)
        };

        var monthly = new (decimal From, decimal? To, decimal Base, decimal Rate)[]
        {
            (0m,        20_833m,   0m,           0.00m),
            (20_833m,   33_333m,   0m,           0.15m),
            (33_333m,   66_667m,   1_875m,       0.20m),
            (66_667m,   166_667m,  8_541.80m,    0.25m),
            (166_667m,  666_667m,  33_541.80m,   0.30m),
            (666_667m,  null,      183_541.80m,  0.35m)
        };

        var tables = new (PayFrequency? Frequency, (decimal From, decimal? To, decimal Base, decimal Rate)[] Rows)[]
        {
            (null, annual),                     // null frequency marks the annual table
            (PayFrequency.Daily, daily),
            (PayFrequency.Weekly, weekly),
            (PayFrequency.SemiMonthly, semiMonthly),
            (PayFrequency.Monthly, monthly)
        };

        foreach (var (frequency, rows) in tables)
        {
            foreach (var row in rows)
            {
                db.WithholdingTaxBrackets.Add(new WithholdingTaxBracket
                {
                    EffectiveFrom = taxEffectiveFrom,
                    PayFrequency = frequency,
                    BracketFrom = row.From,
                    BracketTo = row.To,
                    BaseTax = row.Base,
                    RateOnExcess = row.Rate,
                    Reference = reference
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------------
    // DOLE premium pay matrix (Labor Code, Book III)
    // ---------------------------------------------------------------------

    private static async Task SeedPremiumRatesAsync(PayrollDbContext db, CancellationToken ct)
    {
        if (await db.PremiumRates.AnyAsync(ct))
        {
            return;
        }

        var rates = new (string Code, string Name, decimal Multiplier, bool Additive, string Basis)[]
        {
            ("ORD",             "Ordinary working day",                             1.00m, false, "Art. 83"),
            ("OT_REG",          "Overtime, ordinary day",                           1.25m, false, "Art. 87"),
            ("ND",              "Night differential (22:00–06:00)",                 0.10m, true,  "Art. 86"),
            ("RD",              "Rest day worked",                                  1.30m, false, "Art. 93"),
            ("RD_OT",           "Overtime on a rest day",                           1.69m, false, "Art. 93"),
            ("SNW",             "Special non-working day worked",                   1.30m, false, "Art. 94"),
            ("SNW_OT",          "Overtime on a special non-working day",            1.69m, false, "Art. 94"),
            ("SNW_RD",          "Special non-working day falling on a rest day",     1.50m, false, "Art. 94"),
            ("SNW_RD_OT",       "Overtime, special non-working day on a rest day",   1.95m, false, "Art. 94"),
            ("SW",              "Special working day",                              1.00m, false, "Art. 94"),
            ("HOL_REG",         "Regular holiday worked",                           2.00m, false, "Art. 94"),
            ("HOL_REG_OT",      "Overtime on a regular holiday",                    2.60m, false, "Art. 94"),
            ("HOL_REG_RD",      "Regular holiday falling on a rest day",             2.60m, false, "Art. 94"),
            ("HOL_REG_RD_OT",   "Overtime, regular holiday on a rest day",           3.38m, false, "Art. 94"),
            ("HOL_REG_UNWORKED","Regular holiday, not worked (holiday pay)",         1.00m, false, "Art. 94")
        };

        foreach (var (code, name, multiplier, additive, basis) in rates)
        {
            db.PremiumRates.Add(new PremiumRate
            {
                EffectiveFrom = EffectiveFrom,
                Code = code,
                Name = name,
                Multiplier = multiplier,
                IsAdditive = additive,
                LegalBasis = $"Labor Code, {basis}"
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
