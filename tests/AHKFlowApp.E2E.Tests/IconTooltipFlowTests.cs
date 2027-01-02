using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 277. One label shows the name of the icon button that has the mouse or the keyboard focus. A script moves
/// it, and only a browser has a mouse, a focus and a place for it.
/// </summary>
[Collection(E2ECollectionC.Name)]
public sealed class IconTooltipFlowTests(StackFixtureC fixture) : IAsyncLifetime
{
    private const string Row = ".desktop-branch .hotkeys-grid tbody tr";

    // The place of the label beside its button, in px.
    private const string MeasureScript =
        """
        button => {
            const box = button.getBoundingClientRect();
            const label = document.querySelector('.icon-tooltip').getBoundingClientRect();
            return {
                above: box.top - label.bottom,
                below: label.top - box.bottom,
                center: Math.abs((box.left + box.right - label.left - label.right) / 2),
                edge: Math.min(label.left, label.top, document.documentElement.clientWidth - label.right, innerHeight - label.bottom),
            };
        }
        """;

    private const string LookScript =
        """
        label => {
            const style = getComputedStyle(label);
            return ['color', 'backgroundColor', 'fontFamily', 'fontSize', 'fontWeight', 'lineHeight', 'letterSpacing',
                'padding', 'borderRadius', 'boxShadow', 'textTransform'].map(name => `${name}: ${style[name]}`);
        }
        """;

    private sealed class Place
    {
        public double Above { get; init; }

        public double Below { get; init; }

        public double Center { get; init; }

