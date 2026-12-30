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
    /// Gives the app the settings of a real login, and leaves the login script of the package alone. The address in
    /// the settings does not exist, so nothing goes to Microsoft. Call this before the context opens its first page.
    /// </summary>
    public static Task UseRealScriptAsync(IBrowserContext context, string appUrl)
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
        return context.RouteAsync("**/appsettings*.json*",
            route => route.FulfillAsync(new() { ContentType = "application/json", Body = settings }));
    }

    /// <summary>
    /// Call this before the context opens its first page. Without a user, the app is signed out.
    /// <paramref name="userAfterLogIn"/> is the user that a login gives. It lasts until the app loads again.
    /// With <paramref name="stateStaysUnknown"/> the app never learns who the user is. With
    /// <paramref name="firstLogInFails"/> only the first login fails. With <paramref name="logInWaits"/> a login
    /// waits until the test calls <c>finishLogIn()</c> in the page. With <paramref name="sessionIsExpired"/> the
    /// session is over before the app starts. A logout leaves the app and comes back to
    /// the address that Microsoft sends a user to, so the app loads again, as in real use.
    /// </summary>
    public static async Task UseAsync(IBrowserContext context, string appUrl, (string Name, string Address)? user,
        (string Name, string Address)? userAfterLogIn = null, bool stateStaysUnknown = false,
        bool firstLogInFails = false, bool logInWaits = false, bool sessionIsExpired = false)
    {
        string signedInUser = ToScript(user);
        string userOfTheLogin = ToScript(userAfterLogIn);
        string answerForUser = stateStaysUnknown ? "new Promise(() => {})" : "done(user)";
        int failingLogIns = firstLogInFails ? 1 : 0;
        string waitForTheTest = logInWaits ? "await new Promise(resolve => window.finishLogIn = resolve);" : "";
        string expireAtTheStart = sessionIsExpired ? "window.expireSession();" : "";
        string script =
            $$"""
            const done = value => Promise.resolve(value);
            const logOut = 'logOutState';
            let user = sessionStorage.getItem(logOut) ? null : {{signedInUser}};
            let failingLogIns = {{failingLogIns}};
            // As in real use, a reload keeps the state, and only a login ends it.
            const expired = 'sessionExpired';
            window.expireSession = () => sessionStorage.setItem(expired, 'true');
            {{expireAtTheStart}}
            window.AuthenticationService = {
                init: () => done(),
                getUser: () => {{answerForUser}},
                getAccessToken: () => done(sessionStorage.getItem(expired) ? { status: 'requiresRedirect' } : {
                    status: 'success',
                    token: { value: 'x', grantedScopes: [], expires: '2099-01-01T00:00:00Z' },
                }),
                // The state holds the page to return to. Without it, Blazor goes to Home.
                signIn: async context => {
                    {{waitForTheTest}}
                    if (failingLogIns-- > 0) return done({ status: 'failure', errorMessage: 'The first login fails.' });
                    user = {{userOfTheLogin}} ?? user;
                    sessionStorage.removeItem(expired);
                    return done({ status: 'success', state: context.state });
                },
                completeSignIn: () => done({ status: 'success' }),
                signOut: context => {
                    sessionStorage.setItem(logOut, JSON.stringify(context.state));
                    location.assign('/authentication/logout-callback');
                    return done({ status: 'redirect' });
                },
                completeSignOut: () => done({ status: 'success', state: JSON.parse(sessionStorage.getItem(logOut)) }),
            };
            """;

        await UseRealScriptAsync(context, appUrl);
        await context.RouteAsync("**/AuthenticationService.js*",
            route => route.FulfillAsync(new() { ContentType = "application/javascript", Body = script }));
        // The API of these tests accepts every request. The real one refuses a request without a token, except for Health.
        await context.RouteAsync("**/api/v1/**", route => route.Request.Headers.ContainsKey("authorization")
            || route.Request.Url.EndsWith("/api/v1/health", StringComparison.Ordinal)
            ? route.ContinueAsync()
            : route.FulfillAsync(new() { Status = 401 }));
    }

    private static string ToScript((string Name, string Address)? user) =>
        user is { } known
            ? JsonSerializer.Serialize(new { name = known.Name, preferred_username = known.Address })
            : "null";
}
