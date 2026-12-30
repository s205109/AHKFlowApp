using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 258. The session ends while a page is open. Only a browser runs Blazor's login code, and only a browser
/// knows whether a click and the keyboard reach the message.
/// </summary>
[Collection(E2ECollectionD.Name)]
public sealed class ExpiredSessionFlowTests(StackFixtureD fixture) : IAsyncLifetime
{
    private static readonly (string Name, string Address) User = ("Anna Vries", "anna@example.com");

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ExpiredSession_InTheBackgroundAndOnAPage_ShowsOneMessage_AndLogInBringsTheDataBack()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 1440, Height = 900 } });
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: User);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/health");
        ILocator toast = page.Locator(".mud-snackbar");
        ILocator logIn = LogInOf(page);

        await page.EvaluateAsync("expireSession()");
        // The page asks nothing that needs a token. Only the saved theme fails.
        await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(toast.Locator(".mud-snackbar-content-message"))
            .ToHaveTextAsync("Your session expired. Log in again to continue.");
        await AssertLookAsync(page, logIn, "dark", "rgb(86, 166, 214)");
        await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await AssertLookAsync(page, logIn, "light", "rgb(59, 143, 194)");

        // Health and the changelog need no token. So nothing brings the message back there, and it must have stayed.
        await page.RunAndWaitForResponseAsync(
            () => page.GetByRole(AriaRole.Button, new() { Name = "Refresh", Exact = true }).ClickAsync(),
            response => response.Url.EndsWith("/api/v1/health", StringComparison.Ordinal) && response.Ok);
        await page.Locator("a.mud-nav-link", new() { HasTextString = "Changelog" }).ClickAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Changelog");
        await Assertions.Expect(toast).ToHaveCountAsync(1);

        await page.Locator("a.mud-nav-link", new() { HasTextString = "Categories" }).ClickAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Categories");
        await Assertions.Expect(page.Locator(".mud-table-page-number-information")).ToHaveTextAsync("0-0 of 0");
        await Assertions.Expect(page.Locator("#main-content .mud-alert, #main-content .empty-list")).ToHaveCountAsync(0);
        await Assertions.Expect(toast).ToHaveCountAsync(1);

        await logIn.ClickAsync();
        await Assertions.Expect(toast.Filter(new() { HasText = "Signed in as Anna Vries." })).ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}/categories");
        await Assertions.Expect(page.Locator("button.start-edit").First).ToBeVisibleAsync();
        // The message is gone, and the requests after the login do not bring it back.
        await Assertions.Expect(toast).ToHaveCountAsync(1);
    }

    // A tab from yesterday.
    [Fact]
    public async Task ExpiredSession_BeforeTheAppStarts_ShowsTheMessage()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync();
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: User, sessionIsExpired: true);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/categories");

        await Assertions.Expect(LogInOf(page)).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".mud-snackbar")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("#main-content .mud-alert, #main-content .empty-list")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task LogIn_AboveAnOpenDialog_TakesAClickAndSignsIn()
    {
        await using IBrowserContext ctx = await NewPhoneAsync();
        IPage page = await OpenADialogThatCannotSaveAsync(ctx);
        ILocator logIn = LogInOf(page);
        ILocator dialog = page.GetByRole(AriaRole.Dialog);

        await Assertions.Expect(logIn).ToBeVisibleAsync();
        LocatorBoundingBoxResult box = (await logIn.BoundingBoxAsync())!;
        box.Width.Should().BeGreaterThanOrEqualTo(44);
        box.Height.Should().BeGreaterThanOrEqualTo(44);
        await Assertions.Expect(dialog.GetByLabel("Trigger", new() { Exact = true })).ToHaveValueAsync("btw");
        await Assertions.Expect(dialog.Locator(".mud-alert-text-error")).ToHaveCountAsync(0);

        await logIn.ClickAsync();
        await AssertSignedInOnHotstringsAsync(page);
    }

    [Fact]
    public async Task LogIn_AfterADialogCloses_WorksByKeyboard()
    {
        await using IBrowserContext ctx = await NewPhoneAsync();
        IPage page = await OpenADialogThatCannotSaveAsync(ctx);
        ILocator logIn = LogInOf(page);
        ILocator dialog = page.GetByRole(AriaRole.Dialog);
        await Assertions.Expect(logIn).ToBeVisibleAsync();

        await dialog.GetByRole(AriaRole.Button, new() { Name = "Close without saving", Exact = true }).ClickAsync();
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        for (int i = 0; i < 40 && !await logIn.EvaluateAsync<bool>("button => button === document.activeElement"); i++)
            await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(logIn).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Enter");
        await AssertSignedInOnHotstringsAsync(page);
    }

    private async Task<IBrowserContext> NewPhoneAsync()
    {
        IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 375, Height = 812 }, HasTouch = true });
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: User);
        return ctx;
    }

    // The session ends while the user fills in a new hotstring.
    private async Task<IPage> OpenADialogThatCannotSaveAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        ILocator dialog = page.GetByRole(AriaRole.Dialog);
        await page.Locator("button.add-hotstring-fab").ClickAsync();
        await dialog.GetByLabel("Trigger", new() { Exact = true }).FillAsync("btw");
        await dialog.GetByLabel("Replacement", new() { Exact = true }).FillAsync("by the way");
        await page.EvaluateAsync("expireSession()");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        return page;
    }

    private static ILocator LogInOf(IPage page) =>
        page.Locator(".mud-snackbar").GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true });

    private async Task AssertSignedInOnHotstringsAsync(IPage page)
    {
        await Assertions.Expect(page.Locator(".mud-snackbar", new() { HasTextString = "Signed in as Anna Vries." })).ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}/hotstrings");
        await Assertions.Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Assertions.Expect(LogInOf(page)).ToHaveCountAsync(0);
    }

    private static async Task AssertLookAsync(IPage page, ILocator logIn, string theme, string ring)
    {
        await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", theme);
        // MudBlazor gives a button in a toast the color of the text. That has more contrast, so only this sees it.
        string primary = await logIn.EvaluateAsync<string>(
            """
            button => {
                const probe = button.parentElement.appendChild(document.createElement('i'));
                probe.style.color = 'var(--mud-palette-primary)';
                const color = getComputedStyle(probe).color;
                probe.remove();
                return color;
            }
            """);
        await Assertions.Expect(logIn).ToHaveCSSAsync("color", primary);
        (await RenderedContrast.OfAsync(logIn)).Should().BeGreaterThanOrEqualTo(4.5, $"the button on a {theme} toast");
        await page.Keyboard.PressAsync("Tab");
        await KeyboardAccessFlowTests.AssertRingAsync(logIn, null, ring, offset: "2px");
        (await RenderedContrast.RingOfAsync(logIn)).Should().BeGreaterThanOrEqualTo(3, $"the ring on a {theme} toast");
        (await RenderedContrast.OfAsync(logIn)).Should().BeGreaterThanOrEqualTo(4.5, $"the focused button on a {theme} toast");
    }
}
