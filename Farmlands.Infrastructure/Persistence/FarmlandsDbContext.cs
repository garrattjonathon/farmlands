using Farmlands.Domain.Catalog;
using Farmlands.Domain.Customers;
using Farmlands.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace Farmlands.Infrastructure.Persistence;

public sealed class FarmlandsDbContext(DbContextOptions<FarmlandsDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<SavedList> SavedLists => Set<SavedList>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FarmlandsDbContext).Assembly);
}
