using System.Text.RegularExpressions;

namespace Farmlands.Assistant;

/// <summary>
/// Reduces words to a form that can be compared: lower case, singular, with a few synonyms folded onto the
/// words the catalogue uses for its tags (lambs become sheep, fence becomes fencing).
/// </summary>
public static class TextNormaliser
{
    private static readonly Regex WordPattern = new("[a-z0-9]+", RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> Irregular = new(StringComparer.Ordinal)
    {
        ["calves"] = "calf",
    };

    private static readonly Dictionary<string, string> Synonyms = new(StringComparer.Ordinal)
    {
        ["fence"] = "fencing",
        ["fenced"] = "fencing",
        ["ewe"] = "sheep",
        ["lamb"] = "sheep",
        ["ram"] = "sheep",
        ["hogget"] = "sheep",
        ["wether"] = "sheep",
        ["mutton"] = "sheep",
        ["cow"] = "cattle",
        ["bull"] = "cattle",
        ["steer"] = "cattle",
        ["heifer"] = "cattle",
        ["beef"] = "cattle",
        ["electrical"] = "electric",
        ["fertilizer"] = "fertiliser",
        ["boot"] = "footwear",
        ["gumboot"] = "footwear",
    };

    private static readonly HashSet<string> NoiseWords = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "and", "or", "of", "to", "for", "in", "on", "at", "with", "from", "by", "about", "all",
        "i", "me", "my", "we", "you", "it", "is", "are", "be", "do", "does", "can", "should", "would", "please",
        "what", "which", "how", "much", "many", "need", "want", "get", "buy", "some", "any", "like", "help", "find", "show",
        "ha", "hectare", "acre", "m", "metre", "meter", "km", "kilometre", "kilometer", "m2", "sqm",
    };

    /// <summary>One word, lower-cased and reduced to its singular, synonym-folded form.</summary>
    public static string Normalise(string word)
    {
        var lower = word.Trim().ToLowerInvariant();
        lower = Irregular.TryGetValue(lower, out var irregular) ? irregular : Singular(lower);
        return Synonyms.GetValueOrDefault(lower, lower);
    }

    /// <summary>Every word in the text, normalised, in order. Numbers and filler words are kept.</summary>
    public static IReadOnlyList<string> Words(string text) =>
        WordPattern.Matches(text.ToLowerInvariant()).Select(match => Normalise(match.Value)).ToList();

    /// <summary>The search keywords in a question: filler words, numbers and units are dropped, and repeats collapse.</summary>
    public static IReadOnlyList<string> ExtractKeywords(string text) =>
        WordPattern.Matches(text.ToLowerInvariant())
            .Select(match => (Raw: match.Value, Normalised: Normalise(match.Value)))
            .Where(word => IsKeyword(word.Raw, word.Normalised))
            .Select(word => word.Normalised)
            .Distinct(StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// True when the text is just search words, like "sheep netting". A sentence gives itself away with a
    /// question mark or with filler words ("for", "my", "what"), numbers or units, which a keyword list lacks.
    /// </summary>
    public static bool IsKeywordsOnly(string text)
    {
        var words = WordPattern.Matches(text.ToLowerInvariant());
        return words.Count > 0
            && !text.Contains('?')
            && words.All(match => IsKeyword(match.Value, Normalise(match.Value)));
    }

    private static bool IsKeyword(string raw, string normalised) =>
        raw.Length > 1
        && !char.IsDigit(raw[0])
        && !NoiseWords.Contains(raw)
        && !NoiseWords.Contains(normalised);

    private static string Singular(string word)
    {
        if (word.Length > 4 && word.EndsWith("ies", StringComparison.Ordinal))
        {
            return word[..^3] + "y";
        }

        var plural = word.Length > 3
            && word.EndsWith('s')
            && !word.EndsWith("ss", StringComparison.Ordinal)
            && !word.EndsWith("us", StringComparison.Ordinal)
            && !word.EndsWith("is", StringComparison.Ordinal);
        return plural ? word[..^1] : word;
    }
}
