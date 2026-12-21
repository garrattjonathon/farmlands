using Farmlands.Infrastructure.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Farmlands.ViewComponents;

public sealed record CustomerBarModel(string Name, int CartLines);

public sealed class CustomerBarViewComponent(ICurrentCustomer currentCustomer) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var customer = await currentCustomer.GetAsync(HttpContext.RequestAborted);
        var cart = CartSession.Load(HttpContext.Session);
        return View(new CustomerBarModel(customer.Name, cart.Items.Count));
    }
}
