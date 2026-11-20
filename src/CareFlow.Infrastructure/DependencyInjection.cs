using CareFlow.Application.Interfaces;
using CareFlow.Infrastructure.Persistence;
using CareFlow.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CareFlow.Infrastructure;

/// <summary>Registration and start-up helpers so the Desktop project never touches EF Core directly.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddCareFlowPersistence(this IServiceCollection services, string databasePath)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();

        services.AddDbContextFactory<CareFlowDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<IUnitOfWorkFactory, EfUnitOfWorkFactory>();

        return services;
    }

    /// <summary>
    /// Applies EF Core migrations: creates the database and seed data on first run and keeps any
    /// existing data afterwards. The database is never deleted or recreated.
    /// </summary>
    public static void InitializeCareFlowDatabase(this IServiceProvider services)
    {
        var factory = services.GetRequiredService<IDbContextFactory<CareFlowDbContext>>();
        using var db = factory.CreateDbContext();

        if (!db.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No EF Core migrations were found. Generate the initial migration first " +
                "(see README.md, step 2): Add-Migration InitialCreate");
        }

        db.Database.Migrate();
    }
}
