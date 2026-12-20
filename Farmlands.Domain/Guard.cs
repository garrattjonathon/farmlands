using System.Text.RegularExpressions;

namespace Farmlands.Domain;

internal static class Guard
{
    public static string NotBlank(string? value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value must not be blank.", paramName);
        }

        return value.Trim();
    }

    public static string Matches(string value, Regex pattern, string expected, string paramName)
    {
        if (!pattern.IsMatch(value))
        {
            throw new ArgumentException($"'{value}' is not valid. Expected {expected}.", paramName);
        }

        return value;
    }
}
