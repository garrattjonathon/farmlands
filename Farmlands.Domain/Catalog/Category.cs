using Farmlands.Domain.ValueObjects;

namespace Farmlands.Domain.Catalog;

public sealed class Category
{
    public const int MaxNameLength = 100;

    private Category()
    {
    }

    public CategoryId Id { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public static Category Create(CategoryId id, string name)
    {
        var trimmed = Guard.NotBlank(name, nameof(name));
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"A category name can be at most {MaxNameLength} characters.", nameof(name));
        }

        return new Category { Id = id, Name = trimmed };
    }
}
