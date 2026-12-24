using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// Measures the contrast that the browser really draws, after every stylesheet and every
/// translucent layer.
/// </summary>
internal static class RenderedContrast
{
    // A translucent background lets the one behind it through. So the script starts at the first
    // opaque parent and lays each layer over it, and then the text color over the result. It waits
    // for the element's own transitions first, or it would measure a color halfway.
    private const string Measure =
        """
        async element => {
            await Promise.allSettled(element.getAnimations().map(animation => animation.finished));

            const parse = value => {
                const match = /^rgba?\(([\d.]+), ([\d.]+), ([\d.]+)(?:, ([\d.]+))?\)$/.exec(value);
                if (!match) throw new Error(`Cannot read the color "${value}".`);
                return [+match[1], +match[2], +match[3], match[4] === undefined ? 1 : +match[4]];
            };
            const over = (top, below) => [0, 1, 2].map(i => top[i] * top[3] + below[i] * (1 - top[3]));

            const layers = [];
            for (let node = element; node; node = node.parentElement) {
                const color = parse(getComputedStyle(node).backgroundColor);
                layers.push(color);
                if (color[3] === 1) break;
            }

            const behind = layers.reduceRight((below, layer) => over(layer, below), [255, 255, 255]);
            const text = over(parse(getComputedStyle(element).color), behind);

            const luminance = color => {
                const [r, g, b] = color.map(value => value / 255)
                    .map(part => part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4);
                return 0.2126 * r + 0.7152 * g + 0.0722 * b;
            };
            const [light, dark] = [luminance(text), luminance(behind)].sort((a, b) => b - a);
            return (light + 0.05) / (dark + 0.05);
        }
        """;

    /// <summary>The WCAG contrast of the element's text against what is behind it.</summary>
    internal static Task<double> OfAsync(ILocator element) => element.EvaluateAsync<double>(Measure);
}
