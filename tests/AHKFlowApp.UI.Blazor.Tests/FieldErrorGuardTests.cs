using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests;

/// <summary>
/// Reads the markup of the app. MudBlazor ties an error to its field for a screen reader only when the field has an
/// <c>ErrorId</c>, and a field without one looks the same on the screen.
/// </summary>
public sealed class FieldErrorGuardTests
{
    private static readonly Regex ErrorText = new(
        """\bErrorText="(?<text>[^"]*)"(?:\s+ErrorId="(?<id>[^"]*)")?""", RegexOptions.None, TimeSpan.FromSeconds(5));

    [Fact]
    public void AppFields_WithAnErrorText_HaveAnErrorIdOfTheirOwn()
    {
        // AppContext.BaseDirectory is bin/{Configuration}/net10.0, so the test project is three
        // levels up and the repository root is five.
        string components = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Frontend", "AHKFlowApp.UI.Blazor", "Components"));

        var fields = Directory
            .EnumerateFiles(components, "*.razor", SearchOption.AllDirectories)
            .SelectMany(path => ErrorText.Matches(File.ReadAllText(path))
                .Select(match => (File: Path.GetFileName(path), Text: match.Groups["text"].Value, Id: match.Groups["id"].Value)))
            .ToList();

        fields.Should().NotBeEmpty("the scan must read the markup");
        fields.Where(field => field.Id.Length == 0).Should().BeEmpty(
            "a field needs ErrorId right after ErrorText, see src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md");

        // An id that starts with @ comes from code, so the markup does not say what it is.
        fields.Where(field => !field.Id.StartsWith('@')).Select(field => field.Id).Should().OnlyHaveUniqueItems();
    }
}
