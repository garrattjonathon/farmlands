using Farmlands.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Farmlands.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").HasConversion(ValueConverters.CategoryId)
            .HasMaxLength(50).IsUnicode(false).ValueGeneratedNever();
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(Category.MaxNameLength).IsRequired();
    }
}
