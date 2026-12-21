namespace Farmlands.Domain.Model;

/// <summary>
/// A cart priced against today's catalogue. Short or out-of-stock lines are flagged but can still be
/// saved, since a saved order is a wish list. Lines that can no longer be sold block saving, so the
/// customer removes or swaps them first.
/// </summary>
public sealed class CartReview
{
    private CartReview(IReadOnlyList<CartLine> lines)
    {
        Lines = lines;
        var priced = lines.Where(line => line.Status != CartLineStatus.Unavailable).ToList();

        Total = priced.Aggregate(Amount.Zero, (sum, line) => sum.Add(line.LineTotal));
        CanSave = lines.Count > 0 && priced.Count == lines.Count;
        GstInclusive = priced.Select(line => line.GstInclusive).Distinct().ToList() is [var only] ? only : null;
    }

    public IReadOnlyList<CartLine> Lines { get; }

    /// <summary>The sum of the lines that can still be bought.</summary>
    public Amount Total { get; }

    public bool CanSave { get; }

    /// <summary>True or false when every priced line agrees on GST, otherwise null.</summary>
    public bool? GstInclusive { get; }

    public static CartReview Of(Cart cart, IEnumerable<Product> catalogue)
    {
        var byId = catalogue.ToDictionary(product => product.Id);
        var bySku = byId.Values.ToDictionary(product => product.Sku);

        var lines = cart.Items
            .Select(item => byId.TryGetValue(item.ProductId, out var product)
                ? LineFor(product, item.Quantity, bySku)
                : Missing(item))
            .ToList();

        return new CartReview(lines);
    }

    private static CartLine LineFor(Product product, Quantity quantity, Dictionary<Sku, Product> bySku)
    {
        var (status, note) = product.Status == ProductStatus.Discontinued
            ? (CartLineStatus.Unavailable, DiscontinuedNote(product, bySku))
            : product.Stock.OnHand == 0
                ? (CartLineStatus.OutOfStock, "Out of stock.")
                : product.Stock.OnHand < quantity.Value
                    ? (CartLineStatus.Short, $"Only {product.Stock.OnHand} in stock, you need {quantity.Value}.")
                    : (CartLineStatus.Available, (string?)null);

        return new CartLine(product.Id, product.Sku.Value, product.Name, product.Unit, quantity, product.Price, product.GstInclusive, status, note);
    }

    private static string DiscontinuedNote(Product product, Dictionary<Sku, Product> bySku) =>
        product.Attributes.ReplacedBy is { } replacement && bySku.ContainsKey(replacement)
            ? $"No longer sold. Replaced by {replacement}."
            : "No longer sold.";

    private static CartLine Missing(SavedListItem item) =>
        new(item.ProductId, string.Empty, "A product that is no longer in the catalogue", UnitOfMeasure.Each, item.Quantity, Amount.Zero, true, CartLineStatus.Unavailable, "No longer in the catalogue.");
}
