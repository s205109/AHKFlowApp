using System.Security.Claims;
using AHKFlowApp.UI.Blazor.Components.Common;
using AHKFlowApp.UI.Blazor.Components.KnownShortcuts;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using AHKFlowApp.UI.Blazor.Tests.Components.Common;
using AngleSharp.Dom;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

public sealed class KnownShortcutsPageTests : BunitContext, IAsyncLifetime
{
    private readonly IKnownShortcutsApiClient _api = Substitute.For<IKnownShortcutsApiClient>();
    private readonly IKnownShortcutCatalog _catalog = Substitute.For<IKnownShortcutCatalog>();

    // The add form holds a KeyPicker, which reads the key registry through this.
    private readonly IHotkeyKeyCatalog _keys = Substitute.For<IHotkeyKeyCatalog>();

    public KnownShortcutsPageTests()
    {
        Services.AddSingleton(_api);
        Services.AddSingleton(_catalog);
        Services.AddSingleton(_keys);
        Services.AddPageSignIn();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private static ManagedShortcutUseDto BuiltInUse(string usedBy = "Windows", bool ignored = false) =>
        new(usedBy, ShortcutProtection.Normal, ShortcutScope.Global, "open File Explorer",
            ShortcutRecordOrigin.BuiltIn, OwnerRecordId: null, IsIgnored: ignored);

    private static ManagedShortcutUseDto OwnerUse(Guid recordId, string usedBy = "My notes tool") =>
        new(usedBy, ShortcutProtection.Unknown, ShortcutScope.Foreground, "open my notes",
            ShortcutRecordOrigin.Owner, OwnerRecordId: recordId, IsIgnored: false);

    private static ManagedKnownShortcutDto Shortcut(
        string id, string key, params ManagedShortcutUseDto[] uses) =>
        new(id, key, Ctrl: false, Alt: false, Shift: false, Win: true, uses, WarningText: null);

    private static ManagedKnownShortcutDto BrowserShortcut() =>
        new("browser.new-window", "n", Ctrl: true, Alt: false, Shift: false, Win: false,
            [
                new("Chrome", ShortcutProtection.Normal, ShortcutScope.Foreground, "open a new window",
                    ShortcutRecordOrigin.BuiltIn, null, false),
                new("Edge", ShortcutProtection.Normal, ShortcutScope.Foreground, "open a new window",
                    ShortcutRecordOrigin.BuiltIn, null, false),
            ],
            WarningText: null);

    private void StubList(params ManagedKnownShortcutDto[] shortcuts) =>
        _api.ListManagedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(new ManagedKnownShortcutCatalogDto(shortcuts)));

