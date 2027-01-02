using System.Security.Claims;
using AHKFlowApp.UI.Blazor.Components.Common;
using AHKFlowApp.UI.Blazor.Components.Hotkeys;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using AHKFlowApp.UI.Blazor.Tests.Components.Common;
using AHKFlowApp.UI.Blazor.Validation;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Extensions;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

public sealed class HotkeysPageTests : BunitContext, IAsyncLifetime
{
    private static readonly HotkeyKeyDto[] CatalogKeys =
    [
        new("F1", "Function keys", ["HotkeyKey"], true),
        new("n", "Letters & digits", ["HotkeyKey"], false),
    ];

    private readonly IHotkeysApiClient _api = Substitute.For<IHotkeysApiClient>();
    private readonly IProfilesApiClient _profilesApi = Substitute.For<IProfilesApiClient>();
    private readonly ICategoriesApiClient _categoriesApi = Substitute.For<ICategoriesApiClient>();
    private readonly IHotkeyKeyCatalog _catalog = Substitute.For<IHotkeyKeyCatalog>();
    private readonly IKnownShortcutCatalog _knownShortcuts = Substitute.For<IKnownShortcutCatalog>();

    private IRenderedComponent<MudDialogProvider>? _dialogProvider;

    private static readonly Task<AuthenticationState> AuthenticatedState =
        Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "testuser")], "test"))));

    public HotkeysPageTests()
    {
        Services.AddSingleton(_api);

        IUserPreferencesService prefs = Substitute.For<IUserPreferencesService>();
        prefs.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);
        Services.AddSingleton(prefs);

        StubProfiles();
        Services.AddSingleton(_profilesApi);

        StubCategories();
        Services.AddSingleton(_categoriesApi);

        StubKeyCatalog(keysValid: true);
        Services.AddSingleton(_catalog);

        // The edit dialog and the list both inject this. The default is an empty catalog: most
        // page tests are about the grid and the dialog opening, not the notice.
        StubKnownShortcuts(new KnownShortcutCatalogDto([]));
        Services.AddSingleton(_knownShortcuts);

        Services.AddPageSignIn();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Hotkeys> RenderPage()
    {
        Render<MudPopoverProvider>();
        _dialogProvider = Render<MudDialogProvider>();
        return Render<Hotkeys>(p => p.AddCascadingValue(AuthenticatedState));
    }

    /// <summary>The dialog renders in its own root, so page assertions never see it.</summary>
    private IRenderedComponent<MudDialogProvider> DialogProvider =>
        _dialogProvider ?? throw new InvalidOperationException("Render the page first.");

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private static HotkeyDto MakeHotkey(string description = "Open terminal", string key = "T") =>
        new(Guid.NewGuid(), [], true, description, key, true, false, false, false,
            HotkeyActionKind.Run, null, null, "wt.exe", RunTargetKind.Application, null, null, null, null, null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    /// <summary>A Run row bound to Win+N — inline-editable, and its combo exercises the casing rule.</summary>
    private static HotkeyDto OneRunHotkey(string key = "n") =>
        new(Guid.NewGuid(), [], true, "Open notepad", key, false, false, false, true,
            HotkeyActionKind.Run, null, null, "notepad.exe", RunTargetKind.Application, null, null, null, null, null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private static HotkeyDto OneHotkeyOfKind(HotkeyActionKind kind)
    {
        HotkeyDto row = new(Guid.NewGuid(), [], true, "Kind row", "F1", false, false, false, true,
            kind, null, null, null, null, null, null, null, null, null,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

        return kind switch
        {
            HotkeyActionKind.SendText => row with { Text = "hello" },
            HotkeyActionKind.SendKeys => row with { SendKeysContent = "^c" },
            HotkeyActionKind.Run => row with { RunTarget = "notepad.exe", RunTargetKind = RunTargetKind.Application },
            HotkeyActionKind.Window => row with { WindowOp = WindowOp.Minimize },
            HotkeyActionKind.Remap => row with { RemapDest = "F2" },
            HotkeyActionKind.Raw => row with { Body = "MsgBox \"hi\"" },
            _ => row,
        };
    }

    // Backlog 210: the hotkey grid showed an empty Profiles cell for an item with no profile.
    [Fact]
    public void Grid_ItemWithNoProfile_ShowsOneNoProfileChip()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(MakeHotkey() with { AppliesToAllProfiles = false });
        // MakeHotkey has no categories, so exactly one chip also proves the Categories cell has none.
        cut.FindAll(".no-profile-chip").Should().ContainSingle().Which.TextContent.Should().Contain("No profile");
    }

    private IRenderedComponent<Hotkeys> RenderPageWith(HotkeyDto dto, bool keysValid = true)
    {
        StubKeyCatalog(keysValid);
        StubList(Page(dto));

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.start-edit"));
        return cut;
    }

    private void StubKeyCatalog(bool keysValid)
    {
        _catalog.ForRoleAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult<IReadOnlyList<HotkeyKeyDto>>(
                [.. CatalogKeys.Where(k => k.Roles.Contains(call.Arg<string>()))]));
        _catalog.GroupOf(Arg.Any<string>())
            .Returns(call => CatalogKeys.FirstOrDefault(k => k.Canonical == call.Arg<string>())?.Group);
        _catalog.IsValidKey(Arg.Any<string>()).Returns(keysValid);
        _catalog.CanonicalizeAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult(call.Arg<string?>() ?? ""));
    }

    private void StubKnownShortcuts(KnownShortcutCatalogDto catalog) =>
        _knownShortcuts.GetAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<KnownShortcutCatalogDto?>(catalog));

    /// <summary>The Windows use of Win+N, so a row bound to Win+N carries a marker.</summary>
    private static KnownShortcutCatalogDto WinNCatalog() =>
        new([
            new KnownShortcutDto("windows.notepad", "n", false, false, false, true,
                [new ShortcutUseDto("Windows", ShortcutProtection.Normal, ShortcutScope.Global, "open Notepad")],
                null),
        ]);

    private static ProfileDto MakeProfile(string name = "Work") =>
        new(Guid.NewGuid(), name, false, "header text", "footer text", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private static PagedList<HotkeyDto> Page(params HotkeyDto[] items) =>
        new(items, 1, 50, items.Length, 1, false, false);

    private void StubList(PagedList<HotkeyDto> page) =>
        _api.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotkeyDto>>.Ok(page));

    // Only a request with the search gets this answer. A request without it counts 9 of 9.
    private void StubSearched(string search, PagedList<HotkeyDto> page)
    {
        StubList(Page() with { TotalCount = 9, UnfilteredTotalCount = 9 });
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.Search == search), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotkeyDto>>.Ok(page));
    }

    private void StubListFailure(ApiResultStatus status, ApiProblemDetails? problem = null) =>
        _api.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotkeyDto>>.Failure(status, problem));

    private void StubProfiles(params ProfileDto[] profiles) =>
        _profilesApi.ListAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<IReadOnlyList<ProfileDto>>.Ok(profiles));

    private void StubCategories(params CategoryDto[] categories)
    {
        PagedList<CategoryDto> page = new(categories, 1, 200, categories.Length, 1, false, false);
        _categoriesApi.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<CategoryDto>>.Ok(page));
    }

    /// <summary>Renders one inline-editable row and puts it into inline edit.</summary>
    private IRenderedComponent<Hotkeys> StartInlineEdit(HotkeyDto dto)
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(dto);

        cut.Find("button.start-edit").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"description-input\"]"));
        return cut;
    }

    // The key is a KeyPicker, not a plain text field: driving its ValueChanged is what a
    // selection from the dropdown does, without depending on popover/JS behaviour.
    private static Task SetKeyAsync(IRenderedComponent<Hotkeys> cut, string? key) =>
        cut.InvokeAsync(() => cut.FindComponent<KeyPicker>().Instance.ValueChanged.InvokeAsync(key));

    // Both branches render at once — the scoped CSS only hides one — so every marker assertion
    // is scoped to the branch it is about.
    private const string DesktopMarker = ".desktop-branch [data-test=\"known-shortcut-marker\"]";
    private const string MobileMarker = ".mobile-branch [data-test=\"known-shortcut-marker\"]";

    [Fact]
    public void Mobile_RowMatchingAKnownShortcut_ShowsTheMarker()
    {
        StubKnownShortcuts(WinNCatalog());

        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        cut.WaitForAssertion(() => cut.FindAll(MobileMarker).Should().ContainSingle());
    }

    [Fact]
    public void Grid_RowMatchingAKnownShortcut_ShowsTheMarker()
    {
        StubKnownShortcuts(WinNCatalog());

        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        cut.WaitForAssertion(() => cut.FindAll(DesktopMarker).Should().ContainSingle());

        IElement marker = cut.Find(DesktopMarker);
        marker.GetAttribute("role").Should().Be("img");
        marker.GetAttribute("tabindex").Should().Be("0");
        marker.GetAttribute("aria-label").Should().Be(
            "Windows uses Win+N to open Notepad. Your hotkey may override this shortcut.");
    }

    [Fact]
    public void Grid_RowMatchingNothing_ShowsNoMarker()
    {
        StubKnownShortcuts(WinNCatalog());

        // F1 with Win held is not the Win+N row, so nothing marks it.
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneHotkeyOfKind(HotkeyActionKind.Run));

        cut.WaitForAssertion(() => cut.Find("button.start-edit"));
        cut.FindAll(DesktopMarker).Should().BeEmpty();
    }

    [Fact]
    public async Task Grid_RowInInlineEdit_ShowsNoMarker()
    {
        StubKnownShortcuts(WinNCatalog());

        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());
        cut.WaitForAssertion(() => cut.FindAll(DesktopMarker).Should().ContainSingle());

        // These names pass through a parameter, so IconTooltipGuardTests cannot read them (backlog 277).
        cut.Find(".desktop-branch button.start-edit").GetAttribute("data-tooltip").Should().Be("Edit");

        // The inline row renders the full ShortcutWarning alert, so an icon would say the same
        // thing twice.
        await cut.InvokeAsync(() => cut.Find(".desktop-branch button.start-edit").Click());

        cut.WaitForAssertion(() => cut.FindAll(DesktopMarker).Should().BeEmpty());
        cut.Find(".desktop-branch button.commit-edit").GetAttribute("data-tooltip").Should().Be("Save");
        cut.Find(".desktop-branch button.cancel-edit").GetAttribute("data-tooltip").Should().Be("Cancel");
    }

    [Fact]
    public void Page_OnLoad_ShowsRowsFromApi()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        StubList(Page(dto));

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Open terminal"));

        cut.Markup.Should().Contain("Open terminal");
    }

    [Fact]
    public void Page_OnApiError_ShowsErrorAlert()
    {
        StubListFailure(ApiResultStatus.NetworkError);

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Unable to reach"));

        cut.Markup.Should().Contain("Unable to reach the API");
    }

    // Backlog 259. The table and the mobile list shared one error, and each load cleared it first. So a
    // failed table looked like an empty account when the mobile list loaded well after it. The mobile
    // list always asks for 10 rows, which tells the two requests apart.
    [Fact]
    public void Page_TableLoadFails_MobileLoadIsGood_ShowsTheErrorAndNoEmptyText()
    {
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubListFailure(ApiResultStatus.NetworkError);
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.PageSize == 10), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotkeyDto>>.Ok(Page()));

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Find(".mobile-branch .empty-list").TextContent.Should().Contain("No hotkeys yet. Add one to get started.");
            cut.FindAll(".desktop-branch .mud-alert").Should().ContainSingle();
            cut.FindAll(".desktop-branch .empty-list").Should().BeEmpty();
            cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();
        });
    }

    [Fact]
    public void Page_AddButton_OpensCreateDialog()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotkey"));

        cut.Find("button.add-hotkey").Click();

        // A new hotkey has to pick an action kind, which the grid cannot express, so Add opens
        // the dialog instead of an inline draft row.
        DialogProvider.WaitForAssertion(() =>
            DialogProvider.Markup.Should().Contain("New hotkey"));
        cut.FindAll("input[data-test=\"description-input\"]").Should().BeEmpty();
    }

    [Fact]
    public void Page_OnLoad_UsesGridListRequest()
    {
        StubList(Page());

        RenderPage();

        _api.Received().ListAsync(
            Arg.Is<HotkeyListRequest>(request =>
                request.Page == 1 &&
                request.PageSize == UserPreferences.Default.RowsPerPage),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Page_HasReloadButton()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find("button.reload-hotkeys").Should().NotBeNull());
    }

    [Fact]
    public void Page_HasSearchInput()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find(".search-hotkeys").Should().NotBeNull());
    }

    [Fact]
    public void Page_NoSelection_HidesBulkDeleteButton()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotkey"));

        cut.FindAll("button.bulk-delete-hotkeys").Should().BeEmpty();
    }

    [Fact]
    public async Task Page_BulkDelete_CallsApiAndReloads()
    {
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();
        HotkeyDto a = MakeHotkey("desc-a", "F1") with { Id = aId };
        HotkeyDto b = MakeHotkey("desc-b", "F2") with { Id = bId };
        StubList(Page(a, b));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(2, [])));

        IDialogService dialogService = DeleteConfirmationStub.Answering(true);
        Services.AddSingleton(dialogService);

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("desc-a"));

        await cut.InvokeAsync(() => cut.FindComponent<HotkeysContent>().Instance.OnSelectedItemsChanged(
            [HotkeyEditModel.FromDto(a), HotkeyEditModel.FromDto(b)]));

        cut.WaitForAssertion(() => cut.Find("button.bulk-delete-hotkeys"));

        // An empty page is what the next load returns once both rows are gone.
        StubList(Page());

        cut.Find("button.bulk-delete-hotkeys").Click();

        cut.WaitForAssertion(() => _api.Received(1).BulkDeleteAsync(
            Arg.Is<IReadOnlyList<Guid>>(ids =>
                ids.Count == 2 &&
                ids.Contains(aId) &&
                ids.Contains(bId)),
            Arg.Any<CancellationToken>()));

        // Scoped to the branch: the desktop grid and the mobile list both render, and only the
        // mobile one is at risk here. Naming rows that must be gone cannot pass from the initial
        // load, unlike a bare Received() on ListAsync.
        cut.WaitForAssertion(() =>
        {
            string mobile = cut.Find(".mobile-branch").TextContent;
            mobile.Should().NotContain("desc-a");
            mobile.Should().NotContain("desc-b");
        });
    }

    // Backlog 169: a bulk delete of one row read "Delete 1 hotkey(s)? You can restore them".
    // No test read the delete text, so nothing caught it.
    [Fact]
    public async Task Page_BulkDeleteOfOneRow_ReadsAsSingular()
    {
        HotkeyDto a = MakeHotkey("desc-a", "F1") with { Id = Guid.NewGuid() };
        StubList(Page(a));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(1, [])));

        IDialogService dialogService = DeleteConfirmationStub.Answering(true);
        Services.AddSingleton(dialogService);
        // Registered after the constructor's AddMudServices, so it wins over MudBlazor's snackbar.
        ISnackbar snackbar = Substitute.For<ISnackbar>();
        Services.AddSingleton(snackbar);

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("desc-a"));

        await cut.InvokeAsync(() => cut.FindComponent<HotkeysContent>().Instance.OnSelectedItemsChanged([HotkeyEditModel.FromDto(a)]));

        cut.WaitForAssertion(() => cut.Find("button.bulk-delete-hotkeys"));
        cut.Find("button.bulk-delete-hotkeys").Click();

        cut.WaitForAssertion(() => dialogService.ReceivedDeleteConfirmation(
            "Delete hotkey?",
            "Delete 1 hotkey? You can restore it from the Recycle Bin."));
        cut.WaitForAssertion(() => snackbar.Received(1).Add(
            "Deleted 1 hotkey.", Severity.Success,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));
    }

    [Fact]
    public void Page_ReloadWhileExpanded_KeepsMobileRowControls()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>())
            .Returns(
                ApiResult<PagedList<HotkeyDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotkeyDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotkeyDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotkeyDto>>.Ok(Page(dto)));

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find(".mobile-row"));
        cut.Find(".mobile-row").Click();
        cut.WaitForAssertion(() => cut.Find("button.start-edit"));

        cut.Find("button.reload-hotkeys-mobile").Click();

        cut.WaitForAssertion(() => _api.Received(2).ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() =>
        {
            cut.Find("button.start-edit").Should().NotBeNull();
            cut.Markup.Should().Contain("Open terminal");
        });
    }

    [Fact]
    public async Task Page_BlankKey_BlocksCommit_AndShowsValidationMessage()
    {
        IRenderedComponent<Hotkeys> cut = StartInlineEdit(MakeHotkey("Open terminal", "T"));

        await SetKeyAsync(cut, "");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Key is required"));
        _ = _api.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public Task Page_BlankDescription_BlocksCommit_AndShowsValidationMessage()
    {
        IRenderedComponent<Hotkeys> cut = StartInlineEdit(MakeHotkey("Open terminal", "T"));

        cut.Find("input[data-test=\"description-input\"]").Input("");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Description is required"));
        _api.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>());
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Page_EditExistingRow_CallsUpdate()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto with { Key = "F1" }));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        await SetKeyAsync(cut, "F1");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d => d.Key == "F1"), Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_CommitInlineEdit_RefreshesTheMobileBranch()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto with { Description = "Renamed" }));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        cut.Find("input[data-test=\"description-input\"]").Input("Renamed");

        // Both branches read the same endpoint, so this is what a real reload brings back.
        StubList(Page(dto with { Description = "Renamed" }));

        cut.Find("button.commit-edit").Click();

        // Both branches render at once, so the assertion names the branch it is about.
        cut.WaitForAssertion(() =>
            cut.Find(".mobile-branch").TextContent.Should().Contain("Renamed"));
    }

    [Fact]
    public void Page_EditRow_WithModifiers_CallsUpdate_AndKeepsActionChipVisible()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        // The kind is not inline-changeable, so the chip stays on as context for the one
        // payload field beside it — it replaces the old inline Action dropdown.
        cut.Find("[data-test=\"action-chip\"]").TextContent.Should().Contain("Run");
        cut.FindAll("[data-test=\"run-target-input\"]").Should().NotBeEmpty();

        // Ctrl starts on in the fixture, so clearing it is what proves the binding is two-way.
        cut.Find("input[data-test=\"ctrl-checkbox\"]").Change(false);
        cut.Find("input[data-test=\"shift-checkbox\"]").Change(true);
        cut.Find("input[data-test=\"win-checkbox\"]").Change(true);
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d =>
                d.Description == "Open terminal" &&
                d.Key == "T" &&
                !d.Ctrl &&
                !d.Alt &&
                d.Shift &&
                d.Win),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_EditSendTextRow_CommitsTextAndNotRunTarget()
    {
        HotkeyDto dto = OneHotkeyOfKind(HotkeyActionKind.SendText);
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        // The other inline-editable kind: one field, bound to Text rather than RunTarget.
        cut.FindAll("[data-test=\"run-target-input\"]").Should().BeEmpty();
        cut.Find("input[data-test=\"text-input\"]").Input("Jane Smith");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d =>
                d.ActionKind == HotkeyActionKind.SendText &&
                d.Text == "Jane Smith" &&
                d.RunTarget == null),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public async Task Page_EditRow_WithSpecificProfiles_CallsUpdate()
    {
        ProfileDto work = MakeProfile("Work");
        ProfileDto personal = MakeProfile("Personal");
        StubProfiles(work, personal);
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        cut.Find("input[data-test=\"applies-to-all-checkbox\"]").Change(false);
        cut.WaitForAssertion(() => cut.FindComponent<MudSelect<Guid>>().Should().NotBeNull(), TimeSpan.FromSeconds(5));

        await cut.InvokeAsync(() =>
            cut.FindComponent<MudSelect<Guid>>().Instance.SelectedValuesChanged
                .InvokeAsync(new HashSet<Guid> { work.Id, personal.Id }));

        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d =>
                d.AppliesToAllProfiles == false &&
                d.ProfileIds != null &&
                d.ProfileIds.Length == 2 &&
                d.ProfileIds.Contains(work.Id) &&
                d.ProfileIds.Contains(personal.Id)),
            Arg.Any<CancellationToken>()), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Page_WhenAnyToggleIsReenabled_ClearsSpecificProfilesBeforeUpdate()
    {
        ProfileDto work = MakeProfile("Work");
        StubProfiles(work);
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(dto));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);

        cut.Find("input[data-test=\"applies-to-all-checkbox\"]").Change(false);
        cut.WaitForAssertion(() => cut.FindComponent<MudSelect<Guid>>().Should().NotBeNull());
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudSelect<Guid>>().Instance.SelectedValuesChanged
                .InvokeAsync(new HashSet<Guid> { work.Id }));

        cut.Find("input[data-test=\"applies-to-all-checkbox\"]").Change(true);
        cut.WaitForAssertion(() => cut.FindAll("[data-test=\"profile-select\"]").Should().BeEmpty());

        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d =>
                d.AppliesToAllProfiles &&
                d.ProfileIds == null),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public Task Page_Delete_CancelPreventsDeleteAsync()
    {
        HotkeyDto dto = MakeHotkey();
        StubList(Page(dto));
        _api.DeleteAsync(dto.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        // The stub answers the confirmation with "cancel". Without it the message box stays open
        // and the delete handler stays suspended, so the test would prove nothing.
        IDialogService dialogService = DeleteConfirmationStub.Answering(false);
        Services.AddSingleton(dialogService);

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.delete"));
        cut.Find("button.delete").Click();

        // The answered confirmation is the signal that the cancel path ran.
        cut.WaitForAssertion(() => dialogService.ReceivedDeleteConfirmation());

        _ = _api.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_OnConflictResponse_ApiCalledAndNoException()
    {
        HotkeyDto dto = MakeHotkey("Open terminal", "T");
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotkeyDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Failure(ApiResultStatus.Conflict,
                new ApiProblemDetails(null, "Conflict", 409, "Hotkey already exists", null, null)));

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(dto);
        cut.Find("button.commit-edit").Click();

        // MudBlazor snackbars render via portal and are not in the component DOM in bUnit.
        // Assert the API was called (proving the commit path ran and conflict was handled without crash).
        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotkeyDto>(d => d.Description == "Open terminal"),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_CategoryEditorShowsMultiSelect_WhenEditing()
    {
        CategoryDto work = new(Guid.NewGuid(), "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubCategories(work);

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(MakeHotkey("Open terminal", "T"));

        cut.WaitForAssertion(() => cut.FindAll("[data-test=\"category-select\"]").Should().NotBeEmpty());
    }

    [Fact]
    public async Task Page_ChipFilter_ReloadsDataWithCategoryIds()
    {
        CategoryDto work = new(Guid.NewGuid(), "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubCategories(work);
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Work"));

        await cut.InvokeAsync(() =>
            cut.FindComponent<MudChipSet<Guid>>().Instance.SelectedValuesChanged
                .InvokeAsync(new HashSet<Guid> { work.Id }));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotkeyListRequest>(r =>
                r.CategoryIds != null &&
                r.CategoryIds.Contains(work.Id)),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Grid_RendersSixColumnsPlusSelectAndActions()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        IReadOnlyList<string> headers = [.. cut.FindAll("th").Select(th => th.TextContent.Trim())];

        headers.Should().Contain(["Description", "Hotkey", "Action", "Profiles", "Categories"]);
        headers.Should().NotContain(["Ctrl", "Alt", "Shift", "Win", "Key", "Parameters"]);
    }

    // The mobile branch renders from the same stub in the same tree, so both of these scope to
    // .desktop-branch — an unscoped Markup assertion would pass on the mobile list alone.
    [Fact]
    public void Grid_ActionCellShowsChipAndSummary()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        cut.Find(".desktop-branch [data-test=\"action-chip\"]").TextContent.Should().Contain("Run");
        cut.Find(".desktop-branch td:nth-child(4)").TextContent.Should().Contain("notepad.exe");
    }

    [Fact]
    public void Grid_HotkeyCellShowsComboLabel()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        cut.Find(".desktop-branch td code").TextContent.Should().Be("Win+N");
    }

    [Fact]
    public void EditButton_OnRawRow_OpensDialogInsteadOfInlineEdit()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneHotkeyOfKind(HotkeyActionKind.Raw));

        cut.Find(".start-edit").Click();

        // The dialog renders in the provider's own root, never in the page's.
        DialogProvider.WaitForAssertion(() =>
            DialogProvider.FindAll("[data-test=\"raw-body-input\"]").Should().NotBeEmpty());
        cut.FindAll(".commit-edit").Should().BeEmpty();
    }

    [Fact]
    public void EditButton_OnRunRow_StartsInlineEdit()
    {
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey());

        cut.Find(".start-edit").Click();

        cut.WaitForAssertion(() => cut.FindAll(".commit-edit").Should().ContainSingle());
    }

    [Fact]
    public void EditButton_OnRunRowWithLegacyInvalidKey_OpensDialog()
    {
        // Catalog reports the key invalid -> the row is not inline-editable even though its
        // kind is Run, which is how un-migratable legacy rows surface with no extra UI.
        IRenderedComponent<Hotkeys> cut = RenderPageWith(OneRunHotkey(key: "!!legacy!!"), keysValid: false);

        cut.Find(".start-edit").Click();

        DialogProvider.WaitForAssertion(() =>
            DialogProvider.FindAll("input[data-test=\"key-picker\"]").Should().NotBeEmpty());
        cut.FindAll(".commit-edit").Should().BeEmpty();
    }

    [Fact]
    public void Page_RendersCssGatedDesktopAndMobileBranches()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Find(".desktop-branch button.add-hotkey").Should().NotBeNull();
            cut.Find(".mobile-branch button.add-hotkey-fab").Should().NotBeNull();
            cut.Find(".mobile-branch button.add-hotkey-fab").GetAttribute("aria-label").Should().Be("Add hotkey");
        });
    }

    [Fact]
    public async Task Page_ActionFilter_ReloadsDataWithSelectedAction()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter\"]"));

        IRenderedComponent<MudSelect<HotkeyActionKind?>> desktopActionFilter = cut
            .FindComponents<MudSelect<HotkeyActionKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"action-filter\""));
        await cut.InvokeAsync(() => desktopActionFilter.Instance.ValueChanged.InvokeAsync(HotkeyActionKind.Remap));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotkeyListRequest>(r => r.ActionKind == HotkeyActionKind.Remap),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public async Task Page_MobileActionFilter_ReloadsDataWithSelectedAction()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter-mobile\"]"));

        IRenderedComponent<MudSelect<HotkeyActionKind?>> mobileActionFilter = cut
            .FindComponents<MudSelect<HotkeyActionKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"action-filter-mobile\""));
        await cut.InvokeAsync(() => mobileActionFilter.Instance.ValueChanged.InvokeAsync(HotkeyActionKind.Window));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotkeyListRequest>(r => r.ActionKind == HotkeyActionKind.Window),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_ActionFilter_ListsAllSevenKinds()
    {
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter\"]"));

        // Desktop + mobile selects each render all HotkeyActionKind items - 7 kinds x 2 selects.
        IReadOnlyList<HotkeyActionKind?> allValues = [.. cut.FindComponents<MudSelectItem<HotkeyActionKind?>>()
            .Select(c => c.Instance.Value)];

        allValues.Should().HaveCount(14);
        allValues.Distinct().Should().BeEquivalentTo(
        [
            HotkeyActionKind.SendText, HotkeyActionKind.SendKeys, HotkeyActionKind.Run,
            HotkeyActionKind.Window, HotkeyActionKind.Remap, HotkeyActionKind.Disable,
            HotkeyActionKind.Raw,
        ]);
    }

    [Fact]
    public void Page_ActionColumn_FunnelFilterDisabled()
    {
        // The toolbar dropdown owns ActionKind. A live column funnel on the same field would be a
        // second control writing the same request value - keep it off (Hotstrings does the same
        // for its Kind column).
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter\"]"));

        IRenderedComponent<PropertyColumn<HotkeyEditModel, HotkeyActionKind>> actionColumn =
            cut.FindComponents<PropertyColumn<HotkeyEditModel, HotkeyActionKind>>().Single();

        actionColumn.Instance.Filterable.Should().BeFalse();
    }

    [Fact]
    public async Task Page_EmptyFilteredResults_ShowsClearFiltersButton()
    {
        // "You have no hotkeys" and "your filters matched nothing" need different copy, and only
        // the second can offer a way out.
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter\"]"));

        IRenderedComponent<MudSelect<HotkeyActionKind?>> actionFilter = cut
            .FindComponents<MudSelect<HotkeyActionKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"action-filter\""));
        await cut.InvokeAsync(() => actionFilter.Instance.ValueChanged.InvokeAsync(HotkeyActionKind.Remap));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.Should().Contain("No hotkeys match the active filters.");
            // Scoped to the grid: this test is about the desktop empty state, and the mobile list
            // renders an empty state of its own.
            cut.Find(".hotkeys-grid").InnerHtml.Should().NotContain("No hotkeys yet.");
            cut.FindAll(".hotkeys-grid button.clear-filters").Should().ContainSingle();
        });
    }

    [Fact]
    public async Task Page_ClearFilters_ResetsSearchActionAndCategoryAndReloads()
    {
        var categoryId = Guid.NewGuid();
        StubCategories(new CategoryDto(categoryId, "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        StubList(Page());

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"action-filter\"]"));

        IRenderedComponent<MudTextField<string>> search = cut
            .FindComponents<MudTextField<string>>()
            .First(c => c.Markup.Contains("search-hotkeys"));
        await cut.InvokeAsync(() => search.Instance.ValueChanged.InvokeAsync("term"));

        IRenderedComponent<MudSelect<HotkeyActionKind?>> actionFilter = cut
            .FindComponents<MudSelect<HotkeyActionKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"action-filter\""));
        await cut.InvokeAsync(() => actionFilter.Instance.ValueChanged.InvokeAsync(HotkeyActionKind.Remap));

        IRenderedComponent<CategoryFilterChips> chips = cut.FindComponents<CategoryFilterChips>().First();
        await cut.InvokeAsync(() => chips.Instance.SelectedIdsChanged.InvokeAsync([categoryId]));

        cut.WaitForAssertion(() => cut.Find(".hotkeys-grid button.clear-filters"));

        // The page's own first load was already an all-null request, so without this the assertion
        // below would pass even if Clear filters did nothing at all.
        _api.ClearReceivedCalls();

        await cut.InvokeAsync(() => cut.Find(".hotkeys-grid button.clear-filters").Click());

        cut.WaitForAssertion(() =>
        {
            _api.Received().ListAsync(
                Arg.Is<HotkeyListRequest>(r =>
                    r.Search == null
                    && r.ActionKind == null
                    && r.CategoryIds == null
                    && r.DescriptionFilter == null
                    && r.KeyFilter == null),
                Arg.Any<CancellationToken>());

            // The controls must visibly reset too - a cleared request with a still-filled search
            // box or dropdown is a half-done clear.
            search.Instance.GetState(x => x.Value).Should().BeNullOrEmpty();
            actionFilter.Instance.GetState(x => x.Value).Should().BeNull();
            chips.Instance.SelectedIds.Should().BeEmpty();
        });
    }

    [Fact]
    public void Grid_HotkeyLimitedToOneWindow_ShowsTheContextIcon()
    {
        StubKeyCatalog(keysValid: true);
        StubList(Page(MakeHotkey() with
        {
            ContextMatchType = WindowMatchType.Executable,
            ContextValue = "notepad.exe",
        }));

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() => cut.FindAll(".context-icon").Should().ContainSingle());
    }

    [Fact]
    public void Grid_GlobalHotkey_ShowsNoContextIcon()
    {
        StubKeyCatalog(keysValid: true);
        StubList(Page(MakeHotkey()));

        IRenderedComponent<Hotkeys> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find("button.start-edit"));
        cut.FindAll(".context-icon").Should().BeEmpty();
    }

    [Fact]
    public void InlineRow_ShowsTheTemplateNoticeForAKeyTheProfileHeaderUses()
    {
        // A profile whose header carries the shipped Caps Lock layer.
        ProfileDto work = new(
            Guid.NewGuid(), "Work", false,
            "#Requires AutoHotkey v2.0\n\n*CapsLock::\n{\n    Send \"{Blind}{LCtrl DownR}\"\n}",
            "", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

        StubProfiles(work);

        // Run is one of the two inline-editable kinds (HotkeyEditModel.IsInlineEditable).
        HotkeyDto row = new(
            Guid.NewGuid(), [work.Id], false, "Open notepad", "CapsLock", false, false, false, false,
            HotkeyActionKind.Run, null, null, "notepad.exe", RunTargetKind.Application,
            null, null, null, null, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

        IRenderedComponent<Hotkeys> cut = StartInlineEdit(row);

        cut.WaitForAssertion(() =>
            cut.Find("[data-test=\"template-warning\"]").TextContent
                .Should().Be("The header template in Work also uses CapsLock. Your hotkey may not fire."));
    }

    // Backlog 186. The action field is named by the chip beside it, so it says what it holds.
    [Theory]
    [InlineData(HotkeyActionKind.Run, "run-target-input", "Run")]
    [InlineData(HotkeyActionKind.SendText, "text-input", "Send text")]
    public void EditRow_Fields_NameWhatTheyHold(HotkeyActionKind kind, string actionField, string actionName)
    {
        IRenderedComponent<Hotkeys> cut = StartInlineEdit(OneHotkeyOfKind(kind));

        cut.Find("input[data-test=\"description-input\"]").GetAttribute("aria-label").Should().Be("Description");
        cut.Find($"input[data-test=\"{actionField}\"]").GetAttribute("aria-label").Should().Be(actionName);
    }

    // Backlog 275. A browser takes every line break out of a field of one line. The field must also stay
    // the same element while the owner types, or it loses the keyboard focus.
    [Theory]
    [InlineData("One\nTwo", "TEXTAREA", "3")]
    [InlineData("One\r\nTwo", "TEXTAREA", "3")]
    [InlineData("One\rTwo", "TEXTAREA", "3")]
    [InlineData("One", "INPUT", null)]
    public void EditRow_SendText_KeepsTheFieldItOpenedWith(string text, string element, string? rows)
    {
        IRenderedComponent<Hotkeys> cut = StartInlineEdit(OneHotkeyOfKind(HotkeyActionKind.SendText) with { Text = text });
        (string, string?) Field() =>
            (cut.Find("[data-test=\"text-input\"]").TagName, cut.Find("[data-test=\"text-input\"]").GetAttribute("rows"));

        Field().Should().Be((element, rows));

        cut.Find("[data-test=\"text-input\"]").Input("No line break");

        Field().Should().Be((element, rows));
    }

    // Backlog 189. The key field is named Key, as in the hotkey dialog: its Hotkey column also
    // holds the modifier checkboxes, so the column title would name the whole binding.
    [Fact]
    public void EditRow_Pickers_NameWhatTheyHold()
    {
        IRenderedComponent<Hotkeys> cut = StartInlineEdit(MakeHotkey() with { AppliesToAllProfiles = false });

        cut.Find("input[data-test=\"key-input\"]").GetAttribute("aria-label").Should().Be("Key");
        cut.Find("input[data-test=\"profile-select\"]").GetAttribute("aria-label").Should().Be("Profiles");
        cut.Find("input[data-test=\"category-select\"]").GetAttribute("aria-label").Should().Be("Categories");
    }

    [Fact]
    public async Task Header_WithAFilter_CountsBoth_AndFollowsADelete()
    {
        HotkeyDto match = MakeHotkey("desc-match", "F1");
        StubList(Page(match, MakeHotkey("desc-two", "F2"), MakeHotkey("desc-three", "F3")));
        _api.DeleteAsync(match.Id, Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        string[] Counts() => [.. cut.FindAll(".page-count").Select(count => count.TextContent.Trim())];
        cut.WaitForAssertion(() => Counts().Should().Equal("3 total", "3 total"));

        StubSearched("match", Page(match) with { UnfilteredTotalCount = 3 });
        cut.Find(".desktop-branch .search-hotkeys input").Input("match");
        cut.WaitForCounts("1 of 3", "1 of 3")
            .Should().BeLessThan(20, "a wait that reads the whole page needs hundreds of reads (backlog 278)");

        StubSearched("match", Page() with { UnfilteredTotalCount = 2 });
        await cut.InvokeAsync(() => cut.Find(".desktop-branch button.delete").Click());

        cut.WaitForAssertion(() => Counts().Should().Equal("0 of 2", "0 of 2"));
    }

    // A newer load does not cancel an older mobile load. So the older load must report its count with
    // its rows, and not after its wait for the shortcut list.
    [Fact]
    public async Task Header_WhenAnOlderMobileLoadEndsLast_KeepsTheCountOfTheRows()
    {
        StubList(Page(MakeHotkey()) with { TotalCount = 200, UnfilteredTotalCount = 200 });
        IRenderedComponent<Hotkeys> cut = RenderPage();
        string MobileCount() => cut.Find(".page-count.count-of-mobile-list").TextContent.Trim();
        cut.WaitForAssertion(() => MobileCount().Should().Be("200 total"));

        // The shortcut list is read again after a failed read, so a load can wait for it.
        TaskCompletionSource<KnownShortcutCatalogDto?> shortcuts = new();
        _knownShortcuts.GetAsync(Arg.Any<CancellationToken>())
            .Returns(call => new ValueTask<KnownShortcutCatalogDto?>(
                shortcuts.Task.WaitAsync(call.Arg<CancellationToken>())));

        // A new mobile page loads the mobile list only, and that load waits.
        IRenderedComponent<MudPagination> pages = cut.FindComponent<MudPagination>();
        Task olderLoad = cut.InvokeAsync(() => pages.Instance.SelectedChanged.InvokeAsync(2));

        StubSearched("new", Page() with { UnfilteredTotalCount = 9 });
        cut.Find(".desktop-branch .search-hotkeys input").Input("new");
        // A wait on the count itself, for the reason that PageCountWait gives. The table count is not the question here.
        IRenderedComponent<PageCount> countComponent = cut.FindComponents<PageCount>()
            .Single(count => count.Instance.Class == "count-of-mobile-list");
        countComponent.WaitForAssertion(() => countComponent.Find(".page-count").TextContent.Trim().Should().Be("0 of 9"));

        await cut.InvokeAsync(() => shortcuts.SetResult(new KnownShortcutCatalogDto([])));
        await olderLoad;

        MobileCount().Should().Be("0 of 9");
    }

    // Only the mobile list changes its page in these tests, so only it asks for page 2 and higher.
    private TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> HoldPage(int page)
    {
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> answer = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.Page == page), Arg.Any<CancellationToken>())
            .Returns(answer.Task);
        return answer;
    }

    private static ApiResult<PagedList<HotkeyDto>> Answer(int total, string name) =>
        ApiResult<PagedList<HotkeyDto>>.Ok(Page(MakeHotkey(key: name)) with { TotalCount = total, UnfilteredTotalCount = total });

    // Its task ends when the page has handled the answer of this load.
    private static Task GoToMobilePage(IRenderedComponent<Hotkeys> cut, int page)
    {
        IRenderedComponent<MudPagination> pages = cut.FindComponent<MudPagination>();
        return cut.InvokeAsync(() => pages.Instance.SelectedChanged.InvokeAsync(page));
    }

    private static string MobileCount(IRenderedComponent<Hotkeys> cut) =>
        cut.Find(".page-count.count-of-mobile-list").TextContent.Trim();

    [Fact]
    public async Task Cache_WhenALoadFromBeforeADeleteEndsLast_KeepsTheNewAnswer()
    {
        StubList(Answer(200, "F1").Value!);
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> beforeDelete = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>())
            .Returns(beforeDelete.Task, Task.FromResult(Answer(199, "F3")));

        Task olderLoad = GoToMobilePage(cut, 2);
        await cut.Find(".desktop-branch button.delete").ClickAsync(new MouseEventArgs());
        await cut.InvokeAsync(() => beforeDelete.SetResult(Answer(200, "F2")));
        await olderLoad;

        // The same page again. The answer comes from the cache.
        await GoToMobilePage(cut, 2);

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F3");
    }

    [Fact]
    public async Task MobileList_WhenAnOlderLoadEndsLast_KeepsTheMarkersOfTheNewestRows()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        HoldPage(2).SetResult(Answer(200, "F2"));
        HoldPage(3).SetResult(ApiResult<PagedList<HotkeyDto>>.Ok(
            Page(OneRunHotkey()) with { TotalCount = 200, UnfilteredTotalCount = 200 }));

        // The older load waits for the shortcut list. The newer one gets it at once.
        TaskCompletionSource<KnownShortcutCatalogDto?> shortcuts = new();
        _knownShortcuts.GetAsync(Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<KnownShortcutCatalogDto?>(shortcuts.Task),
                _ => ValueTask.FromResult<KnownShortcutCatalogDto?>(WinNCatalog()));

        Task olderLoad = GoToMobilePage(cut, 2);
        await cut.InvokeAsync(() => { });
        cut.FindComponent<HotkeysContent>().Render();
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();
        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F1");

        await GoToMobilePage(cut, 3);
        cut.FindAll(MobileMarker).Should().ContainSingle();
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse();

        await cut.InvokeAsync(() => shortcuts.SetResult(WinNCatalog()));
        await olderLoad;

        cut.FindAll(MobileMarker).Should().ContainSingle();
    }

    // Its task ends when the page has handled the search in the table and in the mobile list.
    private static Task SearchFor(IRenderedComponent<Hotkeys> cut, string search)
    {
        MudTextField<string> box = cut.FindComponents<MudTextField<string>>()
            .Select(field => field.Instance).First(field => field.Placeholder == "Search hotkeys");
        return cut.InvokeAsync(() => box.ValueChanged.InvokeAsync(search));
    }

    [Fact]
    public async Task MobilePage_WhenChosenWhileASearchWaitsForTheTable_StaysOnThatPage()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstPage = HoldPage(1);
        HoldPage(2).SetResult(Answer(150, "F2"));

        Task search = SearchFor(cut, "x");
        await GoToMobilePage(cut, 2);
        // The table still loads.
        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => firstPage.SetResult(Answer(150, "F3")));
        await search;

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F2");
        cut.FindComponent<MudPagination>().Instance.GetState(pages => pages.Selected).Should().Be(2);
        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeFalse();
        await _api.Received(1).ListAsync(Arg.Is<HotkeyListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MobileList_WhenASortStopsTheTableReloadAfterADelete_StillShowsTheNewAnswer()
    {
        StubList(Answer(200, "F1").Value!);
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> beforeDelete = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>())
            .Returns(beforeDelete.Task, Task.FromResult(Answer(199, "F3")));
        // The first reload of the table ends only when a newer one cancels it, as the API client does.
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.Page == 1), Arg.Any<CancellationToken>())
            .Returns(
                call => Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>())
                    .ContinueWith<ApiResult<PagedList<HotkeyDto>>>(
                        _ => throw new OperationCanceledException(call.Arg<CancellationToken>()), TaskScheduler.Default),
                _ => Task.FromResult(Answer(199, "F3")));

        Task olderLoad = GoToMobilePage(cut, 2);
        Task delete = cut.Find(".desktop-branch button.delete").ClickAsync(new MouseEventArgs());
        await cut.InvokeAsync(() => beforeDelete.SetResult(Answer(200, "F2")));
        await olderLoad;

        // This answer is from before the delete, so the list keeps its rows and stays busy.
        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F1");
        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeTrue();

        IRenderedComponent<MudDataGrid<HotkeyEditModel>> table = cut.FindComponent<MudDataGrid<HotkeyEditModel>>();
        await cut.InvokeAsync(() => table.Instance.ReloadServerData());
        await delete;

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F3");
        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task MobileList_WhenTheNewestLoadFailsFirst_KeepsItsError()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> second = HoldPage(2);
        HoldPage(3).SetResult(ApiResult<PagedList<HotkeyDto>>.Failure(ApiResultStatus.NetworkError, null));

        Task olderLoad = GoToMobilePage(cut, 2);
        await GoToMobilePage(cut, 3);
        await cut.InvokeAsync(() => second.SetResult(Answer(150, "F2")));
        await olderLoad;

        cut.FindAll(".mobile-branch .mud-alert").Should().ContainSingle();
        cut.FindAll(".mobile-branch td.trigger-cell").Should().BeEmpty();
        cut.FindAll(".page-count.count-of-mobile-list").Should().BeEmpty();
    }

    [Fact]
    public async Task Reload_WhenTheTableEndsWhileAMobilePageLoads_StaysOffUntilThatPageEnds()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstPage = HoldPage(1);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> secondPage = HoldPage(2);

        Task search = SearchFor(cut, "x");
        Task newestLoad = GoToMobilePage(cut, 2);
        await cut.InvokeAsync(() => firstPage.SetResult(Answer(150, "F3")));
        await search.WaitAsync(TimeSpan.FromSeconds(10));

        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeTrue();
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();

        await cut.InvokeAsync(() => secondPage.SetResult(Answer(150, "F2")));
        await newestLoad;

        cut.Find("button.reload-hotkeys-mobile").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Reload_WhenTheTableEndsAfterAMobilePage_IsOnAgain()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        // Page 2 takes the place of page 1 in the cache, so the table has to ask for page 1 again.
        await GoToMobilePage(cut, 2);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstPage = HoldPage(1);

        IRenderedComponent<MudDataGrid<HotkeyEditModel>> table = cut.FindComponent<MudDataGrid<HotkeyEditModel>>();
        Task tableLoad = cut.InvokeAsync(() => table.Instance.ReloadServerData());
        cut.WaitForAssertion(() => cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue());
        await GoToMobilePage(cut, 3);
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();

        await cut.InvokeAsync(() => firstPage.SetResult(Answer(200, "F1")));
        await tableLoad;

        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Reload_WhenTheFirstMobileLoadStartsAfterTheTable_StaysOffUntilItEnds()
    {
        // The table asks for 25 rows and the mobile list for ten, so the cache cannot answer the mobile list.
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubList(Answer(200, "F1").Value!);
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstLoad = HoldMobileList();

        // The first mobile load waits for the profiles, and the table does not.
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll(".page-count.count-of-table").Should().ContainSingle());
        // An empty call ends after the page handled the answer of the table.
        await cut.InvokeAsync(() => { });
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => firstLoad.SetResult(Answer(200, "F1")));
        cut.WaitForAssertion(() => cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse());
    }

    [Fact]
    public async Task Reload_BetweenTheTableAndTheMobileList_IsNeverOn()
    {
        StubList(Answer(200, "F1").Value!);
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> tableLoad = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>()).Returns(tableLoad.Task);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> mobileLoad = HoldMobileList();

        Task search = SearchFor(cut, "x");
        cut.WaitForAssertion(() => cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue());
        List<bool> off = [];
        cut.OnAfterRender += (_, _) => off.Add(cut.Find("button.reload-hotkeys").HasAttribute("disabled"));
        await cut.InvokeAsync(() => tableLoad.SetResult(Answer(150, "F2")));
        off.Should().NotBeEmpty().And.NotContain(false);

        await cut.InvokeAsync(() => mobileLoad.SetResult(Answer(150, "F2")));
        await search;
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Reload_WhileTheTableWaitsForItsShortcutNotices_StaysOff()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<KnownShortcutCatalogDto?> shortcuts = new();
        _knownShortcuts.GetAsync(Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<KnownShortcutCatalogDto?>(shortcuts.Task));

        IRenderedComponent<MudDataGrid<HotkeyEditModel>> table = cut.FindComponent<MudDataGrid<HotkeyEditModel>>();
        Task tableLoad = cut.InvokeAsync(() => table.Instance.ReloadServerData());
        await cut.InvokeAsync(() => { });
        cut.FindComponent<HotkeysContent>().Render();
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeTrue();

        await cut.InvokeAsync(() => shortcuts.SetResult(WinNCatalog()));
        await tableLoad;
        cut.Find("button.reload-hotkeys").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task MobileList_WhenItLoadsAgainAfterAFailedLoad_HidesTheOldError()
    {
        // The table asks for 25 rows and the mobile list for ten, so the cache cannot answer the mobile list.
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubList(Answer(200, "F1").Value!);
        HoldMobileList().SetResult(ApiResult<PagedList<HotkeyDto>>.Failure(ApiResultStatus.NetworkError, null));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll(".mobile-branch .mud-alert").Should().ContainSingle());
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> tableLoad = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>()).Returns(tableLoad.Task);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> mobileLoad = HoldMobileList();

        // The mobile load starts when the table ends. No event handler starts there, so nothing else renders the page.
        Task search = SearchFor(cut, "x");
        await cut.InvokeAsync(() => tableLoad.SetResult(Answer(150, "F2")));
        cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();

        await cut.InvokeAsync(() => mobileLoad.SetResult(Answer(150, "F2")));
        await search;
        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("F2");
    }

    [Fact]
    public async Task LoadingBar_WhileLoadsOverlapAndTheNoticesLoad_StaysOn()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        const string bar = ".mobile-branch .mud-progress-linear";
        cut.WaitForAssertion(() => cut.FindAll(bar).Should().BeEmpty());
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstPage = HoldPage(1);
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> secondPage = HoldPage(2);

        // The table loads page 1 and the mobile list loads page 2. The table ends first.
        Task search = SearchFor(cut, "x");
        Task newestLoad = GoToMobilePage(cut, 2);
        cut.FindAll(bar).Should().ContainSingle();
        await cut.InvokeAsync(() => firstPage.SetResult(Answer(150, "F3")));
        await search.WaitAsync(TimeSpan.FromSeconds(10));
        cut.FindAll(bar).Should().ContainSingle();

        // The rows are in, but their shortcut notices are not.
        TaskCompletionSource<KnownShortcutCatalogDto?> shortcuts = new();
        _knownShortcuts.GetAsync(Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<KnownShortcutCatalogDto?>(shortcuts.Task));
        await cut.InvokeAsync(() => secondPage.SetResult(Answer(150, "F2")));
        await cut.InvokeAsync(() => { });
        cut.FindComponent<HotkeysContent>().Render();
        cut.FindAll(bar).Should().ContainSingle();

        await cut.InvokeAsync(() => shortcuts.SetResult(WinNCatalog()));
        await newestLoad;
        cut.FindAll(bar).Should().BeEmpty();
    }

    [Fact]
    public async Task LeavingThePage_WhileTheTableReloads_EndsWithoutAnError()
    {
        StubList(Answer(200, "F1").Value!);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> firstPage = HoldPage(1);

        Task search = SearchFor(cut, "x");
        await DisposeComponentsAsync();
        // MudBlazor does not cancel the request of the table when the page closes, so its answer still comes.
        firstPage.SetResult(Answer(150, "F2"));

        Func<Task> ending = () => search.WaitAsync(TimeSpan.FromSeconds(10));
        await ending.Should().NotThrowAsync();
    }

    // Backlog 263. The page goes on after its preferences arrive, also when the user has left it.
    [Fact]
    public async Task LeavingThePage_WhileThePreferencesLoad_EndsWithoutAnError()
    {
        TaskCompletionSource<UserPreferences> answer = new();
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(_ => new ValueTask<UserPreferences>(answer.Task));
        StubList(Answer(200, "F1").Value!);
        RenderPage();
        var token = (CancellationToken)_profilesApi.ReceivedCalls().First().GetArguments()[0]!;
        // From inside the renderer. From outside, bUnit 2.7.2 closes nothing while the renderer is busy.
        await Renderer.Dispatcher.InvokeAsync(DisposeComponentsAsync);
        token.IsCancellationRequested.Should().BeTrue("the page is closed");
        _api.ClearReceivedCalls();

        await Renderer.Dispatcher.InvokeAsync(() => answer.SetResult(UserPreferences.Default));
        // Each wait in the page puts one more turn in the queue of the renderer.
        for (int turn = 0; turn < 10; turn++)
            await Renderer.Dispatcher.InvokeAsync(() => { });

        Exception? error = Renderer.UnhandledException.IsCompleted ? await Renderer.UnhandledException : null;
        error.Should().BeNull();
        _api.ReceivedCalls().Should().BeEmpty();
    }

    private TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> HoldMobileList()
    {
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> answer = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.PageSize == 10), Arg.Any<CancellationToken>())
            .Returns(answer.Task);
        return answer;
    }

    private List<HotkeyDto> StubPagedList(int count)
    {
        List<HotkeyDto> rows = [.. Enumerable.Range(1, count).Select(number => MakeHotkey($"row{number:00}"))];
        _api.ListAsync(Arg.Any<HotkeyListRequest>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            HotkeyListRequest request = call.Arg<HotkeyListRequest>();
            HotkeyDto[] page = [.. rows.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)];
            return ApiResult<PagedList<HotkeyDto>>.Ok(Page(page) with { TotalCount = rows.Count, UnfilteredTotalCount = rows.Count });
        });
        return rows;
    }

    // Backlog 259, review round 2. After a delete of the only row on page 2, the list asked for page 2 again.
    // It got no rows, so it said that the account was empty, and the page buttons were gone too.
    [Fact]
    public async Task MobileList_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft()
    {
        List<HotkeyDto> rows = StubPagedList(11);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        IRenderedComponent<MudPagination> pages = cut.WaitForComponent<MudPagination>();
        string Mobile() => cut.Find(".mobile-branch").TextContent;

        await cut.InvokeAsync(() => pages.Instance.SelectedChanged.InvokeAsync(2));
        cut.WaitForAssertion(() => Mobile().Should().Contain("row11"));

        rows.RemoveAt(10);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotkeys-mobile").Click());

        cut.WaitForAssertion(() => Mobile().Should().Contain("row01").And.Contain("row10"));
        cut.FindAll(".mobile-branch .empty-list").Should().BeEmpty();
    }

    // The same for the table. MudDataGrid 9.3.0 leaves a page that starts past the last row, but not one that
    // starts right after it.
    [Fact]
    public async Task Table_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft()
    {
        List<HotkeyDto> rows = StubPagedList(21);
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(20, false));
        IRenderedComponent<Hotkeys> cut = RenderPage();
        string Table() => cut.Find(".desktop-branch").TextContent;
        cut.WaitForAssertion(() => Table().Should().Contain("row20"));

        IRenderedComponent<MudDataGrid<HotkeyEditModel>> grid = cut.FindComponent<MudDataGrid<HotkeyEditModel>>();
        await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Last));
        cut.WaitForAssertion(() => Table().Should().Contain("row21"));

        rows.RemoveAt(20);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotkeys").Click());

        cut.WaitForAssertion(() => Table().Should().Contain("row01").And.Contain("1-20 of 20"));
        cut.FindAll(".desktop-branch .empty-list").Should().BeEmpty();
    }

    // Backlog 259, review round 2. A newer load does not cancel an older one. So the answer to a search
    // that the user already cleared could still take the rows away, with a text about that search.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MobileList_WhenAnOlderLoadEndsLast_KeepsTheNewerRows(bool olderFails)
    {
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubList(Page(MakeHotkey("newest")));
        TaskCompletionSource<ApiResult<PagedList<HotkeyDto>>> older = new();
        _api.ListAsync(Arg.Is<HotkeyListRequest>(request => request.PageSize == 10 && request.Search == "old"), Arg.Any<CancellationToken>())
            .Returns(older.Task);
        IRenderedComponent<Hotkeys> cut = RenderPage();
        string Mobile() => cut.Find(".mobile-branch").TextContent;
        cut.WaitForAssertion(() => Mobile().Should().Contain("newest"));

        // The mobile list always asks for 10 rows. Its request for the search waits.
        cut.Find(".mobile-branch .search-hotkeys input").Input("old");
        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotkeyListRequest>(request => request.PageSize == 10 && request.Search == "old"), Arg.Any<CancellationToken>()));
        cut.Find(".mobile-branch .search-hotkeys input").Input("");
        cut.WaitForAssertion(() => _api.Received(2).ListAsync(
            Arg.Is<HotkeyListRequest>(request => request.PageSize == 10 && request.Search == null), Arg.Any<CancellationToken>()));

        await cut.InvokeAsync(() => older.SetResult(olderFails
            ? ApiResult<PagedList<HotkeyDto>>.Failure(ApiResultStatus.NetworkError, null)
            : ApiResult<PagedList<HotkeyDto>>.Ok(Page() with { UnfilteredTotalCount = 1 })));
        await cut.InvokeAsync(() => { });

        Mobile().Should().Contain("newest");
        cut.FindAll(".mobile-branch .empty-list, .mobile-branch .mud-alert").Should().BeEmpty();
        cut.Find(".page-count.count-of-mobile-list").TextContent.Trim().Should().Be("1 total");
    }

    // Backlog 263. A dialog keeps the lists it is given when it opens. A click before the lists arrived gave
    // it empty ones, because the page asked for them only after the preferences. Here those never arrive.
    [Theory]
    [InlineData("button.add-hotkey-fab", true, true)]
    [InlineData("button.add-hotkey-fab", true, true, true)]
    [InlineData("button.add-hotkey-fab", true, false)]
    [InlineData("button.add-hotkey-fab", false, true)]
    [InlineData("button.add-hotkey-fab", false, false)]
    [InlineData("button.open-full-editor", true, true)]
    public async Task Dialog_WhenOpenedBeforeTheListsArrive_WaitsForTheirAnswers(
        string opener, bool profilesLoad, bool categoriesLoad, bool categoriesFirst = false)
    {
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<UserPreferences>(new TaskCompletionSource<UserPreferences>().Task));
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        TaskCompletionSource<ApiResult<PagedList<CategoryDto>>> categories = new();
        _categoriesApi.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>()).Returns(categories.Task);
        StubList(Page(OneRunHotkey()));
        ProfileDto profile = MakeProfile();
        CategoryDto category = new(Guid.NewGuid(), "Office", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        List<Action> answers =
        [
            () => profiles.SetResult(profilesLoad
                ? ApiResult<IReadOnlyList<ProfileDto>>.Ok([profile])
                : ApiResult<IReadOnlyList<ProfileDto>>.Failure(ApiResultStatus.NetworkError, null)),
            () => categories.SetResult(categoriesLoad
                ? ApiResult<PagedList<CategoryDto>>.Ok(new([category], 1, 200, 1, 1, false, false))
                : ApiResult<PagedList<CategoryDto>>.Failure(ApiResultStatus.NetworkError, null)),
        ];
        if (categoriesFirst)
            answers.Reverse();

        IRenderedComponent<Hotkeys> cut = RenderPage();
        cut.WaitForElement(opener);
        await cut.InvokeAsync(() => cut.Find(opener).Click());
        foreach (Action answer in answers)
        {
            DialogProvider.HasComponent<HotkeyEditDialog>().Should().BeFalse();
            await cut.InvokeAsync(answer);
        }

        HotkeyEditDialog dialog = DialogProvider.WaitForComponent<HotkeyEditDialog>().Instance;
        dialog.Profiles.Should().Equal(profilesLoad ? [profile] : []);
        dialog.Categories.Should().Equal(categoriesLoad ? [category] : []);
    }
}
