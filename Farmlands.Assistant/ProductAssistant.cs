using Farmlands.Assistant.Fencing;
using Farmlands.Domain.Model;

namespace Farmlands.Assistant;

public interface IProductAssistant
{
    Task<AssistantResponse> AskAsync(string question, CancellationToken cancellationToken = default);
}

/// <summary>
/// Answers a question in three steps: the interpreter says what was asked, the validator checks it, and plain
/// code works out the list from the catalogue. The interpreter can be wrong, but it cannot add products.
/// </summary>
public sealed class ProductAssistant(IQuestionInterpreter interpreter, IProductSource products) : IProductAssistant
{
    public const int MaxQuestionLength = 500;

    public async Task<AssistantResponse> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(question))
        {
            return CouldNotHelp("Type a question or a few keywords, for example: What do I need to fence 2ha for sheep?");
        }

        if (question.Length > MaxQuestionLength)
        {
            return CouldNotHelp($"Please keep your question under {MaxQuestionLength} characters.");
        }

        AssistantRequest request;
        try
        {
            request = await interpreter.InterpretAsync(question, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return CouldNotHelp("Sorry, I couldn't read that question just now. Try a few keywords instead, such as \"sheep netting\".");
        }

        if (RequestValidator.Check(request) is { } problem)
        {
            return CouldNotHelp(problem);
        }

        var catalogue = await products.GetAllAsync(cancellationToken);

        if (!request.WantsFencing)
        {
            return Matches(KeywordSearch.Search(request.Keywords, catalogue)) with { QuestionWasKeywords = TextNormaliser.IsKeywordsOnly(question) };
        }

        var layout = request.AreaHectares is { } area ? FenceLayout.ForArea(area)
            : request.LengthMetres is { } length ? FenceLayout.ForRun(length)
            : null;

        return layout is not null && request.Species is { } species
            ? Plan(layout, species, request.MixedStock, catalogue)
            : NeedsMoreInformation(layout, request.Species, KeywordSearch.Search(request.Keywords, catalogue));
    }

    private static AssistantResponse Plan(FenceLayout layout, Species species, bool mixedStock, IReadOnlyList<Product> catalogue)
    {
        var plan = FencePlanner.Plan(layout, species, catalogue);

        if (plan.Options.Count == 0)
        {
            return CouldNotHelp("I couldn't build a fence list from the current catalogue.") with { Warnings = plan.Warnings };
        }

        if (mixedStock)
        {
            plan = plan with { Assumptions = [.. plan.Assumptions, "You mentioned sheep and cattle, so these options are planned for cattle, the harder animal to hold."] };
        }

        var options = plan.Options.Count == 1 ? "is one option" : "are two options";
        return new AssistantResponse(
            ResponseKind.FencePlan,
            $"Here {options} for fencing {layout.Description} for {species.ToString().ToLowerInvariant()}.")
        {
            Plan = plan,
            Warnings = plan.Warnings,
        };
    }

    private static AssistantResponse NeedsMoreInformation(FenceLayout? layout, Species? species, SearchResult search)
    {
        var missing = new List<string>();
        if (layout is null)
        {
            missing.Add("how big the area is (for example 2ha) or how long the fence is (for example 500m)");
        }

        if (species is null)
        {
            missing.Add("which animals it is for (sheep or cattle)");
        }

        return FromSearch(ResponseKind.NeedsMoreInformation, "To work out a fence list I need to know " + string.Join(" and ", missing) + ".", search);
    }

    private static AssistantResponse Matches(SearchResult search) =>
        search.Matches.Count > 0
            ? FromSearch(ResponseKind.Matches, $"I found {search.Matches.Count} {(search.Matches.Count == 1 ? "product" : "products")} for {string.Join(", ", search.Recognised)}.", search)
            : FromSearch(ResponseKind.NothingFound, "I couldn't find any products for that. Try words like sheep, fencing or drench.", search);

    private static AssistantResponse FromSearch(ResponseKind kind, string message, SearchResult search) =>
        new(kind, message)
        {
            Matches = search.Matches,
            RecognisedKeywords = search.Recognised,
            UnrecognisedKeywords = search.Unrecognised,
        };

    private static AssistantResponse CouldNotHelp(string message) => new(ResponseKind.CouldNotHelp, message);
}
