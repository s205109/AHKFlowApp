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
/// Backlog 280. The look and the focus of the Hotstrings page depend on which stylesheet wins and on what the
/// browser does with the focus. Only a browser can prove that.
/// </summary>
[Collection(E2ECollectionA.Name)]
public sealed class HotstringsDesignFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    private const string Table = ".desktop-branch .hotstrings-grid";

    // The color that the browser makes of a variable, in the theme that is on.
    private const string ColorOfVariable =
        """
        name => {
            const probe = document.querySelector('[data-theme]').appendChild(document.createElement('div'));
            probe.style.backgroundColor = `var(${name})`;
            const color = getComputedStyle(probe).backgroundColor;
            probe.remove();
            return color;
        }
        """;

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task KindChips_StayReadable_InBothThemes_AndTheKindCellTellsItsMeaning()
    {
        await SeedAsync(
            Hotstring("text"),
            Hotstring("now").WithKind(HotstringKind.DateTime).WithDateTimeFormat("yyyy-MM-dd").WithEndingCharacterRequired(false)
                .WithTriggerInsideWord(true).WithCaseSensitive(true).WithContext(WindowMatchType.Executable, "notepad.exe"),
            Hotstring("macro").WithKind(HotstringKind.Macro),
            Hotstring("raw", ":*:raw::one").WithKind(HotstringKind.Raw));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator chips = page.Locator($"{Table} .kind-chip-host .mud-chip-content");
        await Assertions.Expect(chips).ToHaveCountAsync(4);

        foreach (string theme in new[] { "light", "dark" })
        {
            await PageTheme.UseAsync(page, theme);
            foreach (ILocator chip in await chips.AllAsync())
            {
                string what = $"{await chip.InnerTextAsync()} in {theme}";
                await page.Locator("h1").HoverAsync();
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, what);
                await chip.HoverAsync();
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, $"{what}, with the mouse on the row");
            }

            await Assertions.Expect(page.Locator($"{Table} .kind-chip--text"))
                .ToHaveCSSAsync("background-color", await ColorOfAsync(page, "--mud-palette-background-gray"));
        }

        // A key puts the browser in keyboard mode, so the focus that follows shows its ring.
        ILocator cell = Row(page, "now").Locator(".kind-cell");
        ILocator meaning = page.Locator(".mud-popover-open", new() { HasTextString = "Only in" });
        await page.Locator("h1").HoverAsync();
        await Assertions.Expect(meaning).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Tab");
        await cell.FocusAsync();
        await Assertions.Expect(cell).ToHaveCSSAsync("outline-style", "solid");
        await Assertions.Expect(cell).ToHaveCSSAsync("outline-width", "2px");
        await Assertions.Expect(meaning).ToBeVisibleAsync();
    }

    private static Task<string> ColorOfAsync(IPage page, string variable) => page.EvaluateAsync<string>(ColorOfVariable, variable);

    private static ILocator Row(IPage page, string trigger) =>
        page.Locator($"{Table} tbody tr", new() { Has = page.GetByText(trigger, new() { Exact = true }) });

    private static HotstringBuilder Hotstring(string trigger, string replacement = "by the way") =>
        new HotstringBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithTrigger(trigger).WithReplacement(replacement)
            .WithTriggerInsideWord(false);

    private async Task SeedAsync(params HotstringBuilder[] hotstrings)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Hotstrings.AddRange(hotstrings.Select(hotstring => hotstring.Build()));
        await db.SaveChangesAsync();
    }

    private Task<IBrowserContext> NewContextAsync(int width) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        await page.Locator($"{Table} button.delete").First.WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }
}
