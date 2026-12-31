using AHKFlowApp.UI.Blazor.Auth;
using AHKFlowApp.UI.Blazor.Layout;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Layout;

/// <summary>Backlog 258. The message for an expired session, from the first failed request to the login.</summary>
public sealed class ExpiredSessionToastTests : BunitContext
{
    private const string Message = "Your session expired. Log in again to continue.";

    private readonly FakeTimeProvider _clock = new();
    private readonly ExpiredSession _session = new();
    private readonly IRenderedComponent<ToastProvider> _toasts;

    public ExpiredSessionToastTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<TimeProvider>(_clock);
        Services.AddScoped<ISnackbar, AppSnackbar>();
        Services.AddSingleton(_session);
        _toasts = Render<ToastProvider>();
        Render<ExpiredSessionToast>();
    }

    [Fact]
    public async Task Toast_AfterManyFailures_IsOneAndStays_AndComesBackAfterItWasClosed()
    {
        await FailAsync();
        await FailAsync();
        // The text that a page gets for this failure. It must not give an empty toast.
        await _toasts.InvokeAsync(() => Services.GetRequiredService<ISnackbar>().Add("", Severity.Error));
        AssertShown(Message);
        _toasts.Find(".mud-snackbar").ClassList.Should().Contain("mud-alert-text-warning");

        Services.GetRequiredService<NavigationManager>().NavigateTo("profiles");
        for (int i = 0; i < 300; i++)
            Advance();
        AssertShown(Message);

        await _toasts.InvokeAsync(() => _toasts.Find(".mud-snackbar-close-button").Click());
        Advance();
        Advance();
        AssertShown();

        await FailAsync();
        AssertShown(Message);
    }

    [Fact]
    public async Task LogIn_InTheToast_StartsTheLoginAndClosesTheToast()
    {
        await FailAsync();

        await _toasts.InvokeAsync(() => _toasts.Find(".mud-snackbar-action-button").Click());

        Services.GetRequiredService<NavigationManager>().Uri.Should().EndWith("/authentication/login");
        Advance();
        Advance();
        AssertShown();
    }

    private Task FailAsync() => _toasts.InvokeAsync(() => _session.Report(new HttpRequestMessage()));

    private void Advance()
    {
        _toasts.WaitForState(() => true);
        _clock.Advance(TimeSpan.FromMilliseconds(200));
    }

    private void AssertShown(params string[] texts) => _toasts.WaitForAssertion(() =>
        _toasts.FindAll(".mud-snackbar-content-message").Select(message => message.TextContent.Trim())
            .Should().Equal(texts));
}
