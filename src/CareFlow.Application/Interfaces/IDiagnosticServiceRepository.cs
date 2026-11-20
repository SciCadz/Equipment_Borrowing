using CareFlow.Domain;

namespace CareFlow.Application.Interfaces;

public interface IDiagnosticServiceRepository
{
    Task<IReadOnlyList<DiagnosticService>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DiagnosticService>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default);
}
