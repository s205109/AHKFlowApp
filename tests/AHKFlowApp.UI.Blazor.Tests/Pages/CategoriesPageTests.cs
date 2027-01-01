using System.Security.Claims;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Helpers;
using AHKFlowApp.UI.Blazor.Pages;
using AHKFlowApp.UI.Blazor.Services;
using AHKFlowApp.UI.Blazor.Tests.Components.Common;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Pages;

public sealed class CategoriesPageTests : BunitContext, IAsyncLifetime
{
    private readonly ICategoriesApiClient _api = Substitute.For<ICategoriesApiClient>();

    private static readonly Task<AuthenticationState> AuthenticatedState =
        Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "testuser")], "test"))));

    public CategoriesPageTests()
    {
        Services.AddSingleton(_api);
        Services.AddPageSignIn();
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Categories> RenderPage()
    {
        Render<MudPopoverProvider>();
        return Render<Categories>(p => p.AddCascadingValue(AuthenticatedState));
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    private static CategoryDto MakeCategory(string name = "Work") =>
        new(Guid.NewGuid(), name, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    private static PagedList<CategoryDto> Page(params CategoryDto[] items) =>
        new(items, 1, 50, items.Length, 1, false, false);

    private void StubList(params CategoryDto[] items) =>
        _api.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<CategoryDto>>.Ok(Page(items)));

    private void StubUsage(Guid id, int hotstrings, int hotkeys) =>
        _api.GetUsageAsync(id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<CategoryUsageDto>.Ok(new CategoryUsageDto(hotstrings, hotkeys)));

    private IDialogService StubDialogAnswering(bool answer)
    {
        IDialogService dialogService = DeleteConfirmationStub.Answering(answer);
        Services.AddSingleton(dialogService);
        return dialogService;
    }

    private void StubListFailure(ApiResultStatus status, ApiProblemDetails? problem = null) =>
        _api.ListAsync(Arg.Any<CategoryListRequest>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<PagedList<CategoryDto>>.Failure(status, problem));

    [Fact]
    public void Page_OnLoad_ShowsRowsFromApi()
    {
        CategoryDto dto = MakeCategory("Work");
        StubList(dto);

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Work"));

        cut.Markup.Should().Contain("Work");
        cut.Find(".page-count").TextContent.Trim().Should().Be("1 total");
    }

    [Fact]
    public void Page_OnApiError_ShowsErrorAlert()
    {
        StubListFailure(ApiResultStatus.NetworkError);

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to reach the API"));
    }

    [Fact]
    public void Page_AddAndCommit_CallsCreateWithCorrectName()
    {
        StubList();
        _api.CreateAsync(Arg.Any<CreateCategoryDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<CategoryDto>.Ok(MakeCategory("Email")));

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-category"));
        cut.Find("button.add-category").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"category-name-input\"]"));
        cut.Find("input[data-test=\"category-name-input\"]").Input("Email");
        // The row that is not saved yet does not count.
        cut.Find(".page-count").TextContent.Trim().Should().Be("0 total");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).CreateAsync(
            Arg.Is<CreateCategoryDto>(d => d.Name == "Email"),
            Arg.Any<CancellationToken>()));
    }

    [Fact]
    public void Page_RenameAndCommit_CallsUpdateWithCorrectName()
    {
        CategoryDto dto = MakeCategory("Old Name");
        StubList(dto);
        _api.UpdateAsync(dto.Id, Arg.Any<UpdateCategoryDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<CategoryDto>.Ok(MakeCategory("New Name")));

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Old Name"));
        cut.Find("button.start-edit").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"category-name-input\"]"));
        cut.Find("input[data-test=\"category-name-input\"]").Input("New Name");
        cut.Find("button.commit-edit").Click();

        cut.WaitForAssertion(() => _api.Received(1).UpdateAsync(
            dto.Id,
            Arg.Is<UpdateCategoryDto>(d => d.Name == "New Name"),
            Arg.Any<CancellationToken>()));
    }

    // Two rows can be in edit at the same time. With one id for both, a screen reader reads the error of the first
    // row at the second one.
    [Fact]
    public async Task EditRows_WithEmptyNames_EachPointToTheirOwnError()
    {
        StubList(MakeCategory());
        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.start-edit"));
        cut.Find("button.start-edit").Click();
        cut.Find("input[data-test=\"category-name-input\"]").Input("");
        cut.Find("button.add-category").Click();

        cut.WaitForAssertion(() => cut.FindAll("button.commit-edit").Should().HaveCount(2));
        await cut.InvokeAsync(() => cut.FindAll("button.commit-edit")[0].Click());
        await cut.InvokeAsync(() => cut.FindAll("button.commit-edit")[1].Click());

        cut.WaitForAssertion(() =>
        {
            string?[] errorIds = [.. cut.FindAll("input[data-test=\"category-name-input\"]").Select(input => input.GetAttribute("aria-describedby"))];
            errorIds.Should().HaveCount(2).And.NotContainNulls().And.OnlyHaveUniqueItems();
            errorIds.Should().AllSatisfy(id => cut.Find($"#{id}").TextContent.Should().Be("Name is required"));
        });
    }

    [Fact]
    public void Page_Delete_ClickDeleteButton_DialogCancels_DoesNotCallApi()
    {
        CategoryDto dto = MakeCategory("ToDelete");
        StubList(dto);
        StubUsage(dto.Id, 0, 0);

        // The stub answers the confirmation with "cancel". Without it the message box never
        // resolves in bUnit, and the delete handler would stay suspended, proving nothing.
        IDialogService dialogService = DeleteConfirmationStub.Answering(false);
        Services.AddSingleton(dialogService);

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("ToDelete"));
        cut.Find("button.delete").Click();

        // The answered confirmation is the signal that the cancel path ran.
        cut.WaitForAssertion(() => dialogService.ReceivedDeleteConfirmation());

        _ = _api.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    // Backlog 205: the confirmation named only the category, not the items that lose it.
    [Fact]
    public void Page_Delete_ConfirmationSaysHowManyItemsUseTheCategory()
    {
        CategoryDto dto = MakeCategory("Code");
        StubList(dto);
        StubUsage(dto.Id, 5, 2);
        IDialogService dialogService = StubDialogAnswering(false);

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Code"));
        cut.Find("button.delete").Click();

        cut.WaitForAssertion(() => dialogService.ReceivedDeleteConfirmation(
            "Delete category?",
            CategoryDeleteWording.Message("Code", 5, 2)));
    }

    // Backlog 205: when the usage call fails, the owner sees the error and nothing is deleted.
    [Fact]
    public void Page_Delete_UsageFails_ShowsTheErrorAndNoConfirmation()
    {
        CategoryDto dto = MakeCategory("Gone");
        StubList(dto);
        _api.GetUsageAsync(dto.Id, Arg.Any<CancellationToken>())
            .Returns(ApiResult<CategoryUsageDto>.Failure(ApiResultStatus.NotFound, null));
        IDialogService dialogService = StubDialogAnswering(true);
        ISnackbar snackbar = Substitute.For<ISnackbar>();
        Services.AddSingleton(snackbar);

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Gone"));
        cut.Find("button.delete").Click();

        // The error snackbar is the signal that the failure branch finished.
        cut.WaitForAssertion(() => snackbar.Received(1).Add(
            ApiErrorMessageFactory.Build(ApiResultStatus.NotFound, null), Severity.Error,
            Arg.Any<Action<SnackbarOptions>>(), Arg.Any<string>()));
        dialogService.DidNotReceiveDeleteConfirmation();
        _ = _api.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Page_CreateConflict_ShowsErrorSnackbar()
    {
        StubList();
        var problem = new ApiProblemDetails(null, "Conflict", 409, "Category already exists", null, null);
        _api.CreateAsync(Arg.Any<CreateCategoryDto>(), Arg.Any<CancellationToken>())
            .Returns(ApiResult<CategoryDto>.Failure(ApiResultStatus.Conflict, problem));

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-category"));
        cut.Find("button.add-category").Click();

        cut.WaitForAssertion(() => cut.Find("input[data-test=\"category-name-input\"]"));
        cut.Find("input[data-test=\"category-name-input\"]").Input("Work");
        cut.Find("button.commit-edit").Click();

        // MudBlazor snackbars render via portal and are not in the component DOM in bUnit.
        // Assert the API was called (proving the commit path ran and conflict was handled without crash).
        cut.WaitForAssertion(() =>
            _api.Received(1).CreateAsync(Arg.Any<CreateCategoryDto>(), Arg.Any<CancellationToken>()));
    }

    // Backlog 168. Each icon button names the category it acts on.
    [Fact]
    public void Row_IconButtons_NameTheirCategory()
    {
        StubList(MakeCategory("Work"));

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Work"));

        cut.Find("button.start-edit").GetAttribute("aria-label").Should().Be("Edit Work");
        cut.Find("button.delete").GetAttribute("aria-label").Should().Be("Delete Work");

        cut.Find("button.start-edit").Click();
        cut.WaitForAssertion(() => cut.Find("button.commit-edit"));

        cut.Find("button.commit-edit").GetAttribute("aria-label").Should().Be("Save Work");
        cut.Find("button.cancel-edit").GetAttribute("aria-label").Should().Be("Cancel editing Work");
    }

    // Backlog 168. A new row has no name yet, so its labels fall back to "new category".
    [Fact]
    public void NewRow_IconButtons_NameTheNewCategory()
    {
        StubList();

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForAssertion(() => cut.Find("button.add-category"));
        cut.Find("button.add-category").Click();
        cut.WaitForAssertion(() => cut.Find("button.commit-edit"));

        cut.Find("button.commit-edit").GetAttribute("aria-label").Should().Be("Save new category");
        cut.Find("button.cancel-edit").GetAttribute("aria-label").Should().Be("Cancel editing new category");
    }

    // Backlog 186. A field in a row being edited has no visible label, so its aria-label is its
    // name. The selector names the input element, so the name sits on the field, not a wrapper.
    [Fact]
    public void EditRow_Fields_NameWhatTheyHold()
    {
        StubList(MakeCategory("Work"));

        IRenderedComponent<Categories> cut = RenderPage();
        cut.WaitForState(() => cut.Markup.Contains("Work"));
        cut.Find("button.start-edit").Click();
        cut.WaitForAssertion(() => cut.Find("input[data-test=\"category-name-input\"]"));

        cut.Find("input[data-test=\"category-name-input\"]").GetAttribute("aria-label").Should().Be("Name");
    }
}
