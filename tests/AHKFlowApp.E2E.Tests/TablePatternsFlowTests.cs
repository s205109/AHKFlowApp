using System.Text.RegularExpressions;
using AHKFlowApp.Domain.Entities;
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
/// Backlog 259. The chips in a table cell, the "+N" button with its box, and the column headers.
/// MudBlazor and the browser place the box and mix the colors, so only a browser can prove them.
/// </summary>
[Collection(E2ECollectionC.Name)]
public sealed class TablePatternsFlowTests(StackFixtureC fixture) : IAsyncLifetime
{
    // Longer than the 150ms that the component waits before it closes a box.
    private const int LongerThanTheWait = 300;

    private const string ManyProfiles = "many";
    private const string EveryProfile = "every";
    private const string NoProfile = "none";
    private const string LongName = "long";

    // The space of 6px also proves that the box does not cover its button.
    private const string BoxIsAtItsButton =
        """
        () => {
            const box = document.querySelector('.more-chips-box').getBoundingClientRect();
            const button = document.querySelector('.more-chips-button[aria-expanded="true"]').getBoundingClientRect();
            const space = box.top < button.top ? button.top - box.bottom : box.top - button.bottom;
            return Math.abs(space - 6) < 1 && box.left <= button.right && box.right >= button.left
                && box.top >= 8 && box.left >= 8 && box.bottom <= innerHeight - 8 && box.right <= innerWidth - 8;
        }
        """;

    // Gives a text for each cell with chips that breaks a rule, after the number of cells it read.
    private const string ChipsOffTheirLine =
        """
        () => {
            const cells = [...document.querySelectorAll('.desktop-branch tbody td')]
                .filter(cell => cell.querySelector('.entity-chip, .no-category'));
            const problems = [`${cells.length} cells`];
            for (const cell of cells) {
                const items = [...cell.querySelectorAll('.entity-chip, .more-chips-button')];
                const centers = items.map(item => item.getBoundingClientRect()).map(r => r.top + r.height / 2);
                if (items.length && Math.max(...centers) - Math.min(...centers) > 1)
                    problems.push(`"${cell.textContent.trim()}" takes more than one line`);
                const button = cell.querySelector('.more-chips-button');
                if (button && button.getBoundingClientRect().right > cell.getBoundingClientRect().right)
                    problems.push(`the button of "${cell.textContent.trim()}" ends past its cell`);
            }
            return problems;
        }
        """;

    // How far the ring of a control reaches outside it, and the smallest space from the ring to the
    // four sides of the cell. The ring is an outline, so it adds its offset and its width.
    private const string MeasureRing =
        """
        element => {
            const style = getComputedStyle(element);
            const reach = parseFloat(style.outlineOffset) + parseFloat(style.outlineWidth);
            const ring = element.getBoundingClientRect();
            const cell = element.closest('td').getBoundingClientRect();
            return {
                Style: style.outlineStyle,
                Width: style.outlineWidth,
                Reach: reach,
                Space: Math.min(ring.left - reach - cell.left, ring.top - reach - cell.top,
                    cell.right - ring.right - reach, cell.bottom - ring.bottom - reach),
            };
        }
        """;

    private const string HeaderNames = "cells => cells.map(cell => cell.textContent.trim())";

    // Gives a text for each header that has another style, or whose filter button is not fully inside it.
    private const string HeaderProblems =
        """
        cells => cells.flatMap(cell => {
            const name = cell.textContent.trim();
            const walker = document.createTreeWalker(cell, NodeFilter.SHOW_TEXT, node =>
                node.data.trim() ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_SKIP);
            const style = getComputedStyle(walker.nextNode().parentElement);
            const look = [style.textTransform, style.fontSize, style.fontWeight, style.letterSpacing].join(' ');
            const problems = look === 'uppercase 12px 600 0.84px' ? [] : [`${name}: ${look}`];
            const button = cell.querySelector('.filter-button')?.getBoundingClientRect();
            const box = cell.getBoundingClientRect();
            if (button && (button.left < box.left - 0.5 || button.top < box.top - 0.5
                || button.right > box.right + 0.5 || button.bottom > box.bottom + 0.5))
                problems.push(`${name}: the filter button is outside its cell`);
            return problems;
        })
        """;

    private sealed class RingMetrics
    {
        public string Style { get; init; } = "";

