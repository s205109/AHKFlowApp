using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 244. The category chips sit above the grid and can arrive after its rows. They took up
/// no space until then, so the grid jumped down under the owner's pointer when they appeared.
/// </summary>
[Collection(E2ECollectionB.Name)]
public sealed class CategoryChipsLayoutFlowTests(StackFixtureB fixture) : IAsyncLifetime
{
    // 960 px is the narrowest window that shows the grid. The 8 default categories and the 2 extra
    // ones do not fit on one line there, so a fix that keeps space for only one line fails here too.
    private static readonly BrowserNewContextOptions NarrowDesktopViewport = new()
    {
        ViewportSize = new ViewportSize { Width = 960, Height = 800 },
    };

    public Task InitializeAsync() =>
        fixture.ResetDataAsync();

    public Task DisposeAsync() =>
        Task.CompletedTask;

    [Theory]
    [InlineData("hotstrings")]
    [InlineData("hotkeys")]
    public async Task Grid_WhenTheCategoriesArriveAfterTheRows_StaysInPlace(string path)
    {
        await SeedOneRowPerPageAsync();
        await SeedExtraCategoriesAsync();

        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(NarrowDesktopViewport);

        TaskCompletionSource letCategoriesThrough = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await ctx.RouteAsync("**/api/v1/categories*", async route =>
        {
            await letCategoriesThrough.Task;
            await route.ContinueAsync();
        });

        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/{path}");
        ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "layout row" });
        await row.WaitForAsync();
        ILocator chips = page.Locator(".desktop-branch .mud-chipset");
        (await chips.CountAsync()).Should().Be(0, "the categories are still held back, or this test proves nothing");
        float before = await ReadTopAsync(row);

        letCategoriesThrough.SetResult();
        await chips.WaitForAsync();
        float after = await ReadTopAsync(row);

        after.Should().Be(before, "the grid must not move when the category chips appear above it");
    }

    // The strip never grows, so the chips that do not fit must scroll. The test turns the wheel
    // sideways, because a Playwright click or ScrollIntoViewIfNeededAsync scrolls by script. That
    // also works with overflow-x: hidden, where an owner with a mouse cannot reach the last chips.
    [Fact]
    public async Task CategoryChips_WhenTheyDoNotFit_ScrollSidewaysWithTheWheel()
    {
        await SeedExtraCategoriesAsync();

        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(NarrowDesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotstrings", "/api/v1/categories");
        ILocator strip = page.Locator(".desktop-branch .category-filter-strip");
        ILocator lastChip = strip.Locator(".mud-chip").Last;
        await lastChip.WaitForAsync();
        await Assertions.Expect(lastChip).Not.ToBeInViewportAsync();

        await strip.HoverAsync();
        await page.Mouse.WheelAsync(2000, 0);

        await Assertions.Expect(lastChip).ToBeInViewportAsync(new() { Ratio = 0.9f });
    }

    private static async Task<float> ReadTopAsync(ILocator row)
    {
        LocatorBoundingBoxResult box = await row.BoundingBoxAsync()
            ?? throw new InvalidOperationException("The grid row is not visible.");
        return box.Y;
    }

    // The default categories alone fit on one line beside the menu (backlog 253). Both names sort
    // after the last default one, so the last chip is one of these.
    private async Task SeedExtraCategoriesAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (string name in new[] { "Writing helpers", "Zoom meetings" })
        {
            db.Categories.Add(new CategoryBuilder()
                .WithOwner(TestAuthHandler.TestOwnerOid)
                .Named(name)
                .Build());
        }

        await db.SaveChangesAsync();
    }

    private async Task SeedOneRowPerPageAsync()
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // No default category seed: the API gives every owner those on the first list call.
        db.Hotstrings.Add(new HotstringBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid)
            .WithTrigger("btw")
            .WithReplacement("layout row")
            .Build());
        db.Hotkeys.Add(new HotkeyBuilder()
            .WithOwner(TestAuthHandler.TestOwnerOid)
            .WithDescription("layout row")
            .WithKey("F1")
            .Build());

        await db.SaveChangesAsync();
    }
}
