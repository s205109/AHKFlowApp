using AHKFlowApp.UI.Blazor.Components.Home;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages.Home;

public sealed class HeroSectionTests : BunitContext, IAsyncLifetime
{
    public HeroSectionTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void Renders_title_subtitle_and_text()
    {
        IRenderedComponent<HeroSection> cut = Render<HeroSection>();

        cut.Find("[data-test=\"hero-heading\"]").TextContent.Should().Be("Welcome to AHKFlowApp");
        cut.FindAll("em").Should().BeEmpty();
        cut.Find(".home-subtitle").TextContent.Should().Be("AutoHotkey hotstring manager & CLI");
        cut.Markup.Should().Contain("Manage your AutoHotkey hotstrings and hotkeys");
        cut.Markup.Should().Contain(".ahk");
    }
}