        public string Width { get; init; } = "";

        public double Reach { get; init; }

        public double Space { get; init; }
    }

    // Walks from the center of the button to each side, as long as a finger there still hits it.
    private const string MeasureTouchArea =
        """
        button => {
            const r = button.getBoundingClientRect();
            const x = r.left + r.width / 2;
            const y = r.top + r.height / 2;
            const reach = (dx, dy) => {
                let step = 0;
                while (button.contains(document.elementFromPoint(x + dx * (step + 0.25), y + dy * (step + 0.25)))) step += 0.25;
                return step;
            };
            return [reach(-1, 0) + reach(1, 0), reach(0, -1) + reach(0, 1)];
        }
        """;

    // The tooltip itself, and a range around its text, which can be wider than its box.
    private const string OutsideTheWindow =
        """
        element => {
            const range = document.createRange();
            range.selectNodeContents(element);
            return [element, range].map(part => part.getBoundingClientRect())
                .filter(r => r.left < 0 || r.top < 0 || r.right > innerWidth || r.bottom > innerHeight)
                .map(r => `${r.left} ${r.top} ${r.right} ${r.bottom} in ${innerWidth} x ${innerHeight}`);
        }
        """;

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task MoreChips_WithMouseAndKeyboard_OpensStaysAndCloses()
    {
        await SeedAsync();
        await using IBrowserContext ctx = await NewContextAsync(1280, 500);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");

        ILocator button = page.Locator(".desktop-branch button[aria-label='2 more profiles']").First;
        ILocator box = page.Locator(".more-chips-box");
        ILocator title = page.Locator("h1");
        ILocator search = page.Locator(".desktop-branch .search-hotstrings input");
        Task Open(string open) => Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", open);
        Task AtItsButton() => page.WaitForFunctionAsync(BoxIsAtItsButton);

        // Hover opens the box, and the mouse in the box keeps it open.
        await button.HoverAsync();
        await Open("true");
        await Assertions.Expect(box.Locator(".entity-chip")).ToHaveTextAsync(["Work", "Zoo"]);
        await Assertions.Expect(box.Locator(".more-chips-hint")).ToBeHiddenAsync();
        await box.HoverAsync();
        await page.WaitForTimeoutAsync(LongerThanTheWait);
        await Open("true");
        await title.HoverAsync();
        await Assertions.Expect(box).ToHaveCountAsync(0);

        // Escape on a box that only hover opened leaves the focus where it is.
        await search.FocusAsync();
        await button.HoverAsync();
        await Open("true");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await Assertions.Expect(search).ToBeFocusedAsync();

        // A click on a box that hover opened keeps it open.
        await title.HoverAsync();
        await button.HoverAsync();
        await Open("true");
        await button.ClickAsync();
        await title.HoverAsync();
        await page.WaitForTimeoutAsync(LongerThanTheWait);
        await Open("true");

        // The page scrolls, and the box goes with its button.
        foreach (int top in new[] { 60, 120, 0 })
        {
            await page.Mouse.WheelAsync(0, top == 0 ? -120 : 60);
            await page.WaitForFunctionAsync("top => window.scrollY === top", top);
            await AtItsButton();
        }

        // The second click closes it, and so does a press elsewhere.
        await button.ClickAsync();
        await Open("false");
        await button.ClickAsync();
        await Open("true");
        await page.Locator(".app-bar").ClickAsync();
        await Open("false");

        // Escape on a box that a key opened gives the focus back to the button.
        await button.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Open("true");
        await search.FocusAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await Assertions.Expect(button).ToBeFocusedAsync();

        // Tab alone does not close the box. A key on the second button closes the first box.
        ILocator second = page.Locator(".desktop-branch button[aria-label='2 more categories']").First;
        await page.Keyboard.PressAsync("Space");
        await Open("true");
        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(second).ToBeFocusedAsync();
        await Open("true");
        await page.Keyboard.PressAsync("Space");
        await Open("false");
        await Assertions.Expect(second).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(second).ToBeFocusedAsync();
        await Assertions.Expect(box).ToHaveCountAsync(1);
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await Assertions.Expect(second).ToBeFocusedAsync();

        // A key on any other control closes the box too. Otherwise Escape takes the focus out of the dialog.
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(second).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Locator(".desktop-branch button.show-history").First.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        ILocator dialog = page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Escape");
        (await dialog.EvaluateAsync<bool>("el => el.contains(document.activeElement)"))
            .Should().BeTrue("Escape must not take the focus out of the open dialog");
        await dialog.Locator(".close-history").ClickAsync();
        await Assertions.Expect(dialog).ToHaveCountAsync(0);

        await AssertLongListAsync(page, box);
    }

