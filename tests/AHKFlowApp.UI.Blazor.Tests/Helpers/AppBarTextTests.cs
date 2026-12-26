using AHKFlowApp.UI.Blazor.Helpers;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Helpers;

public sealed class AppBarTextTests
{
    [Theory]
    [InlineData("Test User", "TU")]
    [InlineData("bart", "B")]
    [InlineData("Anna Maria de Vries", "AM")]
    [InlineData(" élan  vital ", "ÉV")]
    [InlineData(null, "?")]
    [InlineData("  ", "?")]
    public void Initials_TakesTheFirstLettersOfTheFirstTwoWords(string? name, string expected) =>
        AppBarText.Initials(name).Should().Be(expected);

    [Theory]
    [InlineData("Production", null)]
    [InlineData("Test", "blue")]
    [InlineData("Development", "green")]
    [InlineData("NoAuth", "green")]
    [InlineData("E2E", "green")]
    public void EnvironmentTone_ColorsEveryEnvironmentExceptProduction(string environment, string? expected) =>
        AppBarText.EnvironmentTone(environment).Should().Be(expected);
}
