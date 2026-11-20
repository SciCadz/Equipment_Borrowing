using System.Data.Common;
using CareFlow.Application.Interfaces;
using CareFlow.Application.Services;
using CareFlow.Infrastructure.Persistence;
using CareFlow.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CareFlow.Tests;

/// <summary>A clock frozen at a known moment so the "date in the past" rule is deterministic.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;
    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Builds a new DbContext (optionally with interceptors) over one SQLite file.</summary>
internal sealed class TestDbContextFactory : IDbContextFactory<CareFlowDbContext>
{
    private readonly DbContextOptions<CareFlowDbContext> _options;

    public TestDbContextFactory(string databasePath, params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<CareFlowDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString());

        if (interceptors.Length > 0)
            builder.AddInterceptors(interceptors);

        _options = builder.Options;
    }

    public CareFlowDbContext CreateDbContext() => new(_options);
}

/// <summary>
/// Test double that makes the database fail while the booking's items are being inserted.
/// By then the booking header row has already been written inside the same transaction, so
/// this proves the transaction rolls back work that had really reached the database.
/// </summary>
internal sealed class FailOnBookingItemInsertInterceptor : DbCommandInterceptor
{
    public int FailureCount { get; private set; }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ThrowIfBookingItemInsert(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ThrowIfBookingItemInsert(command);
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        ThrowIfBookingItemInsert(command);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void ThrowIfBookingItemInsert(DbCommand command)
    {
        if (command.CommandText.Contains("INSERT INTO \"BookingItems\"", StringComparison.Ordinal))
        {
            FailureCount++;
            throw new InvalidOperationException("Simulated database failure while inserting booking items.");
        }
    }
}

/// <summary>
/// A throw-away SQLite database file per test, created the same way the app creates it
/// (migrations when they exist, otherwise the current model), plus helpers to build services.
/// </summary>
internal sealed class TestEnvironment : IDisposable
{
    public static readonly DateOnly Today = new(2026, 11, 20);
    public static readonly DateOnly Tomorrow = new(2026, 11, 21);

    // Seed data: 1 CBC (cap 5), 2 Urinalysis (cap 5), 3 Chest X-Ray (cap 3), 4 ECG (cap 2)
    public const int Cbc = 1, Urinalysis = 2, ChestXRay = 3, Ecg = 4;

    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"careflow-test-{Guid.NewGuid():N}.db");

    public TimeProvider Clock { get; } = new FixedTimeProvider(new DateTimeOffset(2026, 11, 20, 9, 0, 0, TimeSpan.Zero));

    public TestEnvironment()
    {
        using var db = new TestDbContextFactory(DatabasePath).CreateDbContext();
        if (db.Database.GetMigrations().Any())
            db.Database.Migrate();          // exercises the real migration history
        else
            db.Database.EnsureCreated();    // falls back to the model if migrations are not generated yet
    }

    public IUnitOfWorkFactory CreateUnitOfWorkFactory(params IInterceptor[] interceptors) =>
        new EfUnitOfWorkFactory(new TestDbContextFactory(DatabasePath, interceptors));

    public BookingService CreateBookingService(params IInterceptor[] interceptors) =>
        new(CreateUnitOfWorkFactory(interceptors), Clock);

    public AvailabilityService CreateAvailabilityService() => new(CreateUnitOfWorkFactory());

    public BookingQueryService CreateQueryService() => new(CreateUnitOfWorkFactory());

    /// <summary>Counts rows with plain SQL, independently of the application code under test.</summary>
    public int CountRows(string table)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = DatabasePath }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM \"{table}\"";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(DatabasePath); } catch { /* temp file; best effort */ }
    }
}