    // The list of 39 names in the last row is too long for a window of 500px.
    private static async Task AssertLongListAsync(IPage page, ILocator box)
    {
        ILocator row = Row(page, ManyProfiles);
        ILocator button = row.Locator("button[aria-label='39 more profiles']");
        ILocator hint = box.Locator(".more-chips-hint");
        ILocator list = box.Locator(".more-chips-list");
        ILocator firstName = list.GetByText("Extra 02", new() { Exact = true });
        ILocator lastName = list.GetByText("Extra 40", new() { Exact = true });

        await button.EvaluateAsync("el => el.scrollIntoView({ block: 'end' })");
        await button.FocusAsync();
        await page.Keyboard.PressAsync("Space");
        await page.WaitForFunctionAsync(BoxIsAtItsButton);
        await Assertions.Expect(hint).ToBeVisibleAsync();
        await Assertions.Expect(hint).ToHaveTextAsync("Scroll with the arrow keys.");
        await Assertions.Expect(button).ToHaveAccessibleDescriptionAsync(new Regex(@"^Scroll with the arrow keys\."));
        await Assertions.Expect(list).ToHaveAttributeAsync("tabindex", "-1");

        double scrollY = await page.EvaluateAsync<double>("window.scrollY");
        await Assertions.Expect(lastName).Not.ToBeInViewportAsync();
        await PressAsync(page, "ArrowDown", 40);
        await Assertions.Expect(lastName).ToBeInViewportAsync();
        await PressAsync(page, "ArrowUp", 40);
        await Assertions.Expect(firstName).ToBeInViewportAsync();
        await Assertions.Expect(lastName).Not.ToBeInViewportAsync();
        (await page.EvaluateAsync<double>("window.scrollY")).Should().Be(scrollY, "the arrow keys scroll only the list");

        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(row.Locator("button[aria-label='2 more categories']")).ToBeFocusedAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await Assertions.Expect(button).ToBeFocusedAsync();

        // All names fit in this window without the hint, but not with it.
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(hint).ToBeVisibleAsync();
        int listHeight = await list.EvaluateAsync<int>("el => el.scrollHeight");
        await page.SetViewportSizeAsync(1280, (2 * (listHeight + 60)) + 4);
        await Assertions.Expect(hint).ToBeHiddenAsync();
        (await list.EvaluateAsync<bool>("el => el.scrollHeight === el.clientHeight"))
            .Should().BeTrue("all names fit when the hint is gone");
        await page.SetViewportSizeAsync(1280, 500);
        await Assertions.Expect(hint).ToBeVisibleAsync();

        // A key on a link closes the box, and then the page goes away.
        await page.Locator("a.mud-nav-link", new() { HasTextString = "Hotkeys" }).FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Hotkeys");
        await Assertions.Expect(box).ToHaveCountAsync(0);

        // The browser's own buttons leave the page without a click, so here the box is still open.
        await page.GoBackAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Hotstrings");
        await button.FocusAsync();
        await page.Keyboard.PressAsync("Space");
        await Assertions.Expect(box).ToHaveCountAsync(1);
        await page.WaitForFunctionAsync("() => ahkFlowMoreChips.open.size === 1");
        await page.GoForwardAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Hotkeys");
        await Assertions.Expect(box).ToHaveCountAsync(0);
        await page.WaitForFunctionAsync("() => ahkFlowMoreChips.open.size === 0");
        await Assertions.Expect(page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
    }

    // A tap also fires a mouse-enter, so a tap could open the box and close it again.
    [Fact]
    public async Task MoreChips_WithATap_StaysOpen()
    {
        await SeedAsync();
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1024, Height = 768 },
            HasTouch = true,
        });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator button = page.Locator(".desktop-branch button[aria-label='2 more profiles']").First;
        await button.WaitForAsync();

        double[] area = await button.EvaluateAsync<double[]>(MeasureTouchArea);
        area.Should().OnlyContain(side => side >= 44, "a finger needs 44 by 44px, and this area is {0} by {1}px", area[0], area[1]);

        await button.TapAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await page.WaitForTimeoutAsync(LongerThanTheWait);
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "true");
        await page.Locator(".app-bar").TapAsync();
        await Assertions.Expect(button).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact]
    public async Task Chips_InANarrowTable_StayOnOneLineAndReadable()
    {
        await SeedAsync();
        await using IBrowserContext ctx = await NewContextAsync(960, 800);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator grid = page.Locator(".desktop-branch");
        await grid.Locator(".more-chips-button").First.WaitForAsync();

        (await page.EvaluateAsync<string[]>(ChipsOffTheirLine)).Should().Equal("16 cells");
        ILocator longName = Row(page, LongName).Locator(".entity-chip-name").First;
        await Assertions.Expect(longName).ToHaveTextAsync(new Regex("^a{100}$"));
        (await longName.EvaluateAsync<bool>("el => el.scrollWidth > el.clientWidth"))
            .Should().BeTrue("a name of 100 characters does not fit, so it must end in an ellipsis");
        await Assertions.Expect(longName).ToHaveCSSAsync("text-overflow", "ellipsis");
        await Assertions.Expect(longName).ToHaveCSSAsync("overflow", "hidden");
        await Assertions.Expect(longName).ToHaveCSSAsync("white-space", "nowrap");
        await Assertions.Expect(Row(page, LongName).Locator(".entity-chip").First).ToHaveAttributeAsync("title", new string('a', 100));
        await Assertions.Expect(Row(page, LongName).Locator(".more-chips-button")).ToHaveTextAsync("+2");

        ILocator[] texts =
        [
            grid.Locator(".entity-chip-name", new() { HasTextString = "admin" }).First,
            grid.Locator(".entity-chip-name", new() { HasTextString = "inbox" }).First,
            grid.Locator(".entity-chip-name", new() { HasTextString = "All profiles" }).First,
            grid.Locator(".entity-chip-name", new() { HasTextString = "No profile" }).First,
            grid.Locator(".more-chips-button").First,
        ];
        foreach (string theme in new[] { "light", "dark" })
        {
            await UseThemeAsync(page, theme);
            foreach (ILocator text in texts)
                (await RenderedContrast.OfAsync(text)).Should().BeGreaterThanOrEqualTo(4.5, $"{text} in {theme}");
        }

        await AssertReasonFitsTheWindowAsync(page, Row(page, NoProfile), "td:first-child input[type=checkbox]");
        await AssertRingsInSelectedRowsAsync(page, "button.edit");

        await page.Locator("a.mud-nav-link", new() { HasTextString = "Hotkeys" }).ClickAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Hotkeys");
        await AssertRingsInSelectedRowsAsync(page, "button.start-edit");

        await using IBrowserContext phone = await NewContextAsync(375, 812);
        IPage phonePage = await FirstPageLoad.OpenAsync(phone, $"{fixture.Spa.BaseUrl}/hotstrings");
        await phonePage.Locator(".mobile-branch tr.mobile-row", new() { HasTextString = NoProfile }).ClickAsync();
        await AssertReasonFitsTheWindowAsync(phonePage, phonePage.Locator(".mobile-branch tr.mobile-row-expanded"), startAt: null);
    }

    // The capitals and the wrapped header depend on MudBlazor's class names, and no other test reads them.
    [Fact]
    public async Task HeadersAndLabels_InANarrowWindow_ShowCapitalsAndTheFilterButton()
    {
        await SeedAsync();
        await using IBrowserContext ctx = await NewContextAsync(960, 800);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        await page.Locator(".desktop-branch .more-chips-button").First.WaitForAsync();
        await AssertHeadersAsync(page, "Trigger", "Replacement", "Description", "Profiles", "Kind", "Categories");

        await page.Locator("a.mud-nav-link", new() { HasTextString = "Hotkeys" }).ClickAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Hotkeys");
        await page.Locator(".desktop-branch .more-chips-button").First.WaitForAsync();
        await AssertHeadersAsync(page, "Description", "Hotkey", "Action", "Profiles", "Categories");

        await page.Locator(".desktop-branch button.add-hotkey").ClickAsync();
        ILocator dialog = page.GetByRole(AriaRole.Dialog);
        ILocator label = dialog.Locator("label.mud-input-label", new() { HasTextRegex = new Regex("^Description") });
        await AssertLabelAsync(label, drawnSize: 16);

        ILocator field = dialog.GetByLabel("Description");
        await field.FillAsync("three words here");
        await field.PressAsync("Tab");
        await Assertions.Expect(field).Not.ToBeFocusedAsync();
        await AssertLabelAsync(label, drawnSize: 12);

        await Assertions.Expect(dialog.GetByText("Apply to all profiles", new() { Exact = true }))
            .ToHaveCSSAsync("text-transform", "none");

        // The plain table on Health has its own rule in MudBlazor, which is more specific than the one of the grid.
        await using IBrowserContext plain = await NewContextAsync(960, 800);
        IPage health = await FirstPageLoad.OpenAsync(plain, $"{fixture.Spa.BaseUrl}/health");
        ILocator plainHeaders = health.Locator(".mud-simple-table thead th");
        await plainHeaders.First.WaitForAsync();
        (await plainHeaders.EvaluateAllAsync<string[]>(HeaderProblems)).Should().BeEmpty();
    }

    private static async Task AssertHeadersAsync(IPage page, params string[] names)
    {
        ILocator headers = page.Locator(".desktop-branch thead th", new() { HasTextRegex = new Regex("[A-Za-z]") });
        (await headers.EvaluateAllAsync<string[]>(HeaderNames)).Should().Contain(names, "the text itself keeps its normal case");
        (await headers.Locator(".filter-button").CountAsync()).Should().BePositive("some columns have a filter");
        (await headers.EvaluateAllAsync<string[]>(HeaderProblems)).Should().BeEmpty();
    }

    // MudBlazor scales the label above a filled field, so its font size alone does not say what a person sees.
    private static async Task AssertLabelAsync(ILocator label, double drawnSize)
    {
        await Assertions.Expect(label).ToHaveCSSAsync("text-transform", "uppercase");
        await Assertions.Expect(label).ToHaveCSSAsync("font-weight", "600");
        await Assertions.Expect(label).ToHaveCSSAsync("font-size", "16px");
        await Assertions.Expect(label).ToHaveCSSAsync("letter-spacing", "1.12px");
        await label.EvaluateAsync("el => Promise.all(el.getAnimations().map(animation => animation.finished))");
        (await label.EvaluateAsync<double>("el => 16 * new DOMMatrix(getComputedStyle(el).transform).a"))
            .Should().BeApproximately(drawnSize, 0.1);
    }

    // Goes to "No profile" with the Tab key and reads the reason. Without a start, the keyboard starts
    // at the last click.
    private static async Task AssertReasonFitsTheWindowAsync(IPage page, ILocator area, string? startAt)
    {
        ILocator chip = area.Locator(".no-profile-chip");
        ILocator reason = page.Locator(".mud-popover-open.no-profile-tooltip-text");
        string text = await area.Locator(".mud-sr-only", new() { HasTextString = "No script contains this item." }).InnerTextAsync();
        text.Should().HaveLength(285, "the reason names three broken rules");

        await Assertions.Expect(reason).ToHaveCountAsync(0);
        if (startAt is not null)
            await area.Locator(startAt).FocusAsync();
        await KeyboardAccessFlowTests.TabToAsync(page, chip);

        await Assertions.Expect(reason).ToHaveTextAsync(text);
        (await reason.EvaluateAsync<double>("el => el.offsetWidth")).Should().BeLessThanOrEqualTo(320);
        (await reason.EvaluateAsync<string[]>(OutsideTheWindow)).Should().BeEmpty("the whole reason must be readable");

        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(reason).ToHaveCountAsync(0);
    }

    // This does not look for a class of the row or for a color. So it also holds for a page that
    // gives its selected rows another color later.
    private static async Task AssertRingsInSelectedRowsAsync(IPage page, string editButton)
    {
        ILocator grid = page.Locator(".desktop-branch");
        await grid.Locator("tbody .more-chips-button").First.WaitForAsync();
        await grid.Locator("thead th:first-child input[type=checkbox]").CheckAsync();
        foreach (ILocator checkbox in await grid.Locator("tbody td:first-child input[type=checkbox]").AllAsync())
            await Assertions.Expect(checkbox).ToBeCheckedAsync();

        foreach (string theme in new[] { "light", "dark" })
        {
            await UseThemeAsync(page, theme);

            // A Tab press puts the browser in keyboard mode, so FocusAsync matches :focus-visible.
            await page.Keyboard.PressAsync("Tab");
            foreach (string control in new[] { ".more-chips-button", ".no-profile-chip", editButton })
            {
                ILocator element = grid.Locator($"tbody {control}").First;
                string what = $"the ring of {control} on {new Uri(page.Url).AbsolutePath} in {theme}";
                await element.FocusAsync();
                RingMetrics ring = await element.EvaluateAsync<RingMetrics>(MeasureRing);
                ring.Style.Should().Be("solid", what);
                ring.Width.Should().Be("2px", what);
                ring.Reach.Should().Be(4, what);
                ring.Space.Should().BeGreaterThanOrEqualTo(-0.5, $"{what} must be inside its cell");
                (await RenderedContrast.RingOfAsync(element)).Should().BeGreaterThanOrEqualTo(3, what);
            }
        }
    }

    private static async Task UseThemeAsync(IPage page, string theme)
    {
        ILocator root = page.Locator("[data-theme]");
        if (await root.GetAttributeAsync("data-theme") != theme)
            await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", theme);
    }

    private static async Task PressAsync(IPage page, string key, int times)
    {
        for (int press = 0; press < times; press++)
            await page.Keyboard.PressAsync(key);
    }

    private static ILocator Row(IPage page, string trigger) =>
        page.Locator(".desktop-branch tbody tr", new() { Has = page.GetByText(trigger, new() { Exact = true }) });

    private Task<IBrowserContext> NewContextAsync(int width, int height) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });

    // Straight into the database, because the API refuses an item without a profile. The list shows
    // the newest first, so the first of these is the last row.
    private async Task SeedAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // The database allows one default profile for each owner, and the builder makes one by default.
        Guid AddProfile(string name)
        {
            Profile profile = new ProfileBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithName(name).AsDefault(false).Build();
            db.Profiles.Add(profile);
            return profile.Id;
        }

        // Not the name of a default category: the API adds its own on the first list call.
        Guid AddCategory(string name)
        {
            Category category = new CategoryBuilder().WithOwner(TestAuthHandler.TestOwnerOid).Named(name).Build();
            db.Categories.Add(category);
            return category.Id;
        }

        Guid[] extra = [.. Enumerable.Range(1, 40).Select(number => AddProfile($"Extra {number:00}"))];
        Guid work = AddProfile("Work");
        Guid longName = AddProfile(new string('a', 100));
        Guid[] three = [work, AddProfile("Zoo"), AddProfile("admin")];
        Guid[] categories = [AddCategory("Private"), AddCategory("Mail"), AddCategory("inbox")];

        static HotstringBuilder Hotstring(string trigger) => new HotstringBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid).WithTrigger(trigger).WithReplacement("table row");

        // A hotstring of the kind Text may have no format and no offset. So the third one breaks three rules.
        HotstringBuilder[] hotstrings =
        [
            Hotstring(ManyProfiles).WithProfiles(extra).WithCategories(categories),
            Hotstring(EveryProfile),
            Hotstring(NoProfile).WithProfiles().WithDateTimeFormat("yyyy-MM-dd").WithDateOffset(1, DateOffsetUnit.Days),
            Hotstring(LongName).WithProfiles(longName, three[0], three[1]),
            .. Enumerable.Range(5, 4).Select(number => Hotstring($"row{number}").WithProfiles(three).WithCategories(categories)),
        ];

        DateTimeOffset created = DateTimeOffset.UtcNow.AddDays(-1);
        foreach (HotstringBuilder builder in hotstrings)
        {
            Hotstring item = builder.Build();
            db.Hotstrings.Add(item);
            created = created.AddMinutes(1);
            db.Entry(item).Property(h => h.CreatedAt).CurrentValue = created;
        }

        db.Hotkeys.Add(new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid)
            .WithDescription("three profiles").WithKey("F1").WithProfiles(three).WithCategories(categories).Build());
        db.Hotkeys.Add(new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid)
            .WithDescription("no profile").WithKey("F2").WithProfiles().Build());

        await db.SaveChangesAsync();
    }
}
