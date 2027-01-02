using AHKFlowApp.UI.Blazor.Components.Common;
using AHKFlowApp.UI.Blazor.Components.Hotkeys;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Validation;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Hotkeys;

public sealed class HotkeyMobileListTests : BunitContext, IAsyncLifetime
{
    public HotkeyMobileListTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private static HotkeyEditModel Item(string description = "Open palette", string key = "K", bool ctrl = true, bool shift = true) =>
        new() { Id = Guid.NewGuid(), Description = description, Key = key, Ctrl = ctrl, Shift = shift };

    [Fact]
    public void Renders_ComboAndDescription_PerRow()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Open palette", "K", ctrl: true, shift: true)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.Markup.Should().Contain("Ctrl+Shift+K");
        cut.Markup.Should().Contain("Open palette");
    }

    [Theory]
    // The shared ComboLabel upper-cases a single-character key only when a modifier is present;
    // a bare key keeps its casing, matching AHK's own convention.
    [InlineData(true, "c", "Ctrl+C")]
    [InlineData(false, "n", "n")]
    public void Renders_ComboLabel_WithSharedCasingRule(bool ctrl, string key, string expected)
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Row", key, ctrl: ctrl, shift: false)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.Find("td.trigger-cell code").TextContent.Should().Be(expected);
    }

    [Fact]
    public async Task ExpandedRow_ShowsActionChipAndSummary()
    {
        HotkeyEditModel item = Item();
        item.ActionKind = HotkeyActionKind.Run;
        item.RunTarget = "notepad.exe";

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() =>
            cut.Find("[data-test=\"action-chip\"]").TextContent.Should().Contain("Run"));
        cut.Find("tr.mobile-row-expanded").TextContent.Should().Contain("notepad.exe");
    }

    // The cell cuts off a long description, and the panel shows only the first line of a text. In a
    // narrow window with a mouse, the hover text is the only way to read the rest without the editor.
    [Fact]
    public async Task Row_ShowsTheFullTextsAndTheNameOfItsButton_OnHover()
    {
        HotkeyEditModel item = Item("Signature with more lines");
        item.ActionKind = HotkeyActionKind.SendText;
        item.Text = "Dear customer,\n\nThank you.";

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.Find("td.replacement-cell").GetAttribute("title").Should().Be("Signature with more lines");
        cut.Find("button.toggle-details").GetAttribute("data-tooltip").Should().Be("Details");

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() => cut.Find("tr.mobile-row-expanded .action-summary")
            .GetAttribute("title").Should().Be("Dear customer,\n\nThank you."));
    }

    // Backlog 210: the expanded row showed an empty Profiles line for an item with no profile.
    [Fact]
    public async Task ExpandedRow_ItemWithNoProfile_ShowsNoProfileChip()
    {
        HotkeyEditModel item = Item();
        item.AppliesToAllProfiles = false;

        // The chip sits in a MudTooltip, which needs a popover provider.
        Render<MudBlazor.MudPopoverProvider>();
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() => cut.FindAll(".no-profile-chip").Should().ContainSingle());
    }

    [Fact]
    public async Task ExpandedRow_WithWindowContext_ShowsTheContextRow()
    {
        HotkeyEditModel item = Item();
        item.ContextMatchType = WindowMatchType.Executable;
        item.ContextValue = "notepad.exe";

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() =>
            cut.Find("[data-test=\"context-row\"]").TextContent.Should().Contain("exe:notepad.exe"));
    }

    [Fact]
    public async Task ExpandedRow_WithoutWindowContext_HidesTheContextRow()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item()])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() => cut.Find("tr.mobile-row-expanded").Should().NotBeNull());
        cut.FindAll("[data-test=\"context-row\"]").Should().BeEmpty();
    }

    [Fact]
    public void EmptyState_DoesNotRenderTable()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [])
            .Add(c => c.EmptyReason, EmptyListReason.NothingYet)
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.Markup.Should().Contain("No hotkeys yet.");
        cut.FindAll("table.mobile-list").Should().BeEmpty();
    }

    [Fact]
    public async Task EditButton_RaisesOnEdit()
    {
        HotkeyEditModel item = Item();
        HotkeyEditModel? edited = null;

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.OnEdit, EventCallback.Factory.Create<HotkeyEditModel>(this, m => edited = m)));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());
        cut.WaitForAssertion(() => cut.Find("button.start-edit"));
        await cut.InvokeAsync(() => cut.Find("button.start-edit").Click());

        edited.Should().Be(item);
    }

    [Fact]
    public async Task DeleteButton_RaisesOnDelete()
    {
        HotkeyEditModel item = Item();
        HotkeyEditModel? deleted = null;

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [item])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.OnDelete, EventCallback.Factory.Create<HotkeyEditModel>(this, m => deleted = m)));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());
        cut.WaitForAssertion(() => cut.Find("button.delete"));
        await cut.InvokeAsync(() => cut.Find("button.delete").Click());

        deleted.Should().Be(item);
    }

    [Fact]
    public async Task SelectModeToggle_RevealsCheckboxes()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item()])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.FindAll(".row-checkbox input").Should().BeEmpty();
        cut.Find("button.toggle-select-mode").GetAttribute("data-tooltip").Should().Be("Select hotkeys");

        await cut.InvokeAsync(() => cut.Find("button.toggle-select-mode").Click());

        cut.WaitForAssertion(() => cut.FindAll(".row-checkbox input").Should().NotBeEmpty());
        cut.Find("button.toggle-select-mode").GetAttribute("data-tooltip").Should().Be("Exit select mode");
    }

    [Fact]
    public async Task BulkDelete_RaisesOnBulkDelete_WithSelectedIds()
    {
        HotkeyEditModel a = Item("A", "A");
        HotkeyEditModel b = Item("B", "B");
        IReadOnlyList<Guid>? deletedIds = null;

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [a, b])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.OnBulkDelete, EventCallback.Factory.Create<IReadOnlyList<Guid>>(this, ids => deletedIds = ids)));

        await cut.InvokeAsync(() => cut.Find("button.toggle-select-mode").Click());

        cut.WaitForAssertion(() => cut.FindAll(".row-checkbox input").Count.Should().Be(2));
        await cut.InvokeAsync(() => cut.FindAll(".row-checkbox input")[0].Change(true));
        await cut.InvokeAsync(() => cut.FindAll(".row-checkbox input")[1].Change(true));

        await cut.InvokeAsync(() => cut.Find("button.bulk-delete-hotkeys").Click());

        deletedIds.Should().BeEquivalentTo(new[] { a.Id!.Value, b.Id!.Value });
    }

    [Fact]
    public void EmptyState_WithActiveFilters_OffersClearFilters()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [])
            .Add(c => c.EmptyReason, EmptyListReason.NoFilterMatch)
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.Markup.Should().Contain("No hotkeys match the active filters.");
        cut.Markup.Should().NotContain("No hotkeys yet.");
        cut.FindAll("button.clear-filters").Should().ContainSingle();
    }

    [Fact]
    public async Task EmptyState_ClearFiltersButton_RaisesCallback()
    {
        bool cleared = false;

        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [])
            .Add(c => c.EmptyReason, EmptyListReason.NoFilterMatch)
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.OnClearFilters, EventCallback.Factory.Create(this, () => cleared = true)));

        await cut.InvokeAsync(() => cut.Find("button.clear-filters").Click());

        cleared.Should().BeTrue();
    }

    [Fact]
    public void EmptyState_WhileLoading_ShowsNoEmptyMessage()
    {
        // An empty list mid-load is not yet known to be empty - "No hotkeys yet." rendered during
        // a fetch reads as a result the user does not actually have.
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [])
            .Add(c => c.Loading, true)
            .Add(c => c.EmptyReason, EmptyListReason.NothingYet)
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        cut.FindAll(".empty-list").Should().BeEmpty();
    }

    private const string Notice =
        "Windows uses Ctrl+Shift+K to open the console. Your hotkey may override this shortcut.";

    private static IReadOnlyDictionary<string, string> NoticeFor(string label) =>
        new Dictionary<string, string> { [label] = Notice };

    [Fact]
    public void CollapsedRow_WithAKnownShortcut_ShowsTheMarkerWithItsName()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Open palette", "K", ctrl: true, shift: true)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.ShortcutNotices, NoticeFor("Ctrl+Shift+K")));

        // No tooltip here, so the wrapper carries the accessible name. MudIcon hard-codes
        // aria-hidden="true", so naming the icon itself would reach no screen reader.
        IElement marker = cut.Find("td.trigger-cell [data-test=\"known-shortcut-marker\"]");
        marker.GetAttribute("role").Should().Be("img");
        marker.GetAttribute("aria-label").Should().Be(Notice);
    }

    [Fact]
    public void CollapsedRow_WithoutAKnownShortcut_ShowsNoMarker()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Open palette", "K", ctrl: true, shift: true)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.ShortcutNotices, NoticeFor("Win+E")));

        cut.FindAll("[data-test=\"known-shortcut-marker\"]").Should().BeEmpty();
    }

    [Fact]
    public async Task ExpandedRow_WithAKnownShortcut_ShowsTheNoticeLine()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Open palette", "K", ctrl: true, shift: true)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.ShortcutNotices, NoticeFor("Ctrl+Shift+K")));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() =>
            cut.Find("[data-test=\"known-shortcut-row\"]").TextContent.Should().Contain(Notice));
    }

    [Fact]
    public async Task ExpandedRow_WithoutAKnownShortcut_HidesTheNoticeLine()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item()])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[]));

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        cut.WaitForAssertion(() => cut.Find("tr.mobile-row-expanded").Should().NotBeNull());
        cut.FindAll("[data-test=\"known-shortcut-row\"]").Should().BeEmpty();
    }

    [Fact]
    public async Task ExpandedRow_WithAKnownShortcut_HidesTheMarkerFromScreenReaders()
    {
        IRenderedComponent<HotkeyMobileList> cut = Render<HotkeyMobileList>(p => p
            .Add(c => c.Items, [Item("Open palette", "K", ctrl: true, shift: true)])
            .Add(c => c.Profiles, (IReadOnlyList<ProfileDto>)[])
            .Add(c => c.Categories, (IReadOnlyList<CategoryDto>)[])
            .Add(c => c.ShortcutNotices, NoticeFor("Ctrl+Shift+K")));

        // Collapsed, the icon is the only place the sentence lives, so it keeps its name.
        cut.Find("[data-test=\"known-shortcut-marker\"]").GetAttribute("aria-hidden").Should().BeNull();

        await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());

        // Expanded, the panel prints the same sentence as text. Two named copies would be read
        // out twice, so the icon leaves the accessibility tree and stays as decoration.
        cut.WaitForAssertion(() => cut
            .Find("[data-test=\"known-shortcut-marker\"]")
            .GetAttribute("aria-hidden")
            .Should().Be("true"));

        cut.Find("[data-test=\"known-shortcut-row\"]").TextContent.Should().Contain(Notice);
    }
}
