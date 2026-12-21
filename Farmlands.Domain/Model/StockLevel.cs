namespace Farmlands.Domain.Model;

public enum StockStatus
{
    InStock,
    LowStock,
    OutOfStock,
    Discontinued,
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
