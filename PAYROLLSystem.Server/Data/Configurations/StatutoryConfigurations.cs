using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PAYROLLSystem.Server.Domain.Entities;
using PAYROLLSystem.Server.Domain.Entities.Statutory;

namespace PAYROLLSystem.Server.Data.Configurations;

public class SssContributionBracketConfiguration : IEntityTypeConfiguration<SssContributionBracket>
{
    public void Configure(EntityTypeBuilder<SssContributionBracket> builder)
    {
        builder.Ignore(b => b.TotalEmployeeShare);
        builder.Ignore(b => b.TotalEmployerShare);

        builder.HasIndex(b => new { b.EffectiveFrom, b.CompensationFrom });
    }
}

public class PhilHealthRateConfiguration : IEntityTypeConfiguration<PhilHealthRate>
{
    public void Configure(EntityTypeBuilder<PhilHealthRate> builder)
    {
        builder.Property(r => r.PremiumRate).HasPrecision(6, 4);
        builder.Property(r => r.EmployeeSharePercent).HasPrecision(6, 4);
        builder.Property(r => r.CircularReference).HasMaxLength(200);

        builder.HasIndex(r => r.EffectiveFrom).IsUnique();
    }
}

public class PagIbigRateConfiguration : IEntityTypeConfiguration<PagIbigRate>
{
    public void Configure(EntityTypeBuilder<PagIbigRate> builder)
    {
        builder.Property(r => r.EmployeeRateAtOrBelowThreshold).HasPrecision(6, 4);
        builder.Property(r => r.EmployeeRateAboveThreshold).HasPrecision(6, 4);
        builder.Property(r => r.EmployerRate).HasPrecision(6, 4);
        builder.Property(r => r.CircularReference).HasMaxLength(200);

        builder.HasIndex(r => r.EffectiveFrom).IsUnique();
    }
}

public class WithholdingTaxBracketConfiguration : IEntityTypeConfiguration<WithholdingTaxBracket>
{
    public void Configure(EntityTypeBuilder<WithholdingTaxBracket> builder)
    {
        builder.Property(b => b.RateOnExcess).HasPrecision(6, 4);
        builder.Property(b => b.Reference).HasMaxLength(200);

        builder.Ignore(b => b.IsAnnualTable);

        builder.HasIndex(b => new { b.EffectiveFrom, b.PayFrequency, b.BracketFrom });
    }
}

public class PremiumRateConfiguration : IEntityTypeConfiguration<PremiumRate>
{
    public void Configure(EntityTypeBuilder<PremiumRate> builder)
    {
        builder.Property(r => r.Code).HasMaxLength(30).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(150).IsRequired();
        builder.Property(r => r.Multiplier).HasPrecision(6, 4);
        builder.Property(r => r.LegalBasis).HasMaxLength(200);

        builder.HasIndex(r => new { r.Code, r.EffectiveFrom }).IsUnique();
    }
}

public class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    public void Configure(EntityTypeBuilder<CompanyProfile> builder)
    {
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.AddressLine).HasMaxLength(300);
        builder.Property(c => c.LogoPath).HasMaxLength(500);
    }
}

public class PayrollSettingConfiguration : IEntityTypeConfiguration<PayrollSetting>
{
    public void Configure(EntityTypeBuilder<PayrollSetting> builder)
    {
        builder.Property(s => s.WorkingDaysFactor).HasPrecision(8, 4);
        builder.Property(s => s.StandardHoursPerDay).HasPrecision(5, 2);
        builder.Property(s => s.CurrencyCode).HasMaxLength(3);
    }
}
