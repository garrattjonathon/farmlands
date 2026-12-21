using Farmlands.Domain.Model;

namespace Farmlands.Assistant.Fencing;

/// <summary>
/// A kind of product a fence needs, found in the catalogue by its tags and attributes rather than by SKU,
/// so renaming or replacing a product does not break a recipe. Coverage is how much of the need one unit meets.
/// </summary>
internal sealed record Part(string Role, Func<Product, bool> Matches, Func<Product, double>? Coverage = null)
{
    public double CoverageOf(Product product) => Coverage?.Invoke(product) ?? 1;
}

/// <summary>How much of a part is needed, in the part's own measure (a count, or metres of wire).</summary>
internal sealed record Need(Part Part, double Required, string Purpose);

internal static class FenceParts
{
    public static readonly Part StrainerPost = new("strainer posts", p => Has(p, "posts", "strainer"));

    public static readonly Part LinePost = new("line posts", p => Has(p, "posts") && !Has(p, "strainer"));

    public static readonly Part SteelStandard = new("steel standards", p => Has(p, "standards"));

    public static readonly Part PlainWire = new(
        "plain wire",
        p => Has(p, "wire") && !Has(p, "barbed") && WireLength(p) > 0,
        WireLength);

    public static readonly Part WireStrainer = new("wire strainers", p => Has(p, "strainer", "tensioner"));

    public static readonly Part Staples = new("staples", p => Has(p, "staples"), _ => FenceAssumptions.StaplesPerBox);

    public static readonly Part Insulators = new(
        "insulators",
        p => Has(p, "insulator") && p.Attributes.PackSize > 0,
        p => p.Attributes.PackSize ?? 1);

    public static readonly Part Gate = new("gates", p => Has(p, "gates") && p.Attributes.WidthM > 0);

    public static readonly Part GateHinges = new("gate hinges", p => Has(p, "gates", "hardware"));

    public static readonly Part OptionalTool = new("fencing tools", p => Has(p, "fencing") && (Has(p, "tools") || Has(p, "gloves")));

    public static Part Netting(decimal minHeightCm) => new(
        "netting",
        p => Has(p, "netting") && p.Attributes.LengthM > 0 && p.Attributes.HeightCm >= minHeightCm,
        p => (double)(p.Attributes.LengthM ?? 1));

    /// <summary>An energiser that can drive at least the given length of wire.</summary>
    public static Part Energiser(double wireKilometres) => new(
        "energisers",
        p => Has(p, "energiser") && p.Attributes.MaxFenceKm >= (decimal)wireKilometres);

    private static bool Has(Product product, params string[] tags) =>
        tags.All(tag => product.Tags.Any(t => t.Value == tag));

    private static double WireLength(Product product) =>
        (double)(product.Attributes.ApproxLengthM ?? product.Attributes.LengthM ?? 0m);
}
