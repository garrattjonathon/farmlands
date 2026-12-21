using Farmlands.Domain.Model;

namespace Farmlands.Tests.Carts;

public class CartTests
{
    private static readonly ProductId Post = ProductId.Create(1001);
    private static readonly ProductId Wire = ProductId.Create(1005);

    [Fact]
    public void A_new_cart_is_empty()
    {
        var cart = new Cart();

        Assert.True(cart.IsEmpty);
        Assert.Empty(cart.Items);
    }

    [Fact]
    public void Adding_the_same_product_again_adds_to_its_quantity()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(10));
        cart.Add(Wire, Quantity.Create(1));
        cart.Add(Post, Quantity.Create(5));

        Assert.Equal(
            [new SavedListItem(Post, Quantity.Create(15)), new SavedListItem(Wire, Quantity.Create(1))],
            cart.Items);
    }

    [Fact]
    public void A_line_cannot_go_over_the_quantity_limit()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(Cart.MaxQuantityPerLine));

        Assert.Throws<InvalidOperationException>(() => cart.Add(Post, Quantity.Create(1)));
        Assert.Equal(Cart.MaxQuantityPerLine, cart.Items.Single().Quantity.Value);
        Assert.Throws<InvalidOperationException>(() => cart.SetQuantity(Wire, Quantity.Create(Cart.MaxQuantityPerLine + 1)));
    }

    [Fact]
    public void The_cart_cannot_have_more_lines_than_the_limit()
    {
        var cart = new Cart();
        for (var id = 1; id <= Cart.MaxLines; id++)
        {
            cart.Add(ProductId.Create(id), Quantity.Create(1));
        }

        Assert.Throws<InvalidOperationException>(() => cart.Add(ProductId.Create(9999), Quantity.Create(1)));

        // An existing line can still grow.
        cart.Add(ProductId.Create(1), Quantity.Create(1));
        Assert.Equal(2, cart.Items[0].Quantity.Value);
    }

    [Fact]
    public void SetQuantity_replaces_the_quantity_and_adds_a_missing_line()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(10));

        cart.SetQuantity(Post, Quantity.Create(3));
        cart.SetQuantity(Wire, Quantity.Create(2));

        Assert.Equal(
            [new SavedListItem(Post, Quantity.Create(3)), new SavedListItem(Wire, Quantity.Create(2))],
            cart.Items);
    }

    [Fact]
    public void Remove_takes_out_a_line_and_says_whether_it_was_there()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(1));

        Assert.True(cart.Remove(Post));
        Assert.False(cart.Remove(Post));
        Assert.True(cart.IsEmpty);
    }

    [Fact]
    public void Clear_empties_the_cart()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(1));
        cart.Add(Wire, Quantity.Create(1));

        cart.Clear();

        Assert.True(cart.IsEmpty);
    }

    [Fact]
    public void Round_trips_through_json_in_order()
    {
        var cart = new Cart();
        cart.Add(Wire, Quantity.Create(4));
        cart.Add(Post, Quantity.Create(57));

        var copy = Cart.FromJson(cart.ToJson());

        Assert.Equal(cart.Items, copy.Items);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("[1,2,3]")]
    [InlineData("[{\"p\":\"x\",\"q\":1}]")]
    public void Unreadable_json_gives_an_empty_cart(string? json) => Assert.True(Cart.FromJson(json).IsEmpty);

    [Fact]
    public void Json_keeps_the_good_lines_and_drops_the_bad_ones()
    {
        var cart = Cart.FromJson("""
            [{"p":1001,"q":2},{"p":0,"q":1},{"p":1005,"q":-3},{"p":1006,"q":100000},{"p":1001,"q":3},{"p":1007,"q":1}]
            """);

        Assert.Equal(
            [new SavedListItem(Post, Quantity.Create(5)), new SavedListItem(ProductId.Create(1007), Quantity.Create(1))],
            cart.Items);
    }

    [Fact]
    public void Items_cannot_be_changed_from_outside()
    {
        var cart = new Cart();
        cart.Add(Post, Quantity.Create(1));

        Assert.False(cart.Items is List<SavedListItem>);
    }
}
