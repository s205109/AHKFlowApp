using AHKFlowApp.UI.Blazor.Layout;
using FluentAssertions;
using MudBlazor;
using MudBlazor.Utilities;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Layout;

public sealed class AhkFlowThemeTests
{
    private static readonly (string Name, Palette Palette)[] Palettes =
    [
        ("light", AhkFlowTheme.Theme.PaletteLight),
        ("dark", AhkFlowTheme.Theme.PaletteDark),
    ];

    // Backlog 247. Stops a later color edit from making text too hard to read. 4.5:1 is the
    // minimum for normal text in WCAG 2.1 AA.
    [Fact]
    public void EveryTextAndFillPair_ReadsAtLeastFourPointFiveToOne()
    {
        foreach ((string theme, Palette p) in Palettes)
        {
            (string Name, MudColor Text, MudColor Behind)[] pairs =
            [
                ("ink on page", p.TextPrimary, p.Background),
                ("ink on card", p.TextPrimary, p.Surface),
                ("muted on card", p.TextSecondary, p.Surface),
                ("muted on gray", p.TextSecondary, p.BackgroundGray),
                ("app bar", p.AppbarText, p.AppbarBackground),
                ("drawer", p.DrawerText, p.DrawerBackground),
                ("primary on page", p.Primary, p.Background),
                ("primary on card", p.Primary, p.Surface),
                ("secondary on page", p.Secondary, p.Background),
                ("tertiary on page", p.Tertiary, p.Background),
                ("error on card", p.Error, p.Surface),
                ("primary hover fill", p.PrimaryContrastText, new MudColor(p.PrimaryDarken)),
                ("secondary hover fill", p.SecondaryContrastText, new MudColor(p.SecondaryDarken)),
                ("tertiary hover fill", p.TertiaryContrastText, new MudColor(p.TertiaryDarken)),
                ("info fill", p.InfoContrastText, p.Info),
            ];

            foreach ((string name, MudColor text, MudColor behind) in pairs)
            {
                Contrast(text, behind).Should().BeGreaterThanOrEqualTo(4.5, $"{theme}: {name}");
            }
        }
    }

    private static double Contrast(MudColor one, MudColor other)
    {
        double a = Luminance(one);
        double b = Luminance(other);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(MudColor color) =>
        (0.2126 * Channel(color.R)) + (0.7152 * Channel(color.G)) + (0.0722 * Channel(color.B));

    private static double Channel(byte value)
    {
        double part = value / 255d;
        return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
    }
}
