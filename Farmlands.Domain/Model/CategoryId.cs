using System.Text.RegularExpressions;

namespace Farmlands.Domain.Model;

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
