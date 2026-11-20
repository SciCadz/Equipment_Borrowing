namespace CareFlow.Application.Common;

/// <summary>One row of the confirmed-bookings list.</summary>
public sealed record BookingSummary(
    int Id,
    string PatientNumber,
    string PatientName,
    DateOnly BookingDate,
    int ServiceCount);
