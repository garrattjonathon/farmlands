using Farmlands.Domain.Model;

namespace Farmlands.Tests.Assistant;

/// <summary>A cut-down copy of the real seed rows the assistant relies on, with the same prices, stock and attributes.</summary>
internal static class TestCatalogue
{
    private sealed record Row(string Sku, string Name, string Category, string[] Tags, long Cents, int OnHand, string Attributes, string Description = "", ProductStatus Status = ProductStatus.Active);

    private static readonly Row[] Rows =
    [
        new("FEN-1001", "Galvanised Fence Post 1.8m", "fencing", ["fencing", "posts", "sheep", "cattle"], 1490, 820, """{"lengthM":1.8,"diameterMm":100}""", "Treated timber post, 1.8m long, 100mm diameter. Suitable for permanent stock fencing."),
        new("FEN-1002", "Strainer Post 2.4m", "fencing", ["fencing", "posts", "strainer"], 4850, 96, """{"lengthM":2.4,"diameterMm":200}""", "Heavy strainer post for fence ends, corners and gateways."),
        new("FEN-1003", "Steel Waratah Standard 1.65m", "fencing", ["fencing", "standards", "sheep"], 780, 1450, """{"lengthM":1.65}""", "Steel Y-post for intermediate fence support between timber posts."),
        new("FEN-1004", "Sheep Netting 7/90/30 100m", "fencing", ["fencing", "netting", "sheep"], 28900, 34, """{"lengthM":100,"heightCm":90}""", "Galvanised woven netting, 7 line wires, 90cm high, 30cm stay spacing."),
        new("FEN-1005", "Hi-Tensile Plain Wire 2.5mm 25kg", "fencing", ["fencing", "wire", "sheep", "cattle"], 16500, 58, """{"gaugeMm":2.5,"weightKg":25,"approxLengthM":650}""", "High-tensile galvanised plain wire, about 650m per coil."),
        new("FEN-1006", "Barbed Wire 2.5mm 400m", "fencing", ["fencing", "wire", "barbed", "cattle"], 14900, 0, """{"gaugeMm":2.5,"lengthM":400}""", "Double-strand galvanised barbed wire for cattle boundaries."),
        new("FEN-1007", "Fencing Staples 40mm 5kg", "fencing", ["fencing", "staples"], 4200, 210, """{"lengthMm":40,"weightKg":5}""", "Barbed galvanised staples for fixing wire to timber posts."),
        new("FEN-1008", "In-line Wire Strainer", "fencing", ["fencing", "strainer", "tensioner"], 640, 8, "{}", "Ratchet-style strainer for tensioning plain and electric wire."),
        new("FEN-1009", "Electric Fence Energiser 6J Mains", "fencing", ["fencing", "electric", "energiser"], 69900, 12, """{"outputJ":6,"maxFenceKm":60}""", "Mains-powered energiser, 6 joule output, powers up to 60km of fence."),
        new("FEN-1010", "Electric Fence Energiser 1J Solar", "fencing", ["fencing", "electric", "energiser", "solar"], 45900, 3, """{"outputJ":1,"maxFenceKm":8}""", "Solar energiser for remote paddocks and temporary breaks, 1 joule output."),
        new("FEN-1013", "Insulator Pin-Lock (Pack of 50)", "fencing", ["fencing", "electric", "insulator"], 2450, 175, """{"packSize":50}""", "Screw-on insulators for timber posts."),
        new("FEN-1014", "Farm Gate Galvanised 3.6m", "fencing", ["fencing", "gates"], 32900, 18, """{"widthM":3.6}""", "Heavy-duty galvanised steel farm gate, 3.6m wide."),
        new("FEN-1015", "Gate Hinge Set", "fencing", ["fencing", "gates", "hardware"], 3600, 44, "{}", "Bolt-through hinge set to hang a single farm gate."),
        new("FEN-1016", "Fence Post 1.8m (Discontinued)", "fencing", ["fencing", "posts"], 1250, 0, """{"lengthM":1.8,"replacedBy":"FEN-1001"}""", "Old-stock post line replaced by FEN-1001. Not available to order.", ProductStatus.Discontinued),
        new("TL-6001", "Post Rammer Manual", "tools", ["fencing", "tools"], 12900, 14, """{"weightKg":16}""", "Heavy steel driver for waratahs and small posts."),
        new("TL-6002", "Wire Strainer Chain Type", "tools", ["fencing", "tools", "strainer"], 11500, 11, "{}", "Chain-type wire strainer for tensioning fence wire."),
        new("TL-6003", "Fencing Pliers", "tools", ["fencing", "tools"], 4800, 36, "{}", "Multi-purpose fencing pliers with wire cutters."),
        new("TL-6004", "Post Hole Borer 300mm Auger", "tools", ["fencing", "tools", "auger"], 189000, 1, """{"diameterMm":300}""", "Tractor-mounted 300mm auger for post holes. Three-point linkage required."),
        new("CL-7004", "Leather Work Gloves L", "clothing", ["clothing", "gloves", "fencing"], 2200, 96, """{"size":"L"}""", "Leather gloves for fencing and general farm work."),
        new("AH-2001", "Combination Drench Sheep 5L", "animal-health", ["sheep", "drench", "parasites"], 21500, 40, """{"volumeL":5,"species":["sheep"]}""", "Oral combination drench for sheep. Follow label directions and withholding periods."),
        new("FD-3002", "Sheep Nuts 25kg", "feed", ["sheep", "feed"], 2850, 95, """{"weightKg":25}""", "Supplementary pellets for ewes and lambs."),
        new("WT-5002", "Water Trough Plastic 400L", "water", ["water", "trough", "sheep"], 25900, 15, """{"capacityL":400}""", "Lightweight plastic trough, 400L, easy to move between paddocks."),
        new("PC-8001", "Rabbit Bait Pellets 5kg", "pest", ["pest", "rabbits"], 6800, 30, """{"weightKg":5}""", "Bait pellets for rabbit control. Follow label and local regulations."),
    ];

    public static IReadOnlyList<Product> All(
        IReadOnlyDictionary<string, int>? stock = null,
        IEnumerable<string>? without = null,
        IEnumerable<string>? gstExclusive = null)
    {
        var removed = new HashSet<string>(without ?? []);
        var exclusive = new HashSet<string>(gstExclusive ?? []);

        return Rows
            .Where(row => !removed.Contains(row.Sku))
            .Select(row => Product.Create(
                ProductId.Create(int.Parse(row.Sku[^4..])),
                Sku.Create(row.Sku),
                row.Name,
                CategoryId.Create(row.Category),
                row.Description,
                UnitOfMeasure.Each,
                Amount.FromCents(row.Cents),
                !exclusive.Contains(row.Sku),
                StockLevel.Create(stock is not null && stock.TryGetValue(row.Sku, out var onHand) ? onHand : row.OnHand, 0),
                row.Status,
                ProductAttributes.FromJson(row.Attributes),
                row.Tags.Select(Tag.Create)))
            .ToList();
    }
}
