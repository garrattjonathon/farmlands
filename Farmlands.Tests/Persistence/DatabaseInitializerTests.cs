using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure;
using Farmlands.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Tests.Persistence;

public sealed class DatabaseInitializerTests : IAsyncLifetime
{
    private static readonly string SeedPath = Path.Combine(AppContext.BaseDirectory, "product-assistant-seed.json");
    private readonly string _database = $"Farmlands_Tests_{Guid.NewGuid():N}";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (!LocalDb.IsAvailable)
        {
            return;
        }

        await using var db = LocalDb.CreateContext(_database);
        await db.Database.EnsureDeletedAsync();
        SqlConnection.ClearAllPools();
    }

    [LocalDbFact]
    public async Task Creates_the_schema_and_loads_the_seed()
    {
        await using (var db = LocalDb.CreateContext(_database))
        {
            await DatabaseInitializer.InitializeAsync(db, SeedPath);
        }

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(8, await read.Categories.CountAsync());
        Assert.Equal(52, await read.Products.CountAsync());
        Assert.Equal(2, await read.SavedLists.CountAsync());
    }

    [LocalDbFact]
    public async Task Round_trips_value_objects_tags_and_list_items()
    {
        await using (var db = LocalDb.CreateContext(_database))
        {
            await DatabaseInitializer.InitializeAsync(db, SeedPath);
        }

        await using var read = LocalDb.CreateContext(_database);
        var post = await read.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1001"));
        Assert.Equal(1490, post.Price.Amount.Cents);
        Assert.Equal(StockStatus.InStock, post.StockStatus);
        Assert.Equal(1.8m, post.Attributes.LengthM);
        Assert.Equal(4, post.Tags.Count);
        Assert.Contains(Tag.Create("cattle"), post.Tags);

        var list = await read.SavedLists.SingleAsync(l => l.CustomerId == CustomerId.Create("CUST-1001"));
        Assert.Equal(4, list.Items.Count);
        Assert.Equal(post.Id, list.Items.Single(i => i.Quantity.Value == 60).ProductId);
    }

    [LocalDbFact]
    public async Task Initialising_twice_does_not_duplicate_the_seed()
    {
        for (var run = 0; run < 2; run++)
        {
            await using var db = LocalDb.CreateContext(_database);
            await DatabaseInitializer.InitializeAsync(db, SeedPath);
        }

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(52, await read.Products.CountAsync());
        Assert.Equal(2, await read.SavedLists.CountAsync());
    }

    [LocalDbFact]
    public async Task The_database_rejects_a_zero_quantity_even_if_the_domain_is_bypassed()
    {
        await using (var db = LocalDb.CreateContext(_database))
        {
            await DatabaseInitializer.InitializeAsync(db, SeedPath);
        }

        await using var read = LocalDb.CreateContext(_database);
        var exception = await Assert.ThrowsAsync<SqlException>(() =>
            read.Database.ExecuteSqlRawAsync("UPDATE saved_list_items SET quantity = 0"));
        Assert.Contains("ck_saved_list_items_quantity", exception.Message);
    }
}
