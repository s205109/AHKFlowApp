using AHKFlowApp.UI.Blazor.Shared;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Shared;

/// <summary>
/// Backlog 262. The layer covers the whole app. When Microsoft sends a user back and no login is running, Blazor
/// stays on it, so it needs a way out. The browser tests log in at once, so none of them sees the button.
/// </summary>
public sealed class SigningInTests : BunitContext
{
    [Fact]
    public void SigningIn_WhenItTakesLong_ShowsAWayBackToHome()
    {
        FakeTimeProvider clock = new();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<TimeProvider>(clock);
        IRenderedComponent<SigningIn> page = Render<SigningIn>();

        clock.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
        page.FindAll("a").Should().BeEmpty("a normal login is shorter");

        clock.Advance(TimeSpan.FromMilliseconds(1));
        page.WaitForAssertion(() => page.Find("a[href='/']").TextContent.Trim().Should().Be("Back to home"));
    }
}
