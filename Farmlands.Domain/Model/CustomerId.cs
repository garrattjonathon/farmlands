namespace Farmlands.Domain.Model;

public sealed record CustomerId
{
    private CustomerId(int value) => Value = value;

    public int Value { get; }

    public static CustomerId Create(int value) =>
        value > 0 ? new CustomerId(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "A customer id must be positive.");

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
