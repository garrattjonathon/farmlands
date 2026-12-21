using Farmlands.Assistant;
using Farmlands.Assistant.Fencing;
using Farmlands.Domain.Model;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class AskModel(IProductAssistant assistant, IProductSource products) : PageModel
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

    /// <summary>
    /// The page posts only the question and the option name or SKU. The list is worked out again here, so a
    /// changed form cannot add prices, quantities or products the assistant would not suggest.
    /// </summary>
    public async Task<IActionResult> OnPostAddOptionAsync(string? option, CancellationToken cancellationToken)
    {
        var response = string.IsNullOrWhiteSpace(Q) ? null : await assistant.AskAsync(Q, cancellationToken);
        var chosen = response?.Plan?.Options.FirstOrDefault(o => o.Name == option);
        if (chosen is null)
        {
            return Reply(error: "That list is no longer available. Ask again and try once more.");
        }

        return await AddAsync(
            chosen.Lines.Select(line => (line.Sku, line.Quantity)).ToList(),
            $"Added the {chosen.Name.ToLowerInvariant()} list to your cart.",
            cancellationToken);
    }

    public async Task<IActionResult> OnPostAddProductAsync(string? sku, CancellationToken cancellationToken) =>
        await AddAsync([(sku ?? string.Empty, 1)], "Added to your cart.", cancellationToken);

    private async Task<IActionResult> AddAsync(IReadOnlyList<(string Sku, int Quantity)> wanted, string notice, CancellationToken cancellationToken)
    {
        var catalogue = (await products.GetAllAsync(cancellationToken)).ToDictionary(p => p.Sku.Value, StringComparer.Ordinal);
        var cart = CartSession.Load(HttpContext.Session);

        try
        {
            foreach (var (sku, quantity) in wanted)
            {
                if (!catalogue.TryGetValue(sku.Trim().ToUpperInvariant(), out var product) || product.Status != ProductStatus.Active)
                {
                    return Reply(error: "One of those products is no longer sold, so nothing was added.");
                }

                cart.Add(product.Id, Quantity.Create(quantity));
            }
        }
        catch (InvalidOperationException exception)
        {
            return Reply(error: exception.Message + " Nothing was added.");
        }

        CartSession.Save(HttpContext.Session, cart);
        return Reply(notice: notice);
    }

    private RedirectToPageResult Reply(string? notice = null, string? error = null)
    {
        TempData["Notice"] = notice;
        TempData["NoticeError"] = error;
        return RedirectToPage(new { q = Q });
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
