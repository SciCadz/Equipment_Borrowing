namespace CareFlow.Application.Common;

/// <summary>Full detail of one confirmed booking.</summary>
public sealed record BookingDetail(
    int Id,
    string PatientNumber,
    string PatientName,
    DateOnly BookingDate,
    DateTime CreatedAtUtc,
    IReadOnlyList<string> Services);
