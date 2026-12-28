using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests;

/// <summary>
/// Keeps the icon rule from backlog item 249: the app names outlined icons, and a filled icon has a
/// meaning. MudBlazor's own examples use filled icons, so a copied example brings one back.
///
/// This reads names, not looks. It cannot tell whether an outlined icon is the right one.
/// </summary>
public sealed class FilledIconGuardTests
{
    // Two outlined names are in the pattern because MudBlazor draws them solid, like their filled form.
    // For Outlined.Warning, Outlined.WarningAmber is the open one. For Outlined.Star, it is
    // Outlined.StarBorder.
    private static readonly Regex FilledIcon = new(
        @"\bIcons\.Material\.(?:(?!Outlined\b)\w+\.\w+|Outlined\.(?:Warning|Star)\b)", RegexOptions.None, TimeSpan.FromSeconds(5));

    [Fact]
    public void AppSources_NameAFilledIcon_OnlyWhereTheFillHasAMeaning()
    {
        // AppContext.BaseDirectory is bin/{Configuration}/net10.0, so the test project is three
        // levels up and the repository root is five.
        string appRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Frontend", "AHKFlowApp.UI.Blazor"));

        IEnumerable<string> findings = Directory
            .EnumerateFiles(appRoot, "*", SearchOption.AllDirectories)
            .Where(path => Path.GetExtension(path) is ".razor" or ".cs")
            .Select(path => (FullPath: path, Name: Path.GetRelativePath(appRoot, path).Replace('\\', '/')))
            .Where(file => !file.Name.StartsWith("bin/", StringComparison.Ordinal)
                && !file.Name.StartsWith("obj/", StringComparison.Ordinal))
            .SelectMany(file => FilledIcon.Matches(File.ReadAllText(file.FullPath))
                .Select(match => $"{file.Name} {match.Value}"));

        // The full list is the expected value, so this also fails when the scan reads nothing.
        findings.Should().BeEquivalentTo(
        [
            "Components/Home/RecentActivityCard.razor Icons.Material.Filled.Circle",
            "Components/Downloads/DownloadsContent.razor Icons.Material.Filled.Star",
            "Components/Profiles/ProfilesContent.razor Icons.Material.Filled.Star",
        ], "a filled icon needs a meaning, see the icon rule under Conventions in src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md");
    }
}
