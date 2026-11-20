using CareFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareFlow.Infrastructure.Persistence.Configurations;

public class DiagnosticServiceConfiguration : IEntityTypeConfiguration<DiagnosticService>
{
    public void Configure(EntityTypeBuilder<DiagnosticService> builder)
    {
        // Database-level guard: a service must be able to accept at least one booking per day.
        builder.ToTable("DiagnosticServices", t =>
            t.HasCheckConstraint("CK_DiagnosticServices_DailyCapacity", "\"DailyCapacity\" > 0"));

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DailyCapacity).IsRequired();

        builder.HasIndex(s => s.Name).IsUnique();

        builder.HasData(SeedData.Services);
    }
}
