using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 273. The look of the Hotkeys page depends on which rule wins between design-system.css, the page's
/// own stylesheet and MudBlazor's. Only a browser can prove that.
/// </summary>
[Collection(E2ECollectionA.Name)]
public sealed class HotkeysDesignFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    private const string Table = ".desktop-branch .hotkeys-grid";

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ActionChipsAndChosenCategory_StayReadable_InBothThemes()
    {
        await SeedAsync(
            Hotkey("Text", "F1").WithSendText("one"), Hotkey("Keys", "F2").WithSendKeys("^c"), Hotkey("Run", "F3"),
            Hotkey("Window", "F4").WithWindow(WindowOp.Minimize), Hotkey("Remap", "F5").WithRemap("F6"),
            Hotkey("Disable", "F7").WithDisable(), Hotkey("Raw", "F8").WithRawBody("MsgBox 1"));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator chips = page.Locator($"{Table} .action-chip-host .mud-chip-content");
        await Assertions.Expect(chips).ToHaveCountAsync(7);
        ILocator category = page.Locator(".desktop-branch .category-filter-strip button").First;

        foreach (string theme in new[] { "light", "dark" })
        {
            await UseThemeAsync(page, theme);
            foreach (ILocator chip in await chips.AllAsync())
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, $"{await chip.InnerTextAsync()} in {theme}");

            await category.ClickAsync();
            await Assertions.Expect(category).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(category).ToHaveCSSAsync("background-color", "rgb(76, 121, 57)");
            await Assertions.Expect(category).ToHaveCSSAsync("color", "rgb(255, 255, 255)");
            await category.ClickAsync();
            await Assertions.Expect(chips).ToHaveCountAsync(7);
        }
    }

    private static HotkeyBuilder Hotkey(string description, string key) =>
        new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithDescription(description).WithKey(key).WithRun("notepad.exe");

    private async Task SeedAsync(params HotkeyBuilder[] hotkeys)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Hotkeys.AddRange(hotkeys.Select(hotkey => hotkey.Build()));
        await db.SaveChangesAsync();
    }

    private Task<IBrowserContext> NewContextAsync(int width) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        await page.Locator($"{Table} button.open-full-editor").First.WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }

    private static async Task UseThemeAsync(IPage page, string theme)
    {
        ILocator root = page.Locator("[data-theme]");
        if (await root.GetAttributeAsync("data-theme") != theme)
            await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", theme);
    }
}
