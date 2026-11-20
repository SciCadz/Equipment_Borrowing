using CareFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareFlow.Infrastructure.Persistence.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.PatientNumber).IsRequired().HasMaxLength(20);
        builder.Property(p => p.FullName).IsRequired().HasMaxLength(120);

        // A patient number identifies one patient.
        builder.HasIndex(p => p.PatientNumber).IsUnique();

        builder.HasData(SeedData.Patients);
    }
}
