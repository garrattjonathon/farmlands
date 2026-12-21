using Farmlands.Assistant;
using Farmlands.Assistant.Fencing;
using Farmlands.Domain.Model;

namespace Farmlands.Tests.Assistant;

public class FencePlannerTests
{
    private static FencePlan PlanSheep2Ha(IReadOnlyList<Product>? catalogue = null) =>
        FencePlanner.Plan(FenceLayout.ForArea(2), Species.Sheep, catalogue ?? TestCatalogue.All());

    private static PlanLine Line(FenceOption option, string sku) => option.Lines.Single(l => l.Sku == sku);

    private static Dictionary<string, int> Quantities(FenceOption option) => option.Lines.ToDictionary(l => l.Sku, l => l.Quantity);

    // Hand calculation for 2 ha: 20,000 m2 is a square 141.4 m a side, so 566 m of fence and 4 strain points.

    [Fact]
    public void Offers_two_options_for_sheep()
    {
        var plan = PlanSheep2Ha();

        Assert.Equal(["Woven netting fence", "Multi-wire electric fence"], plan.Options.Select(o => o.Name));
        Assert.All(plan.Options, option => Assert.False(string.IsNullOrWhiteSpace(option.TradeOff)));
    }

    [Fact]
    public void Netting_option_for_two_hectares_of_sheep()
    {
        var option = PlanSheep2Ha().Options[0];

        Assert.Equal(
            new Dictionary<string, int>
            {
                ["FEN-1002"] = 8,   // 2 strainer posts at each of 4 corners
                ["FEN-1001"] = 57,  // a support every 5 m = 114, half of them timber
                ["FEN-1003"] = 57,  // and half steel standards
                ["FEN-1004"] = 6,   // 566 m + 5% = 594.3 m, 100 m rolls
                ["FEN-1005"] = 1,   // one top wire: 594.3 m of a 650 m coil
                ["FEN-1008"] = 4,   // one wire strainer per strain point
                ["FEN-1007"] = 1,   // 57 posts x 8 staples = 456, 600 per box
                ["FEN-1014"] = 1,
                ["FEN-1015"] = 1,
            },
            Quantities(option));
        Assert.Equal(401_350, option.Total.Cents);
        Assert.True(option.AllAvailable);
        Assert.True(option.GstInclusive);
    }

    [Fact]
    public void Electric_option_for_two_hectares_of_sheep()
    {
        var option = PlanSheep2Ha().Options[1];

        Assert.Equal(
            new Dictionary<string, int>
            {
                ["FEN-1002"] = 8,   // 2 strainer posts at each of 4 corners
                ["FEN-1001"] = 57,  // a post every 10 m
                ["FEN-1005"] = 5,   // 5 wires x 566 m + 5% = 2,971.5 m, 650 m coils
                ["FEN-1008"] = 20,  // one strainer per wire per strain point
                ["FEN-1013"] = 7,   // (57 + 8) posts x 5 wires = 325 insulators, 50 a pack
                ["FEN-1010"] = 1,   // 2.97 km of wire: the cheaper solar energiser covers up to 8 km
                ["FEN-1014"] = 1,
                ["FEN-1015"] = 1,
            },
            Quantities(option));
        Assert.Equal(318_580, option.Total.Cents);
    }

    [Fact]
    public void Flags_a_line_when_there_is_not_enough_stock()
    {
        var option = PlanSheep2Ha().Options[1];
        var strainers = Line(option, "FEN-1008");

        Assert.Equal(LineAvailability.Short, strainers.Availability);
        Assert.Equal("Only 8 in stock, you need 20.", strainers.StockNote);
        Assert.False(option.AllAvailable);
    }

    [Fact]
    public void Flags_a_line_that_is_out_of_stock()
    {
        var plan = PlanSheep2Ha(TestCatalogue.All(stock: new Dictionary<string, int> { ["FEN-1007"] = 0 }));
        var staples = Line(plan.Options[0], "FEN-1007");

        Assert.Equal(LineAvailability.OutOfStock, staples.Availability);
        Assert.Equal("Out of stock.", staples.StockNote);
        Assert.False(plan.Options[0].AllAvailable);
    }

    [Fact]
    public void Never_suggests_a_discontinued_product_even_when_it_is_cheaper()
    {
        var plan = PlanSheep2Ha();

        Assert.DoesNotContain(plan.Options.SelectMany(o => o.Lines), l => l.Sku == "FEN-1016");
    }

    [Fact]
    public void Barbed_wire_is_not_used_as_plain_wire() =>
        Assert.DoesNotContain(PlanSheep2Ha().Options.SelectMany(o => o.Lines), l => l.Sku == "FEN-1006");

