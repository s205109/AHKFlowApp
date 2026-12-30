using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 265. The look of a field and of a table on Known shortcuts. It depends on which rule wins
/// between design-system.css and MudBlazor's own stylesheet, so only a browser can prove it.
/// </summary>
[Collection(E2ECollectionD.Name)]
public sealed class KnownShortcutsDesignFlowTests(StackFixtureD fixture) : IAsyncLifetime
{
    private const string Search = "input[data-test=\"known-shortcut-search\"]";

    // A bad cell is one whose chip or button ends outside it.
    private const string MeasureTable =
        """
        () => {
            const table = document.querySelector('.desktop-branch table');
            const rows = [...table.querySelectorAll('tbody tr')];
            const right = element => element.getBoundingClientRect().right;
            return {
                overflow: table.parentElement.scrollWidth - table.parentElement.clientWidth,
                badCells: [...table.querySelectorAll('tbody :is(.mud-chip, button)')]
                    .filter(part => right(part) > right(part.closest('td')) || right(part) > innerWidth).length,
                head: table.querySelector('thead tr').getBoundingClientRect().height,
                columns: [...table.querySelectorAll('thead tr:first-child th')].map(cell => Math.round(cell.getBoundingClientRect().width)),
                lowestRow: Math.min(...rows.map(row => row.getBoundingClientRect().height)),
            };
        }
        """;

    // Walks from the center of the button to each side, as long as a finger there still hits it.
    private const string MeasureTouchArea =
        """
        button => {
            const r = button.getBoundingClientRect();
            const [x, y] = [r.left + r.width / 2, r.top + r.height / 2];
            const reach = (dx, dy) => {
                let step = 0;
                while (button.contains(document.elementFromPoint(x + dx * (step + 0.25), y + dy * (step + 0.25)))) step += 0.25;
                return step;
            };
            return [reach(-1, 0) + reach(1, 0), reach(0, -1) + reach(0, 1)];
        }
        """;

    private sealed class TableMetrics
    {
        public double Overflow { get; init; }

        public int BadCells { get; init; }

        public double Head { get; init; }

        public double LowestRow { get; init; }

        public int[] Columns { get; init; } = [];
    }

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // The longest texts that the API takes, without a space. Such a record made the table twice as wide
    // as its panel, and Source and Actions were out of view.
    [Theory]
    [InlineData(1440, 40)]
    [InlineData(960, 45)]
    public async Task Table_WithTheLongestTexts_KeepsEveryColumnInView(int width, int head)
    {
        await SeedLongRecordAsync();
        await using IBrowserContext ctx = await NewContextAsync(width, 900);
        IPage page = await OpenAsync(ctx);

        TableMetrics table = await page.EvaluateAsync<TableMetrics>(MeasureTable);
        table.Head.Should().BeApproximately(head, 0.6);
        table.LowestRow.Should().BeApproximately(45, 0.1);

        // The record stands on a later page of the table.
        await page.FillAsync(Search, "NumpadEnter");
        await Assertions.Expect(page.Locator(".desktop-branch tbody code")).ToHaveTextAsync(["Ctrl+Alt+Shift+Win+NumpadEnter"]);

        table = await page.EvaluateAsync<TableMetrics>(MeasureTable);
        table.Overflow.Should().Be(0, "the table must not scroll sideways");
        table.BadCells.Should().Be(0, "each chip and each button stays inside its cell");

        // A Reload keeps the rows and adds the row with the progress bar, which spans 1000 columns.
        TaskCompletionSource answer = new();
        await page.RouteAsync(url => url.Contains("/api/v1/knownshortcuts", StringComparison.OrdinalIgnoreCase), async route =>
        {
            await answer.Task;
            await route.ContinueAsync();
        });
        await page.ClickAsync("button.reload-known-shortcuts");
        ILocator progress = page.Locator(".desktop-branch .mud-table-loading");
        await Assertions.Expect(progress).ToBeVisibleAsync();
        (await page.EvaluateAsync<TableMetrics>(MeasureTable)).Columns.Should().Equal(table.Columns, "a table that loads keeps its columns");
        answer.SetResult();
        await Assertions.Expect(progress).ToHaveCountAsync(0);
        (await page.EvaluateAsync<TableMetrics>(MeasureTable)).Columns.Should().Equal(table.Columns, "the columns stay after a Reload");

        // So does the row of an empty table.
        await page.FillAsync(Search, "nothing has this text");
        await Assertions.Expect(page.Locator(".desktop-branch tbody code")).ToHaveCountAsync(0);
        (await page.EvaluateAsync<TableMetrics>(MeasureTable)).Columns.Should().Equal(table.Columns, "an empty table keeps its columns");
    }

