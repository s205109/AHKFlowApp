using System.Security.Claims;
using AHKFlowApp.UI.Blazor.Shared;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Shared;

public sealed class LoginDisplayTests : BunitContext, IAsyncLifetime
{
    // Fixed at a morning UTC moment (default local time zone in test runs) so the greeting
    // assertions below are deterministic regardless of the machine's wall-clock time.
    private static readonly FakeTimeProvider MorningClock =
        new(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero));

    public LoginDisplayTests()
    {
        Services.AddAuthorizationCore();
        Services.AddSingleton<IAuthorizationService, AllowAuthorizationService>();
        Services.AddMudServices();
        Services.AddSingleton<TimeProvider>(MorningClock);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    // MudBlazor's PopoverService is IAsyncDisposable-only; bUnit sync Dispose throws on
    // teardown when it's been instantiated (e.g. when MudTooltip is rendered in tests).
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void LoginDisplay_WhenUserIsAuthenticatedInTestAuthMode_ShowsPlainTextInsteadOfAButton()
    {
        // Arrange — UseTestProvider suppresses real sign-out for the whole session. A control that
        // can never work is not a control, so this state renders text.
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: true));
        Services.AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(isAuthenticated: true));

        // Act
        Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Assert
        IElement note = cut.Find("[data-test=\"local-install-note\"]");
        note.TextContent.Should().Contain("Local install — no sign-out");
        // MudText renders Typo.body2 as a <p> unless HtmlTag says otherwise, and a block element
        // breaks the app bar's inline row.
        note.TagName.Should().Be("SPAN");
        cut.FindAll("button").Should().BeEmpty();
    }

    [Fact]
    public void LoginDisplay_WhenUserIsAnonymous_NavigatesToAuthenticationLogin()
    {
        // Arrange
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: false));
        Services.AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(isAuthenticated: false));

        // Act
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        cut.Find("button").Click();

        // Assert
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/authentication/login");
    }

    [Fact]
    public void LoginDisplay_WhenUserIsAuthenticated_NavigatesToAuthenticationLogout()
    {
        // Arrange
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: false));
        Services.AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(isAuthenticated: true));

        // Act
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        cut.Find("button").Click();

        // Assert
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/authentication/logout");
    }

    [Fact]
    public void LoginDisplay_WhenUserIsAuthenticatedWithName_ShowsTimeOfDayGreeting()
    {
        // Arrange — MorningClock (registered in the constructor) is 09:00 UTC
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: true));
        Services.AddScoped<AuthenticationStateProvider>(
            _ => new StubAuthenticationStateProvider(isAuthenticated: true, name: "Test User"));

        // Act — MudTooltip requires MudPopoverProvider in the render tree
        Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Assert — the name is its own bold element, so the text is read and not the markup
        cut.Find(".greeting").TextContent.Should().Be("Good morning, Test User");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void LoginDisplay_WhenUserIsAuthenticatedWithNoName_RendersNoGreeting(string? name)
    {
        // Arrange — identity is authenticated but carries no name
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: true));
        Services.AddScoped<AuthenticationStateProvider>(
            _ => new StubAuthenticationStateProvider(isAuthenticated: true, name: name));

        // Act — MudTooltip requires MudPopoverProvider in the render tree
        Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Assert
        cut.Markup.Should().NotContain("Good morning")
            .And.NotContain("Good afternoon")
            .And.NotContain("Good evening");
    }

    private static IConfiguration BuildConfiguration(bool useTestAuth) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:UseTestProvider"] = useTestAuth.ToString()
            })
            .Build();

    private sealed class StubAuthenticationStateProvider(bool isAuthenticated, string? name = "Test User")
        : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            ClaimsIdentity identity = isAuthenticated
                ? name is null
                    ? new ClaimsIdentity(authenticationType: "Test")
                    : new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], authenticationType: "Test")
                : new ClaimsIdentity();

            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
        }
    }

    private sealed class AllowAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName)
            => Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());
    }
}
