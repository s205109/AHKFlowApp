using System.Globalization;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Entities;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 247. The parts of the design system that only a browser can prove, because they depend
/// on which rule wins between design-system.css and MudBlazor's own stylesheet.
/// </summary>
[Collection(E2ECollectionD.Name)]
public sealed partial class DesignSystemFlowTests(StackFixtureD fixture) : IAsyncLifetime
{
    // The three buttons that the app does not have. See PlainButtons.
    private const string AddPlainButtons =
        """
        kinds => {
            for (const kind of kinds) {
                const button = document.createElement('button');
                button.type = 'button';
                button.textContent = kind;
                const variant = kind.split('-')[0];
                button.className = `mud-button-root mud-button mud-button-${variant} mud-button-${kind} plain-${kind}`;
                document.getElementById('main-content').append(button);
            }
        }
        """;

    // Goes to the end of the page, and gives the distance from the center of the page to the center of the
    // line of page buttons that is farthest from it.
    private const string FarthestLineOffCenter =
        """
        pager => {
            window.scrollTo(0, document.documentElement.scrollHeight);
            const boxes = [...pager.children].map(item => item.getBoundingClientRect());
            const lines = [...Map.groupBy(boxes, box => Math.round(box.top)).values()];
            const width = document.documentElement.clientWidth;
            return Math.max(...lines.map(line => Math.abs(line[0].left + line.at(-1).right - width) / 2));
        }
        """;

    // Goes to the end of the page, and gives the distance from the end of the list to the round button that is
    // nearest to it. It is negative when a round button stands over the list.
    private const string RoomAboveRoundButtons =
        """
        () => {
            window.scrollTo(0, document.documentElement.scrollHeight);
            const boxes = selector => [...document.querySelectorAll(selector)].map(item => item.getBoundingClientRect());
            const end = boxes('.mobile-list tbody tr, .mobile-branch .mud-pagination button');
            const round = boxes('.mobile-branch button.mud-fab');
            return Math.min(...round.map(box => box.top)) - Math.max(...end.map(box => box.bottom));
        }
        """;

    private static readonly BrowserNewContextOptions DesktopViewport = new()
    {
        ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    };

    // A touch screen in place of a mouse, as wide as the desktop, so the same buttons are on the page.
    private static readonly BrowserNewContextOptions TouchScreen = new(DesktopViewport)
    {
        HasTouch = true,
        IsMobile = true,
    };

    private static readonly Look FilledPrimary = new("filled primary",
        Light: new("rgb(76, 121, 57)", "rgb(60, 95, 46)", "rgb(255, 255, 255)"),
        Dark: new("rgb(70, 112, 52)", "rgb(62, 99, 46)", "rgb(230, 233, 228)"));

    private static readonly Look FilledSecondary = new("filled secondary",
        Light: new("rgb(42, 103, 140)", "rgb(37, 91, 123)", "rgb(255, 255, 255)"),
        Dark: new("rgb(35, 86, 116)", "rgb(31, 76, 102)", "rgb(230, 233, 228)"));

    private static readonly Look FilledTertiary = new("filled tertiary",
        Light: new("rgb(140, 58, 58)", "rgb(101, 42, 42)", "rgb(255, 255, 255)"),
        Dark: new("rgb(131, 64, 64)", "rgb(115, 56, 56)", "rgb(230, 233, 228)"));

    // Outlined and text buttons have the same colors.
    private static readonly Look PlainPrimary = new("outlined or text primary",
        Light: new("rgba(0, 0, 0, 0)", "rgba(106, 168, 79, 0.1)", "rgb(76, 121, 57)", "rgb(58, 91, 45)"),
        Dark: new("rgba(0, 0, 0, 0)", "rgba(116, 184, 92, 0.14)", "rgb(160, 209, 142)", "rgb(181, 216, 168)"));

    private static readonly Look PlainSecondary = new("outlined or text secondary",
        Light: new("rgba(0, 0, 0, 0)", "rgba(59, 143, 194, 0.1)", "rgb(42, 103, 140)", "rgb(34, 78, 103)"),
        Dark: new("rgba(0, 0, 0, 0)", "rgba(86, 166, 214, 0.14)", "rgb(145, 199, 227)", "rgb(171, 209, 227)"));

    private static readonly Look PlainTertiary = new("outlined or text tertiary",
        Light: new("rgba(0, 0, 0, 0)", "rgba(140, 58, 58, 0.1)", "rgb(140, 58, 58)", "rgb(103, 47, 45)"),
        Dark: new("rgba(0, 0, 0, 0)", "rgba(194, 107, 107, 0.16)", "rgb(221, 181, 178)", "rgb(223, 196, 193)"));

