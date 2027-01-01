using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

[Collection(E2ECollectionC.Name)]
public sealed class KeyboardAccessFlowTests(StackFixtureC fixture) : IAsyncLifetime
{
    // 1280 px is well above the 959.95 px breakpoint where the page switches to the mobile list.
    private static readonly BrowserNewContextOptions DesktopViewport = new()
    {
        ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    };

    public Task InitializeAsync() =>
        fixture.ResetDataAsync();

    public Task DisposeAsync() =>
        Task.CompletedTask;

    // Backlog 168. MudBlazor removes the browser outline and only tints the background by
    // 6 percent on focus. The policy in design-system.css draws a 2px ring instead, in both themes.
    // The ring is the design system's blue, one value per theme (backlog 247).
    [Fact]
    public async Task FocusRing_OnKeyboardFocus_DrawsTheRingInBothThemes()
    {
        await SeedHotstringAsync(fixture, "btw");
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "btw" });
        await row.WaitForAsync();
        ILocator darkModeToggle = page.Locator("header button.dark-mode-toggle");

        await AssertRingsAsync(page, row, ringColour: "rgb(59, 143, 194)", barColour: "rgb(15, 20, 16)");

        // A mouse click is not keyboard focus. The toggle keeps focus, so a missing ring means
        // the policy held, not that focus went somewhere else.
        await darkModeToggle.ClickAsync();
        await Assertions.Expect(darkModeToggle).ToBeFocusedAsync();
        await Assertions.Expect(darkModeToggle).ToHaveCSSAsync("outline-style", "none");

        await AssertRingsAsync(page, row, ringColour: "rgb(86, 166, 214)", barColour: "rgb(230, 233, 228)");
    }

    // Backlog 262. A toast has the surface color, so the ring is the normal blue one, and only the icon has the
    // color of the status. The box around the toasts is the live region, never the toast itself.
    [Fact]
    public async Task Toast_InBothThemesAndAtBothWidths_IsReadableInItsPlace()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/settings");
        ILocator toast = page.Locator(".mud-snackbar", new() { HasTextString = "Settings saved." });
        ILocator close = toast.Locator("button");
        await Assertions.Expect(page.Locator("#mud-snackbar-container[role=log][aria-live=polite]")).ToHaveCountAsync(1);

        ILocator icon = toast.Locator(".mud-snackbar-icon");

        foreach ((string theme, string ring, string success) in new[]
        {
            ("light", "rgb(59, 143, 194)", "rgb(61, 139, 46)"),
            ("dark", "rgb(86, 166, 214)", "rgb(95, 184, 74)"),
        })
        {
            await page.Locator("button.save-settings").ClickAsync();
            // Save writes the theme that the form loaded, which is light. So the theme changes after it.
            if (theme == "dark")
                await page.Locator("header button.dark-mode-toggle").ClickAsync();
            await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", theme);
            // The mouse on a toast keeps it on the page.
            await toast.HoverAsync();
            await Assertions.Expect(page.Locator(".mud-snackbar[role], .mud-snackbar[aria-live]")).ToHaveCountAsync(0);

            // A Tab press puts the browser in keyboard mode, so FocusAsync matches :focus-visible.
            await page.Keyboard.PressAsync("Tab");
            await AssertRingAsync(close, null, ring, offset: "2px");
            (await RenderedContrast.RingOfAsync(close)).Should().BeGreaterThanOrEqualTo(3, $"the ring on a {theme} toast");
            (await RenderedContrast.OfAsync(toast)).Should().BeGreaterThanOrEqualTo(4.5, $"the text on a {theme} toast");
            await Assertions.Expect(icon).ToHaveCSSAsync("color", success);
            (await RenderedContrast.OfAsync(icon)).Should().BeGreaterThanOrEqualTo(3, $"the icon on a {theme} toast");
            // As in the kit: the icon, the padding and the border give the height, not the Close button.
            (await toast.BoundingBoxAsync())!.Height.Should().BeApproximately(46, 0.5f, $"a one-line {theme} toast");

            (await SpaceBesideAsync(toast)).Should().Equal([20, 20], "the space at the right and below at 1280px");
            await page.SetViewportSizeAsync(375, 812);
            (await SpaceBesideAsync(toast)).Should().Equal([88, 92], "the space at the right and below at 375px");
            await page.SetViewportSizeAsync(1280, 800);

            await close.ClickAsync();
            await Assertions.Expect(toast).ToHaveCountAsync(0);
        }
    }

    private static Task<double[]> SpaceBesideAsync(ILocator element) => element.EvaluateAsync<double[]>(
        """
        element => {
            const box = element.getBoundingClientRect();
            return [document.documentElement.clientWidth - box.right, window.innerHeight - box.bottom];
        }
        """);

    // Backlog 168. Without a skip link, page content starts at the fourteenth Tab press. The app
    // bar names are checked after the Tab checks, because their clicks move focus.
    [Fact]
    public async Task SkipLink_FirstTabStop_MovesFocusIntoThePage()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator add = page.Locator(".desktop-branch button.add-hotstring");
        ILocator skipLink = page.Locator("button.skip-link");
        ILocator mainContent = page.Locator("#main-content");
        await add.WaitForAsync();

        await Assertions.Expect(skipLink).Not.ToBeInViewportAsync();

        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(skipLink).ToBeFocusedAsync();
        await Assertions.Expect(skipLink).ToBeInViewportAsync();
        await Assertions.Expect(skipLink).ToHaveAccessibleNameAsync("Skip to main content");

        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(mainContent).ToBeFocusedAsync();
        await Assertions.Expect(mainContent).ToHaveCSSAsync("outline-style", "none");

        await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(add).ToBeFocusedAsync();

        // Backlog 168. Each app bar name says what pressing the button will do, so it changes
        // with the state.
        ILocator drawerToggle = page.Locator("header button.drawer-toggle");
        ILocator darkModeToggle = page.Locator("header button.dark-mode-toggle");

        await Assertions.Expect(drawerToggle).ToHaveAccessibleNameAsync("Close navigation menu");
        await Assertions.Expect(drawerToggle).ToHaveAttributeAsync("data-tooltip", "Close navigation menu");
        await drawerToggle.ClickAsync();
        await Assertions.Expect(drawerToggle).ToHaveAccessibleNameAsync("Open navigation menu");
        await Assertions.Expect(drawerToggle).ToHaveAttributeAsync("data-tooltip", "Open navigation menu");

        await Assertions.Expect(darkModeToggle).ToHaveAccessibleNameAsync("Switch to dark mode");
        await Assertions.Expect(darkModeToggle).ToHaveAttributeAsync("data-tooltip", "Switch to dark mode");
        await darkModeToggle.ClickAsync();
        await Assertions.Expect(darkModeToggle).ToHaveAccessibleNameAsync("Switch to light mode");
        await Assertions.Expect(darkModeToggle).ToHaveAttributeAsync("data-tooltip", "Switch to light mode");

        // Backlog 247. After a page change the focus is on the new title, so a screen reader reads
        // it. The checks above prove that the first page load does not do this.
        await drawerToggle.ClickAsync();
        ILocator title = page.Locator("h1");
        await page.Locator("a.mud-nav-link", new() { HasTextString = "Profiles" }).ClickAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Profiles");
        await Assertions.Expect(title).ToBeFocusedAsync();
        await Assertions.Expect(title).ToHaveCSSAsync("outline-style", "none");

        await page.GoBackAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Hotstrings");
        await Assertions.Expect(title).ToBeFocusedAsync();

        await page.GoForwardAsync();
        await Assertions.Expect(title).ToHaveTextAsync("Profiles");
        await Assertions.Expect(title).ToBeFocusedAsync();
    }

    // Backlog 186. bUnit proves the aria-label is on the field. Only a browser proves it becomes
    // the name, for a text input, a textarea, and a checkbox wrapped in an empty <label>.
    [Fact]
    public async Task InlineEditFields_NameWhatTheyHold()
    {
        await SeedHotstringAsync(fixture, "btw");
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "btw" });
        await row.WaitForAsync();

        // Backlog 168. A row's icon buttons name the hotstring they act on.
        await Assertions.Expect(row.Locator("button.edit")).ToHaveAccessibleNameAsync("Edit btw");
        await Assertions.Expect(row.Locator("button.show-history")).ToHaveAccessibleNameAsync("Show history for btw");
        await Assertions.Expect(row.Locator("button.delete")).ToHaveAccessibleNameAsync("Delete btw");

        await row.Locator("button.edit").ClickAsync();

        // Once "btw" moves into an input value, the row's text filter stops matching it.
        ILocator desktop = page.Locator(".desktop-branch");
        await Assertions.Expect(desktop.Locator("input[data-test=\"trigger-input\"]")).ToHaveAccessibleNameAsync("Trigger");
        await Assertions.Expect(desktop.Locator("textarea[data-test=\"replacement-input\"]")).ToHaveAccessibleNameAsync("Replacement");

        // A nav link click keeps the app loaded, so it does not boot a second time.
        await page.Locator("a.mud-nav-link", new() { HasTextString = "Profiles" }).ClickAsync();
        await page.Locator("button.add-profile").ClickAsync();

        await Assertions.Expect(page.Locator("input[data-test=\"profile-default-input\"]")).ToHaveAccessibleNameAsync("Default");
        await Assertions.Expect(page.Locator("textarea[data-test=\"profile-header-input\"]")).ToHaveAccessibleNameAsync("Header template");
    }

    // Backlog 189. bUnit proves the aria-label is on each picker's input. Only a browser proves it
    // becomes the name, for a MudSelect and a MudAutocomplete.
    [Fact]
    public async Task InlinePickers_NameWhatTheyHold()
    {
        await SeedHotkeyAsync(fixture, "Open notepad");
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "Open notepad" });
        await row.WaitForAsync();
        await row.Locator("button.start-edit").ClickAsync();

        // Once the description moves into an input value, the row's text filter stops matching it.
        ILocator editRow = page.Locator(".desktop-branch tr.edit-row");
        await Assertions.Expect(editRow.Locator("input[data-test=\"key-input\"]")).ToHaveAccessibleNameAsync("Key");
        await Assertions.Expect(editRow.Locator("input[data-test=\"category-select\"]")).ToHaveAccessibleNameAsync("Categories");

        // The profile picker renders only while the row does not apply to all profiles.
        await editRow.Locator("input[data-test=\"applies-to-all-checkbox\"]").UncheckAsync();
        await Assertions.Expect(editRow.Locator("input[data-test=\"profile-select\"]")).ToHaveAccessibleNameAsync("Profiles");
    }

    // Backlog 267. Only a browser takes the focus away from a button that is turned off. Enter stays down for a
    // moment, as under a finger, because the Key field opens its list when Enter goes up in it.
    [Fact]
    public async Task AddPanelOfKnownShortcuts_ByKeyboard_KeepsTheFocus()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        ILocator add = page.Locator("button.add-known-shortcut");
        ILocator key = page.Locator("input[data-test=\"known-shortcut-key-picker\"]");
        ILocator usedBy = page.Locator("input[data-test=\"known-shortcut-usedby-input\"]");
        ILocator does = page.Locator("input[data-test=\"known-shortcut-does-input\"]");
        ILocator save = page.Locator("button.commit-edit");
        ILocator cancel = page.Locator("button.cancel-edit");
        ILocator list = page.Locator(".mud-popover-open:not(.mud-tooltip)");
        ILocator firstRow = page.Locator(".desktop-branch button.ignore-use").First;
        await firstRow.WaitForAsync();

        // The list loads its keys when it opens for the first time. So no request means that it never opened.
        int keyRequests = 0;
        page.Request += (_, request) => keyRequests += request.Url.EndsWith("/hotkeys/keys", StringComparison.Ordinal) ? 1 : 0;

        await PressEnterAsync(add);
        await Assertions.Expect(key).ToBeFocusedAsync();
        await PressEnterAsync(cancel);
        await Assertions.Expect(add).ToBeFocusedAsync();

        // The owner can press the next key before Enter goes up.
        await page.Keyboard.DownAsync("Enter");
        await Assertions.Expect(key).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Shift");
        await page.Keyboard.UpAsync("Enter");

        // Save with empty fields moves the focus to Key too.
        await save.FocusAsync();
        await page.Keyboard.DownAsync("Enter");
        await Assertions.Expect(key).ToBeFocusedAsync();
        await page.Keyboard.UpAsync("Enter");
        await PressEnterAsync(cancel);
        await Assertions.Expect(add).ToBeFocusedAsync();
        keyRequests.Should().Be(0, "the list must not open by itself");

        await PressEnterAsync(add);
        await Assertions.Expect(key).ToBeFocusedAsync();
        await PressEnterAsync(key);
        await Assertions.Expect(list).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(list).ToHaveCountAsync(0);

        await PressEnterAsync(save);
        await Assertions.Expect(page.Locator("#known-shortcut-key-error")).ToBeVisibleAsync();
        await Assertions.Expect(key).ToBeFocusedAsync();
        await Assertions.Expect(list).ToHaveCountAsync(0);

        await key.FillAsync("F7");
        await PressEnterAsync(save);
        await Assertions.Expect(usedBy).ToBeFocusedAsync();
        await usedBy.FillAsync("My notes tool");
        await PressEnterAsync(save);
        await Assertions.Expect(does).ToBeFocusedAsync();
        await Assertions.Expect(does).ToHaveAccessibleDescriptionAsync("Say what the keys do.");
        await does.FillAsync("open my notes");
        await PressEnterAsync(save);
        await Assertions.Expect(save).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeFocusedAsync();

        // The same record again. This error belongs to no field.
        await PressEnterAsync(add);
        await key.FillAsync("F7");
        await usedBy.FillAsync("My notes tool");
        await does.FillAsync("open my notes");
        await PressEnterAsync(save);
        await Assertions.Expect(page.Locator(".mud-alert-text-error")).ToBeVisibleAsync();
        await Assertions.Expect(save).ToBeFocusedAsync();
    }

    // Backlog 267. A change of a row turns Add off too, and a button that is off cannot take the focus. Save is on
    // all that time.
    [Fact]
    public async Task AddPanelOfKnownShortcuts_WhileARowChanges_KeepsTheFocus()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        ILocator add = page.Locator("button.add-known-shortcut");
        ILocator save = page.Locator("button.commit-edit");
        TaskCompletionSource change = await HoldRowChangeAsync(page);

        await add.ClickAsync();
        await page.Locator(".desktop-branch button.ignore-use").First.ClickAsync();
        await PressEnterAsync(save);
        await Assertions.Expect(page.Locator("#known-shortcut-key-error")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("input[data-test=\"known-shortcut-key-picker\"]")).ToBeFocusedAsync();

        await PressEnterAsync(page.Locator("button.cancel-edit"));
        await Assertions.Expect(save).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeDisabledAsync();
        change.SetResult();
        await Assertions.Expect(add).ToBeFocusedAsync();
    }

    // Backlog 267. A save and a change of a row can take seconds, and the owner can go to another field in that
    // time. If the focus then went to a button, a space would press it.
    [Fact]
    public async Task KnownShortcuts_WhileTheOwnerTypesInAField_LeavesTheFocusThere()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        ILocator usedBy = page.Locator("input[data-test=\"known-shortcut-usedby-input\"]");
        ILocator search = page.Locator("input[data-test=\"known-shortcut-search\"]");
        TaskCompletionSource save = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/v1/knownshortcuts", async route =>
        {
            if (route.Request.Method == "POST")
                await save.Task;
            await route.ContinueAsync();
        });
        TaskCompletionSource change = await HoldRowChangeAsync(page);

        await page.ClickAsync("button.add-known-shortcut");
        await page.ClickAsync("button.commit-edit");
        await usedBy.ClickAsync();
        await page.Keyboard.TypeAsync("My ");
        save.SetResult();
        await Assertions.Expect(page.Locator("#known-shortcut-key-error")).ToBeVisibleAsync();
        await page.Keyboard.TypeAsync("notes tool");
        await Assertions.Expect(usedBy).ToBeFocusedAsync();
        await Assertions.Expect(usedBy).ToHaveValueAsync("My notes tool");

        // Add is off while the row changes, so after Cancel it waits for the focus.
        await page.Locator(".desktop-branch button.ignore-use").First.ClickAsync();
        await page.ClickAsync("button.cancel-edit");
        await search.ClickAsync();
        await page.Keyboard.TypeAsync("Ctrl ");
        change.SetResult();
        await Assertions.Expect(page.Locator("button.add-known-shortcut")).ToBeEnabledAsync();
        await page.Keyboard.TypeAsync("T");
        await Assertions.Expect(search).ToBeFocusedAsync();
        await Assertions.Expect(search).ToHaveValueAsync("Ctrl T");
    }

    // Backlog 267. A click on an empty place gives the focus to the page container, and a click on the page title to
    // the title. Neither is a control, and neither can be turned off.
    [Fact]
    public async Task AddPanelOfKnownShortcuts_AfterAClickBesideTheControls_KeepsTheFocus()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        ILocator add = page.Locator("button.add-known-shortcut");
        ILocator save = page.Locator("button.commit-edit");
        ILocator cancel = page.Locator("button.cancel-edit");
        ILocator ignore = page.Locator(".desktop-branch button.ignore-use").First;
        TaskCompletionSource answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/v1/knownshortcuts", async route =>
        {
            if (route.Request.Method == "POST")
                await answer.Task;
            await route.ContinueAsync();
        });

        await add.ClickAsync();
        await save.ClickAsync();
        await page.GetByRole(AriaRole.Heading, new() { Name = "Record a shortcut you know about" }).ClickAsync();
        await Assertions.Expect(page.Locator("#main-content")).ToBeFocusedAsync();
        answer.SetResult();
        await Assertions.Expect(page.Locator("#known-shortcut-key-error")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("input[data-test=\"known-shortcut-key-picker\"]")).ToBeFocusedAsync();

        TaskCompletionSource change = await HoldRowChangeAsync(page);
        await ignore.ClickAsync();
        await cancel.ClickAsync();
        await page.Locator("h1").ClickAsync();
        change.SetResult();
        await Assertions.Expect(add).ToBeFocusedAsync();

        // A menu link is a control, so it keeps the focus.
        change = await HoldRowChangeAsync(page);
        ILocator link = page.Locator("a.mud-nav-link").First;
        await add.ClickAsync();
        await ignore.ClickAsync();
        await cancel.ClickAsync();
        await link.FocusAsync();
        change.SetResult();
        await Assertions.Expect(add).ToBeEnabledAsync();
        await Assertions.Expect(link).ToBeFocusedAsync();
    }

    private static Task PressEnterAsync(ILocator button) => button.PressAsync("Enter", new() { Delay = 100 });

    // The change runs until the test sets the result. The request then fails, so the record stays as it was.
    private static async Task<TaskCompletionSource> HoldRowChangeAsync(IPage page)
    {
        TaskCompletionSource change = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync("**/api/v1/knownshortcuts/ignore", async route =>
        {
            await change.Task;
            await route.AbortAsync();
        });
        return change;
    }

    private static async Task AssertRingsAsync(IPage page, ILocator row, string ringColour, string barColour)
    {
        // Real Tab presses prove the nav link is reachable by keyboard. They also put the
        // browser in keyboard mode, so the focus() calls below match :focus-visible.
        ILocator navLink = page.Locator("a.mud-nav-link", new() { HasTextString = "Hotkeys" });
        await TabToAsync(page, navLink);
        await AssertRingAsync(navLink, navLink, ringColour, offset: "-2px");

        await AssertRingAsync(page.Locator(".desktop-branch button.add-hotstring"), null, ringColour, offset: "2px");
        await AssertRingAsync(row.Locator("button.edit"), null, ringColour, offset: "2px");

        // A checkbox hides its input inside a MudBlazor button, so the ring is on that button.
        await AssertRingAsync(row.Locator("td:first-child input[type=checkbox]"),
            row.Locator("td:first-child .mud-button-root"), ringColour, offset: "2px");

        // The app bar's ring takes the bar's own text colour.
        await AssertRingAsync(page.Locator("header button.drawer-toggle"), null, barColour, offset: "2px");
    }

    // Focuses `focusTarget` unless it already has focus, proves it matches :focus-visible, then
    // checks the ring on `ringHost`, which defaults to the focus target.
    internal static async Task AssertRingAsync(ILocator focusTarget, ILocator? ringHost, string colour, string offset)
    {
        ILocator host = ringHost ?? focusTarget;
        if (!await focusTarget.EvaluateAsync<bool>("el => el === document.activeElement"))
        {
            await Assertions.Expect(host).ToHaveCSSAsync("outline-style", "none");
            await focusTarget.FocusAsync();
        }

        (await focusTarget.EvaluateAsync<bool>("el => el.matches(':focus-visible')"))
            .Should().BeTrue("a ring only shows on keyboard focus");
        await Assertions.Expect(host).ToHaveCSSAsync("outline-style", "solid");
        await Assertions.Expect(host).ToHaveCSSAsync("outline-width", "2px");
        await Assertions.Expect(host).ToHaveCSSAsync("outline-offset", offset);
        await Assertions.Expect(host).ToHaveCSSAsync("outline-color", colour);
    }

    // Presses Tab until `target` has focus. Twenty presses is more than the app bar and the nav
    // menu hold together, so a target that never gets focus fails here.
    internal static async Task TabToAsync(IPage page, ILocator target)
    {
        bool reached = false;
        for (int press = 0; press < 20 && !reached; press++)
        {
            await page.Keyboard.PressAsync("Tab");
            reached = await target.EvaluateAsync<bool>("el => el === document.activeElement");
        }

        reached.Should().BeTrue("twenty Tab presses must reach the target");
    }

    private static async Task SeedHotstringAsync(StackFixture fixture, string trigger)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Hotstrings.Add(new HotstringBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid)
            .WithTrigger(trigger)
            .WithReplacement("by the way")
            .Build());

        await db.SaveChangesAsync();
    }

    private static async Task SeedHotkeyAsync(StackFixture fixture, string description)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Hotkeys.Add(new HotkeyBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid)
            .WithDescription(description)
            .WithRun("notepad.exe")
            .Build());

        await db.SaveChangesAsync();
    }
}
