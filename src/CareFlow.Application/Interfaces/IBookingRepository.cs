using CareFlow.Application.Common;
using CareFlow.Domain;

namespace CareFlow.Application.Interfaces;

public interface IBookingRepository
{
    /// <summary>
    /// Number of confirmed bookings per service on a date (serviceId -> count), read from
    /// persisted data. Services with no bookings are simply absent from the result.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetBookedCountsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a new booking (and its items). Nothing is persisted until the unit of work saves.</summary>
    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingSummary>> GetSummariesAsync(CancellationToken cancellationToken = default);

    Task<BookingDetail?> GetDetailAsync(int bookingId, CancellationToken cancellationToken = default);
}
