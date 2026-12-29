using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 253 and 255. The bar, the two forms of the menu and the width of a page. MudBlazor decides
/// them when the app runs, from the width of the window, so only a browser can prove them.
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

    private const string BoxScript =
        "el => { const r = el.getBoundingClientRect(); return { left: r.left, top: r.top, right: r.right, bottom: r.bottom }; }";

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

            await AssertControlsInTheWindowAsync(page, width, height);
        }

        foreach ((int width, int side) in new[] { (768, 40), (375, 44) })
        {
            await page.SetViewportSizeAsync(width, 812);
            Box account = await BoxWhenAsync(AccountButton(page), b => b.Width == side && b.Height == side);
            account.Width.Should().Be(side, $"the width of the account button at {width}px");
            account.Height.Should().Be(side, $"the height of the account button at {width}px");
        }

        await AssertCornerAndBarTextAsync(page);
        await AssertLongNameStaysInTheBarAsync(page);
        await AssertAccountMenuFitsTheWindowAsync();
        await AssertTouchAreasAsync();
        await AssertTouchLaptopHasTouchAreasAsync();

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
        ILocator toggle = MenuToggle(page);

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
        ILocator toggle = MenuToggle(page);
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
        ILocator toggle = MenuToggle(page);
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

    // The keys and the focus of the account menu. MudBlazor covers only a part of them, and only a
    // browser shows which part.
    [Fact]
    public async Task AccountMenu_ByKeyboard_OpensClosesAndReturnsTheFocus()
    {
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/categories");
        ILocator button = AccountButton(page);
        ILocator openMenu = OpenAccountMenu(page);
        ILocator settings = openMenu.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true });
        ILocator title = page.Locator("h1");
        await Assertions.Expect(title).ToHaveTextAsync("Categories");
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "false");

        // The ring takes the bar's own text color, as for the other buttons of the bar.
        await page.Keyboard.PressAsync("Tab");
        await KeyboardAccessFlowTests.AssertRingAsync(button, null, "rgb(15, 20, 16)", offset: "2px");

        foreach (string key in new[] { "Enter", "Space" })
        {
            await page.Keyboard.PressAsync(key);
            await Assertions.Expect(settings).ToBeVisibleAsync();
            await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");

            // An entry shows a ring too. It is inside the entry, because the menu cuts off the outside.
            await MoveFocusToAsync(page, settings);
            await KeyboardAccessFlowTests.AssertRingAsync(settings, null, "rgb(59, 143, 194)", offset: "-2px");

            await page.Keyboard.PressAsync("Escape");
            await AssertAccountMenuClosedAsync(openMenu, button);
            await Assertions.Expect(button).ToBeFocusedAsync();
        }

        await button.ClickAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Escape");
        await AssertAccountMenuClosedAsync(openMenu, button);
        await Assertions.Expect(button).ToBeFocusedAsync();

        // The app closed that menu itself, and not MudBlazor. The arrow keys must still work as before.
        await AssertArrowKeysDoNotScrollThePageAsync(page, button, settings, "after Escape on the button");

        // "Settings" opens its page once, whatever the way, and the new title gets the focus.
        foreach (string way in new[] { "Enter", "Space", "ArrowRight", "click" })
        {
            await button.ClickAsync();
            if (way == "click")
            {
                await settings.ClickAsync();
            }
            else
            {
                await MoveFocusToAsync(page, settings);
                await page.Keyboard.PressAsync(way);
            }

            await Assertions.Expect(title).ToHaveTextAsync("Settings");
            await Assertions.Expect(title).ToBeFocusedAsync();
            await AssertAccountMenuClosedAsync(openMenu, button);

            // One step back is enough, so the page was opened once.
            await page.GoBackAsync();
            await Assertions.Expect(title).ToHaveTextAsync("Categories");
        }

        await AssertArrowKeysDoNotScrollThePageAsync(page, button, settings, "after the \"Settings\" entry");

        // On the Settings page itself there is no new title, so the focus goes back to the button.
        await button.ClickAsync();
        await settings.ClickAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Settings");
        await button.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await MoveFocusToAsync(page, settings);
        await page.Keyboard.PressAsync("Enter");
        await AssertAccountMenuClosedAsync(openMenu, button);
        await Assertions.Expect(button).ToBeFocusedAsync();

        // Back changes the page under an open menu. The menu closes, and the new title keeps the focus.
        await page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = "Profiles", Exact = true }).ClickAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Profiles");
        await button.ClickAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await page.GoBackAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Settings");
        await AssertAccountMenuClosedAsync(openMenu, button);
        await Assertions.Expect(title).ToBeFocusedAsync();

        await AssertSignedInMenuAndLogOutAsync();

        // With the phone menu open, the account button first closes it.
        await page.SetViewportSizeAsync(375, 812);
        ILocator toggle = MenuToggle(page);
        await page.Locator(".mud-drawer.mud-drawer-temporary").WaitForAsync(new() { State = WaitForSelectorState.Attached });
        await toggle.ClickAsync();
        await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
        await button.ClickAsync();
        await AssertMenuClosedAsync(toggle, page.Locator(".mud-drawer"));
        await Assertions.Expect(settings).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await AssertAccountMenuClosedAsync(openMenu, button);

        // A very long name continues on the next line, so the menu stays in the window.
        await page.SetViewportSizeAsync(320, 640);
        await button.ClickAsync();
        ILocator name = openMenu.Locator(".account-name");
        await name.EvaluateAsync("el => el.textContent = 'W'.repeat(80)");
        Box menu = await BoxWhenAsync(openMenu, b => b.Left >= 0 && b.Right <= 320);
        menu.Left.Should().BeGreaterThanOrEqualTo(0, "the account menu at 320px");
        menu.Right.Should().BeLessThanOrEqualTo(320, "the account menu at 320px");
    }

    // A user who is not on a local install. The host of these tests always signs in a local install.
    private async Task AssertSignedInMenuAndLogOutAsync()
    {
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, ("Anna Vries", "anna@example.com"));
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");
        ILocator openMenu = OpenAccountMenu(page);

        await AccountButton(page).ClickAsync();
        await Assertions.Expect(openMenu).ToContainTextAsync("Anna Vries");
        await Assertions.Expect(openMenu).ToContainTextAsync("anna@example.com");
        await Assertions.Expect(openMenu.GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(openMenu.Locator("[data-test=\"local-install-note\"]")).ToHaveCountAsync(0);

        await MoveFocusToAsync(page, openMenu.GetByRole(AriaRole.Button, new() { Name = "Log out", Exact = true }));
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator(".mud-snackbar")).ToHaveTextAsync("Signed out.");
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}/");
        await Assertions.Expect(page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }))
            .ToBeVisibleAsync();
    }

    // Backlog 255. The three widths, and the one place where every page starts. A page that brings its own
    // MudContainer gets centered and moves away from that place, and only a browser shows that.
    [Fact]
    public async Task Pages_AtRepresentativeWindowSizes_RespectWidthAndSpacing()
    {
        await using IBrowserContext ctx = await NewContextAsync(2560, 1440);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");
        // Backlog 257. Each page has the same header, but Home has its own.
        ILocator title = page.Locator("#main-content .page-header, #main-content [data-test=\"hero-heading\"]");
        ILocator card = page.Locator("#main-content .mud-paper").First;

        foreach (string name in PageNames)
        {
            await OpenPageAsync(page, name);
            await AssertWidthAsync(title, name is "Health" or "Changelog" ? 760 : 1600, $"the title of {name}");

            if (name != "Home")
            {
                Box header = await BoxOfAsync(title);
                Box next = await BoxOfAsync(title.Locator("xpath=following-sibling::*[1]"));
                (next.Top - header.Bottom).Should().BeApproximately(14, 0.1, $"the space under the header of {name}");
            }

            // A title with the right width does not prove the content. Hotstrings stands for the pages with data.
            int? cardWidth = name switch
            {
                "Hotstrings" => 1600,
                "Health" or "Changelog" => 760,
                "Settings" => 560,
                _ => null,
            };
            if (cardWidth is { } expected)
                await AssertWidthAsync(card, expected, $"the first card of {name}");
        }

        // The limit is a maximum: in a narrow window the card takes the room that is there.
        foreach ((string name, int limit) in new[] { ("Health", 760), ("Settings", 560) })
        {
            await page.SetViewportSizeAsync(2560, 800);
            await OpenPageAsync(page, name);

            foreach ((int width, int above, int side, int below) in new[]
                { (2560, 20, 28, 64), (600, 20, 28, 64), (599, 16, 16, 16), (375, 16, 16, 16), (320, 16, 16, 16) })
            {
                await page.SetViewportSizeAsync(width, 800);
                int menu = width < 600 ? 0 : 189;
                await Assertions.Expect(page.Locator(".mud-main-content")).ToHaveCSSAsync("margin-left", $"{menu}px");
                string where = $"{name} in a window of {width}px";

                Box titleBox = await BoxOfAsync(title);
                titleBox.Top.Should().Be(56 + above, $"the space above {where}");
                titleBox.Left.Should().Be(menu + side, $"the space left of {where}");
                if (width <= 600)
                    titleBox.Right.Should().Be(width - side, $"the space right of {where}");

                Box cardBox = await BoxOfAsync(card);
                cardBox.Left.Should().Be(menu + side, $"the left edge of the card of {where}");
                cardBox.Width.Should().Be(Math.Min(limit, width - menu - (2 * side)), $"the width of the card of {where}");

                (await SpaceBelowAsync(page)).Should().BeApproximately(below, 0.1, $"the space below {where}");
            }
        }
    }

    // Backlog 255. A margin below the last element of a page adds to the space of the layout. This page has
    // no menu item, so the test above never opens it.
    [Fact]
    public async Task NotFoundPage_AtTheEndOfThePage_HasTheSameSpaceAsEveryPage()
    {
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/not-found");
        await Assertions.Expect(page.Locator("#main-content h1")).ToHaveTextAsync("Not Found");

        (await SpaceBelowAsync(page)).Should().BeApproximately(64, 0.1, "the space below the Not Found page");
    }

    // Backlog 255. This page had a margin of its own. Its title stands inside the padding of the card, so
    // the card shows where the page starts.
    [Fact]
    public async Task SignInErrorPage_OnAWideScreen_StartsWhereEveryPageStarts()
    {
        await using IBrowserContext ctx = await NewContextAsync(2560, 1440);
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: null);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/authentication/login-failed?message=test");
        await Assertions.Expect(page.Locator("#main-content h1")).ToHaveTextAsync("Sign-in failed");

        await AssertWidthAsync(page.Locator("#main-content .mud-paper").First, 1600, "the card of the sign-in error page");
    }

    // Backlog 257. Hotstrings has a count for the table and one for the mobile list. Only a browser applies
    // the CSS that shows one of them.
    [Fact]
    public async Task PageHeader_OnHotstrings_ShowsTheCountOfTheListOnTheScreen()
    {
        await SeedHotstringsAsync("zq257a", "zq257b", "other");
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        await AssertVisibleCountAsync(page, "count-of-table", "3 total");

        // A column filter is only in the table. The mobile list keeps all three, so the two counts differ.
        ILocator column = page.Locator(".hotstrings-grid th", new() { HasText = "Trigger" });
        await column.HoverAsync();
        await column.Locator("button.filter-button").ClickAsync();
        ILocator filter = page.Locator(".mud-popover-open:not(.mud-tooltip)");
        await filter.Locator(".filter-input input").FillAsync("zq257");
        await filter.Locator("button.apply-filter-button").ClickAsync();
        await AssertVisibleCountAsync(page, "count-of-table", "2 of 3");

        await page.SetViewportSizeAsync(960, 900);
        await AssertVisibleCountAsync(page, "count-of-table", "2 of 3");
        await page.SetViewportSizeAsync(959, 900);
        await AssertVisibleCountAsync(page, "count-of-mobile-list", "3 total");
        await page.SetViewportSizeAsync(375, 812);
        await AssertVisibleCountAsync(page, "count-of-mobile-list", "3 total");
        await Assertions.Expect(page.Locator("#main-content h1")).ToHaveCSSAsync("font-size", "26px");

        await page.SetViewportSizeAsync(1440, 900);
        await AssertVisibleCountAsync(page, "count-of-table", "2 of 3");
        await Assertions.Expect(page.Locator("#main-content h1")).ToHaveCSSAsync("font-size", "31px");
        ILocator count = page.Locator(".page-count:visible");
        await Assertions.Expect(count).ToHaveCSSAsync("font-size", "14px");
        // Both boxes in one call. The menu slides the page after a resize, so two calls can see two places.
        double gap = await count.EvaluateAsync<double>(
            "el => el.getBoundingClientRect().left - document.querySelector('#main-content h1').getBoundingClientRect().right");
        gap.Should().BeApproximately(12, 0.1, "the count beside the title");

        await using IBrowserContext narrow = await NewContextAsync(320, 640);
        IPage recycleBin = await FirstPageLoad.OpenAsync(narrow, $"{fixture.Spa.BaseUrl}/recycle-bin");
        await Assertions.Expect(recycleBin.Locator(".page-count")).ToHaveTextAsync("0 total");
        (await recycleBin.EvaluateAsync<int>("document.documentElement.scrollWidth"))
            .Should().BeLessThanOrEqualTo(320, "the Recycle Bin page at 320px");
    }

    private static async Task AssertVisibleCountAsync(IPage page, string list, string text)
    {
        ILocator count = page.Locator(".page-count:visible");
        await Assertions.Expect(count).ToHaveCountAsync(1);
        await Assertions.Expect(count).ToContainClassAsync(list);
        await Assertions.Expect(count).ToHaveTextAsync(text);
    }

    private async Task SeedHotstringsAsync(params string[] triggers)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (string trigger in triggers)
        {
            db.Hotstrings.Add(new HotstringBuilder()
                .WithOwner(TestAuthHandler.TestOwnerOid)
                .WithTrigger(trigger)
                .WithReplacement("replacement")
                .Build());
        }

        await db.SaveChangesAsync();
    }

    private static async Task OpenPageAsync(IPage page, string name)
    {
        await page.Locator("nav").GetByRole(AriaRole.Link, new() { Name = name, Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator("#main-content h1"))
            .ToHaveTextAsync(name == "Home" ? "Welcome to AHKFlowApp" : name);
    }

    private static async Task AssertWidthAsync(ILocator element, int width, string what)
    {
        // Changelog removes its loading card when the entries arrive, and a removed card measures 0.
        Box box = await BoxWhenAsync(element, b => b.Left == 189 + 28 && b.Width == width);
        box.Left.Should().Be(189 + 28, $"the left edge of {what}");
        box.Width.Should().Be(width, $"the width of {what}");
    }

    private static Task<double> SpaceBelowAsync(IPage page) => page.Locator("#main-content").EvaluateAsync<double>(
        "el => el.getBoundingClientRect().bottom - el.lastElementChild.getBoundingClientRect().bottom");

    private static ILocator AccountButton(IPage page) =>
        page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Account", Exact = true });

    private static ILocator OpenAccountMenu(IPage page) => page.Locator(".mud-popover-open:not(.mud-tooltip)");

    private static ILocator MenuToggle(IPage page) => page.Locator("header button.drawer-toggle");

    private static async Task AssertAccountMenuClosedAsync(ILocator openMenu, ILocator button)
    {
        await Assertions.Expect(openMenu).ToHaveCountAsync(0);
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "false");
    }

    // With the arrow keys, as a keyboard user does it. MudBlazor follows these keys, and may not
    // follow a focus that a script sets.
    private static async Task MoveFocusToAsync(IPage page, ILocator entry)
    {
        await Assertions.Expect(entry).ToBeVisibleAsync();
        for (int press = 0; press < 4; press++)
        {
            if (await entry.EvaluateAsync<bool>("el => el === document.activeElement"))
                return;

            await page.Keyboard.PressAsync("ArrowDown");
        }

        await Assertions.Expect(entry).ToBeFocusedAsync();
    }

    // In the menu an arrow key moves the focus. It must not also move the page behind the menu.
    private static async Task AssertArrowKeysDoNotScrollThePageAsync(
        IPage page, ILocator button, ILocator entry, string when)
    {
        // A page that is high enough to scroll.
        await page.AddStyleTagAsync(new() { Content = ".mud-main-content { min-height: 3000px; }" });
        await button.ClickAsync();
        await MoveFocusToAsync(page, entry);
        // The first key can still reach the page, before the focus is in the list. Let that end.
        await page.WaitForTimeoutAsync(300);
        double before = await page.EvaluateAsync<double>("window.scrollY");

        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("ArrowDown");
        await page.WaitForTimeoutAsync(300);

        (await page.EvaluateAsync<double>("window.scrollY")).Should().Be(before, $"the page {when}");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "false");
    }

    // Each control of the bar is fully in the window, and no two of them overlap.
    private static async Task AssertControlsInTheWindowAsync(IPage page, int width, int height)
    {
        Box[] controls = await page.Locator("header button:visible")
            .EvaluateAllAsync<Box[]>($"elements => elements.map({BoxScript})");
        controls.Should().HaveCountGreaterThanOrEqualTo(3, $"the bar at {width}x{height} has its buttons");

        for (int index = 0; index < controls.Length; index++)
        {
            Box control = controls[index];
            string what = $"control {index + 1} of the bar at {width}x{height}";
            control.Left.Should().BeGreaterThanOrEqualTo(0, what);
            control.Top.Should().BeGreaterThanOrEqualTo(0, what);
            control.Right.Should().BeLessThanOrEqualTo(width, what);
            control.Bottom.Should().BeLessThanOrEqualTo(56, what);
            foreach (Box other in controls.Skip(index + 1))
            {
                bool overlaps = control.Left < other.Right && other.Left < control.Right
                    && control.Top < other.Bottom && other.Top < control.Bottom;
                overlaps.Should().BeFalse($"{what} must not overlap another one");
            }
        }
    }

    // The greeting ends in "…", and never pushes a button out of the bar.
    private static async Task AssertLongNameStaysInTheBarAsync(IPage page)
    {
        await page.SetViewportSizeAsync(901, 900);
        ILocator name = page.Locator("header .greeting strong");
        await Assertions.Expect(name).ToBeVisibleAsync();
        await name.EvaluateAsync("el => el.textContent = 'W'.repeat(80)");

        Box account = await BoxWhenAsync(AccountButton(page), b => b.Right <= 901);
        account.Right.Should().BeLessThanOrEqualTo(901, "the account button with a very long name");
    }

    // A long name and address from the sign-in, known before the menu opens. MudBlazor writes its own
    // "max-width" on each popover, so only a long text that is there at the opening shows the real size.
    private async Task AssertAccountMenuFitsTheWindowAsync()
    {
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl,
            ("Maximiliana Alexandra van der Heijden-Oosterhout (External Consultant, Contoso)",
             "maximiliana.alexandra.van.der.heijden-oosterhout@external-consultants.contoso.example"));
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");

        await AccountButton(page).ClickAsync();
        await Assertions.Expect(OpenAccountMenu(page)).ToContainTextAsync("Maximiliana");

        Box menu = await BoxWhenAsync(OpenAccountMenu(page), b => b.Width <= 320);
        menu.Width.Should().BeLessThanOrEqualTo(320, "the account menu with a long name and address");
        double cut = await OpenAccountMenu(page).Locator(".account-head").EvaluateAsync<double>(
            "el => el.scrollWidth - el.clientWidth");
        cut.Should().Be(0, "the name and the address continue on the next line");

        // A window that is lower than the menu, as at high zoom. The menu scrolls, so both actions stay.
        await page.SetViewportSizeAsync(320, 256);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(OpenAccountMenu(page)).ToHaveCountAsync(0);
        await AccountButton(page).ClickAsync();
        await OpenAccountMenu(page).HoverAsync(new() { Position = new() { X = 100, Y = 20 } });
        await page.Mouse.WheelAsync(0, 2000);

        ILocator logOut = OpenAccountMenu(page).GetByRole(AriaRole.Button, new() { Name = "Log out", Exact = true });
        Box lowest = await BoxWhenAsync(logOut, b => b.Bottom <= 256);
        lowest.Bottom.Should().BeLessThanOrEqualTo(256, "\"Log out\" after a scroll to the end of the menu");
        await logOut.ClickAsync(new() { Trial = true, Timeout = 2000 });
        await OpenAccountMenu(page).GetByRole(AriaRole.Link, new() { Name = "Settings", Exact = true })
            .ClickAsync(new() { Trial = true, Timeout = 2000 });
    }

    // A laptop with a touch screen: the mouse or touchpad is the first pointer, and a finger is one
    // more. Playwright cannot say this for a context, so the browser starts with these settings.
    private async Task AssertTouchLaptopHasTouchAreasAsync()
    {
        await using IBrowser laptop = await fixture.Playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            Args = ["--blink-settings=primaryPointerType=4,availablePointerTypes=6,primaryHoverType=2,availableHoverTypes=2"],
        });
        await using IBrowserContext ctx = await laptop.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 900 },
        });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");

        (await page.EvaluateAsync<bool>("matchMedia('(pointer: fine) and (any-pointer: coarse)').matches"))
            .Should().BeTrue("the browser must act as a touch laptop, or this check proves nothing");
        await AssertEachTouchAreaAsync(page.Locator("header button:visible"), "the bar of a touch laptop", 3);
        await AssertEachTouchAreaAsync(page.Locator("nav a"), "the menu of a touch laptop", PageNames.Length);
    }

    // On a touch screen each control reacts 21px from its center, also where it looks smaller.
    private async Task AssertTouchAreasAsync()
    {
        foreach (int width in new[] { 375, 768 })
        {
            await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(TouchScreen(width));
            await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, ("Anna Vries", "anna@example.com"));
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/");

            await AssertEachTouchAreaAsync(page.Locator("header button:visible"), $"the bar at {width}px", 3);

            ILocator toggle = MenuToggle(page);
            if (width < 600)
            {
                await toggle.TapAsync();
                await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");
            }

            await AssertEachTouchAreaAsync(page.Locator("nav a"), $"the menu at {width}px", PageNames.Length);

            if (width < 600)
            {
                await toggle.TapAsync();
                await Assertions.Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
            }

            await AccountButton(page).TapAsync();
            ILocator openMenu = OpenAccountMenu(page);
            await Assertions.Expect(openMenu.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
            await AssertEachTouchAreaAsync(openMenu.Locator(".mud-menu-item"), $"the account menu at {width}px", 2);
        }

        await using IBrowserContext signedOut = await fixture.Browser.NewContextAsync(TouchScreen(375));
        await SignInStandIn.UseAsync(signedOut, fixture.Spa.BaseUrl, user: null);
        IPage signedOutPage = await FirstPageLoad.OpenAsync(signedOut, $"{fixture.Spa.BaseUrl}/");
        ILocator logIn = signedOutPage.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true });
        Box box = await BoxWhenAsync(logIn, b => b.Width == 44 && b.Height == 44);
        box.Width.Should().Be(44, "the width of \"Log in\" at 375px");
        box.Height.Should().Be(44, "the height of \"Log in\" at 375px");
        await AssertEachTouchAreaAsync(signedOutPage.Locator("header button:visible"), "the signed-out bar at 375px", 3);
    }

    private static BrowserNewContextOptions TouchScreen(int width) => new()
    {
        ViewportSize = new() { Width = width, Height = 812 },
        HasTouch = true,
        IsMobile = true,
    };

    // Nine points of each control: the center, and the four sides and four corners of a square that is
    // 21px from it. A neighbour that overlaps fails on a side. A round button without a larger area
    // fails on its corners.
    private static async Task AssertEachTouchAreaAsync(ILocator controls, string where, int atLeast)
    {
        await Assertions.Expect(controls.First).ToBeVisibleAsync();
        string[] misses = await controls.EvaluateAllAsync<string[]>(
            """
            async elements => {
                await Promise.allSettled(document.getAnimations().map(animation => animation.finished));
                const misses = [`${elements.length}`];
                for (const el of elements) {
                    const r = el.getBoundingClientRect();
                    const x = r.left + r.width / 2;
                    const y = r.top + r.height / 2;
                    for (const dx of [-21, 0, 21]) {
                        for (const dy of [-21, 0, 21]) {
                            const hit = document.elementFromPoint(x + dx, y + dy);
                            if (!hit || !el.contains(hit)) {
                                misses.push(`${el.textContent.trim() || el.getAttribute('aria-label')}: ${dx},${dy}`);
                            }
                        }
                    }
                }
                return misses;
            }
            """);

        int.Parse(misses[0], System.Globalization.CultureInfo.InvariantCulture)
            .Should().BeGreaterThanOrEqualTo(atLeast, $"{where} has its controls");
        misses.Skip(1).Should().BeEmpty($"each control of {where} reacts 21px from its center");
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

        ILocator toggle = MenuToggle(page);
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

        // The focused skip link covers the menu button, and the walk can end on it. One more Tab
        // moves past it. The number of controls on the page decides where the walk ends.
        if (await page.EvaluateAsync<bool>("() => document.activeElement?.classList.contains('skip-link') === true"))
            await page.Keyboard.PressAsync("Tab");
    }

    private static Task<Box> BoxOfAsync(ILocator element) => element.EvaluateAsync<Box>(BoxScript);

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
        public double Left { get; init; }
        public double Top { get; init; }
        public double Right { get; init; }
        public double Bottom { get; init; }
        public double Width => Right - Left;
        public double Height => Bottom - Top;
    }
}
