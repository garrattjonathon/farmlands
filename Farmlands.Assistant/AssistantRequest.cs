namespace Farmlands.Assistant;

/// <summary>What a customer's question means, as structured data. This is all an interpreter hands back.</summary>
public sealed record AssistantRequest
{
    public bool WantsFencing { get; init; }

    public Species? Species { get; init; }

    public double? AreaHectares { get; init; }

    public double? LengthMetres { get; init; }

    /// <summary>The customer mentioned both sheep and cattle.</summary>
    public bool MixedStock { get; init; }

    public IReadOnlyList<string> Keywords { get; init; } = [];
}

/// <summary>
/// Turns a plain-language question into an <see cref="AssistantRequest"/>. A language model would implement
/// this. It only ever returns structure, never products, and its output is checked by <see cref="RequestValidator"/>
/// before anything is calculated, so a wrong answer cannot put an invented product in a list.
/// </summary>
public interface IQuestionInterpreter
{
    Task<AssistantRequest> InterpretAsync(string question, CancellationToken cancellationToken = default);
}
