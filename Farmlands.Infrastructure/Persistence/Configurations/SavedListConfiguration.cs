using Farmlands.Domain.Catalog;
using Farmlands.Domain.Customers;
using Farmlands.Domain.Lists;
using Farmlands.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Farmlands.Infrastructure.Persistence.Configurations;

internal sealed class SavedListConfiguration : IEntityTypeConfiguration<SavedList>
{
    public void Configure(EntityTypeBuilder<SavedList> builder)
    {
        builder.ToTable("saved_lists");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id).HasColumnName("id").HasConversion(ValueConverters.ListId).ValueGeneratedNever();
        builder.Property(l => l.CustomerId).HasColumnName("customer_id").HasConversion(ValueConverters.CustomerId).IsRequired();
        builder.HasOne<Customer>().WithMany().HasForeignKey(l => l.CustomerId).OnDelete(DeleteBehavior.Restrict);

        // Stores are out of scope, so this stays a validated code with no foreign key.
        builder.Property(l => l.StoreId).HasColumnName("store_id").HasConversion(ValueConverters.StoreId)
            .HasMaxLength(20).IsUnicode(false).IsRequired();

        builder.Property(l => l.Name).HasColumnName("name").HasMaxLength(SavedList.MaxNameLength).IsRequired();
        builder.Property(l => l.CreatedUtc).HasColumnName("created_utc");
        builder.HasIndex(l => l.CustomerId).HasDatabaseName("ix_saved_lists_customer_id");

        builder.OwnsMany(l => l.Items, items =>
        {
            items.ToTable("saved_list_items", table =>
                table.HasCheckConstraint("ck_saved_list_items_quantity", "[quantity] > 0"));
            items.WithOwner().HasForeignKey("list_id");
            items.Property<ListId>("list_id").HasConversion(ValueConverters.ListId);
            items.Property(i => i.ProductId).HasColumnName("product_id").HasConversion(ValueConverters.ProductId);
            items.Property(i => i.Quantity).HasColumnName("quantity").HasConversion(ValueConverters.Quantity);
            items.HasKey("list_id", nameof(SavedListItem.ProductId));
            items.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
