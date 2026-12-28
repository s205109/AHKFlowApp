using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

/// <summary>The login state changes while a page is open. The header keeps no count from before.</summary>
public sealed class SignInChangePagesTests : BunitContext, IAsyncLifetime
{
    private readonly ChangeableSignIn _signIn = new();
    private readonly IHotstringsApiClient _hotstrings = Substitute.For<IHotstringsApiClient>();
    private readonly IHotkeysApiClient _hotkeys = Substitute.For<IHotkeysApiClient>();
    private readonly IProfilesApiClient _profiles = Substitute.For<IProfilesApiClient>();
    private readonly ICategoriesApiClient _categories = Substitute.For<ICategoriesApiClient>();

    public SignInChangePagesTests()
    {
        Services.AddPageSignIn();
        Services.AddMudServices();
        Services.AddSingleton<AuthenticationStateProvider>(_signIn);
        Services.AddSingleton(_hotstrings);
        Services.AddSingleton(_hotkeys);
        Services.AddSingleton(_profiles);
        Services.AddSingleton(_categories);
        Services.AddSingleton(Substitute.For<IDownloadsApiClient>());
        Services.AddSingleton(Substitute.For<IKnownShortcutsApiClient>());
        Services.AddSingleton(Substitute.For<IKnownShortcutCatalog>());
        Services.AddSingleton(Substitute.For<IHotkeyKeyCatalog>());
        Services.AddSingleton(Substitute.For<IFileSaver>());
        IUserPreferencesService preferences = Substitute.For<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);
        Services.AddSingleton(preferences);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton<ProfileScriptDownloader>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Theory]
    [InlineData(typeof(Hotstrings))]
    [InlineData(typeof(Hotkeys))]
    [InlineData(typeof(Categories))]
    [InlineData(typeof(Profiles))]
    [InlineData(typeof(Downloads))]
    [InlineData(typeof(RecycleBin))]
    public async Task Header_AfterTheLoginStateChanges_ShowsNoOldCount(Type page)
    {
        AnswerEveryList();
        Render<MudPopoverProvider>();
        IRenderedComponent<CascadingAuthenticationState> cut = Render<CascadingAuthenticationState>(parameters =>
            parameters.AddChildContent(builder =>
            {
                builder.OpenComponent(0, page);
                builder.CloseComponent();
            }));
        cut.WaitForAssertion(() => cut.FindAll(".page-count").Should().NotBeEmpty());

        // From here on no list answers, so a count on the screen is an old one.
        AnswerNoList();
        await cut.InvokeAsync(() => _signIn.Change(PageSignIn.SignedOut));
        cut.WaitForElement(".sign-in-gate button");
        cut.FindAll(".page-count").Should().BeEmpty("the user is signed out");

        await cut.InvokeAsync(() => _signIn.Change(PageSignIn.SignedIn));
        cut.WaitForAssertion(() => cut.FindAll(".sign-in-gate").Should().BeEmpty());
        cut.FindAll(".page-count").Should().BeEmpty("the new load has not answered");
    }

    private void AnswerEveryList()
    {
        _profiles.ListAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<IReadOnlyList<ProfileDto>>.Ok([]));
        _categories.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<CategoryDto>>.Ok(Empty<CategoryDto>()));
        _hotstrings.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(Empty<HotstringDto>()));
        _hotkeys.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotkeyDto>>.Ok(Empty<HotkeyDto>()));
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotstringDto[]>.Ok([]));
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotkeyDto[]>.Ok([]));
    }

    private void AnswerNoList()
    {
        _profiles.ListAsync(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>>().Task);
        _categories.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<PagedList<CategoryDto>>>().Task);
        _hotstrings.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<PagedList<HotstringDto>>>().Task);
        _hotkeys.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>>().Task);
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<DeletedHotstringDto[]>>().Task);
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ApiResult<DeletedHotkeyDto[]>>().Task);
    }

    private static PagedList<T> Empty<T>() => new([], 1, 10, 0, 0, false, false);

    private sealed class ChangeableSignIn : AuthenticationStateProvider
    {
        private Task<AuthenticationState> _state = PageSignIn.SignedIn;

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state;

        public void Change(Task<AuthenticationState> state)
        {
            _state = state;
            NotifyAuthenticationStateChanged(state);
        }
    }
}
