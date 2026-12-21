using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Infrastructure.Queries;

public sealed record CustomerSummary(int Id, string Name);

public interface ICurrentCustomer
{
    Task<CustomerSummary> GetAsync(CancellationToken cancellationToken = default);
}

/// <summary>Until sign-in exists, everyone is the default customer.</summary>
public sealed class CurrentCustomer(FarmlandsDbContext db) : ICurrentCustomer
{
    public async Task<CustomerSummary> GetAsync(CancellationToken cancellationToken = default)
    {
        var customer = await db.Customers.AsNoTracking().SingleAsync(c => c.Id == Customer.DefaultId, cancellationToken);
        return new CustomerSummary(customer.Id.Value, customer.Name);
    }
}
