using AHKFlowApp.UI.Blazor.Layout;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Services;

/// <summary>
/// Backlog 262. MudBlazor has one time for every toast, so the app gives a warning and an error their own. The page
/// tests replace the toast service, so none of them sees a time or the limit.
/// </summary>
public sealed class AppSnackbarTests : BunitContext
{
    private static readonly TimeSpan Fade = TimeSpan.FromMilliseconds(200);

    private readonly FakeTimeProvider _clock = new();
    private readonly ISnackbar _toasts;
    private readonly IRenderedComponent<ToastProvider> _provider;

    public AppSnackbarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<TimeProvider>(_clock);
        Services.AddScoped<ISnackbar, AppSnackbar>();
        _toasts = Services.GetRequiredService<ISnackbar>();
        _provider = Render<ToastProvider>();
    }

    [Theory]
    [InlineData(Severity.Success, 3)]
    [InlineData(Severity.Info, 3)]
    [InlineData(Severity.Warning, 8)]
    [InlineData(Severity.Error, 8)]
    public void Toast_OfEachSeverity_ShowsForItsOwnTime(Severity severity, int seconds)
    {
        _toasts.Add("One", severity);

        ShowFor(TimeSpan.FromSeconds(seconds) - TimeSpan.FromMilliseconds(1));
        AssertShown("One");

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        _clock.Advance(Fade);
        AssertShown();
    }

    [Fact]
    public void FourthToast_WaitsForAPlace_AndAToastThatStaysTakesOne()
    {
        _toasts.Add("Stays", Severity.Warning, options => options.RequireInteraction = true);
        _toasts.Add("Two", Severity.Success);
        _toasts.Add("Three", Severity.Error);
        _toasts.Add("Four", Severity.Success);
        AssertShown("Stays", "Two", "Three");

        ShowFor(TimeSpan.FromSeconds(3));
        _clock.Advance(Fade);
        AssertShown("Stays", "Three", "Four");

        // Its time starts when it shows, not when it was added.
        ShowFor(TimeSpan.FromSeconds(3) - TimeSpan.FromMilliseconds(1));
        AssertShown("Stays", "Three", "Four");

        _clock.Advance(TimeSpan.FromMinutes(1));
        _clock.Advance(TimeSpan.FromMinutes(1));
        AssertShown("Stays");
    }

    // The clock goes in small steps. A timer that starts during a step counts from the end of that step, so after
    // one large step a toast that closed too early is still fading out, and still on the page.
    private void ShowFor(TimeSpan time)
    {
        Advance(Fade);
        for (TimeSpan left = time; left > TimeSpan.Zero; left -= Fade)
            Advance(left < Fade ? left : Fade);
    }

    private void Advance(TimeSpan time)
    {
        // The render gives a new toast its clock. bUnit renders on another thread.
        _provider.WaitForState(() => true);
        _clock.Advance(time);
    }

    private void AssertShown(params string[] texts) => _provider.WaitForAssertion(() =>
        _provider.FindAll(".mud-snackbar-content-message").Select(message => message.TextContent.Trim())
            .Should().Equal(texts));
}
