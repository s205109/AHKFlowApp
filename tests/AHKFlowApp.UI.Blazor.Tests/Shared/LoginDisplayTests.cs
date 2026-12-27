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
    public async Task LoginDisplay_OnALocalInstall_SaysSoInTheMenuAndHasNoLogOut()
    {
        // Arrange — UseTestProvider suppresses real sign-out for the whole session. A control that
        // can never work is not a control, so the menu says why there is none.
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: true));
        Services.AddScoped<AuthenticationStateProvider>(
            _ => new StubAuthenticationStateProvider(isAuthenticated: true, address: "local@example.com"));
        IRenderedComponent<MudPopoverProvider> popover = Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Act
        await OpenAccountMenuAsync(cut);

        // Assert
        popover.WaitForElement("[data-test=\"local-install-note\"]").TextContent.Trim()
            .Should().Be("Local install: you are always signed in.");
        popover.Markup.Should().NotContain("Log out").And.NotContain("local@example.com");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoginDisplay_WhenUserIsAnonymous_NavigatesToAuthenticationLogin(bool isPhone)
    {
        // Arrange
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: false));
        Services.AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(isAuthenticated: false));
        Render<MudPopoverProvider>();

        // Act
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>(login => login.Add(display => display.IsPhone, isPhone)));

        // Assert — a phone has an icon in place of the words
        IElement button = cut.Find("button");
        if (isPhone)
        {
            button.GetAttribute("aria-label").Should().Be("Log in");
            button.TextContent.Trim().Should().BeEmpty();
            button.QuerySelector("svg").Should().NotBeNull();
        }
        else
        {
            button.TextContent.Trim().Should().Be("Log in");
        }

        cut.Find("button").Click();
        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/authentication/login");
    }

    [Fact]
    public async Task LoginDisplay_WhenUserIsAuthenticated_NavigatesToAuthenticationLogout()
    {
        // Arrange
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: false));
        Services.AddScoped<AuthenticationStateProvider>(_ => new StubAuthenticationStateProvider(isAuthenticated: true));
        IRenderedComponent<MudPopoverProvider> popover = Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Act
        await OpenAccountMenuAsync(cut);
        popover.WaitForElement("[role=button]");
        await popover.InvokeAsync(() =>
            popover.FindAll("[role=button]").Single(entry => entry.TextContent.Trim() == "Log out").Click());

        // Assert — the menu closes first, and then it navigates
        cut.WaitForAssertion(() =>
            Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/authentication/logout"));
    }

    [Theory]
    [InlineData("Anna Vries", "anna@example.com", "AV")]
    [InlineData("Anna Vries", null, "AV")]
    [InlineData(null, "anna@example.com", "?")]
    [InlineData(null, null, "?")]
    public async Task AccountMenu_WithMissingDetails_ShowsWhatItHas(string? name, string? address, string initials)
    {
        // Arrange
        Services.AddSingleton<IConfiguration>(BuildConfiguration(useTestAuth: false));
        Services.AddScoped<AuthenticationStateProvider>(
            _ => new StubAuthenticationStateProvider(isAuthenticated: true, name: name, address: address));
        IRenderedComponent<MudPopoverProvider> popover = Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent<LoginDisplay>());

        // Act
        cut.Find("button[aria-label=\"Account\"]").TextContent.Trim().Should().Be(initials);
        await OpenAccountMenuAsync(cut);
        popover.WaitForElement("a[href=\"settings\"]");

        // Assert
        popover.FindAll(".account-name").Select(element => element.TextContent.Trim())
            .Should().Equal(name is null ? [] : [name]);
        popover.FindAll(".account-address").Select(element => element.TextContent.Trim())
            .Should().Equal(address is null ? [] : [address]);
        if (name is null && address is null)
        {
            popover.Find(".mud-list").FirstElementChild!.TextContent.Trim().Should().Be("Settings");
        }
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

    private static Task OpenAccountMenuAsync(IRenderedComponent<CascadingAuthenticationState> cut) =>
        cut.InvokeAsync(() => cut.Find("button[aria-label=\"Account\"]").Click());

    private static IConfiguration BuildConfiguration(bool useTestAuth) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:UseTestProvider"] = useTestAuth.ToString()
            })
            .Build();

    private sealed class StubAuthenticationStateProvider(
        bool isAuthenticated, string? name = "Test User", string? address = null)
        : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            List<Claim> claims = [];
            if (name is not null)
                claims.Add(new Claim(ClaimTypes.Name, name));
            if (address is not null)
                claims.Add(new Claim("preferred_username", address));

            ClaimsIdentity identity = isAuthenticated
                ? new ClaimsIdentity(claims, authenticationType: "Test")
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
