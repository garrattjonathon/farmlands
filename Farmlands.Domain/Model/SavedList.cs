namespace Farmlands.Domain.Model;

public sealed class SavedList
{
    public const int MaxNameLength = 200;

    private readonly List<SavedListItem> _items = [];

    private SavedList()
    {
    }

    public ListId Id { get; private set; } = null!;

    public CustomerId CustomerId { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public DateTimeOffset CreatedUtc { get; private set; }

    public IReadOnlyList<SavedListItem> Items => _items;

    /// <summary>True when both lists have the same products in the same quantities. Order and name do not matter.</summary>
    public bool HasSameItemsAs(IEnumerable<SavedListItem> items)
    {
        var other = items.ToHashSet();
        return other.Count == _items.Count && _items.All(other.Contains);
    }

    public static SavedList Create(
        ListId id,
        CustomerId customerId,
        string name,
        DateTimeOffset createdUtc,
        IEnumerable<SavedListItem> items)
    {
        var trimmedName = Guard.NotBlank(name, nameof(name));
        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException($"A list name can be at most {MaxNameLength} characters.", nameof(name));
        }

        if (createdUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The creation time must be UTC.", nameof(createdUtc));
        }

        var itemList = items.ToList();
        if (itemList.Count == 0)
        {
            throw new ArgumentException("A saved list needs at least one item.", nameof(items));
        }

        if (itemList.Select(item => item.ProductId).Distinct().Count() != itemList.Count)
        {
            throw new ArgumentException("A product can appear only once in a list.", nameof(items));
        }

        var list = new SavedList
        {
            Id = id,
            CustomerId = customerId,
            Name = trimmedName,
            CreatedUtc = createdUtc,
        };
        list._items.AddRange(itemList);
        return list;
    }
}
