using Farmlands.Assistant;
using Farmlands.Domain.Model;

namespace Farmlands.Tests.Assistant;

public class ProductAssistantTests
{
    private sealed class FixedInterpreter(AssistantRequest request) : IQuestionInterpreter
    {
        public Task<AssistantRequest> InterpretAsync(string question, CancellationToken cancellationToken = default) => Task.FromResult(request);
    }

    private sealed class BrokenInterpreter : IQuestionInterpreter
    {
        public Task<AssistantRequest> InterpretAsync(string question, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("The model is down.");
    }

    private sealed class InMemorySource(IReadOnlyList<Product> products) : IProductSource
    {
        public Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult(products);
    }

    private static ProductAssistant Assistant(IQuestionInterpreter? interpreter = null, IReadOnlyList<Product>? products = null) =>
        new(interpreter ?? new RuleBasedInterpreter(), new InMemorySource(products ?? TestCatalogue.All()));

    [Fact]
    public async Task Answers_the_example_question_with_two_options()
    {
        var response = await Assistant().AskAsync("What do I need to fence 2ha for sheep?");

        Assert.Equal(ResponseKind.FencePlan, response.Kind);
        Assert.Equal(2, response.Plan!.Options.Count);
        Assert.Contains("2 ha", response.Message);
        Assert.Contains("sheep", response.Message);
    }

    [Fact]
    public async Task Asks_for_the_size_when_it_is_missing_and_still_shows_matching_products()
    {
        var response = await Assistant().AskAsync("fence for sheep");

        Assert.Equal(ResponseKind.NeedsMoreInformation, response.Kind);
        Assert.Contains("how big", response.Message);
        Assert.DoesNotContain("which animals", response.Message);
        Assert.NotEmpty(response.Matches);
    }

    [Fact]
    public async Task Asks_for_the_animals_when_they_are_missing()
    {
        var response = await Assistant().AskAsync("fence 2ha");

        Assert.Equal(ResponseKind.NeedsMoreInformation, response.Kind);
        Assert.Contains("sheep or cattle", response.Message);
        Assert.DoesNotContain("how big", response.Message);
    }

    [Fact]
    public async Task Asks_for_both_when_a_fencing_question_has_neither()
    {
        var response = await Assistant().AskAsync("electric fence");

        Assert.Equal(ResponseKind.NeedsMoreInformation, response.Kind);
        Assert.Contains("how big", response.Message);
        Assert.Contains("sheep or cattle", response.Message);
        Assert.Contains(response.Matches, m => m.Product.Sku.Value == "FEN-1009");
    }

    [Fact]
    public async Task Uses_a_fence_length_when_there_is_no_area()
    {
        var response = await Assistant().AskAsync("how much to fence 500m for cattle");

        Assert.Equal(ResponseKind.FencePlan, response.Kind);
        Assert.Equal(500, response.Plan!.Layout.LengthMetres);
    }

    [Fact]
    public async Task Says_when_the_animals_are_mixed()
    {
        var response = await Assistant().AskAsync("fence 2ha for sheep and cattle");

        Assert.Equal(Species.Cattle, response.Plan!.Species);
        Assert.Contains(response.Plan.Assumptions, a => a.Contains("sheep and cattle"));
    }

    [Fact]
    public async Task Other_questions_are_answered_with_keyword_matches()
    {
        var response = await Assistant().AskAsync("drench for my lambs");

        Assert.Equal(ResponseKind.Matches, response.Kind);
        Assert.Equal("AH-2001", response.Matches[0].Product.Sku.Value);
        Assert.Contains("sheep", response.RecognisedKeywords);
    }

    [Theory]
    [InlineData("drench for my lambs", true)]
    [InlineData("What do I need to fence 2ha for sheep?", false)]
    [InlineData("fence for sheep", false)]
    [InlineData("helicopter", false)]
    [InlineData("", false)]
    public async Task Flags_a_keyword_only_answer_as_outside_what_the_assistant_can_work_out(string question, bool expected)
    {
        var response = await Assistant().AskAsync(question);

        Assert.Equal(expected, response.IsKeywordMatchOnly);
    }

    [Theory]
    [InlineData("sheep netting", true)]
    [InlineData("drench for my lambs", false)]
    [InlineData("which drench for my lambs?", false)]
    public async Task Notes_when_the_customer_typed_only_keywords(string question, bool expected)
    {
        var response = await Assistant().AskAsync(question);

        Assert.True(response.IsKeywordMatchOnly);
        Assert.Equal(expected, response.QuestionWasKeywords);
    }

    [Fact]
    public async Task Says_so_when_nothing_matches()
    {
        var response = await Assistant().AskAsync("helicopter");

        Assert.Equal(ResponseKind.NothingFound, response.Kind);
        Assert.Empty(response.Matches);
        Assert.Contains("helicopter", response.UnrecognisedKeywords);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_a_blank_question(string question) =>
        Assert.Equal(ResponseKind.CouldNotHelp, (await Assistant().AskAsync(question)).Kind);

    [Fact]
    public async Task Rejects_an_overlong_question()
    {
        var response = await Assistant().AskAsync(new string('a', ProductAssistant.MaxQuestionLength + 1));

        Assert.Equal(ResponseKind.CouldNotHelp, response.Kind);
    }

    // The interpreter is where a real AI model plugs in, so its output is checked as untrusted input.
    public static TheoryData<AssistantRequest> BadModelOutput => new()
    {
        new AssistantRequest { WantsFencing = true, Species = Species.Sheep, AreaHectares = 5_000 },
        new AssistantRequest { WantsFencing = true, Species = Species.Sheep, AreaHectares = -2 },
        new AssistantRequest { WantsFencing = true, Species = Species.Sheep, AreaHectares = double.NaN },
        new AssistantRequest { WantsFencing = true, Species = Species.Sheep, LengthMetres = 0 },
        new AssistantRequest { WantsFencing = true, Species = Species.Sheep, LengthMetres = 1_000_000 },
        new AssistantRequest { WantsFencing = true, Species = (Species)42, AreaHectares = 2 },
    };

    [Theory]
    [MemberData(nameof(BadModelOutput))]
    public async Task Refuses_to_act_on_implausible_model_output(AssistantRequest request)
    {
        var response = await Assistant(new FixedInterpreter(request)).AskAsync("anything");

        Assert.Equal(ResponseKind.CouldNotHelp, response.Kind);
        Assert.Null(response.Plan);
    }

    [Fact]
    public async Task Fails_politely_when_the_model_is_unavailable()
    {
        var response = await Assistant(new BrokenInterpreter()).AskAsync("fence 2ha for sheep");

        Assert.Equal(ResponseKind.CouldNotHelp, response.Kind);
        Assert.DoesNotContain("model is down", response.Message);
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Assistant().AskAsync("fence 2ha for sheep", cancellation.Token));
    }

    [Fact]
    public async Task Says_so_when_the_catalogue_cannot_make_any_option()
    {
        var response = await Assistant(products: []).AskAsync("fence 2ha for sheep");

        Assert.Equal(ResponseKind.CouldNotHelp, response.Kind);
        Assert.NotEmpty(response.Warnings);
    }
}
