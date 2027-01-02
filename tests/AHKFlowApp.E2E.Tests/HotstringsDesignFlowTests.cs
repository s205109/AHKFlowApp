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
            foreach (ILocator button in await buttons.AllAsync())
            {
                double[] area = await TouchArea.OfAsync(button);
                // The script walks in steps of 0.25px, and beside this area the area of the next button starts.
                area.Should().OnlyContain(side => side >= 43.5, "a finger needs 44 by 44px, and this area is {0} by {1}px", area[0], area[1]);
            }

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

        await pencil.ClickAsync();
        await description.FillAsync("saved in the row");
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
        await page.SetViewportSizeAsync(1280, 900);
        await Assertions.Expect(above).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(above).ToHaveAccessibleDescriptionAsync("Save or cancel the other row first");

        // The green of a row under the mouse must not cover the tint.
        async Task HasTintAsync(string color)
        {
            await Assertions.Expect(rowInEdit).ToHaveCSSAsync("background-color", color);
            await rowInEdit.Locator("td:nth-child(6)").HoverAsync();
            await page.WaitForTimeoutAsync(400);
            await Assertions.Expect(rowInEdit).ToHaveCSSAsync("background-color", color);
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
