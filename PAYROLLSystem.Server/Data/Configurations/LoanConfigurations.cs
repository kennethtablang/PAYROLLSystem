using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.ReferenceNumber).HasMaxLength(50);
        builder.Property(l => l.Remarks).HasMaxLength(1000);

        builder.Ignore(l => l.TotalAmountDue);

        builder.HasIndex(l => new { l.EmployeeId, l.Status });
        builder.HasIndex(l => l.ReferenceNumber)
            .IsUnique()
            .HasFilter("[ReferenceNumber] IS NOT NULL");

        // Payroll history must survive; separated employees are soft-closed, not deleted.
        builder.HasOne(l => l.Employee)
            .WithMany(e => e.Loans)
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(l => l.Payments)
            .WithOne(p => p.Loan)
            .HasForeignKey(p => p.LoanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class LoanPaymentConfiguration : IEntityTypeConfiguration<LoanPayment>
{
    public void Configure(EntityTypeBuilder<LoanPayment> builder)
    {
        builder.Property(p => p.Remarks).HasMaxLength(500);

        builder.HasIndex(p => new { p.LoanId, p.PaymentDate });

        // Restrict rather than cascade: a payslip and a loan both reach this table,
        // and SQL Server rejects multiple cascade paths. Reversing a run clears the
        // payments explicitly.
        builder.HasOne(p => p.Payslip)
            .WithMany(s => s.LoanPayments)
            .HasForeignKey(p => p.PayslipId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
