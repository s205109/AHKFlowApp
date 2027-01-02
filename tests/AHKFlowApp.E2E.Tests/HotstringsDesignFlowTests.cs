using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 280. The look and the focus of the Hotstrings page depend on which stylesheet wins and on what the
/// browser does with the focus. Only a browser can prove that.
/// </summary>
[Collection(E2ECollectionA.Name)]
public sealed class HotstringsDesignFlowTests(StackFixtureA fixture) : IAsyncLifetime
{
    private const string Table = ".desktop-branch .hotstrings-grid";
    private const string EditRow = Table + " tr.edit-row";
    private const string Editor = ".hotstring-edit-dialog";

    // A bad part is a chip, a sign or a button that ends outside its cell or outside the window.
    private const string MeasureTable =
        """
        () => {
            const table = document.querySelector('.desktop-branch table');
            return {
                overflow: table.parentElement.scrollWidth - table.parentElement.clientWidth
                    + document.documentElement.scrollWidth - innerWidth,
                badParts: [...table.querySelectorAll('tbody :is(.mud-chip, .option-glyphs, button, svg)')]
                    .filter(part => part.getClientRects().length)
                    .filter(part => {
                        const [box, cell] = [part, part.closest('td')].map(element => element.getBoundingClientRect());
                        return box.left < cell.left - 0.5 || box.right > Math.min(cell.right, innerWidth) + 0.5
                            || box.top < cell.top - 0.5 || box.bottom > cell.bottom + 0.5;
                    })
                    .map(part => `${part.className.baseVal ?? part.className} in ${part.closest('tr').innerText}`),
            };
        }
        """;

    // How far a text reaches past the room that its cell has for it.
    private const string CutOffBy =
        """
        text => {
            const cell = text.closest('td');
            return text.getBoundingClientRect().right
                - (cell.getBoundingClientRect().right - parseFloat(getComputedStyle(cell).paddingRight));
        }
        """;

    // The color that the browser makes of a variable, in the theme that is on.
    private const string ColorOfVariable =
        """
        name => {
            const probe = document.querySelector('[data-theme]').appendChild(document.createElement('div'));
            probe.style.backgroundColor = `var(${name})`;
            const color = getComputedStyle(probe).backgroundColor;
            probe.remove();
            return color;
        }
        """;

    private sealed class TableMetrics
    {
        public double Overflow { get; init; }

        public string[] BadParts { get; init; } = [];
    }

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task KindChips_StayReadable_InBothThemes_AndTheKindCellTellsItsMeaning()
    {
        await SeedAsync(
            Hotstring("text"),
            Hotstring("now").WithKind(HotstringKind.DateTime).WithDateTimeFormat("yyyy-MM-dd").WithEndingCharacterRequired(false)
                .WithTriggerInsideWord(true).WithCaseSensitive(true).WithContext(WindowMatchType.Executable, "notepad.exe"),
            Hotstring("macro").WithKind(HotstringKind.Macro),
            Hotstring("raw", ":*:raw::one").WithKind(HotstringKind.Raw));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator chips = page.Locator($"{Table} .kind-chip-host .mud-chip-content");
        await Assertions.Expect(chips).ToHaveCountAsync(4);

        foreach (string theme in new[] { "light", "dark" })
        {
            await PageTheme.UseAsync(page, theme);
            foreach (ILocator chip in await chips.AllAsync())
            {
                string what = $"{await chip.InnerTextAsync()} in {theme}";
                await page.Locator("h1").HoverAsync();
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, what);
                await chip.HoverAsync();
                (await RenderedContrast.OfAsync(chip)).Should().BeGreaterThanOrEqualTo(4.5, $"{what}, with the mouse on the row");
            }

            await Assertions.Expect(page.Locator($"{Table} .kind-chip--text"))
                .ToHaveCSSAsync("background-color", await ColorOfAsync(page, "--mud-palette-background-gray"));
        }

