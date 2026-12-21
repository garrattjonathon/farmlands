using Farmlands.Domain.Customers;
using Farmlands.Domain.Lists;
using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure;
using Farmlands.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Tests.Persistence;

public sealed class DatabaseInitializerTests : IAsyncLifetime
{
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
    public async Task Creates_the_schema_and_loads_the_catalog()
    {
        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(8, await read.Categories.CountAsync());
        Assert.Equal(52, await read.Products.CountAsync());
    }

    [LocalDbFact]
    public async Task Seeds_the_default_customer_and_no_saved_lists()
    {
        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        var customer = await read.Customers.SingleAsync();
        Assert.Equal(CustomerId.Create(1), customer.Id);
        Assert.Equal("Bob", customer.Name);
        Assert.Equal(0, await read.SavedLists.CountAsync());
    }

    [LocalDbFact]
    public async Task Round_trips_product_value_objects_and_tags()
    {
        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        var post = await read.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1001"));
        Assert.Equal(1490, post.Price.Amount.Cents);
        Assert.Equal(StockStatus.InStock, post.StockStatus);
        Assert.Equal(1.8m, post.Attributes.LengthM);
        Assert.Equal(4, post.Tags.Count);
        Assert.Contains(Tag.Create("cattle"), post.Tags);
    }

    [LocalDbFact]
    public async Task Loads_every_tag_and_keeps_the_awkward_products_intact()
    {
        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(140, await read.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM product_tags").SingleAsync());

        var old = await read.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1016"));
        Assert.Equal(StockStatus.Discontinued, old.StockStatus);
        Assert.False(old.IsAvailableToOrder);
        Assert.Equal(Sku.Create("FEN-1001"), old.Attributes.ReplacedBy);

        var netting = await read.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1004"));
        Assert.Equal(100m, netting.Attributes.LengthM);
        Assert.Equal(90m, netting.Attributes.HeightCm);
        Assert.Equal(UnitOfMeasure.Roll, netting.Unit);

        var barbed = await read.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1006"));
        Assert.False(barbed.IsAvailableToOrder);
    }

    [LocalDbFact]
    public async Task Initialising_twice_does_not_duplicate_anything()
    {
        await Initialise();
        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(52, await read.Products.CountAsync());
        Assert.Equal(1, await read.Customers.CountAsync());
    }

    [LocalDbFact]
    public async Task A_missing_default_customer_is_restored_without_reseeding_products()
    {
        await Initialise();
        await using (var db = LocalDb.CreateContext(_database))
        {
            await db.Database.ExecuteSqlRawAsync("DELETE FROM customers");
        }

        await Initialise();

        await using var read = LocalDb.CreateContext(_database);
        Assert.Equal(1, await read.Customers.CountAsync());
        Assert.Equal(52, await read.Products.CountAsync());
    }

    [LocalDbFact]
    public async Task A_saved_list_round_trips_for_the_default_customer()
    {
        await Initialise();
        var (postId, wireId) = await TwoProductIds();

        var id = ListId.New();
        await using (var db = LocalDb.CreateContext(_database))
        {
            db.SavedLists.Add(NewList(id, Customer.DefaultId, postId, wireId));
            await db.SaveChangesAsync();
        }

        await using var read = LocalDb.CreateContext(_database);
        var list = await read.SavedLists.SingleAsync(l => l.Id == id);
        Assert.Equal(Customer.DefaultId, list.CustomerId);
        Assert.Equal(2, list.Items.Count);
        Assert.Equal(60, list.Items.Single(i => i.ProductId == postId).Quantity.Value);
    }

    [LocalDbFact]
    public async Task The_database_rejects_a_list_for_an_unknown_customer()
    {
        await Initialise();
        var (postId, wireId) = await TwoProductIds();

        await using var db = LocalDb.CreateContext(_database);
        db.SavedLists.Add(NewList(ListId.New(), CustomerId.Create(2), postId, wireId));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("FOREIGN KEY", exception.InnerException!.Message);
    }

    [LocalDbFact]
    public async Task The_database_rejects_a_zero_quantity_even_if_the_domain_is_bypassed()
    {
        await Initialise();
        var (postId, wireId) = await TwoProductIds();
        await using (var db = LocalDb.CreateContext(_database))
        {
            db.SavedLists.Add(NewList(ListId.New(), Customer.DefaultId, postId, wireId));
            await db.SaveChangesAsync();
        }

        await using var raw = LocalDb.CreateContext(_database);
        var exception = await Assert.ThrowsAsync<SqlException>(() =>
            raw.Database.ExecuteSqlRawAsync("UPDATE saved_list_items SET quantity = 0"));
        Assert.Contains("ck_saved_list_items_quantity", exception.Message);
    }

    private async Task Initialise()
    {
        await using var db = LocalDb.CreateContext(_database);
        await DatabaseInitializer.InitializeAsync(db);
    }

    private async Task<(ProductId Post, ProductId Wire)> TwoProductIds()
    {
        await using var db = LocalDb.CreateContext(_database);
        var post = await db.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1001"));
        var wire = await db.Products.SingleAsync(p => p.Sku == Sku.Create("FEN-1005"));
        return (post.Id, wire.Id);
    }

    private static SavedList NewList(ListId id, CustomerId customerId, ProductId first, ProductId second) =>
        SavedList.Create(
            id,
            customerId,
            "Back paddock fence",
            new DateTimeOffset(2026, 11, 2, 21, 15, 0, TimeSpan.Zero),
            [new SavedListItem(first, Quantity.Create(60)), new SavedListItem(second, Quantity.Create(2))]);
}
