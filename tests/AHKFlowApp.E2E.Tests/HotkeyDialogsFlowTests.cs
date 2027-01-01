using AHKFlowApp.E2E.Tests.Fixtures;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Xunit;
using Hotkey = AHKFlowApp.Domain.Entities.Hotkey;

namespace AHKFlowApp.E2E.Tests;

/// <summary>
/// Backlog 274. The place of the focus, the Tab order and the look of the editor and the history of a hotkey. Only a
/// browser can prove those.
/// </summary>
[Collection(E2ECollectionB.Name)]
public sealed class HotkeyDialogsFlowTests(StackFixtureB fixture) : IAsyncLifetime
{
    private const string Editor = ".hotkey-edit-dialog";
    private const string Key = Editor + " input[data-test=\"key-picker\"]";
    private const string OpenList = ".mud-popover-open .mud-list-item";

    // The left side of a checkbox is that of its drawn box, which starts 3px inside its icon.
    private const string MeasureEditor =
        """
        () => {
            const all = selector => [...document.querySelectorAll('.hotkey-edit-dialog ' + selector)].map(e => e.getBoundingClientRect());
            const body = document.querySelector('.edit-dialog-body');
            return {
                fieldLefts: all('.mud-input-outlined').map(r => r.left),
                fieldWidths: all('.mud-input-outlined').map(r => r.width),
                checkboxLefts: all('.form-checks').map((_, i) => document.querySelectorAll('.hotkey-edit-dialog .form-checks')[i])
                    .filter(group => group.querySelector('.mud-checkbox'))
                    .map(group => group.querySelector('.mud-checkbox svg').getBoundingClientRect().left + 3),
                tileTops: [...new Set(all('.radio-tiles .mud-radio').map(r => r.top))],
                tileHeights: all('.radio-tiles .mud-radio').map(r => r.height),
                arrowToTitle: all('h2')[0].left - all('.cancel-edit')[0].right,
                saveRight: all('.commit-edit')[0].right,
                sideways: body.scrollWidth - body.clientWidth + document.documentElement.scrollWidth - innerWidth,
            };
        }
        """;

    private sealed class EditorMetrics
    {
        public double[] FieldLefts { get; init; } = [];

        public double[] FieldWidths { get; init; } = [];

        public double[] CheckboxLefts { get; init; } = [];

        public double[] TileTops { get; init; } = [];

        public double[] TileHeights { get; init; } = [];

        public double ArrowToTitle { get; init; }

        public double SaveRight { get; init; }