        public double Edge { get; init; }
    }

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task RowButton_WithTheTabKey_ShowsItsShortName_AndEscapeHidesIt()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280);
        IPage page = await OpenHotkeysAsync(ctx, count: 2);
        ILocator label = page.Locator(".icon-tooltip");
        ILocator row = page.Locator(Row, new() { HasTextString = "Hotkey 01" });
        ILocator other = page.Locator(Row, new() { HasTextString = "Hotkey 02" });
        ILocator history = row.Locator("button.show-history");
        ILocator delete = row.Locator("button.delete");
        ILocator editor = other.Locator("button.open-full-editor");

        // The mouse rests on a button all the time. The last thing that the owner did decides.
        await editor.HoverAsync(new() { Position = new() { X = 3, Y = 18 } });
        await Assertions.Expect(label).ToHaveTextAsync("Open the full editor");
        await row.Locator("input[type=checkbox]").FocusAsync();
        await KeyboardAccessFlowTests.TabToAsync(page, history);
        await Assertions.Expect(label).ToHaveTextAsync("History");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(delete).ToBeFocusedAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
        await Assertions.Expect(label).ToBeVisibleAsync();
        await Assertions.Expect(label).ToHaveCountAsync(1);
        await Assertions.Expect(delete).ToHaveAccessibleNameAsync("Delete Hotkey 01");

        Place place = await PlaceOfAsync(delete);
        place.Above.Should().BeApproximately(10, 0.6);
        place.Center.Should().BeLessThan(1);

        // A finger that scrolls is not a move of the mouse.
        await editor.EvaluateAsync("button => button.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, pointerType: 'touch', screenX: 1 }))");
        await Assertions.Expect(label).ToHaveTextAsync("Delete");

        // A move inside the button that has the mouse already. It stays beside the icon, so only pointermove reports it.
        LocatorBoundingBoxResult box = (await editor.BoundingBoxAsync())!;
        await page.Mouse.MoveAsync(box.X + 5, box.Y + 18);
        await Assertions.Expect(label).ToHaveTextAsync("Open the full editor");

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(label).ToBeHiddenAsync();
        await Assertions.Expect(delete).ToBeFocusedAsync();

        // Escape also stops a label that is about to show.
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(history).ToBeFocusedAsync();
        await page.WaitForTimeoutAsync(800);
        await Assertions.Expect(label).ToBeHiddenAsync();

        await other.Locator("button.delete").HoverAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
    }

    [Fact]
    public async Task Mouse_ShowsTheName_UntilItLeaves_AlsoAfterAClickAndADialog()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280);
        IPage page = await OpenHotkeysAsync(ctx, count: 2);
        ILocator label = page.Locator(".icon-tooltip");
        ILocator editor = page.Locator(Row).First.Locator("button.open-full-editor");
        ILocator delete = page.Locator(Row).First.Locator("button.delete");

        double delay = await delete.EvaluateAsync<double>(
            """
            button => new Promise(resolve => {
                const label = document.querySelector('.icon-tooltip');
                new MutationObserver((_, self) => {
                    if (!label.hidden) { self.disconnect(); resolve(performance.now() - window.entered); }
                }).observe(label, { attributes: true });
                button.addEventListener('pointerover', () => window.entered = performance.now(), { once: true });
                button.dispatchEvent(new PointerEvent('pointerover', { bubbles: true, pointerType: 'mouse' }));
            })
            """);
        delay.Should().BeInRange(395, 700);
        await page.Mouse.MoveAsync(5, 5);
        await Assertions.Expect(label).ToBeHiddenAsync();

        await delete.HoverAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
        await page.Mouse.MoveAsync(5, 5);
        await Assertions.Expect(label).ToBeHiddenAsync();

        await editor.ClickAsync();
        ILocator dialog = page.Locator(".hotkey-edit-dialog");
        await dialog.Locator("input[data-test=\"description-input\"]").ClickAsync();
        await page.Keyboard.TypeAsync("x");
        await dialog.Locator("button.cancel-edit").HoverAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Close without saving");
        (await label.EvaluateAsync<bool>(
            "label => +getComputedStyle(label).zIndex > +getComputedStyle(document.querySelector('.mud-dialog-container')).zIndex"))
            .Should().BeTrue("the label stands above a dialog");
        await dialog.Locator("button.cancel-edit").ClickAsync();
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await page.Mouse.MoveAsync(5, 5);
        await Assertions.Expect(editor).ToBeFocusedAsync();
        await page.WaitForTimeoutAsync(800);
        await Assertions.Expect(label).ToBeHiddenAsync();
    }

    [Fact]
    public async Task AppBar_ShowsTheNameBelow_FollowsTheState_AndLeavesEscapeToThePhoneMenu()
    {
        await using IBrowserContext ctx = await NewContextAsync(375);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        ILocator label = page.Locator(".icon-tooltip");
        ILocator menu = page.Locator("header button.drawer-toggle");

        await KeyboardAccessFlowTests.TabToAsync(page, menu);
        await Assertions.Expect(label).ToHaveTextAsync("Open navigation menu");
        Place place = await PlaceOfAsync(menu);
        place.Below.Should().BeApproximately(10, 0.6, "there is no room above the bar");
        place.Edge.Should().BeApproximately(8, 0.6, "the label stays inside the window");

        // A window with no room above the button and none below it.
        await page.SetViewportSizeAsync(375, 70);
        await page.WaitForTimeoutAsync(300);
        await Assertions.Expect(label).ToBeVisibleAsync();
        (await PlaceOfAsync(menu)).Edge.Should().BeApproximately(8, 0.6, "the label covers a part of the button, but it is not cut off");
        await page.SetViewportSizeAsync(375, 900);

        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(label).ToHaveTextAsync("Close navigation menu");
        await Assertions.Expect(label).ToBeVisibleAsync();

        ILocator link = page.Locator("a.mud-nav-link").First;
        await KeyboardAccessFlowTests.TabToAsync(page, link);
        await page.Keyboard.PressAsync("Shift+Tab");
        await page.Locator("header button.dark-mode-toggle").FocusAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Switch to dark mode");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(menu).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(menu).ToBeFocusedAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Open navigation menu");

        // A click with the mouse on the button that has the keyboard focus already.
        await menu.ClickAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Close navigation menu");
        await page.Mouse.MoveAsync(340, 600);
        await Assertions.Expect(menu).ToBeFocusedAsync();
        await Assertions.Expect(label).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Label_WhileThePageScrollsOrGetsSmaller_StaysAtItsButton()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280, height: 450);
        IPage page = await OpenHotkeysAsync(ctx, count: 10);
        ILocator label = page.Locator(".icon-tooltip");
        ILocator delete = page.Locator(Row).Nth(3).Locator("button.delete");

        // The mouse rests in the same column, so the scroll puts other buttons under it.
        await delete.ScrollIntoViewIfNeededAsync();
        await delete.HoverAsync();
        await Assertions.Expect(label).ToBeVisibleAsync();

        // Without a focus the label is for the button that the scroll puts under the mouse. A row is 45px high.
        await page.Mouse.WheelAsync(0, 45);
        await page.WaitForTimeoutAsync(800);
        await Assertions.Expect(label).ToBeVisibleAsync();
        (await PlaceOfAsync(page.Locator(Row).Nth(4).Locator("button.delete"))).Above.Should().BeApproximately(10, 0.6, "that button is under the mouse");
        await page.Mouse.WheelAsync(0, -45);
        await page.WaitForTimeoutAsync(300);

        // With a focus the label stays there.
        await page.Locator(Row).Nth(3).Locator("button.show-history").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(delete).ToBeFocusedAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
        await Assertions.Expect(label).ToBeVisibleAsync();
        double top = (await delete.BoundingBoxAsync())!.Y;

        await page.Mouse.WheelAsync(0, 45);
        await page.WaitForTimeoutAsync(800);
        ((await delete.BoundingBoxAsync())!.Y - top).Should().BeLessThan(-40, "the page scrolled");
        await Assertions.Expect(label).ToBeVisibleAsync();
        (await PlaceOfAsync(delete)).Above.Should().BeApproximately(10, 0.6);

        await page.SetViewportSizeAsync(1000, 450);
        await page.WaitForTimeoutAsync(300);
        (await PlaceOfAsync(delete)).Above.Should().BeApproximately(10, 0.6);
        (await PlaceOfAsync(delete)).Center.Should().BeLessThan(1);

        // The whole button goes under the app bar, and comes back.
        await page.Mouse.MoveAsync(500, 440);
        await ScrollToAsync(delete, await BarBottomAsync(page) - 40);
        await Assertions.Expect(label).ToBeHiddenAsync();
        await ScrollToAsync(delete, 200);
        await Assertions.Expect(label).ToBeVisibleAsync();

        await delete.EvaluateAsync("button => button.remove()");
        await Assertions.Expect(label).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Label_WhileOnlyAPartOfItsButtonIsInView_Shows()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280, height: 450);
        IPage page = await OpenHotkeysAsync(ctx, count: 10);
        ILocator label = page.Locator(".icon-tooltip");
        ILocator delete = page.Locator(Row).Nth(3).Locator("button.delete");
        double bar = await BarBottomAsync(page);

        // Under the app bar: 12px of the button are in view, and its center is not.
        LocatorBoundingBoxResult box = await ScrollToAsync(delete, bar - 24);
        float middle = box.X + (box.Width / 2);
        await page.Mouse.MoveAsync(middle, (float)bar + 6);
        await Assertions.Expect(label).ToBeVisibleAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
        await page.Mouse.MoveAsync(5, 440);
        await Assertions.Expect(label).ToBeHiddenAsync();

        // The same at the lower edge of the window.
        await ScrollToAsync(delete, 200);
        await page.SetViewportSizeAsync(1280, 212);
        await page.Mouse.MoveAsync(middle, 206);
        await Assertions.Expect(label).ToBeVisibleAsync();
        await page.Mouse.MoveAsync(5, 5);
        await Assertions.Expect(label).ToBeHiddenAsync();
        await page.SetViewportSizeAsync(1280, 450);

        // The keyboard focus shows the name too, while a part of the button is in view.
        await ScrollToAsync(delete, 200);
        await page.Locator(Row).Nth(3).Locator("button.show-history").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(delete).ToBeFocusedAsync();
        await Assertions.Expect(label).ToBeVisibleAsync();
        await ScrollToAsync(delete, bar - 24);
        await page.WaitForTimeoutAsync(300);
        await Assertions.Expect(label).ToBeVisibleAsync();

        // No part of the button is in view, so there is nothing to name.
        await ScrollToAsync(delete, bar - 40);
        await Assertions.Expect(label).ToBeHiddenAsync();

        // Only a corner is in view, as under the bar and beside the edge of a table that scrolls. The center and the
        // middle of each side are covered then. The focus is still on the button, and the mouse is away.
        box = await ScrollToAsync(delete, 200);
        await Assertions.Expect(label).ToBeVisibleAsync();
        float[] center = [box.X + (box.Width / 2), box.Y + (box.Height / 2)];
        await page.EvaluateAsync(
            """
            ([x, y]) => {
                for (const size of [`width:${x + 2}px;height:100vh`, `width:100vw;height:${y + 2}px`]) {
                    const cover = document.createElement('div');
                    cover.style.cssText = `position:fixed;left:0;top:0;z-index:2000;${size}`;
                    document.body.append(cover);
                }
            }
            """, center);
        await page.WaitForTimeoutAsync(300);
        await Assertions.Expect(label).ToBeVisibleAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");

        // The mouse alone shows it there too.
        await delete.BlurAsync();
        await Assertions.Expect(label).ToBeHiddenAsync();
        await page.Mouse.MoveAsync(center[0] + 8, center[1] + 8);
        await Assertions.Expect(label).ToBeVisibleAsync();
        await Assertions.Expect(label).ToHaveTextAsync("Delete");
    }

    [Fact]
    public async Task Label_LooksLikeMudTooltip_InBothThemes_AndAFingerDoesNotShowIt()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator label = page.Locator(".icon-tooltip");
        ILocator theme = page.Locator("header button.dark-mode-toggle");
        foreach (string name in new[] { "light", "dark" })
        {
            await PageTheme.UseAsync(page, name);
            await page.Locator("button.kind-legend-help").HoverAsync();
            ILocator tooltip = page.Locator(".mud-popover-open.mud-tooltip");
            await Assertions.Expect(tooltip).ToBeVisibleAsync();
            string[] expected = await tooltip.EvaluateAsync<string[]>(LookScript);
            await theme.HoverAsync();
            await Assertions.Expect(label).ToBeVisibleAsync();
            (await label.EvaluateAsync<string[]>(LookScript)).Should().Equal(expected);
            await page.Mouse.MoveAsync(600, 700);
        }

        await Assertions.Expect(label).ToBeHiddenAsync();
        await theme.EvaluateAsync("button => button.dispatchEvent(new PointerEvent('pointerover', { bubbles: true, pointerType: 'touch' }))");
        await page.WaitForTimeoutAsync(800);
        await Assertions.Expect(label).ToBeHiddenAsync();
    }

    private static Task<Place> PlaceOfAsync(ILocator button) => button.EvaluateAsync<Place>(MeasureScript);

    private static Task<double> BarBottomAsync(IPage page) =>
        page.Locator("header").EvaluateAsync<double>("bar => bar.getBoundingClientRect().bottom");

    // Scrolls the page until the top of the button is at this height in the window.
    private static async Task<LocatorBoundingBoxResult> ScrollToAsync(ILocator button, double top)
    {
        await button.EvaluateAsync(
            "(button, top) => window.scrollBy({ top: button.getBoundingClientRect().top - top, behavior: 'instant' })", top);
        LocatorBoundingBoxResult box = (await button.BoundingBoxAsync())!;
        ((double)box.Y).Should().BeApproximately(top, 1, "the page can scroll that far");
        return box;
    }

    private Task<IBrowserContext> NewContextAsync(int width, int height = 900) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });

    private async Task<IPage> OpenHotkeysAsync(IBrowserContext ctx, int count)
    {
        await using (AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope())
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Hotkeys.AddRange(Enumerable.Range(1, count).Select(number => new HotkeyBuilder()
                .WithOwner(TestAuthHandler.TestOwnerOid).WithDescription($"Hotkey {number:00}").WithKey($"F{number}").WithRun("notepad.exe").Build()));
            await db.SaveChangesAsync();
        }

        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        await page.Locator($"{Row} button.open-full-editor").First.WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }
}
