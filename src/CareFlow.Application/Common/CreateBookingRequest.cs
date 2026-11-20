namespace CareFlow.Application.Common;

public sealed record CreateBookingRequest(
    int PatientId,
    DateOnly BookingDate,
    IReadOnlyList<int> ServiceIds);
