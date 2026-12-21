namespace Farmlands.Domain.Model;

public enum CartLineStatus
{
    Available,
    Short,
    OutOfStock,
    Unavailable,
}

public sealed record CartLine(
    ProductId ProductId,
    string Sku,
    string Name,
    UnitOfMeasure Unit,
    Quantity Quantity,
    Amount UnitPrice,
    bool GstInclusive,
    CartLineStatus Status,
    string? Note)
{
    public Amount LineTotal => Status == CartLineStatus.Unavailable ? Amount.Zero : UnitPrice.Multiply(Quantity);
}
