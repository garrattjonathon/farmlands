using Farmlands.Domain.Model;

namespace Farmlands.Assistant;

public sealed record ProductMatch(Product Product, int Score, IReadOnlyList<string> MatchedKeywords);

public sealed record SearchResult(
    IReadOnlyList<ProductMatch> Matches,
    IReadOnlyList<string> Recognised,
    IReadOnlyList<string> Unrecognised);

/// <summary>
/// Matches keywords to products. A keyword scores by the best place it appears: a tag (3), the product name or
/// category (2) or the description (1). Scores add up across keywords. Discontinued products are never returned.
/// </summary>
public static class KeywordSearch
{
    public const int MaxResults = 10;

    private const int TagScore = 3;
    private const int NameScore = 2;
    private const int CategoryScore = 2;
    private const int DescriptionScore = 1;

    public static SearchResult Search(IReadOnlyList<string> keywords, IReadOnlyList<Product> products)
    {
        var terms = keywords.Select(TextNormaliser.Normalise).Where(term => term.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var scored = new List<ProductMatch>();

        foreach (var product in products.Where(p => p.Status == ProductStatus.Active))
        {
            var words = new ProductWords(product);
            var matched = terms.Where(term => words.ScoreFor(term) > 0).ToList();
            if (matched.Count > 0)
            {
                scored.Add(new ProductMatch(product, matched.Sum(words.ScoreFor), matched));
            }
        }

        var matches = scored
            .OrderByDescending(match => match.Score)
            .ThenByDescending(match => match.Product.IsAvailableToOrder)
            .ThenBy(match => match.Product.Name, StringComparer.Ordinal)
            .Take(MaxResults)
            .ToList();

        var recognised = terms.Where(term => scored.Any(match => match.MatchedKeywords.Contains(term))).ToList();
        return new SearchResult(matches, recognised, terms.Except(recognised).ToList());
    }

    private sealed class ProductWords(Product product)
    {
        private readonly HashSet<string> _tags = product.Tags.Select(tag => TextNormaliser.Normalise(tag.Value)).ToHashSet(StringComparer.Ordinal);
        private readonly HashSet<string> _name = TextNormaliser.Words(product.Name).ToHashSet(StringComparer.Ordinal);
        private readonly HashSet<string> _category = TextNormaliser.Words(product.CategoryId.Value.Replace('-', ' ')).ToHashSet(StringComparer.Ordinal);
        private readonly HashSet<string> _description = TextNormaliser.Words(product.Description).ToHashSet(StringComparer.Ordinal);

        public int ScoreFor(string term)
        {
            if (_tags.Contains(term))
            {
                return TagScore;
            }

            if (_name.Contains(term))
            {
                return NameScore;
            }

            if (_category.Contains(term))
            {
                return CategoryScore;
            }

            return _description.Contains(term) ? DescriptionScore : 0;
        }
    }
}
