using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;

namespace PAYROLLSystem.Server.Data.Configurations;

public class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.Property(h => h.Name).HasMaxLength(150).IsRequired();
        builder.Property(h => h.Location).HasMaxLength(150);
        builder.Property(h => h.Remarks).HasMaxLength(500);

        builder.HasIndex(h => h.Date);

        // The same date can carry a nationwide holiday and a local one, but not two
        // identically-named holidays in the same location.
        builder.HasIndex(h => new { h.Date, h.Name, h.Location }).IsUnique();
    }
}

public class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.Property(a => a.Remarks).HasMaxLength(500);

        builder.Property(a => a.RegularHours).HasPrecision(8, 4);
        builder.Property(a => a.LateMinutes).HasPrecision(8, 2);
        builder.Property(a => a.UndertimeMinutes).HasPrecision(8, 2);
        builder.Property(a => a.NightDifferentialHours).HasPrecision(8, 4);
        builder.Property(a => a.OvertimeHoursRendered).HasPrecision(8, 4);
        builder.Property(a => a.OvertimeHoursApproved).HasPrecision(8, 4);

        // One DTR row per employee per day.
        builder.HasIndex(a => new { a.EmployeeId, a.Date }).IsUnique();
        builder.HasIndex(a => a.Date);

        builder.HasOne(a => a.Employee)
            .WithMany(e => e.AttendanceRecords)
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OvertimeRequestConfiguration : IEntityTypeConfiguration<OvertimeRequest>
{
    public void Configure(EntityTypeBuilder<OvertimeRequest> builder)
    {
        builder.Property(o => o.Reason).HasMaxLength(1000);
        builder.Property(o => o.DecisionRemarks).HasMaxLength(1000);
        builder.Property(o => o.RequestedHours).HasPrecision(8, 4);
        builder.Property(o => o.ApprovedHours).HasPrecision(8, 4);

        builder.HasIndex(o => new { o.EmployeeId, o.Date });
        builder.HasIndex(o => o.Status);

        builder.HasOne(o => o.Employee)
            .WithMany(e => e.OvertimeRequests)
            .HasForeignKey(o => o.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
