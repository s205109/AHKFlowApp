using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using Microsoft.Extensions.DependencyInjection;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// The owner's record with the longest texts that the API takes. It has no spaces, so nothing can wrap
/// between words: every modifier on a long key name, 60 characters of UsedBy and 200 of Does.
/// </summary>
internal static class LongKnownShortcut
{
    // HasMaxLength(60) and HasMaxLength(200) in CustomKnownShortcutConfiguration.
    internal static readonly string UsedBy = new('W', 60);

    private static readonly string s_does = new('d', 200);

    internal static async Task SeedAsync(StackFixture fixture)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.CustomKnownShortcuts.Add(new CustomKnownShortcutBuilder()
            .ForOwner(TestAuthHandler.TestOwnerOid)
            .WithCombination("NumpadEnter", ctrl: true, alt: true, shift: true, win: true)
            .UsedBy(UsedBy)
            .Does(s_does)
            .Build());

        await db.SaveChangesAsync();
    }
}
