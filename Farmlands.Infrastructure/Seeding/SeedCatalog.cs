using Farmlands.Domain.Catalog;
using Farmlands.Domain.Lists;

namespace Farmlands.Infrastructure.Seeding;

public sealed record SeedCatalog(
    IReadOnlyList<Category> Categories,
    IReadOnlyList<Product> Products,
    IReadOnlyList<SavedList> SavedLists);

public sealed class SeedValidationException(IReadOnlyList<string> errors)
    : Exception($"The seed data is invalid ({errors.Count} problem(s)):{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(e => "  - " + e))}")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
