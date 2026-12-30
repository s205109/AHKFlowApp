using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>The area in which a finger still hits a button. It can be larger than the button.</summary>
internal static class TouchArea
{
    // Walks from the center of the button to each side, as long as a finger there still hits it.
    private const string Measure =
        """
        button => {
            const r = button.getBoundingClientRect();
            const [x, y] = [r.left + r.width / 2, r.top + r.height / 2];
            const reach = (dx, dy) => {
                let step = 0;
                while (button.contains(document.elementFromPoint(x + dx * (step + 0.25), y + dy * (step + 0.25)))) step += 0.25;
                return step;
            };
            return [reach(-1, 0) + reach(1, 0), reach(0, -1) + reach(0, 1)];
        }
        """;

    /// <summary>The width and the height of that area, in pixels.</summary>
    internal static Task<double[]> OfAsync(ILocator button) => button.EvaluateAsync<double[]>(Measure);
}
