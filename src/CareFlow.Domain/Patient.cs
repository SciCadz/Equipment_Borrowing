namespace CareFlow.Domain;

/// <summary>An existing patient. Patients are seeded; there is no registration workflow.</summary>
public class Patient
{
    private Patient() { PatientNumber = string.Empty; FullName = string.Empty; } // EF Core

    public Patient(int id, string patientNumber, string fullName)
    {
        if (string.IsNullOrWhiteSpace(patientNumber)) throw new ArgumentException("Patient number is required.", nameof(patientNumber));
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Full name is required.", nameof(fullName));

        Id = id;
        PatientNumber = patientNumber;
        FullName = fullName;
    }

    public int Id { get; private set; }
    public string PatientNumber { get; private set; }
    public string FullName { get; private set; }
}
