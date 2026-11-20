namespace CareFlow.Domain;

/// <summary>
/// One confirmed diagnostic booking: one patient, one date, one to three distinct services.
/// The constructor re-checks the structural rules so an invalid Booking can never be built,
/// even if a caller forgets to validate first.
/// </summary>
public class Booking
{
    private readonly List<BookingItem> _items = new();

    private Booking() { } // EF Core

    public Booking(int patientId, DateOnly bookingDate, DateTime createdAtUtc, IReadOnlyCollection<int> serviceIds)
    {
        // Passing bookingDate as "today" skips the date-in-the-past rule on purpose: that rule
        // needs the current date and is enforced by the application service. The constructor
        // only guards the structural rules (1-3 services, no duplicates).
        var reason = BookingRules.ValidateRequest(bookingDate, bookingDate, serviceIds);
        if (reason != BookingFailureReason.None)
            throw new InvalidOperationException($"Invalid booking: {reason}.");

        PatientId = patientId;
        BookingDate = bookingDate;
        CreatedAtUtc = createdAtUtc;

        foreach (var serviceId in serviceIds)
            _items.Add(new BookingItem(serviceId));
    }

    public int Id { get; private set; }

    public int PatientId { get; private set; }
    public Patient Patient { get; private set; } = null!;

    public DateOnly BookingDate { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<BookingItem> Items => _items;
}
