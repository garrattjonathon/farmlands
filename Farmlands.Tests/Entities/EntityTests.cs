using Farmlands.Domain.Catalog;
using Farmlands.Domain.Lists;
using Farmlands.Domain.ValueObjects;

namespace Farmlands.Tests.Entities;

public class ProductTests
{
    private static Product Make(int onHand = 10, int reorder = 5, ProductStatus status = ProductStatus.Active, string name = "Post", IEnumerable<Tag>? tags = null) =>
        Product.Create(
            ProductId.Create(1),
            Sku.Create("FEN-1001"),
            name,
            CategoryId.Create("fencing"),
            "A post",
            UnitOfMeasure.Each,
            new Price(Money.FromDecimal(14.9m), true),
            StockLevel.Create(onHand, reorder),
            status,
            ProductAttributes.Empty,
            tags ?? [Tag.Create("fencing")]);

    [Fact]
    public void StockStatus_is_derived_from_stock_and_status()
    {
        Assert.Equal(StockStatus.InStock, Make(10, 5).StockStatus);
        Assert.Equal(StockStatus.LowStock, Make(5, 5).StockStatus);
        Assert.Equal(StockStatus.OutOfStock, Make(0, 5).StockStatus);
        Assert.Equal(StockStatus.Discontinued, Make(0, 0, ProductStatus.Discontinued).StockStatus);
    }

    [Fact]
    public void IsAvailableToOrder_needs_an_active_product_with_stock()
    {
        Assert.True(Make(1, 5).IsAvailableToOrder);
        Assert.False(Make(0, 5).IsAvailableToOrder);
        Assert.False(Make(20, 5, ProductStatus.Discontinued).IsAvailableToOrder);
    }

    [Fact]
    public void Duplicate_tags_are_collapsed() =>
        Assert.Single(Make(tags: [Tag.Create("sheep"), Tag.Create("SHEEP")]).Tags);

    [Fact]
    public void Blank_or_overlong_name_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => Make(name: " "));
        Assert.ThrowsAny<ArgumentException>(() => Make(name: new string('x', Product.MaxNameLength + 1)));
    }
}

public class SavedListTests
{
    private static readonly DateTimeOffset Utc = new(2026, 11, 2, 21, 15, 0, TimeSpan.Zero);

    private static SavedList Make(IEnumerable<SavedListItem>? items = null, string name = "Back paddock fence", DateTimeOffset? created = null) =>
        SavedList.Create(
            ListId.New(),
            CustomerId.Create("CUST-1001"),
            StoreId.Create("STR-01"),
            name,
            created ?? Utc,
            items ?? [new SavedListItem(ProductId.Create(1), Quantity.Create(60))]);

    [Fact]
    public void Create_keeps_items_and_trims_name()
    {
        var list = Make(name: "  Back paddock fence ");
        Assert.Equal("Back paddock fence", list.Name);
        Assert.Single(list.Items);
    }

    [Fact]
    public void Empty_lists_are_rejected() => Assert.ThrowsAny<ArgumentException>(() => Make(items: []));

    [Fact]
    public void Duplicate_products_are_rejected() =>
        Assert.ThrowsAny<ArgumentException>(() => Make(items:
        [
            new SavedListItem(ProductId.Create(1), Quantity.Create(1)),
            new SavedListItem(ProductId.Create(1), Quantity.Create(2)),
        ]));

    [Fact]
    public void Blank_name_is_rejected() => Assert.ThrowsAny<ArgumentException>(() => Make(name: " "));

    [Fact]
    public void Non_utc_creation_time_is_rejected() =>
        Assert.ThrowsAny<ArgumentException>(() => Make(created: new DateTimeOffset(2026, 11, 3, 10, 15, 0, TimeSpan.FromHours(13))));
}
