using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Code).HasMaxLength(20).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(120).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);

        builder.HasIndex(d => d.Code).IsUnique();
    }
}

public class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.Property(p => p.Code).HasMaxLength(20).IsRequired();
        builder.Property(p => p.Title).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(1000);

        builder.HasIndex(p => p.Code).IsUnique();
    }
}

public class WorkScheduleConfiguration : IEntityTypeConfiguration<WorkSchedule>
{
    public void Configure(EntityTypeBuilder<WorkSchedule> builder)
    {
        builder.Property(w => w.Name).HasMaxLength(120).IsRequired();
        builder.Property(w => w.Description).HasMaxLength(1000);
        builder.Property(w => w.StandardHoursPerDay).HasPrecision(5, 2);

        builder.HasIndex(w => w.Name).IsUnique();

        builder.HasMany(w => w.Days)
            .WithOne(d => d.WorkSchedule)
            .HasForeignKey(d => d.WorkScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkScheduleDayConfiguration : IEntityTypeConfiguration<WorkScheduleDay>
{
    public void Configure(EntityTypeBuilder<WorkScheduleDay> builder)
    {
        builder.HasIndex(d => new { d.WorkScheduleId, d.DayOfWeek }).IsUnique();
    }
}
