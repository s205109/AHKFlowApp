using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Enums;
using AHKFlowApp.TestUtilities.Fixtures;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.API.Tests.Hotstrings;

[Collection("WebApi")]
public sealed class HotstringsEndpointsTests(ApiTestFixture fixture)
{
    private readonly CustomWebApplicationFactory _factory = fixture.Factory;

    private HttpClient CreateAuthed(Guid? oid = null) =>
        _factory.CreateAuthenticatedClient(b => b.WithOid(oid ?? Guid.NewGuid()));

    [Fact]
    public async Task Post_CreatesAndReturns201WithLocation()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new("btw", "by the way");

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        HotstringDto? body = await response.Content.ReadFromJsonAsync<HotstringDto>();
        body!.Trigger.Should().Be("btw");
        body.AppliesToAllProfiles.Should().BeTrue();
        body.ProfileIds.Should().BeEmpty();

        HttpResponseMessage get = await client.GetAsync(response.Headers.Location);
        get.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Post_IsTriggerInsideWordLeftOut_StoresFalseAndEmitsNoQuestionMark()
    {
        (HotstringDto stored, string script) = await CreateFromJsonAndPreviewAsync(
            """{"trigger":"btw","replacement":"by the way"}""");

        stored.IsTriggerInsideWord.Should().BeFalse();
        script.Should().Contain(":T:btw::by the way");
        script.Should().NotContain(":?T:btw::");
    }

    // Proves that opting in still works now that the default is off.
    [Fact]
    public async Task Post_IsTriggerInsideWordTrue_StoresTrueAndEmitsQuestionMark()
    {
        (HotstringDto stored, string script) = await CreateFromJsonAndPreviewAsync(
            """{"trigger":"btw","replacement":"by the way","isTriggerInsideWord":true}""");

        stored.IsTriggerInsideWord.Should().BeTrue();
        script.Should().Contain(":?T:btw::by the way");
    }

    // Posts a JSON string, not a CreateHotstringDto. Serializing the record writes every property,
    // so it would send the default value and never reach the missing-field path.
    private async Task<(HotstringDto Stored, string Script)> CreateFromJsonAndPreviewAsync(string json)
    {
        using HttpClient client = CreateAuthed();
        HttpResponseMessage profileResponse = await client.PostAsJsonAsync(
            "/api/v1/profiles", new CreateProfileDto("Work", null, null));
        profileResponse.EnsureSuccessStatusCode();
        ProfileDto profile = (await profileResponse.Content.ReadFromJsonAsync<ProfileDto>())!;

        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        HttpResponseMessage created = await client.PostAsync("/api/v1/hotstrings", body);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        HttpResponseMessage get = await client.GetAsync(created.Headers.Location);
        HotstringDto stored = (await get.Content.ReadFromJsonAsync<HotstringDto>())!;
        ProfileScriptPreviewDto preview = (await client.GetFromJsonAsync<ProfileScriptPreviewDto>(
            $"/api/v1/downloads/{profile.Id}/preview"))!;
        return (stored, preview.Script);
    }

