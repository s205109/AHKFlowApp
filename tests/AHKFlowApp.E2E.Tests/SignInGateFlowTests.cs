using AHKFlowApp.E2E.Tests.Fixtures;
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
}
