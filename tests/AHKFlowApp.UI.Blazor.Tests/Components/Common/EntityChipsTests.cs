using AHKFlowApp.UI.Blazor.Components.Common;
using AHKFlowApp.UI.Blazor.DTOs;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

public sealed class EntityChipsTests : BunitContext, IAsyncLifetime
{
    public EntityChipsTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void Renders_a_name_chip_per_id()
    {
        var work = Guid.NewGuid();
        var personal = Guid.NewGuid();
        List<EntityOption> options = [new(work, "Work"), new(personal, "Personal")];

        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Kind, EntityChipKind.Profile)
            .Add(p => p.Ids, new[] { work, personal })
            .Add(p => p.Options, options));

        cut.Markup.Should().Contain("Work");
        cut.Markup.Should().Contain("Personal");
    }

    [Fact]
    public void Renders_single_any_chip_when_any_true()
    {
        var work = Guid.NewGuid();
        List<EntityOption> options = [new(work, "Work")];

        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Kind, EntityChipKind.Profile)
            .Add(p => p.Ids, new[] { work })
            .Add(p => p.Options, options)
            .Add(p => p.AppliesToAllProfiles, true));

        // "All profiles" is the glossary short form of "Apply to all profiles" (CONTEXT.md).
        // The old "Any" label was an avoided synonym, so assert it is gone for good.
        cut.Markup.Should().Contain("All profiles");
        cut.Markup.Should().NotContain(">Any<");
        cut.Markup.Should().NotContain("Work");

        // Backlog 259: a narrow cell cuts the words off, and hover shows them.
        cut.Find(".entity-chip").GetAttribute("title").Should().Be("All profiles");
    }

    // Backlog 210: an item with no profile showed an empty Profiles cell. Backlog 259: a category
    // cell without a category was still empty.
    [Theory]
    [InlineData(EntityChipKind.Profile, false, false, "No profile")]
    [InlineData(EntityChipKind.Profile, false, true, "Work")]
    [InlineData(EntityChipKind.Category, false, false, "—")]
    [InlineData(EntityChipKind.Profile, true, false, "All profiles")]
    public void Cell_WithoutAName_SaysWhy(EntityChipKind kind, bool appliesToAll, bool hasName, string expected)
    {
        var work = Guid.NewGuid();
        Guid[] ids = hasName ? [work] : [];

        // The chip sits in a MudTooltip, which needs a popover provider.
        Render<MudBlazor.MudPopoverProvider>();
        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Kind, kind)
            .Add(p => p.Ids, ids)
            .Add(p => p.Options, [new(work, "Work")])
            .Add(p => p.AppliesToAllProfiles, appliesToAll));

        cut.FindAll(".entity-chip-name, .no-category").Should().ContainSingle()
            .Which.TextContent.Trim().Should().Be(expected);
    }

    // Backlog 259. The capital Z of "Zoo" comes before the small a of "admin" in an ordinal sort.
    [Theory]
    [InlineData(EntityChipKind.Profile, 1, "+2", "2 more profiles")]
    [InlineData(EntityChipKind.Category, 1, "+2", "2 more categories")]
    [InlineData(EntityChipKind.Profile, 2, "+1", "1 more profile")]
    [InlineData(EntityChipKind.Category, 2, "+1", "1 more category")]
    public void Max_ShowsTheFirstNames_AndAButtonForTheRest(EntityChipKind kind, int max, string text, string name)
    {
        List<EntityOption> options = [new(Guid.NewGuid(), "Work"), new(Guid.NewGuid(), "Zoo"), new(Guid.NewGuid(), "admin")];

        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Kind, kind)
            .Add(p => p.Ids, [.. options.Select(o => o.Id)])
            .Add(p => p.Options, options)
            .Add(p => p.Max, max));

        cut.FindAll(".entity-chip").Select(c => c.TextContent.Trim())
            .Should().Equal(new[] { "admin", "Work", "Zoo" }.Take(max));
        IElement button = cut.Find("button.more-chips-button");
        button.TextContent.Trim().Should().Be(text);
        button.GetAttribute("aria-label").Should().Be(name);
        button.GetAttribute("aria-expanded").Should().Be("false");
    }

    // Backlog 175: the No profile chip said the same thing whether or not the item broke rules,
    // so the grid could not tell the two causes apart (criterion 3).
    [Theory]
    [InlineData(false, "No script contains this item. Open it and choose its profiles.")]
    [InlineData(true, "No script contains this item. It breaks these rules: Value under Window context must not contain double quotes. Value under Window context must not contain backticks. Open it, fix those values, and choose its profiles.")]
    public void NoProfileChip_HoverTextNamesTheBrokenRules(bool breaksRules, string expected)
    {
        IReadOnlyList<BrokenRuleDto> rules = breaksRules
            ?
            [
                new("ContextValue", "Value under Window context must not contain double quotes."),
                new("ContextValue", "Value under Window context must not contain backticks."),
            ]
            : [];

        Render<MudBlazor.MudPopoverProvider>();
        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Ids, Array.Empty<Guid>())
            .Add(p => p.Options, Array.Empty<EntityOption>())
            .Add(p => p.Kind, EntityChipKind.Profile)
            .Add(p => p.AppliesToAllProfiles, false)
            .Add(p => p.BrokenRules, rules));

        cut.FindComponent<MudBlazor.MudTooltip>().Instance.Text.Should().Be(expected);

        // Backlog 259: hover alone kept the reason from a keyboard and a screen reader.
        IElement chip = cut.Find(".no-profile-chip");
        chip.GetAttribute("tabindex").Should().Be("0");
        cut.Find($"#{chip.GetAttribute("aria-describedby")}").TextContent.Should().Be(expected);
    }

    [Fact]
    public void Falls_back_to_truncated_id_for_unknown_option()
    {
        var unknown = Guid.NewGuid();

        IRenderedComponent<EntityChips> cut = Render<EntityChips>(ps => ps
            .Add(p => p.Kind, EntityChipKind.Profile)
            .Add(p => p.Ids, new[] { unknown })
            .Add(p => p.Options, Array.Empty<EntityOption>()));

        cut.Markup.Should().Contain(unknown.ToString()[..8]);
    }
}
