using CareFlow.Application.Common;
using CareFlow.Domain;

namespace CareFlow.Application.Interfaces;

public interface IPatientRepository
{
    /// <summary>Used by the booking workflow to enforce BR-01 (patient must exist).</summary>
    Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Used to fill the patient picker.</summary>
    Task<IReadOnlyList<PatientInfo>> GetAllAsync(CancellationToken cancellationToken = default);
}
