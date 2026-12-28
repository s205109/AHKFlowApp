using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class PageCountTests : BunitContext
{
    public PageCountTests() => Services.AddPageSignIn();

    [Theory]
    [InlineData(12, 12, "12 total")]
    [InlineData(3, 12, "3 of 12")]
    [InlineData(0, 12, "0 of 12")]
    [InlineData(0, 0, "0 total")]
    // The two numbers come from two reads of the database. A delete between them can give this.
    [InlineData(3, 2, "3 total")]
    public void Count_ShowsTheMatches_AndTheTotalWhenItIsLarger(int matches, int total, string text) =>
        RenderCount(PageSignIn.SignedIn, new ListCount(matches, total))
            .Find("span.page-count").TextContent.Trim().Should().Be(text);

    [Fact]
    public void Count_WithoutAValue_ShowsNothing() =>
        RenderCount(PageSignIn.SignedIn, value: null).Markup.Trim().Should().BeEmpty();

    [Fact]
    public void Count_WhenSignedOut_ShowsNothing() =>
        RenderCount(PageSignIn.SignedOut, new ListCount(12, 12)).Markup.Trim().Should().BeEmpty();

    private IRenderedComponent<PageCount> RenderCount(Task<AuthenticationState> state, ListCount? value) =>
        Render<PageCount>(parameters => parameters
            .AddCascadingValue(state)
            .Add(count => count.Value, value));
}
