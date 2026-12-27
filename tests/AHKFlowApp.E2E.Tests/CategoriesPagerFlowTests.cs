using AHKFlowApp.Domain.Constants;
using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 256. MudBlazor keeps the pager of a table on one line. In a narrow window its buttons then
/// stuck out, and the whole page scrolled sideways. Only a browser lays out the pager.
/// </summary>
[Collection(E2ECollectionC.Name)]
public sealed class CategoriesPagerFlowTests(StackFixtureC fixture) : IAsyncLifetime
{
    // Three pages of 10 rows, so each of the four buttons has a page to go to.
    private const int CategoryCount = 25;

    // The parts of the pager that stick out of the table. One script reads them all, because the rows can
    // change between two calls.
    private const string PartsOutsideTheTable =
        """
        table => {
            const box = table.getBoundingClientRect();
            const parts = table.querySelectorAll('.mud-table-pagination-toolbar > *, .mud-table-pagination-actions button');
            return [...parts].filter(part => {
                const p = part.getBoundingClientRect();
                return p.width > 0 && (p.left < box.left || p.right > box.right || p.bottom > box.bottom);
            }).map(part => part.getAttribute('aria-label') ?? part.innerText);
        }
        """;

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Pager_InANarrowWindow_FitsAndEveryButtonWorks()
    {
        await SeedCategoriesAsync();
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1440, Height = 900 },
        });
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/categories", "/api/v1/categories");
        ILocator pager = page.Locator(".mud-table-pagination-toolbar");
        await Assertions.Expect(pager).ToContainTextAsync("1-10 of 25");

        // In a wide window the pager stays as it was: on one line.
        (await pager.EvaluateAsync<double>("el => el.getBoundingClientRect().height"))
            .Should().Be(52, "the height of the pager in a window of 1440px");

        // 600px is the narrowest window with the menu beside the page. With 8 categories, 729 and 612px were
        // the widest windows that scrolled sideways. The page space of backlog 255 makes them 733 and 616px.
        await AssertPagerFitsAsync(page, pager, menuWidth: 189, 600, 601, 640, 680, 729, 733, 768);

        await page.Locator("header button.drawer-toggle").ClickAsync();
        await AssertPagerFitsAsync(page, pager, menuWidth: 72, 600, 601, 612, 616, 640, 680, 768);

        // Phones, up to the widest one of 599px. In a window of 416px or less MudBlazor wraps the pager itself.
        foreach (int width in new[] { 320, 416, 417, 599 })
        {
            string where = $"in a window of {width}px";
            await page.SetViewportSizeAsync(width, 900);
            await Assertions.Expect(page.Locator(".mud-main-content")).ToHaveCSSAsync("margin-left", "0px");
            await AssertPageFitsAsync(page, where);

            string[] buttons = await page.Locator(".mud-table-pagination-actions button:visible")
                .EvaluateAllAsync<string[]>("buttons => buttons.map(button => button.getAttribute('aria-label'))");
            buttons.Should().Equal(["Previous page", "Next page"], $"a phone shows two buttons {where}");
        }
    }

    private static async Task AssertPagerFitsAsync(IPage page, ILocator pager, int menuWidth, params int[] widths)
    {
        foreach (int width in widths)
        {
            string where = $"in a window of {width}px beside a menu of {menuWidth}px";
            await page.SetViewportSizeAsync(width, 900);
            await Assertions.Expect(page.Locator(".mud-main-content")).ToHaveCSSAsync("margin-left", $"{menuWidth}px");
            await AssertPageFitsAsync(page, $"{where}, at 1-10 of 25");

            // Each click proves that the button works. It does not prove that the button is in view, because
            // Playwright scrolls to it first. So the place is measured on each page of the table.
            foreach ((string button, string rows) in new[]
                { ("Last page", "21-25 of 25"), ("Previous page", "11-20 of 25"), ("Next page", "21-25 of 25"), ("First page", "1-10 of 25") })
            {
                await page.GetByRole(AriaRole.Button, new() { Name = button, Exact = true })
                    .ClickAsync(new() { Timeout = 5000 });
                await Assertions.Expect(pager).ToContainTextAsync(rows);
                await AssertPageFitsAsync(page, $"{where}, at {rows}");
            }
        }
    }

    private static async Task AssertPageFitsAsync(IPage page, string where)
    {
        // clientWidth is the room without a vertical scroll bar. window.innerWidth includes that bar.
        int sideways = await page.EvaluateAsync<int>(
            "document.documentElement.scrollWidth - document.documentElement.clientWidth");
        sideways.Should().BeLessThanOrEqualTo(0, $"the page must not scroll sideways {where}");

        string[] outside = await page.Locator(".mud-table").EvaluateAsync<string[]>(PartsOutsideTheTable);
        outside.Should().BeEmpty($"every part of the pager must stand in the table {where}");
    }

    // The API adds the default categories on the first list call, so this adds only the rest.
    private async Task SeedCategoriesAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        for (int number = DefaultCategories.Names.Count + 1; number <= CategoryCount; number++)
        {
            db.Categories.Add(new CategoryBuilder()
                .WithOwner(TestAuthHandler.TestOwnerOid)
                .Named($"Category {number}")
                .Build());
        }

        await db.SaveChangesAsync();
    }
}
