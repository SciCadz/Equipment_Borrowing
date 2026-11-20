using CareFlow.Application.Common;
using CareFlow.Application.Interfaces;
using CareFlow.Domain;
using CareFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CareFlow.Infrastructure.Repositories;

internal sealed class EfPatientRepository : IPatientRepository
{
    private readonly CareFlowDbContext _db;

    public EfPatientRepository(CareFlowDbContext db) => _db = db;

    // Read-only: nothing here is modified, so change tracking is unnecessary.
    public Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PatientInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Patients
            .AsNoTracking()
            .OrderBy(p => p.FullName)
            .Select(p => new PatientInfo(p.Id, p.PatientNumber, p.FullName))
            .ToListAsync(cancellationToken);
    }
}
