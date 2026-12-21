using System.Globalization;
using Farmlands.Assistant;
using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Orders;
using Farmlands.Infrastructure.Queries;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class CartModel(
    IProductSource products,
    ISavedOrderService savedOrders,
    ICurrentCustomer currentCustomer,
    TimeProvider timeProvider) : PageModel
{
    [BindProperty]
    public string? OrderName { get; set; }

    public CartReview Review { get; private set; } = null!;

    public string DefaultOrderName => DefaultNameFor(timeProvider.GetUtcNow());

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Review = CartReview.Of(CartSession.Load(HttpContext.Session), await products.GetAllAsync(cancellationToken));

    public IActionResult OnPostUpdate(int productId, int quantity)
    {
        if (productId <= 0 || quantity < 1 || quantity > Cart.MaxQuantityPerLine)
        {
            return Problem($"Enter a quantity from 1 to {Cart.MaxQuantityPerLine}.");
        }

        var cart = CartSession.Load(HttpContext.Session);
        var id = ProductId.Create(productId);
        if (cart.Items.All(item => item.ProductId != id))
        {
            return Problem("That product is no longer in your cart.");
        }

        cart.SetQuantity(id, Quantity.Create(quantity));
        CartSession.Save(HttpContext.Session, cart);
        return RedirectToPage();
    }

    public IActionResult OnPostRemove(int productId)
    {
        if (productId > 0)
        {
            var cart = CartSession.Load(HttpContext.Session);
            if (cart.Remove(ProductId.Create(productId)))
            {
                CartSession.Save(HttpContext.Session, cart);
            }
        }

        return RedirectToPage();
    }

    public IActionResult OnPostClear()
    {
        CartSession.Save(HttpContext.Session, new Cart());
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var cart = CartSession.Load(HttpContext.Session);
        var review = CartReview.Of(cart, await products.GetAllAsync(cancellationToken));

        if (cart.IsEmpty)
        {
            return Problem("Your cart is empty, so there is nothing to save.");
        }

        if (!review.CanSave)
        {
            return Problem("Remove the products that are no longer sold, then save again.");
        }

        var name = string.IsNullOrWhiteSpace(OrderName) ? DefaultOrderName : OrderName.Trim();
        if (name.Length > SavedList.MaxNameLength)
        {
            return Problem($"Please keep the order name under {SavedList.MaxNameLength} characters.");
        }

        var customer = await currentCustomer.GetAsync(cancellationToken);
        try
        {
            await savedOrders.SaveAsync(CustomerId.Create(customer.Id), name, cart.Items, cancellationToken);
        }
        catch (DuplicateOrderException duplicate)
        {
            return Problem($"You already have a saved order with exactly these products and quantities: \"{duplicate.ExistingName}\".");
        }
        catch (ArgumentException)
        {
            return Problem("That order could not be saved. Check the name and try again.");
        }

        TempData["Notice"] = $"Saved \"{name}\". Your cart still has these items.";
        return RedirectToPage("/SavedOrders");
    }

    public static string StatusCss(CartLineStatus status) => status switch
    {
        CartLineStatus.Available => "in-stock",
        CartLineStatus.Short => "low-stock",
        CartLineStatus.OutOfStock => "out-of-stock",
        CartLineStatus.Unavailable => "discontinued",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static string StatusLabel(CartLineStatus status) => status switch
    {
        CartLineStatus.Available => "In stock",
        CartLineStatus.Short => "Not enough stock",
        CartLineStatus.OutOfStock => "Out of stock",
        CartLineStatus.Unavailable => "Not available",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    private static string DefaultNameFor(DateTimeOffset now) =>
        "Order " + now.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private RedirectToPageResult Problem(string message)
    {
        TempData["NoticeError"] = message;
        return RedirectToPage();
    }
}
