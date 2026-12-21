using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Orders;
using Farmlands.Infrastructure.Queries;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Farmlands.Pages;

public class SavedOrdersModel(ISavedOrderService savedOrders, ICurrentCustomer currentCustomer) : PageModel
{
    public IReadOnlyList<SavedOrder> Orders { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var customer = await currentCustomer.GetAsync(cancellationToken);
        Orders = await savedOrders.ListAsync(CustomerId.Create(customer.Id), cancellationToken);
    }
}
