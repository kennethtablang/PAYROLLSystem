using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class PayPeriodConfiguration : IEntityTypeConfiguration<PayPeriod>
{
    public void Configure(EntityTypeBuilder<PayPeriod> builder)
    {
        builder.Property(p => p.Code).HasMaxLength(30).IsRequired();

        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasIndex(p => new { p.Year, p.Month, p.PeriodOfMonth });
        builder.HasIndex(p => p.PayDate);

        builder.HasMany(p => p.PayrollRuns)
            .WithOne(r => r.PayPeriod)
            .HasForeignKey(r => r.PayPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.Property(r => r.RunNumber).HasMaxLength(30).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(500);
        builder.Property(r => r.CancellationReason).HasMaxLength(1000);

        builder.HasIndex(r => r.RunNumber).IsUnique();
        builder.HasIndex(r => new { r.PayPeriodId, r.RunType });
        builder.HasIndex(r => r.Status);

        builder.HasMany(r => r.Payslips)
            .WithOne(s => s.PayrollRun)
            .HasForeignKey(s => s.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PayslipConfiguration : IEntityTypeConfiguration<Payslip>
{
    public void Configure(EntityTypeBuilder<Payslip> builder)
    {
        builder.Property(s => s.PayslipNumber).HasMaxLength(40).IsRequired();
        builder.Property(s => s.EmployeeNoSnapshot).HasMaxLength(20).IsRequired();
        builder.Property(s => s.EmployeeNameSnapshot).HasMaxLength(250).IsRequired();
        builder.Property(s => s.DepartmentSnapshot).HasMaxLength(120);
        builder.Property(s => s.PositionSnapshot).HasMaxLength(120);
        builder.Property(s => s.Remarks).HasMaxLength(1000);

        builder.Property(s => s.DaysWorked).HasPrecision(8, 4);
        builder.Property(s => s.RegularHours).HasPrecision(8, 4);
        builder.Property(s => s.OvertimeHours).HasPrecision(8, 4);
        builder.Property(s => s.NightDifferentialHours).HasPrecision(8, 4);
        builder.Property(s => s.LateMinutes).HasPrecision(8, 2);
        builder.Property(s => s.UndertimeMinutes).HasPrecision(8, 2);
        builder.Property(s => s.AbsentDays).HasPrecision(8, 4);
        builder.Property(s => s.PaidLeaveDays).HasPrecision(8, 4);
        builder.Property(s => s.UnpaidLeaveDays).HasPrecision(8, 4);

        builder.HasIndex(s => s.PayslipNumber).IsUnique();

        // One payslip per employee per run.
        builder.HasIndex(s => new { s.PayrollRunId, s.EmployeeId }).IsUnique();
        builder.HasIndex(s => s.EmployeeId);

        // Restrict: the run already cascades to payslips, and payroll history should
        // outlive changes to the employee record anyway.
        builder.HasOne(s => s.Employee)
            .WithMany(e => e.Payslips)
            .HasForeignKey(s => s.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Lines)
            .WithOne(l => l.Payslip)
            .HasForeignKey(l => l.PayslipId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PayslipLineConfiguration : IEntityTypeConfiguration<PayslipLine>
{
    public void Configure(EntityTypeBuilder<PayslipLine> builder)
    {
        builder.Property(l => l.Code).HasMaxLength(30).IsRequired();
        builder.Property(l => l.Description).HasMaxLength(200).IsRequired();

        builder.Property(l => l.Quantity).HasPrecision(10, 4);
        builder.Property(l => l.Multiplier).HasPrecision(6, 4);

        builder.HasIndex(l => new { l.PayslipId, l.Category, l.SortOrder });
        builder.HasIndex(l => l.Code);
    }
}
