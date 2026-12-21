using Farmlands.Assistant;
using Farmlands.Assistant.Fencing;
using Farmlands.Infrastructure.Queries;
using Farmlands.Tests.Persistence;

namespace Farmlands.Tests.Assistant;

/// <summary>The example question against the real seed data, with totals worked out by hand from the seed prices.</summary>
public class AssistantIntegrationTests(SeededDatabase database) : IClassFixture<SeededDatabase>
{
    [LocalDbFact]
    public async Task Example_question_gives_two_priced_options_from_the_seeded_catalogue()
    {
        await using var db = LocalDb.CreateContext(database.Name);
        var assistant = new ProductAssistant(new RuleBasedInterpreter(), new EfProductSource(db));

        var response = await assistant.AskAsync("What do I need to fence 2ha for sheep?");

        Assert.Equal(ResponseKind.FencePlan, response.Kind);
        var options = response.Plan!.Options;
        Assert.Equal(2, options.Count);
        Assert.Equal(401_350, options[0].Total.Cents);
        Assert.True(options[0].AllAvailable);
        Assert.Equal(318_580, options[1].Total.Cents);
        Assert.Equal(LineAvailability.Short, options[1].Lines.Single(l => l.Sku == "FEN-1008").Availability);
        Assert.DoesNotContain(options.SelectMany(o => o.Lines), l => l.Sku is "FEN-1016" or "FEN-1006");
    }

    [LocalDbFact]
    public async Task Keyword_search_finds_the_seeded_netting()
    {
        await using var db = LocalDb.CreateContext(database.Name);
        var assistant = new ProductAssistant(new RuleBasedInterpreter(), new EfProductSource(db));

        var response = await assistant.AskAsync("sheep netting");

        Assert.Equal("FEN-1004", response.Matches[0].Product.Sku.Value);
    }
}
