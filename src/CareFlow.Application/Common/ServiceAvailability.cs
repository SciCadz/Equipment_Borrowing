namespace CareFlow.Application.Common;

/// <summary>A diagnostic service and its remaining capacity on one date.</summary>
public sealed record ServiceAvailability(
    int ServiceId,
    string Name,
    int DailyCapacity,
    int Booked)
{
    public int Remaining => Math.Max(0, DailyCapacity - Booked);
    public bool IsFull => Remaining == 0;
}
