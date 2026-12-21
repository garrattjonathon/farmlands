using System.Globalization;

namespace Farmlands.Domain.Model;

/// <summary>A non-negative NZD amount held as whole cents, so arithmetic never drifts.</summary>
public sealed record Amount
{
    public const string CurrencyCode = "NZD";

    private Amount(long cents) => Cents = cents;

    public long Cents { get; }

    public static Amount Zero { get; } = new(0);

    public static Amount FromCents(long cents) =>
        cents >= 0 ? new Amount(cents) : throw new ArgumentOutOfRangeException(nameof(cents), cents, "An amount must not be negative.");

    public static Amount FromDecimal(decimal amount)
    {
        var cents = amount * 100m;
        if (cents != decimal.Truncate(cents))
        {
            throw new ArgumentException($"{amount} has sub-cent precision.", nameof(amount));
        }

        return FromCents((long)cents);
    }

    public decimal ToDecimal() => Cents / 100m;

    public Amount Add(Amount other) => new(checked(Cents + other.Cents));

    public Amount Multiply(Quantity quantity) => new(checked(Cents * quantity.Value));

    public override string ToString() => $"{CurrencyCode} {ToDecimal().ToString("0.00", CultureInfo.InvariantCulture)}";
}
