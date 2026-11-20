namespace CareFlow.Domain;

/// <summary>
/// Pure business rules. No database, no UI, no clock access: everything the rules
/// need is passed in, which keeps them trivially testable.
/// </summary>
public static class BookingRules
{
    public const int MinServicesPerBooking = 1;   // BR-02
    public const int MaxServicesPerBooking = 3;   // BR-02

    /// <summary>
    /// Validates the parts of a request that do not need the database:
    /// BR-02 (1-3 services), BR-06 (no duplicates), BR-03 (date not in the past).
    /// Returns <see cref="BookingFailureReason.None"/> when the request is acceptable.
    /// </summary>
    public static BookingFailureReason ValidateRequest(
        DateOnly bookingDate,
        DateOnly today,
        IReadOnlyCollection<int> serviceIds)
    {
        if (serviceIds.Count < MinServicesPerBooking)
            return BookingFailureReason.NoServicesSelected;

        if (serviceIds.Count > MaxServicesPerBooking)
            return BookingFailureReason.TooManyServices;

        if (serviceIds.Distinct().Count() != serviceIds.Count)
            return BookingFailureReason.DuplicateServices;

        if (bookingDate < today)
            return BookingFailureReason.DateInPast;

        return BookingFailureReason.None;
    }

    /// <summary>
    /// BR-04 / BR-05: every selected service consumes one unit of its daily capacity,
    /// so a service can accept one more booking only while bookings already confirmed
    /// for that date are below its capacity.
    /// </summary>
    public static bool HasCapacity(int dailyCapacity, int alreadyBooked) => alreadyBooked < dailyCapacity;
}
