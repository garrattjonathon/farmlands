using Farmlands.Assistant;

namespace Farmlands.Tests.Assistant;

public class TextNormaliserTests
{
    [Theory]
    [InlineData("sheep netting", true)]
    [InlineData("  Drench   lambs ", true)]
    [InlineData("electric fence energiser", true)]
    [InlineData("drench for lambs", false)]
    [InlineData("What do I need to fence 2ha for sheep?", false)]
    [InlineData("sheep netting?", false)]
    [InlineData("sheep 2ha", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("!!!", false)]
    public void Tells_typed_keywords_from_a_sentence(string text, bool expected) =>
        Assert.Equal(expected, TextNormaliser.IsKeywordsOnly(text));
}
