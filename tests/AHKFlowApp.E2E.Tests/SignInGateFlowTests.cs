using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 257. "Log in" returns the user to the page they were on. Only a browser runs Blazor's login code.
/// </summary>
[Collection(E2ECollectionB.Name)]
public sealed class SignInGateFlowTests(StackFixtureB fixture) : IAsyncLifetime
{
    private static readonly (string Name, string Address) User = ("Anna Vries", "anna@example.com");

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/categories?a=1#part", ".sign-in-gate", "/categories?a=1#part")]
    [InlineData("/categories?a=1#part", "header", "/categories?a=1#part")]
    // A return to the page for a failed login would show the old error again.
    [InlineData("/authentication/login-failed?message=test", "header", "/")]
    public async Task LogIn_FromAnyPlace_EndsSignedInWhereTheUserWas(string start, string logInIsIn, string end)
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 1440, Height = 900 } });
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: null, userAfterLogIn: User);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}{start}");

        await page.Locator(logInIsIn).GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();

        await Assertions.Expect(page.Locator(".mud-snackbar")).ToHaveTextAsync("Signed in as Anna Vries.");
        await Assertions.Expect(page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Account", Exact = true }))
            .ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}{end}");
        if (end.StartsWith("/categories", StringComparison.Ordinal))
        {
            // A row with its buttons comes from the API, so the page has its data.
            await Assertions.Expect(page.Locator("button.start-edit").First).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".sign-in-gate")).ToHaveCountAsync(0);
        }
    }

    [Fact]
    public async Task LogIn_AgainAfterAFailedLogin_GoesHome()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 1440, Height = 900 } });
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: null, userAfterLogIn: User with { Name = " " },
            firstLogInFails: true, logInWaits: true);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/categories");

        await page.Locator(".sign-in-gate").GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
        // Backlog 262. The whole window says that a login runs.
        await Assertions.Expect(page.GetByRole(AriaRole.Progressbar, new() { Name = "Signing you in…", Exact = true }))
            .ToBeVisibleAsync();
        // It covers the app, so the keyboard must not reach a control behind it, such as the menu.
        await page.Keyboard.PressAsync("Shift+Tab");
        await Assertions.Expect(page.Locator(".mud-layout :focus")).ToHaveCountAsync(0);
        await page.EvaluateAsync("finishLogIn()");
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}/authentication/login-failed");

        await page.EvaluateAsync("delete window.finishLogIn");
        await page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
        await page.WaitForFunctionAsync("() => window.finishLogIn !== undefined");
        await page.EvaluateAsync("finishLogIn()");

        // This user has no name.
        await Assertions.Expect(page.Locator(".mud-snackbar")).ToHaveTextAsync("Signed in.");
        await Assertions.Expect(page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Account", Exact = true }))
            .ToBeVisibleAsync();
        await Assertions.Expect(page).ToHaveURLAsync($"{fixture.Spa.BaseUrl}/");
    }

    /// <summary>The router must not hold a page with a gate back while it waits for the login state.</summary>
    [Fact]
    public async Task GatedPage_WhileTheLoginStateIsUnknown_ShowsItsTitleAndAnEmptyPanel()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(
            new() { ViewportSize = new() { Width = 1440, Height = 900 } });
        await SignInStandIn.UseAsync(ctx, fixture.Spa.BaseUrl, user: User, stateStaysUnknown: true);
        List<string> listRequests = [];
        ctx.Request += (_, request) =>
        {
            if (request.Url.Contains("/api/v1/categories", StringComparison.OrdinalIgnoreCase))
                listRequests.Add(request.Url);
        };
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/categories");

        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Categories");
        await Assertions.Expect(page.Locator(".sign-in-gate")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".sign-in-gate > *")).ToHaveCountAsync(0);
        listRequests.Should().BeEmpty();
    }
}
