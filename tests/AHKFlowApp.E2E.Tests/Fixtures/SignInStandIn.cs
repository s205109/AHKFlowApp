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
    /// <summary>
    /// Call this before the context opens its first page. Without a user, the app is signed out.
    /// <paramref name="userAfterLogIn"/> is the user that a login gives. It lasts until the app loads again.
    /// With <paramref name="stateStaysUnknown"/> the app never learns who the user is. With
    /// <paramref name="firstLogInFails"/> only the first login fails.
    /// </summary>
    public static async Task UseAsync(IBrowserContext context, string appUrl, (string Name, string Address)? user,
        (string Name, string Address)? userAfterLogIn = null, bool stateStaysUnknown = false,
        bool firstLogInFails = false)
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
        string signedInUser = ToScript(user);
        string userOfTheLogin = ToScript(userAfterLogIn);
        string answerForUser = stateStaysUnknown ? "new Promise(() => {})" : "done(user)";
        int failingLogIns = firstLogInFails ? 1 : 0;
        string script =
            $$"""
            const done = value => Promise.resolve(value);
            window.signOutCalls = 0;
            let user = {{signedInUser}};
            let failingLogIns = {{failingLogIns}};
            window.AuthenticationService = {
                init: () => done(),
                getUser: () => {{answerForUser}},
                getAccessToken: () => done({
                    status: 'success',
                    token: { value: 'x', grantedScopes: [], expires: '2099-01-01T00:00:00Z' },
                }),
                // The state holds the page to return to. Without it, Blazor goes to Home.
                signIn: context => {
                    if (failingLogIns-- > 0) return done({ status: 'failure', errorMessage: 'The first login fails.' });
                    user = {{userOfTheLogin}} ?? user;
                    return done({ status: 'success', state: context.state });
                },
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

    private static string ToScript((string Name, string Address)? user) =>
        user is { } known
            ? JsonSerializer.Serialize(new { name = known.Name, preferred_username = known.Address })
            : "null";
}
