using System.Text.RegularExpressions;

namespace Farmlands.Domain.ValueObjects;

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

public sealed record CategoryId
{
    private static readonly Regex Pattern = new(@"^[a-z0-9]+(-[a-z0-9]+)*\z", RegexOptions.CultureInvariant);

    private CategoryId(string value) => Value = value;

    public string Value { get; }

    public static CategoryId Create(string? value)
    {
        var normalised = Guard.NotBlank(value, nameof(value)).ToLowerInvariant();
        return new CategoryId(Guard.Matches(normalised, Pattern, "a lower-case slug like animal-health", nameof(value)));
    }

    public override string ToString() => Value;
}

public sealed record StoreId
{
    private static readonly Regex Pattern = new(@"^STR-[0-9]{2}\z", RegexOptions.CultureInvariant);

    private StoreId(string value) => Value = value;

    public string Value { get; }

    public static StoreId Create(string? value)
    {
        var normalised = Guard.NotBlank(value, nameof(value)).ToUpperInvariant();
        return new StoreId(Guard.Matches(normalised, Pattern, "a code like STR-01", nameof(value)));
    }

    public override string ToString() => Value;
}

public sealed record CustomerId
{
    private static readonly Regex Pattern = new(@"^CUST-[0-9]{4}\z", RegexOptions.CultureInvariant);

    private CustomerId(string value) => Value = value;

    public string Value { get; }

    public static CustomerId Create(string? value)
    {
        var normalised = Guard.NotBlank(value, nameof(value)).ToUpperInvariant();
        return new CustomerId(Guard.Matches(normalised, Pattern, "a code like CUST-1001", nameof(value)));
    }

    public override string ToString() => Value;
}

public sealed record Tag
{
    public const int MaxLength = 50;

    private Tag(string value) => Value = value;

    public string Value { get; }

    public static Tag Create(string? value)
    {
        var normalised = Guard.NotBlank(value, nameof(value)).ToLowerInvariant();
        if (normalised.Length > MaxLength)
        {
            throw new ArgumentException($"A tag can be at most {MaxLength} characters.", nameof(value));
        }

        return new Tag(normalised);
    }

    public override string ToString() => Value;
}

public sealed record ProductId
{
    private ProductId(int value) => Value = value;

    public int Value { get; }

    public static ProductId Create(int value) =>
        value > 0 ? new ProductId(value) : throw new ArgumentOutOfRangeException(nameof(value), value, "A product id must be positive.");

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed record ListId
{
    private ListId(Guid value) => Value = value;

    public Guid Value { get; }

    public static ListId New() => new(Guid.NewGuid());

    public static ListId Create(Guid value) =>
        value != Guid.Empty ? new ListId(value) : throw new ArgumentException("A list id must not be an empty GUID.", nameof(value));

    public override string ToString() => Value.ToString();
}
