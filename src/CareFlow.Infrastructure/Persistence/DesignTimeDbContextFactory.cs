using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CareFlow.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools (Add-Migration / dotnet ef) so they can build a DbContext
/// without starting the Avalonia app. The running application gets its DbContext from
/// <c>DependencyInjection.AddCareFlowPersistence</c>.
/// Set the CAREFLOW_DB_PATH environment variable to make "database update" target the same
/// file as the app; otherwise a throw-away "careflow.design.db" is used.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CareFlowDbContext>
{
    public CareFlowDbContext CreateDbContext(string[] args)
    {
        var path = Environment.GetEnvironmentVariable("CAREFLOW_DB_PATH");
        if (string.IsNullOrWhiteSpace(path))
            path = "careflow.design.db";

        var options = new DbContextOptionsBuilder<CareFlowDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder { DataSource = path }.ToString())
            .Options;

        return new CareFlowDbContext(options);
    }
}
