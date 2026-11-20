using CareFlow.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CareFlow.Infrastructure.Persistence.Configurations;

public class BookingItemConfiguration : IEntityTypeConfiguration<BookingItem>
{
    public void Configure(EntityTypeBuilder<BookingItem> builder)
    {
        builder.ToTable("BookingItems");

        // Composite key: a service can appear only once per booking (BR-06 enforced by the database too).
        builder.HasKey(i => new { i.BookingId, i.DiagnosticServiceId });

        builder.HasOne(i => i.Service)
            .WithMany()
            .HasForeignKey(i => i.DiagnosticServiceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Used by the capacity count (bookings per service).
        builder.HasIndex(i => i.DiagnosticServiceId);
    }
}
