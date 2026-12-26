using AHKFlowApp.UI.Blazor.Layout;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Shared;

public sealed class NavMenuTests : BunitContext, IAsyncLifetime
{
    public NavMenuTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    // MudBlazor's PopoverService is IAsyncDisposable-only, and the tooltips of the menu start it.
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    // The folded menu, so the test also proves that a link without visible text keeps its page name.
    [Fact]
    public void NavMenu_ShowsElevenPagesInTheirSections()
    {
        Render<MudPopoverProvider>();

        IRenderedComponent<NavMenu> cut = Render<NavMenu>(parameters => parameters.Add(menu => menu.Folded, true));

        cut.Find("nav").GetAttribute("aria-label").Should().Be("Main");
        cut.FindAll("nav a").Select(link => link.GetAttribute("href") ?? "").Should().Equal(
            "", "hotstrings", "hotkeys", "categories", "known-shortcuts", "profiles", "downloads",
            "health", "recycle-bin", "settings", "changelog");
        // Home stands above the sections.
        IReadOnlyList<IElement> groups = [.. cut.FindAll("[role=group]")];
        groups.Select(group => group.GetAttribute("aria-label")).Should().Equal("Editor", "Scripts", "System");
        groups.Select(group => string.Join(" ", group.QuerySelectorAll("a").Select(link => link.GetAttribute("href"))))
            .Should().Equal(
                "hotstrings hotkeys categories known-shortcuts",
                "profiles downloads",
                "health recycle-bin settings changelog");
        cut.FindAll("nav a").Select(link => link.TextContent.Trim()).Should().Equal(
            "Home", "Hotstrings", "Hotkeys", "Categories", "Known shortcuts", "Profiles", "Downloads",
            "Health", "Recycle Bin", "Settings", "Changelog");
    }
}