    [Fact]
    public async Task Post_InvalidBody_Returns400()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new("", "");

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_DuplicateTrigger_Returns409_WithProblemDetails()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);
        CreateHotstringDto dto = new("dup", "x");

        HttpResponseMessage first = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        HttpResponseMessage second = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        second.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var doc = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        JsonElement root = doc.RootElement;
        root.GetProperty("type").GetString().Should().Be("https://tools.ietf.org/html/rfc9110#section-15.5.10");
        root.GetProperty("status").GetInt32().Should().Be(409);
        root.GetProperty("detail").GetString().Should().Contain("already exists");
    }

    [Fact]
    public async Task Put_UnknownId_Returns404_WithProblemDetails()
    {
        using HttpClient client = CreateAuthed();
        UpdateHotstringDto dto = new("x", "y", null, true, true, true, null);

        var unknownId = Guid.NewGuid();
        HttpResponseMessage response = await client.PutAsJsonAsync(
            $"/api/v1/hotstrings/{unknownId}", dto);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_OtherUsersRow_Returns404()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();

        using HttpClient a = CreateAuthed(ownerA);
        HttpResponseMessage created = await a.PostAsJsonAsync("/api/v1/hotstrings",
            new CreateHotstringDto("tenant-a", "x"));
        HotstringDto? body = await created.Content.ReadFromJsonAsync<HotstringDto>();

        using HttpClient b = CreateAuthed(ownerB);
        HttpResponseMessage response = await b.PutAsJsonAsync(
            $"/api/v1/hotstrings/{body!.Id}",
            new UpdateHotstringDto("tenant-a", "hijack", null, true, true, true, null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Put_Success_Returns200WithUpdatedDto()
    {
        using HttpClient client = CreateAuthed();
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/v1/hotstrings",
            new CreateHotstringDto("upd", "before"));
        HotstringDto? before = await created.Content.ReadFromJsonAsync<HotstringDto>();

        await Task.Delay(10);

        HttpResponseMessage put = await client.PutAsJsonAsync(
            $"/api/v1/hotstrings/{before!.Id}",
            new UpdateHotstringDto("upd", "after", null, true, false, false, null));

        put.StatusCode.Should().Be(HttpStatusCode.OK);
        HotstringDto? after = await put.Content.ReadFromJsonAsync<HotstringDto>();
        after!.Replacement.Should().Be("after");
        after.IsEndingCharacterRequired.Should().BeFalse();
        after.UpdatedAt.Should().BeOnOrAfter(before.CreatedAt);
    }

    [Fact]
    public async Task Delete_ThenGet_Returns404()
    {
        using HttpClient client = CreateAuthed();
        HttpResponseMessage created = await client.PostAsJsonAsync("/api/v1/hotstrings",
            new CreateHotstringDto("del", "x"));
        HotstringDto? body = await created.Content.ReadFromJsonAsync<HotstringDto>();

        HttpResponseMessage del = await client.DeleteAsync($"/api/v1/hotstrings/{body!.Id}");
        del.StatusCode.Should().Be(HttpStatusCode.NoContent);

        HttpResponseMessage get = await client.GetAsync($"/api/v1/hotstrings/{body.Id}");
        get.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task BulkDelete_MixedOwnedForeignAndUnknown_ReturnsDeletedCountAndMissingIds()
    {
        var ownerA = Guid.NewGuid();
        var ownerB = Guid.NewGuid();
        using HttpClient a = CreateAuthed(ownerA);
        using HttpClient b = CreateAuthed(ownerB);

        HotstringDto owned1 = (await (await a.PostAsJsonAsync(
            "/api/v1/hotstrings", new CreateHotstringDto("bulk-a", "x"))).Content
            .ReadFromJsonAsync<HotstringDto>())!;
        HotstringDto owned2 = (await (await a.PostAsJsonAsync(
            "/api/v1/hotstrings", new CreateHotstringDto("bulk-b", "x"))).Content
            .ReadFromJsonAsync<HotstringDto>())!;
        HotstringDto foreign = (await (await b.PostAsJsonAsync(
            "/api/v1/hotstrings", new CreateHotstringDto("bulk-foreign", "x"))).Content
            .ReadFromJsonAsync<HotstringDto>())!;
        var unknown = Guid.NewGuid();

        HttpResponseMessage response = await a.PostAsJsonAsync(
            "/api/v1/hotstrings/bulk-delete",
            new BulkDeleteRequestDto([owned1.Id, foreign.Id, unknown, owned2.Id]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        BulkDeleteResultDto result = (await response.Content.ReadFromJsonAsync<BulkDeleteResultDto>())!;
        result.DeletedCount.Should().Be(2);
        result.MissingIds.Should().BeEquivalentTo([foreign.Id, unknown]);

        (await a.GetAsync($"/api/v1/hotstrings/{owned1.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await a.GetAsync($"/api/v1/hotstrings/{owned2.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await b.GetAsync($"/api/v1/hotstrings/{foreign.Id}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BulkDelete_EmptyIds_Returns400()
    {
        using HttpClient client = CreateAuthed();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/hotstrings/bulk-delete",
            new BulkDeleteRequestDto([]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BulkDelete_OverCap_Returns400()
    {
        using HttpClient client = CreateAuthed();
        Guid[] ids = [.. Enumerable.Range(0, 501).Select(_ => Guid.NewGuid())];

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/hotstrings/bulk-delete",
            new BulkDeleteRequestDto(ids));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BulkDelete_Unauthenticated_Returns401()
    {
        using HttpClient anon = _factory.CreateClient();

        HttpResponseMessage response = await anon.PostAsJsonAsync(
            "/api/v1/hotstrings/bulk-delete",
            new BulkDeleteRequestDto([Guid.NewGuid()]));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_FiltersByProfileId_IncludesGlobalAndScoped()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("global", "x"));
        var anyProfileId = Guid.NewGuid();

        HttpResponseMessage response = await client.GetAsync($"/api/v1/hotstrings?profileId={anyProfileId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? pagedBody = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        pagedBody!.Items.Should().Contain(h => h.Trigger == "global" && h.AppliesToAllProfiles);
    }

    [Fact]
    public async Task List_WithPagination_ReturnsSlice()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        for (int i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto($"p{i}", "x"));

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings?page=2&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? pagedBody = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        pagedBody!.TotalCount.Should().Be(5 + SeedCatalogCounts.Hotstrings);  // 5 created + the lazy seed in dev
        pagedBody.Items.Should().HaveCount(2);
        pagedBody.Page.Should().Be(2);
    }

    [Fact]
    public async Task List_PageSizeTooLarge_Returns400()
    {
        using HttpClient client = CreateAuthed();

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings?pageSize=500");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task List_SearchByTrigger_FiltersResults()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("mytest1", "custom test 1"));
        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("mytest2", "custom test 2"));

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings?search=mytest1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        string body = await response.Content.ReadAsStringAsync();
        PagedList<HotstringDto>? pagedBody = JsonSerializer.Deserialize<PagedList<HotstringDto>>(body, JsonSerializerOptions.Web);
        pagedBody!.Items.Should().ContainSingle().Which.Trigger.Should().Be("mytest1");

        // The names in the real answer. The frontend falls back to totalCount when a name is wrong, so a
        // wrong name would show a wrong count and no error.
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
        json.RootElement.GetProperty("unfilteredTotalCount").GetInt32().Should().Be(2 + SeedCatalogCounts.Hotstrings);  // 2 created + the lazy seed in dev
    }

    [Fact]
    public async Task List_SearchTooLong_Returns400()
    {
        using HttpClient client = CreateAuthed();
        string longSearch = new('x', 201);

        HttpResponseMessage response = await client.GetAsync($"/api/v1/hotstrings?search={longSearch}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_WithoutBearer_Returns401()
    {
        using HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_WithoutScope_Returns403()
    {
        using HttpClient client = _factory.CreateAuthenticatedClient(b => b.WithOid(Guid.NewGuid()).WithoutScope());

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Post_InvalidBody_ReturnsProblemDetailsWithErrors()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new("", "");

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = doc.RootElement;

        root.GetProperty("title").GetString().Should().Be("Validation failed");
        root.GetProperty("status").GetInt32().Should().Be(400);

        JsonElement errors = root.GetProperty("errors");
        errors.TryGetProperty("Input.Trigger", out _).Should().BeTrue();
        errors.TryGetProperty("Input.Replacement", out _).Should().BeTrue();
    }

    [Fact]
    public async Task List_WithSortAndColumnFilter_ReturnsFilteredSortedRows()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("ccc", "match"));
        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("aaa", "match"));
        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("bbb", "skip"));

        HttpResponseMessage response = await client.GetAsync(
            "/api/v1/hotstrings?replacementFilter=match&sortField=trigger&sortDescending=false");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? body = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        body!.Items.Select(h => h.Trigger).Should().Equal("aaa", "ccc");
    }

    [Fact]
    public async Task List_WithUnknownSortField_Returns400()
    {
        using HttpClient client = CreateAuthed();

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings?sortField=ownerOid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_WithNewOptionFlags_RoundTripsKindAndFlags()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new("csflags", "x", IsCaseSensitive: true, OmitEndingCharacter: true);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        HotstringDto? body = await response.Content.ReadFromJsonAsync<HotstringDto>();
        body!.Kind.Should().Be(HotstringKind.Text);
        body.IsCaseSensitive.Should().BeTrue();
        body.OmitEndingCharacter.Should().BeTrue();

        HttpResponseMessage get = await client.GetAsync(response.Headers.Location);
        HotstringDto? fetched = await get.Content.ReadFromJsonAsync<HotstringDto>();
        fetched!.IsCaseSensitive.Should().BeTrue();
        fetched.OmitEndingCharacter.Should().BeTrue();
    }

    [Fact]
    public async Task Post_UnsupportedKind_Returns400()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new("scr", "x", Kind: (HotstringKind)99);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_RawKind_ReturnsCreatedWithVerbatimReplacement_AndServerDerivedTrigger()
    {
        using HttpClient client = CreateAuthed();
        // Empty client trigger — the server derives it from the raw definition's first line.
        CreateHotstringDto dto = new("", ":K1000 SE*:ftw::for the win", Kind: HotstringKind.Raw);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        HotstringDto? body = await response.Content.ReadFromJsonAsync<HotstringDto>();
        body.Should().NotBeNull();
        body!.Kind.Should().Be(HotstringKind.Raw);
        body.Trigger.Should().Be("ftw");
        body.Replacement.Should().Be(":K1000 SE*:ftw::for the win");
    }

    [Fact]
    public async Task Post_DateTimeKind_ReturnsCreatedWithDateFields()
    {
        using HttpClient client = CreateAuthed();
        CreateHotstringDto dto = new(
            "dtstamp",
            "",
            Kind: HotstringKind.DateTime,
            DateTimeFormat: "yyyy-MM-dd",
            DateOffsetAmount: 7,
            DateOffsetUnit: DateOffsetUnit.Days);

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/hotstrings", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        HotstringDto? body = await response.Content.ReadFromJsonAsync<HotstringDto>();
        body!.Kind.Should().Be(HotstringKind.DateTime);
        body.DateTimeFormat.Should().Be("yyyy-MM-dd");
        body.DateOffsetAmount.Should().Be(7);
        body.DateOffsetUnit.Should().Be(DateOffsetUnit.Days);
    }

    [Fact]
    public async Task List_FiltersByKind_ReturnsOnlyMatchingKind()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("kindtext", "x"));
        await client.PostAsJsonAsync(
            "/api/v1/hotstrings",
            new CreateHotstringDto("kinddt", "", Kind: HotstringKind.DateTime, DateTimeFormat: "yyyy"));

        HttpResponseMessage response = await client.GetAsync($"/api/v1/hotstrings?kind={HotstringKind.DateTime}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? body = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        body!.Items.Should().OnlyContain(h => h.Kind == HotstringKind.DateTime);
        body.Items.Should().Contain(h => h.Trigger == "kinddt");
    }

    [Fact]
    public async Task List_SortByKind_OrdersRows()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("sktext", "x"));
        await client.PostAsJsonAsync(
            "/api/v1/hotstrings",
            new CreateHotstringDto("skdt", "", Kind: HotstringKind.DateTime, DateTimeFormat: "yyyy"));

        HttpResponseMessage response = await client.GetAsync(
            "/api/v1/hotstrings?search=sk&sortField=kind&sortDescending=false");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? body = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        body!.Items.Select(h => h.Kind).Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task List_ReplacementFilter_MatchesDateTimeFormatForDateTimeRows()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync(
            "/api/v1/hotstrings",
            new CreateHotstringDto("rfdt", "", Kind: HotstringKind.DateTime, DateTimeFormat: "ss"));
        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("rftext", "no match here"));

        HttpResponseMessage response = await client.GetAsync("/api/v1/hotstrings?replacementFilter=ss");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? body = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        body!.Items.Should().ContainSingle().Which.Trigger.Should().Be("rfdt");
    }

    [Fact]
    public async Task List_SortByReplacement_OrdersDateTimeRowsByFormat()
    {
        var owner = Guid.NewGuid();
        using HttpClient client = CreateAuthed(owner);

        await client.PostAsJsonAsync(
            "/api/v1/hotstrings",
            new CreateHotstringDto("srb", "", Kind: HotstringKind.DateTime, DateTimeFormat: "ttt"));
        await client.PostAsJsonAsync("/api/v1/hotstrings", new CreateHotstringDto("sra", "aaa"));

        HttpResponseMessage response = await client.GetAsync(
            "/api/v1/hotstrings?search=sr&sortField=replacement&sortDescending=false");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PagedList<HotstringDto>? body = await response.Content.ReadFromJsonAsync<PagedList<HotstringDto>>();
        body!.Items.Select(h => h.Trigger).Should().Equal("sra", "srb");
    }
}