    [Fact]
    public async Task Fields_HaveABorderARingAndALabel_InBothThemes()
    {
        await using IBrowserContext ctx = await NewContextAsync(1280, 900);
        IPage page = await OpenAsync(ctx);
        await page.ClickAsync("button.add-known-shortcut");
        ILocator boxes = page.Locator(".bordered-field .mud-input-outlined");
        await Assertions.Expect(boxes).ToHaveCountAsync(5);
        ILocator usedBy = page.Locator("input[data-test=\"known-shortcut-usedby-input\"]");
        ILocator field = page.Locator(".bordered-field", new() { Has = usedBy });
        ILocator label = field.Locator(".mud-input-label");
        ILocator border = field.Locator(".mud-input-outlined-border");

        foreach (string theme in new[] { "light", "dark" })
        {
            if (theme == "dark") await page.ClickAsync("header button.dark-mode-toggle");
            await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", theme);
            await page.Mouse.MoveAsync(0, 0);

            for (int i = 0; i < 5; i++)
                (await boxes.Nth(i).BoundingBoxAsync())!.Height.Should().BeApproximately(40, 0.1f, $"field {i}");

            (await RenderedContrast.OfPlaceholderAsync(page.Locator(Search))).Should().BeGreaterThanOrEqualTo(4.5, theme);

            // The field is empty, and its label still stands in the border.
            LocatorBoundingBoxResult box = (await field.Locator(".mud-input").BoundingBoxAsync())!;
            LocatorBoundingBoxResult text = (await label.BoundingBoxAsync())!;
            text.Y.Should().BeLessThan(box.Y);
            (text.Y + text.Height).Should().BeGreaterThan(box.Y);

            await usedBy.FocusAsync();
            await Assertions.Expect(border).ToHaveCSSAsync("outline-style", "solid");
            await Assertions.Expect(border).ToHaveCSSAsync("outline-width", "2px");
            await Assertions.Expect(border).ToHaveCSSAsync("outline-offset", "2px");
            await Assertions.Expect(label).ToHaveCSSAsync(
                "color", theme == "light" ? "rgb(42, 103, 140)" : "rgb(145, 199, 227)");
            (await RenderedContrast.OfAsync(label)).Should().BeGreaterThanOrEqualTo(4.5, theme);
            (await RenderedContrast.RingOfAsync(border)).Should().BeGreaterThanOrEqualTo(3, theme);
            await usedBy.BlurAsync();
        }

        await page.SetViewportSizeAsync(375, 812);
        LocatorBoundingBoxResult panel = (await page.Locator(".mud-paper-outlined").BoundingBoxAsync())!;
        foreach (string key in new[] { "ctrl", "alt", "shift", "win" })
        {
            LocatorBoundingBoxResult check =
                (await page.Locator(".mud-checkbox", new() { Has = page.Locator($"[data-test=\"{key}-checkbox\"]") }).BoundingBoxAsync())!;
            (check.X + check.Width).Should().BeLessThanOrEqualTo(panel.X + panel.Width, key);
        }
    }

