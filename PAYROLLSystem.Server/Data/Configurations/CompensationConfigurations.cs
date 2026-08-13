using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class AllowanceDefinitionConfiguration : IEntityTypeConfiguration<AllowanceDefinition>
{
    public void Configure(EntityTypeBuilder<AllowanceDefinition> builder)
    {
        builder.Property(a => a.Code).HasMaxLength(20).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(120).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(1000);

        builder.HasIndex(a => a.Code).IsUnique();
    }
}

public class EmployeeAllowanceConfiguration : IEntityTypeConfiguration<EmployeeAllowance>
{
    public void Configure(EntityTypeBuilder<EmployeeAllowance> builder)
    {
        builder.Property(a => a.Remarks).HasMaxLength(500);

        builder.HasIndex(a => new { a.EmployeeId, a.EffectiveFrom });

        builder.HasOne(a => a.Employee)
            .WithMany(e => e.Allowances)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.AllowanceDefinition)
            .WithMany()
            .HasForeignKey(a => a.AllowanceDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class DeductionDefinitionConfiguration : IEntityTypeConfiguration<DeductionDefinition>
{
    public void Configure(EntityTypeBuilder<DeductionDefinition> builder)
    {
        builder.Property(d => d.Code).HasMaxLength(20).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(120).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);

        builder.HasIndex(d => d.Code).IsUnique();
    }
}

public class EmployeeDeductionConfiguration : IEntityTypeConfiguration<EmployeeDeduction>
{
    public void Configure(EntityTypeBuilder<EmployeeDeduction> builder)
    {
        builder.Property(d => d.Remarks).HasMaxLength(500);

        builder.HasIndex(d => new { d.EmployeeId, d.EffectiveFrom });

        builder.HasOne(d => d.Employee)
            .WithMany(e => e.Deductions)
            .HasForeignKey(d => d.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.DeductionDefinition)
            .WithMany()
            .HasForeignKey(d => d.DeductionDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
