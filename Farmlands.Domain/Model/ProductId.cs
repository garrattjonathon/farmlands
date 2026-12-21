namespace Farmlands.Domain.Model;

public sealed record ProductId
{
    private ProductId(int value) => Value = value;

    public int Value { get; }

    public static ProductId Create(int value) =>
        value > 0 ? new ProductId(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "A product id must be positive.");

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
