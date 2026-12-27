using System.Globalization;
using System.Text;

namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>The initials in the account button, and the color of the environment label.</summary>
public static class AppBarText
{
    /// <summary>The first letters of the first two words of the name, in capitals. "?" without a name.</summary>
    public static string Initials(string? name)
    {
        // Runes, so a letter outside the basic plane is not cut in half.
        string initials = string.Concat((name ?? "")
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(word => Rune.ToUpper(word.EnumerateRunes().First(), CultureInfo.CurrentCulture)));

        return initials.Length == 0 ? "?" : initials;
    }

    /// <summary>"blue" or "green" for the environment label, or null when no label shows.</summary>
    public static string? EnvironmentTone(string environment) => environment switch
    {
        "Production" => null,
        "Test" => "blue",
        _ => "green",
    };
}
