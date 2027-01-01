using AHKFlowApp.UI.Blazor.Components.Hotkeys;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Helpers;
using AHKFlowApp.UI.Blazor.Services;
using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Hotkeys;

public sealed class HotkeyHistoryDialogTests : BunitContext, IAsyncLifetime
{
    private readonly IHotkeysApiClient _api = Substitute.For<IHotkeysApiClient>();
    private readonly ISnackbar _snackbar = Substitute.For<ISnackbar>();
    private readonly Guid _id = Guid.NewGuid();

    public HotkeyHistoryDialogTests()
    {
        Services.AddSingleton(_api);
        Services.AddMudServices();

        // Registered after AddMudServices so this substitute wins, which is what lets a test read
        // back the message the dialog showed.
        Services.AddSingleton(_snackbar);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private async Task<IRenderedComponent<MudDialogProvider>> OpenDialogAsync()
    {
        Render<MudPopoverProvider>();
        IRenderedComponent<MudDialogProvider> provider = Render<MudDialogProvider>();

        await provider.InvokeAsync(async () =>
        {
            IDialogService dialogService = Services.GetRequiredService<IDialogService>();
            await dialogService.ShowAsync<HotkeyHistoryDialog>(
                "History",
                new DialogParameters
                {
                    [nameof(HotkeyHistoryDialog.HotkeyId)] = _id,
                    [nameof(HotkeyHistoryDialog.Description)] = "Open Notepad",
                });
        });

        return provider;
    }

    [Fact]
    public async Task Dialog_RendersVersionsFromApi()
    {
        _api.GetHistoryAsync(_id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HistoryEntryDto[]>.Ok(
                [Entry(3, HistoryChangeType.Restore), Entry(2, HistoryChangeType.Delete), Entry(1, HistoryChangeType.Edit)]));
        StubVersion(3, Version(3, "Newest"));

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();

        provider.WaitForAssertion(() => Versions(provider).Should().Equal(
            ("v3 Restore", "true"), ("v2 Delete", "false"), ("v1 Edit", "false")));
        provider.FindComponents<MudButton>().Where(button => button.Instance.Class == "history-version")
            .Select(button => (button.Instance.StartIcon, button.Instance.IconColor)).Should().Equal(
                (Icons.Material.Outlined.Restore, Color.Primary),
                (Icons.Material.Outlined.Delete, Color.Tertiary),
                (Icons.Material.Outlined.Edit, Color.Secondary));
    }

    [Fact]
    public async Task Dialog_SlowVersion_KeepsTheOldDetailsAndNeverReplacesALaterChoice()
    {
        TaskCompletionSource<ApiResult<HotkeyHistoryVersionDto>> slow = new();
        _api.GetHistoryAsync(_id, Arg.Any<CancellationToken>()).Returns(ApiResult<HistoryEntryDto[]>.Ok(
            [Entry(3, HistoryChangeType.Edit), Entry(2, HistoryChangeType.Edit), Entry(1, HistoryChangeType.Edit)]));
        StubVersion(3, Version(3, "Newest"));
        _api.GetHistoryVersionAsync(_id, 2, Arg.Any<CancellationToken>()).Returns(slow.Task);
        StubVersion(1, Version(1, "Oldest"));
        _api.RevertAsync(_id, Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(ApiResult<HotkeyDto>.Failure(ApiResultStatus.NotFound, null));
        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Find(".history-details").TextContent.Should().Contain("Newest"));

        await ChooseAsync(provider, 2);
        Versions(provider)[1].Should().Be(("v2 Edit", "true"));
        provider.Find(".history-details").TextContent.Should().Contain("Newest");
        provider.Find("button.revert-version").HasAttribute("disabled").Should().BeTrue();

        await ChooseAsync(provider, 1);
        await provider.InvokeAsync(() => slow.SetResult(Version(2, "Slow")));
        Versions(provider).Should().Equal(("v3 Edit", "false"), ("v2 Edit", "false"), ("v1 Edit", "true"));
        provider.Find(".history-details").TextContent.Should().Contain("Oldest");
        provider.Find("button.revert-version").HasAttribute("disabled").Should().BeFalse();

        await provider.InvokeAsync(() => provider.Find("button.revert-version").Click());
        await _api.Received(1).RevertAsync(_id, 1, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(ApiResultStatus.NotFound, 1)]
    [InlineData(ApiResultStatus.SessionExpired, 0)]
    public async Task Dialog_VersionFailsToLoad_HasNoRevert_AndAnotherClickTriesAgain(ApiResultStatus status, int errors)
    {
        _api.GetHistoryAsync(_id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HistoryEntryDto[]>.Ok([Entry(2, HistoryChangeType.Edit), Entry(1, HistoryChangeType.Edit)]));
        StubVersion(2, Version(2, "Newest"));
        StubVersion(1, ApiResult<HotkeyHistoryVersionDto>.Failure(status, null));
        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Find(".history-details").TextContent.Should().Contain("Newest"));

        await ChooseAsync(provider, 1);
        Versions(provider).Should().Equal(("v2 Edit", "false"), ("v1 Edit", "true"));
        provider.Find(".history-details").TextContent.Should().NotContain("Newest");
        provider.FindAll(".history-details .mud-progress-circular").Should().BeEmpty();
        provider.FindAll(".history-details .mud-alert").Should().HaveCount(errors);
        provider.FindAll("button.revert-version").Should().BeEmpty();

        // Another version loads slowly. The error of the first one must not stand beside it.
        TaskCompletionSource<ApiResult<HotkeyHistoryVersionDto>> slow = new();
        _api.GetHistoryVersionAsync(_id, 2, Arg.Any<CancellationToken>()).Returns(slow.Task);
        await ChooseAsync(provider, 2);
        provider.FindAll(".history-details .mud-alert").Should().BeEmpty();
        provider.FindAll(".history-details .mud-progress-circular").Should().ContainSingle();
        await provider.InvokeAsync(() => slow.SetResult(Version(2, "Newest")));

        StubVersion(1, Version(1, "Back again"));
        await ChooseAsync(provider, 1);
        provider.Find(".history-details").TextContent.Should().Contain("Back again");
        provider.FindAll(".history-details .mud-alert").Should().BeEmpty();
        provider.Find("button.revert-version").HasAttribute("disabled").Should().BeFalse();
    }

    private static HistoryEntryDto Entry(int version, HistoryChangeType change) => new(version, change, DateTimeOffset.UtcNow);

    private static ApiResult<HotkeyHistoryVersionDto> Version(int version, string description) => ApiResult<HotkeyHistoryVersionDto>.Ok(
        new(version, HistoryChangeType.Edit, DateTimeOffset.UtcNow, RunSnapshot() with { Description = description }));

    private void StubVersion(int version, ApiResult<HotkeyHistoryVersionDto> answer) =>
        _api.GetHistoryVersionAsync(_id, version, Arg.Any<CancellationToken>()).Returns(answer);

    private static Task ChooseAsync(IRenderedComponent<MudDialogProvider> provider, int version) =>
        provider.InvokeAsync(() => provider.FindAll("button.history-version").Single(button => button.TextContent.Contains($"v{version}")).Click());

    private static (string Text, string? Pressed)[] Versions(IRenderedComponent<MudDialogProvider> provider) =>
        [.. provider.FindAll("button.history-version").Select(button => (string.Join(' ', button.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries)), button.GetAttribute("aria-pressed")))];

