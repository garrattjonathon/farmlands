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

    /// <summary>
    /// True when the question is not one the assistant can work out (it only builds fence lists), so the
    /// products shown are plain keyword matches and may not answer what was asked.
    /// </summary>
    public bool IsKeywordMatchOnly => Kind == ResponseKind.Matches;

    /// <summary>True when the customer typed only search words rather than a question, so a keyword search is what they expected.</summary>
    public bool QuestionWasKeywords { get; init; }

    public IReadOnlyList<ProductMatch> Matches { get; init; } = [];

    public IReadOnlyList<string> RecognisedKeywords { get; init; } = [];

    public IReadOnlyList<string> UnrecognisedKeywords { get; init; } = [];

    public IReadOnlyList<string> Warnings { get; init; } = [];
}
