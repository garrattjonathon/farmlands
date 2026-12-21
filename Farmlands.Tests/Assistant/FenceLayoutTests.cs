using Farmlands.Assistant.Fencing;

namespace Farmlands.Tests.Assistant;

public class FenceLayoutTests
{
    [Fact]
    public void Two_hectares_is_a_square_of_566_metres_with_four_strain_points()
    {
        var layout = FenceLayout.ForArea(2);

        Assert.Equal(566, layout.LengthMetres);
        Assert.Equal(4, layout.StrainPoints);
        Assert.True(layout.IsEnclosure);
    }

    [Fact]
    public void Long_sides_get_extra_strain_points_every_150_metres()
    {
        var layout = FenceLayout.ForArea(10);

        Assert.Equal(1265, layout.LengthMetres);
        Assert.Equal(12, layout.StrainPoints);
    }

    [Theory]
    [InlineData(100, 2)]
    [InlineData(150, 2)]
    [InlineData(151, 3)]
    [InlineData(500, 5)]
    public void A_straight_run_has_a_strain_point_at_each_end_and_every_150_metres(double metres, int strainPoints)
    {
        var layout = FenceLayout.ForRun(metres);

        Assert.Equal((int)Math.Ceiling(metres), layout.LengthMetres);
        Assert.Equal(strainPoints, layout.StrainPoints);
        Assert.False(layout.IsEnclosure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_sizes_that_are_not_positive_numbers(double size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FenceLayout.ForArea(size));
        Assert.Throws<ArgumentOutOfRangeException>(() => FenceLayout.ForRun(size));
    }
}