    [Fact]
    public async Task Dialog_NoHistory_ShowsEmptyMessage()
    {
        _api.GetHistoryAsync(_id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HistoryEntryDto[]>.Ok([]));

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();

        provider.WaitForAssertion(() => provider.Markup.Should().Contain("No history yet"));
    }

    private static HotkeySnapshot RunSnapshot() =>
        new(
            "Open Notepad",
            "F9",
            true,
            false,
            false,
            false,
            HotkeyActionKind.Run,
            null,
            null,
            "notepad.exe",
            RunTargetKind.Application,
            null,
            null,
            null,
            true,
            [],
            [],
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow);

    private void StubOneVersion(HotkeySnapshot snapshot)
    {
        _api.GetHistoryAsync(_id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HistoryEntryDto[]>.Ok([new(1, HistoryChangeType.Edit, DateTimeOffset.UtcNow)]));
        _api.GetHistoryVersionAsync(_id, 1, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyHistoryVersionDto>.Ok(
                new HotkeyHistoryVersionDto(1, HistoryChangeType.Edit, DateTimeOffset.UtcNow, snapshot)));
    }

    [Fact]
    public async Task Dialog_TypedSnapshot_ShowsKindLabelAndSummary()
    {
        StubOneVersion(RunSnapshot() with
        {
            AppliesToAllProfiles = false,
            ProfileIds = [Guid.NewGuid()],
            CategoryIds = [Guid.NewGuid(), Guid.NewGuid()],
        });

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("v1"));

