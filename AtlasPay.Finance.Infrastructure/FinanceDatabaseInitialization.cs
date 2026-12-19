using AtlasPay.Finance.Infrastructure.Persistence;
using AtlasPay.Finance.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AtlasPay.Finance.Infrastructure;

public static class FinanceDatabaseInitialization
{
    public static async Task InitializeFinanceDatabaseAsync(
        this IServiceProvider services, CancellationToken ct = default)
    {
        var logger = services.GetRequiredService<ILogger<FinanceDbContext>>();
        var runMigrations = false;

        for (var attempt = 1; ; attempt++)
        {
            await using var scope = services.CreateAsyncScope();
            var provider = scope.ServiceProvider;
            try
            {
                var database = provider.GetRequiredService<FinanceDbContext>().Database;
                if (!runMigrations)
                {
                    var creator = database.GetService<IRelationalDatabaseCreator>();
                    runMigrations = !await creator.ExistsAsync(ct) || !await creator.HasTablesAsync(ct);
                }

                if (runMigrations)
                {
                    await database.MigrateAsync(ct);
                    await provider.GetRequiredService<FinanceFunctionsDbContext>().Database.MigrateAsync(ct);
                }

                await provider.GetRequiredService<InternalLedgerBootstrapper>().InitializeAsync(ct);
                return;
            }
            catch (NpgsqlException ex) when (attempt < 10 && ex.IsTransient)
            {
                logger.LogWarning(ex, "Finance database initialization attempt {Attempt} failed. Retrying in 5s", attempt);
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }
}
