using System.Globalization;

namespace Farmlands.Assistant;

/// <summary>Checks an interpreted request before anything is calculated, whoever produced it.</summary>
public static class RequestValidator
{
    public const double MinHectares = 0.01;
    public const double MaxHectares = 500;
    public const double MinLengthMetres = 1;
    public const double MaxLengthMetres = 20_000;

    /// <summary>Returns a message for the customer when the request cannot be acted on, otherwise null.</summary>
    public static string? Check(AssistantRequest request)
    {
        if (request.Species is { } species && !Enum.IsDefined(species))
        {
            return "I can only plan fences for sheep and cattle at the moment.";
        }

        if (request.AreaHectares is { } area && !(area >= MinHectares && area <= MaxHectares))
        {
            return string.Create(CultureInfo.InvariantCulture, $"I can plan areas from {MinHectares} to {MaxHectares} hectares. Please check the size you gave.");
        }

        if (request.LengthMetres is { } length && !(length >= MinLengthMetres && length <= MaxLengthMetres))
        {
            return string.Create(CultureInfo.InvariantCulture, $"I can plan fence runs from {MinLengthMetres} m to {MaxLengthMetres:N0} m. Please check the length you gave.");
        }

        return null;
    }
}
