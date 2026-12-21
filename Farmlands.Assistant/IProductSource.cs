using Farmlands.Domain.Model;

namespace Farmlands.Assistant;

/// <summary>Where the assistant reads the catalogue from. Everything it suggests comes from here.</summary>
public interface IProductSource
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
}
