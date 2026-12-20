using System.Globalization;

namespace Farmlands.Domain.ValueObjects;

/// <summary>A non-negative NZD amount held as whole cents, so arithmetic never drifts.</summary>
public sealed record Money
{
    public const string CurrencyCode = "NZD";

    private Money(long cents) => Cents = cents;

    public long Cents { get; }

    public static Money Zero { get; } = new(0);

    public static Money FromCents(long cents) =>
        cents >= 0 ? new Money(cents) : throw new ArgumentOutOfRangeException(nameof(cents), cents, "Money must not be negative.");

    public static Money FromDecimal(decimal amount)
    {
        var cents = amount * 100m;
        if (cents != decimal.Truncate(cents))
        {
            throw new ArgumentException($"{amount} has sub-cent precision.", nameof(amount));
        }

        return FromCents((long)cents);
    }

    public decimal ToDecimal() => Cents / 100m;

    public Money Add(Money other) => new(checked(Cents + other.Cents));

    public Money Multiply(Quantity quantity) => new(checked(Cents * quantity.Value));

    public override string ToString() => $"{CurrencyCode} {ToDecimal().ToString("0.00", CultureInfo.InvariantCulture)}";
}

public sealed record Price(Money Amount, bool GstInclusive)
{
    // EF Core cannot bind a constructor parameter to a nested complex property, so it needs this one.
    private Price()
        : this(Money.Zero, false)
    {
    }
}

public sealed record Quantity
{
    private Quantity(int value) => Value = value;

    public int Value { get; }

    public static Quantity Create(int value) =>
        value > 0 ? new Quantity(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "A quantity must be at least 1.");

    public Quantity Add(Quantity other) => new(checked(Value + other.Value));

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
