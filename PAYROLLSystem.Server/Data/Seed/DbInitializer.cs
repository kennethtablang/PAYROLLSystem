using Microsoft.EntityFrameworkCore;

namespace PAYROLLSystem.Server.Data.Seed;

/// <summary>
/// Applies pending migrations and seeds reference data at startup.
/// Every seeder checks whether its table is already populated, so this is safe to
/// run on every boot.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        bool isDevelopment,
        bool includeDemoData)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<PayrollDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DbInitializer));

        logger.LogInformation("Applying database migrations…");
        await db.Database.MigrateAsync();

        logger.LogInformation("Seeding roles and the administrator account…");
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, configuration, isDevelopment);

        logger.LogInformation("Seeding statutory reference tables…");
        await StatutorySeeder.SeedAsync(db);

        logger.LogInformation("Seeding company reference data…");
        await ReferenceSeeder.SeedAsync(db);

        if (includeDemoData)
        {
            logger.LogInformation("Seeding demo organisation and employees…");
            await DemoSeeder.SeedAsync(db);

            logger.LogInformation("Seeding one demo account per role…");
            await DemoUserSeeder.SeedAsync(scope.ServiceProvider);
        }

        logger.LogInformation("Database initialisation complete.");
    }
}
