using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class PageCountTests : BunitContext
{
    [Theory]
    [InlineData(12, 12, "12 total")]
    [InlineData(3, 12, "3 of 12")]
    [InlineData(0, 12, "0 of 12")]
    [InlineData(0, 0, "0 total")]
    // The two numbers come from two reads of the database. A delete between them can give this.
    [InlineData(3, 2, "3 total")]
    public void Count_ShowsTheMatches_AndTheTotalWhenItIsLarger(int matches, int total, string text)
    {
        IRenderedComponent<PageCount> cut = Render<PageCount>(
            parameters => parameters.Add(count => count.Value, new ListCount(matches, total)));

        cut.Find("span.page-count").TextContent.Trim().Should().Be(text);
    }

    [Fact]
    public void Count_WithoutAValue_ShowsNothing() =>
        Render<PageCount>().Markup.Trim().Should().BeEmpty();
}
