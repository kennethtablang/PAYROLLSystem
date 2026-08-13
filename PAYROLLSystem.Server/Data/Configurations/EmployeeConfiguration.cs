using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(e => e.EmployeeNo).HasMaxLength(20).IsRequired();
        builder.Property(e => e.FirstName).HasMaxLength(80).IsRequired();
        builder.Property(e => e.MiddleName).HasMaxLength(80);
        builder.Property(e => e.LastName).HasMaxLength(80).IsRequired();
        builder.Property(e => e.Suffix).HasMaxLength(20);

        builder.Property(e => e.Email).HasMaxLength(200);
        builder.Property(e => e.MobileNumber).HasMaxLength(30);
        builder.Property(e => e.AddressLine).HasMaxLength(300);
        builder.Property(e => e.SeparationReason).HasMaxLength(500);

        builder.Property(e => e.Tin).HasMaxLength(20);
        builder.Property(e => e.SssNumber).HasMaxLength(20);
        builder.Property(e => e.PhilHealthNumber).HasMaxLength(20);
        builder.Property(e => e.PagIbigNumber).HasMaxLength(20);
        builder.Property(e => e.BankAccountNumber).HasMaxLength(50);

        // Derived from other columns — never persisted.
        builder.Ignore(e => e.FullName);
        builder.Ignore(e => e.IsActive);

        builder.HasIndex(e => e.EmployeeNo).IsUnique();
        builder.HasIndex(e => new { e.LastName, e.FirstName });
        builder.HasIndex(e => e.SeparationDate);

        // Government IDs are unique where present, but many employees legitimately
        // have none recorded yet — so the constraint has to skip nulls.
        builder.HasIndex(e => e.Tin).IsUnique().HasFilter("[Tin] IS NOT NULL");
        builder.HasIndex(e => e.SssNumber).IsUnique().HasFilter("[SssNumber] IS NOT NULL");

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Position)
            .WithMany(p => p.Employees)
            .HasForeignKey(e => e.PositionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.WorkSchedule)
            .WithMany(w => w.Employees)
            .HasForeignKey(e => e.WorkScheduleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
