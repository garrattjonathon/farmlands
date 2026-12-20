using Farmlands.Domain.Catalog;
using Farmlands.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Farmlands.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", table =>
        {
            table.HasCheckConstraint("ck_products_status", "[status] IN ('Active', 'Discontinued')");
            table.HasCheckConstraint("ck_products_price_cents", "[price_cents] >= 0");
            table.HasCheckConstraint("ck_products_stock_on_hand", "[stock_on_hand] >= 0");
            table.HasCheckConstraint("ck_products_reorder_level", "[reorder_level] >= 0");
            table.HasCheckConstraint("ck_products_attributes_json", "ISJSON([attributes_json]) = 1");
        });

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id").HasConversion(ValueConverters.ProductId).ValueGeneratedNever();

        builder.Property(p => p.Sku).HasColumnName("sku").HasConversion(ValueConverters.Sku)
            .HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.HasIndex(p => p.Sku).IsUnique().HasDatabaseName("ux_products_sku");

        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(Product.MaxNameLength).IsRequired();
        builder.Property(p => p.Description).HasColumnName("description").HasMaxLength(Product.MaxDescriptionLength).IsRequired();

        builder.Property(p => p.CategoryId).HasColumnName("category_id").HasConversion(ValueConverters.CategoryId)
            .HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.HasOne<Category>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(p => p.Unit).HasColumnName("unit").HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsUnicode(false);

        builder.ComplexProperty(p => p.Price, price =>
        {
            price.Property(x => x.GstInclusive).HasColumnName("gst_inclusive");
            price.ComplexProperty(x => x.Amount).Property(x => x.Cents).HasColumnName("price_cents");
        });

        builder.ComplexProperty(p => p.Stock, stock =>
        {
            stock.Property(x => x.OnHand).HasColumnName("stock_on_hand");
            stock.Property(x => x.ReorderLevel).HasColumnName("reorder_level");
        });

        builder.Property(p => p.Attributes).HasColumnName("attributes_json").HasConversion(ValueConverters.ProductAttributes).IsRequired();

        builder.OwnsMany(p => p.Tags, tags =>
        {
            tags.ToTable("product_tags");
            tags.WithOwner().HasForeignKey("product_id");
            tags.Property<ProductId>("product_id").HasConversion(ValueConverters.ProductId);
            tags.Property(t => t.Value).HasColumnName("tag").HasMaxLength(Tag.MaxLength).IsUnicode(false);
            tags.HasKey("product_id", nameof(Tag.Value));
            tags.HasIndex(t => t.Value).HasDatabaseName("ix_product_tags_tag");
        });
    }
}
