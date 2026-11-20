using CareFlow.Application.Interfaces;
using CareFlow.Domain;
using CareFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CareFlow.Infrastructure.Repositories;

internal sealed class EfDiagnosticServiceRepository : IDiagnosticServiceRepository
{
    private readonly CareFlowDbContext _db;

    public EfDiagnosticServiceRepository(CareFlowDbContext db) => _db = db;

    public async Task<IReadOnlyList<DiagnosticService>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.DiagnosticServices
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DiagnosticService>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();

        return await _db.DiagnosticServices
            .AsNoTracking()
            .Where(s => idList.Contains(s.Id))
            .ToListAsync(cancellationToken);
    }
}
