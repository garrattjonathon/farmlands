using Farmlands.Assistant.Fencing;

namespace Farmlands.Assistant;

public enum ResponseKind
{
    /// <summary>A fence list with options.</summary>
    FencePlan,

    /// <summary>A fencing question that is missing its size or the animals.</summary>
    NeedsMoreInformation,

    /// <summary>Products that match the keywords.</summary>
    Matches,

    /// <summary>No product matched.</summary>
    NothingFound,

    /// <summary>The question could not be used (blank, too long, implausible, or the interpreter failed).</summary>
    CouldNotHelp,
}

public sealed record AssistantResponse(ResponseKind Kind, string Message)
{
    public FencePlan? Plan { get; init; }

    public IReadOnlyList<ProductMatch> Matches { get; init; } = [];

    public IReadOnlyList<string> RecognisedKeywords { get; init; } = [];

    public IReadOnlyList<string> UnrecognisedKeywords { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
