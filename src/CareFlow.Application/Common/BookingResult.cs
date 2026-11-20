using CareFlow.Domain;

namespace CareFlow.Application.Common;

/// <summary>
/// Outcome of a booking attempt. Business-rule failures are returned (not thrown),
/// so callers always get a message they can show without presenting a failure as success.
/// </summary>
public sealed record BookingResult(
    bool IsSuccess,
    int? BookingId,
    BookingFailureReason FailureReason,
    string Message,
    IReadOnlyList<string> UnavailableServices)
{
    public static BookingResult Success(int bookingId, string message) =>
        new(true, bookingId, BookingFailureReason.None, message, Array.Empty<string>());

    public static BookingResult Failure(
        BookingFailureReason reason,
        string message,
        IReadOnlyList<string>? unavailableServices = null) =>
        new(false, null, reason, message, unavailableServices ?? Array.Empty<string>());
}
