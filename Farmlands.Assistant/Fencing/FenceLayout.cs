namespace Farmlands.Assistant.Fencing;

/// <summary>The shape of the job: how much fence, how many strain points, and whether it is a closed paddock.</summary>
public sealed record FenceLayout
{
    private const double SquareMetresPerHectare = 10_000;

    private FenceLayout(int lengthMetres, int strainPoints, bool isEnclosure, string description)
    {
        LengthMetres = lengthMetres;
        StrainPoints = strainPoints;
        IsEnclosure = isEnclosure;
        Description = description;
    }

    public int LengthMetres { get; }

    /// <summary>Corners, ends and in-line strainers, each of which needs strainer posts.</summary>
    public int StrainPoints { get; }

    /// <summary>A closed paddock, which needs a gate. A straight run does not.</summary>
    public bool IsEnclosure { get; }

    public string Description { get; }

    /// <summary>A square paddock of the given area. A real paddock is rarely square, so this is a lower estimate.</summary>
    public static FenceLayout ForArea(double hectares)
    {
        RequirePositive(hectares, nameof(hectares));
        var side = Math.Sqrt(hectares * SquareMetresPerHectare);
        var strainPoints = 4 + (4 * (Runs(side) - 1));

        return new FenceLayout(
            WholeMetres(side * 4),
            strainPoints,
            isEnclosure: true,
            FormattableString.Invariant($"a square paddock of {hectares:0.##} ha ({side:0} m a side)"));
    }

    /// <summary>A single straight line of fence, strained at both ends.</summary>
    public static FenceLayout ForRun(double metres)
    {
        RequirePositive(metres, nameof(metres));

        return new FenceLayout(
            WholeMetres(metres),
            2 + (Runs(metres) - 1),
            isEnclosure: false,
            FormattableString.Invariant($"a straight run of {metres:0.##} m"));
    }

    private static int Runs(double lengthMetres) => Math.Max(1, FenceAssumptions.RoundUp(lengthMetres / FenceAssumptions.MaxStrainRunMetres));

    private static int WholeMetres(double metres) => checked(FenceAssumptions.RoundUp(metres));

    private static void RequirePositive(double value, string name)
    {
        if (!(value > 0) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be a positive, finite number.");
        }
    }
}
