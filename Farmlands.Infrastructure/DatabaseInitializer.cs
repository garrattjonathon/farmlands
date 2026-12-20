using Farmlands.Domain.Customers;
using Farmlands.Infrastructure.Persistence;
using Farmlands.Infrastructure.Queries;
using Farmlands.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Farmlands.Infrastructure;

public static class DatabaseInitializer
{
    public static IServiceCollection AddFarmlandsInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FarmlandsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IProductCatalogue, ProductCatalogue>();
        return services;
    }

    /// <summary>
    /// Creates the schema if needed, then loads the catalog and the default customer. Each part is
    /// skipped when it is already there, so this is safe to call on every start. Saved lists are never seeded.
    /// </summary>
    public static async Task InitializeAsync(FarmlandsDbContext db, string seedPath, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (!await db.Customers.AnyAsync(c => c.Id == Customer.DefaultId, cancellationToken))
        {
            db.Customers.Add(Customer.CreateDefault());
        }

        if (!await db.Products.AnyAsync(cancellationToken))
        {
            var catalog = SeedReader.ReadFile(seedPath);
            db.Categories.AddRange(catalog.Categories);
            db.Products.AddRange(catalog.Products);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
