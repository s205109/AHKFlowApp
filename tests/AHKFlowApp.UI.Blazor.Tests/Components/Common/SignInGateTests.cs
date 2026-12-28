using System.Text.Json;
using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class SignInGateTests : BunitContext, IAsyncLifetime
{
    private const string Text = "Hotstrings are stored in your account. Log in to see and edit yours.";

    public SignInGateTests()
    {
        Services.AddPageSignIn();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void SignedOut_ShowsTheGate_AndLogInKeepsTheAddress()
    {
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("hotstrings?a=1#part");
        int created = 0;

        IRenderedComponent<SignInGate> cut = RenderGate(PageSignIn.SignedOut, () => created++);

        cut.Find(".sign-in-gate").TextContent.Should().Contain("You are not signed in.").And.Contain(Text);
        created.Should().Be(0);

        cut.Find(".sign-in-gate button").TextContent.Trim().Should().Be("Log in");
        cut.Find(".sign-in-gate button").Click();

        navigation.Uri.Should().EndWith("/authentication/login");
        using var state = JsonDocument.Parse(navigation.HistoryEntryState!);
        state.RootElement.GetProperty("returnUrl").GetString().Should().Be($"{navigation.BaseUri}hotstrings?a=1#part");
    }

    [Fact]
    public async Task StateBecomesKnown_CreatesTheContentOnce_AndNeverShowsTheGate()
    {
        TaskCompletionSource<AuthenticationState> state = new();
        int created = 0;
        IRenderedComponent<SignInGate> cut = RenderGate(state.Task, () => created++);

        cut.Find(".sign-in-gate").Children.Should().BeEmpty();
        created.Should().Be(0);

        bool sawGate = false;
        cut.OnMarkupUpdated += (_, _) => sawGate |= cut.Markup.Contains("You are not signed in.", StringComparison.Ordinal);

        await cut.InvokeAsync(async () => state.SetResult(await PageSignIn.SignedIn));

        cut.WaitForElement(".child");
        created.Should().Be(1);
        sawGate.Should().BeFalse();
        cut.FindAll(".sign-in-gate").Should().BeEmpty();
    }

    private IRenderedComponent<SignInGate> RenderGate(Task<AuthenticationState> state, Action onCreated) =>
        Render<SignInGate>(parameters => parameters
            .AddCascadingValue(state)
            .Add(gate => gate.Text, Text)
            .AddChildContent<CountingChild>(child => child.Add(c => c.OnCreated, onCreated)));

    private sealed class CountingChild : ComponentBase
    {
        [Parameter] public Action? OnCreated { get; set; }

        protected override void OnInitialized() => OnCreated?.Invoke();

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddMarkupContent(0, "<p class=\"child\">content</p>");
    }
}
