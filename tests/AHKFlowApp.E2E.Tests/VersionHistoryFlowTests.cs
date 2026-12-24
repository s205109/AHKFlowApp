using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Constants;
using AHKFlowApp.Domain.Entities;
using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;
using HotkeyAction = AHKFlowApp.Application.Services.LegacyHotkeyDefinitionConverter.HotkeyAction;

namespace AHKFlowApp.E2E.Tests;

[Collection(E2ECollectionD.Name)]
public sealed class VersionHistoryFlowTests(StackFixtureD fixture) : IAsyncLifetime
{
    public Task InitializeAsync() =>
        fixture.ResetDataAsync();

    public Task DisposeAsync() =>
        Task.CompletedTask;

    [Fact]
    public async Task HotstringHistoryRecycleRestoreAndPurge_DrivesBrowserFlow()
    {
        // The create and the two edits go through the API: they only produce the versions. The
        // browser create and edit flows are covered by HotstringsCrudFlowTests.
        using HttpClient client = fixture.Api.CreateClient();
        Guid hotstringId = await CreateHotstringThroughApiAsync(client, "vh-hs", "original text");
        await UpdateHotstringReplacementThroughApiAsync(client, hotstringId, "vh-hs", "first edit");
        await UpdateHotstringReplacementThroughApiAsync(client, hotstringId, "vh-hs", "second edit");

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"second edit\")");

