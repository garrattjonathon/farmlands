namespace Farmlands.Domain.Model;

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
