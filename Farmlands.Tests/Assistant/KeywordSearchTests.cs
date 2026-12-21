using Farmlands.Assistant;
using Farmlands.Domain.Model;

namespace Farmlands.Tests.Assistant;

public class KeywordSearchTests
{
    private static readonly IReadOnlyList<Product> Catalogue = TestCatalogue.All();

    private static SearchResult Search(string text, IReadOnlyList<Product>? catalogue = null) =>
        KeywordSearch.Search(TextNormaliser.ExtractKeywords(text), catalogue ?? Catalogue);

    private static List<string> Skus(SearchResult result) => result.Matches.Select(m => m.Product.Sku.Value).ToList();

    [Fact]
    public void Ranks_products_that_match_more_keywords_higher()
    {
        var result = Search("sheep netting");

        Assert.Equal("FEN-1004", Skus(result).First());
        Assert.Equal(["netting", "sheep"], result.Matches[0].MatchedKeywords.Order().ToArray());
    }

    [Fact]
    public void Tags_beat_descriptions()
    {
        // "wire" is a tag on the plain wire, but only appears in the description of the staples.
        var skus = Skus(Search("wire"));

        Assert.True(skus.IndexOf("FEN-1005") < skus.IndexOf("FEN-1007"));
    }

    [Theory]
    [InlineData("fence electric", "FEN-1009")]
    [InlineData("posts", "FEN-1001")]
    [InlineData("post", "FEN-1001")]
    [InlineData("gates", "FEN-1014")]
    [InlineData("gate", "FEN-1014")]
    [InlineData("lambs", "AH-2001")]
    [InlineData("rabbit", "PC-8001")]
    public void Finds_products_whatever_the_plural_or_synonym(string text, string expectedSku) =>
        Assert.Contains(expectedSku, Skus(Search(text)));

    [Fact]
    public void Never_suggests_discontinued_products() => Assert.DoesNotContain("FEN-1016", Skus(Search("fence post")));

    [Fact]
    public void Out_of_stock_products_are_still_listed_so_they_can_be_labelled()
    {
        // The tag match on the barbed wire outranks the staples that only mention "barbed" in their description.
        var match = Search("barbed").Matches.First();

        Assert.Equal("FEN-1006", match.Product.Sku.Value);
        Assert.False(match.Product.IsAvailableToOrder);
    }

    [Fact]
    public void Available_products_come_first_when_scores_tie()
    {
        // Both wires carry the "wire" tag, but the barbed wire is out of stock.
        Assert.Equal(["FEN-1005", "FEN-1006"], Skus(Search("wire")).Take(2));
    }

    [Fact]
    public void Reports_which_words_were_recognised()
    {
        var result = Search("sheep zebra");

        Assert.Equal(["sheep"], result.Recognised);
        Assert.Equal(["zebra"], result.Unrecognised);
    }

    [Fact]
    public void Nothing_matches_when_no_word_is_recognised() => Assert.Empty(Search("zebra").Matches);

    [Fact]
    public void No_keywords_means_no_matches() => Assert.Empty(KeywordSearch.Search([], Catalogue).Matches);

    [Fact]
    public void Limits_the_number_of_results()
    {
        var result = Search("fencing");

        Assert.Equal(KeywordSearch.MaxResults, result.Matches.Count);
    }
}
