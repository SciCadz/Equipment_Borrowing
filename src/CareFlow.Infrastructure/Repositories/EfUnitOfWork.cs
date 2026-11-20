using CareFlow.Application.Interfaces;
using CareFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CareFlow.Infrastructure.Repositories;

/// <summary>
/// One database session (a DbContext) plus an explicit database transaction.
/// All three repositories share the same DbContext, so reads and writes made between
/// <see cref="BeginTransactionAsync"/> and <see cref="CommitAsync"/> belong to one transaction.
/// If the unit of work is disposed without committing, the transaction is rolled back.
/// </summary>
internal sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly CareFlowDbContext _db;
    private IDbContextTransaction? _transaction;

    public EfUnitOfWork(CareFlowDbContext db)
    {
        _db = db;
        Patients = new EfPatientRepository(db);
        Services = new EfDiagnosticServiceRepository(db);
        Bookings = new EfBookingRepository(db);
    }

    public IPatientRepository Patients { get; }
    public IDiagnosticServiceRepository Services { get; }
    public IBookingRepository Bookings { get; }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction ??= await _db.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            throw new InvalidOperationException("There is no active transaction to commit.");

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null)
            return;

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            // Never committed => disposing the transaction discards it.
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        await _db.DisposeAsync();
    }
}
