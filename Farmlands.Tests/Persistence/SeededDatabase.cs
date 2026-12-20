using Farmlands.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Tests.Persistence;

/// <summary>One seeded LocalDB database shared by the read-only tests in a class.</summary>
public sealed class SeededDatabase : IAsyncLifetime
{
    public string Name { get; } = $"Farmlands_Tests_{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        if (!LocalDb.IsAvailable)
        {
            return;
        }

        await using var db = LocalDb.CreateContext(Name);
        await DatabaseInitializer.InitializeAsync(db, Path.Combine(AppContext.BaseDirectory, "product-assistant-seed.json"));
    }

    public async Task DisposeAsync()
    {
        if (!LocalDb.IsAvailable)
        {
            return;
        }

        await using var db = LocalDb.CreateContext(Name);
        await db.Database.EnsureDeletedAsync();
        SqlConnection.ClearAllPools();
    }
}
