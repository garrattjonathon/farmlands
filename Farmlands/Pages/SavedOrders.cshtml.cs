using Farmlands.Assistant;
using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Orders;
using Farmlands.Infrastructure.Queries;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class SavedOrdersModel(
    ISavedOrderService savedOrders,
    ICurrentCustomer currentCustomer,
    IProductSource products) : PageModel
{
    public IReadOnlyList<SavedOrder> Orders { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var customer = await currentCustomer.GetAsync(cancellationToken);
        Orders = await savedOrders.ListAsync(CustomerId.Create(customer.Id), cancellationToken);
    }

    /// <summary>
    /// Adds a saved order's products to the cart for re-ordering. Products that are no longer sold are
    /// left out and named in the message. If the cart cannot hold everything, nothing is added.
    /// </summary>
    public async Task<IActionResult> OnPostReorderAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await currentCustomer.GetAsync(cancellationToken);
        var order = id == Guid.Empty
            ? null
            : await savedOrders.FindAsync(CustomerId.Create(customer.Id), ListId.Create(id), cancellationToken);
        if (order is null)
        {
            return Reply(error: "That order could not be found.");
        }

        var catalogue = (await products.GetAllAsync(cancellationToken)).ToDictionary(product => product.Id);
        var cart = CartSession.Load(HttpContext.Session);
        var added = 0;
        var skipped = new List<string>();

        try
        {
            foreach (var item in order.Items)
            {
                if (catalogue.TryGetValue(item.ProductId, out var product) && product.Status == ProductStatus.Active)
                {
                    cart.Add(item.ProductId, item.Quantity);
                    added++;
                }
                else
                {
                    skipped.Add(product?.Name ?? "a product that is no longer in the catalogue");
                }
            }
        }
        catch (InvalidOperationException exception)
        {
            return Reply(error: exception.Message + " Nothing was added.");
        }

        if (added == 0)
        {
            return Reply(error: "None of the products in that order are sold any more, so nothing was added.");
        }

        CartSession.Save(HttpContext.Session, cart);

        var notice = $"Added {added} {(added == 1 ? "product" : "products")} from \"{order.Name}\" to your cart.";
        if (skipped.Count > 0)
        {
            notice += " Left out because they are no longer sold: " + string.Join(", ", skipped) + ".";
        }

        TempData["Notice"] = notice;
        return RedirectToPage("/Cart");
    }

    private RedirectToPageResult Reply(string error)
    {
        TempData["NoticeError"] = error;
        return RedirectToPage();
    }
}
