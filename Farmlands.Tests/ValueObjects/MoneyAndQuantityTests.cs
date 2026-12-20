using Farmlands.Domain.ValueObjects;

namespace Farmlands.Tests.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void FromDecimal_stores_whole_cents()
    {
        Assert.Equal(1490, Money.FromDecimal(14.9m).Cents);
        Assert.Equal(345000, Money.FromDecimal(3450m).Cents);
    }

    [Fact]
    public void ToDecimal_round_trips() => Assert.Equal(14.9m, Money.FromDecimal(14.9m).ToDecimal());

    [Theory]
    [InlineData("1.005")]
    [InlineData("-0.01")]
    public void FromDecimal_rejects_sub_cent_precision_and_negatives(string amount) =>
        Assert.ThrowsAny<ArgumentException>(() => Money.FromDecimal(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Zero_is_allowed() => Assert.Equal(0, Money.FromDecimal(0m).Cents);

    [Fact]
    public void Add_sums_cents() =>
        Assert.Equal(Money.FromDecimal(22.7m), Money.FromDecimal(14.9m).Add(Money.FromDecimal(7.8m)));

    [Fact]
    public void Multiply_by_quantity() =>
        Assert.Equal(Money.FromDecimal(44.7m), Money.FromDecimal(14.9m).Multiply(Quantity.Create(3)));

    [Fact]
    public void ToString_shows_currency() => Assert.Equal("NZD 14.90", Money.FromDecimal(14.9m).ToString());
}

public class PriceTests
{
    [Fact]
    public void Holds_amount_and_gst_flag()
    {
        var price = new Price(Money.FromDecimal(14.9m), GstInclusive: true);
        Assert.True(price.GstInclusive);
        Assert.Equal(1490, price.Amount.Cents);
    }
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
