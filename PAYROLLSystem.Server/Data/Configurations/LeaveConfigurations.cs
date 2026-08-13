using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class LeaveTypeConfiguration : IEntityTypeConfiguration<LeaveType>
{
    public void Configure(EntityTypeBuilder<LeaveType> builder)
    {
        builder.Property(l => l.Code).HasMaxLength(20).IsRequired();
        builder.Property(l => l.Name).HasMaxLength(120).IsRequired();
        builder.Property(l => l.Description).HasMaxLength(1000);
        builder.Property(l => l.DefaultDaysPerYear).HasPrecision(6, 2);
        builder.Property(l => l.MaxCarryOverDays).HasPrecision(6, 2);

        builder.HasIndex(l => l.Code).IsUnique();
    }
}

public class LeaveBalanceConfiguration : IEntityTypeConfiguration<LeaveBalance>
{
    public void Configure(EntityTypeBuilder<LeaveBalance> builder)
    {
        builder.Property(b => b.OpeningBalance).HasPrecision(6, 2);
        builder.Property(b => b.Credited).HasPrecision(6, 2);
        builder.Property(b => b.Used).HasPrecision(6, 2);
        builder.Property(b => b.Adjustment).HasPrecision(6, 2);
        builder.Property(b => b.ConvertedToCash).HasPrecision(6, 2);
        builder.Property(b => b.AdjustmentReason).HasMaxLength(500);

        builder.Ignore(b => b.Remaining);

        builder.HasIndex(b => new { b.EmployeeId, b.LeaveTypeId, b.Year }).IsUnique();

        builder.HasOne(b => b.Employee)
            .WithMany(e => e.LeaveBalances)
            .HasForeignKey(b => b.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.LeaveType)
            .WithMany()
            .HasForeignKey(b => b.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.Property(r => r.Days).HasPrecision(6, 2);
        builder.Property(r => r.Reason).HasMaxLength(1000);
        builder.Property(r => r.DecisionRemarks).HasMaxLength(1000);
        builder.Property(r => r.AttachmentPath).HasMaxLength(500);

        builder.HasIndex(r => new { r.EmployeeId, r.StartDate });
        builder.HasIndex(r => r.Status);

        builder.HasOne(r => r.Employee)
            .WithMany(e => e.LeaveRequests)
            .HasForeignKey(r => r.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.LeaveType)
            .WithMany()
            .HasForeignKey(r => r.LeaveTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
