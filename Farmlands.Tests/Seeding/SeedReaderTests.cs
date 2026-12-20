using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure.Seeding;

namespace Farmlands.Tests.Seeding;

public class SeedReaderRealFileTests
{
    private static readonly SeedCatalog Catalog = SeedReader.ReadFile(Path.Combine(AppContext.BaseDirectory, "product-assistant-seed.json"));

    [Fact]
    public void Loads_every_record()
    {
        Assert.Equal(8, Catalog.Categories.Count);
        Assert.Equal(52, Catalog.Products.Count);
        Assert.Equal(2, Catalog.SavedLists.Count);
    }

    [Fact]
    public void Maps_a_product_fully()
    {
        var post = Catalog.Products.Single(p => p.Sku == Sku.Create("FEN-1001"));

        Assert.Equal(1490, post.Price.Amount.Cents);
        Assert.True(post.Price.GstInclusive);
        Assert.Equal(UnitOfMeasure.Each, post.Unit);
        Assert.Equal(820, post.Stock.OnHand);
        Assert.Equal(1.8m, post.Attributes.LengthM);
        Assert.Contains(Tag.Create("sheep"), post.Tags);
    }

    [Fact]
    public void Flags_the_awkward_products()
    {
        var barbed = Catalog.Products.Single(p => p.Sku == Sku.Create("FEN-1006"));
        Assert.Equal(StockStatus.OutOfStock, barbed.StockStatus);
        Assert.False(barbed.IsAvailableToOrder);

        var old = Catalog.Products.Single(p => p.Sku == Sku.Create("FEN-1016"));
        Assert.Equal(StockStatus.Discontinued, old.StockStatus);
        Assert.Equal(Sku.Create("FEN-1001"), old.Attributes.ReplacedBy);

        var nettingStatus = Catalog.Products.Single(p => p.Sku == Sku.Create("FEN-1042".Replace("1042", "1004")));
        Assert.Equal(100m, nettingStatus.Attributes.LengthM);
        Assert.Equal(90m, nettingStatus.Attributes.HeightCm);
    }

    [Fact]
    public void Resolves_saved_list_skus_to_product_ids()
    {
        var list = Catalog.SavedLists.Single(l => l.CustomerId == CustomerId.Create("CUST-1001"));
        var postId = Catalog.Products.Single(p => p.Sku == Sku.Create("FEN-1001")).Id;

        Assert.Equal(4, list.Items.Count);
        Assert.Equal(60, list.Items.Single(i => i.ProductId == postId).Quantity.Value);
        Assert.Equal(StoreId.Create("STR-01"), list.StoreId);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 21, 15, 0, TimeSpan.Zero), list.CreatedUtc);
    }
}

public class SeedReaderValidationTests
{
    private const string Product = """{"id":1,"sku":"FEN-1001","name":"Post","categoryId":"fencing","description":"d","unit":"each","priceNzd":14.9,"gstInclusive":true,"stockOnHand":820,"reorderLevel":200,"stockStatus":"in-stock","status":"active","tags":["fencing"],"attributes":{"lengthM":1.8}}""";

    private static string Seed(string products = Product, string lists = "[]") =>
        $$"""{"categories":[{"id":"fencing","name":"Fencing"}],"products":[{{products}}],"savedLists":{{lists}}}""";

    private static string One(string products = Product, string lists = "[]") =>
        Assert.Throws<SeedValidationException>(() => SeedReader.Parse(Seed(products, lists))).Message;

    [Fact]
    public void A_minimal_valid_seed_parses() => Assert.Single(SeedReader.Parse(Seed()).Products);

    [Fact]
    public void Malformed_json_is_reported() =>
        Assert.Contains("not valid JSON", Assert.Throws<SeedValidationException>(() => SeedReader.Parse("{ nope")).Message);

    [Fact]
    public void Duplicate_sku_is_reported() =>
        Assert.Contains("duplicate SKU", One(Product + "," + Product.Replace("\"id\":1", "\"id\":2")));

    [Fact]
    public void Unknown_category_is_reported() =>
        Assert.Contains("unknown category 'pest'", One(Product.Replace("fencing\",\"description", "pest\",\"description")));

    [Fact]
    public void Unknown_unit_is_reported() =>
        Assert.Contains("furlong", One(Product.Replace("\"each\"", "\"furlong\"")));

    [Fact]
    public void Sub_cent_price_is_reported() =>
        Assert.Contains("sub-cent", One(Product.Replace("14.9", "14.905")));

    [Fact]
    public void Missing_required_field_is_reported() =>
        Assert.Contains("'priceNzd' is required", One(Product.Replace("\"priceNzd\":14.9,", string.Empty)));

    [Fact]
    public void Stock_status_that_disagrees_with_stock_is_reported() =>
        Assert.Contains("disagrees", One(Product.Replace("in-stock", "out-of-stock")));

    [Fact]
    public void Mistyped_attribute_is_reported() =>
        Assert.Contains("lengthM", One(Product.Replace("\"lengthM\":1.8", "\"lengthM\":\"long\"")));

    [Fact]
    public void Dangling_replacement_sku_is_reported() =>
        Assert.Contains("unknown SKU 'FEN-9999'", One(Product.Replace("\"lengthM\":1.8", "\"replacedBy\":\"FEN-9999\"")));

    [Fact]
    public void Saved_list_with_unknown_sku_is_reported() =>
        Assert.Contains("unknown SKU 'FEN-2000'", One(lists: """[{"id":"a3f1c2e4-0001-4b7a-9c11-000000000001","customerId":"CUST-1001","storeId":"STR-01","name":"L","createdUtc":"2026-11-02T21:15:00Z","items":[{"sku":"FEN-2000","qty":1}]}]"""));

    [Fact]
    public void Saved_list_with_zero_quantity_is_reported() =>
        Assert.Contains("quantity", One(lists: """[{"id":"a3f1c2e4-0001-4b7a-9c11-000000000001","customerId":"CUST-1001","storeId":"STR-01","name":"L","createdUtc":"2026-11-02T21:15:00Z","items":[{"sku":"FEN-1001","qty":0}]}]"""));

    [Fact]
    public void All_problems_are_reported_together()
    {
        var bad = Product.Replace("\"each\"", "\"furlong\"");
        var message = One(bad + "," + bad.Replace("\"id\":1", "\"id\":2").Replace("FEN-1001", "FEN-1002").Replace("14.9", "14.905"));
        Assert.Contains("2 problem(s)", message);
    }
}
