using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Infrastructure.Orders;

/// <summary>A line on a saved order, priced at today's catalogue price rather than the price when it was saved.</summary>
public sealed record SavedOrderLine(string Sku, string Name, UnitOfMeasure Unit, int Quantity, decimal UnitPrice);

public sealed record SavedOrder(
    Guid Id,
    string Name,
    DateTimeOffset CreatedUtc,
    IReadOnlyList<SavedOrderLine> Lines,
    decimal Total,
    bool? GstInclusive);

/// <summary>The customer already has a saved order with exactly these products and quantities.</summary>
public sealed class DuplicateOrderException(string existingName)
    : Exception($"A saved order with the same products and quantities already exists: \"{existingName}\".")
{
    public string ExistingName { get; } = existingName;
}

public interface ISavedOrderService
{
    /// <summary>
    /// Saves the items as a new order. Throws <see cref="ArgumentException"/> for no items or a bad name,
    /// and <see cref="DuplicateOrderException"/> when the customer already saved the same products in the same quantities.
    /// </summary>
    Task<ListId> SaveAsync(CustomerId customerId, string name, IReadOnlyList<SavedListItem> items, CancellationToken cancellationToken = default);

    /// <summary>One of the customer's saved orders, or null when it does not exist or belongs to someone else.</summary>
    Task<SavedList?> FindAsync(CustomerId customerId, ListId listId, CancellationToken cancellationToken = default);

    /// <summary>The customer's saved orders, newest first.</summary>
    Task<IReadOnlyList<SavedOrder>> ListAsync(CustomerId customerId, CancellationToken cancellationToken = default);
}

public sealed class SavedOrderService(FarmlandsDbContext db, TimeProvider timeProvider) : ISavedOrderService
{
    public async Task<ListId> SaveAsync(CustomerId customerId, string name, IReadOnlyList<SavedListItem> items, CancellationToken cancellationToken = default)
    {
        var list = SavedList.Create(ListId.New(), customerId, name, timeProvider.GetUtcNow().ToUniversalTime(), items);

        var existing = await db.SavedLists.AsNoTracking()
            .Where(other => other.CustomerId == customerId)
            .OrderByDescending(other => other.CreatedUtc)
            .ToListAsync(cancellationToken);
        if (existing.FirstOrDefault(other => other.HasSameItemsAs(list.Items)) is { } duplicate)
        {
            throw new DuplicateOrderException(duplicate.Name);
        }

        db.SavedLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return list.Id;
    }

    public async Task<SavedList?> FindAsync(CustomerId customerId, ListId listId, CancellationToken cancellationToken = default) =>
        await db.SavedLists.AsNoTracking()
            .SingleOrDefaultAsync(list => list.Id == listId && list.CustomerId == customerId, cancellationToken);

    public async Task<IReadOnlyList<SavedOrder>> ListAsync(CustomerId customerId, CancellationToken cancellationToken = default)
    {
        var lists = await db.SavedLists.AsNoTracking()
            .Where(list => list.CustomerId == customerId)
            .OrderByDescending(list => list.CreatedUtc)
            .ToListAsync(cancellationToken);

        var productIds = lists.SelectMany(list => list.Items).Select(item => item.ProductId).Distinct().ToList();
        var products = await db.Products.AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        return lists.Select(list => ToOrder(list, products)).ToList();
    }

    private static SavedOrder ToOrder(SavedList list, Dictionary<ProductId, Product> products)
    {
        var lines = list.Items
            .Select(item => (Item: item, Product: products[item.ProductId]))
            .OrderBy(pair => pair.Product.Sku.Value, StringComparer.Ordinal)
            .ToList();

        var total = lines.Aggregate(Amount.Zero, (sum, pair) => sum.Add(pair.Product.Price.Multiply(pair.Item.Quantity)));
        var gst = lines.Select(pair => pair.Product.GstInclusive).Distinct().ToList() is [var only] ? only : (bool?)null;

        return new SavedOrder(
            list.Id.Value,
            list.Name,
            list.CreatedUtc,
            lines.Select(pair => new SavedOrderLine(pair.Product.Sku.Value, pair.Product.Name, pair.Product.Unit, pair.Item.Quantity.Value, pair.Product.Price.ToDecimal())).ToList(),
            total.ToDecimal(),
            gst);
    }
}
