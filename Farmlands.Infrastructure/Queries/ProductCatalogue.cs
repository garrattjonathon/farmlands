using Farmlands.Domain.ValueObjects;
using Farmlands.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Infrastructure.Queries;

/// <summary>A product as the catalogue page shows it, with the category already resolved to its name.</summary>
public sealed record CatalogueItem(
    int Id,
    string Sku,
    string Name,
    string Category,
    string Description,
    UnitOfMeasure Unit,
    decimal Price,
    bool GstInclusive,
    StockStatus Stock,
    IReadOnlyList<string> Tags);

public interface IProductCatalogue
{
    Task<IReadOnlyList<CatalogueItem>> ListAsync(CancellationToken cancellationToken = default);
}

public sealed class ProductCatalogue(FarmlandsDbContext db) : IProductCatalogue
{
    public async Task<IReadOnlyList<CatalogueItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        var rows = await (
            from product in db.Products.AsNoTracking()
            join category in db.Categories.AsNoTracking() on product.CategoryId equals category.Id
            orderby category.Name, product.Name
            select new { Product = product, CategoryName = category.Name })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CatalogueItem(
                row.Product.Id.Value,
                row.Product.Sku.Value,
                row.Product.Name,
                row.CategoryName,
                row.Product.Description,
                row.Product.Unit,
                row.Product.Price.Amount.ToDecimal(),
                row.Product.Price.GstInclusive,
                row.Product.StockStatus,
                row.Product.Tags.Select(tag => tag.Value).Order(StringComparer.Ordinal).ToList()))
            .ToList();
    }
}
