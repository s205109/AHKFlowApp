using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// Measures the contrast that the browser really draws, after every stylesheet and every
/// translucent layer.
/// </summary>
internal static class RenderedContrast
{
    // A translucent background lets the one behind it through. So the script starts at the first
    // opaque parent and lays each layer over it, and then the measured color over the result. It waits
    // for the transitions of the element and its parents first, or it would measure a color halfway.
    // A focus ring is outside its element, so what is behind it starts at the parent.
    private const string Measure =
        """
        async (element, property) => {
            const chain = [];
            for (let node = element; node; node = node.parentElement) chain.push(node);
            await Promise.allSettled(chain.flatMap(node => node.getAnimations())
                .filter(animation => animation.effect.getComputedTiming().endTime !== Infinity)
                .map(animation => animation.finished));

            // A color-mix gives "color(srgb 0.94 0.94 0.93 / 0.5)", with parts from 0 to 1.
            const parse = value => {
                const mixed = /^color\(srgb ([\d.e-]+) ([\d.e-]+) ([\d.e-]+)(?: \/ ([\d.e-]+))?\)$/.exec(value);
                if (mixed) return [mixed[1] * 255, mixed[2] * 255, mixed[3] * 255, mixed[4] === undefined ? 1 : +mixed[4]];
                const match = /^rgba?\(([\d.]+), ([\d.]+), ([\d.]+)(?:, ([\d.]+))?\)$/.exec(value);
                if (match) return [+match[1], +match[2], +match[3], match[4] === undefined ? 1 : +match[4]];
                // The browser gives an oklch color back as it stands in the stylesheet. One drawn pixel has its rgb.
                if (!CSS.supports('color', value)) throw new Error(`Cannot read the color "${value}".`);
                const canvas = document.createElement('canvas');
                canvas.width = canvas.height = 1;
                const draw = canvas.getContext('2d');
                draw.fillStyle = value;
                draw.fillRect(0, 0, 1, 1);
                const [red, green, blue, alpha] = draw.getImageData(0, 0, 1, 1).data;
                return [red, green, blue, alpha / 255];
            };
            const over = (top, below) => [0, 1, 2].map(i => top[i] * top[3] + below[i] * (1 - top[3]));

            const layers = [];
            for (const node of property === 'outlineColor' ? chain.slice(1) : chain) {
                const color = parse(getComputedStyle(node).backgroundColor);
                layers.push(color);
                if (color[3] === 1) break;
            }

            const behind = layers.reduceRight((below, layer) => over(layer, below), [255, 255, 255]);
            const placeholder = getComputedStyle(element, '::placeholder');
            const top = parse(property === 'placeholder' ? placeholder.color : getComputedStyle(element)[property]);
            if (property === 'placeholder') top[3] *= +placeholder.opacity;
            const front = over(top, behind);

            const luminance = color => {
                const [r, g, b] = color.map(value => value / 255)
                    .map(part => part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4);
                return 0.2126 * r + 0.7152 * g + 0.0722 * b;
            };
            const [light, dark] = [luminance(front), luminance(behind)].sort((a, b) => b - a);
            return (light + 0.05) / (dark + 0.05);
        }
        """;

    /// <summary>The WCAG contrast of the element's text against what is behind it.</summary>
    internal static Task<double> OfAsync(ILocator element) => element.EvaluateAsync<double>(Measure, "color");

    /// <summary>The WCAG contrast of the field's placeholder against what is behind it.</summary>
    internal static Task<double> OfPlaceholderAsync(ILocator field) => field.EvaluateAsync<double>(Measure, "placeholder");

    /// <summary>The WCAG contrast of the element's focus ring against what is behind the element.</summary>
    internal static Task<double> RingOfAsync(ILocator element) => element.EvaluateAsync<double>(Measure, "outlineColor");
}