    // The kit's own fill for this chip is see-through in dark, and reads 4.2:1 on a row under the mouse.
    [Fact]
    public async Task YoursChip_StaysReadable_AlsoOnARowUnderTheMouse()
    {
        await SeedLongRecordAsync();
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        IPage page = await OpenAsync(ctx);
        await page.FillAsync(Search, "NumpadEnter");
        ILocator yours = page.Locator(".desktop-branch .entity-chip-own");
        ILocator row = page.Locator(".desktop-branch tbody tr", new() { Has = page.Locator(".entity-chip-own") });

        foreach (string theme in new[] { "light", "dark" })
        {
            if (theme == "dark") await page.ClickAsync("header button.dark-mode-toggle");
            await Assertions.Expect(page.Locator("[data-theme]")).ToHaveAttributeAsync("data-theme", theme);
            await page.Mouse.MoveAsync(0, 0);
            string still = await row.EvaluateAsync<string>("row => getComputedStyle(row).backgroundColor");
            (await RenderedContrast.OfAsync(yours)).Should().BeGreaterThanOrEqualTo(4.5, theme);

            await yours.HoverAsync();
            await Assertions.Expect(row).Not.ToHaveCSSAsync("background-color", still);
            (await RenderedContrast.OfAsync(yours)).Should().BeGreaterThanOrEqualTo(4.5, "{0}, under the mouse", theme);
        }
    }

    // MudBlazor's ripple cuts off everything outside its button, and with it the larger touch area.
    [Fact]
    public async Task RowButton_OnATouchScreen_ReactsIn44Pixels_InARowOf45()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 900 },
            HasTouch = true,
        });
        IPage page = await OpenAsync(ctx);
        ILocator button = page.Locator(".desktop-branch .use-action button").Nth(1);

        double[] area = await button.EvaluateAsync<double[]>(MeasureTouchArea);
        area.Should().OnlyContain(side => side >= 44, "a finger needs 44 by 44px, and this area is {0} by {1}px", area[0], area[1]);
        (await button.BoundingBoxAsync())!.Height.Should().BeApproximately(36, 0.1f);
        (await page.EvaluateAsync<TableMetrics>(MeasureTable)).LowestRow.Should().BeApproximately(45, 0.1);
    }

    // app.css gives every ul 32px of padding at the left, and MudPagination is a ul. That pushed the
    // page buttons 16px to the right.
    [Fact]
    public async Task PageButtons_OnAPhone_StandInTheCenterUnderTheCards()
    {
        await using IBrowserContext ctx = await NewContextAsync(375, 812);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        ILocator pager = page.Locator(".mobile-branch .mud-pagination");
        await pager.WaitForAsync();

        // The space at the left of the first button and at the right of the last one, inside the list.
        double[] space = await pager.EvaluateAsync<double[]>(
            """
            pager => {
                const list = pager.closest('.mobile-branch').getBoundingClientRect();
                const items = [...pager.children].map(item => item.getBoundingClientRect());
                return [Math.min(...items.map(i => i.left)) - list.left, list.right - Math.max(...items.map(i => i.right))];
            }
            """);

        space[0].Should().BeApproximately(space[1], 1, "the buttons are centered");
    }

    private Task<IBrowserContext> NewContextAsync(int width, int height) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height } });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/known-shortcuts");
        await page.Locator(".desktop-branch button.ignore-use").First.WaitForAsync();
        return page;
    }

    // HasMaxLength(60) and HasMaxLength(200) in CustomKnownShortcutConfiguration.
    private async Task SeedLongRecordAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.CustomKnownShortcuts.Add(new CustomKnownShortcutBuilder()
            .ForOwner(TestAuthHandler.TestOwnerOid)
            .WithCombination("NumpadEnter", ctrl: true, alt: true, shift: true, win: true)
            .UsedBy(new string('W', 60))
            .Does(new string('d', 200))
            .Build());
        await db.SaveChangesAsync();
    }
}