        public double Sideways { get; init; }
    }

    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(1440, "light", false, 360, 720, 1)]
    [InlineData(375, "dark", true, 20, 335, 3)]
    public async Task Editor_IsOneColumnOnTheColorOfThePage(int width, string theme, bool touch, double left, double fieldWidth, int linesOfTiles)
    {
        await SeedAsync("First", "F1");
        await using IBrowserContext ctx = await NewContextAsync(width, 700, touch);
        IPage page = await OpenAsync(ctx);
        await PageTheme.UseAsync(page, theme);
        await OpenNewAsync(page);
        await page.ClickAsync("[data-test=\"action-kind-Run\"]");

        EditorMetrics editor = await page.EvaluateAsync<EditorMetrics>(MeasureEditor);
        editor.Sideways.Should().Be(0);
        editor.FieldLefts.Should().HaveCount(5).And.OnlyContain(x => Math.Abs(x - left) < 0.5);
        editor.FieldWidths.Should().OnlyContain(x => Math.Abs(x - fieldWidth) < 0.5);
        editor.CheckboxLefts.Should().HaveCount(2).And.OnlyContain(x => Math.Abs(x - left) < 0.5);
        editor.TileTops.Should().HaveCount(linesOfTiles);
        editor.TileHeights.Should().OnlyContain(height => Math.Abs(height - (touch ? 44 : 40)) < 0.5);
        editor.ArrowToTitle.Should().BeApproximately(10, 0.5);
        editor.SaveRight.Should().BeApproximately(left + fieldWidth, 0.5);
        (await TouchArea.OfAsync(page.Locator("button.cancel-edit"))).Should().OnlyContain(side => Math.Abs(side - (touch ? 44 : 36)) < 1);

        await page.Locator(".edit-dialog-body").EvaluateAsync("body => body.scrollTo(0, body.scrollHeight)");
        (await page.Locator($"{Editor} .dialog-title-row").BoundingBoxAsync())!.Y.Should().Be(0, "the title row stays in place");

        ILocator label = page.Locator($"{Editor} .mud-input-label-outlined", new() { HasTextString = "Target kind" });
        string pageColor = await page.EvaluateAsync<string>("() => getComputedStyle(document.body).backgroundColor");
        await Assertions.Expect(page.Locator(Editor)).ToHaveCSSAsync("background-color", pageColor);
        await Assertions.Expect(label).ToHaveCSSAsync("background-color", pageColor);
        (await RenderedContrast.OfAsync(label)).Should().BeGreaterThanOrEqualTo(4.5);
        ILocator chosen = page.Locator(".radio-tiles .mud-radio", new() { HasTextString = "Run" });
        (await RenderedContrast.OfAsync(chosen)).Should().BeGreaterThanOrEqualTo(4.5);

        await page.ClickAsync("[data-test=\"action-kind-SendKeys\"]");
        // The four boxes of a group need 333px, so they fit at 375px and wrap at 320px.
        await ExpectModifiersAsync(page, lines: 1, right: left + fieldWidth);
        await page.SetViewportSizeAsync(320, 700);
        await ExpectModifiersAsync(page, lines: 2, right: 300);
    }

    private static async Task ExpectModifiersAsync(IPage page, int lines, double right)
    {
        foreach (string name in (string[])["Modifiers", "Modifiers to press"])
        {
            double[][] boxes = await page.GetByRole(AriaRole.Group, new() { Name = name, Exact = true }).EvaluateAsync<double[][]>(
                "group => [...group.querySelectorAll('.mud-checkbox')].map(e => e.getBoundingClientRect()).map(r => [r.top, r.right])");
            boxes.Should().HaveCount(4).And.OnlyContain(box => box[1] <= right + 0.5, name);
            boxes.Select(box => box[0]).Distinct().Should().HaveCount(lines, name);
        }
    }

    [Fact]
    public async Task Editor_WithTheKeyboard_ReachesEveryButton_AndChoosesAnAction()
    {
        await SeedAsync("First", "F1");
        await using IBrowserContext ctx = await NewContextAsync(1440, 900);
        IPage page = await OpenAsync(ctx);

        // Enter stays down for a moment, as under a finger, because Key opens its list when Enter goes up in it.
        await page.Locator("button.add-hotkey").PressAsync("Enter", new() { Delay = 500 });
        await WaitUntilOpenAsync(page.Locator(Editor));
        ILocator key = page.Locator(Key);
        ILocator list = page.Locator(OpenList);
        ILocator editor = page.Locator(Editor);

        await Assertions.Expect(key).ToBeFocusedAsync();
        await Assertions.Expect(list).ToHaveCountAsync(0);
        await Assertions.Expect(page.GetByRole(AriaRole.Dialog, new() { Name = "New hotkey", Exact = true })).ToBeVisibleAsync();

        await Assertions.Expect(page.GetByRole(AriaRole.Group, new() { Name = "Modifiers", Exact = true }).GetByRole(AriaRole.Checkbox)).ToHaveCountAsync(4);

        List<string> stops = [];
        for (int i = 0; i < 15; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            stops.Add(await page.EvaluateAsync<string>(
                "() => document.activeElement.dataset.test ?? document.activeElement.getAttribute('aria-label') ?? document.activeElement.innerText"));
        }

        stops.Should().ContainInOrder("win-checkbox", "action-kind-SendText", "text-input", "category-select", "Close without saving", "Save", "key-picker");
        stops.Should().ContainSingle(stop => stop.StartsWith("action-kind-"));

        await page.FocusAsync("[data-test=\"action-kind-SendText\"]");
        await page.Keyboard.PressAsync("ArrowRight");
        await page.Keyboard.PressAsync("ArrowRight");
        ILocator run = page.GetByRole(AriaRole.Radiogroup, new() { Name = "Action" }).GetByRole(AriaRole.Radio, new() { Name = "Run" });
        await Assertions.Expect(run).ToBeFocusedAsync();
        await Assertions.Expect(page.Locator("[data-test=\"run-panel\"]")).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Backspace");
        await Assertions.Expect(page.Locator(".radio-tiles .mud-radio", new() { HasTextString = "Run" }).Locator(".mud-checked")).ToHaveCountAsync(1);
        await Assertions.Expect(run).ToBeCheckedAsync();

        await key.ClickAsync();
        await Assertions.Expect(list.First).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(list).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Escape");
        await page.Keyboard.TypeAsync("F1");
        await Assertions.Expect(list.First).ToBeVisibleAsync();
        await Assertions.Expect(editor).ToBeVisibleAsync();

        await page.ClickAsync("button.cancel-edit");
        await Assertions.Expect(editor).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("button.add-hotkey")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task FailedSave_GoesToTheFirstMessage_AndACorrectedTargetKeepsTheFocus()
    {
        await SeedAsync("First", "F1");
        await using IBrowserContext ctx = await NewContextAsync(1280, 450);
        IPage page = await OpenAsync(ctx);
        await OpenNewAsync(page);
        ILocator key = page.Locator(Key);
        ILocator description = page.Locator($"{Editor} input[data-test=\"description-input\"]");
        ILocator save = page.Locator($"{Editor} button.commit-edit");
        Task ScrollAsync(string to) => page.Locator(".edit-dialog-body").EvaluateAsync($"body => body.scrollTo(0, {to})");

        await ScrollAsync("body.scrollHeight");
        await save.ClickAsync();
        await Assertions.Expect(key).ToBeFocusedAsync();
        await Assertions.Expect(key).ToBeInViewportAsync(new() { Ratio = 1 });
        await Assertions.Expect(page.Locator(OpenList)).ToHaveCountAsync(0);

        await page.Keyboard.TypeAsync("F7");
        await page.Keyboard.PressAsync("Tab");
        await page.ClickAsync("[data-test=\"action-kind-Run\"]");
        ILocator target = page.Locator($"{Editor} input[data-test=\"run-target-input\"]");
        await target.FillAsync(@"C:\Users\jane\Documents");
        await page.ClickAsync("[data-test=\"use-userprofile\"]");
        await Assertions.Expect(target).ToBeFocusedAsync();
        await Assertions.Expect(target).ToHaveValueAsync(@"%USERPROFILE%\Documents");

        await ScrollAsync("0");
        await save.ClickAsync();
        await Assertions.Expect(description).ToBeFocusedAsync();
        await Assertions.Expect(page.GetByText("Description is required")).ToBeInViewportAsync(new() { Ratio = 1 });
        await Assertions.Expect(page.GetByText("Description is required")).ToHaveCSSAsync("color", "rgb(140, 58, 58)");

        (int status, string body) = (400, """{"errors":{"RunTargetKind":["Refused by the API"]}}""");
        await page.RouteAsync(url => url.EndsWith("/api/v1/hotkeys", StringComparison.OrdinalIgnoreCase), route => route.Request.Method == "POST"
            ? route.FulfillAsync(new()
            {
                Status = status,
                Body = body,
                ContentType = "application/problem+json",
                Headers = new Dictionary<string, string> { ["access-control-allow-origin"] = "*" },
            })
            : route.ContinueAsync());
        await description.FillAsync("Without a field");
        await page.Locator($"{Editor} .mud-input-control", new() { HasTextString = "Target kind" }).Last.ClickAsync();
        await page.Locator(OpenList, new() { HasTextString = "Folder" }).ClickAsync();

        // A select with a value hides its input, so the focus goes to the box that the owner sees.
        await ScrollAsync("0");
        await save.ClickAsync();
        await Assertions.Expect(page.Locator($"{Editor} .mud-input-control", new() { HasTextString = "Target kind" }).Last
            .Locator("[tabindex=\"0\"]")).ToBeFocusedAsync();
        await Assertions.Expect(page.GetByText("Refused by the API")).ToBeInViewportAsync(new() { Ratio = 1 });

        (status, body) = (404, "{}");
        await ScrollAsync("0");
        await save.ClickAsync();
        await Assertions.Expect(page.Locator($"{Editor} .mud-alert-text-error")).ToBeInViewportAsync(new() { Ratio = 1 });
        await Assertions.Expect(save).ToBeFocusedAsync();
    }

    [Fact]
    public async Task History_OpensOnTheNewestVersion_AndClosesWithTheKeyboard()
    {
        Guid id = await SeedAsync("First", "F1");
        using HttpClient client = fixture.Api.CreateClient();
        (await client.DeleteAsync($"/api/v1/hotkeys/{id}")).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/v1/hotkeys/{id}/restore", null)).EnsureSuccessStatusCode();
        await using IBrowserContext ctx = await NewContextAsync(1280, 900);
        IPage page = await OpenAsync(ctx);
        ILocator opener = page.Locator("button.show-history");
        await opener.ClickAsync();
        ILocator history = page.GetByRole(AriaRole.Dialog, new() { Name = "History", Exact = true });
        ILocator versions = page.Locator("button.history-version");
        await WaitUntilOpenAsync(history);

        await Assertions.Expect(page.Locator("button.revert-version")).ToBeEnabledAsync();
        await Assertions.Expect(versions).ToHaveCountAsync(2);
        await Assertions.Expect(versions.First).ToHaveAttributeAsync("aria-pressed", "true");
        await Assertions.Expect(versions.Last).ToHaveAttributeAsync("aria-pressed", "false");
        (await history.BoundingBoxAsync())!.Width.Should().BeApproximately(660f, 0.5f);
        (await RenderedContrast.OfAsync(versions.First)).Should().BeGreaterThanOrEqualTo(4.5);

        // Close, two versions, Revert, and then Close again.
        for (int i = 0; i < 5; i++)
            await page.Keyboard.PressAsync("Tab");
        await Assertions.Expect(page.Locator("button.close-history")).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(history).ToHaveCountAsync(0);
        await Assertions.Expect(opener).ToBeFocusedAsync();

        // A refused Revert turns its own button off and on again. Escape works only while the focus is in the dialog.
        await page.RouteAsync(url => url.EndsWith("/revert", StringComparison.OrdinalIgnoreCase), route => route.Request.Method == "POST"
            ? route.FulfillAsync(new() { Status = 404, Headers = new Dictionary<string, string> { ["access-control-allow-origin"] = "*" } })
            : route.ContinueAsync());
        await opener.ClickAsync();
        await WaitUntilOpenAsync(history);
        await page.Locator("button.revert-version").ClickAsync();
        await Assertions.Expect(page.GetByText("That item was not found.")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("button.revert-version")).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(history).ToHaveCountAsync(0);
    }

    private async Task<Guid> SeedAsync(string description, string key)
    {
        await using AsyncServiceScope scope = fixture.Api.Services.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Hotkey hotkey = new HotkeyBuilder().WithOwner(TestAuthHandler.TestOwnerOid).WithDescription(description).WithKey(key).WithRun("notepad.exe").Build();
        db.Hotkeys.Add(hotkey);
        await db.SaveChangesAsync();
        return hotkey.Id;
    }

    private Task<IBrowserContext> NewContextAsync(int width, int height, bool touch = false) =>
        fixture.Browser.NewContextAsync(new() { ViewportSize = new() { Width = width, Height = height }, HasTouch = touch });

    private async Task<IPage> OpenAsync(IBrowserContext ctx)
    {
        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        await page.Locator("tbody tr:visible", new() { HasTextString = "First" }).WaitForAsync();
        await page.EvaluateAsync("() => document.fonts.ready.then(() => true)");
        return page;
    }

    private static async Task OpenNewAsync(IPage page)
    {
        await page.Locator("button.add-hotkey:visible, button.add-hotkey-fab:visible").First.ClickAsync();
        await WaitUntilOpenAsync(page.Locator(Editor));
    }

    // A dialog grows while it opens, and a measurement halfway is wrong.
    private static async Task WaitUntilOpenAsync(ILocator dialog)
    {
        await dialog.WaitForAsync();
        await dialog.EvaluateAsync("dialog => Promise.allSettled(dialog.getAnimations().map(a => a.finished)).then(() => true)");
    }
}
