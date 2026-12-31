using System.Text.Json;
using AHKFlowApp.UI.Blazor.Auth;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Layout;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

public sealed class SettingsPageTests : BunitContext, IAsyncLifetime
{
    private readonly IUserPreferencesService _prefs = Substitute.For<IUserPreferencesService>();
    private readonly IWebAssemblyHostEnvironment _env = Substitute.For<IWebAssemblyHostEnvironment>();
    private readonly IPreferencesApiClient _account = Substitute.For<IPreferencesApiClient>();
    private readonly ExpiredSession _session = new();
    private readonly FakeTimeProvider _time = new();

    public SettingsPageTests()
    {
        _env.Environment.Returns("Production");
        Services.AddSingleton(_prefs);
        Services.AddSingleton(_env);
        Services.AddSingleton<AHKFlowApp.UI.Blazor.Helpers.SettingsSaveOrder>();
        Services.AddSingleton<ISnackbar>(Substitute.For<ISnackbar>());
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void Page_OnLoad_RendersCurrentPreferences()
    {
        _prefs.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(50, true));

        Render<MudPopoverProvider>();
        IRenderedComponent<Settings> cut = Render<Settings>();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Settings"));
        cut.Markup.Should().Contain("Rows per page");
        cut.Markup.Should().Contain("Default theme");
    }

    [Theory]
    [InlineData(true, ApiResultStatus.Ok, "success", "Settings saved.")]
    [InlineData(false, ApiResultStatus.Ok, "success", "Settings saved.")]
    [InlineData(true, ApiResultStatus.NetworkError, "error",
        "Your settings may not be saved in your account. Unable to reach the API. Check your connection and try again.")]
    [InlineData(true, ApiResultStatus.Forbidden, "error",
        "Your settings are not saved in your account. You do not have permission to perform this action.")]
    [InlineData(true, ApiResultStatus.SessionExpired, "error",
        "Your session expired. Log in again to continue.", "Your settings are not saved in your account.")]
    public async Task Save_WithEachAnswerOfTheAccount_SaysWhatHappened(
        bool signedIn, ApiResultStatus answer, string look, params string[] texts)
    {
        IRenderedComponent<ToastProvider> toasts = UseTheAccount(signedIn);
        AnswerSave(answer);
        IRenderedComponent<Settings> cut = Render<Settings>();
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<int>>().Instance.ValueChanged.InvokeAsync(25));
        await cut.InvokeAsync(() => cut.FindComponent<MudSelect<bool>>().Instance.ValueChanged.InvokeAsync(false));

        cut.Find("button.save-settings").Click();

        AssertShown(toasts, texts);
        toasts.FindAll(".mud-snackbar")[^1].ClassList.Should().Contain($"mud-alert-text-{look}");
        await _account.Received(signedIn ? 1 : 0)
            .UpdateAsync(new UpdateUserPreferenceDto(25, false), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Save_AgainAfterAFailure_TakesTheOldAnswerAway()
    {
        IRenderedComponent<ToastProvider> toasts = UseTheAccount(signedIn: true);
        AnswerSave(ApiResultStatus.ServerError);
        IRenderedComponent<Settings> cut = Render<Settings>();
        cut.Find("button.save-settings").Click();
        AssertShown(toasts, "Your settings may not be saved in your account. An unexpected error occurred.");

        AnswerSave(ApiResultStatus.Ok);
        cut.Find("button.save-settings").Click();

        AssertShown(toasts, "Settings saved.");
        // The user changed nothing, so both saves send the values that the page loaded.
        _account.Received(2).UpdateAsync(new UpdateUserPreferenceDto(50, true), Arg.Any<CancellationToken>());
    }

    // A save can still wait for its answer when the user leaves Settings, comes back and saves again.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task Save_WhileASaveOfAnEarlierVisitWaits_ShowsOnlyTheAnswerOfTheNewestSave(
        bool olderAnswersFirst, bool olderThrows)
    {
        const string refused = "Your settings are not saved in your account. You do not have permission to perform this action.";
        IRenderedComponent<ToastProvider> toasts = UseTheAccount(signedIn: true);
        TaskCompletionSource<ApiResult<UserPreferenceDto>> older = new();
        TaskCompletionSource<ApiResult<UserPreferenceDto>> newer = new();
        _account.UpdateAsync(Arg.Any<UpdateUserPreferenceDto>(), Arg.Any<CancellationToken>())
            .Returns(older.Task, newer.Task);
        IRenderedComponent<Settings> earlierVisit = Render<Settings>();
        earlierVisit.Find("button.save-settings").Click();
        IRenderedComponent<Settings> visit = Render<Settings>();
        visit.Find("button.save-settings").Click();

        Task AnswerOlder() => AnswerAsync(earlierVisit, older, ApiResult<UserPreferenceDto>.Ok(new UserPreferenceDto(50, true)));
        Task AnswerNewer() => AnswerAsync(visit, newer, ApiResult<UserPreferenceDto>.Failure(ApiResultStatus.Forbidden, null));

        if (olderAnswersFirst)
        {
            await AnswerOlder();
            await AnswerNewer();

            AssertShown(toasts, refused);
        }
        else
        {
            await AnswerNewer();
            AssertShown(toasts, refused);
            Wait(toasts, TimeSpan.FromSeconds(10));
            AssertShown(toasts);
            if (olderThrows)
            {
                await earlierVisit.InvokeAsync(() => older.SetException(new JsonException("Not JSON")));
                // The page passes the exception on, also for an old save.
                (await Renderer.UnhandledException).Should().BeOfType<JsonException>();
            }
            else
            {
                await AnswerOlder();
            }

            // Not WaitForAssertion, which would throw the exception again.
            toasts.FindAll(".mud-snackbar-content-message").Should().BeEmpty();
        }
    }