        // A key puts the browser in keyboard mode, so the focus that follows shows its ring.
        ILocator cell = Row(page, "now").Locator(".kind-cell");
        ILocator meaning = page.Locator(".mud-popover-open", new() { HasTextString = "Only in" });
        await page.Locator("h1").HoverAsync();
        await Assertions.Expect(meaning).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Tab");
        await cell.FocusAsync();
        await Assertions.Expect(cell).ToHaveCSSAsync("outline-style", "solid");
        await Assertions.Expect(cell).ToHaveCSSAsync("outline-width", "2px");
        await Assertions.Expect(meaning).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(960, false)]
    [InlineData(1279, false)]
    [InlineData(1280, true)]
    [InlineData(1440, true)]
    public async Task Table_AtEachWidth_KeepsEveryPartInView_AndEditsInTheRowFrom1280(int width, bool inRow)
    {
        string longTrigger = new('w', 50), longText = new('W', 190), longDescription = new('d', 200);
        const string raw = ":*:ver::\n{\n}";
        await SeedAsync(
            Hotstring("recieve", "receive"),
            Hotstring(longTrigger, longText).WithDescription(longDescription),
            Hotstring("lines", "one\ntwo\nthree\nfour\nfive"),
            Hotstring("now").WithKind(HotstringKind.DateTime).WithDateTimeFormat("yyyy-MM-dd").WithEndingCharacterRequired(false)
                .WithTriggerInsideWord(true).WithCaseSensitive(true).WithContext(WindowMatchType.Executable, "notepad.exe"),
            Hotstring("ver", raw).WithKind(HotstringKind.Raw));
        await using IBrowserContext ctx = await NewContextAsync(width);
        IPage page = await OpenAsync(ctx);

        // Consolas is narrow, and only Windows has it. This font is as wide as the code font of the other systems.
        await page.EvaluateAsync("() => document.documentElement.style.setProperty('--ahk-font-code', '\"Courier New\", monospace')");

        TableMetrics table = await page.EvaluateAsync<TableMetrics>(MeasureTable);
        table.Overflow.Should().Be(0, "nothing scrolls sideways");
        table.BadParts.Should().BeEmpty("each chip, sign and button stays inside its cell");

        ILocator usual = Row(page, "recieve");
        (await usual.BoundingBoxAsync())!.Height.Should().BeApproximately(45, 0.1f);
        foreach (string trigger in new[] { longTrigger, "lines" })
            (await Row(page, trigger).BoundingBoxAsync())!.Height.Should().BeInRange(60, 72, "{0} shows three lines", trigger);
        (await usual.Locator("td:nth-child(2) span").EvaluateAsync<double>(CutOffBy)).Should().BeLessThanOrEqualTo(0, "a usual trigger shows in full");

        await HasSizeAsync(page.Locator(".desktop-branch .toolbar-fields .kind-filter .mud-input"), 180, 40);
        await HasSizeAsync(page.Locator(".desktop-branch .toolbar-fields .search-hotstrings .mud-input"), 360, 40);
        ILocator buttons = usual.Locator(".row-buttons button:visible");
        await Assertions.Expect(buttons).ToHaveCountAsync(3);
        foreach (ILocator button in await buttons.AllAsync())
            await HasSizeAsync(button, 36, 36);

        await Assertions.Expect(Row(page, longTrigger).Locator("td:nth-child(2) span")).ToHaveAttributeAsync("title", longTrigger);
        await Assertions.Expect(Row(page, longTrigger).Locator("td:nth-child(3) span")).ToHaveAttributeAsync("title", longText);
        await Assertions.Expect(Row(page, longTrigger).Locator("td:nth-child(4) span")).ToHaveAttributeAsync("title", longDescription);
        await Assertions.Expect(Row(page, "ver").Locator("td:nth-child(3) span")).ToHaveAttributeAsync("title", raw);

        // Each control stands in the page twice, and only one of the two shows.
        ILocator add = Button(page, "Add"), pencil = Button(page, "Edit recieve");
        await Assertions.Expect(add).ToHaveCountAsync(1);
        await Assertions.Expect(pencil).ToHaveCountAsync(1);

        ILocator rowInEdit = page.Locator($"{Table} tr.row-in-edit"), editor = page.Locator(Editor);
        await pencil.ClickAsync();
        if (inRow)
        {
            await Assertions.Expect(rowInEdit).ToBeVisibleAsync();
            foreach (int column in new[] { 2, 4, 7 })
                (await FieldAsync(column)).Height.Should().BeApproximately(40, 0.1f);
            (await FieldAsync(3)).Height.Should().BeGreaterThan(70, "Replacement has three lines");
        }

        await IsOpenAsync(inRow);
        await add.ClickAsync();
        await IsOpenAsync(inRow);
        await Button(page, "Edit now").ClickAsync();
        await IsOpenAsync(inTheRow: false);

        async Task IsOpenAsync(bool inTheRow)
        {
            await Assertions.Expect(inTheRow ? rowInEdit : editor).ToBeVisibleAsync();
            await Assertions.Expect(inTheRow ? editor : rowInEdit).ToHaveCountAsync(0);
            await (inTheRow ? rowInEdit : editor).Locator("button.cancel-edit").ClickAsync();
            await Assertions.Expect(inTheRow ? rowInEdit : editor).ToHaveCountAsync(0);
        }

        async Task<LocatorBoundingBoxResult> FieldAsync(int column) =>
            (await page.Locator($"{EditRow} td:nth-child({column}) .mud-input").BoundingBoxAsync())!;
    }

    [Fact]
    public async Task RowButtons_OnATouchScreen_EachReactIn44Pixels()
    {
        await SeedAsync(Hotstring("first"), Hotstring("second"), Hotstring("third"));
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1280, Height = 900 },
            HasTouch = true,
        });
        IPage page = await OpenAsync(ctx);
        ILocator row = Row(page, "second");
        await ReactIn44PixelsAsync(row);
        (await row.BoundingBoxAsync())!.Height.Should().BeApproximately(45, 0.1f);

        await row.Locator("button.edit").ClickAsync();
        await ReactIn44PixelsAsync(page.Locator(EditRow));

        async Task ReactIn44PixelsAsync(ILocator rowOfButtons)
        {
            ILocator buttons = rowOfButtons.Locator(".row-buttons button:visible");
            await Assertions.Expect(buttons).ToHaveCountAsync(3);
            await TouchArea.ShouldBe44PixelsAsync(buttons);
            (await page.EvaluateAsync<TableMetrics>(MeasureTable)).BadParts.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task RowInEdit_TurnsTheOtherPencilsOff_AndTheFocusFollowsTheWork()
    {
        await SeedAsync(Hotstring("one"), Hotstring("two"), Hotstring("three"));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        string[] triggers = [.. await page.Locator($"{Table} tbody td:nth-child(2) span").AllInnerTextsAsync()];
        triggers.Should().HaveCount(3);
        ILocator above = Button(page, $"Edit {triggers[0]}"), pencil = Button(page, $"Edit {triggers[1]}"), add = Button(page, "Add");
        ILocator rowInEdit = page.Locator($"{Table} tr.row-in-edit");
        ILocator trigger = rowInEdit.GetByLabel("Trigger"), description = rowInEdit.GetByLabel("Description");
        ILocator save = rowInEdit.Locator("button.commit-edit"), cancel = rowInEdit.Locator("button.cancel-edit");
        ILocator search = page.Locator(".desktop-branch .search-hotstrings input");

        await pencil.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        await HasTintAsync("rgba(59, 143, 194, 0.09)");

        // The reason opens beside the pencil. Below it, it covers Save and Cancel, and Playwright refuses this click.
        ILocator reason = page.Locator(".mud-popover-open.blocked-action-text");
        await Assertions.Expect(reason).ToHaveCountAsync(0);
        await above.FocusAsync();
        await Assertions.Expect(reason).ToHaveTextAsync("Save or cancel the other row first");
        await cancel.ClickAsync();
        await Assertions.Expect(rowInEdit).ToHaveCountAsync(0);
        await Assertions.Expect(pencil).ToBeFocusedAsync();

        bool refuses = true;
        await page.RouteAsync(url => url.Contains("/api/v1/hotstrings/", StringComparison.OrdinalIgnoreCase),
            route => refuses && route.Request.Method == "PUT" ? route.FulfillAsync(ApiAnswer.Refused) : route.ContinueAsync());
        await pencil.ClickAsync();
        await description.FillAsync("saved in the row");
        await save.ClickAsync();
        await Assertions.Expect(page.Locator(".mud-snackbar")).ToBeVisibleAsync();
        await Assertions.Expect(save).ToBeFocusedAsync();
        refuses = false;
        await save.ClickAsync();
        await Assertions.Expect(rowInEdit).ToHaveCountAsync(0);
        await Assertions.Expect(pencil).ToBeFocusedAsync();

        await add.ClickAsync();
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        await HasTintAsync("rgba(106, 168, 79, 0.1)");
        await cancel.ClickAsync();
        await Assertions.Expect(add).ToBeFocusedAsync();

        await add.ClickAsync();
        await trigger.FillAsync("brand");
        await rowInEdit.GetByLabel("Replacement").FillAsync("text");
        await save.ClickAsync();
        await Assertions.Expect(Button(page, "Edit brand")).ToBeFocusedAsync();

        // The saved row does not match the search any more, so it has no pencil.
        await search.FillAsync("brand");
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(1);
        await Button(page, "Edit brand").ClickAsync();
        await trigger.FillAsync("renamed");
        await save.ClickAsync();
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeFocusedAsync();
        await search.FillAsync("");
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(4);

        await pencil.ClickAsync();
        await trigger.FillAsync("");
        await save.ClickAsync();
        await Assertions.Expect(rowInEdit.Locator("td:nth-child(2) .mud-input-helper-text")).ToHaveTextAsync("Trigger is required");
        await Assertions.Expect(rowInEdit.Locator("td:nth-child(2) .mud-input-outlined-border")).ToHaveCSSAsync("border-top-color", "rgb(140, 58, 58)");
        await cancel.ClickAsync();

        // In a narrower window the editor does the work, so the other pencil is on again. The row keeps its text.
        await pencil.ClickAsync();
        await description.FillAsync("typed");
        await page.SetViewportSizeAsync(1279, 900);
        await Assertions.Expect(description).ToHaveValueAsync("typed");
        await Assertions.Expect(add).ToBeDisabledAsync();
        await above.ClickAsync();
        await page.Locator($"{Editor} button.commit-edit").ClickAsync();
        await Assertions.Expect(page.Locator(Editor)).ToHaveCountAsync(0);
        await Assertions.Expect(above).ToBeFocusedAsync();
        await Assertions.Expect(description).ToHaveValueAsync("typed");

        // The saved row does not match the search any more, and Add is off during an edit.
        await search.FillAsync("by the way");
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(2);
        await above.ClickAsync();
        await page.Locator($"{Editor} [data-test=\"replacement-input\"]").FillAsync("another text");
        await page.Locator($"{Editor} button.commit-edit").ClickAsync();
        await Assertions.Expect(above).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        await Assertions.Expect(description).ToHaveValueAsync("typed");
        await search.FillAsync("");
        await Assertions.Expect(above).ToBeVisibleAsync();
        await page.SetViewportSizeAsync(1280, 900);
        await Assertions.Expect(above).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(above).ToHaveAccessibleDescriptionAsync("Save or cancel the other row first");

        // The green of a row under the mouse must not cover the tint.
        async Task HasTintAsync(string color)
        {
            await Assertions.Expect(rowInEdit).ToHaveCSSAsync("background-color", color);
            await rowInEdit.Locator("td:nth-child(6)").HoverAsync();
            await Assertions.Expect(page.Locator($"{Table} tr.row-in-edit:hover")).ToHaveCSSAsync("background-color", color);
        }
    }

    [Fact]
    public async Task FailedReload_HidesTheTableAndTheSelection_AndAGoodOneBringsThePageBack()
    {
        await SeedAsync([.. Enumerable.Range(1, 25).Select(number => Hotstring($"row{number:00}"))]);
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator grid = page.Locator(Table), rows = page.Locator($"{Table} tbody tr"), pager = page.Locator($"{Table} .mud-table-pagination");
        ILocator alert = page.Locator(".desktop-branch .mud-alert"), clear = page.Locator(".desktop-branch button.clear-filters");
        ILocator delete = page.Locator(".desktop-branch button.bulk-delete-hotstrings");
        ILocator description = page.Locator($"{EditRow} [data-test=\"description-input\"]");
        ILocator next = pager.GetByRole(AriaRole.Button, new() { Name = "Next page" });
        await page.Locator($"{Table} thead .column-header", new() { HasTextString = "Trigger" }).Locator(".sortable-column-header").ClickAsync();
        await Assertions.Expect(rows.First).ToContainTextAsync("row01");
        await next.ClickAsync();
        await Assertions.Expect(rows.First).ToContainTextAsync("row11");
        await next.ClickAsync();
        string[] lastPage = ["row21", "row22", "row23", "row24", "row25"];
        await Assertions.Expect(rows).ToContainTextAsync(lastPage);

        bool fails = true;
        await page.RouteAsync(url => url.Contains("/api/v1/hotstrings?", StringComparison.OrdinalIgnoreCase),
            route => fails ? route.FulfillAsync(ApiAnswer.Refused) : route.ContinueAsync());
        Task ReloadAsync(bool fail)
        {
            fails = fail;
            return page.ClickAsync("button.reload-hotstrings");
        }

        await rows.First.Locator("input[type=checkbox]").CheckAsync();
        await Assertions.Expect(delete).ToHaveTextAsync("Delete 1 selected");
        await ReloadAsync(fail: true);
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await Assertions.Expect(pager).ToBeHiddenAsync();
        await Assertions.Expect(delete).ToHaveCountAsync(0);
        await Assertions.Expect(clear).ToHaveCountAsync(0);

        await ReloadAsync(fail: false);
        await Assertions.Expect(alert).ToHaveCountAsync(0);
        await Assertions.Expect(rows).ToContainTextAsync(lastPage);
        await Assertions.Expect(pager).ToContainTextAsync("21-25 of 25");
        await Assertions.Expect(delete).ToHaveCountAsync(0);

        await ReloadAsync(fail: true);
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await using (AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope())
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Hotstrings.Where(hotstring => lastPage.Contains(hotstring.Trigger)).ExecuteDeleteAsync();
        }

        await ReloadAsync(fail: false);
        await Assertions.Expect(pager).ToContainTextAsync("1-10 of 20");
        await Assertions.Expect(rows.First).ToContainTextAsync("row01");

        await Button(page, "Edit row02").ClickAsync();
        await description.FillAsync("typed");
        await ReloadAsync(fail: true);
        await Assertions.Expect(alert).ToBeVisibleAsync();
        await Assertions.Expect(rows).ToHaveCountAsync(1);
        await Assertions.Expect(description).ToBeVisibleAsync();
        await Assertions.Expect(description).ToHaveValueAsync("typed");
        await Assertions.Expect(pager).ToBeHiddenAsync();
        await page.ClickAsync($"{EditRow} button.cancel-edit");
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await ReloadAsync(fail: false);
        await Assertions.Expect(rows).ToHaveCountAsync(10);

        // The API refuses a filter of more than 200 characters. The button of that filter is hidden with the table.
        await page.Locator($"{Table} thead .filter-button").First.ClickAsync();
        await page.GetByPlaceholder("Filter value").FillAsync(new string('x', 201));
        await page.GetByRole(AriaRole.Button, new() { Name = "Filter", Exact = true }).ClickAsync();
        await Assertions.Expect(alert).ToContainTextAsync("must be 200 characters or fewer");
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await clear.ClickAsync();
        await Assertions.Expect(alert).ToHaveCountAsync(0);
        await Assertions.Expect(rows).ToHaveCountAsync(10);

        await Button(page, "Edit row02").ClickAsync();
        await description.FillAsync("saved");
        fails = true;
        await page.ClickAsync($"{EditRow} button.commit-edit");
        await Assertions.Expect(grid).ToBeHiddenAsync();
        await Assertions.Expect(Button(page, "Add")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task PhoneList_OpensWithTheKeyboard_AndSelectModeHidesTheArrows()
    {
        string longTrigger = new('w', 50), path = $@"C:\{new string('p', 187)}";
        await SeedAsync([.. Enumerable.Range(1, 10).Select(number => Hotstring($"row{number:00}"))]);
        await SeedAsync(Hotstring(longTrigger, path));
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 375, Height = 900 },
            HasTouch = true,
        });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        const string list = ".mobile-branch .mobile-list";
        ILocator longRow = page.Locator($"{list} tr.mobile-row", new() { HasTextString = longTrigger });
        ILocator opened = page.Locator($"{list} tr.mobile-row-expanded"), pages = page.Locator(".mobile-branch .mud-pagination");
        ILocator details = Button(page, $"Details of {longTrigger}"), arrows = page.Locator($"{list} .toggle-details");
        ILocator add = page.Locator("button.add-hotstring-fab"), import = page.Locator("button.import-hotstring-fab");
        ILocator selected = page.Locator(".mobile-branch [data-test=\"selected-count\"]");

        // The newest hotstring comes first, and the list has two pages.
        await Assertions.Expect(pages).ToBeVisibleAsync();
        await IsOpenAsync(false);
        await details.TapAsync();
        await IsOpenAsync(true);
        (await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - innerWidth")).Should().Be(0, "nothing scrolls sideways");
        await details.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await IsOpenAsync(false);
        await page.Keyboard.PressAsync("Space");
        await IsOpenAsync(true);
        await longRow.Locator("td.replacement-cell").TapAsync();
        await IsOpenAsync(false);

        float table = (await page.Locator(list).BoundingBoxAsync())!.Width;
        (await longRow.Locator("td").First.BoundingBoxAsync())!.Width.Should().BeApproximately(table * 0.51f, table * 0.01f);
        (await longRow.Locator("td").Last.BoundingBoxAsync())!.Width.Should().BeApproximately(44, 0.1f);
        (await page.Locator($"{list} th.replacement-cell").EvaluateAsync<bool>("name => name.scrollWidth <= name.clientWidth"))
            .Should().BeTrue("the name of the column is not cut off");
        ILocator replacement = longRow.Locator("td.replacement-cell");
        await Assertions.Expect(replacement).ToHaveAttributeAsync("title", path);
        (await replacement.EvaluateAsync<int>(
            "cell => { const text = document.createRange(); text.selectNodeContents(cell); return new Set([...text.getClientRects()].map(part => part.top)).size; }"))
            .Should().Be(1, "the replacement has one line");
        foreach (string field in new[] { ".search-hotstrings", ".kind-filter-mobile" })
            await HasSizeAsync(page.Locator($".mobile-branch {field} .mud-input"), table, 40);

        await page.TapAsync("button.toggle-select-mode");
        await Assertions.Expect(arrows).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeHiddenAsync();
        await Assertions.Expect(import).ToBeHiddenAsync();
        await Assertions.Expect(selected).ToHaveAttributeAsync("aria-live", "polite");
        await page.GetByRole(AriaRole.Checkbox, new() { Name = $"Select {longTrigger}" }).TapAsync();
        await Assertions.Expect(selected).ToHaveTextAsync("1 selected");

        // The list goes with a failed load, so its select mode goes too.
        await page.RouteAsync(url => url.Contains("/api/v1/hotstrings?", StringComparison.OrdinalIgnoreCase), route => route.FulfillAsync(ApiAnswer.Refused));
        await page.TapAsync("button.reload-hotstrings-mobile");
        await Assertions.Expect(page.Locator(".mobile-branch .mud-alert")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator(list)).ToHaveCountAsync(0);
        await Assertions.Expect(pages).ToHaveCountAsync(0);
        await Assertions.Expect(add).ToBeVisibleAsync();
        await Assertions.Expect(import).ToBeVisibleAsync();

        async Task IsOpenAsync(bool open)
        {
            await Assertions.Expect(details).ToHaveAttributeAsync("aria-expanded", open ? "true" : "false");
            await Assertions.Expect(opened).ToHaveCountAsync(open ? 1 : 0);
        }
    }

    [Fact]
    public async Task Editor_WithTheKeyboard_ReachesEveryButton_AndGivesTheFocusBack()
    {
        await SeedAsync(Hotstring("brb", "be right back"), Hotstring("ver", ":*:ver::1.0").WithKind(HotstringKind.Raw));
        await using IBrowserContext ctx = await NewContextAsync(1000);
        IPage page = await OpenAsync(ctx);
        ILocator editor = page.Locator(Editor), save = editor.Locator("button.commit-edit"), close = editor.Locator("button.cancel-edit");
        ILocator trigger = editor.Locator("[data-test=\"trigger-input\"]"), definition = editor.GetByLabel("Raw definition");
        ILocator add = Button(page, "Add");

        await add.ClickAsync();
        await Assertions.Expect(trigger).ToBeFocusedAsync();
        List<string> stops = [];
        for (int i = 0; i < 60 && stops.Count(stop => stop == "Close without saving") < 2; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            await page.WaitForFunctionAsync("editor => document.activeElement.closest(editor) !== null", Editor);
            stops.Add(await page.EvaluateAsync<string>(
                "() => document.activeElement.dataset.test ?? document.activeElement.getAttribute('aria-label') ?? document.activeElement.innerText"));
        }

        stops.Should().ContainInOrder("Close without saving", "Save", "trigger-input", "Close without saving");
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(editor).ToBeVisibleAsync();
        await save.ClickAsync();
        await Assertions.Expect(trigger).ToBeFocusedAsync();

        foreach (string name in new[] { "Date & time", "Raw" })
        {
            ILocator kind = editor.Locator(".mud-toggle-item", new() { HasTextString = name });
            await kind.ClickAsync();
            await Assertions.Expect(name == "Raw" ? definition : trigger).ToBeVisibleAsync();
            await Assertions.Expect(kind).ToBeFocusedAsync();
        }

        await close.ClickAsync();
        await Assertions.Expect(add).ToBeFocusedAsync();
        await Button(page, "Edit ver").ClickAsync();
        await Assertions.Expect(definition).ToBeFocusedAsync();
        await close.ClickAsync();
        await Assertions.Expect(Button(page, "Edit ver")).ToBeFocusedAsync();

        await add.ClickAsync();
        await editor.Locator("[data-test=\"replacement-input\"]").FillAsync("text");
        await SaveTriggerAsync("new");
        await Assertions.Expect(Button(page, "Edit new")).ToBeFocusedAsync();

        bool refuses = true;
        await page.RouteAsync(url => url.Contains("/api/v1/hotstrings/", StringComparison.OrdinalIgnoreCase),
            route => refuses && route.Request.Method == "PUT" ? route.FulfillAsync(ApiAnswer.Refused) : route.ContinueAsync());
        await Button(page, "Edit brb").ClickAsync();
        await save.ClickAsync();
        await Assertions.Expect(editor.Locator(".mud-alert-text-error")).ToBeInViewportAsync(new() { Ratio = 1 });
        await Assertions.Expect(save).ToBeFocusedAsync();
        refuses = false;
        await save.ClickAsync();
        await Assertions.Expect(editor).ToHaveCountAsync(0);
        await Assertions.Expect(Button(page, "Edit brb")).ToBeFocusedAsync();

        // The saved hotstring does not match the search any more, so it has no pencil.
        ILocator search = page.Locator(".desktop-branch .search-hotstrings input");
        await search.FillAsync("brb");
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(1);
        await Button(page, "Edit brb").ClickAsync();
        await SaveTriggerAsync("gone");
        await Assertions.Expect(add).ToBeFocusedAsync();
        await search.FillAsync("gone");
        await Assertions.Expect(page.Locator($"{Table} tbody button.delete")).ToHaveCountAsync(1);

        await page.SetViewportSizeAsync(375, 900);
        ILocator opened = page.Locator(".mobile-branch tr.mobile-row-expanded"), edit = Button(page, "Edit");
        await Button(page, "Details of gone").ClickAsync();
        await edit.ClickAsync();
        await close.ClickAsync();
        await Assertions.Expect(edit).ToBeFocusedAsync();
        await edit.ClickAsync();
        await save.ClickAsync();
        await Assertions.Expect(editor).ToHaveCountAsync(0);
        await Assertions.Expect(opened).ToHaveCountAsync(1);
        await Assertions.Expect(edit).ToBeFocusedAsync();
        await edit.ClickAsync();
        await SaveTriggerAsync("other");
        await Assertions.Expect(Button(page, "Add hotstring")).ToBeFocusedAsync();
        await Button(page, "Add hotstring").ClickAsync();
        await close.ClickAsync();
        await Assertions.Expect(Button(page, "Add hotstring")).ToBeFocusedAsync();

        async Task SaveTriggerAsync(string text)
        {
            await trigger.FillAsync(text);
            await save.ClickAsync();
            await Assertions.Expect(editor).ToHaveCountAsync(0);
        }
    }

    [Theory]
    [InlineData(false, 900)]
    [InlineData(false, 375)]
    [InlineData(true, 375)]
    public async Task NarrowWindow_DuringAnEdit_ResumesTheTypedText(bool newRow, int width)
    {
        string trigger = newRow ? "new" : "brb";
        await SeedAsync(Hotstring("brb", "be right back"), Hotstring("omw", "on my way"));
        await using IBrowserContext ctx = await NewContextAsync(1440);
        IPage page = await OpenAsync(ctx);
        ILocator rowInEdit = page.Locator($"{Table} tr.row-in-edit"), editor = page.Locator(Editor), bar = page.Locator(".resume-edit");
        ILocator resume = Button(page, "Resume edit"), details = Button(page, $"Details of {trigger}");
        ILocator close = editor.Locator("button.cancel-edit"), editorText = editor.Locator("[data-test=\"replacement-input\"]");
        ILocator triggerInRow = rowInEdit.GetByLabel("Trigger"), textInRow = rowInEdit.GetByLabel("Replacement");
        ILocator storedText = page.Locator(".mobile-branch tr.mobile-row", new() { HasTextString = trigger }).Locator("td.replacement-cell");
        Task SetWidthAsync(int pixels) => page.SetViewportSizeAsync(pixels, 900);

        await Button(page, newRow ? "Add" : "Edit brb").ClickAsync();
        await triggerInRow.FillAsync(trigger);
        await textInRow.FillAsync("typed text");
        await rowInEdit.Locator("button.promote-edit").ClickAsync();
        await close.ClickAsync();
        await Assertions.Expect(rowInEdit.Locator("button.promote-edit")).ToBeFocusedAsync();
        await Assertions.Expect(textInRow).ToHaveValueAsync("typed text");
        await Assertions.Expect(bar).ToBeHiddenAsync();

        await SetWidthAsync(width);
        await Assertions.Expect(bar.Locator("p")).ToHaveTextAsync(newRow ? "You are adding a hotstring." : "You are editing \"brb\".");
        await Assertions.Expect(bar).ToHaveCSSAsync("background-color", newRow ? "rgba(106, 168, 79, 0.1)" : "rgba(59, 143, 194, 0.09)");
        await Assertions.Expect(Button(page, "Add hotstring")).ToBeEnabledAsync();
        await SetWidthAsync(1440);
        await Assertions.Expect(bar).ToBeHiddenAsync();
        await Assertions.Expect(textInRow).ToHaveValueAsync("typed text");
        await SetWidthAsync(width);

        await page.Locator(".mobile-branch .search-hotstrings input").FillAsync(trigger);
        await Assertions.Expect(page.Locator(".mobile-branch tr.mobile-row")).ToHaveCountAsync(newRow ? 0 : 1);
        await resume.ClickAsync();
        await Assertions.Expect(editorText).ToHaveValueAsync("typed text");
        await editor.Locator("button.commit-edit").ClickAsync();
        await Assertions.Expect(bar).ToHaveCountAsync(0);
        await Assertions.Expect(storedText).ToHaveTextAsync("typed text");
        await Assertions.Expect(details).ToBeFocusedAsync();
        await SetWidthAsync(1440);
        await Assertions.Expect(rowInEdit).ToHaveCountAsync(0);
        if (newRow)
            return;

        // Edit in the list opens the same draft, and not a second copy of the hotstring.
        await EditInTheRowAsync("brb");
        await details.ClickAsync();
        await Button(page, "Edit").ClickAsync();
        await CloseWithoutSavingAsync();
        await details.ClickAsync();
        await EditInTheRowAsync("brb");
        await resume.ClickAsync();
        await CloseWithoutSavingAsync();
        await Assertions.Expect(details).ToBeFocusedAsync();

        // Select mode hides the arrows and the round Add button, so it must end here.
        await EditInTheRowAsync("brb");
        await Button(page, "Select hotstrings").ClickAsync();
        await resume.ClickAsync();
        await CloseWithoutSavingAsync();
        await Assertions.Expect(details).ToBeFocusedAsync();

        await EditInTheRowAsync("");
        await Assertions.Expect(bar.Locator("p")).ToHaveTextAsync("You are editing a hotstring.");
        await SetWidthAsync(1440);
        await triggerInRow.FillAsync(new string('W', 50));
        await SetWidthAsync(width);
        await Assertions.Expect(bar).ToBeVisibleAsync();
        (await page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - innerWidth")).Should().Be(0, "nothing scrolls sideways");

        async Task EditInTheRowAsync(string text)
        {
            await SetWidthAsync(1440);
            await Button(page, "Edit brb").ClickAsync();
            await triggerInRow.FillAsync(text);
            await textInRow.FillAsync("never stored");
            await SetWidthAsync(width);
        }

        async Task CloseWithoutSavingAsync()
        {
            await Assertions.Expect(editorText).ToHaveValueAsync("never stored");
            await close.ClickAsync();
            await Assertions.Expect(editor).ToHaveCountAsync(0);
            await Assertions.Expect(bar).ToHaveCountAsync(0);
            await Assertions.Expect(storedText).ToHaveTextAsync("typed text");
        }
    }

    // Only a button that shows has a role, so this finds the one for the width of the window.
    private static ILocator Button(IPage page, string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static async Task HasSizeAsync(ILocator element, float width, float height)
    {
        LocatorBoundingBoxResult box = (await element.BoundingBoxAsync())!;
        box.Width.Should().BeApproximately(width, 0.1f);
        box.Height.Should().BeApproximately(height, 0.1f);
    }

    private static Task<string> ColorOfAsync(IPage page, string variable) => page.EvaluateAsync<string>(ColorOfVariable, variable);

    private static ILocator Row(IPage page, string trigger) =>
        page.Locator($"{Table} tbody tr", new() { Has = page.GetByText(trigger, new() { Exact = true }) });

    private static HotstringBuilder Hotstring(string trigger, string replacement = "by the way") =>
        new HotstringBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithTrigger(trigger).WithReplacement(replacement)
            .WithTriggerInsideWord(false);

    private async Task SeedAsync(params HotstringBuilder[] hotstrings)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Hotstrings.AddRange(hotstrings.Select(hotstring => hotstring.Build()));
        await db.SaveChangesAsync();
    }

    private Task<IBrowserContext> NewContextAsync(int width) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = 900 } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings");
        await page.Locator($"{Table} button.delete").First.WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }
}
