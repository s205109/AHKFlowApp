using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 273. The look of the Hotkeys page depends on which rule wins between design-system.css, the page's
/// own stylesheet and MudBlazor's. Only a browser can prove that.
/// </summary>
[Collection(E2ECollectionA.Name)]
public sealed class HotkeysDesignFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    private const string Table = ".desktop-branch .hotkeys-grid";
    private const string EditRow = ".desktop-branch tr.edit-row";
    private const string WarningRow = EditRow + " + tr.edit-warning-row";

    // A bad cell is one whose chip, button or icon ends outside it.
    private const string MeasureTable =
        """
        () => {
            const table = document.querySelector('.desktop-branch table');
            const right = element => element.getBoundingClientRect().right;
            const rows = [...table.querySelectorAll('tbody tr')].map(row => row.getBoundingClientRect().height);
            return {
                overflow: table.parentElement.scrollWidth - table.parentElement.clientWidth
                    + document.documentElement.scrollWidth - innerWidth,
                badCells: [...table.querySelectorAll('tbody :is(.mud-chip, button, svg)')]
                    .filter(part => part.getClientRects().length)
                    .filter(part => right(part) > right(part.closest('td')) + 0.5 || right(part) > innerWidth).length,
                rows: [Math.min(...rows), Math.max(...rows)],
                cutOff: [...table.querySelectorAll('tbody code')].filter(code => code.scrollWidth > code.clientWidth).map(code => code.title),
            };
        }
        """;

    private sealed class TableMetrics
    {
        public double Overflow { get; init; }

        public int BadCells { get; init; }

        public double[] Rows { get; init; } = [];

        public string[] CutOff { get; init; } = [];
    }

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(960, false)]
    [InlineData(1279, false)]
    [InlineData(1280, true)]
    [InlineData(1440, true)]
    public async Task Table_AtEachWidth_KeepsEveryColumnInView_AndHasThePencilFrom1280(int width, bool pencil)
    {
        const string longest = "Ctrl+Alt+Shift+Win+Browser_Favorites";
        await SeedAsync(
            Hotkey("Longest", "Browser_Favorites").WithDescription(new string('W', 200)).WithCtrl().WithAlt().WithShift().WithWin()
                .WithRun(@"C:\" + new string('w', 200)).WithContext(WindowMatchType.Executable, "notepad.exe"),
            Hotkey("Marked", "e").WithWin(),
            Hotkey("Three keys", "s").WithCtrl().WithShift().WithSendKeys("^s"),
            Hotkey("More lines", "F1").WithSendText("Dear customer,\n\nThank you."),
            Hotkey("Raw lines", "F2").WithRawBody("MsgBox 1\nMsgBox 2"));
        await using IBrowserContext ctx = await NewContextAsync(width);
        IPage page = await OpenAsync(ctx);

        TableMetrics table = await page.EvaluateAsync<TableMetrics>(MeasureTable);
        table.Overflow.Should().Be(0, "nothing scrolls sideways");
        table.BadCells.Should().Be(0, "each chip, button and icon stays inside its cell");
        table.Rows.Should().OnlyContain(height => Math.Abs(height - 45) < 0.1);
        table.CutOff.Should().Equal([longest], "a normal combination is never cut off, and the longest has its text on hover");
        await Assertions.Expect(page.Locator($"{Table} [data-test=\"context-sign\"]")).ToHaveAttributeAsync("aria-label", "Only in exe:notepad.exe");

        await Assertions.Expect(SummaryOf("More lines")).ToHaveTextAsync("Dear customer,…");
        await Assertions.Expect(SummaryOf("More lines")).ToHaveAttributeAsync("title", "Dear customer,\n\nThank you.");
        await Assertions.Expect(SummaryOf("Raw lines")).ToHaveAttributeAsync("title", "MsgBox 1\nMsgBox 2");
        ILocator SummaryOf(string description) => page.Locator($"{Table} tbody tr", new() { HasTextString = description }).Locator(".action-summary");

        ILocator fields = page.Locator(".desktop-branch .toolbar-fields .mud-input");
        await Assertions.Expect(fields).ToHaveCountAsync(2);
        foreach (ILocator field in await fields.AllAsync())
            (await field.BoundingBoxAsync())!.Height.Should().BeApproximately(40, 0.1f);
        (await page.Locator(".desktop-branch .search-hotkeys").BoundingBoxAsync())!.Width.Should().BeApproximately(360, 0.1f);

        ILocator row = page.Locator($"{Table} tbody tr", new() { HasTextString = "Marked" });
        await Assertions.Expect(row.Locator("button.start-edit")).ToBeVisibleAsync(new() { Visible = pencil });
        await row.Locator("button.open-full-editor").ClickAsync();
        await Assertions.Expect(page.Locator(".hotkey-edit-dialog")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ActionChipsAndChosenCategory_StayReadable_InBothThemes()
    {
        await SeedAsync(
            Hotkey("Text", "F1").WithSendText("one"), Hotkey("Keys", "F2").WithSendKeys("^c"), Hotkey("Run", "F3"),
            Hotkey("Window", "F4").WithWindow(WindowOp.Minimize), Hotkey("Remap", "F5").WithRemap("F6"),
            Hotkey("Disable", "F7").WithDisable(), Hotkey("Raw", "F8").WithRawBody("MsgBox 1"));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator chips = page.Locator($"{Table} .action-chip-host .mud-chip-content");
        await Assertions.Expect(chips).ToHaveCountAsync(7);
        ILocator category = page.Locator(".desktop-branch .category-filter-strip button").First;

        foreach (string theme in new[] { "light", "dark" })
        {
            await UseThemeAsync(page, theme);
            foreach (ILocator chip in await chips.AllAsync())
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, $"{await chip.InnerTextAsync()} in {theme}");

            await category.ClickAsync();
            await Assertions.Expect(category).ToHaveAttributeAsync("aria-pressed", "true");
            await Assertions.Expect(category).ToHaveCSSAsync("background-color", "rgb(76, 121, 57)");
            await Assertions.Expect(category).ToHaveCSSAsync("color", "rgb(255, 255, 255)");
            await category.ClickAsync();
            await Assertions.Expect(chips).ToHaveCountAsync(7);
        }
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(1440)]
    public async Task RowInEdit_HasBothWarningsInPlace_AndTheTargetKeepsTheFocus(int width)
    {
        await SeedAsync(Hotkey("Documents", "e").WithWin().WithRun(@"C:\Users\jane\Documents"), Hotkey("Other", "F1"));
        await using IBrowserContext ctx = await NewContextAsync(width);
        IPage page = await OpenAsync(ctx);
        await page.Locator($"{Table} tbody tr", new() { HasTextString = "Documents" }).Locator("button.start-edit").ClickAsync();

        ILocator description = page.Locator($"{EditRow} [data-test=\"description-input\"]");
        ILocator warning = page.Locator($"{WarningRow} [data-test=\"shortcut-warning\"]");
        ILocator usePath = page.Locator($"{EditRow} [data-test=\"use-userprofile\"]");
        await Assertions.Expect(warning).ToContainTextAsync("Windows uses Win+E to open File Explorer.");
        await Assertions.Expect(page.Locator($"{Table} tr.edit-warning-row")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator($"{EditRow} > td").First).ToHaveCSSAsync("border-bottom-width", "0px");
        await Assertions.Expect(warning.Locator(".mud-alert-icon")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator($"{EditRow} [data-test=\"path-warning\"] .mud-alert-icon")).ToBeVisibleAsync();

        LocatorBoundingBoxResult box = (await warning.BoundingBoxAsync())!;
        LocatorBoundingBoxResult field = (await page.Locator($"{EditRow} td:nth-child(2) .mud-input").BoundingBoxAsync())!;
        box.X.Should().BeApproximately(field.X, 1, "the warning starts where Description starts");
        box.Width.Should().BeInRange(400, 640);
        field.Height.Should().BeApproximately(40, 0.1f);
        (await usePath.BoundingBoxAsync())!.Height.Should().BeLessThan(32, "the text of the button stays on one line");

        // The green of a row under the mouse must not cover the blue.
        ILocator editRow = page.Locator(EditRow);
        string tint = await editRow.EvaluateAsync<string>("row => getComputedStyle(row).backgroundColor");
        await page.Locator($"{EditRow} td:nth-child(5)").HoverAsync();
        await page.WaitForTimeoutAsync(400);
        await Assertions.Expect(editRow).ToHaveCSSAsync("background-color", tint);
        tint.Should().Be("rgba(59, 143, 194, 0.09)");

        await usePath.ClickAsync();
        await Assertions.Expect(page.Locator($"{EditRow} [data-test=\"run-target-input\"]")).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator($"{EditRow} [data-test=\"run-target-input\"]")).ToHaveValueAsync(@"%USERPROFILE%\Documents");

        await description.FillAsync("");
        await page.ClickAsync($"{EditRow} button.commit-edit");
        ILocator message = page.Locator($"{EditRow} td:nth-child(2) .mud-input-helper-text");
        await Assertions.Expect(message).ToHaveTextAsync("Description is required");
        await Assertions.Expect(message).ToHaveCSSAsync("color", "rgb(140, 58, 58)");

        // A narrower window hides the pencil of the other rows, and this row and its text stay.
        await description.FillAsync("Typed by the owner");
        await page.SetViewportSizeAsync(1000, 900);
        await Assertions.Expect(description).ToHaveValueAsync("Typed by the owner");
        await Assertions.Expect(description).ToBeVisibleAsync();
    }

    [Fact]
    public async Task FailedReload_CoversTheTableButNotARowInEdit_AndAGoodOneBringsThePageBack()
    {
        await SeedAsync([Hotkey("Other", "F13"), .. Enumerable.Range(1, 12).Select(number => Hotkey($"row {number:00}", $"F{number}"))]);
        await using IBrowserContext ctx = await NewContextAsync(1280);
        IPage page = await OpenAsync(ctx);
        ILocator grid = page.Locator(Table);
        ILocator pager = page.Locator($"{Table} .mud-table-pagination");
        ILocator alert = page.Locator(".desktop-branch .mud-alert");
        ILocator secondPage = page.Locator($"{Table} tbody tr", new() { HasTextString = "row " });
        ILocator count = page.Locator(".page-count.count-of-table");
        ILocator clear = page.Locator(".desktop-branch button.clear-filters");
        await FilterDescriptionAsync("row");
        await Assertions.Expect(pager).ToContainTextAsync("of 12");
        await page.Locator($"{Table} thead .column-header", new() { HasTextString = "Description" }).Locator(".sortable-column-header").ClickAsync();
        await Assertions.Expect(secondPage.First).ToContainTextAsync("row 01");
        await pager.GetByRole(AriaRole.Button, new() { Name = "Next page" }).ClickAsync();
        await Assertions.Expect(secondPage).ToContainTextAsync(["row 11", "row 12"]);
        await Assertions.Expect(count).ToHaveTextAsync("12 of 13");
        string[] rows = [.. await secondPage.AllInnerTextsAsync()];

        bool fails = true;
        await page.RouteAsync(url => url.Contains("/api/v1/hotkeys?", StringComparison.OrdinalIgnoreCase), route => fails
            ? route.FulfillAsync(new() { Status = 400, Body = "{}", ContentType = "application/problem+json", Headers = new Dictionary<string, string> { ["access-control-allow-origin"] = "*" } })
            : route.ContinueAsync());
        Task ReloadAsync(bool fail) { fails = fail; return page.ClickAsync("button.reload-hotkeys"); }
        async Task FilterDescriptionAsync(string text)
        {
            await page.Locator($"{Table} thead .filter-button").First.ClickAsync();
            await page.GetByPlaceholder("Filter value").FillAsync(text);
            await page.GetByRole(AriaRole.Button, new() { Name = "Filter", Exact = true }).ClickAsync();
        }

        await ReloadAsync(fail: true);
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".desktop-branch .search-hotkeys")).ToBeVisibleAsync();
        await Assertions.Expect(count).ToHaveCountAsync(0);
        await Assertions.Expect(clear).ToBeVisibleAsync();

        await ReloadAsync(fail: false);
        await Assertions.Expect(alert).ToHaveCountAsync(0);
        await Assertions.Expect(clear).ToHaveCountAsync(0);
        await Assertions.Expect(count).ToHaveTextAsync("12 of 13");
        await Assertions.Expect(secondPage).ToHaveTextAsync(rows, new() { UseInnerText = true });
        await Assertions.Expect(pager).ToContainTextAsync("11-12 of 12");

        await secondPage.First.Locator("button.start-edit").ClickAsync();
        ILocator description = page.Locator($"{EditRow} [data-test=\"description-input\"]");
        await description.FillAsync("Typed by the owner");
        await ReloadAsync(fail: true);
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(description).ToHaveValueAsync("Typed by the owner");
        await Assertions.Expect(description).ToBeVisibleAsync();
        await Assertions.Expect(pager).ToBeHiddenAsync();
        (await alert.BoundingBoxAsync())!.Y.Should().BeLessThan((await grid.BoundingBoxAsync())!.Y, "the error stands above the table");

        await page.ClickAsync($"{EditRow} button.cancel-edit");
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await ReloadAsync(fail: false);
        await Assertions.Expect(secondPage).ToHaveCountAsync(2);

        // The API refuses a filter of more than 200 characters. The button of that filter is hidden with the table.
        ILocator search = page.Locator(".desktop-branch .search-hotkeys input");
        await search.FillAsync("row 1");
        await Assertions.Expect(count).ToHaveTextAsync("3 of 13");
        await FilterDescriptionAsync(new string('x', 201));
        await Assertions.Expect(alert).ToContainTextAsync("must be 200 characters or fewer");
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await clear.ClickAsync();
        await Assertions.Expect(alert).ToHaveCountAsync(0);
        await Assertions.Expect(search).ToHaveValueAsync("");
        await Assertions.Expect(count).ToHaveTextAsync("13 total");
    }

    [Fact]
    public async Task PhoneList_OpensWithTheKeyboard_AndSelectModeHidesTheAddButton()
    {
        await SeedAsync(Hotkey("First", "F1"), Hotkey("Second", "F2"), Hotkey("Third", "F3"));
        await using IBrowserContext ctx = await NewContextAsync(375);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        ILocator row = page.Locator(".mobile-branch tr.mobile-row", new() { HasTextString = "First" });
        ILocator details = page.GetByRole(AriaRole.Button, new() { Name = "Details of First" });
        ILocator opened = page.Locator(".mobile-branch tr.mobile-row-expanded");
        ILocator add = page.Locator(".mobile-branch button.add-hotkey-fab");
        ILocator selected = page.Locator(".mobile-branch [data-test=\"selected-count\"]");
        async Task IsOpen(bool open)
        {
            await Assertions.Expect(details).ToHaveAttributeAsync("aria-expanded", open ? "true" : "false");
            await Assertions.Expect(opened).ToHaveCountAsync(open ? 1 : 0);
        }

        await IsOpen(false);
        (await row.BoundingBoxAsync())!.Height.Should().BeGreaterThanOrEqualTo(44);
        await details.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await IsOpen(true);
        await page.Keyboard.PressAsync("Space");
        await IsOpen(false);
        await details.ClickAsync();
        await IsOpen(true);
        await row.Locator("td").First.ClickAsync();
        await IsOpen(false);

        await page.ClickAsync("button.toggle-select-mode");
        await Assertions.Expect(add).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(".mobile-branch .toggle-details")).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Checkbox, new() { Name = "Select First" }).CheckAsync();
        await page.Locator(".mobile-branch tr.mobile-row", new() { HasTextString = "Second" }).ClickAsync();
        await Assertions.Expect(selected).ToHaveTextAsync("2 selected");
        await Assertions.Expect(selected).ToHaveAttributeAsync("aria-live", "polite");
        await page.ClickAsync("button.toggle-select-mode");
        await Assertions.Expect(add).ToBeVisibleAsync();

        await page.ClickAsync("button.toggle-select-mode");
        await page.GetByRole(AriaRole.Checkbox, new() { Name = "Select First" }).CheckAsync();
        await page.ClickAsync("button.bulk-delete-hotkeys");
        await page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Assertions.Expect(row).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeVisibleAsync();

        // The list goes with a failed load, so its select mode goes too.
        await page.ClickAsync("button.toggle-select-mode");
        await Assertions.Expect(add).ToHaveCountAsync(0);
        await page.RouteAsync(url => url.Contains("/api/v1/hotkeys?", StringComparison.OrdinalIgnoreCase), route => route.FulfillAsync(
            new() { Status = 400, Body = "{}", ContentType = "application/problem+json", Headers = new Dictionary<string, string> { ["access-control-allow-origin"] = "*" } }));
        await page.ClickAsync("button.reload-hotkeys-mobile");
        await Assertions.Expect(page.Locator(".mobile-branch .mud-alert")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(".mobile-branch .mobile-list")).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeVisibleAsync();
    }

    [Fact]
    public async Task RowButtons_OnATouchScreen_EachReactIn44Pixels()
    {
        await SeedAsync(Hotkey("First", "F1"), Hotkey("Second", "F2"), Hotkey("Third", "F3"));
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1280, Height = 900 },
            HasTouch = true,
        });
        IPage page = await OpenAsync(ctx);
        ILocator buttons = page.Locator($"{Table} tbody tr", new() { HasTextString = "Second" }).Locator(".row-buttons button");
        await Assertions.Expect(buttons).ToHaveCountAsync(4);

        foreach (ILocator button in await buttons.AllAsync())
        {
            double[] area = await TouchArea.OfAsync(button);
            // The script walks in steps of 0.25px, and beside this area the area of the next button starts.
            area.Should().OnlyContain(side => side >= 43.5, "a finger needs 44 by 44px, and this area is {0} by {1}px", area[0], area[1]);
        }

        TableMetrics table = await page.EvaluateAsync<TableMetrics>(MeasureTable);
        table.BadCells.Should().Be(0);
        table.Rows.Should().OnlyContain(height => Math.Abs(height - 45) < 0.1);
    }

    private static HotkeyBuilder Hotkey(string description, string key) =>
        new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithDescription(description).WithKey(key).WithRun("notepad.exe");

    private async Task SeedAsync(params HotkeyBuilder[] hotkeys)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Hotkeys.AddRange(hotkeys.Select(hotkey => hotkey.Build()));
        await db.SaveChangesAsync();
    }

    private Task<IBrowserContext> NewContextAsync(int width) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        await page.Locator($"{Table} button.open-full-editor").First.WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }

    private static async Task UseThemeAsync(IPage page, string theme)
    {
        ILocator root = page.Locator("[data-theme]");
        if (await root.GetAttributeAsync("data-theme") != theme)
            await page.Locator("header button.dark-mode-toggle").ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-theme", theme);
    }
}
