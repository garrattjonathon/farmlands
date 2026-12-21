using Farmlands.Assistant;

namespace Farmlands.Tests.Assistant;

public class RuleBasedInterpreterTests
{
    private static AssistantRequest Read(string question) => RuleBasedInterpreter.Interpret(question);

    [Fact]
    public void Reads_the_example_question()
    {
        var request = Read("What do I need to fence 2ha for sheep?");

        Assert.True(request.WantsFencing);
        Assert.Equal(Species.Sheep, request.Species);
        Assert.Equal(2, request.AreaHectares);
        Assert.Null(request.LengthMetres);
        Assert.False(request.MixedStock);
        Assert.Equal(["fencing", "sheep"], request.Keywords);
    }

    [Theory]
    [InlineData("fence 2ha for sheep", 2)]
    [InlineData("fence 2 ha for sheep", 2)]
    [InlineData("fence 2 hectares for sheep", 2)]
    [InlineData("fence 2.5 hectare for sheep", 2.5)]
    [InlineData("fence 20000 m2 for sheep", 2)]
    [InlineData("fence 5 acres for sheep", 2.0234282112)]
    public void Reads_areas_in_different_units(string question, double hectares) =>
        Assert.Equal(hectares, Read(question).AreaHectares!.Value, 6);

    [Theory]
    [InlineData("fence 500m for cattle", 500)]
    [InlineData("fence 500 metres for cattle", 500)]
    [InlineData("fence 1.2km for cattle", 1200)]
    [InlineData("fence 1.2 kilometres for cattle", 1200)]
    public void Reads_fence_lengths_in_different_units(string question, double metres)
    {
        var request = Read(question);

        Assert.Equal(metres, request.LengthMetres!.Value, 6);
        Assert.Null(request.AreaHectares);
    }

    [Theory]
    [InlineData("fence for sheep", Species.Sheep)]
    [InlineData("fence for my ewes and lambs", Species.Sheep)]
    [InlineData("fence for cattle", Species.Cattle)]
    [InlineData("fence for some cows", Species.Cattle)]
    [InlineData("fence for calves", Species.Cattle)]
    [InlineData("fence for dairy", Species.Cattle)]
    public void Recognises_the_animals(string question, Species expected) =>
        Assert.Equal(expected, Read(question).Species);

    [Fact]
    public void Mixed_stock_is_planned_for_cattle_and_flagged()
    {
        var request = Read("fence 2ha for sheep and cattle");

        Assert.Equal(Species.Cattle, request.Species);
        Assert.True(request.MixedStock);
    }

    [Theory]
    [InlineData("fence")]
    [InlineData("fencing")]
    [InlineData("fences")]
    [InlineData("paddock")]
    [InlineData("boundary")]
    public void Recognises_fencing_questions(string word) => Assert.True(Read("I need a " + word).WantsFencing);

    [Fact]
    public void Other_questions_are_not_fencing_questions() => Assert.False(Read("drench for sheep").WantsFencing);

    [Fact]
    public void A_number_without_a_unit_is_not_a_size()
    {
        var request = Read("fence 2 for sheep");

        Assert.Null(request.AreaHectares);
        Assert.Null(request.LengthMetres);
    }

    [Fact]
    public void Keywords_drop_filler_words_numbers_and_units_and_use_singular_forms()
    {
        Assert.Equal(["gate", "post"], TextNormaliser.ExtractKeywords("Which gates and posts do I need for 3 ha?"));
        Assert.Equal(["drench", "sheep"], TextNormaliser.ExtractKeywords("drench for my lambs"));
    }
}
