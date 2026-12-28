using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace AHKFlowApp.UI.Blazor.Tests;

/// <summary>What a test needs for a component that decides on the login state.</summary>
internal static class PageSignIn
{
    public static Task<AuthenticationState> SignedIn { get; } = Task.FromResult(new AuthenticationState(
        new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Test User")], authenticationType: "Test"))));

    public static Task<AuthenticationState> SignedOut { get; } = Task.FromResult(new AuthenticationState(
        new ClaimsPrincipal(new ClaimsIdentity())));

    /// <summary>The services of <c>AuthorizeView</c>, with Blazor's own authorization service.</summary>
    public static IServiceCollection AddPageSignIn(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddAuthorizationCore();
        // bUnit registers a placeholder of its own, so the real service has to be named again.
        services.AddSingleton<IAuthorizationService, DefaultAuthorizationService>();
        return services;
    }
}
