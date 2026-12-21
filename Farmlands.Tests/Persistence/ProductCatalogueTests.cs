using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure.Queries;

namespace Farmlands.Tests.Persistence;

public class ProductCatalogueTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    private async Task<IReadOnlyList<CatalogueItem>> List()
    {
        await using var db = LocalDb.CreateContext(database.Name);
        return await new ProductCatalogue(db).ListAsync();
    }

    [LocalDbFact]
    public async Task Lists_every_product_including_discontinued_ones()
    {
        var items = await List();
        Assert.Equal(52, items.Count);
        Assert.Contains(items, i => i.Sku == "FEN-1016");
    }

    [LocalDbFact]
    public async Task Orders_by_category_name_then_product_name()
    {
        var items = await List();

        Assert.Equal(
            ["Animal Health", "Clothing and Footwear", "Feed and Nutrition", "Fencing", "Fertiliser", "Pest Control", "Tools and Hardware", "Water and Irrigation"],
            items.Select(i => i.Category).Distinct().ToList());

        var fencing = items.Where(i => i.Category == "Fencing").ToList();
        Assert.Equal("Barbed Wire 2.5mm 400m", fencing.First().Name);
        Assert.Equal("Strainer Post 2.4m", fencing.Last().Name);
    }

    [LocalDbFact]
    public async Task Maps_a_product_for_display()
    {
        var post = (await List()).Single(i => i.Sku == "FEN-1001");

        Assert.Equal("Galvanised Fence Post 1.8m", post.Name);
        Assert.Equal("Fencing", post.Category);
        Assert.Equal(14.90m, post.Price);
        Assert.True(post.GstInclusive);
        Assert.Equal(UnitOfMeasure.Each, post.Unit);
        Assert.Equal(StockStatus.InStock, post.Stock);
        Assert.Equal(["cattle", "fencing", "posts", "sheep"], post.Tags);
    }

    [LocalDbFact]
    public async Task Stock_status_counts_match_the_source_data()
    {
        var counts = (await List()).GroupBy(i => i.Stock).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(42, counts[StockStatus.InStock]);
        Assert.Equal(5, counts[StockStatus.LowStock]);
        Assert.Equal(4, counts[StockStatus.OutOfStock]);
        Assert.Equal(1, counts[StockStatus.Discontinued]);
    }

    [LocalDbFact]
    public async Task Reports_each_stock_status()
    {
        var items = await List();

        Assert.Equal(StockStatus.OutOfStock, items.Single(i => i.Sku == "FEN-1006").Stock);
        Assert.Equal(StockStatus.LowStock, items.Single(i => i.Sku == "FEN-1008").Stock);
        Assert.Equal(StockStatus.Discontinued, items.Single(i => i.Sku == "FEN-1016").Stock);
    }
}
