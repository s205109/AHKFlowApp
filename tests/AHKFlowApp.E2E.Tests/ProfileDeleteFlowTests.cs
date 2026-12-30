using System.Net.Http.Json;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

[Collection(E2ECollectionB.Name)]
public sealed class ProfileDeleteFlowTests(StackFixtureB fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // Backlog 210: a profile delete silently left items applying to no profile, and nothing
    // marked them afterwards.
    [Fact]
    public async Task DeleteProfile_NamesTheCost_ThenMarksTheItemAfterAReload()
    {
        // The hotkey is in the seed so the flow proves the client reads both count fields from
        // the JSON. The page tests stub the client, so they cannot show that.
        using HttpClient client = fixture.Api.CreateClient();
        ProfileDto work = await PostAsync<ProfileDto>(client, "/api/v1/profiles", new CreateProfileDto("Work"));
        (await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto(
            "orphan", "left behind", ProfileIds: [work.Id], AppliesToAllProfiles: false))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync("/api/v1/hotkeys", new CreateHotkeyDto(
            "Left behind", "f16", HotkeyActionKind.Disable, ProfileIds: [work.Id]))).EnsureSuccessStatusCode();

        await using (IBrowserContext ctx = await fixture.Browser.NewContextAsync())
        {
            IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/profiles");

            await page.ClickAsync("button[aria-label=\"Delete Work\"]");

            ILocator dialog = page.Locator("[role=\"dialog\"]");
            await Assertions.Expect(dialog)
                .ToContainTextAsync("1 hotstring and 1 hotkey apply only to this profile.");
            // Scoped to the dialog: the row's own button is named "Delete Work", which also matches.
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();

            await Assertions.Expect(page.Locator(".mud-snackbar"))
                .ToContainTextAsync("Profile deleted. 1 hotstring and 1 hotkey now apply to no profile.");
            // Backlog 262. The warning color of the palette has only 2.9:1 on a light toast.
            (await RenderedContrast.OfAsync(page.Locator(".mud-snackbar-icon"))).Should().BeGreaterThanOrEqualTo(3);
        }

        // The reload is a First page load in a fresh browser context, so the grid reads only
        // stored state. A GotoAsync on the old page also starts the app again, but then the start
        // shares the assertion's 5 s budget. CI run 48201007967 ran out of that budget, and under
        // load the backlog 227 probe saw the grid still loading at 5 s. OpenAsync gives the start
        // its own budget and waits for the hotstrings HTTP 200, so the 5 s below starts after the
        // helper sees that response.
        await using IBrowserContext reloadCtx = await fixture.Browser.NewContextAsync();
        IPage reloaded = await FirstPageLoad.OpenAsync(
            reloadCtx, $"{fixture.Spa.BaseUrl}/hotstrings", "/api/v1/hotstrings");
        await Assertions.Expect(reloaded.Locator("tbody tr:has-text(\"orphan\") .no-profile-chip"))
            .ToHaveTextAsync("No profile");
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
