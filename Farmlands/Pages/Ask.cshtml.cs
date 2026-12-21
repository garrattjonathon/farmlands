using Farmlands.Assistant;
using Farmlands.Assistant.Fencing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class AskModel(IProductAssistant assistant) : PageModel
{
    public const string ExampleQuestion = "What do I need to fence 2ha for sheep?";

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public AssistantResponse? Answer { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(Q))
        {
            Answer = await assistant.AskAsync(Q, cancellationToken);
        }
    }

    public static string AvailabilityCss(LineAvailability availability) => availability switch
    {
        LineAvailability.Available => "in-stock",
        LineAvailability.Short => "low-stock",
        LineAvailability.OutOfStock => "out-of-stock",
        _ => throw new ArgumentOutOfRangeException(nameof(availability), availability, null),
    };

    public static string AvailabilityLabel(LineAvailability availability) => availability switch
    {
        LineAvailability.Available => "In stock",
        LineAvailability.Short => "Not enough stock",
        LineAvailability.OutOfStock => "Out of stock",
        _ => throw new ArgumentOutOfRangeException(nameof(availability), availability, null),
    };
}
