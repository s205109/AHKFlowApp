using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class EmptyListMessageTests : BunitContext, IAsyncLifetime
{
    public EmptyListMessageTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    // Backlog 259. The one rule for the text of an empty list, which four pages and two mobile lists use.
    [Theory]
    [InlineData(false, false, "No hotkeys yet. Add one to get started.", 0)]
    [InlineData(true, false, "No hotkeys match your search.", 1)]
    [InlineData(false, true, "No hotkeys match the active filters.", 1)]
    [InlineData(true, true, "No hotkeys match the active filters.", 1)]
    public void Text_FollowsTheSearchAndTheFilters(bool hasSearch, bool hasFilter, string text, int clearButtons)
    {
        IRenderedComponent<EmptyListMessage> cut = Render<EmptyListMessage>(ps => ps
            .Add(p => p.Items, "hotkeys")
            .Add(p => p.Reason, EmptyListMessage.ReasonFor(hasSearch, hasFilter)));

        cut.Find(".empty-list .mud-typography").TextContent.Trim().Should().Be(text);
        cut.FindAll("button.clear-filters").Should().HaveCount(clearButtons);
    }
}
