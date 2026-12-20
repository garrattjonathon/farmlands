using System.Globalization;
using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure.Queries;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class IndexModel(IProductCatalogue catalogue) : PageModel
{
    public IReadOnlyList<CatalogueItem> Items { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Items = await catalogue.ListAsync(cancellationToken);

    public static string FormatPrice(decimal price) => "$" + price.ToString("N2", CultureInfo.InvariantCulture);

    public static string StockLabel(StockStatus status) => status switch
    {
        StockStatus.InStock => "In stock",
        StockStatus.LowStock => "Low stock",
        StockStatus.OutOfStock => "Out of stock",
        StockStatus.Discontinued => "Discontinued",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string StockCss(StockStatus status) => status switch
    {
        StockStatus.InStock => "in-stock",
        StockStatus.LowStock => "low-stock",
        StockStatus.OutOfStock => "out-of-stock",
        StockStatus.Discontinued => "discontinued",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
