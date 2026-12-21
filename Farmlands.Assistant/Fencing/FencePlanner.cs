using Farmlands.Domain.Model;

namespace Farmlands.Assistant.Fencing;

/// <summary>
/// Builds the fence options for a layout from the catalogue. It only ever picks products that exist, are active and
/// match a part; it prefers a product that can cover the whole quantity from stock, then the cheapest.
/// </summary>
public static class FencePlanner
{
    public static FencePlan Plan(FenceLayout layout, Species species, IReadOnlyList<Product> catalogue)
    {
        var options = new List<FenceOption>();
        var warnings = new List<string>();

        foreach (var recipe in FenceRecipes.For(species))
        {
            var built = recipe.Build(layout);
            var lines = new List<PlanLine>();
            string? missingRole = null;

            foreach (var need in built.Needs.Where(n => n.Required > 0))
            {
                if (Resolve(need, catalogue) is { } line)
                {
                    lines.Add(line);
                }
                else
                {
                    missingRole = need.Part.Role;
                    break;
                }
            }

            if (missingRole is null)
            {
                options.Add(new FenceOption(recipe.Name, recipe.Summary, recipe.TradeOff, lines, built.Notes));
            }
            else
            {
                warnings.Add($"Left out the {recipe.Name}: the catalogue has no {missingRole} to use.");
            }
        }

        var tools = catalogue
            .Where(p => p.Status == ProductStatus.Active && FenceParts.OptionalTool.Matches(p))
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .Select(p => ToLine(p, 1, p.Description))
            .ToList();

        return new FencePlan(layout, species, options, tools, Assumptions(layout), warnings);
    }

    private static PlanLine? Resolve(Need need, IReadOnlyList<Product> catalogue)
    {
        var best = catalogue
            .Where(p => p.Status == ProductStatus.Active && need.Part.Matches(p))
            .Select(p => new Candidate(p, Math.Max(1, FenceAssumptions.RoundUp(need.Required / need.Part.CoverageOf(p)))))
            .OrderBy(c => AvailabilityOf(c.Product, c.Quantity))
            .ThenBy(c => c.Product.Price.Cents * c.Quantity)
            .FirstOrDefault();

        return best is null ? null : ToLine(best.Product, best.Quantity, need.Purpose);
    }

    private static PlanLine ToLine(Product product, int quantity, string purpose)
    {
        var availability = AvailabilityOf(product, quantity);
        var onHand = product.Stock.OnHand;
        var note = availability switch
        {
            LineAvailability.Short => $"Only {onHand} in stock, you need {quantity}.",
            LineAvailability.OutOfStock => "Out of stock.",
            _ => null,
        };

        return new PlanLine(
            product.Sku.Value,
            product.Name,
            product.Unit,
            quantity,
            product.Price,
            product.GstInclusive,
            purpose,
            availability,
            note);
    }

    private static LineAvailability AvailabilityOf(Product product, int quantity) =>
        product.Stock.OnHand >= quantity ? LineAvailability.Available
        : product.Stock.OnHand > 0 ? LineAvailability.Short
        : LineAvailability.OutOfStock;

    private static List<string> Assumptions(FenceLayout layout) =>
    [
        $"Fence length is based on {layout.Description}, so about {layout.LengthMetres} m of fence.",
        $"Wire and netting include {(FenceAssumptions.AllowanceFactor - 1) * 100:0}% extra for joins and offcuts.",
        $"Strainer posts go at every corner or end, and at least every {FenceAssumptions.MaxStrainRunMetres:0} m along a straight side.",
        "Post spacings and wire counts are rules of thumb. Check them with store staff before you order.",
    ];

    private sealed record Candidate(Product Product, int Quantity);
}