    // The app has no button of these three kinds, so the test adds them to the page. They prove
    // the CSS rules only. They do not prove that MudBlazor still writes these class names. Add a
    // kind here only when the app has no real button of that kind.
    private static readonly (string Kind, Look Look)[] PlainButtons =
    [
        ("outlined-tertiary", PlainTertiary),
        ("text-secondary", PlainSecondary),
        ("text-tertiary", PlainTertiary),
    ];

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // Stops a rule in design-system.css from losing to MudBlazor's own rule, for example after a
    // MudBlazor upgrade. The dark palette's primary color is a pale text color, so a lost fill
    // rule puts off-white text on it, at 1.43:1. AhkFlowThemeTests cannot see that: it reads no CSS.
    [Fact]
    public async Task Buttons_StayReadable_InEveryStateAndBothThemes()
    {
        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport))
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
            IReadOnlyList<(ILocator Button, Look Look)> buttons = await ShowHotstringsButtonsAsync(page);
            await AssertEveryStateAsync(page, buttons, dark: false);
            await SwitchThemeAsync(page, dark: true);
            await AssertEveryStateAsync(page, buttons, dark: true);
        }

        // A fresh start in dark, because the app then reads the theme from the owner's settings.
        await using IBrowserContext darkCtx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage darkPage = await FirstPageLoad.OpenAsync(darkCtx, $"{fixture.Spa.BaseUrl}/hotstrings");
        await ExpectThemeAsync(darkPage, dark: true);
        foreach ((ILocator button, Look look) in await ShowHotstringsButtonsAsync(darkPage))
            await AssertStateAsync(button, look.Name, "rest after a start in dark", look.Dark.Rest, look.Dark.Text);

        ILocator add = darkPage.Locator("button.add-hotstring");
        await add.EvaluateAsync("button => button.disabled = true");
        await ExpectColorsAsync(add, "a disabled filled button", "rgba(230, 233, 228, 0.12)", "rgba(230, 233, 228, 0.3)");

        await darkPage.Locator("a.mud-nav-link", new() { HasTextString = "Profiles" }).ClickAsync();
        await darkPage.Locator("button.start-edit").First.ClickAsync();
        IReadOnlyList<(ILocator Button, Look Look)> preset = [(darkPage.Locator("button.header-preset-open"), PlainPrimary)];
        await AssertEveryStateAsync(darkPage, preset, dark: true);
        await SwitchThemeAsync(darkPage, dark: false);
        await AssertEveryStateAsync(darkPage, preset, dark: false);

        await darkPage.Locator("button.cancel-edit").ClickAsync();
        await darkPage.Locator("button.toggle-expand").First.ClickAsync();
        await darkPage.Locator(".profile-preview-pane .mud-expand-panel-header").ClickAsync();
        await darkPage.Locator("button.profile-preview-refresh").ClickAsync();
        await darkPage.Locator("pre.profile-preview-script").WaitForAsync();
        IReadOnlyList<(ILocator Button, Look Look)> copy = [(darkPage.Locator("button.profile-preview-copy"), PlainSecondary)];
        await AssertEveryStateAsync(darkPage, copy, dark: false);
        await SwitchThemeAsync(darkPage, dark: true);
        await AssertEveryStateAsync(darkPage, copy, dark: true);

        // The one plain button in a table row. The mouse on it also tints the row under it.
        await darkPage.Locator("a.mud-nav-link", new() { HasTextString = "Downloads" }).ClickAsync();
        IReadOnlyList<(ILocator Button, Look Look)> download =
            [(darkPage.Locator("button.download-profile").First, PlainPrimary)];
        await AssertEveryStateAsync(darkPage, download, dark: true);
        await SwitchThemeAsync(darkPage, dark: false);
        await AssertEveryStateAsync(darkPage, download, dark: false);
    }

    // A touch screen keeps :hover on a button after a tap, but MudBlazor writes its hover colors only
    // for a mouse. The test above uses a mouse, so it cannot see three things that this one stops: a
    // dark filled button that turns pale after a tap, an outlined or text button that keeps its hover
    // label after a tap, and a missing rule for :active.
    [Fact]
    public async Task Buttons_OnATouchScreen_ChangeColorOnlyWhilePressed()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(TouchScreen);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        IReadOnlyList<(ILocator Button, Look Look)> buttons = await ShowHotstringsButtonsAsync(page);

        // A tap, not a click: a click leaves a mouse pointer on the page, and that takes the hover back.
        await page.Locator("header button.dark-mode-toggle").TapAsync();
        await ExpectThemeAsync(page, dark: true);
        (await page.EvaluateAsync<bool>("() => matchMedia('(hover: hover) and (pointer: fine)').matches"))
            .Should().BeFalse("the page must see a touch screen");

        // A tap still changes the button's state, but it opens no dialog on top of the button.
        await page.EvaluateAsync("() => window.addEventListener('click', event => event.stopImmediatePropagation(), true)");

        foreach ((ILocator button, Look look) in buttons)
        {
            await button.TapAsync();
            await button.EvaluateAsync(
                "async element => { while (element.matches(':active')) await new Promise(requestAnimationFrame); }");
            (await button.EvaluateAsync<bool>("element => element.matches(':hover')"))
                .Should().BeTrue($"a tap leaves the pointer on the {look.Name} button");
            await AssertStateAsync(button, $"dark {look.Name}", "after a tap", look.Dark.Rest, look.Dark.Text);
        }

        // Last, because a mouse pointer takes the hover of a tap away. The page sees no mouse, so only
        // the rule for :active can give a pressed button its color.
        foreach ((ILocator button, Look look) in buttons)
        {
            await button.HoverAsync();
            await page.Mouse.DownAsync();
            (await button.EvaluateAsync<bool>("element => element.matches(':active')"))
                .Should().BeTrue($"the {look.Name} button must be pressed");
            await AssertStateAsync(button, $"dark {look.Name}", "pressed on a touch screen",
                look.Dark.Hover, look.Dark.LabelOnHover);
            await MoveAwayAsync(page);
            await page.Mouse.UpAsync();
        }
    }

    // Stops a rule of MudBlazor, or the app's own rule for a link under the mouse, from winning over
    // the rule for the active link. The bUnit tests cannot see that: they read no CSS.
    [Fact]
    public async Task ActiveMenuLink_StaysReadable_InBothThemes()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator link = page.Locator("a.mud-nav-link.active");

        await AssertActiveLinkAsync(page, link, "light", "rgb(238, 247, 233)", "rgb(45, 87, 32)");
        await SwitchThemeAsync(page, dark: true);
        await AssertActiveLinkAsync(page, link, "dark", "rgba(116, 184, 92, 0.14)", "rgb(143, 203, 120)");
    }

    private static async Task AssertActiveLinkAsync(
        IPage page, ILocator link, string theme, string background, string text)
    {
        await MoveAwayAsync(page);
        await AssertColorsAsync("at rest");
        await link.HoverAsync();
        await AssertColorsAsync("under the mouse");

        async Task AssertColorsAsync(string state)
        {
            string what = $"the active {theme} link {state}";
            await ExpectColorsAsync(link, what, background, text);
            await Assertions.Expect(link.Locator(".mud-nav-link-icon")).ToHaveCSSAsync("color", text);
            (await RenderedContrast.OfAsync(link)).Should().BeGreaterThanOrEqualTo(4.5, what);
        }
    }

    // Stops Enter from deleting a record right after the confirmation opens. MudBlazor's own message
    // box did that. The other browser tests only click Delete, so they cannot see it.
    [Fact]
    public async Task DeleteConfirmation_StartsOnCancel_AndKeepsTheRecord()
    {
        // The longest name the app allows, in its widest letter, so an overflow shows too.
        string name = new('W', 100);
        using HttpClient client = fixture.Api.CreateClient();
        (await client.PostAsJsonAsync("/api/v1/profiles", new CreateProfileDto(name))).EnsureSuccessStatusCode();

        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/profiles");
        ILocator delete = page.Locator($"button[aria-label=\"Delete {name}\"]");
        await delete.WaitForAsync();
        await SwitchThemeAsync(page, dark: true);

        ILocator dialog = page.Locator(".mud-dialog");
        ILocator title = dialog.Locator(".mud-dialog-title h2");

        await delete.ClickAsync();
        await Assertions.Expect(dialog.Locator("button.cancel-delete")).ToBeFocusedAsync();
        await Assertions.Expect(dialog.Locator("button.confirm-delete"))
            .ToHaveCSSAsync("background-color", "rgb(131, 64, 64)");
        await Assertions.Expect(title).ToHaveTextAsync("Delete profile?");
        await Assertions.Expect(title).ToHaveCSSAsync("font-size", "20px");

        await page.SetViewportSizeAsync(599, 800);
        await Assertions.Expect(title).ToHaveCSSAsync("font-size", "18px");
        (await dialog.EvaluateAsync<int>("element => element.scrollWidth - element.clientWidth"))
            .Should().BeLessThanOrEqualTo(0, "a long name must wrap inside the dialog");

        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(delete).ToHaveCountAsync(1);

        await page.SetViewportSizeAsync(1280, 800);
        await delete.ClickAsync();
        await Assertions.Expect(dialog.Locator("button.cancel-delete")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await Assertions.Expect(delete).ToHaveCountAsync(1);

        // MudBlazor writes the title of the other dialogs itself, in an h6.
        await page.Locator("button.start-edit").First.ClickAsync();
        await page.Locator("button.header-preset-open").ClickAsync();
        await Assertions.Expect(dialog.Locator(".mud-dialog-title > *")).ToHaveCSSAsync("font-size", "20px");

        // The row could still show a record that is gone. The API cannot.
        ProfileDto[] profiles = (await client.GetFromJsonAsync<ProfileDto[]>("/api/v1/profiles"))!;
        profiles.Should().Contain(profile => profile.Name == name);
    }

    // Stops the page buttons from leaving the center: app.css gives every ul 32px at the left, and
    // MudPagination is a ul. Also stops "Next page" from losing its tap, which no other test checks on Known shortcuts.
    [Theory]
    [InlineData("hotstrings")]
    [InlineData("hotkeys")]
    [InlineData("known-shortcuts")]
    public async Task PageButtons_OnAPhone_StandInTheCenterAndStayFree(string path)
    {
        await SeedRowsAsync(45);
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 375, Height = 812 } });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/{path}");
        ILocator pager = page.Locator(".mobile-branch .mud-pagination");

        (await pager.EvaluateAsync<double>(FarthestLineOffCenter))
            .Should().BeLessThan(1, "each line of page buttons is in the center");

        double[] area = await TouchArea.OfAsync(NextPage(pager));
        area.Should().OnlyContain(side => side >= 31, "nothing covers the middle of the button, and {0} by {1}px is free", area[0], area[1]);
    }

    // Stops a round button from standing over the end of the list, for example after a change of its place or of the
    // space below the list. Also stops "Next page" from losing its tap.
    [Theory]
    [InlineData("hotstrings", 10, 2)]
    [InlineData("hotstrings", 45, 2)]
    [InlineData("hotkeys", 10, 1)]
    [InlineData("hotkeys", 45, 1)]
    public async Task EndOfTheList_OnAPhone_IsFreeOfTheRoundButtons(string path, int records, int roundButtons)
    {
        await SeedRowsAsync(records);
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 360, Height = 812 }, HasTouch = true });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/{path}");
        ILocator rows = page.Locator(".mobile-branch tr.mobile-row");
        ILocator pager = page.Locator(".mobile-branch .mud-pagination");
        ILocator next = NextPage(pager);
        bool hasNextPage = records > 10;

        // Without these the measurement could pass on a page that does not have the buttons.
        await Assertions.Expect(rows).ToHaveCountAsync(10);
        await Assertions.Expect(page.Locator(".mobile-branch button.mud-fab")).ToHaveCountAsync(roundButtons);
        await Assertions.Expect(next).ToHaveCountAsync(hasNextPage ? 1 : 0);

        await AssertEndOfTheListIsFreeAsync(page);
        await rows.Last.ClickAsync();
        await page.Locator(".mobile-branch tr.mobile-row-expanded").WaitForAsync();
        await AssertEndOfTheListIsFreeAsync(page);

        if (!hasNextPage)
            return;

        string rowOfPage1 = await rows.First.InnerTextAsync();

        // A tap on the screen, as a finger does it. TapAsync of the button would scroll the page until
        // nothing covers its middle, so it also passes when the Add button is over it.
        LocatorBoundingBoxResult box = (await next.BoundingBoxAsync())!;
        await page.Touchscreen.TapAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2));

        await Assertions.Expect(pager.Locator(".mud-pagination-item-selected")).ToHaveTextAsync("2");
        await Assertions.Expect(rows.First).Not.ToHaveTextAsync(rowOfPage1, new() { UseInnerText = true });
        await Assertions.Expect(page.Locator("[role=\"dialog\"]")).ToHaveCountAsync(0);
    }

    // Leaves the page at its end, at the last of these widths.
    private static async Task AssertEndOfTheListIsFreeAsync(IPage page)
    {
        foreach (int width in new[] { 360, 375, 390, 412, 430 })
        {
            await page.SetViewportSizeAsync(width, 812);
            (await page.EvaluateAsync<double>(RoomAboveRoundButtons))
                .Should().BePositive("at {0}px the list ends above the round buttons", width);
        }
    }

    // Stops a button with text from falling back to MudBlazor's 32px, for example after an upgrade. Also stops the
    // rule for it from stretching the page buttons and "+2", which have a height of their own.
    [Fact]
    public async Task Buttons_HaveTheHeightOfTheDesign_AndSmallerOnesKeepTheirOwn()
    {
        await SeedRowsAsync(11);
        await SeedRowWithTwoProfilesAsync();

        await using IBrowserContext desktop = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(desktop, $"{fixture.Spa.BaseUrl}/hotstrings");
        await AssertHeightAsync(page.Locator("button.add-hotstring"), 36, "a filled button");
        await AssertHeightAsync(page.Locator("button.more-chips-button").First, 22, "the \"+2\" button");
        await page.Locator(".desktop-branch tbody button.delete").First.ClickAsync();
        await AssertHeightAsync(page.Locator("button.cancel-delete"), 36, "a text button in a dialog");
        await page.Locator("button.cancel-delete").ClickAsync();
        await page.Locator("a.mud-nav-link", new() { HasTextString = "Downloads" }).ClickAsync();
        ILocator download = page.Locator("button.download-profile").First;
        await AssertHeightAsync(download, 36, "an outlined button in a table");
        await AssertHeightAsync(page.Locator("tbody tr", new() { Has = download }).First, 45, "the row of that button");

        await using IBrowserContext phone = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 375, Height = 812 } });
        page = await FirstPageLoad.OpenAsync(phone, $"{fixture.Spa.BaseUrl}/hotstrings");
        await AssertHeightAsync(page.Locator(".mud-pagination .mud-button").First, 32, "a page button");
        await page.Locator("button.add-hotstring-fab").ClickAsync();
        await page.Locator(".hotstring-edit-dialog .mud-toggle-item", new() { HasTextString = "Macro" }).ClickAsync();
        await AssertHeightAsync(
            page.Locator("[data-test=\"macro-toolbar\"] button", new() { HasTextString = "Enter" }), 30, "a small button");
    }

    // The height of the layout. BoundingBoxAsync also counts the scale of a dialog that is still opening.
    private static async Task AssertHeightAsync(ILocator element, int height, string what) =>
        (await element.EvaluateAsync<int>("element => element.offsetHeight")).Should().Be(height, what);

    // A desktop cell shows one profile, and a "+" button for the others.
    private async Task SeedRowWithTwoProfilesAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Profile[] profiles = [.. new[] { "Home", "Work" }.Select(name =>
            new ProfileBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithName(name).AsDefault(false).Build())];
        db.Profiles.AddRange(profiles);
        db.Hotstrings.Add(new HotstringBuilder().WithOwner(TestAuthHandler.TestOwnerOid)
            .WithTrigger("two").WithProfiles([.. profiles.Select(profile => profile.Id)]).Build());
        await db.SaveChangesAsync();
    }

    private static ILocator NextPage(ILocator pager) =>
        pager.GetByRole(AriaRole.Button, new() { Name = "Next page" });

    // The same number of hotstrings and of hotkeys. A phone shows 10 of them on a page.
    private async Task SeedRowsAsync(int count)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        for (int i = 0; i < count; i++)
        {
            db.Hotstrings.Add(new HotstringBuilder().WithOwner(TestAuthHandler.TestOwnerOid)
                .WithTrigger($"row{i:00}").WithReplacement($"text {i:00}").Build());
            // Each hotkey needs its own key: F1 to F24, and then the same keys with Ctrl.
            db.Hotkeys.Add(new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid)
                .WithDescription($"row {i:00}").WithKey($"F{(i % 24) + 1}").WithCtrl(i >= 24).Build());
        }

        await db.SaveChangesAsync();
    }

    private static async Task<IReadOnlyList<(ILocator Button, Look Look)>> ShowHotstringsButtonsAsync(IPage page)
    {
        await page.Locator(".desktop-branch .search-hotstrings input").FillAsync("no hotstring has this text");
        ILocator clearFilters = page.Locator(".desktop-branch button.clear-filters");
        await clearFilters.WaitForAsync();
        await page.EvaluateAsync(AddPlainButtons, PlainButtons.Select(button => button.Kind).ToArray());

        return
        [
            (page.Locator("button.add-hotstring"), FilledPrimary),
            (page.Locator("button.reload-hotstrings"), FilledSecondary),
            (page.Locator("button.import-hotstrings"), FilledTertiary),
            (clearFilters, PlainPrimary),
            .. PlainButtons.Select(button => (page.Locator($"button.plain-{button.Kind}"), button.Look)),
        ];
    }

    private static async Task SwitchThemeAsync(IPage page, bool dark)
    {
        await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await ExpectThemeAsync(page, dark);
    }

    private static Task ExpectThemeAsync(IPage page, bool dark) =>
        Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", dark ? "dark" : "light");

    private static async Task AssertEveryStateAsync(
        IPage page, IReadOnlyList<(ILocator Button, Look Look)> buttons, bool dark)
    {
        foreach ((ILocator button, Look look) in buttons)
        {
            Colors colors = dark ? look.Dark : look.Light;
            string name = $"{(dark ? "dark" : "light")} {look.Name}";

            await MoveAwayAsync(page);
            await AssertStateAsync(button, name, "rest", colors.Rest, colors.Text);

            await button.HoverAsync();
            await AssertStateAsync(button, name, "hover", colors.Hover, colors.LabelOnHover);

            // The button goes down but never up on the button itself, so nothing is clicked.
            await page.Mouse.DownAsync();
            await AssertStateAsync(button, name, "pressed", colors.Hover, colors.LabelOnHover);
            await MoveAwayAsync(page);
            await page.Mouse.UpAsync();

            // A Tab press puts the browser in keyboard mode, so FocusAsync matches :focus-visible.
            await page.Keyboard.PressAsync("Tab");
            await button.FocusAsync();
            (await button.EvaluateAsync<bool>("element => element.matches(':focus-visible')"))
                .Should().BeTrue($"{name} must have keyboard focus");
            await AssertStateAsync(button, name, "keyboard focus", colors.Hover, colors.LabelOnHover);
            await button.BlurAsync();
        }
    }

    private static Task MoveAwayAsync(IPage page) => page.Mouse.MoveAsync(0, 0);

    private static async Task AssertStateAsync(
        ILocator button, string name, string state, string background, string text)
    {
        await ExpectColorsAsync(button, $"{name}, {state}", background, text);
        (await RenderedContrast.OfAsync(button)).Should().BeGreaterThanOrEqualTo(4.5, $"{name}, {state}");

        // A ripple lays the label color over the fill, and a pressed dark button then reads 3.73:1.
        string ripple = await button.EvaluateAsync<string>(
            "element => getComputedStyle(element).getPropertyValue('--mud-ripple-opacity').trim()");
        ripple.Should().Be("0", $"{name}, {state} shows no ripple");
    }

    private static async Task ExpectColorsAsync(ILocator button, string what, string background, string text)
    {
        // MudBlazor changes a button's colors over 250 ms, so wait for that before reading them.
        string[] colors = await button.EvaluateAsync<string[]>(
            """
            async element => {
                await Promise.allSettled(element.getAnimations().map(animation => animation.finished));
                const style = getComputedStyle(element);
                return [style.backgroundColor, style.color];
            }
            """);

        AssertColor(colors[0], background, $"{what}: background");
        AssertColor(colors[1], text, $"{what}: text");
    }

    // MudBlazor stores alpha in one byte, so 0.10 comes back as 0.098.
    private static void AssertColor(string actual, string expected, string what)
    {
        double[] left = Parse(actual);
        double[] right = Parse(expected);
        left[..3].Should().Equal(right[..3], $"{what} is {actual}, and must be {expected}");
        left[3].Should().BeApproximately(right[3], 0.01, $"{what} is {actual}, and must be {expected}");
    }

    private static double[] Parse(string color)
    {
        double[] parts = [.. NumberPattern().Matches(color).Select(match => double.Parse(match.Value, CultureInfo.InvariantCulture))];
        return parts.Length == 3 ? [.. parts, 1] : parts;
    }

    [GeneratedRegex(@"\d+(\.\d+)?")]
    private static partial Regex NumberPattern();

    // Hover and HoverText are the background and the label on hover, on keyboard focus and when
    // pressed. A filled button keeps its label, so it has no HoverText.
    private sealed record Colors(string Rest, string Hover, string Text, string? HoverText = null)
    {
        public string LabelOnHover => HoverText ?? Text;
    }

    private sealed record Look(string Name, Colors Light, Colors Dark);
}
