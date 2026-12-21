using System.Globalization;
using System.Text.RegularExpressions;

namespace Farmlands.Assistant;

/// <summary>
/// The stand-in for the AI model: recognises a size, the animals and a few fencing words with simple rules.
/// Swap it for a model-backed <see cref="IQuestionInterpreter"/> without touching anything else.
/// </summary>
public sealed class RuleBasedInterpreter : IQuestionInterpreter
{
    private const double HectaresPerAcre = 0.40468564224;
    private const double SquareMetresPerHectare = 10_000;

    private static readonly Regex Measurement = new(
        @"(?<number>\d+(?:\.\d+)?)\s*(?<unit>hectares?|ha|acres?|m2|sqm|km|kilomet(?:re|er)s?|met(?:re|er)s?|m)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> FencingWords = new(StringComparer.Ordinal) { "fencing", "paddock", "boundary", "enclose", "enclosure" };

    private static readonly HashSet<string> CattleWords = new(StringComparer.Ordinal) { "cattle", "calf", "dairy" };

    public Task<AssistantRequest> InterpretAsync(string question, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Interpret(question));
    }

    public static AssistantRequest Interpret(string question)
    {
        var words = TextNormaliser.Words(question);
        var sheep = words.Contains("sheep");
        var cattle = words.Any(CattleWords.Contains);

        double? area = null;
        double? length = null;
        foreach (Match match in Measurement.Matches(question))
        {
            var number = double.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);
            switch (match.Groups["unit"].Value.ToLowerInvariant())
            {
                case "ha" or "hectare" or "hectares":
                    area ??= number;
                    break;
                case "acre" or "acres":
                    area ??= number * HectaresPerAcre;
                    break;
                case "m2" or "sqm":
                    area ??= number / SquareMetresPerHectare;
                    break;
                case "km" or "kilometre" or "kilometres" or "kilometer" or "kilometers":
                    length ??= number * 1000;
                    break;
                default:
                    length ??= number;
                    break;
            }
        }

        return new AssistantRequest
        {
            WantsFencing = words.Any(FencingWords.Contains),
            Species = cattle ? Species.Cattle : sheep ? Species.Sheep : null,
            MixedStock = sheep && cattle,
            AreaHectares = area,
            LengthMetres = length,
            Keywords = TextNormaliser.ExtractKeywords(question),
        };
    }
}
