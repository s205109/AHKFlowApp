using System.Text.Json;
using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// Gives a browser test a user who is not on a local install, or no user at all. The app runs its real
/// sign-in code. Only its settings and Microsoft's sign-in script are replaced, so nothing goes to
/// Microsoft. A new version of Microsoft.Authentication.WebAssembly.Msal can call a function that
/// this script does not have. Then add it here.
/// </summary>
internal static class SignInStandIn
{
    /// <summary>Call this before the context opens its first page. Without a user, the app is signed out.</summary>
    public static async Task UseAsync(IBrowserContext context, string appUrl, (string Name, string Address)? user)
    {
        string settings = JsonSerializer.Serialize(new
        {
            Auth = new { UseTestProvider = false },
            ApiHttpClient = new { BaseAddress = $"{appUrl}/" },
            AzureAd = new
            {
                Instance = "https://login.invalid/",
                TenantId = "11111111-1111-1111-1111-111111111111",
                ClientId = "22222222-2222-2222-2222-222222222222",
            },
        });
        string signedInUser = user is { } signedIn
            ? JsonSerializer.Serialize(new { name = signedIn.Name, preferred_username = signedIn.Address })
            : "null";
        string script =
            $$"""
            const done = value => Promise.resolve(value);
            window.signOutCalls = 0;
            window.AuthenticationService = {
                init: () => done(),
                getUser: () => done({{signedInUser}}),
                getAccessToken: () => done({
                    status: 'success',
                    token: { value: 'x', grantedScopes: [], expires: '2099-01-01T00:00:00Z' },
                }),
                signIn: () => done({ status: 'success' }),
                completeSignIn: () => done({ status: 'success' }),
                signOut: () => { window.signOutCalls++; return done({ status: 'redirect' }); },
                completeSignOut: () => done({ status: 'success' }),
            };
            """;

        await context.RouteAsync("**/appsettings*.json*",
            route => route.FulfillAsync(new() { ContentType = "application/json", Body = settings }));
        await context.RouteAsync("**/AuthenticationService.js*",
            route => route.FulfillAsync(new() { ContentType = "application/javascript", Body = script }));
    }
}
