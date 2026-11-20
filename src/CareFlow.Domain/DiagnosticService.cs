namespace CareFlow.Domain;

/// <summary>A diagnostic service (e.g. ECG) with a maximum number of bookings per day.</summary>
public class DiagnosticService
{
    private DiagnosticService() { Name = string.Empty; } // EF Core

    public DiagnosticService(int id, string name, int dailyCapacity)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Service name is required.", nameof(name));
        if (dailyCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(dailyCapacity), "Daily capacity must be positive.");

        Id = id;
        Name = name;
        DailyCapacity = dailyCapacity;
    }

    public int Id { get; private set; }
    public string Name { get; private set; }
    public int DailyCapacity { get; private set; }
}
