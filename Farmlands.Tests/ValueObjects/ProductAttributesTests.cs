using Farmlands.Domain.ValueObjects;

namespace Farmlands.Tests.ValueObjects;

public class ProductAttributesTests
{
    [Fact]
    public void Exposes_typed_numeric_attributes()
    {
        var attrs = ProductAttributes.FromJson("""{"lengthM":100,"heightCm":90,"packSize":10,"approxLengthM":650,"maxFenceKm":8.5,"widthM":3.6}""");

        Assert.Equal(100m, attrs.LengthM);
        Assert.Equal(90m, attrs.HeightCm);
        Assert.Equal(10, attrs.PackSize);
        Assert.Equal(650m, attrs.ApproxLengthM);
        Assert.Equal(8.5m, attrs.MaxFenceKm);
        Assert.Equal(3.6m, attrs.WidthM);
    }

    [Fact]
    public void Missing_attributes_are_null()
    {
        var attrs = ProductAttributes.FromJson("{}");
        Assert.Null(attrs.LengthM);
        Assert.Null(attrs.PackSize);
        Assert.Empty(attrs.Species);
        Assert.Null(attrs.ReplacedBy);
    }

    [Fact]
    public void Reads_species_and_replacement_sku()
    {
        var attrs = ProductAttributes.FromJson("""{"species":["sheep","cattle"],"replacedBy":"FEN-1001"}""");
        Assert.Equal(["sheep", "cattle"], attrs.Species);
        Assert.Equal(Sku.Create("FEN-1001"), attrs.ReplacedBy);
    }

    [Theory]
    [InlineData("""{"lengthM":"long"}""")]
    [InlineData("""{"packSize":2.5}""")]
    [InlineData("""{"species":"sheep"}""")]
    [InlineData("""{"species":[1]}""")]
    [InlineData("""{"replacedBy":"not-a-sku"}""")]
    [InlineData("""{"requiresColdChain":"yes"}""")]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("")]
    public void FromJson_rejects_malformed_or_mistyped_attributes(string json) =>
        Assert.ThrowsAny<ArgumentException>(() => ProductAttributes.FromJson(json));

    [Fact]
    public void Unknown_keys_are_kept_but_not_validated()
    {
        var attrs = ProductAttributes.FromJson("""{"colour":"Blue","somethingNew":42}""");
        Assert.Contains("somethingNew", attrs.ToJson());
    }

    [Fact]
    public void Equal_json_gives_equal_attributes() =>
        Assert.Equal(ProductAttributes.FromJson("""{"lengthM":1.8}"""), ProductAttributes.FromJson("""{"lengthM":1.8}"""));
}
