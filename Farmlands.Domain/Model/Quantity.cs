using System.Globalization;

namespace Farmlands.Domain.Model;

public sealed record Quantity
{
    private Quantity(int value) => Value = value;

    public int Value { get; }

    public static Quantity Create(int value) =>
        value > 0 ? new Quantity(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "A quantity must be at least 1.");

    public Quantity Add(Quantity other) => new(checked(Value + other.Value));

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