            await OpenHistoryAsync(page, "vh-hs");
            await page.WaitForSelectorAsync("button.history-version:has-text(\"v2\")");
            await page.WaitForSelectorAsync("button.history-version:has-text(\"v1\")");
            await page.ClickAsync("button.history-version:has-text(\"v1\")");
            await page.WaitForSelectorAsync("text=original text");
            await page.ClickAsync("button.revert-version");
            await page.WaitForSelectorAsync("text=Reverted");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"original text\")");

            await DeleteHotstringAsync(page, "vh-hs");
        }

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/recycle-bin");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"vh-hs\")");
            await page.Locator("tbody tr", new() { HasTextString = "vh-hs" })
                .Locator("button.restore-item")
                .ClickAsync();
            await page.WaitForSelectorAsync("text=Hotstring restored.");
        }

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"vh-hs\")");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"original text\")");

            await DeleteHotstringAsync(page, "vh-hs");
        }

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/recycle-bin");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"vh-hs\")");
            await page.Locator("tbody tr", new() { HasTextString = "vh-hs" })
                .Locator("button.purge-item")
                .ClickAsync();
            await page.WaitForSelectorAsync("[role=\"dialog\"]");
            await page.Locator("[role=\"dialog\"]")
                .GetByRole(AriaRole.Button, new() { Name = "Delete forever" })
                .ClickAsync();
            await page.WaitForSelectorAsync("text=Hotstring deleted forever.");
            await page.WaitForSelectorAsync("text=No deleted items.");
        }

        HttpResponseMessage historyResponse = await client.GetAsync($"/api/v1/hotstrings/{hotstringId}/history");
        Assert.Equal(HttpStatusCode.NotFound, historyResponse.StatusCode);
    }

    [Fact]
    public async Task HotkeyHistoryAndRecycleRestore_PreservesModifiersAndAction()
    {
        Guid hotkeyId = await SeedHotkeyAsync();

        // The first edit goes through the API: it only produces a version. The second edit stays
        // in the browser, because it is the only proof that a KeyPicker commits on blur.
        using HttpClient client = fixture.Api.CreateClient();
        await UpdateHotkeyThroughApiAsync(client, hotkeyId, "F10", "wt first");

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"wt first\")");

            await UpdateHotkeyAsync(page, "Open Terminal", "F11", "wt second");

            await OpenHistoryAsync(page, "Open Terminal");
            await page.WaitForSelectorAsync("button.history-version:has-text(\"v2\")");
            await page.WaitForSelectorAsync("button.history-version:has-text(\"v1\")");
            await page.ClickAsync("button.history-version:has-text(\"v1\")");
            await page.WaitForSelectorAsync("text=Ctrl+Alt+T");
            await page.WaitForSelectorAsync("text=wt.exe");
            await page.ClickAsync("button.revert-version");
            await page.WaitForSelectorAsync("text=Reverted");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"wt.exe\")");

            Hotkey reverted = await FindHotkeyAsync(hotkeyId);
            Assert.True(reverted.Ctrl);
            Assert.True(reverted.Alt);
            Assert.Equal(HotkeyActionKind.Run, reverted.ActionKind);
            Assert.Equal("T", reverted.Key);
            Assert.Equal("wt.exe", reverted.RunTarget);

            await DeleteHotkeyAsync(page, "Open Terminal");
        }

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/recycle-bin");
            await page.WaitForSelectorAsync("tbody tr:has-text(\"Open Terminal\")");
            await page.Locator("tbody tr", new() { HasTextString = "Open Terminal" })
                .Locator("button.restore-item")
                .ClickAsync();
            await page.WaitForSelectorAsync("text=Hotkey restored.");
        }

        Hotkey restored = await FindHotkeyAsync(hotkeyId);
        Assert.True(restored.Ctrl);
        Assert.True(restored.Alt);
        Assert.Equal(HotkeyActionKind.Run, restored.ActionKind);
        Assert.Equal("T", restored.Key);
        Assert.Equal("wt.exe", restored.RunTarget);
    }

    // F18: the Recycle Bin showed a deleted Macro's raw {{cursor}} token. This drives the real
    // API, so it also proves the two DeletedHotstringDto records agree over the wire.
    [Fact]
    public async Task RecycleBin_ShowsEachHotstringKindTheWayTheGridDoes()
    {
        using HttpClient client = fixture.Api.CreateClient();
        await CreateAndDeleteThroughApiAsync(client, new CreateHotstringDto(
            "rb-mac", "Hi {{{{first_name}}}},{{key:Enter}}{{cursor}}", Kind: HotstringKind.Macro));
        await CreateAndDeleteThroughApiAsync(client, new CreateHotstringDto(
            "rb-dt", "", Kind: HotstringKind.DateTime,
            DateTimeFormat: "yyyy-MM-dd", DateOffsetAmount: 1, DateOffsetUnit: DateOffsetUnit.Days));
        await CreateAndDeleteThroughApiAsync(client, new CreateHotstringDto(
            "", ":*:rbcol::\n(\nred\ngreen\nblue\n)", Kind: HotstringKind.Raw));
        await CreateAndDeleteThroughApiAsync(client, new CreateHotstringDto("rb-txt", "back {{cursor}} soon"));
        await CreateAndDeleteThroughApiAsync(client, new CreateHotstringDto(
            "", "::rb-long::Best regards, Alex Example, Senior Engineer, Example Department, "
                + "123 Long Street Name, Some City, Some Country", Kind: HotstringKind.Raw));

        // 1024 px with the navigation drawer open is the narrowest desktop table. A width cap
        // based on the viewport, such as 40vw, still pushed Delete out of view here.
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1024, Height = 768 },
        });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/recycle-bin");
        ILocator Row(string trigger) => page.Locator("tbody tr", new() { HasTextString = trigger });

        await Assertions.Expect(Row("rb-mac").Locator(".macro-token-chip")).ToHaveCountAsync(2);
        await Assertions.Expect(Row("rb-mac")).Not.ToContainTextAsync("{{cursor}}");
        await Assertions.Expect(Row("rb-dt")).ToContainTextAsync("yyyy-MM-dd (+1 day)");
        await Assertions.Expect(Row("rbcol").Locator(".script-summary")).ToHaveTextAsync(":*:rbcol::");
        await Assertions.Expect(Row("rbcol")).Not.ToContainTextAsync("green");
        await Assertions.Expect(Row("rb-txt")).ToContainTextAsync("back {{cursor}} soon");
        await Assertions.Expect(Row("rb-txt").Locator(".macro-token-chip")).ToHaveCountAsync(0);

        // A long Raw line is cut to one line, and the table stays inside its container.
        ILocator longSummary = Row("rb-long").Locator(".script-summary");
        await Assertions.Expect(longSummary).ToBeVisibleAsync();
        (await longSummary.EvaluateAsync<bool>(
            "el => el.scrollWidth > el.clientWidth || el.scrollHeight > el.clientHeight"))
            .Should().BeTrue("a long Raw line is cut short, as in the grid");
        (await Row("rb-long").Locator(".purge-item").EvaluateAsync<bool>(
            "el => el.getBoundingClientRect().right <= el.closest('.mud-table-container').getBoundingClientRect().right"))
            .Should().BeTrue("a long Raw line must not push Delete out of view");
    }

    private static async Task CreateAndDeleteThroughApiAsync(HttpClient client, CreateHotstringDto dto)
    {
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);
        created.EnsureSuccessStatusCode();
        HotstringDto hotstring = (await created.Content.ReadFromJsonAsync<HotstringDto>())!;
        (await client.DeleteAsync($"/api/v1/hotstrings/{hotstring.Id}")).EnsureSuccessStatusCode();
    }

    private static async Task<Guid> CreateHotstringThroughApiAsync(HttpClient client, string trigger, string replacement)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/hotstrings", new CreateHotstringDto(trigger, replacement));
        response.EnsureSuccessStatusCode();
        HotstringDto created = (await response.Content.ReadFromJsonAsync<HotstringDto>())!;
        return created.Id;
    }

    private static async Task UpdateHotstringReplacementThroughApiAsync(
        HttpClient client, Guid id, string trigger, string replacement)
    {
        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/v1/hotstrings/{id}",
            new UpdateHotstringDto(
                trigger, replacement, ProfileIds: null, AppliesToAllProfiles: true,
                IsEndingCharacterRequired: true, IsTriggerInsideWord: false, Description: null));
        response.EnsureSuccessStatusCode();
    }

    // Reads the hotkey first, so every field but the key and the run target keeps its value.
    private static async Task UpdateHotkeyThroughApiAsync(HttpClient client, Guid id, string key, string target)
    {
        HotkeyDto current = (await client.GetFromJsonAsync<HotkeyDto>($"/api/v1/hotkeys/{id}"))!;
        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/v1/hotkeys/{id}",
            new UpdateHotkeyDto(
                current.Description, key, current.ActionKind,
                current.Ctrl, current.Alt, current.Shift, current.Win,
                current.Text, current.SendKeysContent, target, current.RunTargetKind,
                current.WindowOp, current.RemapDest, current.Body,
                current.ProfileIds, current.AppliesToAllProfiles, current.CategoryIds,
                current.ContextMatchType, current.ContextValue));
        response.EnsureSuccessStatusCode();
    }

    private static async Task UpdateHotkeyAsync(IPage page, string description, string key, string target)
    {
        await page.Locator("tbody tr", new() { HasTextString = description })
            .Locator("button.start-edit")
            .ClickAsync();
        await page.WaitForSelectorAsync("tr.edit-row");

        // key-input is now a MudAutocomplete (KeyPicker) with CoerceValue: FillAsync sets the text
        // but does not commit; blurring coerces the typed key onto the bound value.
        ILocator keyInput = page.Locator("tr.edit-row input[data-test=\"key-input\"]");
        await keyInput.ClickAsync();
        await keyInput.FillAsync(key);
        await keyInput.PressAsync("Tab");

        // The old free-text parameters-input is gone; a Run row's payload is the run-target field.
        await page.FillAsync("tr.edit-row input[data-test=\"run-target-input\"]", target);
        await page.ClickAsync("tr.edit-row button.commit-edit");
        await page.WaitForSelectorAsync("text=Hotkey updated.");
        await page.WaitForSelectorAsync($"tbody tr:has-text(\"{target}\")");
    }

    private static async Task OpenHistoryAsync(IPage page, string rowText)
    {
        await page.Locator("tbody tr", new() { HasTextString = rowText })
            .Locator("button.show-history")
            .ClickAsync();
        await page.WaitForSelectorAsync("[role=\"dialog\"]");
    }

    private static async Task DeleteHotstringAsync(IPage page, string trigger)
    {
        await page.Locator("tbody tr", new() { HasTextString = trigger })
            .Locator("button.delete")
            .ClickAsync();
        await page.WaitForSelectorAsync("[role=\"dialog\"]");
        await page.WaitForSelectorAsync("text=You can restore it from the Recycle Bin.");
        await page.Locator("[role=\"dialog\"]")
            .GetByRole(AriaRole.Button, new() { Name = "Delete" })
            .ClickAsync();
        await page.WaitForSelectorAsync("text=Hotstring deleted.");
    }

    private static async Task DeleteHotkeyAsync(IPage page, string description)
    {
        await page.Locator("tbody tr", new() { HasTextString = description })
            .Locator("button.delete")
            .ClickAsync();
        await page.WaitForSelectorAsync("[role=\"dialog\"]");
        await page.WaitForSelectorAsync("text=You can restore it from the Recycle Bin.");
        await page.Locator("[role=\"dialog\"]")
            .GetByRole(AriaRole.Button, new() { Name = "Delete" })
            .ClickAsync();
        await page.WaitForSelectorAsync("text=Hotkey deleted.");
    }

    [Fact]
    public async Task RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload()
    {
        // A tombstone whose window context carries a double quote. The rule forbidding that
        // landed after Snapshots started being written, so a stored row can hold one. There is
        // no live row for this id, so the Recycle Bin lists it.
        Guid id = await SeedFailingHotstringTombstoneAsync("rb-bad");

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/recycle-bin");

            await page.WaitForSelectorAsync("tbody tr:has-text(\"rb-bad\")");
            await page.Locator("tbody tr", new() { HasTextString = "rb-bad" })
                .Locator("button.restore-item")
                .ClickAsync();

            // The warning names the rule the stored Snapshot failed, instead of the plain
            // "Hotstring restored." message a clean restore shows.
            await page.WaitForSelectorAsync("text=applies to no profile");
            await page.WaitForSelectorAsync("text=Value under Window context must not contain double quotes.");

            // The row leaves the Recycle Bin, because a live row now exists for that id.
            await page.WaitForSelectorAsync(
                "tbody tr:has-text(\"rb-bad\")",
                new() { State = WaitForSelectorState.Detached });

            Hotstring restored = await FindHotstringWithProfilesAsync(id);
            restored.AppliesToAllProfiles.Should().BeFalse();
            restored.Profiles.Should().BeEmpty(
                "an item applying to no profile is excluded from every generated profile script");
        }

        // Backlog 175: after a reload, nothing said why the item reached no script. The reload is a
        // First page load in a fresh browser context, so the snackbar and the Restore response are
        // both gone. OpenAsync waits for the hotstrings and categories responses, so the 5 s of the
        // chip assertion below starts after the data arrived. Backlog 229.
        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings", "/api/v1/hotstrings", "/api/v1/categories");

            ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "rb-bad" });
            // The category filter chips sit above the grid and arrive after the rows. They used to
            // push the row down, so the pointer left the chip and the tooltip closed before the
            // assertion below saw it. Backlog 215. The row stays still since backlog 244. The wait
            // stays, so the hover starts on a page that shows its chips.
            await Assertions.Expect(page.Locator(".desktop-branch .mud-chip", new() { HasTextString = DefaultCategories.Names[0] }))
                .ToBeVisibleAsync();
            await page.Mouse.MoveAsync(0, 0);
            await row.Locator(".no-profile-chip").HoverAsync();
            await Assertions.Expect(page.Locator(".mud-popover-open.no-profile-tooltip-text"))
                .ToContainTextAsync("It breaks these rules: Value under Window context must not contain double quotes.");

            // The item has a window context, so Edit opens the dialog straight away.
            await row.Locator("button.edit").ClickAsync();
            await Assertions.Expect(page.Locator(".hotstring-edit-dialog [data-test=\"broken-rules-notice\"]"))
                .ToBeVisibleAsync();
            await Assertions.Expect(page.Locator(".hotstring-edit-dialog"))
                .ToContainTextAsync("Value under Window context must not contain double quotes.");
        }
    }

    private async Task<Guid> SeedFailingHotstringTombstoneAsync(string trigger)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var id = Guid.NewGuid();
        HotstringSnapshot bad = new(
            Trigger: trigger, Replacement: "restored text", Description: null,
            AppliesToAllProfiles: true,
            IsEndingCharacterRequired: true, IsTriggerInsideWord: false,
            ProfileIds: [], CategoryIds: [],
            CreatedAt: DateTimeOffset.UnixEpoch, UpdatedAt: DateTimeOffset.UnixEpoch,
            ContextMatchType: WindowMatchType.TitleContains, ContextValue: "a \" b");

        db.EntityHistories.Add(EntityHistory.Create(
            TestAuthHandler.TestOwnerOid, TrackedEntityType.Hotstring, id,
            version: 1, HistoryChangeType.Delete,
            schemaVersion: 1, JsonSerializer.Serialize(bad), TimeProvider.System));
        await db.SaveChangesAsync();

        return id;
    }

    private async Task<Hotstring> FindHotstringWithProfilesAsync(Guid id)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Hotstrings
            .Include(h => h.Profiles)
            .SingleAsync(h => h.Id == id);
    }

    private async Task<Guid> SeedHotkeyAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Hotkey hotkey = new HotkeyBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid)
            .WithDescription("Open Terminal")
            .WithKey("T")
            .WithCtrl()
            .WithAlt()
            .WithAction(HotkeyAction.Run)
            .WithParameters("wt.exe")
            .Build();

        db.Hotkeys.Add(hotkey);
        await db.SaveChangesAsync();

        return hotkey.Id;
    }

    private async Task<Hotkey> FindHotkeyAsync(Guid id)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Hotkeys.SingleAsync(h => h.Id == id);
    }
}
