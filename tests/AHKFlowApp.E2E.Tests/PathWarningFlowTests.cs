using System.Net.Http.Json;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Enums;
using AHKFlowApp.E2E.Tests.Fixtures;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace AHKFlowApp.E2E.Tests;

[Collection(E2ECollectionC.Name)]
public sealed class PathWarningFlowTests(StackFixtureC fixture) : IAsyncLifetime
{
    // Well above the 959.95 px breakpoint, so the page shows the desktop grid.
    private static readonly BrowserNewContextOptions DesktopViewport = new()
    {
        ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
    };

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // Backlog 239. The inline row is the one surface with the Path warning that no dialog test covers.
    [Fact]
    public async Task InlineRunTarget_WarnsSavesAnyway_AndOneClickCorrectsIt()
    {
        using HttpClient client = fixture.Api.CreateClient();
        HotkeyDto hotkey = await PostAsync<CreateHotkeyDto, HotkeyDto>(client, "/api/v1/hotkeys",
            new CreateHotkeyDto("Open notes", "F17", HotkeyActionKind.Run, RunTarget: "notepad.exe",
                RunTargetKind: RunTargetKind.Application, AppliesToAllProfiles: true));

        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync(DesktopViewport);
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");

        ILocator row = page.Locator(".desktop-branch tbody tr", new() { HasTextString = "Open notes" });
        ILocator editRow = page.Locator(".desktop-branch tr.edit-row");
        ILocator target = editRow.Locator("[data-test=\"run-target-input\"]");
        ILocator warning = editRow.Locator("[data-test=\"path-warning\"]");

        await row.Locator("button.start-edit").ClickAsync();
        await target.FillAsync(@"C:\Users\jane\Documents");
        await Assertions.Expect(warning).ToContainTextAsync("the user folder \"jane\"");

        // The Action column is narrow and its cells do not wrap text. So the words can be there while
        // the box is cut off, and the box can push the Target field out of sight.
        (await warning.EvaluateAsync<bool>(
            """
            box => {
                const cell = box.closest('td').getBoundingClientRect();
                return [box, ...box.querySelectorAll('div, button')]
                    .every(part => part.getBoundingClientRect().right <= cell.right);
            }
            """)).Should().BeTrue("the whole warning must fit in the Action cell");
        (await target.BoundingBoxAsync())!.Width.Should().BeGreaterThan(80, "the owner still has to type");

        // The warning does not block the save.
        await editRow.Locator("button.commit-edit").ClickAsync();
        await page.WaitForSelectorAsync("text=Hotkey updated.");
        await Assertions.Expect(editRow).ToHaveCountAsync(0);
        await Assertions.Expect(row).ToContainTextAsync(@"C:\Users\jane\Documents");

        await row.Locator("button.start-edit").ClickAsync();
        await editRow.Locator("[data-test=\"use-userprofile\"]").ClickAsync();
        await Assertions.Expect(target).ToHaveValueAsync(@"%USERPROFILE%\Documents");
        await Assertions.Expect(warning).ToHaveCountAsync(0);

        await editRow.Locator("button.commit-edit").ClickAsync();
        await Assertions.Expect(editRow).ToHaveCountAsync(0);

        HotkeyDto saved = (await client.GetFromJsonAsync<HotkeyDto>($"/api/v1/hotkeys/{hotkey.Id}"))!;
        saved.RunTarget.Should().Be(@"%USERPROFILE%\Documents");
    }

    private static async Task<TResult> PostAsync<TBody, TResult>(HttpClient client, string path, TBody body)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(path, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TResult>())!;
    }
}
