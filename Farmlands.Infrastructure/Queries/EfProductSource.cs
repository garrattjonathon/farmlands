using Farmlands.Assistant;
using Farmlands.Domain.Model;
using Farmlands.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Infrastructure.Queries;

public sealed class EfProductSource(FarmlandsDbContext db) : IProductSource
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Products.AsNoTracking().ToListAsync(cancellationToken);
}
