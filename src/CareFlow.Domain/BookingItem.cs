namespace CareFlow.Domain;

/// <summary>One diagnostic service included in a booking (one unit of that service's daily capacity).</summary>
public class BookingItem
{
    private BookingItem() { } // EF Core

    internal BookingItem(int diagnosticServiceId)
    {
        DiagnosticServiceId = diagnosticServiceId;
    }

    public int BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    public int DiagnosticServiceId { get; private set; }
    public DiagnosticService Service { get; private set; } = null!;
}
