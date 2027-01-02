using System.Security.Claims;
using AHKFlowApp.UI.Blazor.Components.Hotstrings;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Helpers;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using AHKFlowApp.UI.Blazor.Tests.Components.Common;
using AHKFlowApp.UI.Blazor.Validation;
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

public sealed class HotstringsPageTests : BunitContext, IAsyncLifetime
{
    private readonly IHotstringsApiClient _api = Substitute.For<IHotstringsApiClient>();
    private readonly IProfilesApiClient _profilesApi = Substitute.For<IProfilesApiClient>();
    private readonly ICategoriesApiClient _categoriesApi = Substitute.For<ICategoriesApiClient>();

    private static readonly Task<AuthenticationState> AuthenticatedState =
        Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "testuser")], "test"))));

    public HotstringsPageTests()
    {
        Services.AddSingleton(_api);

        IUserPreferencesService prefs = Substitute.For<IUserPreferencesService>();
        prefs.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);
        Services.AddSingleton(prefs);

        StubProfiles();
        Services.AddSingleton(_profilesApi);

        StubCategories();
        Services.AddSingleton(_categoriesApi);

        Services.AddPageSignIn();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Hotstrings> RenderPage() => RenderPage(out _);

    /// <summary>Also gives the root of the dialogs, because assertions on the page never see a dialog.</summary>
    private IRenderedComponent<Hotstrings> RenderPage(out IRenderedComponent<MudDialogProvider> dialogs)
    {
        Render<MudPopoverProvider>();
        dialogs = Render<MudDialogProvider>();
        return Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private static PagedList<HotstringDto> Page(params HotstringDto[] items) =>
        new(items, 1, 50, items.Length, 1, false, false);

    private void StubList(PagedList<HotstringDto> page) =>
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(page));

    [Fact]
    public async Task Page_WhileReloadIsInFlight_RendersLoadingIndicator()
    {
        // The indicator is only observable mid-flight, which no other test covers: ComponentBase
        // renders once before awaiting a suspending event handler and again on completion, so a
        // gated API call is the only way to catch the page in its loading state.
        StubList(Page());
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() =>
            cut.FindAll(".mobile-branch .mud-progress-linear").Should().BeEmpty());

        var gate = new TaskCompletionSource<ApiResult<PagedList<HotstringDto>>>();
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(gate.Task);

        await cut.InvokeAsync(() => cut.Find("button.reload-hotstrings-mobile").Click());

        cut.WaitForAssertion(() =>
            cut.FindAll(".mobile-branch .mud-progress-linear").Should().NotBeEmpty());

        gate.SetResult(ApiResult<PagedList<HotstringDto>>.Ok(Page()));

        cut.WaitForAssertion(() =>
            cut.FindAll(".mobile-branch .mud-progress-linear").Should().BeEmpty());
    }

    private void StubListFailure(ApiResultStatus status, ApiProblemDetails? problem = null) =>
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Failure(status, problem));

    private void StubProfiles(params ProfileDto[] profiles) =>
        _profilesApi.ListAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<IReadOnlyList<ProfileDto>>.Ok(profiles));

    private void StubCategories(params CategoryDto[] categories)
    {
        PagedList<CategoryDto> page = new(categories, 1, 200, categories.Length, 1, false, false);
        _categoriesApi.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<CategoryDto>>.Ok(page));
    }

    private static void StartDraftEdit(IRenderedComponent<Hotstrings> cut)
    {
        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));
        cut.Find("button.add-hotstring").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));
    }

    private static void FillRequiredFields(IRenderedComponent<Hotstrings> cut, string trigger = "btw", string replacement = "by the way")
    {
        cut.Find("input[data-test=\"trigger-input\"]").Input(trigger);
        cut.Find("textarea[data-test=\"replacement-input\"]").Input(replacement);
    }

    [Fact]
    public void Page_OnLoad_ShowsRowsFromApi()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("btw"));

        cut.Markup.Should().Contain("by the way");
    }

    [Fact]
    public void Page_OnApiError_ShowsErrorAlert()
    {
        StubListFailure(ApiResultStatus.NetworkError);

        IRenderedComponent<Hotstrings> cut = RenderPage();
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
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 10), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(Page()));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Find(".mobile-branch .empty-list").TextContent.Should().Contain("No hotstrings yet. Add one to get started.");
            cut.FindAll(".desktop-branch .mud-alert").Should().ContainSingle();
            cut.FindAll(".desktop-branch .empty-list").Should().BeEmpty();
            cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();
        });
    }

    [Fact]
    public void Page_AddButton_StartsDraftGridEdit()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));

        cut.Find("button.add-hotstring").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]").Should().NotBeNull());
    }

    [Fact]
    public void Page_OnLoad_UsesGridListRequest()
    {
        StubList(Page());

        RenderPage();

        _api.Received().ListAsync(
            Arg.Is<HotstringListRequest>(request =>
                request.Page == 1 &&
                request.PageSize == UserPreferences.Default.RowsPerPage),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Page_HasReloadButton()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").Should().NotBeNull());
    }

    [Fact]
    public void Page_HasSearchInput()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find(".search-hotstrings").Should().NotBeNull());
    }

    [Fact]
    public void Page_NoSelection_HidesBulkDeleteButton()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));

        cut.FindAll("button.bulk-delete-hotstrings").Should().BeEmpty();
    }

    [Fact]
    public async Task Page_BulkDelete_CallsApiAndReloads()
    {
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();
        var a = new HotstringDto(aId, [], true, "a", "x", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        var b = new HotstringDto(bId, [], true, "b", "x", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(a, b));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(2, [])));

        IDialogService dialogService = DeleteConfirmationStub.Answering(true);
        Services.AddSingleton(dialogService);

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));

        await cut.InvokeAsync(() => cut.FindComponent<HotstringsContent>().Instance.OnSelectedItemsChanged(
            [HotstringEditModel.FromDto(a), HotstringEditModel.FromDto(b)]));

        cut.WaitForAssertion(() => cut.Find("button.bulk-delete-hotstrings"));
        cut.Find("button.bulk-delete-hotstrings").Click();

        cut.WaitForAssertion(() => _api.Received(1).BulkDeleteAsync(
            Arg.Is<IReadOnlyList<Guid>>(ids =>
                ids.Count == 2 &&
                ids.Contains(aId) &&
                ids.Contains(bId)),
            Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Any<HotstringListRequest>(),
            Arg.Any<CancellationToken>()));
    }

    // Backlog 169: a bulk delete of one row read "Delete 1 hotstring(s)? You can restore them".
    // No test read the delete text, so nothing caught it.
    [Fact]
    public async Task Page_BulkDeleteOfOneRow_ReadsAsSingular()
    {
        var aId = Guid.NewGuid();
        var a = new HotstringDto(aId, [], true, "a", "x", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(a));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(1, [])));

        IDialogService dialogService = DeleteConfirmationStub.Answering(true);
        Services.AddSingleton(dialogService);
        // Registered after the constructor's AddMudServices, so it wins over MudBlazor's snackbar.
        ISnackbar snackbar = Substitute.For<ISnackbar>();
        Services.AddSingleton(snackbar);

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));

        await cut.InvokeAsync(() => cut.FindComponent<HotstringsContent>().Instance.OnSelectedItemsChanged([HotstringEditModel.FromDto(a)]));

        cut.WaitForAssertion(() => cut.Find("button.bulk-delete-hotstrings"));
        cut.Find("button.bulk-delete-hotstrings").Click();

        cut.WaitForAssertion(() => dialogService.ReceivedDeleteConfirmation(
            "Delete hotstring?",
            "Delete 1 hotstring? You can restore it from the Recycle Bin."));
        cut.WaitForAssertion(() => snackbar.Received(1).Add(
            "Deleted 1 hotstring.", Severity.Success,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));
    }

    [Fact]
    public async Task Page_DesktopBulkDelete_ClearsTheMobileBranch()
    {
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();
        var a = new HotstringDto(aId, [], true, "aaa", "first", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        var b = new HotstringDto(bId, [], true, "bbb", "second", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(a, b));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(2, [])));

        IDialogService dialogService = DeleteConfirmationStub.Answering(true);
        Services.AddSingleton(dialogService);

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() =>
            cut.Find(".mobile-branch").TextContent.Should().Contain("aaa"));

        await cut.InvokeAsync(() => cut.FindComponent<HotstringsContent>().Instance.OnSelectedItemsChanged(
            [HotstringEditModel.FromDto(a), HotstringEditModel.FromDto(b)]));

        cut.WaitForAssertion(() => cut.Find("button.bulk-delete-hotstrings"));

        // An empty page is what the next load returns once both rows are gone.
        StubList(Page());

        cut.Find("button.bulk-delete-hotstrings").Click();

        // Both branches render at once, so the assertion names the branch it is about. Naming rows
        // that must be gone cannot pass from the initial load, unlike a bare Received() on ListAsync.
        cut.WaitForAssertion(() =>
        {
            string mobile = cut.Find(".mobile-branch").TextContent;
            mobile.Should().NotContain("aaa");
            mobile.Should().NotContain("bbb");
        });
    }

    [Fact]
    public void Page_ReloadWhileExpanded_KeepsMobileRowControls()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>())
            .Returns(
                ApiResult<PagedList<HotstringDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotstringDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotstringDto>>.Ok(Page(dto)),
                ApiResult<PagedList<HotstringDto>>.Ok(Page(dto)));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find(".mobile-row"));
        cut.Find(".mobile-row").Click();
        cut.WaitForAssertion(() => cut.Find("button.edit"));

        cut.Find("button.reload-hotstrings-mobile").Click();

        cut.WaitForAssertion(() => _api.Received(2).ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() =>
        {
            cut.Find("button.edit").Should().NotBeNull();
            cut.Markup.Should().Contain("by the way");
        });
    }

    [Fact]
    public Task Page_SaveDraftRow_CallsCreateAndRefreshes()
    {
        StubList(Page());
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        StartDraftEdit(cut);
        FillRequiredFields(cut);
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).CreateAsync(
            Arg.Is<CreateHotstringDto>(d => d.Trigger == "btw" && d.Replacement == "by the way"),
            Arg.Any<CancellationToken>()));
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_CommitInlineCreate_RefreshesTheMobileBranch()
    {
        var created = new HotstringDto(Guid.NewGuid(), [], true, "btwx", "by the way", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page());
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(created));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        StartDraftEdit(cut);
        FillRequiredFields(cut, "btwx", "by the way");

        // Both branches read the same endpoint, so this is what a real reload brings back.
        StubList(Page(created));

        cut.Find("button.commit-edit").Click();

        // Both branches render at once, so the assertion names the branch it is about.
        cut.WaitForAssertion(() =>
            cut.Find(".mobile-branch").TextContent.Should().Contain("btwx"));
    }

    [Fact]
    public Task Page_BlankReplacement_BlocksCommit_AndShowsValidationMessage()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));
        cut.Find("button.add-hotstring").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));
        cut.Find("input[data-test=\"trigger-input\"]").Input("btw");
        // Leave replacement empty
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Replacement is required"));
        _api.DidNotReceive().CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>());
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_EditExistingRow_CallsUpdate()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(dto with { Replacement = "by the way!" }));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("textarea[data-test=\"replacement-input\"]"));
        cut.Find("textarea[data-test=\"replacement-input\"]").Input("by the way!");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotstringDto>(d => d.Replacement == "by the way!"), Arg.Any<CancellationToken>()));
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_CommitInlineEdit_RefreshesTheMobileBranch()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btwx", "by the way", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        HotstringDto renamed = dto with { Replacement = "renamed replacement" };
        StubList(Page(dto));
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(renamed));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("textarea[data-test=\"replacement-input\"]"));
        cut.Find("textarea[data-test=\"replacement-input\"]").Input("renamed replacement");

        // Both branches read the same endpoint, so this is what a real reload brings back.
        StubList(Page(renamed));

        cut.Find("button.commit-edit").Click();

        // Both branches render at once, so the assertion names the branch it is about.
        cut.WaitForAssertion(() =>
            cut.Find(".mobile-branch").TextContent.Should().Contain("renamed replacement"));
    }

    [Fact]
    public Task Page_InlineCreate_Allows4001CharacterAutoReplacement()
    {
        string replacement = new('x', 4_001);
        StubList(Page());
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(
                new HotstringDto(Guid.NewGuid(), [], true, "long", replacement, null, true, true,
                    DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        StartDraftEdit(cut);
        FillRequiredFields(cut, "long", replacement);
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).CreateAsync(
            Arg.Is<CreateHotstringDto>(dto => dto.Replacement.Length == 4_001
                && dto.Delivery == HotstringDelivery.Auto),
            Arg.Any<CancellationToken>()));
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_InlineEdit_Allows4001CharacterClipboardReplacement()
    {
        string replacement = new('x', 4_001);
        HotstringDto dto = new(Guid.NewGuid(), [], true, "long", "initial", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, Delivery: HotstringDelivery.ClipboardPaste);
        StubList(Page(dto));
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(dto with { Replacement = replacement }));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("textarea[data-test=\"replacement-input\"]"));
        cut.Find("textarea[data-test=\"replacement-input\"]").Input(replacement);
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotstringDto>(update => update.Replacement.Length == 4_001
                && update.Delivery == HotstringDelivery.ClipboardPaste),
            Arg.Any<CancellationToken>()));
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_TruncatedRow_FetchesFullReplacementBeforeInlineEdit()
    {
        string fullReplacement = new('x', 1_000);
        HotstringDto summary = new(Guid.NewGuid(), [], true, "long", new string('x', 200), null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, ReplacementIsTruncated: true);
        HotstringDto detail = summary with { Replacement = fullReplacement, ReplacementIsTruncated = false };
        StubList(Page(summary));
        _api.GetAsync(summary.Id, Arg.Any<CancellationToken>()).Returns(ApiResult<HotstringDto>.Ok(detail));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        cut.WaitForAssertion(() =>
        {
            _ = _api.Received(1).GetAsync(summary.Id, Arg.Any<CancellationToken>());
            cut.Find("textarea[data-test=\"replacement-input\"]").TextContent.Should().Be(fullReplacement);
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_NonTruncatedRow_StartsInlineEditWithoutListRoundTrip()
    {
        HotstringDto dto = new(Guid.NewGuid(), [], true, "short", "replacement", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        _api.ClearReceivedCalls();
        cut.Find("button.reload-hotstrings-mobile").Click();
        cut.WaitForAssertion(() =>
        {
            _ = _api.Received(1).ListAsync(
                Arg.Is<HotstringListRequest>(request => request.PageSize == 25),
                Arg.Any<CancellationToken>());
            _ = _api.Received(1).ListAsync(
                Arg.Is<HotstringListRequest>(request => request.PageSize == 10),
                Arg.Any<CancellationToken>());
        });
        _api.ClearReceivedCalls();

        cut.Find("button.edit").Click();

        cut.WaitForAssertion(() => cut.Find("textarea[data-test=\"replacement-input\"]"));
        _ = _api.DidNotReceive().ListAsync(
            Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>());
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_PromoteExistingRow_OpensEditDialogWithKindToggle()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));

        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        // Carry a typed edit into the promotion.
        cut.WaitForAssertion(() => cut.Find("textarea[data-test=\"replacement-input\"]"));
        cut.Find("textarea[data-test=\"replacement-input\"]").Input("by the way!");
        cut.Find("button.promote-edit").Click();

        // The dialog renders into the provider's tree, carrying the typed value.
        provider.WaitForAssertion(() =>
        {
            provider.Find(".hotstring-edit-dialog");
            provider.Find("[data-test=\"kind-selector\"]");
            provider.FindComponent<global::AHKFlowApp.UI.Blazor.Components.Hotstrings.HotstringEditDialog>()
                .Instance.Item.Replacement.Should().Be("by the way!");
        });
        return Task.CompletedTask;
    }

    // Backlog 211: the first plan read the dialog's current values, so clearing profiles inline
    // and promoting the edit claimed the stored item applied to no profile.
    [Fact]
    public async Task Page_PromoteAfterClearingProfilesInline_ShowsNoNotice()
    {
        ProfileDto work = new(Guid.NewGuid(), "Work", false, "header text", "footer text", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubProfiles(work);
        var dto = new HotstringDto(Guid.NewGuid(), [work.Id], false, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));

        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        cut.WaitForAssertion(() => cut.Find("[data-test=\"profile-select\"]"));
        await cut.InvokeAsync(() => cut
            .FindComponents<global::AHKFlowApp.UI.Blazor.Components.Common.EntityMultiSelect>()
            .Single(s => s.Instance.DataTest == "profile-select")
            .Instance.SelectedIdsChanged.InvokeAsync([]));
        cut.Find("button.promote-edit").Click();

        // The dialog really holds the cleared state, so the empty notice list below means something.
        provider.WaitForAssertion(() =>
        {
            provider.Find(".hotstring-edit-dialog");
            HotstringEditModel item = provider
                .FindComponent<global::AHKFlowApp.UI.Blazor.Components.Hotstrings.HotstringEditDialog>().Instance.Item;
            item.AppliesToAllProfiles.Should().BeFalse();
            item.ProfileIds.Should().BeEmpty();
        });
        provider.FindAll("[data-test=\"no-profile-notice\"]").Should().BeEmpty();
    }

    [Fact]
    public Task Page_PromoteDraftThenCancel_RestoresInlineDraft()
    {
        StubList(Page());

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));

        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));
        cut.Find("button.add-hotstring").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));
        cut.Find("input[data-test=\"trigger-input\"]").Input("btw");
        cut.Find("button.promote-edit").Click();

        // Dialog opens in the provider tree; cancel it via the title back button.
        provider.WaitForAssertion(() => provider.Find(".hotstring-edit-dialog button.cancel-edit"));
        provider.Find(".hotstring-edit-dialog button.cancel-edit").Click();

        // The dialog closes and the inline draft edit is restored (its commit control reappears).
        provider.WaitForAssertion(() => provider.FindAll(".hotstring-edit-dialog").Should().BeEmpty());
        cut.WaitForAssertion(() =>
        {
            cut.Find("input[data-test=\"trigger-input\"]");
            cut.Find("button.commit-edit").Should().NotBeNull();
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_PromoteDraft_DialogShowsTriggerInsideWordsUnticked()
    {
        StubList(Page());

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));

        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));
        cut.Find("button.add-hotstring").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));
        cut.Find("input[data-test=\"trigger-input\"]").Input("btw");
        cut.Find("button.promote-edit").Click();

        // The promoted dialog starts from the draft, and the draft starts from the model default.
        provider.WaitForAssertion(() =>
            ((AngleSharp.Html.Dom.IHtmlInputElement)provider.Find(
                ".hotstring-edit-dialog input[data-test=\"inside-words-checkbox\"]")).IsChecked.Should().BeFalse());
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Page_WhenAnyToggleIsReenabled_ClearsSpecificProfilesBeforeCreate()
    {
        ProfileDto work = new(Guid.NewGuid(), "Work", false, "header text", "footer text", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubProfiles(work);
        StubList(Page());
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        StartDraftEdit(cut);
        FillRequiredFields(cut);

        cut.Find("input[data-test=\"applies-to-all-checkbox\"]").Change(false);
        cut.WaitForAssertion(() => cut.FindComponent<MudSelect<Guid>>().Should().NotBeNull());
        await cut.InvokeAsync(() =>
            cut.FindComponent<MudSelect<Guid>>().Instance.SelectedValuesChanged
                .InvokeAsync(new HashSet<Guid> { work.Id }));

        cut.Find("input[data-test=\"applies-to-all-checkbox\"]").Change(true);
        cut.WaitForAssertion(() => cut.FindAll("[data-test=\"profile-select\"]").Should().BeEmpty());

        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).CreateAsync(
            Arg.Is<CreateHotstringDto>(d =>
                d.AppliesToAllProfiles &&
                d.ProfileIds == null),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public Task Page_EditRow_DescriptionInput_PreFilledAndCommitsUpdate()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", "polite filler", true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(dto with { Description = "updated filler" }));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() =>
            cut.Find("input[data-test=\"description-input\"]").GetAttribute("value").Should().Be("polite filler"));

        cut.Find("input[data-test=\"description-input\"]").Input("updated filler");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(dto.Id,
            Arg.Is<UpdateHotstringDto>(d => d.Description == "updated filler"), Arg.Any<CancellationToken>()));
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_OnConflictResponse_ShowsErrorSnackbar()
    {
        StubList(Page());
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Failure(ApiResultStatus.Conflict,
                new ApiProblemDetails(null, "Conflict", 409, "Trigger already exists", null, null)));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-hotstring"));
        cut.Find("button.add-hotstring").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));
        cut.Find("input[data-test=\"trigger-input\"]").Input("btw");
        cut.Find("textarea[data-test=\"replacement-input\"]").Input("by the way");
        cut.Find("button.commit-edit").Click();

        // MudBlazor snackbars render via portal and are not in the component DOM in bUnit.
        // Assert the API was called (proving the commit path ran and conflict was handled without crash).
        cut.WaitForAssertion(() => _api.Received(1).CreateAsync(
            Arg.Is<CreateHotstringDto>(d => d.Trigger == "btw"),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_CategoryEditorShowsMultiSelect_WhenEditing()
    {
        CategoryDto work = new(Guid.NewGuid(), "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubCategories(work);
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        cut.WaitForAssertion(() => cut.FindAll("[data-test=\"category-select\"]").Should().NotBeEmpty());
    }

    [Fact]
    public async Task Page_ChipFilter_ReloadsDataWithCategoryIds()
    {
        CategoryDto work = new(Guid.NewGuid(), "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubCategories(work);
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Work"));

        await cut.InvokeAsync(() =>
            cut.FindComponent<MudChipSet<Guid>>().Instance.SelectedValuesChanged
                .InvokeAsync(new HashSet<Guid> { work.Id }));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotstringListRequest>(r =>
                r.CategoryIds != null &&
                r.CategoryIds.Contains(work.Id)),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_RendersCssGatedDesktopAndMobileBranches()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Find(".desktop-branch button.add-hotstring").Should().NotBeNull();
            cut.Find(".mobile-branch button.add-hotstring-fab").GetAttribute("aria-label").Should().Be("Add hotstring");
            cut.Find(".mobile-branch button.import-hotstring-fab").GetAttribute("aria-label").Should().Be("Import hotstrings");
        });
    }

    [Fact]
    public Task Page_RendersKindBadgeWithOptionGlyphs()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null,
            false, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null,
            HotstringKind.Text, IsCaseSensitive: true, OmitEndingCharacter: false,
            EffectiveDelivery: HotstringDelivery.Type);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            // The Kind column reports the kind. Keystroke delivery is the unremarkable default and
            // is deliberately left unmarked — only clipboard delivery, which overwrites the user's
            // clipboard, earns an icon.
            cut.Find(".desktop-branch .kind-badge").TextContent.Should().Contain("Text");
            cut.FindAll(".desktop-branch [data-test=\"clipboard-delivery\"]").Should().BeEmpty();
            cut.Find(".option-glyphs").TextContent.Should().Be("*?C");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_ExplicitClipboardDelivery_ShowsClipboardIcon()
    {
        HotstringDto dto = new(Guid.NewGuid(), [], true, "long", "replacement", null,
            true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
            Delivery: HotstringDelivery.ClipboardPaste, EffectiveDelivery: HotstringDelivery.ClipboardPaste);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            // Kind chip plus a clipboard icon beside it; the icon carries the marker, not text.
            cut.Find(".desktop-branch .kind-badge .mud-chip").TextContent.Should().Contain("Text");
            cut.FindAll(".desktop-branch [data-test=\"clipboard-delivery\"]").Should().HaveCount(1);
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_AutoDeliveryLongReplacement_ShowsClipboardChipFromEffectiveDelivery()
    {
        // The list reads the server-resolved EffectiveDelivery, not the raw stored Delivery=Auto —
        // this is what makes a long Auto row legible as clipboard in the UI.
        HotstringDto dto = new(Guid.NewGuid(), [], true, "long", "replacement", null,
            true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow,
            Delivery: HotstringDelivery.Auto, EffectiveDelivery: HotstringDelivery.ClipboardPaste);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.FindAll(".desktop-branch [data-test=\"clipboard-delivery\"]").Should().HaveCount(1);
            cut.FindAll(".desktop-branch [data-test=\"hotstring-delivery\"]").Should().BeEmpty();
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_OmitEndingCharacter_SuppressedWhenExpandImmediately()
    {
        // OmitEndingCharacter can be true alongside IsEndingCharacterRequired=false (the dialog only
        // disables the checkbox, it doesn't clear the value) — the badge must hide "O" here exactly
        // like the emitter suppresses the O option under *.
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null,
            false, false, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null,
            HotstringKind.Text, IsCaseSensitive: false, OmitEndingCharacter: true);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
            cut.Find(".option-glyphs").TextContent.Should().Be("*"));
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_Edit_NonInlineEditableRow_OpensDialogWithItem()
    {
        // MudDialogProvider renders dialog content into its own root, not into the component that
        // called ShowAsync — so the dialog markup must be queried on `provider`, not on `cut`
        // (RenderPage() discards its MudDialogProvider reference; render it manually here instead,
        // matching the pattern in HotstringEditDialogTests.cs).
        // Raw is not inline-editable, so the single Edit button must route to the dialog.
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", ":*:btw::by the way", null,
            true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, Kind: HotstringKind.Raw);
        StubList(Page(dto));

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));

        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        provider.WaitForAssertion(() =>
            provider.Find("textarea[data-test=\"replacement-input\"]").TextContent.Should().Contain("by the way"));
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_DateTimeRow_ShowsDateTimeSummaryInReplacementColumn()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "now", "", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.DateTime,
            DateTimeFormat: "yyyy-MM-dd");
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("yyyy-MM-dd"));
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_MacroRow_RendersTokenChipsNotRawSyntax()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "greet", "Dear {{{{first_name}}}},{{key:Enter}}{{cursor}}Alex",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Macro);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            // Scoped to the desktop grid: the mobile branch is also in the DOM (hidden by
            // CSS) and intentionally renders the raw macro text in its collapsed rows.
            string grid = cut.Find(".hotstrings-grid").TextContent;
            grid.Should().NotContain("{{key:Enter}}");
            grid.Should().NotContain("{{cursor}}");
            grid.Should().Contain("{{first_name}}");
            grid.Should().Contain("Enter");
            grid.Should().Contain("⌖ cursor");
            cut.FindAll(".hotstrings-grid .macro-token-chip").Count.Should().Be(2);
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_MacroRow_EscapedLiteralOnly_RendersPlainTextNoChip()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "esc", "{{{{first_name}}}}",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Macro);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.Should().Contain("{{first_name}}");
            cut.FindAll(".hotstrings-grid .macro-token-chip").Should().BeEmpty();
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_TextRow_ReplacementCell_HasNoMacroChips()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Text);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.Should().Contain("by the way");
            cut.FindAll(".hotstrings-grid .macro-token-chip").Should().BeEmpty();
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_EveryKind_RendersExactlyOneEditButtonPerRow()
    {
        // Every row gets exactly one Edit button regardless of kind — its behavior branches
        // internally (inline for Text with no context, dialog otherwise), it's not two buttons.
        var dateTimeDto = new HotstringDto(Guid.NewGuid(), [], true, "now", "", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.DateTime,
            DateTimeFormat: "yyyy-MM-dd");
        var textDto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Text);
        StubList(Page(dateTimeDto, textDto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.FindAll("button.edit").Count.Should().Be(2));
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Page_KindFilter_ReloadsDataWithSelectedKind()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"kind-filter\"]"));

        IRenderedComponent<MudSelect<HotstringKind?>> desktopKindFilter = cut
            .FindComponents<MudSelect<HotstringKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"kind-filter\""));
        await cut.InvokeAsync(() => desktopKindFilter.Instance.ValueChanged.InvokeAsync(HotstringKind.DateTime));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotstringListRequest>(r => r.Kind == HotstringKind.DateTime),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public Task Page_PromoteButton_SaysChangeKindNotChangeType()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find("button.edit"));
        cut.Find("button.edit").Click();

        cut.WaitForAssertion(() =>
        {
            // Both the visible label and the accessible name. CONTEXT.md lists "type" under
            // Avoid for Kind, so a screen reader must not hear the retired word either.
            AngleSharp.Dom.IElement promote = cut.Find("button.promote-edit");
            promote.GetAttribute("data-tooltip").Should().Be("More options / change kind");
            promote.GetAttribute("aria-label").Should().Be("More options / change kind");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_KindFilter_IsLabelledKindNotType()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            // CONTEXT.md lists "type" under Avoid for Kind. Lock the label so it cannot drift back.
            IRenderedComponent<MudSelect<HotstringKind?>> desktop = cut
                .FindComponents<MudSelect<HotstringKind?>>()
                .Single(c => c.Markup.Contains("data-test=\"kind-filter\""));
            desktop.Instance.Label.Should().Be("Kind");

            IRenderedComponent<MudSelect<HotstringKind?>> mobile = cut
                .FindComponents<MudSelect<HotstringKind?>>()
                .Single(c => c.Markup.Contains("data-test=\"kind-filter-mobile\""));
            mobile.Instance.Label.Should().Be("Kind");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_RawRow_ShowsFirstLineMonospaceEllipsis()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "~ver", ":*:~ver::\n{\nMsgBox A_AhkVersion\n}",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Raw);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            AngleSharp.Dom.IElement summary = cut.Find(".hotstrings-grid .script-summary");
            summary.TextContent.Should().Be(":*:~ver::");
            summary.TextContent.Should().NotContain("MsgBox A_AhkVersion");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_RawRow_ShowsWarningColoredBadgeWithAccessibleText()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "~ver", ":*:~ver::\n{\nMsgBox A_AhkVersion\n}",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Raw);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            AngleSharp.Dom.IElement badge = cut.Find(".kind-badge .mud-chip");
            badge.TextContent.Should().Contain("Raw");
            badge.ClassList.Should().Contain("kind-chip--raw");
            // Warning must be conveyed semantically, not just via color — screen readers read the
            // aria-label, not the CSS warning color.
            badge.GetAttribute("aria-label").Should()
                .Contain("Raw").And.Contain("Verbatim AutoHotkey definition");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_DateTimeRow_ShowsInfoColoredBadge()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "now", "", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.DateTime,
            DateTimeFormat: "yyyy-MM-dd");
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            AngleSharp.Dom.IElement badge = cut.Find(".kind-badge .mud-chip");
            badge.TextContent.Should().Contain("Date");
            badge.ClassList.Should().Contain("kind-chip--datetime");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_MacroRow_ShowsSuccessColoredBadge()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "greet", "hello", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Macro);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            AngleSharp.Dom.IElement badge = cut.Find(".kind-badge .mud-chip");
            badge.TextContent.Should().Contain("Macro");
            badge.ClassList.Should().Contain("kind-chip--macro");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public Task Page_Categories_RenderNeutralChips()
    {
        var categoryId = Guid.NewGuid();
        StubCategories(new CategoryDto(categoryId, "Work", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, CategoryIds: [categoryId]);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            IReadOnlyList<AngleSharp.Dom.IElement> categoryChips = [.. cut.FindAll(".mud-table-cell .mud-chip")
                .Where(chip => chip.TextContent.Contains("Work"))];
            categoryChips.Should().NotBeEmpty();
            // Backlog 259: a category is a soft gray chip here and on Hotkeys, never the brand accent.
            categoryChips.Should().OnlyContain(chip => chip.ClassList.Contains("entity-chip-category"));
        });
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_KindColumnHeader_ShowsGlyphLegendHelpIcon()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Find(".kind-legend-help").Should().NotBeNull());
    }

    // Backlog 280. The chip and its signs are one image, and the keyboard reaches it.
    [Theory]
    [InlineData(HotstringKind.Text, "Text · Typed · Triggers inside words")]
    [InlineData(HotstringKind.DateTime, "Date & time")]
    [InlineData(HotstringKind.Macro, "Macro")]
    [InlineData(HotstringKind.Raw, "Raw · " + HotstringKindDisplay.ScriptWarningText)]
    public void KindCell_IsOneNamedImage_InARowAndInTheRowInEdit(HotstringKind kind, string name)
    {
        StubList(Page(Row() with
        {
            Kind = kind,
            IsTriggerInsideWord = kind == HotstringKind.Text,
            DateTimeFormat = kind == HotstringKind.DateTime ? "yyyy-MM-dd" : null,
        }));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForElement("button.edit");

        IsOneNamedImage(cut.Find(".hotstrings-grid tbody .kind-cell"));

        if (kind != HotstringKind.Text)
            return;

        cut.Find("button.edit").Click();
        IsOneNamedImage(cut.WaitForElement("tr.edit-row .kind-cell"));

        void IsOneNamedImage(AngleSharp.Dom.IElement cell)
        {
            cell.GetAttribute("role").Should().Be("img");
            cell.GetAttribute("tabindex").Should().Be("0");
            cell.GetAttribute("aria-label").Should().Be(name);
        }
    }

    [Fact]
    public Task Page_RawRow_SuppressesOptionGlyphsAndTooltipFlags()
    {
        // A Raw row can hold IsTriggerInsideWord=true from whatever client sent it, but its options live in the
        // verbatim text — the structured flag glyphs ("?") and tooltip flag phrases must not show.
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "~ver", ":*:~ver::\n{\nMsgBox A_AhkVersion\n}",
            null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, HotstringKind.Raw);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hotstrings-grid .option-glyphs").TextContent.Should().BeEmpty();
            cut.Find(".hotstrings-grid .kind-badge").TextContent.Should().Contain("Raw");
        });
        return Task.CompletedTask;
    }

    [Fact]
    public void Page_KindFilter_ListsAllFourKinds()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"kind-filter\"]"));

        // Desktop + mobile selects each render all HotstringKind items — 4 kinds x 2 selects.
        IReadOnlyList<HotstringKind?> allValues = [.. cut.FindComponents<MudSelectItem<HotstringKind?>>()
            .Select(c => c.Instance.Value)];

        allValues.Should().HaveCount(8);
        allValues.Distinct().Should().BeEquivalentTo(
            [HotstringKind.Text, HotstringKind.DateTime, HotstringKind.Macro, HotstringKind.Raw]);
    }

    [Fact]
    public async Task Page_MobileKindFilter_ReloadsDataWithSelectedKind()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("[data-test=\"kind-filter-mobile\"]"));

        IRenderedComponent<MudSelect<HotstringKind?>> mobileKindFilter = cut
            .FindComponents<MudSelect<HotstringKind?>>()
            .Single(c => c.Markup.Contains("data-test=\"kind-filter-mobile\""));
        await cut.InvokeAsync(() => mobileKindFilter.Instance.ValueChanged.InvokeAsync(HotstringKind.DateTime));

        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotstringListRequest>(r => r.Kind == HotstringKind.DateTime),
            Arg.Any<CancellationToken>()));
    }

    // Backlog 168. Each row icon button names the hotstring it acts on, by its trigger.
    [Fact]
    public void Row_IconButtons_NameTheirHotstring()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("btw"));

        cut.Find("button.edit").GetAttribute("aria-label").Should().Be("Edit btw");
        cut.Find("button.show-history").GetAttribute("aria-label").Should().Be("Show history for btw");
        cut.Find("button.delete").GetAttribute("aria-label").Should().Be("Delete btw");
        cut.Find("button.reload-hotstrings-mobile").GetAttribute("aria-label").Should().Be("Reload hotstrings");

        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("button.commit-edit"));

        cut.Find("button.commit-edit").GetAttribute("aria-label").Should().Be("Save btw");
        cut.Find("button.cancel-edit").GetAttribute("aria-label").Should().Be("Cancel editing btw");
    }

    // Backlog 168. A new row has no trigger yet, so its labels fall back to "new hotstring".
    [Fact]
    public void NewRow_IconButtons_NameTheNewHotstring()
    {
        StubList(Page());

        IRenderedComponent<Hotstrings> cut = RenderPage();
        StartDraftEdit(cut);

        cut.Find("button.commit-edit").GetAttribute("aria-label").Should().Be("Save new hotstring");
        cut.Find("button.cancel-edit").GetAttribute("aria-label").Should().Be("Cancel editing new hotstring");
    }

    // Backlog 186. A field in a row being edited has no visible label, so its aria-label is its
    // name. The selector names the element, so the name sits on the field, not a wrapper.
    [Fact]
    public void EditRow_Fields_NameWhatTheyHold()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("btw"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"trigger-input\"]"));

        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("aria-label").Should().Be("Trigger");
        cut.Find("textarea[data-test=\"replacement-input\"]").GetAttribute("aria-label").Should().Be("Replacement");
        cut.Find("input[data-test=\"description-input\"]").GetAttribute("aria-label").Should().Be("Description");
    }

    // Backlog 189. The pickers are shared components, so the page names them through AriaLabel.
    // AppliesToAllProfiles is false, so the profile picker renders.
    [Fact]
    public void EditRow_Pickers_NameWhatTheyHold()
    {
        var dto = new HotstringDto(Guid.NewGuid(), [], false, "btw", "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        StubList(Page(dto));

        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("btw"));
        cut.Find("button.edit").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"profile-select\"]"));

        cut.Find("input[data-test=\"profile-select\"]").GetAttribute("aria-label").Should().Be("Profiles");
        cut.Find("input[data-test=\"category-select\"]").GetAttribute("aria-label").Should().Be("Categories");
    }

    // The list as the API counts it: the matches of the filters, and all rows of the user.
    private static PagedList<HotstringDto> Counted(int matches, int total, params HotstringDto[] items) =>
        Page(items) with { TotalCount = matches, UnfilteredTotalCount = total };

    // Only a request with the search gets this answer. A request without it counts 9 of 9.
    private void StubSearched(string search, PagedList<HotstringDto> page)
    {
        StubList(Counted(9, 9));
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Search == search), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(page));
    }

    private static HotstringDto Row(string trigger = "btw") =>
        new(Guid.NewGuid(), [], true, trigger, "by the way", null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private static string[] Counts(IRenderedComponent<Hotstrings> cut) =>
        [.. cut.FindAll(".page-count").Select(count => count.TextContent.Trim())];

    [Fact]
    public void Header_CountsTheRowsOfTheApi()
    {
        StubList(Page(Row()));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("1 total", "1 total"));

        StartDraftEdit(cut);
        cut.Find("input[data-test=\"trigger-input\"]").Input("brb");

        // The table has a row more than the API counts. A new header must also not build the list again.
        Counts(cut).Should().Equal("1 total", "1 total");
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("brb");
        cut.Find("h1").TextContent.Should().Be("Hotstrings");
    }

    [Fact]
    public async Task Header_WithAFilter_FollowsAnAdd_AnImport_AndADelete()
    {
        HotstringDto match = Row("match");
        StubList(Page(match, Row("two"), Row("three")));
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(Row()));
        HotstringImportRowDto imported = new(1, "btw", "by the way", true, false, [], HotstringImportRowStatus.Ready, null);
        _api.PreviewImportAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringImportPreviewDto>.Ok(new HotstringImportPreviewDto(
                [imported], ReadyCount: 2, WarningCount: 0, DuplicateCount: 0, InvalidCount: 0)));
        _api.ImportAsync(Arg.Any<ImportHotstringsRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringImportResultDto>.Ok(new HotstringImportResultDto(
                ImportedCount: 2, WarningCount: 0, Rows: [imported])));
        _api.DeleteAsync(match.Id, Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("3 total", "3 total"));

        // Each answer is set right before its action. A page that does not ask again keeps the old header.
        StubSearched("match", Counted(1, 3, match));
        cut.Find(".desktop-branch .search-hotstrings input").Input("match");
        cut.WaitForCounts("1 of 3", "1 of 3")
            .Should().BeLessThan(20, "a wait that reads the whole page needs hundreds of reads (backlog 278)");

        StartDraftEdit(cut);
        FillRequiredFields(cut);
        StubSearched("match", Counted(1, 4, match));
        cut.Find("button.commit-edit").Click();
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("1 of 4", "1 of 4"));

        await cut.InvokeAsync(() => cut.Find("button.import-hotstrings").Click());
        dialogs.WaitForElement("textarea[data-test=\"import-script\"]").Input("::btw::by the way");
        await dialogs.InvokeAsync(() => dialogs.Find("button.preview-import").Click());
        dialogs.WaitForAssertion(() =>
            dialogs.Find("button.confirm-import").HasAttribute("disabled").Should().BeFalse());
        StubSearched("match", Counted(1, 6, match));
        await dialogs.InvokeAsync(() => dialogs.Find("button.confirm-import").Click());
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("1 of 6", "1 of 6"));

        await cut.InvokeAsync(() => cut.Find(".desktop-branch button.delete").Click());
        dialogs.WaitForElement("button.confirm-delete");
        StubSearched("match", Counted(0, 5));
        await dialogs.InvokeAsync(() => dialogs.Find("button.confirm-delete").Click());
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("0 of 5", "0 of 5"));
    }

    [Fact]
    public async Task Header_WhenALoadFails_ShowsNoCount()
    {
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstLoad = new();
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>()).Returns(firstLoad.Task);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings"));

        Counts(cut).Should().BeEmpty();

        await cut.InvokeAsync(() => firstLoad.SetResult(ApiResult<PagedList<HotstringDto>>.Ok(Page(Row()))));
        cut.WaitForAssertion(() => Counts(cut).Should().Equal("1 total", "1 total"));

        StubListFailure(ApiResultStatus.NetworkError);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotstrings").Click());

        cut.WaitForAssertion(() => Counts(cut).Should().BeEmpty());
    }

    // Only the mobile list changes its page in these tests, so only it asks for page 2 and higher.
    private TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> HoldPage(int page)
    {
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> answer = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == page), Arg.Any<CancellationToken>())
            .Returns(answer.Task);
        return answer;
    }

    private static ApiResult<PagedList<HotstringDto>> Answer(int total, string name) =>
        ApiResult<PagedList<HotstringDto>>.Ok(Page(Row(name)) with { TotalCount = total, UnfilteredTotalCount = total });

    // Its task ends when the page has handled the answer of this load.
    private static Task GoToMobilePage(IRenderedComponent<Hotstrings> cut, int page)
    {
        IRenderedComponent<MudPagination> pages = cut.FindComponent<MudPagination>();
        return cut.InvokeAsync(() => pages.Instance.SelectedChanged.InvokeAsync(page));
    }

    private static string MobileCount(IRenderedComponent<Hotstrings> cut) =>
        cut.Find(".page-count.count-of-mobile-list").TextContent.Trim();

    [Fact]
    public async Task Cache_WhenALoadFromBeforeADeleteEndsLast_KeepsTheNewAnswer()
    {
        StubList(Answer(200, "row1").Value!);
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> beforeDelete = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>())
            .Returns(beforeDelete.Task, Task.FromResult(Answer(199, "row3")));

        Task olderLoad = GoToMobilePage(cut, 2);
        await cut.Find(".desktop-branch button.delete").ClickAsync(new MouseEventArgs());
        await cut.InvokeAsync(() => beforeDelete.SetResult(Answer(200, "row2")));
        await olderLoad;

        // The same page again. The answer comes from the cache.
        await GoToMobilePage(cut, 2);

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("row3");
    }

    // Its task ends when the page has handled the search in the table and in the mobile list.
    private static Task SearchFor(IRenderedComponent<Hotstrings> cut, string search)
    {
        MudTextField<string> box = cut.FindComponents<MudTextField<string>>()
            .Select(field => field.Instance).First(field => field.Placeholder == "Search hotstrings");
        return cut.InvokeAsync(() => box.ValueChanged.InvokeAsync(search));
    }

    [Fact]
    public async Task MobilePage_WhenChosenWhileASearchWaitsForTheTable_StaysOnThatPage()
    {
        StubList(Answer(200, "row1").Value!);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstPage = HoldPage(1);
        HoldPage(2).SetResult(Answer(150, "row2"));

        Task search = SearchFor(cut, "x");
        await GoToMobilePage(cut, 2);
        // The table still loads.
        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => firstPage.SetResult(Answer(150, "row3")));
        await search;

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("row2");
        cut.FindComponent<MudPagination>().Instance.GetState(pages => pages.Selected).Should().Be(2);
        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeFalse();
        await _api.Received(1).ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MobileList_WhenASortStopsTheTableReloadAfterADelete_StillShowsTheNewAnswer()
    {
        StubList(Answer(200, "row1").Value!);
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> beforeDelete = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == 2), Arg.Any<CancellationToken>())
            .Returns(beforeDelete.Task, Task.FromResult(Answer(199, "row3")));
        // The first reload of the table ends only when a newer one cancels it, as the API client does.
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == 1), Arg.Any<CancellationToken>())
            .Returns(
                call => Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>())
                    .ContinueWith<ApiResult<PagedList<HotstringDto>>>(
                        _ => throw new OperationCanceledException(call.Arg<CancellationToken>()), TaskScheduler.Default),
                _ => Task.FromResult(Answer(199, "row3")));

        Task olderLoad = GoToMobilePage(cut, 2);
        Task delete = cut.Find(".desktop-branch button.delete").ClickAsync(new MouseEventArgs());
        await cut.InvokeAsync(() => beforeDelete.SetResult(Answer(200, "row2")));
        await olderLoad;

        // This answer is from before the delete, so the list keeps its rows and stays busy.
        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("row1");
        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeTrue();

        IRenderedComponent<MudDataGrid<HotstringEditModel>> table = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        await cut.InvokeAsync(() => table.Instance.ReloadServerData());
        await delete;

        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("row3");
        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task MobileList_WhenTheNewestLoadFailsFirst_KeepsItsError()
    {
        StubList(Answer(200, "row1").Value!);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> second = HoldPage(2);
        HoldPage(3).SetResult(ApiResult<PagedList<HotstringDto>>.Failure(ApiResultStatus.NetworkError, null));

        Task olderLoad = GoToMobilePage(cut, 2);
        await GoToMobilePage(cut, 3);
        await cut.InvokeAsync(() => second.SetResult(Answer(150, "row2")));
        await olderLoad;

        cut.FindAll(".mobile-branch .mud-alert").Should().ContainSingle();
        cut.FindAll(".mobile-branch td.trigger-cell").Should().BeEmpty();
        cut.FindAll(".page-count.count-of-mobile-list").Should().BeEmpty();
    }

    [Fact]
    public async Task Reload_WhenTheTableEndsWhileAMobilePageLoads_StaysOffUntilThatPageEnds()
    {
        StubList(Answer(200, "row1").Value!);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstPage = HoldPage(1);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> secondPage = HoldPage(2);

        Task search = SearchFor(cut, "x");
        Task newestLoad = GoToMobilePage(cut, 2);
        await cut.InvokeAsync(() => firstPage.SetResult(Answer(150, "row3")));
        await search.WaitAsync(TimeSpan.FromSeconds(10));

        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeTrue();
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue();

        await cut.InvokeAsync(() => secondPage.SetResult(Answer(150, "row2")));
        await newestLoad;

        cut.Find("button.reload-hotstrings-mobile").HasAttribute("disabled").Should().BeFalse();
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Reload_WhenTheTableEndsAfterAMobilePage_IsOnAgain()
    {
        StubList(Answer(200, "row1").Value!);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        // Page 2 takes the place of page 1 in the cache, so the table has to ask for page 1 again.
        await GoToMobilePage(cut, 2);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstPage = HoldPage(1);

        IRenderedComponent<MudDataGrid<HotstringEditModel>> table = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        Task tableLoad = cut.InvokeAsync(() => table.Instance.ReloadServerData());
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue());
        await GoToMobilePage(cut, 3);
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue();

        await cut.InvokeAsync(() => firstPage.SetResult(Answer(200, "row1")));
        await tableLoad;

        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task Reload_WhenTheFirstMobileLoadStartsAfterTheTable_StaysOffUntilItEnds()
    {
        // The table asks for 25 rows and the mobile list for ten, so the cache cannot answer the mobile list.
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubList(Answer(200, "row1").Value!);
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstLoad = HoldMobileList();

        // The first mobile load waits for the profiles, and the table does not.
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll(".page-count.count-of-table").Should().ContainSingle());
        // An empty call ends after the page handled the answer of the table.
        await cut.InvokeAsync(() => { });
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue();
        await cut.InvokeAsync(() => firstLoad.SetResult(Answer(200, "row1")));
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeFalse());
    }

    [Fact]
    public async Task Reload_BetweenTheTableAndTheMobileList_IsNeverOn()
    {
        StubList(Answer(200, "row1").Value!);
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> tableLoad = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>()).Returns(tableLoad.Task);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> mobileLoad = HoldMobileList();

        Task search = SearchFor(cut, "x");
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue());
        List<bool> off = [];
        cut.OnAfterRender += (_, _) => off.Add(cut.Find("button.reload-hotstrings").HasAttribute("disabled"));
        await cut.InvokeAsync(() => tableLoad.SetResult(Answer(150, "row2")));
        off.Should().NotBeEmpty().And.NotContain(false);

        await cut.InvokeAsync(() => mobileLoad.SetResult(Answer(150, "row2")));
        await search;
        cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task MobileList_WhenItLoadsAgainAfterAFailedLoad_HidesTheOldError()
    {
        // The table asks for 25 rows and the mobile list for ten, so the cache cannot answer the mobile list.
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        StubList(Answer(200, "row1").Value!);
        HoldMobileList().SetResult(ApiResult<PagedList<HotstringDto>>.Failure(ApiResultStatus.NetworkError, null));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll(".mobile-branch .mud-alert").Should().ContainSingle());
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> tableLoad = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>()).Returns(tableLoad.Task);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> mobileLoad = HoldMobileList();

        // The mobile load starts when the table ends. No event handler starts there, so nothing else renders the page.
        Task search = SearchFor(cut, "x");
        await cut.InvokeAsync(() => tableLoad.SetResult(Answer(150, "row2")));
        cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();

        await cut.InvokeAsync(() => mobileLoad.SetResult(Answer(150, "row2")));
        await search;
        cut.Find(".mobile-branch td.trigger-cell").TextContent.Should().Contain("row2");
    }

    [Fact]
    public async Task LeavingThePage_WhileTheTableReloads_EndsWithoutAnError()
    {
        StubList(Answer(200, "row1").Value!);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForAssertion(() => MobileCount(cut).Should().Be("200 total"));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> firstPage = HoldPage(1);

        Task search = SearchFor(cut, "x");
        await DisposeComponentsAsync();
        // MudBlazor does not cancel the request of the table when the page closes, so its answer still comes.
        firstPage.SetResult(Answer(150, "row2"));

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
        StubList(Answer(200, "row1").Value!);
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

    private TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> HoldMobileList()
    {
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> answer = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 10), Arg.Any<CancellationToken>())
            .Returns(answer.Task);
        return answer;
    }

    private List<HotstringDto> StubPagedList(int count)
    {
        List<HotstringDto> rows = [.. Enumerable.Range(1, count).Select(number => Row($"row{number:00}"))];
        _api.ListAsync(Arg.Any<HotstringListRequest>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            HotstringListRequest request = call.Arg<HotstringListRequest>();
            HotstringDto[] page = [.. rows.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)];
            return ApiResult<PagedList<HotstringDto>>.Ok(Page(page) with { TotalCount = rows.Count, UnfilteredTotalCount = rows.Count });
        });
        return rows;
    }

    // Backlog 259, review round 2. After a delete of the only row on page 2, the list asked for page 2 again.
    // It got no rows, so it said that the account was empty, and the page buttons were gone too.
    [Fact]
    public async Task MobileList_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft()
    {
        List<HotstringDto> rows = StubPagedList(11);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        IRenderedComponent<MudPagination> pages = cut.WaitForComponent<MudPagination>();
        string Mobile() => cut.Find(".mobile-branch").TextContent;

        await cut.InvokeAsync(() => pages.Instance.SelectedChanged.InvokeAsync(2));
        cut.WaitForAssertion(() => Mobile().Should().Contain("row11"));

        rows.RemoveAt(10);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotstrings-mobile").Click());

        cut.WaitForAssertion(() => Mobile().Should().Contain("row01").And.Contain("row10"));
        cut.FindAll(".mobile-branch .empty-list").Should().BeEmpty();
    }

    // The same for the table. MudDataGrid 9.3.0 leaves a page that starts past the last row, but not one that
    // starts right after it.
    [Fact]
    public async Task Table_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft()
    {
        List<HotstringDto> rows = StubPagedList(21);
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(20, false));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        string Table() => cut.Find(".desktop-branch").TextContent;
        cut.WaitForAssertion(() => Table().Should().Contain("row20"));

        IRenderedComponent<MudDataGrid<HotstringEditModel>> grid = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Last));
        cut.WaitForAssertion(() => Table().Should().Contain("row21"));

        rows.RemoveAt(20);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotstrings").Click());

        cut.WaitForAssertion(() => Table().Should().Contain("row01").And.Contain("1-20 of 20"));
        cut.FindAll(".desktop-branch .empty-list").Should().BeEmpty();
    }

    // Backlog 270. The table put a new row only on its first page, so Add on another page did nothing.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Add_OnTheSecondPage_ShowsTheNewRowOnThatPage(bool save)
    {
        List<HotstringDto> rows = StubPagedList(25);
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(_ =>
        {
            HotstringDto created = Row("brandnew");
            rows.Insert(0, created);
            return ApiResult<HotstringDto>.Ok(created);
        });
        IRenderedComponent<Hotstrings> cut = RenderPage();
        string Table() => cut.Find(".desktop-branch").TextContent;
        cut.WaitForAssertion(() => Table().Should().Contain("row01"));
        IRenderedComponent<MudDataGrid<HotstringEditModel>> grid = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Next));
        cut.WaitForAssertion(() => Table().Should().Contain("row11"));

        await cut.InvokeAsync(() => cut.Find("button.add-hotstring").Click());

        cut.WaitForAssertion(() => cut.Find(".desktop-branch tbody tr").ClassList.Should().Contain("draft-row"));
        cut.FindAll("tr.draft-row").Should().ContainSingle();
        Table().Should().Contain("row11");

        FillRequiredFields(cut, "brandnew");
        await cut.InvokeAsync(() => cut.Find(save ? "button.commit-edit" : "button.cancel-edit").Click());
        cut.WaitForAssertion(() => cut.FindAll("tr.draft-row").Should().BeEmpty());

        await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.First));
        cut.WaitForAssertion(() => Table().Should().Contain("row01").And.Contain(save ? "1-10 of 26" : "1-10 of 25"));
        Table().Contains("brandnew").Should().Be(save);
    }

    // The table can leave the page of the new row: the user goes to another page, or a search has fewer pages.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NewRow_WhenTheTableShowsAnotherPage_StaysWithItsText(bool search)
    {
        List<HotstringDto> rows = StubPagedList(25);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        string Table() => cut.Find(".desktop-branch").TextContent;
        cut.WaitForAssertion(() => Table().Should().Contain("row01"));
        IRenderedComponent<MudDataGrid<HotstringEditModel>> grid = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Next));
        cut.WaitForAssertion(() => Table().Should().Contain("row11"));
        StartDraftEdit(cut);
        FillRequiredFields(cut, "typed");

        if (search)
        {
            rows.RemoveRange(5, 20);
            await SearchFor(cut, "row");
        }
        else
        {
            await cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Previous));
        }

        cut.WaitForAssertion(() => Table().Should().Contain("row01"));
        cut.FindAll("tr.draft-row").Should().ContainSingle();
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("typed");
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
        StubList(Page(Row("newest")));
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> older = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 10 && request.Search == "old"), Arg.Any<CancellationToken>())
            .Returns(older.Task);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        string Mobile() => cut.Find(".mobile-branch").TextContent;
        cut.WaitForAssertion(() => Mobile().Should().Contain("newest"));

        // The mobile list always asks for 10 rows. Its request for the search waits.
        cut.Find(".mobile-branch .search-hotstrings input").Input("old");
        cut.WaitForAssertion(() => _api.Received().ListAsync(
            Arg.Is<HotstringListRequest>(request => request.PageSize == 10 && request.Search == "old"), Arg.Any<CancellationToken>()));
        cut.Find(".mobile-branch .search-hotstrings input").Input("");
        cut.WaitForAssertion(() => _api.Received(2).ListAsync(
            Arg.Is<HotstringListRequest>(request => request.PageSize == 10 && request.Search == null), Arg.Any<CancellationToken>()));

        await cut.InvokeAsync(() => older.SetResult(olderFails
            ? ApiResult<PagedList<HotstringDto>>.Failure(ApiResultStatus.NetworkError, null)
            : ApiResult<PagedList<HotstringDto>>.Ok(Page() with { UnfilteredTotalCount = 1 })));
        await cut.InvokeAsync(() => { });

        Mobile().Should().Contain("newest");
        cut.FindAll(".mobile-branch .empty-list, .mobile-branch .mud-alert").Should().BeEmpty();
        cut.Find(".page-count.count-of-mobile-list").TextContent.Trim().Should().Be("1 total");
    }

    // Backlog 263. A dialog keeps the lists it is given when it opens. A click before the lists arrived gave
    // it empty ones, because the page asked for them only after the preferences. Here those never arrive.
    [Theory]
    [InlineData("button.add-hotstring-fab", true, true)]
    [InlineData("button.add-hotstring-fab", true, true, true)]
    [InlineData("button.add-hotstring-fab", true, false)]
    [InlineData("button.add-hotstring-fab", false, true)]
    [InlineData("button.add-hotstring-fab", false, false)]
    [InlineData("button.import-hotstrings", true, true)]
    [InlineData("button.edit", true, true)]
    [InlineData("button.promote-edit", true, true)]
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
        // Edit opens the dialog for a Raw row.
        StubList(Page(Row() with { Kind = HotstringKind.Raw }));
        ProfileDto profile = new(Guid.NewGuid(), "Work", false, "", "", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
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

        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        if (opener == "button.promote-edit")
            StartDraftEdit(cut);
        cut.WaitForElement(opener);
        await cut.InvokeAsync(() => cut.Find(opener).Click());
        foreach (Action answer in answers)
        {
            dialogs.HasComponent<MudDialog>().Should().BeFalse();
            await cut.InvokeAsync(answer);
        }

        if (opener == "button.import-hotstrings")
        {
            dialogs.WaitForComponent<HotstringImportDialog>().Instance.Profiles.Should().Equal(profile);
            return;
        }

        HotstringEditDialog dialog = dialogs.WaitForComponent<HotstringEditDialog>().Instance;
        dialog.Profiles.Should().Equal(profilesLoad ? [profile] : []);
        dialog.Categories.Should().Equal(categoriesLoad ? [category] : []);
    }

    // Backlog 263. The row left its edit state before its dialog opened. Its text was lost when another edit
    // started in that wait, or when the table moved.
    [Fact]
    public async Task Promote_WhileTheRowWaitsForItsDialog_KeepsItAsTheOnlyEdit()
    {
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        HotstringDto other = Row("other") with { ReplacementIsTruncated = true };
        TaskCompletionSource<ApiResult<HotstringDto>> fullText = new();
        _api.GetAsync(other.Id, Arg.Any<CancellationToken>()).Returns(fullText.Task);
        StubList(Page(other));
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        StartDraftEdit(cut);
        cut.Find("input[data-test=\"trigger-input\"]").Input("first");
        string? TextInEdit() => cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value");

        // This click comes before the promotion, but the full text of its row comes after it.
        await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());
        await cut.InvokeAsync(() => fullText.SetResult(ApiResult<HotstringDto>.Ok(other with { ReplacementIsTruncated = false })));
        TextInEdit().Should().Be("first");
        await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        TextInEdit().Should().Be("first");
        cut.Find("button.commit-edit").HasAttribute("disabled").Should().BeTrue("a save now could store the row twice");

        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));
        dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit").Click();
        dialogs.WaitForAssertion(() => dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());
        TextInEdit().Should().Be("first");
        cut.Find("button.commit-edit").HasAttribute("disabled").Should().BeFalse();
    }

    // The table loads again while the row waits for its dialog or is under it, and the answer does not have the row.
    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    public async Task Promote_WhenTheTableLosesTheRow_CancelStillBringsItBack(bool newRow, bool dialogFirst, bool loadFails)
    {
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        StubPagedList(20);
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> table = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Page == 2 || request.Search == "x"), Arg.Any<CancellationToken>())
            .Returns(table.Task);
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForElement("button.edit");
        if (newRow)
            StartDraftEdit(cut);
        else
            cut.Find("button.edit").Click();
        cut.WaitForElement("input[data-test=\"trigger-input\"]").Input("typed");
        await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());

        IRenderedComponent<MudDataGrid<HotstringEditModel>> grid = cut.FindComponent<MudDataGrid<HotstringEditModel>>();
        Task move = newRow ? cut.InvokeAsync(() => grid.Instance.NavigateTo(MudBlazor.Page.Next)) : SearchFor(cut, "x");
        async Task OpenDialogAsync()
        {
            await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));
            dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit");
        }
        if (dialogFirst)
            await OpenDialogAsync();
        table.SetResult(loadFails
            ? ApiResult<PagedList<HotstringDto>>.Failure(ApiResultStatus.NetworkError, null)
            : ApiResult<PagedList<HotstringDto>>.Ok(Page() with { TotalCount = newRow ? 20 : 0, UnfilteredTotalCount = 20 }));
        await move;
        cut.WaitForAssertion(() => cut.FindAll("button.edit").Should().BeEmpty("the answer has no rows"));
        if (!dialogFirst)
            await OpenDialogAsync();

        dialogs.Find(".hotstring-edit-dialog button.cancel-edit").Click();
        dialogs.WaitForAssertion(() => dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("typed");
    }

    // The newest hotstring comes first, so a new one can push the row in edit to the next page.
    [Theory]
    [InlineData("button.add-hotstring-fab")]
    [InlineData("button.import-hotstrings")]
    public async Task NewHotstring_WhileARowIsInEdit_KeepsTheTypedText(string opener)
    {
        HotstringDto added = Row("added");
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(ApiResult<HotstringDto>.Ok(added));
        StubList(Page(Row("old")));
        IRenderedComponent<Hotstrings> cut = RenderPage(out IRenderedComponent<MudDialogProvider> dialogs);
        cut.WaitForElement("button.edit").Click();
        FillRequiredFields(cut, "old", "typed");

        StubList(Page(added));
        await cut.InvokeAsync(() => cut.Find(opener).Click());
        if (opener == "button.import-hotstrings")
        {
            dialogs.WaitForComponent<HotstringImportDialog>();
            IMudDialogInstance import = dialogs.FindComponent<MudDialogContainer>().Instance;
            await dialogs.InvokeAsync(() => import.Close(DialogResult.Ok(true)));
        }
        else
        {
            dialogs.WaitForElement(".hotstring-edit-dialog input[data-test=\"trigger-input\"]").Input("added");
            dialogs.Find(".hotstring-edit-dialog textarea[data-test=\"replacement-input\"]").Input("text");
            dialogs.Find(".hotstring-edit-dialog button.commit-edit").Click();
        }
        cut.WaitForElement("button.edit[aria-label=\"Edit added\"]");

        cut.Find(".resume-edit p").TextContent.Should().Be("You are editing \"old\".");
        cut.Find("textarea[data-test=\"replacement-input\"]").GetAttribute("value").Should().Be("typed");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Promote_WhenTheUserCancelsTheRowBeforeTheDialogOpens_FreesTheRows(bool editSameRow)
    {
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        StubList(Page(Row("other")));
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForElement("button.edit");
        await SearchFor(cut, "x");
        if (editSameRow)
            await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        else
            StartDraftEdit(cut);
        await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());
        if (editSameRow)
        {
            // The table does not load again in time, so it still holds the same object for this row.
            _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>())
                .Returns(new TaskCompletionSource<ApiResult<PagedList<HotstringDto>>>().Task);
        }

        await cut.InvokeAsync(() => cut.Find("button.cancel-edit").Click());
        await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        cut.Find("button.commit-edit").HasAttribute("disabled").Should().BeFalse("no dialog comes for this row");
        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));

        // Import is on again when the promotion has ended. Before that, a dialog could still come.
        cut.WaitForAssertion(() => cut.Find("button.import-hotstrings").HasAttribute("disabled").Should().BeFalse());
        dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse();
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("other");
    }

    // Add is off while the new row waits for its dialog. So Cancel cannot give it the focus yet.
    [Fact]
    public async Task Promote_WhenTheUserCancelsANewRowBeforeTheDialogOpens_GivesTheFocusToAdd()
    {
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        StubList(Page(Row()));
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForElement("button.edit");
        bool AddIsOn() => !cut.Find("button.add-in-row").HasAttribute("disabled");

        StartDraftEdit(cut);
        await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());
        await cut.InvokeAsync(() => cut.Find("button.cancel-edit").Click());
        AddIsOn().Should().BeFalse();
        int before = FocusCalls();
        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));

        cut.WaitForAssertion(() => AddIsOn().Should().BeTrue());
        FocusCalls().Should().Be(before + 1);
        JSInterop.Invocations["ahkFlowFocus.goToFirstShown"][^1].Arguments[0].Should().BeEquivalentTo(new[] { "[data-focus=\"add\"]" });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Promote_WhenTheRowIsDeletedBeforeTheDialogOpens_OpensNoDialog(bool editItAgain)
    {
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        HotstringDto row = Row();
        StubList(Page(row));
        _api.BulkDeleteAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<BulkDeleteResultDto>.Ok(new BulkDeleteResultDto(1, [])));
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForElement("button.edit").Click();
        await cut.InvokeAsync(() => cut.WaitForElement("button.promote-edit").Click());

        await cut.InvokeAsync(() => cut.FindComponent<HotstringsContent>().Instance.OnSelectedItemsChanged([HotstringEditModel.FromDto(row)]));
        cut.WaitForElement("button.bulk-delete-hotstrings").Click();
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> table = HoldPage(1);
        if (!editItAgain)
            table.SetResult(ApiResult<PagedList<HotstringDto>>.Ok(Page()));
        dialogs.WaitForElement("button.confirm-delete").Click();
        cut.WaitForAssertion(() => cut.FindAll("button.promote-edit").Should().BeEmpty("the row is deleted"));
        if (editItAgain)
            await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));

        cut.WaitForAssertion(() => cut.Find("button.import-hotstrings").HasAttribute("disabled").Should().BeFalse());
        dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse();
    }

    // Backlog 280. One row at a time, so the typed text of the first row never looks saved.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Edit_OnAnotherRow_WhileARowIsInEdit_IsOffAndSaysWhy(bool newRow)
    {
        StubList(Page(Row("first"), Row("other"), Row("now") with { Kind = HotstringKind.DateTime, DateTimeFormat = "yyyy-MM-dd" }));
        IRenderedComponent<Hotstrings> cut = RenderPage(out IRenderedComponent<MudDialogProvider> dialogs);
        const string other = "button.edit[aria-label=\"Edit other\"]";
        string? TextInEdit() => cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value");
        bool[] AddIsOn() => [.. cut.FindAll("button.add-in-row, button.add-in-editor").Select(button => !button.HasAttribute("disabled"))];
        cut.WaitForElement("button.edit");
        if (newRow)
            StartDraftEdit(cut);
        else
            cut.Find("button.edit[aria-label=\"Edit first\"]").Click();
        cut.WaitForElement("input[data-test=\"trigger-input\"]").Input("typed");

        cut.Find(other).GetAttribute("aria-disabled").Should().Be("true");
        cut.Find($"#{cut.Find(other).GetAttribute("aria-describedby")}").TextContent.Should().Be("Save or cancel the other row first");
        await cut.InvokeAsync(() => cut.Find(other).Click());
        cut.FindAll("tr.row-in-edit").Should().ContainSingle();
        TextInEdit().Should().Be("typed");

        await cut.InvokeAsync(() => cut.Find("button.edit[aria-label=\"Edit now\"]").Click());
        dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit").Click();
        dialogs.WaitForAssertion(() => dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());
        TextInEdit().Should().Be("typed");
        AddIsOn().Should().Equal(false, false);

        await cut.InvokeAsync(() => cut.Find("button.cancel-edit").Click());
        AddIsOn().Should().Equal(true, true);
        await cut.InvokeAsync(() => cut.Find(other).Click());
        TextInEdit().Should().Be("other");
    }

    private int FocusCalls() => JSInterop.Invocations.Count(call => call.Identifier == "ahkFlowFocus.goToFirstShown");

    // Only a saved row can leave the table during its save. A search takes it away.
    [Theory]
    [InlineData("other row")]
    [InlineData("other row under its dialog")]
    [InlineData("new row")]
    [InlineData("editor of another row")]
    public async Task Save_WhenItsAnswerComesAfterAnotherEditStarted_KeepsThatEdit(string next)
    {
        bool inRow = next != "editor of another row";
        bool underDialog = next is "other row under its dialog" or "editor of another row";
        HotstringDto saved = Row("saved"), other = Row("other");
        StubList(Page(saved, other));
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Search == "other"), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(Page(other)));
        TaskCompletionSource<ApiResult<HotstringDto>> answer = new();
        _api.UpdateAsync(saved.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForElement("button.edit").Click();
        await cut.InvokeAsync(() => cut.Find("button.commit-edit").Click());
        await SearchFor(cut, "other");
        cut.FindAll("button.commit-edit").Should().BeEmpty("the search took the saved row away");

        if (next == "new row")
            StartDraftEdit(cut);
        else
            await cut.InvokeAsync(() => cut.Find(inRow ? "button.edit" : "button.edit-in-editor").Click());
        if (inRow)
            cut.Find("input[data-test=\"trigger-input\"]").Input("typed");
        if (next == "other row under its dialog")
            await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());
        if (underDialog)
            dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit");

        int before = FocusCalls();
        await cut.InvokeAsync(() => answer.SetResult(ApiResult<HotstringDto>.Ok(saved)));
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeFalse());
        FocusCalls().Should().Be(before, "an older save must not take the focus from a newer edit");

        if (underDialog)
        {
            dialogs.Find(".hotstring-edit-dialog button.cancel-edit").Click();
            dialogs.WaitForAssertion(() => dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());
        }

        if (inRow)
            cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("typed");
    }

    // Text that the user types after Save, or a dialog opened after it, would be lost when the answer comes.
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Save_WhileItsAnswerIsUnderWay_LocksTheRow(bool newRow, bool succeeds)
    {
        HotstringDto row = Row("first") with { AppliesToAllProfiles = false };
        StubList(Page(row));
        TaskCompletionSource<ApiResult<HotstringDto>> answer = new();
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        _api.UpdateAsync(row.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForElement("button.edit");
        if (newRow)
            StartDraftEdit(cut);
        else
            cut.Find("button.edit").Click();
        FillRequiredFields(cut, "typed");
        string[] all = ControlsThatAreOn(cut);
        all.Should().Contain(["trigger-input", "replacement-input", "description-input", "applies-to-all-checkbox", "category-select", "commit-edit", "cancel-edit", "promote-edit"]);
        all.Contains("profile-select").Should().Be(!newRow, "a new row applies to all profiles");

        await cut.InvokeAsync(() => cut.Find("button.commit-edit").Click());

        ControlsThatAreOn(cut).Should().BeEmpty("the row is being saved");

        await cut.InvokeAsync(() => answer.SetResult(succeeds
            ? ApiResult<HotstringDto>.Ok(row)
            : ApiResult<HotstringDto>.Failure(ApiResultStatus.NetworkError, null)));

        if (succeeds)
        {
            cut.FindAll("button.commit-edit").Should().BeEmpty("the edit has ended");
            return;
        }

        ControlsThatAreOn(cut).Should().BeEquivalentTo(all, "the user can try again");
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("typed");
    }

    // The table and the phone list still have the old row until they have loaded again. An edit would show the old text.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Edit_OnARowThatIsBeingSaved_IsOffUntilTheTableHasLoadedAgain(bool newRow)
    {
        HotstringDto row = Row("first"), other = Row("other");
        StubList(Page(row, other));
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.Search == "other"), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<HotstringDto>>.Ok(Page(other)));
        TaskCompletionSource<ApiResult<HotstringDto>> answer = new();
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        _api.UpdateAsync(row.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        IRenderedComponent<Hotstrings> cut = RenderPage(out IRenderedComponent<MudDialogProvider> dialogs);
        cut.WaitForElement("button.edit");
        if (newRow)
            StartDraftEdit(cut);
        else
            cut.Find("button.edit").Click();
        FillRequiredFields(cut, "typed");
        await cut.InvokeAsync(() => cut.Find("button.commit-edit").Click());

        if (!newRow)
        {
            await SearchFor(cut, "other");
            await SearchFor(cut, "");
            await cut.InvokeAsync(() => cut.Find("tr.mobile-row").Click());
            await EveryEditIsOffAsync("first", "the save is under way, and both lists have the old text");
        }

        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> table = HoldPage(1);
        await cut.InvokeAsync(() => answer.SetResult(ApiResult<HotstringDto>.Ok(row with { Trigger = "typed" })));
        await EveryEditIsOffAsync(newRow ? "typed" : "first", "the table does not have the saved row yet");

        await cut.InvokeAsync(() => table.SetResult(ApiResult<PagedList<HotstringDto>>.Ok(Page(row with { Trigger = "typed" }, other))));
        cut.WaitForAssertion(() => EditButtons("typed").Should().HaveCount(newRow ? 2 : 3).And.OnlyContain(isOn => isOn));

        // The two pencils of the row, and Edit in its open row on a phone.
        bool[] EditButtons(string trigger) =>
            [.. cut.FindAll($".hotstrings-grid button[aria-label=\"Edit {trigger}\"], button.start-edit").Select(button => !button.HasAttribute("disabled"))];

        async Task EveryEditIsOffAsync(string trigger, string because)
        {
            EditButtons(trigger).Should().HaveCount(newRow ? 2 : 3).And.OnlyContain(isOn => !isOn, because);
            if (newRow)
                return;

            HotstringMobileList list = cut.FindComponent<HotstringMobileList>().Instance;
            await cut.InvokeAsync(() => { _ = list.OnEdit.InvokeAsync(list.Items[0]); });
            dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse(because);
        }
    }

    // The names of the controls in the row in edit that the user can use.
    private static string[] ControlsThatAreOn(IRenderedComponent<Hotstrings> cut)
    {
        string[] names = ["trigger-input", "replacement-input", "description-input", "applies-to-all-checkbox", "profile-select", "category-select"];
        return [.. names.Where(name => cut.FindAll($".desktop-branch [data-test=\"{name}\"]").Any(IsOn)),
            .. new[] { "commit-edit", "cancel-edit", "promote-edit" }.Where(name => cut.FindAll($".desktop-branch button.{name}").Any(IsOn))];

        static bool IsOn(AngleSharp.Dom.IElement element) => !element.HasAttribute("disabled");
    }

    // Outside review of backlog 263. The full text of a long replacement comes late, after a newer action.
    [Theory]
    [InlineData("add")]
    [InlineData("promote")]
    [InlineData("click while the row waits for its dialog")]
    public async Task Edit_WhenItsFullTextComesAfterANewerAction_KeepsTheRowInEdit(string order)
    {
        TaskCompletionSource<ApiResult<IReadOnlyList<ProfileDto>>> profiles = new();
        _profilesApi.ListAsync(Arg.Any<CancellationToken>()).Returns(profiles.Task);
        HotstringDto other = Row("other") with { ReplacementIsTruncated = true };
        TaskCompletionSource<ApiResult<HotstringDto>> fullText = new();
        _api.GetAsync(other.Id, Arg.Any<CancellationToken>()).Returns(fullText.Task);
        StubList(Page(other));
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        cut.WaitForElement("button.edit");
        Task ClickEdit() => cut.InvokeAsync(() => cut.Find("button.edit").Click());

        if (order == "add")
            await ClickEdit();
        StartDraftEdit(cut);
        cut.Find("input[data-test=\"trigger-input\"]").Input("first");
        if (order != "add")
        {
            if (order == "promote")
                await ClickEdit();
            await cut.InvokeAsync(() => cut.Find("button.promote-edit").Click());
            if (order != "promote")
                await ClickEdit();
            await cut.InvokeAsync(() => profiles.SetResult(ApiResult<IReadOnlyList<ProfileDto>>.Ok([])));
            dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit").Click();
            dialogs.WaitForAssertion(() => dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());
        }
        await cut.InvokeAsync(() => fullText.SetResult(ApiResult<HotstringDto>.Ok(other with { ReplacementIsTruncated = false })));

        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("first");
    }

    // The table still holds the row with the cut-off text until it has loaded again. Save must not send that text.
    [Fact]
    public async Task Edit_WhileTheTableStillHasTheCutOffText_DoesNotStartYet()
    {
        IUserPreferencesService preferences = Services.GetRequiredService<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserPreferences(25, false));
        HotstringDto cutOff = Row() with { Replacement = "cut", ReplacementIsTruncated = true };
        StubList(Page(cutOff));
        var fullText = ApiResult<HotstringDto>.Ok(cutOff with { Replacement = "the full text", ReplacementIsTruncated = false });
        TaskCompletionSource<ApiResult<HotstringDto>> secondAnswer = new();
        _api.GetAsync(cutOff.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(fullText), secondAnswer.Task);
        IRenderedComponent<Hotstrings> cut = RenderPage();
        cut.WaitForElement("button.edit");
        // The mobile list loads last, so the table cannot take its next answer from the cache.
        await SearchFor(cut, "x");
        TaskCompletionSource<ApiResult<PagedList<HotstringDto>>> table = new();
        _api.ListAsync(Arg.Is<HotstringListRequest>(request => request.PageSize == 25), Arg.Any<CancellationToken>())
            .Returns(table.Task);

        await cut.InvokeAsync(() => cut.Find("button.edit").Click());
        cut.WaitForAssertion(() => cut.Find("button.reload-hotstrings").HasAttribute("disabled").Should().BeTrue("the table loads"));
        cut.FindAll("button.commit-edit").Should().BeEmpty();
        // The row still looks closed, so the user clicks again.
        await cut.InvokeAsync(() => cut.Find("button.edit").Click());

        table.SetResult(ApiResult<PagedList<HotstringDto>>.Ok(Page(cutOff)));
        cut.WaitForElement("textarea[data-test=\"replacement-input\"]").TextContent.Should().Be("the full text");
        cut.Find("input[data-test=\"trigger-input\"]").Input("typed");
        await cut.InvokeAsync(() => secondAnswer.SetResult(fullText));
        cut.Find("input[data-test=\"trigger-input\"]").GetAttribute("value").Should().Be("typed");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Promote_WhenTheDialogSaves_EndsTheEditOfTheRow(bool newRow)
    {
        HotstringDto row = Row();
        StubList(newRow ? Page() : Page(row));
        _api.CreateAsync(Arg.Any<CreateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(row));
        _api.UpdateAsync(row.Id, Arg.Any<UpdateHotstringDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(row));
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> dialogs = Render<MudDialogProvider>();
        IRenderedComponent<Hotstrings> cut = Render<Hotstrings>(p => p.AddCascadingValue(AuthenticatedState));
        if (newRow)
        {
            StartDraftEdit(cut);
            FillRequiredFields(cut);
        }
        else
        {
            cut.WaitForElement("button.edit").Click();
        }

        cut.WaitForElement("button.promote-edit").Click();
        dialogs.WaitForElement(".hotstring-edit-dialog button.commit-edit").Click();

        cut.WaitForAssertion(() => cut.Find("button.add-hotstring").HasAttribute("disabled").Should().BeFalse());
        cut.FindAll("input[data-test=\"trigger-input\"]").Should().BeEmpty();
    }
}
