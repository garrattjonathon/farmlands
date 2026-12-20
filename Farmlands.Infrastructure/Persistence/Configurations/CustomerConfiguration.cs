using Farmlands.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Farmlands.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").HasConversion(ValueConverters.CustomerId).ValueGeneratedNever();
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(Customer.MaxNameLength).IsRequired();
    }
}
