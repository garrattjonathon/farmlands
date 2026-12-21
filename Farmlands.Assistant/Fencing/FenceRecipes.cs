namespace Farmlands.Assistant.Fencing;

internal sealed record RecipeResult(IReadOnlyList<Need> Needs, IReadOnlyList<string> Notes);

internal sealed record FenceRecipe(string Name, string Summary, string TradeOff, Func<FenceLayout, RecipeResult> Build);

/// <summary>
/// The fence types on offer for each animal. The descriptions and trade-offs come from fencing_options.md.
/// Each recipe turns a layout into quantities of parts; picking the actual products happens in the planner.
/// </summary>
internal static class FenceRecipes
{
    public static IReadOnlyList<FenceRecipe> For(Species species) => species switch
    {
        Species.Sheep => [WovenNetting, MultiWireElectric(Species.Sheep)],
        Species.Cattle => [PostAndWire, MultiWireElectric(Species.Cattle)],
        _ => throw new ArgumentOutOfRangeException(nameof(species), species, null),
    };

    private static readonly FenceRecipe WovenNetting = new(
        "Woven netting fence",
        "Boundaries and tighter containment.",
        "Higher material cost.",
        layout =>
        {
            var supports = FenceAssumptions.RoundUp(layout.LengthMetres / FenceAssumptions.NettingSupportSpacingMetres);
            var timberPosts = (supports + 1) / 2;
            var standards = supports - timberPosts;
            var withAllowance = layout.LengthMetres * FenceAssumptions.AllowanceFactor;

            var needs = new List<Need>
            {
                StrainerPosts(layout),
                new(FenceParts.LinePost, timberPosts, "Timber line posts between the strainers"),
                new(FenceParts.SteelStandard, standards, "Steel standards between the timber posts"),
                new(FenceParts.Netting(FenceAssumptions.MinNettingHeightCm), withAllowance, "Sheep netting along the whole fence"),
                new(FenceParts.PlainWire, withAllowance, "One top wire above the netting"),
                new(FenceParts.WireStrainer, layout.StrainPoints, "Tensions the top wire at each strain point"),
                new(FenceParts.Staples, timberPosts * FenceAssumptions.StaplesPerNettingPost, "Fix the netting and wire to the timber posts"),
            };
            AddGate(needs, layout);

            return new RecipeResult(needs, ["A timber post or steel standard every 5 m, alternating.", "A single top wire is strained above the netting."]);
        });

    private static readonly FenceRecipe PostAndWire = new(
        "Post and wire fence",
        "Rural boundaries and mixed stock. A strong physical barrier that handles pressure well.",
        "Higher upfront labour and material cost.",
        layout =>
        {
            var strands = FenceAssumptions.CattleWireStrands;
            var posts = FenceAssumptions.RoundUp(layout.LengthMetres / FenceAssumptions.CattleLinePostSpacingMetres);

            var needs = new List<Need>
            {
                StrainerPosts(layout),
                new(FenceParts.LinePost, posts, "Timber line posts between the strainers"),
                new(FenceParts.PlainWire, layout.LengthMetres * strands * FenceAssumptions.AllowanceFactor, $"{strands} strands of plain wire"),
                new(FenceParts.WireStrainer, layout.StrainPoints * strands, "Tension each wire at each strain point"),
                new(FenceParts.Staples, posts * strands, "Fix the wire to the posts"),
            };
            AddGate(needs, layout);

            return new RecipeResult(needs, [$"{strands} strands of plain wire with a post every 5 m.", "Barbed wire is not part of this list."]);
        });

    private static FenceRecipe MultiWireElectric(Species species) => new(
        "Multi-wire electric fence",
        species == Species.Sheep
            ? "Long runs, and good at deterring predators."
            : "Rotational grazing and internal paddocks. A psychological barrier that works well once animals are trained.",
        species == Species.Sheep
            ? "Needs power and weed control."
            : "Needs power, grounding, weed control and training.",
        layout =>
        {
            var wires = species == Species.Sheep ? FenceAssumptions.SheepElectricWires : FenceAssumptions.CattleElectricWires;
            var posts = FenceAssumptions.RoundUp(layout.LengthMetres / FenceAssumptions.ElectricPostSpacingMetres);
            var strainerPosts = layout.StrainPoints * FenceAssumptions.PostsPerStrainPoint;
            var wireMetres = layout.LengthMetres * wires * FenceAssumptions.AllowanceFactor;

            var needs = new List<Need>
            {
                StrainerPosts(layout),
                new(FenceParts.LinePost, posts, "Timber line posts between the strainers"),
                new(FenceParts.PlainWire, wireMetres, $"{wires} wires, all carrying current"),
                new(FenceParts.WireStrainer, layout.StrainPoints * wires, "Tension each wire at each strain point"),
                new(FenceParts.Insulators, (posts + strainerPosts) * wires, "One insulator per wire on every post"),
                new(FenceParts.Energiser(wireMetres / 1000), 1, "Powers the fence. Chosen for the total wire length"),
            };
            AddGate(needs, layout);

            return new RecipeResult(
                needs,
                [
                    $"{wires} wires with a post every 10 m.",
                    "Not included: a power source, an earth stake and electric gate handles. None are in the catalogue.",
                ]);
        });

    private static Need StrainerPosts(FenceLayout layout) =>
        new(FenceParts.StrainerPost, layout.StrainPoints * FenceAssumptions.PostsPerStrainPoint, "Corner and end posts, a post and a brace at each strain point");

    private static void AddGate(List<Need> needs, FenceLayout layout)
    {
        if (layout.IsEnclosure)
        {
            needs.Add(new Need(FenceParts.Gate, 1, "One gate to get in and out of the paddock"));
            needs.Add(new Need(FenceParts.GateHinges, 1, "Hinges to hang the gate"));
        }
    }
}
