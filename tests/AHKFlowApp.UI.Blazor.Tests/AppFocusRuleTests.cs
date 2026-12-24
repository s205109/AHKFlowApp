using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests;

public sealed class AppFocusRuleTests
{
    // Stops the focus from jumping after a sign-in or a change of the query string. No browser test
    // reaches these cases: the test stack has no real sign-in, and no page changes its query string.
    [Theory]
    [InlineData(false, "hotstrings", "profiles", true)] // Menu click, Back or Forward.
    [InlineData(false, "hotstrings", "hotstrings", false)] // Only the query string or the fragment changed.
    [InlineData(true, "hotstrings", "hotstrings", true)] // The same, later. FocusOnNavigate then does nothing.
    [InlineData(false, "authentication/login-callback", "hotstrings", false)] // First page after a sign-in.
    [InlineData(true, "authentication/login-failed", "", false)] // "Back to home" after a failed sign-in.
    public void FocusTitle_FollowsTheNavigation(bool current, string fromPath, string toPath, bool expected) =>
        App.FocusTitle(current, fromPath, toPath).Should().Be(expected);
}
