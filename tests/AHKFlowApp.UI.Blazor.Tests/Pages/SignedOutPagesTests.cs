using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

public sealed class SignedOutPagesTests : BunitContext, IAsyncLifetime
{
    private readonly List<object> _doubles = [];

    public SignedOutPagesTests()
    {
        Services.AddPageSignIn();
        Services.AddMudServices();

        AddDouble<IHotstringsApiClient>();
        AddDouble<IHotkeysApiClient>();
        AddDouble<IProfilesApiClient>();
        AddDouble<ICategoriesApiClient>();
        AddDouble<IDownloadsApiClient>();
        AddDouble<IKnownShortcutsApiClient>();
        AddDouble<IKnownShortcutCatalog>();
        AddDouble<IHotkeyKeyCatalog>();
        AddDouble<IFileSaver>();
        IUserPreferencesService preferences = AddDouble<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);

        Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        Services.AddSingleton<ProfileScriptDownloader>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    public static TheoryData<Type, string, string> Pages => new()
    {
        { typeof(Hotstrings), "Hotstrings", "Hotstrings are stored in your account. Log in to see and edit yours." },
        { typeof(Hotkeys), "Hotkeys", "Hotkeys are stored in your account. Log in to see and edit yours." },
        { typeof(KnownShortcuts), "Known shortcuts", "Your own records and silenced warnings are stored in your account. Log in to see and change them." },
        { typeof(Downloads), "Downloads", "Scripts are generated from your profiles. Log in to download yours." },
        { typeof(Profiles), "Profiles", "Profiles are stored in your account. Log in to see and edit yours." },
        { typeof(Categories), "Categories", "Categories are stored in your account. Log in to see and edit yours." },
        { typeof(RecycleBin), "Recycle Bin", "Deleted items are stored in your account. Log in to see and restore yours." },
    };

    [Theory]
    [MemberData(nameof(Pages))]
    public void Page_WithoutASignedInUser_AsksForNoData(Type page, string title, string text)
    {
        // Signed out, and then not known yet, as a second page beside the first.
        Render<MudPopoverProvider>();
        IRenderedComponent<DynamicComponent> signedOut = RenderPage(page, PageSignIn.SignedOut);

        signedOut.WaitForElement(".sign-in-gate").TextContent.Should()
            .Contain("You are not signed in.").And.Contain(text);
        signedOut.FindAll(".sign-in-gate button").Should().ContainSingle()
            .Which.TextContent.Trim().Should().Be("Log in");
        AssertNothingOfThePageBody(signedOut, title);

        IRenderedComponent<DynamicComponent> unknown =
            RenderPage(page, new TaskCompletionSource<AuthenticationState>().Task);

        unknown.Find(".sign-in-gate").Children.Should().BeEmpty();
        AssertNothingOfThePageBody(unknown, title);

        _doubles.SelectMany(substitute => substitute.ReceivedCalls())
            .Select(call => call.GetMethodInfo().Name)
            .Should().BeEmpty("a page without a signed-in user asks for no data");
    }

    private IRenderedComponent<DynamicComponent> RenderPage(Type page, Task<AuthenticationState> state) =>
        Render<DynamicComponent>(parameters => parameters
            .AddCascadingValue(state)
            .Add(component => component.Type, page));

    private static void AssertNothingOfThePageBody(IRenderedComponent<DynamicComponent> cut, string title)
    {
        cut.FindAll("h1").Should().ContainSingle().Which.TextContent.Trim().Should().Be(title);
        cut.FindAll("button, table").Where(element => element.Closest(".sign-in-gate") is null)
            .Should().BeEmpty();
    }

    private T AddDouble<T>() where T : class
    {
        T substitute = Substitute.For<T>();
        _doubles.Add(substitute);
        Services.AddSingleton(substitute);
        return substitute;
    }
}
