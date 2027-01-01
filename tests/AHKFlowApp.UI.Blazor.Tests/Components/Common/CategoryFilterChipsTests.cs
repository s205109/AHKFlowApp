using AHKFlowApp.UI.Blazor.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class CategoryFilterChipsTests : BunitContext, IAsyncLifetime
{
    public CategoryFilterChipsTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void Renders_a_chip_per_category()
    {
        List<EntityOption> categories = [new(Guid.NewGuid(), "Email"), new(Guid.NewGuid(), "Coding")];

        IRenderedComponent<CategoryFilterChips> cut = Render<CategoryFilterChips>(ps => ps
            .Add(p => p.Categories, categories));

        cut.Markup.Should().Contain("Email");
        cut.Markup.Should().Contain("Coding");
    }

    [Fact]
    public void Renders_an_empty_strip_when_no_categories()
    {
        // The strip keeps its space before the categories arrive, so the grid below stays still.
        IRenderedComponent<CategoryFilterChips> cut = Render<CategoryFilterChips>(ps => ps
            .Add(p => p.Categories, Array.Empty<EntityOption>()));

        cut.Find(".category-filter-strip").ChildElementCount.Should().Be(0);
    }

    [Fact]
    public void Clicking_a_chip_raises_selected_ids_changed()
    {
        var emailId = Guid.NewGuid();
        IReadOnlyList<Guid>? captured = null;

        IRenderedComponent<CategoryFilterChips> cut = Render<CategoryFilterChips>(ps => ps
            .Add(p => p.Categories, new List<EntityOption> { new(emailId, "Email") })
            .Add(p => p.SelectedIdsChanged,
                EventCallback.Factory.Create<IReadOnlyList<Guid>>(this, ids => captured = ids)));

        cut.Find(".mud-chip").Click();

        captured.Should().NotBeNull();
        captured!.Should().Contain(emailId);
    }

    // Backlog 273. Only the color said which chip was chosen, so a screen reader could not know it.
    [Fact]
    public void AriaPressed_FollowsTheChosenCategories()
    {
        EntityOption email = new(Guid.NewGuid(), "Email");
        IRenderedComponent<CategoryFilterChips> cut = Render<CategoryFilterChips>(ps => ps
            .Add(p => p.Categories, new List<EntityOption> { email, new(Guid.NewGuid(), "Coding") })
            .Add(p => p.SelectedIds, [email.Id]));
        string?[] Pressed() => [.. cut.FindAll("button.mud-chip").Select(chip => chip.GetAttribute("aria-pressed"))];

        Pressed().Should().Equal("true", "false");
        cut.Render(ps => ps.Add(p => p.SelectedIds, []));
        Pressed().Should().Equal("false", "false");
    }
}
