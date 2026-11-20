using CareFlow.Domain;

namespace CareFlow.Infrastructure.Persistence;

/// <summary>
/// Fictional reference data, applied through the migration (HasData) so a fresh database
/// is usable immediately. Capacities are deliberately small so "fully booked" is easy to demonstrate.
/// </summary>
public static class SeedData
{
    public static IReadOnlyList<Patient> Patients { get; } = new[]
    {
        new Patient(1, "P-0001", "Maria Santos"),
        new Patient(2, "P-0002", "Juan Dela Cruz"),
        new Patient(3, "P-0003", "Ana Reyes"),
        new Patient(4, "P-0004", "Carlos Mendoza"),
        new Patient(5, "P-0005", "Liza Ramirez"),
    };

    public static IReadOnlyList<DiagnosticService> Services { get; } = new[]
    {
        new DiagnosticService(1, "Complete Blood Count", 5),
        new DiagnosticService(2, "Urinalysis", 5),
        new DiagnosticService(3, "Chest X-Ray", 3),
        new DiagnosticService(4, "ECG", 2),
    };
}
