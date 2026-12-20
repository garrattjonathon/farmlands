using Farmlands.Domain.ValueObjects;

namespace Farmlands.Tests.ValueObjects;

public class StockLevelTests
{
    [Theory]
    [InlineData(820, 200, ProductStatus.Active, StockStatus.InStock)]
    [InlineData(2, 1, ProductStatus.Active, StockStatus.InStock)]
    [InlineData(8, 40, ProductStatus.Active, StockStatus.LowStock)]
    [InlineData(1, 1, ProductStatus.Active, StockStatus.LowStock)]
    [InlineData(0, 15, ProductStatus.Active, StockStatus.OutOfStock)]
    [InlineData(0, 0, ProductStatus.Active, StockStatus.OutOfStock)]
    [InlineData(0, 0, ProductStatus.Discontinued, StockStatus.Discontinued)]
    [InlineData(50, 10, ProductStatus.Discontinued, StockStatus.Discontinued)]
    public void GetStatus_applies_the_seed_rule(int onHand, int reorder, ProductStatus status, StockStatus expected) =>
        Assert.Equal(expected, StockLevel.Create(onHand, reorder).GetStatus(status));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Create_rejects_negative_values(int onHand, int reorder) =>
        Assert.ThrowsAny<ArgumentException>(() => StockLevel.Create(onHand, reorder));
}

public class UnitOfMeasureTests
{
    [Theory]
    [InlineData("each", UnitOfMeasure.Each)]
    [InlineData("ROLL", UnitOfMeasure.Roll)]
    [InlineData(" pack ", UnitOfMeasure.Pack)]
    public void Parse_is_case_insensitive(string text, UnitOfMeasure expected) =>
        Assert.Equal(expected, UnitOfMeasures.Parse(text));

    [Theory]
    [InlineData("furlong")]
    [InlineData("1")]
    [InlineData("")]
    [InlineData(null)]
    public void Parse_rejects_unknown_units(string? text) =>
        Assert.ThrowsAny<ArgumentException>(() => UnitOfMeasures.Parse(text!));
}
