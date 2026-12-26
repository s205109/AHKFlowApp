using MudBlazor;

namespace AHKFlowApp.UI.Blazor.Layout;

/// <summary>
/// The design system's colors, type, shadows and sizes, in the slots that MudBlazor has for them.
/// </summary>
/// <remarks>
/// The values come from <c>docs/design/DESIGN.md</c>, commit
/// 228a7feedf2957eafbf69fc30edb6fd48caff810 of the design-system repository. Values that MudBlazor
/// has no slot for are in <c>wwwroot/css/design-system.css</c>. One of them is the dark theme's
/// shadows, because MudBlazor has one set of shadows for both themes.
/// </remarks>
internal static class AhkFlowTheme
{
    private const string Shadow1 = "0 1px 2px rgba(15,20,16,0.10), 0 1px 3px rgba(15,20,16,0.06)";
    private const string Shadow2 = "0 2px 4px rgba(15,20,16,0.10), 0 3px 6px rgba(15,20,16,0.07)";
    private const string Shadow4 = "0 4px 10px rgba(15,20,16,0.11), 0 8px 18px rgba(15,20,16,0.08)";
    private const string Shadow8 = "0 8px 22px rgba(15,20,16,0.14), 0 16px 38px rgba(15,20,16,0.10)";

    internal static MudTheme Theme { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#4C7939",
            PrimaryDarken = "#3C5F2E",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#2A678C",
            SecondaryDarken = "#255B7B",
            SecondaryContrastText = "#FFFFFF",
            Tertiary = "#8C3A3A",
            TertiaryDarken = "#652A2A",
            TertiaryContrastText = "#FFFFFF",
            Info = "#2B6CB0",
            InfoDarken = "#1A4478",
            InfoContrastText = "#FFFFFF",
            Success = "#3D8B2E",
            SuccessDarken = "#235C18",
            SuccessContrastText = "#FFFFFF",
            Warning = "#C98B0D",
            WarningDarken = "#8F6007",
            WarningContrastText = "#FFFFFF",
            Error = "#C1423A",
            ErrorDarken = "#882B25",
            ErrorContrastText = "#FFFFFF",
            Dark = "#353A33",
            DarkContrastText = "#FFFFFF",
            TextPrimary = "#0F1410",
            AppbarText = "#0F1410",
            TextSecondary = "#4D544A",
            DrawerText = "#4D544A",
            ActionDefault = "#4D544A",
            DrawerIcon = "#676F64",
            TextDisabled = "rgba(15,20,16,0.38)",
            ActionDisabled = "rgba(15,20,16,0.38)",
            ActionDisabledBackground = "rgba(15,20,16,0.12)",
            Background = "#F6F8F5",
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            DrawerBackground = "#FFFFFF",
            BackgroundGray = "#EEF1EC",
            Divider = "#EEF1EC",
            LinesDefault = "#DDE4D9",
            LinesInputs = "#C6CEC2",
            TableLines = "rgba(15,20,16,0.09)",
            TableStriped = "rgba(15,20,16,0.02)",
            TableHover = "rgba(106,168,79,0.07)",
            GrayLighter = "#EEF1EC",
            GrayLight = "#DDE4D9",
            GrayDefault = "#A6AFA2",
            GrayDark = "#676F64",
            GrayDarker = "#353A33",
            OverlayDark = "rgba(33,33,33,0.498)",
            HoverOpacity = 0.10,
            RippleOpacity = 0,
            RippleOpacitySecondary = 0,
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#A0D18E",
            PrimaryDarken = "#3E632E",
            PrimaryContrastText = "#E6E9E4",
            Secondary = "#91C7E3",
            SecondaryDarken = "#1F4C66",
            SecondaryContrastText = "#E6E9E4",
            Tertiary = "#DDB5B2",
            TertiaryDarken = "#733838",
            TertiaryContrastText = "#E6E9E4",
            Info = "#4D8BD0",
            InfoDarken = "#2B6CB0",
            InfoContrastText = "#15201A",
            Success = "#5FB84A",
            SuccessDarken = "#3D8B2E",
            SuccessContrastText = "#15201A",
            Warning = "#DDA02E",
            WarningDarken = "#C98B0D",
            WarningContrastText = "#15201A",
            Error = "#E59B96",
            ErrorDarken = "#C1423A",
            ErrorContrastText = "#E6E9E4",
            Dark = "#2B2C34",
            DarkContrastText = "#E6E9E4",
            TextPrimary = "#E6E9E4",
            AppbarText = "#E6E9E4",
            TextSecondary = "#C0C3BE",
            DrawerText = "#C0C3BE",
            ActionDefault = "#C0C3BE",
            DrawerIcon = "#A5A9A1",
            TextDisabled = "rgba(230,233,228,0.30)",
            ActionDisabled = "rgba(230,233,228,0.30)",
            ActionDisabledBackground = "rgba(230,233,228,0.12)",
            Background = "#32333D",
            Surface = "#37373F",
            AppbarBackground = "#37373F",
            DrawerBackground = "#37373F",
            BackgroundGray = "#2B2C34",
            Divider = "rgba(255,255,255,0.12)",
            LinesDefault = "#474B44",
            LinesInputs = "#7B7F77",
            TableLines = "rgba(255,255,255,0.12)",
            TableStriped = "rgba(255,255,255,0.03)",
            TableHover = "rgba(116,184,92,0.10)",
            GrayLighter = "#C0C3BE",
            GrayLight = "#A5A9A1",
            GrayDefault = "#5C6058",
            GrayDark = "#37373F",
            GrayDarker = "#2B2C34",
            OverlayDark = "rgba(33,33,33,0.498)",
            HoverOpacity = 0.10,
            RippleOpacity = 0,
            RippleOpacitySecondary = 0,
        },
        Typography = new Typography
        {
            Default = Text<DefaultTypography>("0.875rem", "400", "1.4286", "0.01em"), // 14px
            H1 = Text<H1Typography>("2.4375rem", "300", "1.15", "-0.02em"), // 39px
            H2 = Text<H2Typography>("1.9375rem", "400", "1.2", "-0.015em"), // 31px
            H3 = Text<H3Typography>("1.5625rem", "500", "1.25", "-0.005em"), // 25px
            H4 = Text<H4Typography>("1.25rem", "500", "1.3", "0"), // 20px
            H5 = Text<H5Typography>("1rem", "600", "1.4", "0.01em"), // 16px
            H6 = Text<H6Typography>("0.875rem", "600", "1.45", "0.02em"), // 14px
            Subtitle1 = Text<Subtitle1Typography>("1.125rem", "400", "1.55", "0"), // 18px
            Subtitle2 = Text<Subtitle2Typography>("0.875rem", "500", "1.5", "0.01em"), // 14px
            Body1 = Text<Body1Typography>("1rem", "400", "1.6", "0"), // 16px
            Body2 = Text<Body2Typography>("0.875rem", "400", "1.4286", "0.01em"), // 14px
            Button = Text<ButtonTypography>("0.875rem", "500", "1.4", "0.01em"), // 14px
            Caption = Text<CaptionTypography>("0.75rem", "400", "1.45", "0.02em"), // 12px
            Overline = Text<OverlineTypography>("0.75rem", "600", "1.4", "0.07em", "uppercase"), // 12px
        },
        Shadows = new Shadow
        {
            // One entry for each of MudBlazor's levels, 0 to 25.
            Elevation =
            [
                "none", Shadow1, Shadow2, Shadow2, Shadow4, Shadow4, Shadow4, Shadow4,
                .. Enumerable.Repeat(Shadow8, 18),
            ],
        },
        // Written out, so a MudBlazor upgrade cannot change them.
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "4px",
            DrawerWidthLeft = "240px",
            DrawerWidthRight = "240px",
            // The design says 56px. That is a layout change, so it comes with the new app bar (A2).
            AppbarHeight = "64px",
        },
        ZIndex = new ZIndex
        {
            Drawer = 1100,
            Popover = 1200,
            AppBar = 1300,
            Dialog = 1400,
            Snackbar = 1500,
            Tooltip = 1600,
        },
    };

    // Sets every property, because MudBlazor's own value stays in a property that is left out.
    private static T Text<T>(string size, string weight, string lineHeight, string letterSpacing,
        string transform = "none")
        where T : BaseTypography, new() => new()
        {
            FontFamily = ["Roboto", "Helvetica", "Arial", "sans-serif"],
            FontSize = size,
            FontWeight = weight,
            LineHeight = lineHeight,
            LetterSpacing = letterSpacing,
            TextTransform = transform,
        };
}