    private void StubListFailure() =>
        _api.ListManagedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<ManagedKnownShortcutCatalogDto>.Failure(ApiResultStatus.ServerError, null));

    private static readonly Task<AuthenticationState> AuthenticatedState =
        Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "testuser")], "test"))));

    private IRenderedComponent<KnownShortcuts> RenderPage()
    {
        Render<MudPopoverProvider>();
        return Render<KnownShortcuts>(p => p.AddCascadingValue(AuthenticatedState));
    }

    // Confirms or cancels the delete message box. Registered before the page renders, because the
    // page resolves IDialogService once.
    private void StubDeleteConfirmation(bool confirmed)
    {
        IDialogService dialogService = DeleteConfirmationStub.Answering(confirmed);
        Services.AddSingleton(dialogService);
    }

    // Opening the add form is a click like any other, so the form can still be pending when Click
    // returns. Reading a field straight after throws ElementNotFoundException, and a
    // WaitForAssertion further down the test never runs, because the throw happens first. So wait
    // for the form here. The Save button and both text fields sit in one @if (_adding) block in
    // KnownShortcutsContent.razor, so the button appearing means the whole form is there.
    private static void OpenAddForm(IRenderedComponent<KnownShortcuts> page)
    {
        page.Find("button.add-known-shortcut").Click();
        page.WaitForElement("button.commit-edit");
    }

    // Both branches render this button with the same class and the same pair, so every lookup has
    // to say which branch it means. CSS hides one; bunit sees both.
    private static IElement Button(
        IRenderedComponent<KnownShortcuts> page, string css, string shortcutId, string usedBy,
        string branch = ".desktop-branch") =>
        page.Find($"{branch} button.{css}[data-shortcut-id=\"{shortcutId}\"][data-used-by=\"{usedBy}\"]");

    [Fact]
    public void Intro_SpellsTheProductName()
    {
        StubList(BrowserShortcut());

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.Markup.Should().Contain("These are the shortcuts AHKFlowApp warns you about");
    }

    [Fact]
    public void Page_RendersOneRowPerUse()
    {
        StubList(BrowserShortcut());

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(2);
        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should()
            .OnlyContain(r => r.TextContent == "Ctrl+N");
        page.FindAll(".desktop-branch button.ignore-use").Should().HaveCount(2);
    }

    [Fact]
    public void BuiltInUse_OffersIgnore_AndCallsItWithThatUse()
    {
        StubList(BrowserShortcut());
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        Button(page, "ignore-use", "browser.new-window", "Chrome").Click();

        page.WaitForAssertion(() =>
            _api.Received(1).IgnoreAsync("browser.new-window", "Chrome", Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void IgnoredUse_OffersRestore_AndCallsIt()
    {
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse(ignored: true)));
        _api.RestoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.FindAll(".desktop-branch button.ignore-use").Should().BeEmpty();
        Button(page, "restore-use", "windows.file-explorer", "Windows").Click();

        // The assertion waits. In bUnit 2.7.2 the synchronous Click() discards the task its async
        // counterpart returns, and the event goes through the renderer's dispatcher, so the
        // handler can still be pending when Click() returns. On a loaded machine this read the
        // substitute first and reported "Actually received no matching calls" — once in 65
        // full-project runs. WaitForAssertion runs the assertion immediately and again after each
        // render, until it passes or the timeout expires.
        //
        // Every other click in this file that then reads a positive result waits the same way.
        // The negative ones do not — see the note above the delete-cancelled test.
        page.WaitForAssertion(() =>
            _api.Received(1).RestoreAsync("windows.file-explorer", "Windows", Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void OwnerUse_OffersDelete_AndCallsItWithTheRecordId()
    {
        var recordId = Guid.NewGuid();
        StubDeleteConfirmation(confirmed: true);
        StubList(Shortcut("owner.1", "F7", OwnerUse(recordId)));
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find(".desktop-branch button.delete-use").Click();

        page.WaitForAssertion(() =>
            _api.Received(1).DeleteAsync(recordId, Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void OwnerUse_DoesNotOfferIgnore_AndBuiltInDoesNotOfferDelete()
    {
        StubList(
            Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid())),
            Shortcut("windows.file-explorer", "e", BuiltInUse()));

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.FindAll(".desktop-branch button.ignore-use").Should().ContainSingle()
            .Which.GetAttribute("data-shortcut-id").Should().Be("windows.file-explorer");
        page.FindAll(".desktop-branch button.delete-use").Should().ContainSingle()
            .Which.GetAttribute("data-shortcut-id").Should().Be("owner.1");
    }

    [Fact]
    public void CombinationWithABuiltInAndAnOwnerUse_RendersBothActions()
    {
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse(), OwnerUse(Guid.NewGuid())));

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(2);
        page.FindAll(".desktop-branch button.ignore-use").Should().ContainSingle();
        page.FindAll(".desktop-branch button.delete-use").Should().ContainSingle();
    }

    [Fact]
    public void IgnoringOneUse_LeavesTheOtherUseActive()
    {
        StubList(BrowserShortcut());
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        // The reload after the mutation returns Chrome silenced and Edge untouched.
        _api.ListManagedAsync(Arg.Any<CancellationToken>()).Returns(
            ApiResult<ManagedKnownShortcutCatalogDto>.Ok(new ManagedKnownShortcutCatalogDto(
            [
                new("browser.new-window", "n", false, false, false, false,
                    [
                        new("Chrome", ShortcutProtection.Normal, ShortcutScope.Foreground, "open a new window",
                            ShortcutRecordOrigin.BuiltIn, null, true),
                        new("Edge", ShortcutProtection.Normal, ShortcutScope.Foreground, "open a new window",
                            ShortcutRecordOrigin.BuiltIn, null, false),
                    ],
                    null),
            ])));

        Button(page, "ignore-use", "browser.new-window", "Chrome").Click();

        page.WaitForAssertion(() =>
            Button(page, "restore-use", "browser.new-window", "Chrome").Should().NotBeNull());
        Button(page, "ignore-use", "browser.new-window", "Edge").Should().NotBeNull();
    }

    [Fact]
    public void AfterASuccessfulIgnore_TheListIsReloadedAndTheRowOffersRestore()
    {
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse()));
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse(ignored: true)));

        Button(page, "ignore-use", "windows.file-explorer", "Windows").Click();

        page.WaitForAssertion(() =>
        {
            _api.Received(2).ListManagedAsync(Arg.Any<CancellationToken>());
            page.FindAll(".desktop-branch button.restore-use").Should().ContainSingle();
        });
    }

    [Fact]
    public void Add_SavesThroughCreate_AndReloadsTheList()
    {
        StubList();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(new ManagedKnownShortcutCatalogDto([])));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        StubList(Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid())));
        OpenAddForm(page);
        page.Find("[data-test=\"known-shortcut-usedby-input\"]").Input("My notes tool");
        page.Find("[data-test=\"known-shortcut-does-input\"]").Input("open my notes");
        page.Find("button.commit-edit").Click();

        page.WaitForAssertion(() =>
        {
            _api.Received(1).CreateAsync(
                Arg.Is<CreateCustomKnownShortcutDto>(d => d.UsedBy == "My notes tool" && d.Does == "open my notes"),
                Arg.Any<CancellationToken>());
            page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().ContainSingle();
        });
    }

    [Fact]
    public void Add_WhenTheServerConflicts_ShowsTheMessageAndKeepsTheFormOpen()
    {
        StubList();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<ManagedKnownShortcutCatalogDto>.Failure(
                ApiResultStatus.Conflict,
                new ApiProblemDetails(null, "Conflict", 409, "You have already recorded this one.", null, null)));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        OpenAddForm(page);
        page.Find("button.commit-edit").Click();

        page.WaitForAssertion(() =>
        {
            page.Markup.Should().Contain("You have already recorded this one.");
            page.FindAll("button.commit-edit").Should().ContainSingle("the form stays open");
        });
    }

    // The id ties the error to its field, so a screen reader reads both. MudBlazor sets it only when the field gets an
    // ErrorId. The owner can change a field while the save runs, and the answer is then about the old value.
    [Fact]
    public async Task Add_WhenTheServerRejectsFields_ShowsEachErrorAtItsField_UntilTheFieldChanges()
    {
        StubList();
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> answer = new();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        var rejected = ApiResult<ManagedKnownShortcutCatalogDto>.Failure(
            ApiResultStatus.Validation,
            new ApiProblemDetails(null, "Validation failed", 400, null, null, new Dictionary<string, string[]>
            {
                ["Input.Key"] = ["Pick a key.", "That is not a key."],
                ["Input.UsedBy"] = ["Say what uses these keys."],
                ["Input.Does"] = ["Say what the keys do."],
                ["Input.Scope"] = ["Say where it applies."],
            }));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        OpenAddForm(page);
        page.Find("button.commit-edit").Click();
        page.Find("[data-test=\"known-shortcut-does-input\"]").Input("open my notes");
        await page.InvokeAsync(() => answer.SetResult(rejected));

        page.WaitForAssertion(() =>
        {
            ErrorAt("known-shortcut-key-picker").Should().Be("Pick a key.");
            ErrorAt("known-shortcut-usedby-input").Should().Be("Say what uses these keys.");
            ErrorAt("known-shortcut-does-input").Should().BeNull("the owner changed this field during the save");
            page.Find("div.mud-alert").TextContent.Should().Be("Say where it applies.", "no field of the panel shows this one");
        });

        page.Find("[data-test=\"known-shortcut-usedby-input\"]").Input("My notes tool");

        page.WaitForAssertion(() =>
        {
            ErrorAt("known-shortcut-usedby-input").Should().BeNull();
            ErrorAt("known-shortcut-key-picker").Should().Be("Pick a key.");
        });

        page.Find("button.cancel-edit").Click();
        OpenAddForm(page);

        ErrorAt("known-shortcut-key-picker").Should().BeNull("a new record starts without an error");

        // The owner leaves the two text fields without typing. MudBlazor checks a field when it loses the focus for
        // the first time, and that check must not clear the error of the API.
        page.Find("button.commit-edit").Click();
        page.WaitForAssertion(() => ErrorAt("known-shortcut-does-input").Should().Be("Say what the keys do."));

        await page.InvokeAsync(() => page.Find("[data-test=\"known-shortcut-usedby-input\"]").Blur());
        await page.InvokeAsync(() => page.Find("[data-test=\"known-shortcut-does-input\"]").Blur());

        ErrorAt("known-shortcut-usedby-input").Should().Be("Say what uses these keys.");
        ErrorAt("known-shortcut-does-input").Should().Be("Say what the keys do.");

        // A new Save takes the old errors away, also the ones that the fields got from that check. No field may stay
        // marked as wrong without a text, during the save or after a failure that is not about a field.
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> lost = new();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>()).Returns(lost.Task);
        page.Find("button.commit-edit").Click();

        page.WaitForAssertion(() => page.FindAll("[aria-invalid=\"true\"]").Should().BeEmpty("the save still runs"));

        await page.InvokeAsync(() =>
            lost.SetResult(ApiResult<ManagedKnownShortcutCatalogDto>.Failure(ApiResultStatus.NetworkError, null)));

        page.WaitForAssertion(() => page.FindAll("div.mud-alert").Should().ContainSingle());
        page.FindAll("[aria-invalid=\"true\"]").Should().BeEmpty();

        // The next answer brings the same errors back.
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>()).Returns(rejected);
        page.Find("button.commit-edit").Click();

        page.WaitForAssertion(() => ErrorAt("known-shortcut-usedby-input").Should().Be("Say what uses these keys."));
        ErrorAt("known-shortcut-does-input").Should().Be("Say what the keys do.");

        string? ErrorAt(string field)
        {
            IElement input = page.Find($"[data-test=\"{field}\"]");
            return input.GetAttribute("aria-invalid") == "true"
                ? page.Find($"#{input.GetAttribute("aria-describedby")}").TextContent
                : null;
        }
    }

    // The errors of a save are about the values that the API judged. When the owner changed each of them during the
    // save, no error shows at a field. Without a message the panel then stays open as if Save did nothing.
    [Fact]
    public async Task Add_WhenEveryRejectedFieldChangedDuringTheSave_SaysThatNothingWasSaved()
    {
        StubList();
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> answer = new();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        var rejected = ApiResult<ManagedKnownShortcutCatalogDto>.Failure(
            ApiResultStatus.Validation,
            new ApiProblemDetails(null, "Validation failed", 400, null, null, new Dictionary<string, string[]>
            {
                ["Input.Does"] = ["Say what the keys do."],
            }));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        OpenAddForm(page);
        page.Find("button.commit-edit").Click();
        page.Find("[data-test=\"known-shortcut-does-input\"]").Input("open my notes");
        await page.InvokeAsync(() => answer.SetResult(rejected));

        page.WaitForAssertion(() =>
            page.Find("div.mud-alert").TextContent.Should().Be("The shortcut was not saved. Save it again."));
    }

    [Fact]
    public async Task FailedReload_ShowsOneErrorInPlaceOfTheList_AndTheNextReloadBringsItBack()
    {
        // 60 rows match the search, so there is a second page of 50.
        ManagedKnownShortcutDto[] shortcuts =
            [.. Enumerable.Range(1, 60).Select(i => Shortcut($"owner.{i}", $"F{i}", OwnerUse(Guid.NewGuid())))];
        StubList([BrowserShortcut(), .. shortcuts]);
        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find("[data-test=\"known-shortcut-search\"]").Input("notes");
        await page.InvokeAsync(() => Table().SetRowsPerPage(50));
        await page.InvokeAsync(() => Table().NavigateTo(Page.Next));
        page.WaitForAssertion(() => DesktopRows().Should().HaveCount(10, "the second page holds the last 10 of 60"));

        StubListFailure();
        page.Find("button.reload-known-shortcuts").Click();

        page.WaitForAssertion(() =>
        {
            page.FindAll("div.mud-alert").Should().ContainSingle("one error serves the table and the cards");
            page.FindAll(".desktop-branch, .mobile-branch").Should().BeEmpty();
        });

        StubList([BrowserShortcut(), .. shortcuts]);
        page.Find("button.reload-known-shortcuts").Click();

        page.WaitForAssertion(() =>
        {
            page.FindAll("div.mud-alert").Should().BeEmpty();
            page.Find("[data-test=\"known-shortcut-search\"]").GetAttribute("value").Should().Be("notes");
            Table().CurrentPage.Should().Be(0, "the table starts at its first page again");
            DesktopRows().Should().HaveCount(50, "the 50 rows per page stay");
            DesktopRows().Should().OnlyContain(row => row.GetAttribute("data-used-by") == "My notes tool");
        });

        IReadOnlyList<IElement> DesktopRows() => page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]");
        MudTable<KnownShortcutUseRow> Table() => page.FindComponent<MudTable<KnownShortcutUseRow>>().Instance;
    }

    [Fact]
    public async Task FailedReload_WhileTheAddPanelIsOpen_KeepsWhatTheOwnerTyped()
    {
        StubList(BrowserShortcut());
        IRenderedComponent<KnownShortcuts> page = RenderPage();
        OpenAddForm(page);
        await page.InvokeAsync(() => page.FindComponent<KeyPicker>().Instance.ValueChanged.InvokeAsync("F7"));
        page.Find("[data-test=\"ctrl-checkbox\"]").Change(true);
        page.Find("[data-test=\"known-shortcut-usedby-input\"]").Input("My notes tool");
        page.Find("[data-test=\"known-shortcut-does-input\"]").Input("open my notes");

        StubListFailure();
        page.Find("button.reload-known-shortcuts").Click();
        page.WaitForAssertion(() =>
        {
            page.FindAll("div.mud-alert").Should().ContainSingle();
            TheDraftIsStillThere();
        });

        StubList(BrowserShortcut());
        page.Find("button.reload-known-shortcuts").Click();
        page.WaitForAssertion(() =>
        {
            page.FindAll("div.mud-alert").Should().BeEmpty();
            TheDraftIsStillThere();
        });

        void TheDraftIsStillThere()
        {
            page.FindComponent<KeyPicker>().Instance.Value.Should().Be("F7");
            page.FindAll("[data-test$=\"-checkbox\"]").Select(box => box.HasAttribute("checked"))
                .Should().Equal([true, false, false, false], "only Ctrl is on");
            page.Find("[data-test=\"known-shortcut-usedby-input\"]").GetAttribute("value").Should().Be("My notes tool");
            page.Find("[data-test=\"known-shortcut-does-input\"]").GetAttribute("value").Should().Be("open my notes");
        }
    }

    [Theory]
    [InlineData("", "No known shortcuts.")]
    [InlineData("   ", "No known shortcuts.")]
    [InlineData("nothing has this text", "No known shortcuts match your search.")]
    public void AnEmptyList_SaysWhy_InBothBranches(string search, string expected)
    {
        StubList();

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find("[data-test=\"known-shortcut-search\"]").Input(search);

        page.WaitForAssertion(() =>
        {
            page.Find(".desktop-branch .empty-list").TextContent.Trim().Should().Be(expected);
            page.Find(".mobile-branch .empty-list").TextContent.Trim().Should().Be(expected);
        });
    }

    [Theory]
    [InlineData("Ctrl+N")]
    [InlineData("Ctrl + N")]
    [InlineData("ctrl n")]
    public void Search_MatchesACombinationHoweverItIsSpaced(string term)
    {
        StubList(BrowserShortcut(), Shortcut("windows.file-explorer", "e", BuiltInUse()));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find("[data-test=\"known-shortcut-search\"]").Input(term);

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should()
            .HaveCount(2, "Ctrl+N carries a Chrome use and an Edge use");
    }

    [Fact]
    public void Search_OnTheOtherFields_KeepsSpacesMeaningful()
    {
        StubList(BrowserShortcut());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find("[data-test=\"known-shortcut-search\"]").Input("new window");

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(2);
    }

    [Fact]
    public void TheBellIconShowsTheState_NotTheAction()
    {
        // A ringing bell beside the word "Silenced" read as a contradiction. The icon agrees with
        // the chip now, and the tooltip says what the click does.
        StubList(
            Shortcut("windows.file-explorer", "e", BuiltInUse()),
            Shortcut("windows.lock", "l", BuiltInUse(ignored: true)));

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.Find(".desktop-branch button.ignore-use").InnerHtml
            .Should().Contain(IconPath(Icons.Material.Outlined.NotificationsActive));
        page.Find(".desktop-branch button.restore-use").InnerHtml
            .Should().Contain(IconPath(Icons.Material.Outlined.NotificationsOff));
    }

    // MudBlazor icons are whole SVG strings. Only the path data survives rendering unchanged, so
    // that is what the assertion compares — and it comes from the constant, never retyped. It takes
    // the last path. The first one is the empty background, which is the same for both bells.
    private static string IconPath(string icon)
    {
        int start = icon.LastIndexOf(" d=\"", StringComparison.Ordinal) + 4;
        int end = icon.IndexOf('"', start);
        return icon[start..end];
    }

    // This test and AFailedMutation_DoesNotInvalidateTheDialogCache read a negative after a click.
    // A negative assertion passes on its first try, so WaitForAssertion cannot protect it: the
    // first try is exactly the moment a queued click handler has not run yet.
    //
    // So both await the click instead. bUnit's ClickAsync returns "a task that completes when the
    // event handler is done", where the synchronous Click() discards that task. Awaiting it is the
    // signal: the whole handler has finished, so anything it was going to call, it has called.
    // That is stronger than waiting for a rendered state, because the cancelled-delete path
    // renders nothing at all.
    [Fact]
    public async Task Delete_WhenTheConfirmationIsCancelled_RemovesNothing()
    {
        StubDeleteConfirmation(confirmed: false);
        StubList(Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid())));
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        // Awaited: when this returns, DeleteAsync on the page has run past the dialog and returned.
        await page.Find(".desktop-branch button.delete-use").ClickAsync(new MouseEventArgs());

        // Discarded on purpose. A DidNotReceive check on an async method returns a null task, so
        // the test method being async would otherwise turn CS4014 into a build error.
        _ = _api.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().ContainSingle();
    }

    [Fact]
    public void Delete_WhenConfirmed_RemovesTheRecord()
    {
        var recordId = Guid.NewGuid();
        StubDeleteConfirmation(confirmed: true);
        StubList(Shortcut("owner.1", "F7", OwnerUse(recordId)));
        _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find(".desktop-branch button.delete-use").Click();

        page.WaitForAssertion(() =>
            _api.Received(1).DeleteAsync(recordId, Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void WhileAMutationIsInFlight_TheRowActionsAreDisabled()
    {
        // Two clicks on one row used to send two requests, and their two reloads then raced.
        TaskCompletionSource<ApiResult> pending = new();
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse()));
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(pending.Task);

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find(".desktop-branch button.ignore-use").Click();

        page.WaitForAssertion(() =>
        {
            page.Find(".desktop-branch button.ignore-use").HasAttribute("disabled").Should().BeTrue();
            page.Find("button.reload-known-shortcuts").HasAttribute("disabled").Should().BeTrue();
        });

        pending.SetResult(ApiResult.Ok());
        page.WaitForAssertion(() =>
            page.Find("button.reload-known-shortcuts").HasAttribute("disabled").Should().BeFalse());
    }

    [Fact]
    public void WhileAReadIsInFlight_ReloadIsDisabled_AndTheListDoesNotLookEmpty()
    {
        // A second read cannot start while the first is out.
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> pending = new();
        _api.ListManagedAsync(Arg.Any<CancellationToken>()).Returns(pending.Task);

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.Find("button.reload-known-shortcuts").HasAttribute("disabled").Should().BeTrue();
        page.FindAll(".empty-list").Should().BeEmpty();

        pending.SetResult(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(
            new ManagedKnownShortcutCatalogDto([BrowserShortcut()])));

        page.WaitForAssertion(() =>
            page.Find("button.reload-known-shortcuts").HasAttribute("disabled").Should().BeFalse());
    }

    [Fact]
    public void AMutationLostToTheNetwork_ReconcilesWithTheServer()
    {
        // No response came back, so the write may or may not have landed. The page and the dialog
        // cache both have to be re-read, or a silenced use keeps warning until a hard reload.
        StubList(Shortcut("windows.file-explorer", "e", BuiltInUse()));
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Failure(ApiResultStatus.NetworkError, null));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find(".desktop-branch button.ignore-use").Click();

        page.WaitForAssertion(() => _catalog.Received(1).Invalidate());
        _api.Received(2).ListManagedAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("ignore")]
    [InlineData("restore")]
    [InlineData("delete")]
    [InlineData("create")]
    public async Task EverySuccessfulMutation_InvalidatesTheDialogCache(string mutation)
    {
        ArrangeMutation(mutation, succeeds: true);

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        await PerformMutationAsync(page, mutation);

        // It awaits because it shares the helper with the theory below. The wait stays as backlog
        // 068 left it: a positive assertion loses nothing by also retrying.
        page.WaitForAssertion(() => _catalog.Received(1).Invalidate());
    }

    [Theory]
    [InlineData("ignore")]
    [InlineData("restore")]
    [InlineData("delete")]
    [InlineData("create")]
    public async Task AFailedMutation_DoesNotInvalidateTheDialogCache(string mutation)
    {
        // A failure the server answered — 500 here — changed nothing the page is showing, so
        // throwing the cache away costs a refetch for no reason and hides the failure behind a
        // slow dialog. A lost response is the other case, and
        // AMutationLostToTheNetwork_ReconcilesWithTheServer covers it.
        ArrangeMutation(mutation, succeeds: false);

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        // Awaited, for the reason above Delete_WhenTheConfirmationIsCancelled_RemovesNothing. When
        // this returns, RunMutationAsync has finished, so it has already passed the one line that
        // would have called Invalidate.
        await PerformMutationAsync(page, mutation);

        _catalog.DidNotReceive().Invalidate();
    }

    private void ArrangeMutation(string mutation, bool succeeds)
    {
        ApiResult result = succeeds ? ApiResult.Ok() : ApiResult.Failure(ApiResultStatus.ServerError, null);

        // Delete asks first. Both theories drive the confirmed path.
        StubDeleteConfirmation(confirmed: true);

        switch (mutation)
        {
            case "ignore":
                StubList(Shortcut("windows.file-explorer", "e", BuiltInUse()));
                _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(result);
                break;
            case "restore":
                StubList(Shortcut("windows.file-explorer", "e", BuiltInUse(ignored: true)));
                _api.RestoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                    .Returns(result);
                break;
            case "delete":
                StubList(Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid())));
                _api.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(result);
                break;
            default:
                StubList();
                _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>())
                    .Returns(succeeds
                        ? ApiResult<ManagedKnownShortcutCatalogDto>.Ok(new ManagedKnownShortcutCatalogDto([]))
                        : ApiResult<ManagedKnownShortcutCatalogDto>.Failure(ApiResultStatus.ServerError, null));
                break;
        }
    }

    // Returns a task that completes when the page has finished handling the click. Both theories
    // await it. OpenAddForm keeps its own wait: StartAdd is a plain synchronous handler, so the
    // form appearing is already proof that the click was handled.
    private static Task PerformMutationAsync(IRenderedComponent<KnownShortcuts> page, string mutation)
    {
        switch (mutation)
        {
            case "ignore":
                return page.Find(".desktop-branch button.ignore-use").ClickAsync(new MouseEventArgs());
            case "restore":
                return page.Find(".desktop-branch button.restore-use").ClickAsync(new MouseEventArgs());
            case "delete":
                return page.Find(".desktop-branch button.delete-use").ClickAsync(new MouseEventArgs());
            default:
                OpenAddForm(page);
                return page.Find("button.commit-edit").ClickAsync(new MouseEventArgs());
        }
    }

    [Fact]
    public void ThePage_RendersBothBranches()
    {
        StubList(BrowserShortcut());

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(2);
        page.FindAll(".mobile-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(2);
    }

    [Fact]
    public void OneSearchTerm_FiltersBothBranches()
    {
        StubList(BrowserShortcut(), Shortcut("windows.file-explorer", "e", BuiltInUse()));

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        page.Find("[data-test=\"known-shortcut-search\"]").Input("File Explorer");

        page.FindAll(".desktop-branch [data-test=\"known-shortcut-row\"]").Should().ContainSingle();
        page.FindAll(".mobile-branch [data-test=\"known-shortcut-row\"]").Should().ContainSingle();
    }

    [Fact]
    public void TheMobileBranch_ActsOnTheUseItNames()
    {
        StubList(BrowserShortcut());
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult.Ok());

        IRenderedComponent<KnownShortcuts> page = RenderPage();
        Button(page, "ignore-use", "browser.new-window", "Edge", ".mobile-branch").Click();

        page.WaitForAssertion(() =>
            _api.Received(1).IgnoreAsync("browser.new-window", "Edge", Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void TheMobileBranch_PagesTwentyRowsAtATime()
    {
        // The catalog runs past a hundred rows. An unpaged card list would render every one.
        StubList([.. Enumerable.Range(0, 25).Select(i =>
            Shortcut($"built-in.{i}", "e", BuiltInUse(usedBy: $"Program {i:00}")))]);

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        page.FindAll(".mobile-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(20);
    }

    [Fact]
    public async Task ANewSearchTerm_ReturnsTheMobileBranchToPageOne()
    {
        // Searching from page 2 used to leave the page number alone, so a term matching three rows
        // showed an empty page 2. Starting this test on page 1 would pass without the reset.
        StubList([.. Enumerable.Range(0, 25).Select(i =>
            Shortcut($"built-in.{i}", "e", BuiltInUse(usedBy: $"Program {i:00}")))]);

        IRenderedComponent<KnownShortcuts> page = RenderPage();

        // Page 2 holds the last five rows, Program 20 to Program 24. The page button is found by
        // its own number rather than an aria-label, so the test does not depend on wording
        // MudPagination could change between versions.
        await page.InvokeAsync(() => page.FindAll(".mobile-branch .mud-pagination button")
            .Single(b => b.TextContent.Trim() == "2")
            .Click());

        // Both assertions wait. MudPagination handles the click asynchronously, so the render it
        // causes can still be queued when Click returns. The typed term then lands behind that
        // render. On a loaded CI runner this test read the page-2 rows back and failed, while it
        // passed every time on a quiet machine. WaitForAssertion runs the assertion immediately and
        // again after each render, until it passes or the timeout expires.
        page.WaitForAssertion(() =>
            page.FindAll(".mobile-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(5));

        page.Find("[data-test=\"known-shortcut-search\"]").Input("Program 0");

        // Program 00 to Program 09 match, and all ten fit on page 1. Still on page 2, this would
        // find nothing.
        page.WaitForAssertion(() =>
            page.FindAll(".mobile-branch [data-test=\"known-shortcut-row\"]").Should().HaveCount(10));
    }

    [Theory]
    [InlineData("ignore", ".desktop-branch button.restore-use")]
    [InlineData("create", ".desktop-branch button.delete-use")]
    public async Task AReloadFromBeforeAChange_DoesNotUndoTheChangeOnScreen(string mutation, string buttonAfterTheChange)
    {
        ArrangeMutation(mutation, succeeds: true);
        IRenderedComponent<KnownShortcuts> page = RenderPage();
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> reload = new();
        _api.ListManagedAsync(Arg.Any<CancellationToken>()).Returns(reload.Task);
        Task olderReload = page.Find("button.reload-known-shortcuts").ClickAsync(new MouseEventArgs());

        ManagedKnownShortcutDto changed = mutation == "ignore"
            ? Shortcut("windows.file-explorer", "e", BuiltInUse(ignored: true))
            : Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid()));
        StubList(changed);
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(new ManagedKnownShortcutCatalogDto([changed])));
        await PerformMutationAsync(page, mutation);
        page.FindAll(buttonAfterTheChange).Should().ContainSingle();

        await page.InvokeAsync(() => reload.SetResult(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(
            new ManagedKnownShortcutCatalogDto([Shortcut("windows.file-explorer", "e", BuiltInUse())]))));
        await olderReload;

        page.FindAll(buttonAfterTheChange).Should().ContainSingle();
        page.Find("button.reload-known-shortcuts").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public async Task AWarningSilencedDuringASave_StaysSilencedOnScreen()
    {
        ManagedKnownShortcutDto before = Shortcut("windows.file-explorer", "e", BuiltInUse());
        ManagedKnownShortcutDto silenced = Shortcut("windows.file-explorer", "e", BuiltInUse(ignored: true));
        ManagedKnownShortcutDto saved = Shortcut("owner.1", "F7", OwnerUse(Guid.NewGuid()));
        StubList(before);
        _api.IgnoreAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(ApiResult.Ok());
        TaskCompletionSource<ApiResult<ManagedKnownShortcutCatalogDto>> save = new();
        _api.CreateAsync(Arg.Any<CreateCustomKnownShortcutDto>(), Arg.Any<CancellationToken>()).Returns(save.Task);
        IRenderedComponent<KnownShortcuts> page = RenderPage();
        OpenAddForm(page);
        Task olderSave = page.Find("button.commit-edit").ClickAsync(new MouseEventArgs());

        StubList(silenced, saved);
        await page.Find(".desktop-branch button.ignore-use").ClickAsync(new MouseEventArgs());
        page.FindAll(".desktop-branch button.restore-use").Should().ContainSingle();

        // The server made this list before the warning was silenced.
        await page.InvokeAsync(() => save.SetResult(ApiResult<ManagedKnownShortcutCatalogDto>.Ok(
            new ManagedKnownShortcutCatalogDto([before, saved]))));
        await olderSave;

        page.FindAll(".desktop-branch button.restore-use").Should().ContainSingle();
        page.FindAll(".desktop-branch button.delete-use").Should().ContainSingle();
    }
}
