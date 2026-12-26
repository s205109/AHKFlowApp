using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 253. The bar and the two forms of the menu. MudBlazor decides them when the app runs, from
/// the width of the window, so only a browser can prove them.
/// </summary>
[Collection(E2ECollectionA.Name)]
public sealed class ShellFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    // Records the class of each drawer from the first moment of the page: a drawer that appears, also
    // inside another element that appears, and each later change of its class.
    private const string RecordDrawerClasses =
        """
        window.drawerClasses = [];
        const record = drawer => window.drawerClasses.push(drawer.getAttribute('class'));
        new MutationObserver(mutations => {
            for (const mutation of mutations) {
                if (mutation.type === 'attributes') {
                    if (mutation.target.classList.contains('mud-drawer')) record(mutation.target);
                    continue;
                }

                for (const node of mutation.addedNodes) {
                    if (node.nodeType !== Node.ELEMENT_NODE) continue;
                    if (node.matches('.mud-drawer')) record(node);
                    node.querySelectorAll('.mud-drawer').forEach(record);
                }
            }
        }).observe(document, { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
        """;

    private static readonly (int Width, int Height)[] WindowSizes =
    [
        (375, 812), (768, 1024), (1440, 900), (320, 640),
        // Two phones on their side.
        (568, 320), (844, 390),
    ];

    private static readonly string[] PageNames =
    [
        "Home", "Hotstrings", "Hotkeys", "Categories", "Known shortcuts", "Profiles", "Downloads",
        "Health", "Recycle Bin", "Settings", "Changelog",
    ];

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // MudBlazor makes the bar lower on a phone, and draws the menu over the full height of the
    // window. The design has a bar of 56px at every size, with the menu under it.
    [Fact]
    public async Task Bar_AtEveryWindowSize_Is56PxHighAndFits()
    {
        await using IBrowserContext ctx = await NewContextAsync(375, 812);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");

        foreach ((int width, int height) in WindowSizes)
        {
            await page.SetViewportSizeAsync(width, height);
            string size = $"in a window of {width}x{height}";

            Box bar = await BoxOfAsync(page.Locator("header"));
            bar.Top.Should().Be(0, $"the bar {size}");
            bar.Height.Should().Be(56, $"the height of the bar {size}");
            bar.Width.Should().Be(width, $"the width of the bar {size}");

            double pageStart = await page.Locator(".mud-main-content").EvaluateAsync<double>(
                "el => el.getBoundingClientRect().top + parseFloat(getComputedStyle(el).paddingTop)");
            pageStart.Should().Be(56, $"the start of the page {size}");
        }

        await AssertCornerAndBarTextAsync(page);

        foreach ((int width, int height) in WindowSizes)
        {
            await page.SetViewportSizeAsync(width, height);
            ILocator menu = await OpenMenuAsync(page, width);

            string size = $"in a window of {width}x{height}";
            Box box = await BoxWhenAsync(menu, b => b.Top == 56 && b.Bottom == height);
            box.Top.Should().Be(56, $"the top of the menu {size}");
            box.Bottom.Should().Be(height, $"the bottom of the menu {size}");

            if (height < 400)
            {
                ILocator changelog = menu.GetByRole(AriaRole.Link, new() { Name = "Changelog", Exact = true });
                await changelog.ScrollIntoViewIfNeededAsync();
                await Assertions.Expect(changelog).ToBeInViewportAsync(new() { Ratio = 1 });
            }
        }
    }

    // The layout swaps two drawers at 600px. The wrong one must never show, and the page must not
    // keep a menu or a dark layer that belongs to the other form.
    [Fact]
    public async Task Menu_WhenTheWindowChanges_KeepsTheRightForm()
    {
        await AssertFirstLoadShowsOnlyAsync(599, "mud-drawer-temporary");
        await AssertFirstLoadShowsOnlyAsync(600, "mud-drawer-mini");

        await using IBrowserContext ctx = await NewContextAsync(768, 1024);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");
        ILocator main = page.Locator(".mud-main-content");
        ILocator toggle = page.Locator("header button.drawer-toggle");

        await AssertPageMarginAsync(page, main, "189px");

        // The open menu shows the names, so it has no tooltip.
        ILocator hotkeys = page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = "Hotkeys", Exact = true });
        ILocator tooltip = page.Locator(".mud-popover-open.mud-tooltip");
        await hotkeys.HoverAsync();
        await page.WaitForTimeoutAsync(500);
        await Assertions.Expect(tooltip).ToHaveCountAsync(0);

        await toggle.ClickAsync();
        await AssertPageMarginAsync(page, main, "72px");

        // A folded link shows only its icon. A screen reader still gets its page name.
        foreach (string name in PageNames)
        {
            await Assertions.Expect(page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = name, Exact = true }))
                .ToHaveCountAsync(1);
        }

        await hotkeys.HoverAsync();
        await Assertions.Expect(tooltip).ToHaveTextAsync("Hotkeys");

        // A folded menu stays folded after the window was a phone.
        await page.SetViewportSizeAsync(599, 1024);
        await AssertPageMarginAsync(page, main, "0px");
        await page.SetViewportSizeAsync(600, 1024);
        await AssertPageMarginAsync(page, main, "72px");

        // An open phone menu does not come back.
        await page.SetViewportSizeAsync(599, 1024);
        await AssertPageMarginAsync(page, main, "0px");
        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(page.Locator(".mud-overlay-drawer")).ToBeVisibleAsync();

        await page.SetViewportSizeAsync(600, 1024);
        await AssertPageMarginAsync(page, main, "72px");
        await page.SetViewportSizeAsync(599, 1024);
        await AssertPageMarginAsync(page, main, "0px");

        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(page.Locator(".mud-drawer")).ToContainClassAsync("mud-drawer--closed");
        await Assertions.Expect(page.Locator(".mud-overlay-drawer:visible")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task PhoneMenu_ByKeyboard_KeepsTheFocusInReach()
    {
        await using IBrowserContext ctx = await NewContextAsync(375, 812);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator toggle = page.Locator("header button.drawer-toggle");
        ILocator menu = page.Locator(".mud-drawer");
        ILocator title = page.Locator("h1");
        ILocator mainContent = page.Locator("#main-content");
        await Assertions.Expect(title).ToHaveTextAsync("Hotstrings");

        await AssertTabNeverReachesAsync(page, ".mud-drawer", "a closed menu");

        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await AssertTabNeverReachesAsync(page, "#main-content", "the page behind an open menu");

        await page.Keyboard.PressAsync("Escape");
        await AssertMenuClosedAsync(toggle, menu);
        await Assertions.Expect(toggle).ToBeFocusedAsync();

        // A tap on the empty part of the bar leaves the focus on no control. Escape must still work.
        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Locator("header").ClickAsync(new() { Position = new() { X = 200, Y = 2 } });
        await Assertions.Expect(toggle).Not.ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await AssertMenuClosedAsync(toggle, menu);
        await Assertions.Expect(toggle).ToBeFocusedAsync();

        // The dark layer starts under the bar, so the buttons of the bar keep working.
        await toggle.ClickAsync();
        ILocator overlay = page.Locator(".mud-overlay-drawer");
        await Assertions.Expect(overlay).ToHaveCSSAsync("top", "56px");
        await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", "dark");
        await page.Mouse.ClickAsync(300, 400);
        await AssertMenuClosedAsync(toggle, menu);

        // A click on a link closes the menu, and the new title gets the focus.
        await toggle.ClickAsync();
        await menu.GetByRole(AriaRole.Link, new() { Name = "Profiles", Exact = true }).ClickAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Profiles");
        await Assertions.Expect(title).ToBeFocusedAsync();
        await AssertMenuClosedAsync(toggle, menu);

        // So does Back, and the page behind the menu must be free before the title takes the focus.
        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await page.GoBackAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Hotstrings");
        await Assertions.Expect(title).ToBeFocusedAsync();
        await AssertMenuClosedAsync(toggle, menu);

        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Locator("button.skip-link").FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await AssertMenuClosedAsync(toggle, menu);
        await Assertions.Expect(mainContent).ToBeFocusedAsync();
    }

    // From 768px the corner of the bar is as wide as the menu under it, open and folded. The greeting
    // and the name of the environment show above 900px only.
    private static async Task AssertCornerAndBarTextAsync(IPage page)
    {
        ILocator corner = page.Locator(".brand-corner");
        ILocator menu = page.Locator(".mud-drawer");
        ILocator toggle = page.Locator("header button.drawer-toggle");
        ILocator title = page.Locator("[data-test=\"app-title\"]");

        foreach ((int width, int height) in new[] { (768, 1024), (1440, 900) })
        {
            await page.SetViewportSizeAsync(width, height);
            await page.Locator(".mud-drawer.mud-drawer-mini").WaitForAsync(new() { State = WaitForSelectorState.Attached });

            // Open, then folded, then open again for the next size.
            foreach (int menuRight in new[] { 189, 72 })
            {
                string size = $"at {width}px with a menu of {menuRight}px";
                (await BoxWhenAsync(menu, b => b.Right == menuRight)).Right.Should().Be(menuRight, $"the menu {size}");
                (await BoxWhenAsync(corner, b => b.Right == menuRight)).Right.Should().Be(menuRight, $"the corner {size}");
                await Assertions.Expect(title).ToHaveTextAsync("AHKFlowApp");
                await toggle.ClickAsync();
            }
        }

        ILocator greeting = page.Locator("header .greeting");
        ILocator environment = page.Locator("header .environment-label");
        await page.SetViewportSizeAsync(901, 900);
        await Assertions.Expect(greeting).ToBeVisibleAsync();
        await Assertions.Expect(environment).ToBeVisibleAsync();
        await Assertions.Expect(environment).ToHaveTextAsync("E2E");
        await page.SetViewportSizeAsync(900, 900);
        await Assertions.Expect(greeting).ToBeHiddenAsync();
        await Assertions.Expect(environment).ToBeHiddenAsync();
    }

    private Task<IBrowserContext> NewContextAsync(int width, int height) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });

    private async Task AssertFirstLoadShowsOnlyAsync(int width, string form)
    {
        await using IBrowserContext ctx = await NewContextAsync(width, 900);
        await ctx.AddInitScriptAsync(RecordDrawerClasses);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");
        await page.Locator(".mud-drawer").WaitForAsync(new() { State = WaitForSelectorState.Attached });

        // A wrong form, or a menu that closes by itself, comes shortly after the first render.
        await page.WaitForTimeoutAsync(500);
        string[] classes = await page.EvaluateAsync<string[]>("window.drawerClasses");

        classes.Should().NotBeEmpty($"the page at {width}px has a menu");
        classes.Should().OnlyContain(c => c.Split(' ', StringSplitOptions.None).Contains(form),
            $"the page at {width}px must show only that form, also while it loads");
        if (form == "mud-drawer-mini")
        {
            classes.Should().NotContain(c => c.Contains("mud-drawer--closed"),
                $"the menu at {width}px is open from the start");
        }
    }

    // The margin says which form shows. One list of pages exists, whatever the form.
    private static async Task AssertPageMarginAsync(IPage page, ILocator main, string margin)
    {
        await Assertions.Expect(main).ToHaveCSSAsync("margin-left", margin);
        await Assertions.Expect(page.Locator("nav")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("nav a")).ToHaveCountAsync(11);
    }

    // A menu that is open, in the form that belongs to the width of the window.
    private static async Task<ILocator> OpenMenuAsync(IPage page, int width)
    {
        ILocator menu = page.Locator(width < 600 ? ".mud-drawer.mud-drawer-temporary" : ".mud-drawer.mud-drawer-mini");
        await menu.WaitForAsync(new() { State = WaitForSelectorState.Attached });

        ILocator toggle = page.Locator("header button.drawer-toggle");
        if (await toggle.GetAttributeAsync("aria-expanded") == "false")
        {
            await toggle.ClickAsync();
        }

        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        return menu;
    }

    private static async Task AssertMenuClosedAsync(ILocator toggle, ILocator menu)
    {
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(menu).ToContainClassAsync("mud-drawer--closed");
    }

    private static async Task AssertTabNeverReachesAsync(IPage page, string area, string what)
    {
        for (int press = 1; press <= 20; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            bool inside = await page.EvaluateAsync<bool>(
                "area => document.activeElement?.closest(area) != null", area);
            inside.Should().BeFalse($"Tab press {press} must not reach {what}");
        }
    }

    private static async Task<Box> BoxOfAsync(ILocator element) =>
        await element.EvaluateAsync<Box>(
            "el => { const r = el.getBoundingClientRect(); return { top: r.top, right: r.right, bottom: r.bottom, width: r.width, height: r.height }; }");

    // The box as soon as it is as expected, or the last one after five seconds.
    private static async Task<Box> BoxWhenAsync(ILocator element, Func<Box, bool> expected)
    {
        Box box = await BoxOfAsync(element);
        for (int attempt = 0; attempt < 50 && !expected(box); attempt++)
        {
            await Task.Delay(100);
            box = await BoxOfAsync(element);
        }

        return box;
    }

    private sealed class Box
    {
        public double Top { get; init; }
        public double Right { get; init; }
        public double Bottom { get; init; }
        public double Width { get; init; }
        public double Height { get; init; }
    }
}
