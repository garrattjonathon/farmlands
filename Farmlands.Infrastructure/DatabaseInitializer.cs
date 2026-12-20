using Farmlands.Infrastructure.Persistence;
using Farmlands.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Farmlands.Infrastructure;

public static class DatabaseInitializer
{
    public static IServiceCollection AddFarmlandsInfrastructure(this IServiceCollection services, string connectionString) =>
        services.AddDbContext<FarmlandsDbContext>(options => options.UseSqlServer(connectionString));

    /// <summary>Creates the schema if needed and loads the seed once. Safe to call on every start.</summary>
    public static async Task InitializeAsync(FarmlandsDbContext db, string seedPath, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var catalog = SeedReader.ReadFile(seedPath);
        db.Categories.AddRange(catalog.Categories);
        db.Products.AddRange(catalog.Products);
        db.SavedLists.AddRange(catalog.SavedLists);
        await db.SaveChangesAsync(cancellationToken);
    }
}
