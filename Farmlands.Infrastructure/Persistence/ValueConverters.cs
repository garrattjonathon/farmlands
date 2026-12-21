using Farmlands.Domain.Model;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Farmlands.Infrastructure.Persistence;

internal static class ValueConverters
{
    public static readonly ValueConverter<ProductId, int> ProductId = new(v => v.Value, v => Domain.Model.ProductId.Create(v));

    public static readonly ValueConverter<Sku, string> Sku = new(v => v.Value, v => Domain.Model.Sku.Create(v));

    public static readonly ValueConverter<CategoryId, string> CategoryId = new(v => v.Value, v => Domain.Model.CategoryId.Create(v));

    public static readonly ValueConverter<ListId, Guid> ListId = new(v => v.Value, v => Domain.Model.ListId.Create(v));

    public static readonly ValueConverter<CustomerId, int> CustomerId = new(v => v.Value, v => Domain.Model.CustomerId.Create(v));

    public static readonly ValueConverter<Amount, long> Amount = new(v => v.Cents, v => Domain.Model.Amount.FromCents(v));

    public static readonly ValueConverter<Quantity, int> Quantity = new(v => v.Value, v => Domain.Model.Quantity.Create(v));

    public static readonly ValueConverter<ProductAttributes, string> ProductAttributes = new(v => v.ToJson(), v => Domain.Model.ProductAttributes.FromJson(v));
}
