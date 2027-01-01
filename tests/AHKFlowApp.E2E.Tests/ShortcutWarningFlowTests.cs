using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

[Collection(E2ECollectionA.Name)]
public sealed class ShortcutWarningFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task WinE_ShowsTheWarningSaves_AndIsMarkedOnTheList()
    {
        await using IBrowserContext context = await fixture.Browser.NewContextAsync();

        IPage page = await OpenCreateDialogAsync(context);

        await CommitKeyAsync(page, "e");
        await page.CheckAsync(".hotkey-edit-dialog input[data-test=\"win-checkbox\"]");

        // The notice names what uses the keys, and never promises what will happen.
        await page.WaitForSelectorAsync(".hotkey-edit-dialog [data-test=\"shortcut-warning\"]");
        string warning = await page.InnerTextAsync(".hotkey-edit-dialog [data-test=\"shortcut-warning\"]");
        Assert.Contains("Windows uses Win+E to open File Explorer.", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("never", warning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("will not", warning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("cannot", warning, StringComparison.OrdinalIgnoreCase);

        // Nothing is blocked. The dialog opens on SendText, which needs its text before Save can
        // succeed — that is ordinary field validation, not the warning.
        await page.FillAsync(".hotkey-edit-dialog input[data-test=\"description-input\"]", "E2E open my notes");
        await page.FillAsync(".hotkey-edit-dialog [data-test=\"text-input\"]", "my notes");
        await page.ClickAsync(".hotkey-edit-dialog button.commit-edit");
        await page.WaitForSelectorAsync("text=Hotkey created.");

        // The saved row is marked on the list. Scoped to the desktop branch: the mobile branch
        // renders too and is hidden by CSS only.
        ILocator marker = page.Locator(".desktop-branch tr", new() { HasTextString = "E2E open my notes" })
            .Locator("[data-test=\"known-shortcut-marker\"]");

        await Assertions.Expect(marker).ToHaveCountAsync(1);

        // The name a screen reader reads is the whole notice, the same sentence the dialog shows.
        string? label = await marker.GetAttributeAsync("aria-label");
        Assert.Contains("Windows uses Win+E to open File Explorer.", label, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RekeyingAnExistingHotkeyInline_WarnsInTheRow()
    {
        // The width backlog 241 was reported at. The grid columns, and so the warning, depend on it.
        await using IBrowserContext context = await fixture.Browser.NewContextAsync(
            new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1280, Height = 800 } });

        // A SendText hotkey edits inline, in the grid row, never in the dialog. The row changes the
        // key and every modifier, so the row has to warn about them too.
        IPage page = await OpenCreateDialogAsync(context);
        await CommitKeyAsync(page, "F13");
        await page.FillAsync(".hotkey-edit-dialog input[data-test=\"description-input\"]", "E2E inline rekey");
        await page.FillAsync(".hotkey-edit-dialog [data-test=\"text-input\"]", "my notes");
        await page.ClickAsync(".hotkey-edit-dialog button.commit-edit");
        await page.WaitForSelectorAsync("text=Hotkey created.");

        // Scoped to the desktop branch: the mobile branch renders too and is hidden by CSS only.
        await page.Locator(".desktop-branch tr", new() { HasTextString = "E2E inline rekey" })
            .Locator("button.start-edit").ClickAsync();

        // The editing row is addressed by its own class from here on. Its cells hold inputs now, so
        // the description no longer appears as row text and a HasText filter stops matching it —
        // the same reason VersionHistoryFlowTests uses tr.edit-row.
        ILocator row = page.Locator("tr.edit-row");
        await page.WaitForSelectorAsync("tr.edit-row");

        ILocator keyInput = row.Locator("input[data-test=\"key-input\"]");
        await keyInput.ClickAsync();
        await keyInput.FillAsync("e");
        await keyInput.PressAsync("Tab");
        await row.Locator("input[data-test=\"win-checkbox\"]").CheckAsync();

        ILocator warning = page.Locator("tr.edit-row + tr.edit-warning-row [data-test=\"shortcut-warning\"]");
        await Assertions.Expect(warning).ToContainTextAsync("Windows uses Win+E to open File Explorer.");

        // Ctrl+T has a long word, "applications", which a narrow box splits in two.
        await row.Locator("input[data-test=\"win-checkbox\"]").UncheckAsync();
        await keyInput.ClickAsync();
        await keyInput.FillAsync("t");
        await keyInput.PressAsync("Tab");
        await row.Locator("input[data-test=\"ctrl-checkbox\"]").CheckAsync();
        await Assertions.Expect(warning).ToContainTextAsync("those applications are in front");

        // Backlog 241. The text can be in the page while the grid cell cuts it off. So measure every
        // word: it has to be shown, stay whole, and end inside the box and inside the cell. Word
        // widths depend on the font, and the page loads it with display=swap, so wait for it first.
        await Assertions.Expect(warning).ToBeVisibleAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        Assert.True(await warning.EvaluateAsync<bool>(
            """
            box => {
                const cell = box.closest('td').getBoundingClientRect();
                const frame = box.getBoundingClientRect();
                const limit = Math.min(cell.right, frame.right) + 0.5;
                const texts = document.createTreeWalker(box, NodeFilter.SHOW_TEXT);
                const range = document.createRange();
                while (texts.nextNode()) {
                    for (const word of texts.currentNode.textContent.matchAll(/\S+/g)) {
                        range.setStart(texts.currentNode, word.index);
                        range.setEnd(texts.currentNode, word.index + word[0].length);
                        const pieces = [...range.getClientRects()];
                        // No rectangle means the word is hidden. Two or more mean it is split.
                        if (pieces.length !== 1 || pieces[0].right > limit) return false;
                    }
                }
                return frame.right <= cell.right + 0.5;
            }
            """), "every word of the warning must fit in its table cell");
    }

    [Fact]
    public async Task AnInlineEditableRow_CanStillOpenTheFullEditor()
    {
        await using IBrowserContext context = await fixture.Browser.NewContextAsync();

        IPage page = await OpenCreateDialogAsync(context);
        await CommitKeyAsync(page, "F14");
        await page.FillAsync(".hotkey-edit-dialog input[data-test=\"description-input\"]", "E2E full editor");
        await page.FillAsync(".hotkey-edit-dialog [data-test=\"text-input\"]", "my notes");
        await page.ClickAsync(".hotkey-edit-dialog button.commit-edit");
        await page.WaitForSelectorAsync("text=Hotkey created.");

        // Edit sends this row inline, which cannot change the action kind. This button is the way
        // back to the editor that can.
        ILocator row = page.Locator(".desktop-branch tr", new() { HasTextString = "E2E full editor" });
        await row.Locator("button.open-full-editor").ClickAsync();

        await page.WaitForSelectorAsync(".hotkey-edit-dialog [data-test=\"action-kind-selector\"]");
    }

    // Addresses the Windows use of Win+E by id and use label, not by row text. A combination can
    // hold several uses, and each has its own buttons. The page renders a desktop branch and a
    // mobile branch, both carrying this pair, so the branch is named here once. {0} is the action
    // class. This file runs at the default desktop viewport, so it always means the desktop one.
    private const string WindowsFileExplorerUse =
        ".desktop-branch button{0}[data-shortcut-id=\"windows.file-explorer\"][data-used-by=\"Windows\"]";

    [Fact]
    public async Task IgnoringTheWindowsUse_SilencesTheWarning()
    {
        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            // Silence the Windows use of Win+E.
            IPage page = await OpenKnownShortcutsAsync(context, "Win+E");
            await page.ClickAsync(string.Format(WindowsFileExplorerUse, ".ignore-use"));
            await page.WaitForSelectorAsync(string.Format(WindowsFileExplorerUse, ".restore-use"));
        }

        // The dialog no longer warns. The hotkeys page asks for the catalog while it loads, so the
        // dialog opens in a fresh context that waits for the catalog response first. A fixed delay
        // would let a slow response assert on an empty page.
        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            IPage page = await OpenCreateDialogAsync(context, "/api/v1/hotkeys/known-shortcuts");
            await CommitKeyAsync(page, "e");
            await page.CheckAsync(".hotkey-edit-dialog input[data-test=\"win-checkbox\"]");

            // Wait for the dialog to say it has decided, for this exact combination. Only then is the
            // absence below a real answer. State.Attached is required: the hook is display:none, so
            // the default Visible would never match. Detached on the warning itself cannot do this
            // job — the warning has never existed, so Playwright would return at once and the test
            // would pass without the feature working.
            await page.WaitForSelectorAsync(
                ".hotkey-edit-dialog [data-test=\"shortcut-warning-checked\"][data-combination=\"Win+E\"]",
                new PageWaitForSelectorOptions { State = WaitForSelectorState.Attached });

            Assert.Null(await page.QuerySelectorAsync(".hotkey-edit-dialog [data-test=\"shortcut-warning\"]"));
        }

        // Restoring the use is proven elsewhere: KnownShortcutsControllerTests and
        // KnownShortcutsMobileFlowTests.PhoneViewport_SilencesAUse_AndBringsItBack.
    }

    // The wrapper that holds the Windows use of Win+E. :has() picks the tooltip root by the button
    // inside it, because the identifying pair lives on the button, not on the wrapper.
    private const string WindowsFileExplorerWrapper =
        ".desktop-branch [data-test=\"use-action-tooltip\"]:has(button.ignore-use" +
        "[data-shortcut-id=\"windows.file-explorer\"][data-used-by=\"Windows\"])";

    [Fact]
    public async Task WhileAWriteIsInFlight_HoveringADisabledAction_StillShowsItsText()
    {
        await using IBrowserContext context = await fixture.Browser.NewContextAsync();

        // Hold the write open, so the button is really disabled while the hover happens. The
        // handler waits on the source below instead of on a fixed delay, so the test never races.
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await context.RouteAsync("**/api/v1/knownshortcuts/ignore", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });

        IPage page = await OpenKnownShortcutsAsync(context, "Win+E");
        await page.ClickAsync(string.Format(WindowsFileExplorerUse, ".ignore-use"));

        // MudBlazor sets pointer-events: none on a disabled button, so a title on the button would
        // be dead right here. The tooltip root still takes the hover.
        await Assertions.Expect(page.Locator(string.Format(WindowsFileExplorerUse, ".ignore-use")))
            .ToBeDisabledAsync();

        // The click left the pointer inside this same tooltip root, and MudTooltip closes on click.
        // A tooltip opens on pointerenter, which only fires when the pointer crosses into the root
        // from outside. Hovering a point the pointer is already on fires nothing, so the tooltip
        // would stay shut forever. Park the pointer off the wrapper first, so the hover below is a
        // real entry.
        await page.Mouse.MoveAsync(0, 0);
        await page.HoverAsync(WindowsFileExplorerWrapper);

        // "Win+E" filters to more than one row, so more than one tooltip popover exists in the DOM
        // at once, all sharing the .use-action-tooltip-text class — MudBlazor keeps
        // every one mounted, off-screen, until it opens (MudBlazor.min.css, MudPopover 9.3.0:
        // .mud-popover{opacity:0;top:-9999px;left:-9999px}). mud-popover-open is the class
        // MudBlazor adds to the one actually shown (MudPopover.razor.cs PopoverClass,
        // .AddClass($"mud-popover-open", Open)), so it picks out this hover's popover specifically.
        await Assertions.Expect(page.Locator(".mud-popover-open.use-action-tooltip-text"))
            .ToContainTextAsync("Stop warning about this");

        // Let the write finish, so the test leaves the page in a settled state.
        release.SetResult();
        await page.WaitForSelectorAsync(string.Format(WindowsFileExplorerUse, ".restore-use"));
    }

    [Fact]
    public async Task AnOwnerRecord_WarnsOnItsOwnCombination()
    {
        await using IBrowserContext context = await fixture.Browser.NewContextAsync();

        // The record is seeded, not typed into the form. The add form is covered by
        // KnownShortcutsPageTests.Add_SavesThroughCreate_AndShowsTheReturnedList.
        await using (AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope())
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.CustomKnownShortcuts.Add(new CustomKnownShortcutBuilder()
                .ForOwner(TestAuthHandler.TestOwnerOid)
                .WithCombination("F7", ctrl: true)
                .UsedBy("My notes tool")
                .Does("open my notes")
                .Build());
            await db.SaveChangesAsync();
        }

        IPage page = await OpenCreateDialogAsync(context);
        await CommitKeyAsync(page, "F7");
        await page.CheckAsync(".hotkey-edit-dialog input[data-test=\"ctrl-checkbox\"]");

        await page.WaitForSelectorAsync(".hotkey-edit-dialog [data-test=\"shortcut-warning\"]");
        string warning = await page.InnerTextAsync(".hotkey-edit-dialog [data-test=\"shortcut-warning\"]");
        Assert.Contains("My notes tool uses Ctrl+F7 to open my notes", warning, StringComparison.Ordinal);
    }

    // A hotkey on a key the Profile header uses is warned about, and the row still saves. The test
    // also covers a race. The page hands the create dialog the Profile list it holds at the moment
    // the dialog opens. The list arrives from its own request, so a fast click can reach the dialog
    // first. The template notice reads that list, and the dialog never receives a later one, so an
    // early click used to produce a dialog that could never warn. This is the flake CI hit.
    [Fact]
    public async Task WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns()
    {
        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            await SetProfileHeaderAsync(context, CapsLockLayerHeader);
        }

        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            // Hold the Profile list open, so the hotkeys page reaches its first render without it. The
            // handler waits on the source below rather than on a fixed delay, so the test never races.
            TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
            await context.RouteAsync("**/api/v1/profiles", async route =>
            {
                await release.Task;
                await route.ContinueAsync();
            });

            IPage page = await FirstPageLoad.OpenAsync(context, $"{fixture.Spa.BaseUrl}/hotkeys");

            // Click as early as the page allows. Playwright waits for the button to be enabled, so this
            // lands at the first moment the page offers the dialog at all.
            await page.ClickAsync("button.add-hotkey");
            release.SetResult();

            await page.WaitForSelectorAsync(".hotkey-edit-dialog");
            await CommitKeyAsync(page, "CapsLock");
            // "Apply to all profiles" avoids picking one by name.
            await page.CheckAsync(".hotkey-edit-dialog input[data-test=\"applies-to-all-checkbox\"]");

            ILocator warning = page.Locator(".hotkey-edit-dialog [data-test=\"template-warning\"]");
            await Assertions.Expect(warning).ToContainTextAsync("also uses CapsLock");
            await Assertions.Expect(warning).ToContainTextAsync("Your hotkey may not fire.");

            // The notice is advice, not a gate: the row still saves.
            await page.FillAsync(".hotkey-edit-dialog input[data-test=\"description-input\"]", "E2E template notice");
            await page.FillAsync(".hotkey-edit-dialog [data-test=\"text-input\"]", "my notes");
            await page.ClickAsync(".hotkey-edit-dialog button.commit-edit");
            await page.WaitForSelectorAsync("text=Hotkey created.");
        }
    }

    // AutoHotkey spells one key two ways. The template says LControl, the row says LCtrl, and the
    // warning has to see them as the same key. Both sides canonicalize through the key registry.
    [Fact]
    public async Task AHotkeyOnAKeyTheHeaderSpellsDifferently_IsWarnedAbout()
    {
        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            await SetProfileHeaderAsync(context,
                "#Requires AutoHotkey v2.0\n\n*LControl::\n{\n    Send \"{Blind}{LAlt DownR}\"\n}");
        }

        await using (IBrowserContext context = await fixture.Browser.NewContextAsync())
        {
            IPage page = await OpenCreateDialogAsync(context);
            await CommitKeyAsync(page, "LCtrl");
            await page.CheckAsync(".hotkey-edit-dialog input[data-test=\"applies-to-all-checkbox\"]");

            await page.WaitForSelectorAsync(".hotkey-edit-dialog [data-test=\"template-warning\"]");
            string warning = await page.InnerTextAsync(".hotkey-edit-dialog [data-test=\"template-warning\"]");

            Assert.Contains("also uses LCtrl", warning, StringComparison.Ordinal);
            Assert.Contains("Your hotkey may not fire.", warning, StringComparison.Ordinal);
        }
    }

    // The table holds a row per use, over a hundred of them, and pages at 25. Every row this file
    // acts on is addressed through the search box, never by paging to it.
    private async Task<IPage> OpenKnownShortcutsAsync(IBrowserContext context, string search)
    {
        IPage page = await FirstPageLoad.OpenAsync(context, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        await page.WaitForSelectorAsync("button.reload-known-shortcuts");
        await page.FillAsync("input[data-test=\"known-shortcut-search\"]", search);
        return page;
    }

    // Writes one template into the seeded Profile's header and waits for the save to land. Two
    // tests start this way, and each of them then binds a hotkey to a key the template uses.
    private async Task SetProfileHeaderAsync(IBrowserContext context, string template)
    {
        IPage page = await FirstPageLoad.OpenAsync(context, $"{fixture.Spa.BaseUrl}/profiles");
        await page.WaitForSelectorAsync("button.start-edit");
        await page.ClickAsync("button.start-edit");
        await page.WaitForSelectorAsync("textarea[data-test=\"profile-header-input\"]");
        await page.FillAsync("textarea[data-test=\"profile-header-input\"]", template);
        await page.ClickAsync("button.commit-edit");
        await page.WaitForSelectorAsync("text=Profile updated.");
    }

    private const string CapsLockLayerHeader =
        "#Requires AutoHotkey v2.0\n\n*CapsLock::\n{\n    Send \"{Blind}{LCtrl DownR}\"\n}";

    private async Task<IPage> OpenCreateDialogAsync(IBrowserContext context, params string[] awaitedApiPaths)
    {
        IPage page = await FirstPageLoad.OpenAsync(context, $"{fixture.Spa.BaseUrl}/hotkeys", awaitedApiPaths);
        await page.WaitForSelectorAsync("button.add-hotkey");
        await page.ClickAsync("button.add-hotkey");
        await page.WaitForSelectorAsync(".hotkey-edit-dialog");
        return page;
    }

    // Fills the MudAutocomplete key picker and commits the typed value by blurring (CoerceValue),
    // the same way HotkeysCrudFlowTests does.
    private static async Task CommitKeyAsync(IPage page, string key)
    {
        ILocator input = page.Locator(".hotkey-edit-dialog input[data-test=\"key-picker\"]");
        await input.ClickAsync();
        await input.FillAsync(key);
        await input.PressAsync("Tab");
    }
}
