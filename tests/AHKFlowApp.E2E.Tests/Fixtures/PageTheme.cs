using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>Switches the open page to the light or the dark theme.</summary>
internal static class PageTheme
{
    internal static async Task UseAsync(IPage page, string theme)
    {
        ILocator root = page.Locator("[data-theme]");
        if (await root.GetAttributeAsync("data-theme") != theme)
            await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", theme);
    }
}
