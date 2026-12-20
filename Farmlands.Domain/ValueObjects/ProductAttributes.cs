using System.Text.Json;

namespace Farmlands.Domain.ValueObjects;

/// <summary>
/// The free-form attribute bag on a product. Keys the calculations rely on are type-checked on
/// creation, so the typed accessors cannot fail later; unknown keys are kept untouched.
/// </summary>
public sealed record ProductAttributes
{
    private static readonly HashSet<string> NumberKeys = new(StringComparer.Ordinal)
    {
        "lengthM", "heightCm", "diameterMm", "gaugeMm", "weightKg", "approxLengthM", "lengthMm", "outputJ",
        "maxFenceKm", "packSize", "widthM", "volumeL", "volumeMl", "proteinPct", "approxWeightKg",
        "nitrogenPct", "capacityL", "sizeMm", "barInches",
    };

    private static readonly HashSet<string> BooleanKeys = new(StringComparer.Ordinal) { "requiresColdChain", "freightQuoted" };

    private static readonly HashSet<string> StringKeys = new(StringComparer.Ordinal) { "colour", "size" };

    private ProductAttributes(string json) => Json = json;

    public static ProductAttributes Empty { get; } = new("{}");

    private string Json { get; }

    public decimal? LengthM => GetNumber("lengthM");

    public decimal? HeightCm => GetNumber("heightCm");

    public decimal? ApproxLengthM => GetNumber("approxLengthM");

    public decimal? MaxFenceKm => GetNumber("maxFenceKm");

    public decimal? WidthM => GetNumber("widthM");

    public int? PackSize => GetNumber("packSize") is { } size ? (int)size : null;

    public IReadOnlyList<string> Species
    {
        get
        {
            using var document = JsonDocument.Parse(Json);
            return document.RootElement.TryGetProperty("species", out var species)
                ? species.EnumerateArray().Select(item => item.GetString()!).ToList()
                : [];
        }
    }

    public Sku? ReplacedBy
    {
        get
        {
            using var document = JsonDocument.Parse(Json);
            return document.RootElement.TryGetProperty("replacedBy", out var sku) ? Sku.Create(sku.GetString()) : null;
        }
    }

    public static ProductAttributes FromJson(string? json)
    {
        var text = Guard.NotBlank(json, nameof(json));

        try
        {
            using var document = JsonDocument.Parse(text);
            Validate(document.RootElement);
            return new ProductAttributes(document.RootElement.GetRawText());
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("Attributes must be a valid JSON object.", nameof(json), exception);
        }
    }

    public string ToJson() => Json;

    private decimal? GetNumber(string key)
    {
        using var document = JsonDocument.Parse(Json);
        return document.RootElement.TryGetProperty(key, out var value) ? value.GetDecimal() : null;
    }

    private static void Validate(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Attributes must be a JSON object.", nameof(root));
        }

        foreach (var property in root.EnumerateObject())
        {
            var name = property.Name;
            var value = property.Value;

            if (NumberKeys.Contains(name))
            {
                Require(value.ValueKind == JsonValueKind.Number, name, "a number");
                Require(name != "packSize" || value.TryGetInt32(out _), name, "a whole number");
            }
            else if (BooleanKeys.Contains(name))
            {
                Require(value.ValueKind is JsonValueKind.True or JsonValueKind.False, name, "true or false");
            }
            else if (StringKeys.Contains(name))
            {
                Require(value.ValueKind == JsonValueKind.String, name, "text");
            }
            else if (name == "species")
            {
                Require(value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(i => i.ValueKind == JsonValueKind.String), name, "a list of text");
            }
            else if (name == "replacedBy")
            {
                Require(value.ValueKind == JsonValueKind.String, name, "a SKU");
                Sku.Create(value.GetString());
            }
        }
    }

    private static void Require(bool condition, string name, string expected)
    {
        if (!condition)
        {
            throw new ArgumentException($"Attribute '{name}' must be {expected}.");
        }
    }
}
