using System.Text.RegularExpressions;

namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>
/// Finds User folder paths such as <c>C:\Users\jane\Documents</c>. A script that holds one works only
/// on a computer where the user folder has the same name.
/// </summary>
internal static partial class UserFolderPath
{
    // Characters that always end a folder name. Windows does not allow , or ; in a user name.
    private const string Stop = @"\\/:*?""<>|,;\r\n\t";
    private const string Root = @"(?<![A-Za-z0-9])[A-Za-z]:[\\/]+Users[\\/]+";

    // A name that can hold spaces, but does not end in one.
    private const string Spaced = $@"[^{Stop}]*[^{Stop}\s]";

    // Windows creates these folders itself, so they have the same name on every computer.
    private static readonly string[] BuiltInFolders = ["Public", "Default", "Default User", "All Users"];

    [GeneratedRegex(
        $@"{Root}(?<name>" +
        $@"(?<=\A\s*{Root}){Spaced}(?=[\\/]|\s*\z)" +            // the path is the whole text
        $@"|(?<=""[^""\s]*{Root}){Spaced}" +                     // the path starts a "..." argument
        $@"|(?<='{Root})[^{Stop}']*[^{Stop}'\s]" +               // the path starts right after a '
        $@"|(?!')(?:All Users(?![^{Stop}&\s])|[^{Stop}&\s]+" +   // an unquoted argument; & starts a command
        $@"(?<unclear>(?=\s+(?!-\S)(?>[^{Stop}&\s]+)(?!:)))?))",  // the next word can be part of the name
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserFolder();

    // One string without its quotes, or the text between two strings.
    // A ' directly after a letter or a digit is an apostrophe, so it does not start a string.
    [GeneratedRegex(
        @"""(?<text>(?:`.|[^""`])*)""?" +
        @"|(?<![A-Za-z0-9])'(?<text>(?:`.|[^'`])*)'?" +
        @"|(?<text>(?:[^""']|(?<=[A-Za-z0-9])')+)",
        RegexOptions.CultureInvariant)]
    private static partial Regex CodePiece();

    // {} or {1}, once or more. A : ends a name, so {1:s} arrives here as {1.
    [GeneratedRegex(@"^(\{\d*\}?)+$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatPlaceholder();

    /// <summary>The name of the first user folder in a Run target, or null.</summary>
    public static string? FirstInTarget(string? target) => Folders(target ?? "").FirstOrDefault();

    /// <summary>
    /// The name of the first user folder in AutoHotkey code, or null. Skips <c>;</c> comment lines
    /// and reads each string on its own.
    /// </summary>
    public static string? FirstInCode(string? code)
    {
        foreach (string line in (code ?? "").Split('\n'))
        {
            // The Users test keeps an ordinary line cheap while the owner types.
            if (line.TrimStart().StartsWith(';') || !line.Contains("Users", StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (Match piece in CodePiece().Matches(line))
            {
                // AutoHotkey escapes. A line break or a tab ends a folder name.
                string text = piece.Groups["text"].Value
                    .Replace("`\"", "\"").Replace("`'", "'")
                    .Replace("`n", "\n").Replace("`r", "\r").Replace("`t", "\t");

                // Format fills in a placeholder when the script runs, so that is not a folder name.
                if (Folders(text).FirstOrDefault(folder => !FormatPlaceholder().IsMatch(folder)) is { } name)
                    return name;
            }
        }

        return null;
    }

    /// <summary>
    /// A Run target with every user folder replaced by <c>%USERPROFILE%</c>. Null when the text does not
    /// show where a folder name ends, as in <c>explorer.exe C:\Users\Jane Doe\x</c>.
    /// </summary>
    public static string? UseUserProfile(string target)
    {
        bool isUnclear = UserFolder().Matches(target).Any(match =>
            match.Groups["unclear"].Success && IsUserFolder(match.Groups["name"].Value));

        return isUnclear
            ? null
            : UserFolder().Replace(target, match =>
                IsUserFolder(match.Groups["name"].Value) ? "%USERPROFILE%" : match.Value);
    }

    private static IEnumerable<string> Folders(string text) =>
        UserFolder().Matches(text)
            .Select(match => match.Groups["name"].Value)
            .Where(IsUserFolder);

    // . and .. mean "this folder" and "the folder above", so they name no user.
    private static bool IsUserFolder(string name) =>
        name is not ("." or "..") && !BuiltInFolders.Contains(name, StringComparer.OrdinalIgnoreCase);
}
