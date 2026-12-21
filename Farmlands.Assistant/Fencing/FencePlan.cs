using Farmlands.Domain.Model;

namespace Farmlands.Assistant.Fencing;

public enum LineAvailability
{
    Available,
    Short,
    OutOfStock,
}

public sealed record PlanLine(
    string Sku,
    string Name,
    UnitOfMeasure Unit,
    int Quantity,
    Amount UnitPrice,
    bool GstInclusive,
    string Purpose,
    LineAvailability Availability,
    string? StockNote)
{
    public Amount LineTotal => UnitPrice.Multiply(Domain.Model.Quantity.Create(Quantity));
}

public sealed record FenceOption(
    string Name,
    string Summary,
    string TradeOff,
    IReadOnlyList<PlanLine> Lines,
    IReadOnlyList<string> Notes)
{
    public Amount Total => Lines.Aggregate(Amount.Zero, (sum, line) => sum.Add(line.LineTotal));

    public bool AllAvailable => Lines.All(line => line.Availability == LineAvailability.Available);

    /// <summary>True or false when every line agrees, null when prices mix GST-inclusive and GST-exclusive.</summary>
    public bool? GstInclusive => Lines.Select(line => line.GstInclusive).Distinct().ToList() is [var only] ? only : null;
}

public sealed record FencePlan(
    FenceLayout Layout,
    Species Species,
    IReadOnlyList<FenceOption> Options,
    IReadOnlyList<PlanLine> OptionalTools,
    IReadOnlyList<string> Assumptions,
    IReadOnlyList<string> Warnings);
