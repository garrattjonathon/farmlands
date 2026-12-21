using Farmlands.Domain.Model;

namespace Farmlands.Tests.Entities;

public class ProductTests
{
    private static Product Make(int onHand = 10, int reorder = 5, ProductStatus status = ProductStatus.Active, string name = "Post", IEnumerable<Tag>? tags = null, bool gstInclusive = true) =>
        Product.Create(
            ProductId.Create(1),
            Sku.Create("FEN-1001"),
            name,
            CategoryId.Create("fencing"),
            "A post",
            UnitOfMeasure.Each,
            Amount.FromDecimal(14.9m),
            gstInclusive,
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
    public void Holds_price_and_gst_flag()
    {
        var included = Make();
        Assert.Equal(1490, included.Price.Cents);
        Assert.True(included.GstInclusive);
        Assert.False(Make(gstInclusive: false).GstInclusive);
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
            CustomerId.Create(1),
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

    private static SavedListItem Item(int product, int quantity) => new(ProductId.Create(product), Quantity.Create(quantity));

    [Fact]
    public void Has_the_same_items_whatever_the_order_or_name()
    {
        var list = Make([Item(1, 60), Item(2, 4)], name: "Back paddock");

        Assert.True(list.HasSameItemsAs([Item(2, 4), Item(1, 60)]));
    }

    [Theory]
    [InlineData(1, 60, 2, 5)]
    [InlineData(1, 61, 2, 4)]
    [InlineData(1, 60, 3, 4)]
    public void Does_not_have_the_same_items_when_a_quantity_or_product_differs(int p1, int q1, int p2, int q2)
    {
        var list = Make([Item(1, 60), Item(2, 4)]);

        Assert.False(list.HasSameItemsAs([Item(p1, q1), Item(p2, q2)]));
    }

    [Fact]
    public void Does_not_have_the_same_items_when_one_list_has_extra_lines()
    {
        var list = Make([Item(1, 60), Item(2, 4)]);

        Assert.False(list.HasSameItemsAs([Item(1, 60)]));
        Assert.False(list.HasSameItemsAs([Item(1, 60), Item(2, 4), Item(3, 1)]));
    }

    [Fact]
    public void Non_utc_creation_time_is_rejected() =>
        Assert.ThrowsAny<ArgumentException>(() => Make(created: new DateTimeOffset(2026, 11, 3, 10, 15, 0, TimeSpan.FromHours(13))));
}

public class CustomerTests
{
    [Fact]
    public void Default_customer_is_Bob_with_id_1()
    {
        var customer = Customer.CreateDefault();
        Assert.Equal(CustomerId.Create(1), customer.Id);
        Assert.Equal(Customer.DefaultId, customer.Id);
        Assert.Equal("Bob", customer.Name);
    }

    [Fact]
    public void Create_trims_the_name() => Assert.Equal("Bob", Customer.Create(CustomerId.Create(2), "  Bob ").Name);

    [Fact]
    public void Blank_or_overlong_name_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => Customer.Create(CustomerId.Create(2), " "));
        Assert.ThrowsAny<ArgumentException>(() => Customer.Create(CustomerId.Create(2), new string('x', Customer.MaxNameLength + 1)));
    }
}
