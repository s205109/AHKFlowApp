using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace AHKFlowApp.UI.Blazor.Auth;

/// <summary>
/// Attaches a Bearer token to outgoing API requests when the user is authenticated.
/// Requests proceed unauthenticated when no token is available, allowing [AllowAnonymous]
/// endpoints (e.g. /health) to work without a login.
/// </summary>
internal sealed class ApiAuthorizationMessageHandler(
    IAccessTokenProvider tokenProvider,
    AuthenticationStateProvider authentication,
    ExpiredSession expiredSession,
    IConfiguration configuration) : DelegatingHandler
{
    private readonly string[] _scopes = [AzureAdSettings.Resolve(configuration).Scope];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        AccessTokenResult tokenResult = await tokenProvider.RequestAccessToken(
            new AccessTokenRequestOptions { Scopes = _scopes });

        bool hasToken = tokenResult.TryGetToken(out AccessToken? token);
        if (hasToken)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token!.Value);
        }

        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);

        if (!hasToken && response.StatusCode == HttpStatusCode.Unauthorized && await IsUserKnownAsync())
        {
            expiredSession.Report(request);
        }

        return response;
    }

    private async Task<bool> IsUserKnownAsync() =>
        (await authentication.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated is true;
}