    [Fact]
    public void Chooses_a_stocked_energiser_over_a_cheaper_one_that_is_out_of_stock()
    {
        var plan = PlanSheep2Ha(TestCatalogue.All(stock: new Dictionary<string, int> { ["FEN-1010"] = 0 }));

        Assert.Equal(1, Line(plan.Options[1], "FEN-1009").Quantity);
        Assert.DoesNotContain(plan.Options[1].Lines, l => l.Sku == "FEN-1010");
    }

    [Fact]
    public void Chooses_an_energiser_big_enough_for_the_wire()
    {
        // 200 ha is 5,657 m of fence and nearly 30 km of wire, more than the solar energiser can drive.
        var plan = FencePlanner.Plan(FenceLayout.ForArea(200), Species.Sheep, TestCatalogue.All());

        Assert.Contains(plan.Options[1].Lines, l => l.Sku == "FEN-1009");
        Assert.DoesNotContain(plan.Options[1].Lines, l => l.Sku == "FEN-1010");
    }

    [Fact]
    public void A_straight_run_has_no_gate_and_a_strain_point_at_each_end()
    {
        var plan = FencePlanner.Plan(FenceLayout.ForRun(500), Species.Sheep, TestCatalogue.All());
        var netting = Quantities(plan.Options[0]);

        Assert.Equal(10, netting["FEN-1002"]);
        Assert.Equal(5, netting["FEN-1008"]);
        Assert.Equal(6, netting["FEN-1004"]); // 525 m
        Assert.DoesNotContain("FEN-1014", netting.Keys);
        Assert.DoesNotContain("FEN-1015", netting.Keys);
    }

    [Fact]
    public void Cattle_get_a_post_and_wire_fence_and_a_three_wire_electric_fence()
    {
        var plan = FencePlanner.Plan(FenceLayout.ForArea(2), Species.Cattle, TestCatalogue.All());

        Assert.Equal(["Post and wire fence", "Multi-wire electric fence"], plan.Options.Select(o => o.Name));

        var postAndWire = Quantities(plan.Options[0]);
        Assert.Equal(114, postAndWire["FEN-1001"]); // a post every 5 m
        Assert.Equal(5, postAndWire["FEN-1005"]);   // 5 strands: 2,971.5 m
        Assert.Equal(1, postAndWire["FEN-1007"]);   // 114 x 5 = 570 staples
        Assert.Equal(20, postAndWire["FEN-1008"]);
        Assert.DoesNotContain("FEN-1004", postAndWire.Keys);

        var electric = Quantities(plan.Options[1]);
        Assert.Equal(3, electric["FEN-1005"]);      // 3 wires: 1,782.9 m
        Assert.Equal(4, electric["FEN-1013"]);      // (57 + 8) x 3 = 195 insulators
        Assert.Equal(12, electric["FEN-1008"]);
    }

    [Fact]
    public void Leaves_out_an_option_when_the_catalogue_has_no_part_for_it()
    {
        var plan = PlanSheep2Ha(TestCatalogue.All(without: ["FEN-1013"]));

        Assert.Equal(["Woven netting fence"], plan.Options.Select(o => o.Name));
        Assert.Contains(plan.Warnings, w => w.Contains("Multi-wire electric fence") && w.Contains("insulators"));
    }

    [Fact]
    public void Lists_optional_tools_that_are_not_part_of_the_total()
    {
        var plan = PlanSheep2Ha();

        Assert.Equal(new[] { "CL-7004", "TL-6001", "TL-6002", "TL-6003", "TL-6004" }, plan.OptionalTools.Select(t => t.Sku).Order());
        Assert.All(plan.OptionalTools, tool => Assert.Equal(1, tool.Quantity));
        Assert.DoesNotContain(plan.Options.SelectMany(o => o.Lines), l => l.Sku.StartsWith("TL-", StringComparison.Ordinal));
    }

    [Fact]
    public void Says_so_when_prices_mix_gst_inclusive_and_exclusive()
    {
        var plan = PlanSheep2Ha(TestCatalogue.All(gstExclusive: ["FEN-1014"]));

        Assert.Null(plan.Options[0].GstInclusive);
    }

    [Fact]
    public void States_its_assumptions()
    {
        var plan = PlanSheep2Ha();

        Assert.Contains(plan.Assumptions, a => a.Contains("square paddock of 2 ha") && a.Contains("566 m"));
        Assert.Contains(plan.Assumptions, a => a.Contains("5%"));
    }

    [Fact]
    public void An_empty_catalogue_gives_no_options_and_a_warning_for_each()
    {
        var plan = FencePlanner.Plan(FenceLayout.ForArea(2), Species.Sheep, []);

        Assert.Empty(plan.Options);
        Assert.Equal(2, plan.Warnings.Count);
    }
}
