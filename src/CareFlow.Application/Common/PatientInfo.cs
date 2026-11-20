namespace CareFlow.Application.Common;

public sealed record PatientInfo(int Id, string PatientNumber, string FullName)
{
    public string Display => $"{FullName} ({PatientNumber})";
}