        await provider.InvokeAsync(() => provider.Find("button.history-version").Click());

        provider.WaitForAssertion(() => provider.Markup.Should().Contain("Run"));
        provider.Markup.Should().Contain("notepad.exe");
        // Backlog 169: the summary read "1 profile(s) · 2 category(s)".
        provider.Markup.Should().Contain("1 profile · 2 categories");
        // Backlog 247: the key is in the code font, as in the grid.
        provider.Find(".ahk-code").TextContent.Should().Be(HotkeyActionDisplay.ComboLabel(RunSnapshot()));
        provider.Markup.Should().NotContain("(s)");
    }

    [Fact]
    public async Task Dialog_LegacySnapshot_FallsBackToActionAndParameters()
    {
        // Old history JSON predates the typed action fields: it only carries the Action /
        // Parameters pair, and its ActionKind deserializes to the record's default — Raw — which
        // is exactly the wire shape the backend replays (no legacy conversion on read). The
        // dialog must not present such a row as a Raw script.
        StubOneVersion(RunSnapshot() with
        {
            ActionKind = HotkeyActionKind.Raw,
            RunTarget = null,
            RunTargetKind = null,
            Action = HotkeyAction.Run,
            Parameters = "legacy.exe",
        });

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("v1"));

        await provider.InvokeAsync(() => provider.Find("button.history-version").Click());

        provider.WaitForAssertion(() => provider.Markup.Should().Contain("Legacy"));
        provider.Markup.Should().Contain("Run legacy.exe");
        provider.Markup.Should().NotContain(HotkeyActionDisplay.Label(HotkeyActionKind.Raw));
    }

    [Fact]
    public async Task Dialog_SelectVersionAndRevert_CallsRevertApi()
    {
        StubOneVersion(RunSnapshot());
        _api.RevertAsync(_id, 1, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Ok(
                new HotkeyDto(
                    _id,
                    [],
                    true,
                    "Open Notepad",
                    "F9",
                    true,
                    false,
                    false,
                    false,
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

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("v1"));

        await provider.InvokeAsync(() => provider.Find("button.history-version").Click());
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("F9"));
        provider.Find("button.revert-version").HasAttribute("disabled").Should().BeFalse(provider.Markup);

        await provider.InvokeAsync(() => provider.Find("button.revert-version").Click());
        provider.WaitForAssertion(() =>
            _api.Received(1).RevertAsync(_id, 1, Arg.Any<CancellationToken>()));
    }

    [Fact]
    public async Task Dialog_RevertRefusedByCurrentRules_ShowsTheRuleMessageAndStaysOpen()
    {
        // A Revert whose stored Snapshot fails a current rule returns 400 with the rule's own
        // message (backlog 162). The Owner has to read that message and pick another version, so
        // the dialog must stay open behind it.
        StubOneVersion(RunSnapshot());
        _api.RevertAsync(_id, 1, Arg.Any<CancellationToken>())
            .Returns(ApiResult<HotkeyDto>.Failure(
                ApiResultStatus.Validation,
                new ApiProblemDetails(
                    Type: null, Title: "One or more validation errors occurred.",
                    Status: 400, Detail: null, Instance: null,
                    Errors: new Dictionary<string, string[]>
                    {
                        ["Key"] = ["Key must be a known key name."],
                    })));

        IRenderedComponent<MudDialogProvider> provider = await OpenDialogAsync();
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("v1"));

        await provider.InvokeAsync(() => provider.Find("button.history-version").Click());
        provider.WaitForAssertion(() => provider.Markup.Should().Contain("notepad.exe"));

        await provider.InvokeAsync(() => provider.Find("button.revert-version").Click());

        provider.WaitForAssertion(() => _snackbar.Received(1).Add(
            "Key must be a known key name.",
            Severity.Error,
            Arg.Any<Action<SnackbarOptions>>(),
            Arg.Any<string>()));

        // Still open: a refused Revert leaves the version list where it was, so the Owner can
        // choose a different version without reopening the dialog.
        provider.FindAll("button.revert-version").Should().NotBeEmpty(
            "a refused Revert must not close the dialog");
    }
}
