namespace Farmlands.Domain.Model;

public enum UnitOfMeasure
{
    Each,
    Roll,
    Coil,
    Box,
    Pack,
    Set,
    Bag,
    Bale,
    Bucket,
    Pair,
}

public static class UnitOfMeasures
{
    public static UnitOfMeasure Parse(string? text)
    {
        var trimmed = Guard.NotBlank(text, nameof(text));

        // Enum.TryParse also accepts numeric strings such as "1", which must not become a unit.
        if (!trimmed.All(char.IsLetter) || !Enum.TryParse<UnitOfMeasure>(trimmed, ignoreCase: true, out var unit))
        {
            throw new ArgumentException($"'{trimmed}' is not a known unit of measure.", nameof(text));
        }

        return unit;
    }
}
