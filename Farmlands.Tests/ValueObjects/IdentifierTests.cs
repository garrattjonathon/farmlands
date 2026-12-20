using Farmlands.Domain.ValueObjects;

namespace Farmlands.Tests.ValueObjects;

public class SkuTests
{
    [Theory]
    [InlineData("FEN-1001")]
    [InlineData("AH-2001")]
    public void Create_accepts_valid_codes(string value) => Assert.Equal(value, Sku.Create(value).Value);

    [Fact]
    public void Create_trims_and_upper_cases()
    {
        Assert.Equal("FEN-1001", Sku.Create("  fen-1001 ").Value);
        Assert.Equal(Sku.Create("fen-1001"), Sku.Create("FEN-1001"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("FEN1001")]
    [InlineData("FEN-100")]
    [InlineData("FEN-10011")]
    [InlineData("FENC-1001")]
    [InlineData("1-1234")]
    public void Create_rejects_invalid_codes(string? value) =>
        Assert.ThrowsAny<ArgumentException>(() => Sku.Create(value!));
}

public class CategoryIdTests
{
    [Fact]
    public void Create_normalises_to_lower_case() => Assert.Equal("animal-health", CategoryId.Create(" Animal-Health ").Value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("animal health")]
    [InlineData("-fencing")]
    [InlineData("fencing-")]
    [InlineData("fenc_ing")]
    public void Create_rejects_invalid_slugs(string? value) =>
        Assert.ThrowsAny<ArgumentException>(() => CategoryId.Create(value!));
}

public class StoreIdTests
{
    [Fact]
    public void Create_accepts_and_upper_cases() => Assert.Equal("STR-01", StoreId.Create("str-01").Value);

    [Theory]
    [InlineData(null)]
    [InlineData("STR-1")]
    [InlineData("STR-001")]
    [InlineData("STORE-01")]
    public void Create_rejects_invalid_codes(string? value) =>
        Assert.ThrowsAny<ArgumentException>(() => StoreId.Create(value!));
}

public class CustomerIdTests
{
    [Fact]
    public void Create_accepts_valid_code() => Assert.Equal("CUST-1001", CustomerId.Create("CUST-1001").Value);

    [Theory]
    [InlineData(null)]
    [InlineData("CUST-100")]
    [InlineData("CUS-1001")]
    [InlineData("1001")]
    public void Create_rejects_invalid_codes(string? value) =>
        Assert.ThrowsAny<ArgumentException>(() => CustomerId.Create(value!));
}

public class TagTests
{
    [Fact]
    public void Create_trims_and_lower_cases() => Assert.Equal("sheep", Tag.Create(" Sheep ").Value);

    [Fact]
    public void Create_rejects_blank_and_overlong()
    {
        Assert.ThrowsAny<ArgumentException>(() => Tag.Create("  "));
        Assert.ThrowsAny<ArgumentException>(() => Tag.Create(null!));
        Assert.ThrowsAny<ArgumentException>(() => Tag.Create(new string('a', 51)));
    }
}

public class ProductIdTests
{
    [Fact]
    public void Create_accepts_positive() => Assert.Equal(52, ProductId.Create(52).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_rejects_non_positive(int value) =>
        Assert.ThrowsAny<ArgumentException>(() => ProductId.Create(value));
}

public class ListIdTests
{
    [Fact]
    public void New_generates_non_empty_unique_ids() => Assert.NotEqual(ListId.New(), ListId.New());

    [Fact]
    public void Create_rejects_empty_guid() => Assert.ThrowsAny<ArgumentException>(() => ListId.Create(Guid.Empty));

    [Fact]
    public void Create_keeps_the_guid()
    {
        var guid = Guid.NewGuid();
        Assert.Equal(guid, ListId.Create(guid).Value);
    }
}
