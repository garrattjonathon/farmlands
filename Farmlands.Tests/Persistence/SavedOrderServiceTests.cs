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
        var older = await Save("Older", Morning.AddDays(-2), ("FEN-1001", 1));
        var newer = await Save("Newer", Morning.AddDays(-1), ("FEN-1001", 1));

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

    [LocalDbFact]
    public async Task Finds_the_default_customer_by_name()
    {
        await using var db = LocalDb.CreateContext(database.Name);

        var customer = await new CurrentCustomer(db).GetAsync();

        Assert.Equal(new CustomerSummary(1, "Bob"), customer);
    }
}
