namespace Farmlands.Assistant.Fencing;

/// <summary>
/// The rules of thumb behind the calculations, in one place so they are easy to check and change.
/// They are placeholders for the store's own figures, not fencing advice.
/// </summary>
internal static class FenceAssumptions
{
    /// <summary>Longest straight run between strain points.</summary>
    public const double MaxStrainRunMetres = 150;

    /// <summary>A strainer post and its brace.</summary>
    public const int PostsPerStrainPoint = 2;

    /// <summary>Extra wire and netting for joins, overlaps and offcuts.</summary>
    public const double AllowanceFactor = 1.05;

    /// <summary>Netting: a timber post or a steel standard every 5 m, alternating.</summary>
    public const double NettingSupportSpacingMetres = 5;

    /// <summary>Post and wire for cattle: a timber post every 5 m.</summary>
    public const double CattleLinePostSpacingMetres = 5;

    /// <summary>Electric: a timber post every 10 m.</summary>
    public const double ElectricPostSpacingMetres = 10;

    public const int CattleWireStrands = 5;

    public const int SheepElectricWires = 5;

    public const int CattleElectricWires = 3;

    public const int StaplesPerNettingPost = 8;

    /// <summary>The seed data only gives the weight of a box (5 kg), so this is an estimate.</summary>
    public const int StaplesPerBox = 600;

    public const decimal MinNettingHeightCm = 90;

    /// <summary>Rounds up to a whole number, ignoring floating point noise such as 6.0000000001.</summary>
    public static int RoundUp(double value) => (int)Math.Ceiling(value - 1e-9);
}
