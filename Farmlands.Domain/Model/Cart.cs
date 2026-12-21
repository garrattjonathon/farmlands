using System.Text.Json;
using System.Text.Json.Serialization;

namespace Farmlands.Domain.Model;

/// <summary>
/// What a customer has picked so far. It holds only product ids and quantities, so prices and stock are
/// always looked up fresh when the cart is shown or saved. The limits keep a hand-edited cookie or
/// repeated clicks from growing it without bound.
/// </summary>
public sealed class Cart
{
    public const int MaxLines = 50;
    public const int MaxQuantityPerLine = 999;

    private readonly List<SavedListItem> _items = [];

    public IReadOnlyList<SavedListItem> Items => _items.AsReadOnly();

    public bool IsEmpty => _items.Count == 0;

    public void Add(ProductId productId, Quantity quantity)
    {
        var index = IndexOf(productId);
        if (index < 0)
        {
            EnsureRoomForNewLine();
            EnsureWithinLimit(quantity);
            _items.Add(new SavedListItem(productId, quantity));
            return;
        }

        var total = _items[index].Quantity.Add(quantity);
        EnsureWithinLimit(total);
        _items[index] = new SavedListItem(productId, total);
    }

    public void SetQuantity(ProductId productId, Quantity quantity)
    {
        EnsureWithinLimit(quantity);
        var index = IndexOf(productId);
        if (index < 0)
        {
            EnsureRoomForNewLine();
            _items.Add(new SavedListItem(productId, quantity));
            return;
        }

        _items[index] = new SavedListItem(productId, quantity);
    }

    public bool Remove(ProductId productId)
    {
        var index = IndexOf(productId);
        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);
        return true;
    }

    public void Clear() => _items.Clear();

    public string ToJson() =>
        JsonSerializer.Serialize(_items.Select(item => new Line(item.ProductId.Value, item.Quantity.Value)));

    /// <summary>
    /// Reads a cart back from its stored text. The text comes from a session that can be damaged or
    /// edited, so anything unreadable is dropped line by line instead of failing the request.
    /// </summary>
    public static Cart FromJson(string? json)
    {
        var cart = new Cart();
        if (string.IsNullOrWhiteSpace(json))
        {
            return cart;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return cart;
            }

            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (TryReadLine(element, out var productId, out var quantity))
                {
                    try
                    {
                        cart.Add(productId, quantity);
                    }
                    catch (InvalidOperationException)
                    {
                        // Over a limit: leave this line out and keep the rest.
                    }
                }
            }
        }
        catch (JsonException)
        {
            return new Cart();
        }

        return cart;
    }

    private static bool TryReadLine(JsonElement element, out ProductId productId, out Quantity quantity)
    {
        productId = null!;
        quantity = null!;

        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty("p", out var p) || p.ValueKind != JsonValueKind.Number || !p.TryGetInt32(out var id) || id <= 0
            || !element.TryGetProperty("q", out var q) || q.ValueKind != JsonValueKind.Number || !q.TryGetInt32(out var count)
            || count < 1 || count > MaxQuantityPerLine)
        {
            return false;
        }

        productId = ProductId.Create(id);
        quantity = Quantity.Create(count);
        return true;
    }

    private int IndexOf(ProductId productId) => _items.FindIndex(item => item.ProductId == productId);

    private void EnsureRoomForNewLine()
    {
        if (_items.Count >= MaxLines)
        {
            throw new InvalidOperationException($"A cart can hold at most {MaxLines} different products.");
        }
    }

    private static void EnsureWithinLimit(Quantity quantity)
    {
        if (quantity.Value > MaxQuantityPerLine)
        {
            throw new InvalidOperationException($"You can order at most {MaxQuantityPerLine} of one product at a time.");
        }
    }

    private sealed record Line(
        [property: JsonPropertyName("p")] int ProductId,
        [property: JsonPropertyName("q")] int Quantity);
}
