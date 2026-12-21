using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Orders;
using Farmlands.Infrastructure.Persistence;
using Farmlands.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Farmlands.Infrastructure;

public static class DatabaseInitializer
{
    private const string SeedScriptResource = "SeedData.sql";

    public static IServiceCollection AddFarmlandsInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FarmlandsDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IProductCatalogue, ProductCatalogue>();
        services.AddScoped<Assistant.IProductSource, EfProductSource>();
        services.AddScoped<ICurrentCustomer, CurrentCustomer>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ISavedOrderService, SavedOrderService>();
        return services;
    }

    /// <summary>
    /// Creates the schema if needed, then loads the default customer and runs SeedData.sql. Each part
    /// skips itself when its data is already there, so this is safe to call on every start.
    /// Saved lists are never seeded.
    /// </summary>
    public static async Task InitializeAsync(FarmlandsDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (!await db.Customers.AnyAsync(c => c.Id == Customer.DefaultId, cancellationToken))
        {
            db.Customers.Add(Customer.CreateDefault());
            await db.SaveChangesAsync(cancellationToken);
        }

        await RunSeedScriptAsync(db, cancellationToken);
    }

    private static async Task RunSeedScriptAsync(FarmlandsDbContext db, CancellationToken cancellationToken)
    {
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(SeedScriptResource)
            ?? throw new InvalidOperationException($"The embedded resource '{SeedScriptResource}' is missing.");
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync(cancellationToken);

        // ExecuteSqlRaw would read the braces in the JSON attributes as format placeholders, so use the connection directly.
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = script;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
