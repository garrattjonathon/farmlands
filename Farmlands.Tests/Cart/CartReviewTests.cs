using Farmlands.Domain.Model;
using Farmlands.Tests.Assistant;

namespace Farmlands.Tests.Carts;

public class CartReviewTests
{
    private static ProductId IdOf(string sku) => ProductId.Create(int.Parse(sku[^4..]));

    private static Cart CartOf(params (string Sku, int Quantity)[] lines)
    {
        var cart = new Cart();
        foreach (var (sku, quantity) in lines)
        {
            cart.Add(IdOf(sku), Quantity.Create(quantity));
        }

        return cart;
    }

    private static CartReview Review(Cart cart, IReadOnlyList<Product>? catalogue = null) =>
        CartReview.Of(cart, catalogue ?? TestCatalogue.All());

    [Fact]
    public void Prices_each_line_and_totals_the_cart()
    {
        var review = Review(CartOf(("FEN-1001", 57), ("FEN-1004", 6)));

        Assert.Equal(["FEN-1001", "FEN-1004"], review.Lines.Select(l => l.Sku));
        Assert.Equal(84_930, review.Lines[0].LineTotal.Cents);
        Assert.Equal(173_400, review.Lines[1].LineTotal.Cents);
        Assert.Equal(258_330, review.Total.Cents);
        Assert.True(review.CanSave);
        Assert.True(review.GstInclusive);
    }

    [Fact]
    public void An_empty_cart_cannot_be_saved()
    {
        var review = Review(new Cart());

        Assert.False(review.CanSave);
        Assert.Equal(0, review.Total.Cents);
    }

    [Fact]
    public void Flags_a_line_when_stock_is_short_but_still_allows_saving()
    {
        var line = Review(CartOf(("FEN-1008", 20))).Lines.Single();

        Assert.Equal(CartLineStatus.Short, line.Status);
        Assert.Equal("Only 8 in stock, you need 20.", line.Note);
        Assert.True(Review(CartOf(("FEN-1008", 20))).CanSave);
    }

    [Fact]
    public void Flags_a_line_that_is_out_of_stock_but_still_allows_saving()
    {
        var review = Review(CartOf(("FEN-1006", 1)));

        Assert.Equal(CartLineStatus.OutOfStock, review.Lines.Single().Status);
        Assert.Equal("Out of stock.", review.Lines.Single().Note);
        Assert.True(review.CanSave);
    }

    [Fact]
    public void A_discontinued_product_blocks_saving_and_names_its_replacement()
    {
        var review = Review(CartOf(("FEN-1016", 4), ("FEN-1001", 1)));
        var old = review.Lines[0];

        Assert.Equal(CartLineStatus.Unavailable, old.Status);
        Assert.Equal("No longer sold. Replaced by FEN-1001.", old.Note);
        Assert.False(review.CanSave);
    }

    [Fact]
    public void A_product_missing_from_the_catalogue_blocks_saving()
    {
        var review = Review(CartOf(("FEN-1001", 1), ("FEN-9999", 1)));

        Assert.Equal(CartLineStatus.Unavailable, review.Lines[1].Status);
        Assert.False(review.CanSave);
    }

    [Fact]
    public void Unavailable_lines_are_left_out_of_the_total()
    {
        var review = Review(CartOf(("FEN-1016", 4), ("FEN-1001", 2)));

        Assert.Equal(2 * 1490, review.Total.Cents);
    }

    [Fact]
    public void Says_so_when_prices_mix_gst_inclusive_and_exclusive()
    {
        var review = Review(CartOf(("FEN-1001", 1), ("FEN-1014", 1)), TestCatalogue.All(gstExclusive: ["FEN-1014"]));

        Assert.Null(review.GstInclusive);
    }
}
