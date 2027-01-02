using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests;

/// <summary>
/// Reads the markup of the app. A button with only an icon shows its name through <c>data-tooltip</c>, and a button
/// without it looks the same on the screen until somebody rests the mouse on it. This reads every button, also one
/// that shows only in one state, such as Save of a row in edit.
/// </summary>
public sealed class IconTooltipGuardTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);

    // The opening tag of a button, up to its own ">". A value can hold a Razor expression with quotes and brackets.
    private static readonly Regex _openingTag = new(
        """
        <(?:MudIconButton|MudFab)\b
        (?: \s+ [\w:@.-]+ (?: = (?: "@[\w.]*\( (?> [^()]+ | \((?<open>) | \)(?<-open>) )* (?(open)(?!)) \)" | "[^"]*" ) )? )*
        \s* /?>
        """,
        RegexOptions.IgnorePatternWhitespace, _limit);

    private static readonly Regex _start = new(@"<(?:MudIconButton|MudFab)\b", RegexOptions.None, _limit);
    private static readonly Regex _tooltip = new(@"<MudTooltip\b.*?</MudTooltip>", RegexOptions.Singleline, _limit);
    private static readonly Regex _class = new("""\bClass="(?<class>[^"]*)""", RegexOptions.None, _limit);

    // A text that is not blank, or an expression.
    private static readonly Regex _name = new("""\bdata-tooltip(?:"\]\s*=(?!\s*(?:"\s*"|null))|="(?!\s*"))""", RegexOptions.None, _limit);
    private static readonly Regex _title = new("""\btitle(?:"\]|=")""", RegexOptions.IgnoreCase, _limit);

    [Fact]
    public void IconButtons_HaveOneShortName_UnlessATooltipShowsAnotherText()
    {
        // AppContext.BaseDirectory is bin/{Configuration}/net10.0, so the test project is three
        // levels up and the repository root is five.
        string appRoot = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Frontend", "AHKFlowApp.UI.Blazor"));

        var files = Directory
            .EnumerateFiles(appRoot, "*.razor", SearchOption.AllDirectories)
            .Select(path => (Name: Path.GetFileName(path), Markup: File.ReadAllText(path)))
            .ToList();

        var buttons = files
            .SelectMany(file =>
            {
                MatchCollection tooltips = _tooltip.Matches(file.Markup);
                return _openingTag.Matches(file.Markup).Select(tag => (
                    Place: PlaceOf(file.Name, file.Markup, tag),
                    Button: $"{file.Name} {_class.Match(tag.Value).Groups["class"].Value}",
                    InTooltip: tooltips.Any(tooltip => tooltip.Index < tag.Index && tag.Index < tooltip.Index + tooltip.Length),
                    HasName: _name.IsMatch(tag.Value),
                    HasTitle: _title.IsMatch(tag.Value)));
            })
            .ToList();

        // A tag that the pattern cannot read would else go unseen.
        buttons.Select(button => button.Place).Should().Equal(
            files.SelectMany(file => _start.Matches(file.Markup).Select(start => PlaceOf(file.Name, file.Markup, start))));

        // The reason of a blocked button, and what the signs in the Kind column mean. This also fails when the scan
        // reads nothing.
        buttons.Where(button => button.InTooltip).Select(button => button.Button).Should().BeEquivalentTo(
            ["BlockedIconButton.razor @ButtonClass", "HotstringsContent.razor kind-legend-help"],
            "a MudTooltip around an icon button is for a text that is not its name");

        string.Join(", ", buttons.Where(button => button.HasName == button.InTooltip || button.HasTitle).Select(button => button.Place)).Should().BeEmpty(
            "an icon button needs data-tooltip and no title, see src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md");
    }

    private static string PlaceOf(string file, string markup, Match match) =>
        $"{file}:{markup.AsSpan(0, match.Index).Count('\n') + 1}";
}
