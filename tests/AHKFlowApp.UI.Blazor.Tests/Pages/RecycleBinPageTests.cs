using System.Security.Claims;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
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

public sealed class RecycleBinPageTests : BunitContext, IAsyncLifetime
{
    private readonly IHotstringsApiClient _hotstrings = Substitute.For<IHotstringsApiClient>();
    private readonly IHotkeysApiClient _hotkeys = Substitute.For<IHotkeysApiClient>();
    private readonly ISnackbar _snackbar = Substitute.For<ISnackbar>();

    private static readonly Task<AuthenticationState> AuthenticatedState =
        Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "testuser")], "test"))));

    public RecycleBinPageTests()
    {
        Services.AddSingleton(_hotstrings);
        Services.AddSingleton(_hotkeys);
        Services.AddPageSignIn();
        Services.AddMudServices();
        // Registered after AddMudServices so this substitute wins over MudBlazor's own snackbar.
        Services.AddSingleton(_snackbar);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<RecycleBin> RenderPage()
    {
        Render<MudPopoverProvider>();
        Render<MudDialogProvider>();
        return Render<RecycleBin>(p => p.AddCascadingValue(AuthenticatedState));
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private void StubDeleted(DeletedHotstringDto[] hotstrings, DeletedHotkeyDto[] hotkeys)
    {
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotstringDto[]>.Ok(hotstrings));
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotkeyDto[]>.Ok(hotkeys));
    }

    [Fact]
    public void Page_OnLoad_ShowsDeletedItemsFromBothApis()
    {
        DeletedHotstringDto hotstring = new(Guid.NewGuid(), "btw", "by the way", null, DateTimeOffset.UtcNow);
        DeletedHotkeyDto hotkey = new(Guid.NewGuid(), "Open Notepad", "N", true, true, false, false, DateTimeOffset.UtcNow.AddMinutes(-1));
        StubDeleted([hotstring], [hotkey]);

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("btw"));

        cut.Markup.Should().Contain("Open Notepad");
        cut.Markup.Should().Contain("Hotstring");
        cut.Markup.Should().Contain("Hotkey");

        // First column says whether the row is a Hotstring or a Hotkey. CONTEXT.md calls that
        // an Item; "Type" is on its Avoid list and clashed with a Hotstring's Kind.
        cut.Find("th").TextContent.Trim().Should().Be("Item");
        cut.Find(".page-count").TextContent.Trim().Should().Be("2 total");
    }

    // F18: a deleted Macro showed its raw {{cursor}} token. A Date & time showed an empty cell,
    // and a Raw showed its whole definition. The grid shows each Kind its own way.
    [Fact]
    public void Page_HotstringKinds_ShowDetailsTheWayTheGridDoes()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        StubDeleted(
        [
            new(Guid.NewGuid(), "greet", "Dear{{key:Enter}}{{cursor}}Alex", null, now, HotstringKind.Macro),
            new(Guid.NewGuid(), "now", "", null, now.AddMinutes(-1), HotstringKind.DateTime,
                "yyyy-MM-dd", 1, DateOffsetUnit.Days),
            new(Guid.NewGuid(), "~ver", ":*:~ver::\n{\nMsgBox A_AhkVersion\n}", null, now.AddMinutes(-2),
                HotstringKind.Raw),
            new(Guid.NewGuid(), "brb", "back {{cursor}}\nsoon", null, now.AddMinutes(-3)),
        ], []);

        IRenderedComponent<RecycleBin> cut = RenderPage();

        cut.WaitForAssertion(() =>
        {
            IElement macro = RowFor(cut, "greet");
            macro.TextContent.Should().NotContain("{{cursor}}").And.NotContain("{{key:Enter}}");
            macro.TextContent.Should().Contain("⌖ cursor");
            macro.QuerySelectorAll(".macro-token-chip").Length.Should().Be(2);

            RowFor(cut, "now").TextContent.Should().Contain("yyyy-MM-dd (+1 day)");

            IElement raw = RowFor(cut, "~ver");
            raw.QuerySelector(".script-summary")!.TextContent.Should().Be(":*:~ver::");
            raw.TextContent.Should().NotContain("MsgBox A_AhkVersion");

            // The grid keeps a Text replacement's line breaks with white-space: pre-wrap.
            IElement text = RowFor(cut, "brb");
            IElement? wrapped = text.QuerySelector("span[style*='pre-wrap']");
            wrapped.Should().NotBeNull("a multi-line Text replacement keeps its line breaks, as in the grid");
            wrapped!.TextContent.Should().Be("back {{cursor}}\nsoon");
            text.QuerySelectorAll(".macro-token-chip").Should().BeEmpty();
        });
    }

    private static IElement RowFor(IRenderedComponent<RecycleBin> cut, string name) =>
        cut.FindAll("tbody tr").Single(row => row.Children[1].TextContent.Trim() == name);

    [Fact]
    public void Page_OnEmptyBin_ShowsEmptyMessage()
    {
        StubDeleted([], []);

        IRenderedComponent<RecycleBin> cut = RenderPage();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No deleted items."));
    }

    [Fact]
    public void Page_OnLoad_StartsDeletedApiCallsInParallel()
    {
        TaskCompletionSource<ApiResult<DeletedHotstringDto[]>> hotstringsResult = new(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(_ => hotstringsResult.Task);
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotkeyDto[]>.Ok([]));

        IRenderedComponent<RecycleBin> cut = RenderPage();

        // The hotkeys call is the signal. It happens while the hotstrings call is still pending,
        // which a page that awaited the two in turn could never reach.
        cut.WaitForAssertion(() => _hotkeys.Received(1).ListDeletedAsync(Arg.Any<CancellationToken>()));

        hotstringsResult.SetResult(ApiResult<DeletedHotstringDto[]>.Ok([]));

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No deleted items."));
    }

    [Fact]
    public void Page_RestoreHotstring_CallsRestoreApiAndReloads()
    {
        DeletedHotstringDto deleted = new(Guid.NewGuid(), "brb", "be right back", null, DateTimeOffset.UtcNow);
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(
                ApiResult<DeletedHotstringDto[]>.Ok([deleted]),
                ApiResult<DeletedHotstringDto[]>.Ok([]));
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotkeyDto[]>.Ok([]));
        _hotstrings.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(
                new HotstringDto(deleted.Id, [], true, deleted.Trigger, deleted.Replacement, null, true, true, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, [])));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("brb"));

        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() =>
            _hotstrings.Received(1).RestoreAsync(deleted.Id, Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() =>
            _hotstrings.Received(2).ListDeletedAsync(Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_RestoreHotkey_CallsRestoreApiAndReloads()
    {
        DeletedHotkeyDto deleted = new(Guid.NewGuid(), "Open Terminal", "T", true, false, false, false, DateTimeOffset.UtcNow);
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(ApiResult<DeletedHotstringDto[]>.Ok([]));
        _hotkeys.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(
                ApiResult<DeletedHotkeyDto[]>.Ok([deleted]),
                ApiResult<DeletedHotkeyDto[]>.Ok([]));
        _hotkeys.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(
                new HotkeyDto(
                    deleted.Id,
                    [],
                    true,
                    deleted.Description,
                    deleted.Key,
                    deleted.Ctrl,
                    deleted.Alt,
                    deleted.Shift,
                    deleted.Win,
                    HotkeyActionKind.Run,
                    null,
                    null,
                    "notepad.exe",
                    RunTargetKind.Application,
                    null,
                    null,
                    null,
                    null,
                    null,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow,
                    [])));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Open Terminal"));

        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() =>
            _hotkeys.Received(1).RestoreAsync(deleted.Id, Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() =>
            _hotkeys.Received(2).ListDeletedAsync(Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Restore_WhenResponseCarriesWarnings_ShowsWarningSnackbarNamingTheRule()
    {
        DeletedHotstringDto deleted = new(
            Guid.NewGuid(), "bad1", "text", null, DateTimeOffset.UtcNow);
        StubDeleted([deleted], []);

        // A Restore that succeeded but came back applying to no profile.
        HotstringDto restored = new(
            Id: deleted.Id,
            ProfileIds: [],
            AppliesToAllProfiles: false,
            Trigger: "bad1",
            Replacement: "text",
            Description: null,
            IsEndingCharacterRequired: true,
            IsTriggerInsideWord: false,
            CreatedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            CategoryIds: [],
            BrokenRules: [new BrokenRuleDto("ContextValue", "Value under Window context must not contain double quotes.")]);
        _hotstrings.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(restored));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.restore-item"));
        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() => _snackbar.Received(1).Add(
            Arg.Is<string>(m => m.Contains("applies to no profile")
                             && m.Contains("Value under Window context must not contain double quotes.")),
            Severity.Warning,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));

        _snackbar.DidNotReceive().Add(
            "Hotstring restored.", Severity.Success,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>());
    }

    // The warning is the only place an Owner ever sees why the item came back inert: nothing
    // persisted records it, so a toast that dismisses itself after five seconds loses the one
    // copy. It stays up until they close it.
    [Fact]
    public void Restore_WhenResponseCarriesWarnings_KeepsTheWarningUpUntilDismissed()
    {
        DeletedHotstringDto deleted = new(
            Guid.NewGuid(), "bad2", "text", null, DateTimeOffset.UtcNow);
        StubDeleted([deleted], []);
        _hotstrings.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(RestoredWithWarnings(deleted.Id, "bad2")));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.restore-item"));
        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() => _snackbar.Received(1).Add(
            Arg.Any<string>(), Severity.Warning,
            Arg.Is<Action<SnackbarOptions>>(configure => RequiresInteraction(configure)),
            Arg.Any<string>()));
    }

    // Two failed rules in one message. Every rule message already ends in a period, so joining
    // them with "; " would read "...whitespace.; Value under Window context...".
    [Fact]
    public void Restore_WithTwoWarnings_JoinsThemWithoutAStraySemicolon()
    {
        DeletedHotstringDto deleted = new(
            Guid.NewGuid(), "bad3", "text", null, DateTimeOffset.UtcNow);
        StubDeleted([deleted], []);
        _hotstrings.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotstringDto>.Ok(RestoredWithWarnings(
                deleted.Id,
                "bad3",
                "Trigger must not have leading or trailing whitespace.",
                "Value under Window context must not contain double quotes.")));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.restore-item"));
        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() => _snackbar.Received(1).Add(
            Arg.Is<string>(m => m.Contains("whitespace. Value under Window context") && !m.Contains(".;")),
            Severity.Warning,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));
    }

    // The hotkey half of the same page code. Without this, returning null from
    // RestoreHotkeyAsync's warnings expression breaks nothing.
    [Fact]
    public void RestoreHotkey_WhenResponseCarriesWarnings_ShowsWarningSnackbarNamingTheRule()
    {
        DeletedHotkeyDto deleted = new(
            Guid.NewGuid(), "Open Notepad", "N", true, false, false, false, DateTimeOffset.UtcNow);
        StubDeleted([], [deleted]);

        HotkeyDto restored = new(
            deleted.Id,
            [],
            false,
            deleted.Description,
            "NotAKeyName",
            deleted.Ctrl,
            deleted.Alt,
            deleted.Shift,
            deleted.Win,
            HotkeyActionKind.Run,
            null,
            null,
            "notepad.exe",
            RunTargetKind.Application,
            null,
            null,
            null,
            null,
            null,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            [],
            [new BrokenRuleDto("Key", "Key must be a known key name (for example a, F5, Escape, Numpad0).")]);
        _hotkeys.RestoreAsync(deleted.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(restored));

        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.restore-item"));
        cut.Find("button.restore-item").Click();

        cut.WaitForAssertion(() => _snackbar.Received(1).Add(
            Arg.Is<string>(m => m.Contains("Hotkey restored, but it applies to no profile")
                             && m.Contains("Key must be a known key name")),
            Severity.Warning,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));

        _snackbar.DidNotReceive().Add(
            "Hotkey restored.", Severity.Success,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>());
    }

    private static HotstringDto RestoredWithWarnings(Guid id, string trigger, params string[] warnings) =>
        new(
            Id: id,
            ProfileIds: [],
            AppliesToAllProfiles: false,
            Trigger: trigger,
            Replacement: "text",
            Description: null,
            IsEndingCharacterRequired: true,
            IsTriggerInsideWord: false,
            CreatedAt: DateTimeOffset.UtcNow,
            UpdatedAt: DateTimeOffset.UtcNow,
            CategoryIds: [],
            BrokenRules: warnings.Length > 0
                ? [.. warnings.Select(w => new BrokenRuleDto("ContextValue", w))]
                : [new BrokenRuleDto("ContextValue", "Value under Window context must not contain double quotes.")]);

    // Runs the page's own options callback and reports what it set, so the assertion reads the
    // real configuration rather than trusting that a callback was passed at all.
    private static bool RequiresInteraction(Action<SnackbarOptions>? configure)
    {
        if (configure is null)
            return false;

        SnackbarOptions options = new(Severity.Warning, new SnackbarConfiguration());
        configure(options);
        return options.RequireInteraction == true;
    }

    [Fact]
    public async Task Restore_WhenOlderReloadsEndFirstAndLast_ShowsOnlyTheNewestReload()
    {
        DeletedHotstringDto[] rows =
            [.. new[] { "one", "two", "three" }.Select((name, index) =>
                new DeletedHotstringDto(Guid.NewGuid(), name, name, null, DateTimeOffset.UtcNow.AddMinutes(-index)))];
        StubDeleted(rows, []);
        Dictionary<Guid, TaskCompletionSource<ApiResult<HotstringDto>>> restores =
            rows.ToDictionary(row => row.Id, _ => new TaskCompletionSource<ApiResult<HotstringDto>>());
        _hotstrings.RestoreAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => restores[call.Arg<Guid>()].Task);
        IRenderedComponent<RecycleBin> cut = RenderPage();
        cut.WaitForAssertion(() => cut.FindAll("button.restore-item").Should().HaveCount(3));

        TaskCompletionSource<ApiResult<DeletedHotstringDto[]>>[] reloads = [new(), new(), new()];
        _hotstrings.ListDeletedAsync(Arg.Any<CancellationToken>())
            .Returns(reloads[0].Task, reloads[1].Task, reloads[2].Task);
        List<Task> clicks = [];
        for (int index = 0; index < rows.Length; index++)
        {
            int row = index;
            clicks.Add(cut.InvokeAsync(() => cut.FindAll("button.restore-item")[row].ClickAsync(new MouseEventArgs())));
        }

        // Each Restore that succeeds starts one reload, in this order.
        foreach (DeletedHotstringDto row in rows)
            await cut.InvokeAsync(() => restores[row.Id].SetResult(ApiResult<HotstringDto>.Ok(RestoredWithWarnings(row.Id, row.Trigger))));

        await cut.InvokeAsync(() => reloads[0].SetResult(ApiResult<DeletedHotstringDto[]>.Ok([rows[1], rows[2]])));
        await clicks[0];

        cut.FindAll(".mud-progress-circular").Should().ContainSingle();
        cut.Find(".page-count").TextContent.Trim().Should().Be("3 total");

        await cut.InvokeAsync(() => reloads[2].SetResult(ApiResult<DeletedHotstringDto[]>.Ok([])));
        await clicks[2];
        await cut.InvokeAsync(() => reloads[1].SetResult(ApiResult<DeletedHotstringDto[]>.Ok([rows[2]])));
        await clicks[1];

        cut.Markup.Should().Contain("No deleted items.");
        cut.Find(".page-count").TextContent.Trim().Should().Be("0 total");
    }
}
