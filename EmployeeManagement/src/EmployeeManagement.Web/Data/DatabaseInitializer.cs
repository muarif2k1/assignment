using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Web.Data;

public static class DatabaseInitializer
{
    /// <summary>
    /// Creates / upgrades the database on start-up.
    /// - If EF migrations exist in the assembly they are applied (production-style path).
    /// - Otherwise the schema + seed data are created from the model, so the app runs out of the box.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, ILogger logger)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        try
        {
            if (db.Database.GetMigrations().Any())
            {
                logger.LogInformation("Applying EF Core migrations...");
                await db.Database.MigrateAsync();
            }
            else
            {
                logger.LogInformation("No migrations found - ensuring database exists from the model.");
                await db.Database.EnsureCreatedAsync();
            }
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex,
                "Could not initialise the database. Check the 'DefaultConnection' connection string and that SQL Server is running.");
            throw;
        }
    }
}
