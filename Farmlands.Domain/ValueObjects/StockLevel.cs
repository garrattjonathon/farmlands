namespace Farmlands.Domain.ValueObjects;

public enum ProductStatus
{
    Active,
    Discontinued,
}

public enum StockStatus
{
    InStock,
    LowStock,
    OutOfStock,
    Discontinued,
}

public enum UnitOfMeasure
{
    Each,
    Roll,
    Coil,
    Box,
    Pack,
    Set,
    Bag,
    Bale,
    Bucket,
    Pair,
}

public static class UnitOfMeasures
{
    public static UnitOfMeasure Parse(string? text)
    {
        var trimmed = Guard.NotBlank(text, nameof(text));

        // Enum.TryParse also accepts numeric strings such as "1", which must not become a unit.
        if (!trimmed.All(char.IsLetter) || !Enum.TryParse<UnitOfMeasure>(trimmed, ignoreCase: true, out var unit))
        {
            throw new ArgumentException($"'{trimmed}' is not a known unit of measure.", nameof(text));
        }

        return unit;
    }
}

public sealed record StockLevel
{
    private StockLevel(int onHand, int reorderLevel)
    {
        OnHand = onHand;
        ReorderLevel = reorderLevel;
    }

    public int OnHand { get; }

    public int ReorderLevel { get; }

    public static StockLevel Create(int onHand, int reorderLevel)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(onHand);
        ArgumentOutOfRangeException.ThrowIfNegative(reorderLevel);
        return new StockLevel(onHand, reorderLevel);
    }

    /// <summary>Discontinued wins, then nothing on hand, then at or below the reorder level.</summary>
    public StockStatus GetStatus(ProductStatus productStatus)
    {
        if (productStatus == ProductStatus.Discontinued)
        {
            return StockStatus.Discontinued;
        }

        if (OnHand == 0)
        {
            return StockStatus.OutOfStock;
        }

        return OnHand <= ReorderLevel ? StockStatus.LowStock : StockStatus.InStock;
    }
}
