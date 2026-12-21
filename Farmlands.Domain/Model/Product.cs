namespace Farmlands.Domain.Model;

public sealed class Product
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 1000;

    private readonly List<Tag> _tags = [];

    private Product()
    {
    }

    public ProductId Id { get; private set; } = null!;

    public Sku Sku { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public CategoryId CategoryId { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public UnitOfMeasure Unit { get; private set; }

    public Amount Price { get; private set; } = null!;

    public bool GstInclusive { get; private set; }

    public StockLevel Stock { get; private set; } = null!;

    public ProductStatus Status { get; private set; }

    public ProductAttributes Attributes { get; private set; } = null!;

    public IReadOnlyCollection<Tag> Tags => _tags;

    public StockStatus StockStatus => Stock.GetStatus(Status);

    public bool IsAvailableToOrder => Status == ProductStatus.Active && Stock.OnHand > 0;

    public static Product Create(
        ProductId id,
        Sku sku,
        string name,
        CategoryId categoryId,
        string? description,
        UnitOfMeasure unit,
        Amount price,
        bool gstInclusive,
        StockLevel stock,
        ProductStatus status,
        ProductAttributes attributes,
        IEnumerable<Tag> tags)
    {
        var trimmedName = Guard.NotBlank(name, nameof(name));
        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException($"A product name can be at most {MaxNameLength} characters.", nameof(name));
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length > MaxDescriptionLength)
        {
            throw new ArgumentException($"A description can be at most {MaxDescriptionLength} characters.", nameof(description));
        }

        var product = new Product
        {
            Id = id,
            Sku = sku,
            Name = trimmedName,
            CategoryId = categoryId,
            Description = trimmedDescription,
            Unit = unit,
            Price = price,
            GstInclusive = gstInclusive,
            Stock = stock,
            Status = status,
            Attributes = attributes,
        };
        product._tags.AddRange(tags.Distinct());
        return product;
    }
}