    [Fact]
    public void Page_HasSaveButton()
    {
        _prefs.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);

        Render<MudPopoverProvider>();
        IRenderedComponent<Settings> cut = Render<Settings>();

        cut.WaitForAssertion(() => cut.Find("button.save-settings").Should().NotBeNull());
    }

    // The real service and the real toasts. Only the login state and the API are doubles.
    private IRenderedComponent<ToastProvider> UseTheAccount(bool signedIn)
    {
        AuthenticationStateProvider signIn = Substitute.For<AuthenticationStateProvider>();
        signIn.GetAuthenticationStateAsync().Returns(signedIn ? PageSignIn.SignedIn : PageSignIn.SignedOut);
        _account.GetAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<UserPreferenceDto>.Ok(new UserPreferenceDto(50, true)));
        JSInterop.Setup<string?>("localStorage.getItem", "ahkflow.prefs.rowsPerPage").SetResult("50");
        JSInterop.Setup<string?>("localStorage.getItem", "ahkflow.prefs.darkMode").SetResult("True");
        Services.AddSingleton<IUserPreferencesService>(services => new HybridUserPreferencesService(
            signIn, _account, new LocalStorageUserPreferencesService(services.GetRequiredService<IJSRuntime>())));
        Services.AddSingleton<TimeProvider>(_time);
        Services.AddScoped<ISnackbar, AppSnackbar>();
        Services.AddSingleton(_session);

        Render<MudPopoverProvider>();
        IRenderedComponent<ToastProvider> toasts = Render<ToastProvider>();
        Render<ExpiredSessionToast>();
        return toasts;
    }

    private void AnswerSave(ApiResultStatus status) =>
        _account.UpdateAsync(Arg.Any<UpdateUserPreferenceDto>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            if (status == ApiResultStatus.SessionExpired)
                _session.Report(new HttpRequestMessage());
            UpdateUserPreferenceDto saved = call.Arg<UpdateUserPreferenceDto>();
            return status == ApiResultStatus.Ok
                ? ApiResult<UserPreferenceDto>.Ok(new UserPreferenceDto(saved.RowsPerPage, saved.DarkMode))
                : ApiResult<UserPreferenceDto>.Failure(status, null);
        });

    // Sends the answer, and waits until the page that asked for it is ready again.
    private static async Task AnswerAsync(IRenderedComponent<Settings> page,
        TaskCompletionSource<ApiResult<UserPreferenceDto>> save, ApiResult<UserPreferenceDto> answer)
    {
        await page.InvokeAsync(() => save.SetResult(answer));
        page.WaitForAssertion(() => page.Find("button.save-settings").HasAttribute("disabled").Should().BeFalse());
    }

    // The clock goes in small steps, because a toast starts its next timer during a step.
    private void Wait(IRenderedComponent<ToastProvider> toasts, TimeSpan time)
    {
        for (TimeSpan passed = TimeSpan.Zero; passed < time; passed += TimeSpan.FromMilliseconds(200))
        {
            // The render gives a new toast its clock. bUnit renders on another thread.
            toasts.WaitForState(() => true);
            _time.Advance(TimeSpan.FromMilliseconds(200));
        }
    }

    private static void AssertShown(IRenderedComponent<ToastProvider> toasts, params string[] texts) =>
        toasts.WaitForAssertion(() => toasts.FindAll(".mud-snackbar-content-message")
            .Select(message => message.TextContent.Trim()).Should().Equal(texts));
}
