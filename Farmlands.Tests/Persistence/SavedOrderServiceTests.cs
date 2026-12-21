using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Orders;
using Farmlands.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Tests.Persistence;

public class SavedOrderServiceTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 21, 8, 30, 0, TimeSpan.Zero);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private async Task<ProductId> IdOf(string sku)
    {
        await using var db = LocalDb.CreateContext(database.Name);
        return (await db.Products.AsNoTracking().SingleAsync(p => p.Sku == Sku.Create(sku))).Id;
    }

    private async Task<ListId> Save(string name, DateTimeOffset at, params (string Sku, int Quantity)[] lines)
    {
        var items = new List<SavedListItem>();
        foreach (var (sku, quantity) in lines)
        {
            items.Add(new SavedListItem(await IdOf(sku), Quantity.Create(quantity)));
        }

        await using var db = LocalDb.CreateContext(database.Name);
        return await new SavedOrderService(db, new FixedTimeProvider(at)).SaveAsync(Customer.DefaultId, name, items);
    }

    private async Task<IReadOnlyList<SavedOrder>> List(CustomerId? customer = null)
    {
        await using var db = LocalDb.CreateContext(database.Name);
        return await new SavedOrderService(db, TimeProvider.System).ListAsync(customer ?? Customer.DefaultId);
    }

    [LocalDbFact]
    public async Task Saves_a_cart_for_the_customer_and_lists_it_with_current_prices()
    {
        var id = await Save("Back paddock", Morning, ("FEN-1001", 57), ("FEN-1004", 6));

        var order = (await List()).Single(o => o.Id == id.Value);

        Assert.Equal("Back paddock", order.Name);
        Assert.Equal(Morning, order.CreatedUtc);
        Assert.Equal(["FEN-1001", "FEN-1004"], order.Lines.Select(l => l.Sku).Order());
        var posts = order.Lines.Single(l => l.Sku == "FEN-1001");
        Assert.Equal(57, posts.Quantity);
        Assert.Equal(14.90m, posts.UnitPrice);
        Assert.Equal("Galvanised Fence Post 1.8m", posts.Name);
        Assert.Equal((57 * 14.90m) + (6 * 289.00m), order.Total);
        Assert.True(order.GstInclusive);
    }

    [LocalDbFact]
    public async Task Lists_the_newest_order_first()
    {
        var older = await Save("Older", Morning.AddDays(-2), ("FEN-1001", 3));
        var newer = await Save("Newer", Morning.AddDays(-1), ("FEN-1001", 4));

        var ids = (await List()).Select(o => o.Id).ToList();

        Assert.True(ids.IndexOf(newer.Value) < ids.IndexOf(older.Value));
    }

    [LocalDbFact]
    public async Task Does_not_list_another_customers_orders()
    {
        await using (var db = LocalDb.CreateContext(database.Name))
        {
            if (!await db.Customers.AnyAsync(c => c.Id == CustomerId.Create(2)))
            {
                db.Customers.Add(Customer.Create(CustomerId.Create(2), "Alice"));
                await db.SaveChangesAsync();
            }

            db.SavedLists.Add(SavedList.Create(ListId.New(), CustomerId.Create(2), "Alice's order", Morning, [new SavedListItem(await IdOf("FEN-1001"), Quantity.Create(1))]));
            await db.SaveChangesAsync();
        }

        Assert.DoesNotContain(await List(), o => o.Name == "Alice's order");
        Assert.Contains(await List(CustomerId.Create(2)), o => o.Name == "Alice's order");
    }

    [LocalDbFact]
    public async Task Rejects_an_empty_cart_or_a_bad_name()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Save("Nothing in it", Morning));
        await Assert.ThrowsAsync<ArgumentException>(() => Save("  ", Morning, ("FEN-1001", 1)));
        await Assert.ThrowsAsync<ArgumentException>(() => Save(new string('x', SavedList.MaxNameLength + 1), Morning, ("FEN-1001", 1)));
    }

    [LocalDbFact]
    public async Task Trims_the_name()
    {
        var id = await Save("  Gate repairs  ", Morning, ("FEN-1014", 1));

        Assert.Equal("Gate repairs", (await List()).Single(o => o.Id == id.Value).Name);
    }

    private async Task<SavedList?> Find(ListId id, CustomerId? customer = null)
    {
        await using var db = LocalDb.CreateContext(database.Name);
        return await new SavedOrderService(db, TimeProvider.System).FindAsync(customer ?? Customer.DefaultId, id);
    }

    [LocalDbFact]
    public async Task Finds_a_saved_order_with_its_items()
    {
        var id = await Save("Re-order me", Morning, ("FEN-1001", 58), ("FEN-1004", 7));

        var found = await Find(id);

        Assert.NotNull(found);
        Assert.Equal("Re-order me", found.Name);
        Assert.Equal(
            [(await IdOf("FEN-1001"), 58), (await IdOf("FEN-1004"), 7)],
            found.Items.Select(i => (i.ProductId, i.Quantity.Value)).OrderByDescending(i => i.Value));
    }

    [LocalDbFact]
    public async Task Does_not_find_an_unknown_order_or_one_that_belongs_to_someone_else()
    {
        var id = await Save("Bob's order", Morning, ("FEN-1001", 5));

        Assert.Null(await Find(ListId.New()));
        Assert.Null(await Find(id, CustomerId.Create(2)));
    }

    [LocalDbFact]
    public async Task Refuses_to_save_the_same_products_and_quantities_twice()
    {
        await Save("First", Morning, ("FEN-1002", 6), ("FEN-1003", 40));

        var error = await Assert.ThrowsAsync<DuplicateOrderException>(() => Save("A different name", Morning.AddHours(1), ("FEN-1003", 40), ("FEN-1002", 6)));

        Assert.Equal("First", error.ExistingName);
        Assert.Single(await List(), o => o.Lines.Select(l => l.Sku).Order().SequenceEqual(["FEN-1002", "FEN-1003"]));
    }

    [LocalDbFact]
    public async Task Allows_a_similar_order_when_a_quantity_or_product_differs()
    {
        await Save("Base", Morning, ("FEN-1007", 2), ("FEN-1008", 3));

        await Save("More staples", Morning.AddHours(1), ("FEN-1007", 3), ("FEN-1008", 3));
        await Save("Extra line", Morning.AddHours(2), ("FEN-1007", 2), ("FEN-1008", 3), ("FEN-1015", 1));
        await Save("Fewer lines", Morning.AddHours(3), ("FEN-1007", 2));

        Assert.Equal(4, (await List()).Count(o => o.Lines.Any(l => l.Sku == "FEN-1007")));
    }

    [LocalDbFact]
    public async Task Another_customer_can_save_the_same_products_and_quantities()
    {
        await using var db = LocalDb.CreateContext(database.Name);
        if (!await db.Customers.AnyAsync(c => c.Id == CustomerId.Create(2)))
        {
            db.Customers.Add(Customer.Create(CustomerId.Create(2), "Alice"));
            await db.SaveChangesAsync();
        }

        var items = new[] { new SavedListItem(await IdOf("FEN-1013"), Quantity.Create(9)) };
        await Save("Bob's insulators", Morning, ("FEN-1013", 9));

        var id = await new SavedOrderService(db, new FixedTimeProvider(Morning)).SaveAsync(CustomerId.Create(2), "Alice's insulators", items);

        Assert.Contains(await List(CustomerId.Create(2)), o => o.Id == id.Value);
    }

    [LocalDbFact]
    public async Task Reports_a_bad_name_before_a_duplicate()
    {
        await Save("Original", Morning, ("FEN-1009", 1));

        await Assert.ThrowsAsync<ArgumentException>(() => Save(" ", Morning, ("FEN-1009", 1)));
    }

    [LocalDbFact]
    public async Task Finds_the_default_customer_by_name()
    {
        await using var db = LocalDb.CreateContext(database.Name);

        var customer = await new CurrentCustomer(db).GetAsync();

        Assert.Equal(new CustomerSummary(1, "Bob"), customer);
    }
}
