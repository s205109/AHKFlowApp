using AHKFlowApp.UI.Blazor.Components.Hotkeys;
using AHKFlowApp.UI.Blazor.Components.Hotstrings;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using AHKFlowApp.UI.Blazor.Tests.Components.Common;
using AHKFlowApp.UI.Blazor.Validation;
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

/// <summary>Backlog 258. What a page shows after a failed load, and what it keeps.</summary>
public sealed class FailedLoadPagesTests : BunitContext, IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly IHotstringsApiClient _hotstrings = Substitute.For<IHotstringsApiClient>();
    private readonly IHotkeysApiClient _hotkeys = Substitute.For<IHotkeysApiClient>();
    private readonly IProfilesApiClient _profiles = Substitute.For<IProfilesApiClient>();
    private readonly ICategoriesApiClient _categories = Substitute.For<ICategoriesApiClient>();
    private readonly IKnownShortcutsApiClient _shortcuts = Substitute.For<IKnownShortcutsApiClient>();
    private readonly IDashboardApiClient _dashboard = Substitute.For<IDashboardApiClient>();
    private IRenderedComponent<MudDialogProvider> _dialogs = default!;

    public FailedLoadPagesTests()
    {
        Services.AddPageSignIn();
        Services.AddMudServices();
        Services.AddSingleton(_hotstrings);
        Services.AddSingleton(_hotkeys);
        Services.AddSingleton(_profiles);
        Services.AddSingleton(_categories);
        Services.AddSingleton(_shortcuts);
        Services.AddSingleton(_dashboard);
        Services.AddSingleton(Substitute.For<IDownloadsApiClient>());
        IKnownShortcutCatalog catalog = Substitute.For<IKnownShortcutCatalog>();
        catalog.GetAsync(Arg.Any<CancellationToken>()).Returns(new KnownShortcutCatalogDto([]));
        Services.AddSingleton(catalog);
        IHotkeyKeyCatalog keys = Substitute.For<IHotkeyKeyCatalog>();
        keys.IsValidKey(Arg.Any<string>()).Returns(true);
        keys.ForRoleAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(ValueTask.FromResult<IReadOnlyList<HotkeyKeyDto>>([]));
        Services.AddSingleton(keys);
        Services.AddSingleton(Substitute.For<IFileSaver>());
        IUserPreferencesService preferences = Substitute.For<IUserPreferencesService>();
        preferences.GetAsync(Arg.Any<CancellationToken>()).Returns(UserPreferences.Default);
        Services.AddSingleton(preferences);
        Services.AddSingleton<TimeProvider>(new FakeTimeProvider(Now));
        Services.AddSingleton<ProfileScriptDownloader>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    public static TheoryData<Type, ApiResultStatus> PagesAndFailures
    {
        get
        {
            TheoryData<Type, ApiResultStatus> cases = [];
            foreach (Type page in new[] { typeof(UI.Blazor.Pages.Home), typeof(Hotstrings), typeof(Hotkeys), typeof(Categories),
                typeof(Profiles), typeof(Downloads), typeof(RecycleBin), typeof(KnownShortcuts) })
            {
                cases.Add(page, ApiResultStatus.SessionExpired);
                cases.Add(page, ApiResultStatus.NetworkError);
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(PagesAndFailures))]
    public void Page_AfterAFailedLoad_NeverLooksEmpty(Type page, ApiResultStatus failure)
    {
        AnswerEveryLoad(failure);

        IRenderedComponent<IComponent> cut = RenderPage(page);

        bool showsAnError = failure != ApiResultStatus.SessionExpired;
        cut.WaitForAssertion(() =>
        {
            cut.FindAll(".mud-skeleton, .mud-progress-linear, .mud-progress-circular, .mud-table-loading").Should().BeEmpty();
            cut.FindAll(".mud-alert").Any().Should().Be(showsAnError);
        });
        cut.Markup.Should().NotContainAny(" yet", "No deleted items", "No known shortcuts");
    }

    [Theory]
    [InlineData(typeof(Hotstrings), "button.edit", "textarea[data-test=replacement-input]", "button.reload-hotstrings")]
    [InlineData(typeof(Hotstrings), "button.add-hotstring", "textarea[data-test=replacement-input]", "button.reload-hotstrings")]
    [InlineData(typeof(Hotkeys), "button.start-edit", "input[data-test=description-input]", "button.reload-hotkeys")]
    [InlineData(typeof(Categories), "button.start-edit", "input[data-test=category-name-input]", "button.add-category")]
    [InlineData(typeof(Categories), "button.add-category", "input[data-test=category-name-input]", null)]
    [InlineData(typeof(Profiles), "button.start-edit", "input[data-test=profile-name-input]", "button.reload-profiles")]
    [InlineData(typeof(Profiles), "button.add-profile", "input[data-test=profile-name-input]", "button.reload-profiles")]
    public async Task RowInEdit_AfterAFailedSaveAndAFailedLoad_StaysWithItsText(
        Type page, string start, string field, string? reload)
    {
        AnswerEveryLoad(null);
        IRenderedComponent<IComponent> cut = RenderPage(page);
        cut.WaitForElement("button.delete");

        // From here every request fails. "Add" loads the table again.
        AnswerEveryLoad(ApiResultStatus.NetworkError);
        await ClickAsync(start);
        cut.WaitForElement(field);
        await cut.InvokeAsync(() => cut.Find(field).Input("My long text"));
        bool hasATrigger = cut.FindAll("input[data-test=trigger-input]").Count > 0;
        if (hasATrigger)
            await cut.InvokeAsync(() => cut.Find("input[data-test=trigger-input]").Input("btw"));

        await ClickAsync("button.commit-edit");
        AssertStillInEdit();

        if (reload is not null)
            await ClickAsync(reload);
        AssertStillInEdit();

        Task ClickAsync(string selector) => cut.InvokeAsync(() => cut.Find(selector).Click());
        void AssertStillInEdit() => cut.WaitForAssertion(() =>
            cut.FindAll(field).Select(element => ValueOf(element)).Should().Contain("My long text"));
    }

    // After a failed load the table can go to its first page and load again. The row in edit is not there.
    // With leaves, the third page fails instead of the page of the row.
    [Theory]
    [InlineData(typeof(Hotstrings), "button.edit", "textarea[data-test=replacement-input]", "button.reload-hotstrings", false)]
    [InlineData(typeof(Hotstrings), "button.edit", "textarea[data-test=replacement-input]", "button.reload-hotstrings", true)]
    [InlineData(typeof(Hotkeys), "button.start-edit", "input[data-test=description-input]", "button.reload-hotkeys", false)]
    [InlineData(typeof(Hotkeys), "button.start-edit", "input[data-test=description-input]", "button.reload-hotkeys", true)]
    [InlineData(typeof(Categories), "button.start-edit", "input[data-test=category-name-input]", "button.add-category", false)]
    public async Task RowInEdit_OnTheSecondPage_StaysAfterAFailedLoad(
        Type page, string start, string field, string load, bool leaves)
    {
        int failingPage = 0;
        AnswerEveryLoad(null);
        AnswerByPage(number => number == failingPage);
        IRenderedComponent<IComponent> cut = RenderPage(page);
        cut.WaitForElement("button.delete");
        await cut.InvokeAsync(() => GoToTheNextPage(cut, page));
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("row of page 2"));
        await ClickAsync(start);
        cut.WaitForElement(field);
        await cut.InvokeAsync(() => cut.Find(field).Input("My long text"));

        failingPage = leaves ? 3 : 2;
        if (leaves)
            await cut.InvokeAsync(() => GoToTheNextPage(cut, page));
        else
            await ClickAsync(load);
        AssertStillInEdit();

        failingPage = 0;
        // Reload on Categories ends an edit on purpose, and Add is off while its new row is there.
        if (page != typeof(Categories))
            await ClickAsync(load);
        AssertStillInEdit();

        Task ClickAsync(string selector) => cut.InvokeAsync(() => cut.Find(selector).Click());
        void AssertStillInEdit() => cut.WaitForAssertion(() =>
            cut.FindAll(field).Select(element => ValueOf(element)).Should().Contain("My long text"));
    }

    // The second page fails, and the row in edit belongs to the first page: a saved row of that page, or a new row.
    [Theory]
    [InlineData(typeof(Hotstrings), "button.edit", "textarea[data-test=replacement-input]", "button.reload-hotstrings", false)]
    [InlineData(typeof(Hotkeys), "button.start-edit", "input[data-test=description-input]", "button.reload-hotkeys", false)]
    [InlineData(typeof(Hotstrings), "button.add-hotstring", "textarea[data-test=replacement-input]", "button.reload-hotstrings", true)]
    public async Task RowInEdit_OfTheFirstPage_StaysWhenTheSecondPageFails(
        Type page, string start, string field, string reload, bool newRow)
    {
        bool secondPageFails = false;
        AnswerEveryLoad(null);
        AnswerByPage(number => number == 2 && secondPageFails);
        IRenderedComponent<IComponent> cut = RenderPage(page);
        cut.WaitForElement("button.delete");

        if (newRow)
        {
            await cut.InvokeAsync(() => GoToTheNextPage(cut, page));
            cut.WaitForAssertion(() => cut.Markup.Should().Contain("row of page 2"));
            // Reload loads the mobile list last. So the second page is no longer in the cache, and Add asks for it.
            await ClickAsync(reload);
            secondPageFails = true;
        }

        await ClickAsync(start);
        cut.WaitForElement(field);
        await cut.InvokeAsync(() => cut.Find(field).Input("My long text"));

        if (!newRow)
        {
            secondPageFails = true;
            await cut.InvokeAsync(() => GoToTheNextPage(cut, page));
        }

        AssertStillInEdit();

        secondPageFails = false;
        await ClickAsync(reload);
        AssertStillInEdit();

        Task ClickAsync(string selector) => cut.InvokeAsync(() => cut.Find(selector).Click());
        void AssertStillInEdit() => cut.WaitForAssertion(() =>
            cut.FindAll(field).Select(element => ValueOf(element)).Should().Contain("My long text"));
    }

    // Backlog 280. An expired session has no error text. The rows of before must not stand there then either.
    [Theory]
    [InlineData(ApiResultStatus.SessionExpired)]
    [InlineData(ApiResultStatus.NetworkError)]
    public async Task Hotstrings_AfterAFailedLoad_HideTheListsAndEndTheSelection(ApiResultStatus failure)
    {
        AnswerEveryLoad(null);
        ApiResult<PagedList<HotstringDto>> good = await _hotstrings.ListAsync(new HotstringListRequest(), default);
        IRenderedComponent<IComponent> cut = RenderPage(typeof(Hotstrings));
        cut.WaitForElement("button.delete");
        await cut.InvokeAsync(() => cut.Find(".hotstrings-grid tbody input[type=checkbox]").Change(true));
        cut.FindAll("button.bulk-delete-hotstrings").Should().ContainSingle();

        AnswerEveryLoad(failure);
        await ClickAsync("button.reload-hotstrings");
        cut.WaitForAssertion(() => AssertLists(shown: false));
        cut.FindAll(".mud-alert").Any().Should().Be(failure == ApiResultStatus.NetworkError);

        await ClickAsync("button.add-hotstring");
        _dialogs.WaitForElement(".hotstring-edit-dialog button.cancel-edit").Click();
        _dialogs.WaitForAssertion(() => _dialogs.HasComponent<HotstringEditDialog>().Should().BeFalse());

        _hotstrings.ListAsync(default!, default).ReturnsForAnyArgs(good);
        await ClickAsync("button.reload-hotstrings");
        cut.WaitForAssertion(() => AssertLists(shown: true));
        cut.FindAll(".hotstrings-grid tbody input[type=checkbox]").Should().ContainSingle()
            .Which.HasAttribute("checked").Should().BeFalse();

        Task ClickAsync(string selector) => cut.InvokeAsync(() => cut.Find(selector).Click());
        void AssertLists(bool shown)
        {
            (cut.Find(".hotstrings-grid").GetAttribute("style") ?? "").Contains("display: none").Should().Be(!shown);
            cut.HasComponent<HotstringMobileList>().Should().Be(shown);
            cut.FindAll("button.bulk-delete-hotstrings").Should().BeEmpty("the selected row is not in view");
        }
    }

    // The rule that keeps the row must not bring a deleted row back.
    [Theory]
    [InlineData("bulk")]
    [InlineData("mobile")]
    [InlineData("mobile bulk")]
    public async Task HotkeyInEdit_KeptAfterAFailedLoad_IsGoneAfterItsDelete(string way)
    {
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        _hotkeys.DeleteAsync(default, default).ReturnsForAnyArgs(ApiResult.Ok());
        _hotkeys.BulkDeleteAsync(default!, default).ReturnsForAnyArgs(ApiResult<BulkDeleteResultDto>.Ok(new(1, [])));
        AnswerEveryLoad(null);
        IRenderedComponent<IComponent> cut = RenderPage(typeof(Hotkeys));
        await cut.InvokeAsync(() => cut.WaitForElement("button.start-edit").Click());
        // The table loads first, and only that load fails. The phone list is still there, so its row can be deleted.
        ApiResult<PagedList<HotkeyDto>> good = await _hotkeys.ListAsync(new HotkeyListRequest(), default);
        _hotkeys.ListAsync(default!, default).ReturnsForAnyArgs(ApiResult<PagedList<HotkeyDto>>.Failure(ApiResultStatus.NetworkError, null), good);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotkeys").Click());
        cut.WaitForElement("input[data-test=description-input]");
        cut.FindAll(".desktop-branch .mud-alert").Should().ContainSingle();
        cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();
        HotkeyMobileList mobile = cut.FindComponent<HotkeyMobileList>().Instance;

        HotkeyEditModel row = cut.FindComponent<MudDataGrid<HotkeyEditModel>>().Instance.FilteredItems.Single();
        _hotkeys.ListAsync(default!, default).ReturnsForAnyArgs(ApiResult<PagedList<HotkeyDto>>.Ok(new([], 1, 10, 0, 0, false, false)));
        if (way == "mobile")
            await cut.InvokeAsync(() => mobile.OnDelete.InvokeAsync(row));
        else if (way == "mobile bulk")
            await cut.InvokeAsync(() => mobile.OnBulkDelete.InvokeAsync([row.Id!.Value]));
        else
        {
            await cut.InvokeAsync(() => cut.FindComponent<HotkeysContent>().Instance.OnSelectedItemsChanged([row]));
            await cut.InvokeAsync(() => cut.WaitForElement("button.bulk-delete-hotkeys").Click());
        }

        cut.WaitForAssertion(() => cut.FindAll("input[data-test=description-input]").Should().BeEmpty());
    }

    [Theory]
    [InlineData("bulk")]
    [InlineData("mobile")]
    [InlineData("mobile bulk")]
    public async Task HotstringInEdit_KeptAfterAFailedLoad_IsGoneAfterItsDelete(string way)
    {
        Services.AddSingleton(DeleteConfirmationStub.Answering(true));
        _hotstrings.DeleteAsync(default, default).ReturnsForAnyArgs(ApiResult.Ok());
        _hotstrings.BulkDeleteAsync(default!, default).ReturnsForAnyArgs(ApiResult<BulkDeleteResultDto>.Ok(new(1, [])));
        AnswerEveryLoad(null);
        IRenderedComponent<IComponent> cut = RenderPage(typeof(Hotstrings));
        await cut.InvokeAsync(() => cut.WaitForElement("button.edit").Click());
        // The table loads first, and only that load fails. The phone list is still there, so its row can be deleted.
        ApiResult<PagedList<HotstringDto>> good = await _hotstrings.ListAsync(new HotstringListRequest(), default);
        _hotstrings.ListAsync(default!, default).ReturnsForAnyArgs(ApiResult<PagedList<HotstringDto>>.Failure(ApiResultStatus.NetworkError, null), good);
        await cut.InvokeAsync(() => cut.Find("button.reload-hotstrings").Click());
        cut.WaitForElement("textarea[data-test=replacement-input]");
        cut.FindAll(".desktop-branch .mud-alert").Should().ContainSingle();
        cut.FindAll(".mobile-branch .mud-alert").Should().BeEmpty();
        HotstringMobileList mobile = cut.FindComponent<HotstringMobileList>().Instance;

        HotstringEditModel row = cut.FindComponent<MudDataGrid<HotstringEditModel>>().Instance.FilteredItems.Single();
        _hotstrings.ListAsync(default!, default).ReturnsForAnyArgs(ApiResult<PagedList<HotstringDto>>.Ok(new([], 1, 10, 0, 0, false, false)));
        if (way == "mobile")
            await cut.InvokeAsync(() => mobile.OnDelete.InvokeAsync(row));
        else if (way == "mobile bulk")
            await cut.InvokeAsync(() => mobile.OnBulkDelete.InvokeAsync([row.Id!.Value]));
        else
        {
            await cut.InvokeAsync(() => cut.FindComponent<HotstringsContent>().Instance.OnSelectedItemsChanged([row]));
            await cut.InvokeAsync(() => cut.WaitForElement("button.bulk-delete-hotstrings").Click());
        }

        cut.WaitForAssertion(() => cut.FindAll("textarea[data-test=replacement-input]").Should().BeEmpty());
    }

    private static void GoToTheNextPage(IRenderedComponent<IComponent> cut, Type page)
    {
        if (page == typeof(Hotstrings))
            cut.FindComponent<MudDataGrid<HotstringEditModel>>().Instance.NavigateTo(MudBlazor.Page.Next);
        else if (page == typeof(Hotkeys))
            cut.FindComponent<MudDataGrid<HotkeyEditModel>>().Instance.NavigateTo(MudBlazor.Page.Next);
        else
            cut.FindComponent<MudTable<CategoryDto>>().Instance.NavigateTo(MudBlazor.Page.Next);
    }

    // Each page has one row, and the list is long enough for more pages.
    private void AnswerByPage(Func<int, bool> fails)
    {
        Guid[] ids = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        ApiResult<PagedList<T>> Answer<T>(int page, Func<Guid, string, T> row) => fails(page)
            ? ApiResult<PagedList<T>>.Failure(ApiResultStatus.SessionExpired, null)
            : ApiResult<PagedList<T>>.Ok(new([row(ids[page - 1], $"row of page {page}")], page, 100, 200, 3, page < 3, page > 1));

        _hotstrings.ListAsync(default!, default).ReturnsForAnyArgs(call => Answer(call.Arg<HotstringListRequest>().Page,
            (id, text) => new HotstringDto(id, [], true, "btw", text, null, true, true, Now, Now)));
        _hotkeys.ListAsync(default!, default).ReturnsForAnyArgs(call => Answer(call.Arg<HotkeyListRequest>().Page,
            (id, text) => new HotkeyDto(id, [], true, text, "n", true, false, false, false,
                HotkeyActionKind.Run, null, null, "wt.exe", RunTargetKind.Application, null, null, null, null, null, Now, Now)));
        _categories.ListAsync(default!, default).ReturnsForAnyArgs(call => Answer(call.Arg<CategoryListRequest>().Page,
            (id, text) => new CategoryDto(id, text, Now, Now)));
    }

    private static string? ValueOf(AngleSharp.Dom.IElement element) =>
        element.GetAttribute("value") is { Length: > 0 } value ? value : element.TextContent;

    private IRenderedComponent<IComponent> RenderPage(Type page)
    {
        Render<MudPopoverProvider>();
        _dialogs = Render<MudDialogProvider>();
        return Render(builder =>
        {
            builder.OpenComponent<CascadingValue<Task<AuthenticationState>>>(0);
            builder.AddComponentParameter(1, "Value", PageSignIn.SignedIn);
            builder.AddComponentParameter(2, "ChildContent", (RenderFragment)(child =>
            {
                child.OpenComponent(0, page);
                child.CloseComponent();
            }));
            builder.CloseComponent();
        });
    }

    // Null answers each load well, with one row.
    private void AnswerEveryLoad(ApiResultStatus? failure)
    {
        ApiResult<T> Answer<T>(T value) => failure is { } status ? ApiResult<T>.Failure(status, null) : ApiResult<T>.Ok(value);
        PagedList<T> Page<T>(T item) => new([item], 1, 10, 1, 1, false, false);

        ProfileDto profile = new(Guid.NewGuid(), "Work", false, "", "", Now, Now);
        CategoryDto category = new(Guid.NewGuid(), "Mail", Now, Now);
        HotstringDto hotstring = new(Guid.NewGuid(), [], true, "btw", "by the way", null, true, true, Now, Now);
        HotkeyDto hotkey = new(Guid.NewGuid(), [], true, "Open terminal", "n", true, false, false, false,
            HotkeyActionKind.Run, null, null, "wt.exe", RunTargetKind.Application, null, null, null, null, null, Now, Now);

        _profiles.ListAsync(default).ReturnsForAnyArgs(Answer<IReadOnlyList<ProfileDto>>([profile]));
        _profiles.CreateAsync(default!, default).ReturnsForAnyArgs(Answer(profile));
        _profiles.UpdateAsync(default, default!, default).ReturnsForAnyArgs(Answer(profile));
        _categories.ListAsync(default!, default).ReturnsForAnyArgs(Answer(Page(category)));
        _categories.CreateAsync(default!, default).ReturnsForAnyArgs(Answer(category));
        _categories.UpdateAsync(default, default!, default).ReturnsForAnyArgs(Answer(category));
        _hotstrings.ListAsync(default!, default).ReturnsForAnyArgs(Answer(Page(hotstring)));
        _hotstrings.CreateAsync(default!, default).ReturnsForAnyArgs(Answer(hotstring));
        _hotstrings.UpdateAsync(default, default!, default).ReturnsForAnyArgs(Answer(hotstring));
        _hotstrings.ListDeletedAsync(default).ReturnsForAnyArgs(Answer<DeletedHotstringDto[]>([]));
        _hotkeys.ListAsync(default!, default).ReturnsForAnyArgs(Answer(Page(hotkey)));
        _hotkeys.UpdateAsync(default, default!, default).ReturnsForAnyArgs(Answer(hotkey));
        _hotkeys.ListDeletedAsync(default).ReturnsForAnyArgs(Answer<DeletedHotkeyDto[]>([]));
        _shortcuts.ListManagedAsync(default).ReturnsForAnyArgs(Answer(new ManagedKnownShortcutCatalogDto([])));
        _dashboard.GetStatsAsync(default).ReturnsForAnyArgs(ApiResult<DashboardStatsDto>.Failure(failure ?? ApiResultStatus.ServerError, null));
    }
}
