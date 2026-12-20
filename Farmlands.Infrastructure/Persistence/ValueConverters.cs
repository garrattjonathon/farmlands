using Farmlands.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Farmlands.Infrastructure.Persistence;

internal static class ValueConverters
{
    public static readonly ValueConverter<ProductId, int> ProductId = new(v => v.Value, v => Domain.ValueObjects.ProductId.Create(v));

    public static readonly ValueConverter<Sku, string> Sku = new(v => v.Value, v => Domain.ValueObjects.Sku.Create(v));

    public static readonly ValueConverter<CategoryId, string> CategoryId = new(v => v.Value, v => Domain.ValueObjects.CategoryId.Create(v));

    public static readonly ValueConverter<ListId, Guid> ListId = new(v => v.Value, v => Domain.ValueObjects.ListId.Create(v));

    public static readonly ValueConverter<CustomerId, string> CustomerId = new(v => v.Value, v => Domain.ValueObjects.CustomerId.Create(v));

    public static readonly ValueConverter<StoreId, string> StoreId = new(v => v.Value, v => Domain.ValueObjects.StoreId.Create(v));

    public static readonly ValueConverter<Quantity, int> Quantity = new(v => v.Value, v => Domain.ValueObjects.Quantity.Create(v));

    public static readonly ValueConverter<ProductAttributes, string> ProductAttributes = new(v => v.ToJson(), v => Domain.ValueObjects.ProductAttributes.FromJson(v));
}
