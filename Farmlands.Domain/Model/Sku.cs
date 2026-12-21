using System.Text.RegularExpressions;

namespace Farmlands.Domain.Model;

public sealed record Sku
{
    private static readonly Regex Pattern = new(@"^[A-Z]{2,3}-[0-9]{4}\z", RegexOptions.CultureInvariant);

    private Sku(string value) => Value = value;

    public string Value { get; }

    public static Sku Create(string? value)
    {
        var normalised = Guard.NotBlank(value, nameof(value)).ToUpperInvariant();
        return new Sku(Guard.Matches(normalised, Pattern, "a code like FEN-1001", nameof(value)));
    }

    public override string ToString() => Value;
}
