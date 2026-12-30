using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 265. The look of a field and of a table on Known shortcuts. It depends on which rule wins
/// between design-system.css and MudBlazor's own stylesheet, so only a browser can prove it.
/// </summary>
[Collection(E2ECollectionD.Name)]
public sealed class KnownShortcutsDesignFlowTests(StackFixtureD fixture) : IAsyncLifetime
{
    private const string Search = "input[data-test=\"known-shortcut-search\"]";

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Fields_HaveABorderARingAndALabel_InBothThemes()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280, 900);
        IPage page = await OpenAsync(ctx);
        await page.ClickAsync("button.add-known-shortcut");
        ILocator boxes = page.Locator(".bordered-field .mud-input-outlined");
        await Assertions.Expect(boxes).ToHaveCountAsync(5);
        ILocator usedBy = page.Locator("input[data-test=\"known-shortcut-usedby-input\"]");
        ILocator field = page.Locator(".bordered-field", new() { Has = usedBy });
        ILocator label = field.Locator(".mud-input-label");
        ILocator border = field.Locator(".mud-input-outlined-border");

        foreach (string theme in new[] { "light", "dark" })
        {
            if (theme == "dark") await page.ClickAsync("header button.dark-mode-toggle");
            await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", theme);
            await page.Mouse.MoveAsync(0, 0);

            for (int i = 0; i < 5; i++)
                (await boxes.Nth(i).BoundingBoxAsync())!.Height.Should().BeApproximately(40, 0.1f, $"field {i}");

            (await RenderedContrast.OfPlaceholderAsync(page.Locator(Search))).Should().BeGreaterThanOrEqualTo(4.5, theme);

            // The field is empty, and its label still stands in the border.
            LocatorBoundingBoxResult box = (await field.Locator(".mud-input").BoundingBoxAsync())!;
            LocatorBoundingBoxResult text = (await label.BoundingBoxAsync())!;
            text.Y.Should().BeLessThan(box.Y);
            (text.Y + text.Height).Should().BeGreaterThan(box.Y);

            await usedBy.FocusAsync();
            await Assertions.Expect(border).ToHaveCSSAsync("outline-style", "solid");
            await Assertions.Expect(border).ToHaveCSSAsync("outline-width", "2px");
            await Assertions.Expect(border).ToHaveCSSAsync("outline-offset", "2px");
            await Assertions.Expect(label).ToHaveCSSAsync(
                "color", theme == "light" ? "rgb(42, 103, 140)" : "rgb(145, 199, 227)");
            (await RenderedContrast.OfAsync(label)).Should().BeGreaterThanOrEqualTo(4.5, theme);
            (await RenderedContrast.RingOfAsync(border)).Should().BeGreaterThanOrEqualTo(3, theme);
            await usedBy.BlurAsync();
        }

        await page.SetViewportSizeAsync(375, 812);
        LocatorBoundingBoxResult panel = (await page.Locator(".mud-paper-outlined").BoundingBoxAsync())!;
        foreach (string key in new[] { "ctrl", "alt", "shift", "win" })
        {
            LocatorBoundingBoxResult check =
                (await page.Locator(".mud-checkbox", new() { Has = page.Locator($"[data-test=\"{key}-checkbox\"]") }).BoundingBoxAsync())!;
            (check.X + check.Width).Should().BeLessThanOrEqualTo(panel.X + panel.Width, key);
        }
    }

    private Task<IBrowserContext> NewContextAsync(int width, int height) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        await page.Locator(".desktop-branch button.ignore-use").First.WaitForAsync();
        return page;
    }
}
