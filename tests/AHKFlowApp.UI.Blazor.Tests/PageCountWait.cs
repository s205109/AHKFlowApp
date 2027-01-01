using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;

namespace AHKFlowApp.UI.Blazor.Tests;

/// <summary>
/// Waits for the counts beside the title of a page, without a read of the whole page.
/// </summary>
/// <remarks>
/// bUnit runs the check of a wait again after each part that renders inside the component. A wait on the
/// page read the whole page 675 times for one search, and on a busy computer that took longer than the
/// limit of the wait (backlog 278). A wait on a count component needs about 5 reads of a few words.
/// </remarks>
internal static class PageCountWait
{
    /// <summary>
    /// Waits until the counts of the page have these texts, all at the same moment.
    /// </summary>
    /// <returns>How many times the wait read the counts.</returns>
    public static int WaitForCounts(this IRenderedComponent<IComponent> page, params string[] expected)
    {
        IReadOnlyList<IRenderedComponent<PageCount>> counts = page.FindComponents<PageCount>();

        // One wait, so one limit for all counts. The page renders all its counts when one of them changes,
        // so the last one is enough to wait on.
        int reads = 0;
        counts[^1].WaitForAssertion(() =>
        {
            reads++;
            counts.Select(count => count.Find(".page-count").TextContent.Trim()).Should().Equal(expected);
        });

        return reads;
    }
}
