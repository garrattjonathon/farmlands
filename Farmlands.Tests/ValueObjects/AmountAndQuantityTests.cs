using Farmlands.Domain.Model;

namespace Farmlands.Tests.ValueObjects;

public class AmountTests
{
    [Fact]
    public void FromDecimal_stores_whole_cents()
    {
        Assert.Equal(1490, Amount.FromDecimal(14.9m).Cents);
        Assert.Equal(345000, Amount.FromDecimal(3450m).Cents);
    }

    [Fact]
    public void ToDecimal_round_trips() => Assert.Equal(14.9m, Amount.FromDecimal(14.9m).ToDecimal());

    [Theory]
    [InlineData("1.005")]
    [InlineData("-0.01")]
    public void FromDecimal_rejects_sub_cent_precision_and_negatives(string amount) =>
        Assert.ThrowsAny<ArgumentException>(() => Amount.FromDecimal(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Zero_is_allowed() => Assert.Equal(0, Amount.FromDecimal(0m).Cents);

    [Fact]
    public void Add_sums_cents() =>
        Assert.Equal(Amount.FromDecimal(22.7m), Amount.FromDecimal(14.9m).Add(Amount.FromDecimal(7.8m)));

    [Fact]
    public void Multiply_by_quantity() =>
        Assert.Equal(Amount.FromDecimal(44.7m), Amount.FromDecimal(14.9m).Multiply(Quantity.Create(3)));

    [Fact]
    public void ToString_shows_currency() => Assert.Equal("NZD 14.90", Amount.FromDecimal(14.9m).ToString());
}

public class QuantityTests
{
    [Fact]
    public void Create_accepts_positive() => Assert.Equal(3, Quantity.Create(3).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_rejects_non_positive(int value) =>
        Assert.ThrowsAny<ArgumentException>(() => Quantity.Create(value));

    [Fact]
    public void Add_sums_values() => Assert.Equal(Quantity.Create(5), Quantity.Create(2).Add(Quantity.Create(3)));
}
