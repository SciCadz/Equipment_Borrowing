using CareFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareFlow.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BookingDate).IsRequired();
        builder.Property(b => b.CreatedAtUtc).IsRequired();

        // BR-01 at the database level: every booking references an existing patient.
        // Restrict: deleting a patient that has bookings is not allowed.
        builder.HasOne(b => b.Patient)
            .WithMany()
            .HasForeignKey(b => b.PatientId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // A booking owns its items: they are created and removed together with it.
        builder.HasMany(b => b.Items)
            .WithOne(i => i.Booking)
            .HasForeignKey(i => i.BookingId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(b => b.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Availability is computed per date, and the list is shown per patient.
        builder.HasIndex(b => b.BookingDate);
        builder.HasIndex(b => b.PatientId);
    }
}
