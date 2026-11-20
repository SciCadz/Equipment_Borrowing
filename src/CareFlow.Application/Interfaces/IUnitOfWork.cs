namespace CareFlow.Application.Interfaces;

/// <summary>
/// One unit of work = one database session. It exposes the repositories that share that
/// session plus explicit transaction control, so the application layer can decide where the
/// transaction boundary is without knowing anything about EF Core or SQLite.
/// Disposing without committing discards the transaction (nothing is persisted).
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    IPatientRepository Patients { get; }
    IDiagnosticServiceRepository Services { get; }
    IBookingRepository Bookings { get; }

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}
