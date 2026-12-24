using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// Pins that <see cref="ActionsCell.MeasureAsync"/> reads the cell and its buttons at one moment.
/// When each button had its own browser call, the category chips could appear above the grid
/// between two calls. The row moved down by 48 px, and buttons on one line looked wrapped
/// (backlog 243).
/// </summary>
[Collection(E2ECollectionB.Name)]
public sealed class ActionsCellTests(StackFixtureB fixture)
{
    // The script makes the space above the table 1 px higher in every free browser task, so the row
    // has moved between any two browser calls. A task never runs in the middle of another one.
    private const string MovingRowPage =
        """
        <div id="above"></div>
        <table><tr><td style="white-space: nowrap">
          <button style="width: 48px; height: 48px">1</button>
          <button style="width: 48px; height: 48px">2</button>
          <button class="last" style="width: 48px; height: 48px">3</button>
        </td></tr></table>
        <script>
          const above = document.getElementById('above');
          const channel = new MessageChannel();
          let height = 0;
          channel.port1.onmessage = () => {
            above.style.height = `${++height}px`;
            channel.port2.postMessage(null);
          };
          channel.port2.postMessage(null);
        </script>
        """;

    [Fact]
    public async Task MeasureAsync_WhileTheRowKeepsMoving_ReadsOneMoment()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync();
        IPage page = await ctx.NewPageAsync();
        await page.SetContentAsync(MovingRowPage);
        ILocator row = page.Locator("tr");

        ActionsCellLayout first = await ActionsCell.MeasureAsync(page, row, "button.last");
        ActionsCellLayout second = await ActionsCell.MeasureAsync(page, row, "button.last");

        second.Cell.Y.Should().BeGreaterThan(first.Cell.Y, "the row must move, or this test proves nothing");
        ActionsCell.AssertInsideItsCellOnOneLine("first measurement", first, expectedButtons: 3);
        ActionsCell.AssertInsideItsCellOnOneLine("second measurement", second, expectedButtons: 3);

        // The check above does not compare heights with the cell. Without this, one call for the cell
        // and a second call for all the buttons would still pass.
        foreach (ActionsCellLayout layout in new[] { first, second })
        {
            float cellBottom = layout.Cell.Y + layout.Cell.Height;
            foreach (LocatorBoundingBoxResult button in layout.Buttons)
            {
                button.Y.Should().BeGreaterThanOrEqualTo(layout.Cell.Y, "the cell and its buttons are measured at one moment");
                (button.Y + button.Height).Should().BeLessThanOrEqualTo(cellBottom, "the cell and its buttons are measured at one moment");
            }
        }
    }
}
