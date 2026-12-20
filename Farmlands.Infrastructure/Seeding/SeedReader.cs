using System.Text.Json;
using Farmlands.Domain.Catalog;
using Farmlands.Domain.Lists;
using Farmlands.Domain.ValueObjects;

namespace Farmlands.Infrastructure.Seeding;

/// <summary>
/// Turns the seed JSON into domain objects. Every record is validated and all problems are
/// reported together, so one bad row does not hide the others.
/// </summary>
public static class SeedReader
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static SeedCatalog ReadFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The seed file was not found.", path);
        }

        return Parse(File.ReadAllText(path));
    }

    public static SeedCatalog Parse(string json)
    {
        SeedFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SeedFile>(json, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new SeedValidationException([$"The seed is not valid JSON: {exception.Message}"]);
        }

        if (file is null)
        {
            throw new SeedValidationException(["The seed is empty."]);
        }

        var errors = new List<string>();
        var categories = ReadCategories(file.Categories ?? [], errors);
        var products = ReadProducts(file.Products ?? [], categories.Select(c => c.Id).ToHashSet(), errors);
        var lists = ReadLists(file.SavedLists ?? [], products, errors);

        if (errors.Count > 0)
        {
            throw new SeedValidationException(errors);
        }

        return new SeedCatalog(categories, products, lists);
    }

    private static List<Category> ReadCategories(List<SeedCategory> rows, List<string> errors)
    {
        var categories = new List<Category>();
        var seen = new HashSet<CategoryId>();

        foreach (var row in rows)
        {
            try
            {
                var id = CategoryId.Create(row.Id);
                if (!seen.Add(id))
                {
                    throw new ArgumentException("duplicate category id.");
                }

                categories.Add(Category.Create(id, row.Name!));
            }
            catch (ArgumentException exception)
            {
                errors.Add($"Category '{row.Id}': {exception.Message}");
            }
        }

        return categories;
    }

    private static List<Product> ReadProducts(List<SeedProduct> rows, HashSet<CategoryId> categoryIds, List<string> errors)
    {
        var products = new List<Product>();
        var ids = new HashSet<ProductId>();
        var skus = new HashSet<Sku>();

        foreach (var row in rows)
        {
            try
            {
                var id = ProductId.Create(Need(row.Id, "id"));
                var sku = Sku.Create(row.Sku);
                var categoryId = CategoryId.Create(row.CategoryId);
                if (!categoryIds.Contains(categoryId))
                {
                    throw new ArgumentException($"unknown category '{categoryId}'.");
                }

                var product = Product.Create(
                    id,
                    sku,
                    row.Name!,
                    categoryId,
                    row.Description,
                    UnitOfMeasures.Parse(row.Unit),
                    new Price(Money.FromDecimal(Need(row.PriceNzd, "priceNzd")), Need(row.GstInclusive, "gstInclusive")),
                    StockLevel.Create(Need(row.StockOnHand, "stockOnHand"), Need(row.ReorderLevel, "reorderLevel")),
                    ParseStatus(row.Status),
                    row.Attributes.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                        ? ProductAttributes.Empty
                        : ProductAttributes.FromJson(row.Attributes.GetRawText()),
                    (row.Tags ?? []).Select(Tag.Create));

                var declared = ParseStockStatus(row.StockStatus);
                if (product.StockStatus != declared)
                {
                    throw new ArgumentException(
                        $"stockStatus '{row.StockStatus}' disagrees with {product.Stock.OnHand} on hand and reorder level {product.Stock.ReorderLevel} (expected {product.StockStatus}).");
                }

                if (!ids.Add(id))
                {
                    throw new ArgumentException($"duplicate product id {id}.");
                }

                if (!skus.Add(sku))
                {
                    throw new ArgumentException("duplicate SKU.");
                }

                products.Add(product);
            }
            catch (ArgumentException exception)
            {
                errors.Add($"Product '{row.Sku ?? row.Id?.ToString() ?? "?"}': {exception.Message}");
            }
        }

        foreach (var product in products)
        {
            if (product.Attributes.ReplacedBy is { } replacement && !skus.Contains(replacement))
            {
                errors.Add($"Product '{product.Sku}': replacedBy points at unknown SKU '{replacement}'.");
            }
        }

        return products;
    }

    private static List<SavedList> ReadLists(List<SeedList> rows, List<Product> products, List<string> errors)
    {
        var productIdBySku = products.ToDictionary(p => p.Sku, p => p.Id);
        var lists = new List<SavedList>();
        var seen = new HashSet<ListId>();

        foreach (var row in rows)
        {
            try
            {
                var id = ListId.Create(Guid.TryParse(row.Id, out var guid) ? guid : Guid.Empty);
                if (!seen.Add(id))
                {
                    throw new ArgumentException("duplicate list id.");
                }

                var items = (row.Items ?? []).Select(item =>
                {
                    var sku = Sku.Create(item.Sku);
                    return productIdBySku.TryGetValue(sku, out var productId)
                        ? new SavedListItem(productId, Quantity.Create(Need(item.Qty, "qty")))
                        : throw new ArgumentException($"unknown SKU '{sku}'.");
                }).ToList();

                lists.Add(SavedList.Create(
                    id,
                    CustomerId.Create(row.CustomerId),
                    StoreId.Create(row.StoreId),
                    row.Name!,
                    Need(row.CreatedUtc, "createdUtc"),
                    items));
            }
            catch (ArgumentException exception)
            {
                errors.Add($"Saved list '{row.Id}': {exception.Message}");
            }
        }

        return lists;
    }

    private static T Need<T>(T? value, string field) where T : struct =>
        value ?? throw new ArgumentException($"'{field}' is required.");

    private static ProductStatus ParseStatus(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "active" => ProductStatus.Active,
        "discontinued" => ProductStatus.Discontinued,
        _ => throw new ArgumentException($"unknown status '{text}'."),
    };

    private static StockStatus ParseStockStatus(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "in-stock" => StockStatus.InStock,
        "low-stock" => StockStatus.LowStock,
        "out-of-stock" => StockStatus.OutOfStock,
        "discontinued" => StockStatus.Discontinued,
        _ => throw new ArgumentException($"unknown stockStatus '{text}'."),
    };

    private sealed record SeedFile(List<SeedCategory>? Categories, List<SeedProduct>? Products, List<SeedList>? SavedLists);

    private sealed record SeedCategory(string? Id, string? Name);

    private sealed record SeedProduct(
        int? Id,
        string? Sku,
        string? Name,
        string? CategoryId,
        string? Description,
        string? Unit,
        decimal? PriceNzd,
        bool? GstInclusive,
        int? StockOnHand,
        int? ReorderLevel,
        string? StockStatus,
        string? Status,
        List<string>? Tags,
        JsonElement Attributes);

    private sealed record SeedList(string? Id, string? CustomerId, string? StoreId, string? Name, DateTimeOffset? CreatedUtc, List<SeedItem>? Items);

    private sealed record SeedItem(string? Sku, int? Qty);
}
