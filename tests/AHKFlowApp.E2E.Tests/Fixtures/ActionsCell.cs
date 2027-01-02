using FluentAssertions;
using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

public sealed class ActionsCellLayout
{
    public LocatorBoundingBoxResult Cell { get; init; } = new();

    public LocatorBoundingBoxResult[] Buttons { get; init; } = [];
}

// Measures the row buttons in a grid's Actions cell. Backlogs 185 and 190 found the last button
// cut off on the hotstrings and the hotkeys grid. Both grid tests use this check.
public static class ActionsCell
{
    // One browser call reads the cell and every button, so all boxes come from the same moment.
    // With a call per button, the row could move between two calls, and buttons on one line then
    // looked wrapped (backlog 243). ActionsCellTests pins this.
    private const string MeasureCellAndButtons =
        """
        td => {
            const box = element => {
                const rect = element.getBoundingClientRect();
                return { X: rect.x, Y: rect.y, Width: rect.width, Height: rect.height };
            };
            // A row can hold a button for another width of the window. A hidden button has a box of 0 by 0.
            const shown = button => button.getClientRects().length > 0;
            return { Cell: box(td), Buttons: [...td.querySelectorAll('button')].filter(shown).map(box) };
        }
        """;

    public static async Task<ActionsCellLayout> MeasureAsync(IPage page, ILocator row, string buttonInCell)
    {
        ILocator cell = row.Locator("td").Filter(new() { Has = page.Locator(buttonInCell) });
        ActionsCellLayout layout = await cell.EvaluateAsync<ActionsCellLayout>(MeasureCellAndButtons);

        // The browser gives an element that is not rendered a box of 0 by 0.
        if (IsEmpty(layout.Cell))
            throw new InvalidOperationException($"The Actions cell that holds {buttonInCell} is not visible.");

        return layout;
    }

    public static void AssertInsideItsCellOnOneLine(string state, ActionsCellLayout layout, int expectedButtons)
    {
        layout.Buttons.Should().HaveCount(expectedButtons, $"{state} shows {expectedButtons} row buttons");
        float cellRight = layout.Cell.X + layout.Cell.Width;
        foreach (LocatorBoundingBoxResult button in layout.Buttons)
        {
            button.X.Should().BeGreaterThanOrEqualTo(layout.Cell.X, $"{state}: a button must not start before its cell");
            (button.X + button.Width).Should().BeLessThanOrEqualTo(cellRight, $"{state}: a button must not end past its cell");
            button.Y.Should().BeApproximately(layout.Buttons[0].Y, 0.5f, $"{state}: the row buttons share one line");
        }
    }

    private static bool IsEmpty(LocatorBoundingBoxResult box) => box.Width == 0 || box.Height == 0;
}
