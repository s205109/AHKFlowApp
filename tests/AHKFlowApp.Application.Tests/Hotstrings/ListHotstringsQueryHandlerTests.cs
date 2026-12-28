using AHKFlowApp.Application;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Application.Queries.Hotstrings;
using AHKFlowApp.Application.Services;
using AHKFlowApp.Domain.Constants;
using AHKFlowApp.Domain.Entities;
using AHKFlowApp.Domain.Enums;
using AHKFlowApp.Infrastructure.Persistence;
using AHKFlowApp.TestUtilities.Builders;
using Ardalis.Result;
using FluentAssertions;
using Xunit;

namespace AHKFlowApp.Application.Tests.Hotstrings;

[Collection("HotstringDb")]
[Trait("Category", "Integration")]
public sealed class ListHotstringsQueryHandlerTests(HotstringDbFixture fx)
{
    [Fact]
    public async Task Handle_ScopedToOwner_IgnoresOtherTenants()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("mine", "x", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(other, new HotstringDefinition("theirs", "y", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(1);
        result.Value.Items.Should().OnlyContain(h => h.Trigger == "mine");
    }

    [Fact]
    public async Task ExecuteAsync_WithAndWithoutFilter_ReturnsBothCountsOfTheOwner()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            foreach (string trigger in new[] { "alpha", "beta", "gamma" })
                seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition(trigger, "x", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(other, new HotstringDefinition("alpha", "y", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> all = await handler.ExecuteAsync(new ListHotstringsQuery(), default);
        Result<PagedList<HotstringDto>> filtered = await handler.ExecuteAsync(new ListHotstringsQuery(TriggerFilter: "alpha"), default);

        all.Value.TotalCount.Should().Be(3);
        all.Value.UnfilteredTotalCount.Should().Be(3);
        filtered.Value.TotalCount.Should().Be(1);
        filtered.Value.UnfilteredTotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_FiltersByProfileId_IncludesProfileScopedAndGlobal()
    {
        var owner = Guid.NewGuid();
        Guid profileId;

        await using (AppDbContext seed = fx.CreateContext())
        {
            var profile = Profile.Create(owner, "Work", true, "", "", TimeProvider.System);
            seed.Profiles.Add(profile);
            var scoped = Hotstring.Create(owner, new HotstringDefinition("a", "x", null, false, true, true), TimeProvider.System);
            var global = Hotstring.Create(owner, new HotstringDefinition("b", "y", null, true, true, true), TimeProvider.System);
            var other = Hotstring.Create(owner, new HotstringDefinition("c", "z", null, false, true, true), TimeProvider.System);
            seed.Hotstrings.AddRange(scoped, global, other);
            await seed.SaveChangesAsync();
            profileId = profile.Id;
            seed.HotstringProfiles.Add(HotstringProfile.Create(scoped.Id, profileId));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(ProfileId: profileId), default);

        result.Value.Items.Should().HaveCount(2);
        result.Value.Items.Should().Contain(h => h.Trigger == "a");
        result.Value.Items.Should().Contain(h => h.Trigger == "b");
    }

    [Fact]
    public async Task Handle_Paginates_WithCorrectTotalCount()
    {
        var owner = Guid.NewGuid();
        FixedClock clock = new(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));

        await using (AppDbContext seed = fx.CreateContext())
        {
            for (int i = 0; i < 5; i++)
            {
                seed.Hotstrings.Add(Hotstring.Create(
                    owner, new HotstringDefinition($"t{i}", "x", null, true, true, true), clock));
                clock.Advance(TimeSpan.FromSeconds(1));
            }
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> page2 = await handler.ExecuteAsync(
            new ListHotstringsQuery(Page: 2, PageSize: 2), default);

        page2.Value.TotalCount.Should().Be(5);
        page2.Value.Items.Should().HaveCount(2);
        page2.Value.Page.Should().Be(2);
        page2.Value.PageSize.Should().Be(2);
    }

    [Fact]
    public async Task Handle_WhenNoOid_ReturnsUnauthorized()
    {
        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(null), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    [Fact]
    public async Task Handle_Search_MatchesTrigger()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("btw", "by the way", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("fyi", "for your info", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "btw"), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("btw");
    }

    [Fact]
    public async Task Handle_Search_MatchesReplacement()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "needle in a haystack", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "nothing relevant", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "needle"), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("a");
    }

    [Fact]
    public async Task Handle_Search_MatchesDescription()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("ka", "Klaus", "German greeting", true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("x", "y", "unrelated note", true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "german"), default);

        result.Value.Items.Should().ContainSingle().Which.Description.Should().Be("German greeting");
    }

    [Fact]
    public async Task Handle_Search_IgnoresCaseByDefault()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "FOO bar", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "baz foo", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "foo"), default);

        result.Value.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_TriggerFilter_ComposesWithSearch()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("btw", "by the way", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("btw2", "other text", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("fyi", "by the way", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "way", TriggerFilter: "btw"), default);

        result.Value.Items.Should().HaveCount(1);
        result.Value.Items[0].Trigger.Should().Be("btw");
    }

    [Fact]
    public async Task Handle_BooleanFilters_ReturnMatchingRows()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "x", null, true, true, false), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "x", null, true, false, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(IsEndingCharacterRequired: true, IsTriggerInsideWord: false), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("a");
    }

    [Fact]
    public async Task Handle_SortByTriggerAscending_ReturnsStableOrder()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("c", "x", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "x", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "x", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(SortField: "trigger", SortDescending: false), default);

        result.Value.Items.Select(h => h.Trigger).Should().Equal("a", "b", "c");
    }

    [Fact]
    public async Task Handle_DescriptionFilter_MatchesDescription()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "x", "German greeting", true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "x", "unrelated note", true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("c", "x", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(DescriptionFilter: "greeting"), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("a");
    }

    [Fact]
    public async Task Handle_SortByDescriptionAscending_ReturnsStableOrder()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("a", "x", "charlie", true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("b", "x", "alpha", true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("c", "x", "bravo", true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(SortField: "description", SortDescending: false), default);

        result.Value.Items.Select(h => h.Description).Should().Equal("alpha", "bravo", "charlie");
    }

    [Fact]
    public async Task Handle_KindFilter_ReturnsOnlyMatchingKind()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("txt", "x", null, true, true, true), TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "dt", "", null, true, true, true,
                    HotstringKind.DateTime, false, false, "yyyy-MM-dd", null, null),
                TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Kind: HotstringKind.DateTime), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("dt");
    }

    [Fact]
    public async Task Handle_SortByKindAscending_ReturnsStableOrder()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "dt", "", null, true, true, true,
                    HotstringKind.DateTime, false, false, "yyyy-MM-dd", null, null),
                TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("txt", "x", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(SortField: "kind", SortDescending: false), default);

        result.Value.Items.Select(h => h.Kind).Should().Equal(HotstringKind.Text, HotstringKind.DateTime);
    }

    [Fact]
    public async Task Handle_ReplacementFilter_MatchesDateTimeFormatForDateTimeRows()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "dt", "", null, true, true, true,
                    HotstringKind.DateTime, false, false, "yyyy-MM-dd", null, null),
                TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("txt", "no match here", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(ReplacementFilter: "yyyy"), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("dt");
    }

    [Fact]
    public async Task Handle_Search_MatchesDateTimeFormatForDateTimeRows()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "dt", "", null, true, true, true,
                    HotstringKind.DateTime, false, false, "yyyy-MM-dd", null, null),
                TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("txt", "no match here", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(Search: "yyyy"), default);

        result.Value.Items.Should().ContainSingle().Which.Trigger.Should().Be("dt");
    }

    [Fact]
    public async Task Handle_SortByReplacementAscending_OrdersDateTimeRowsByFormat()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "dt", "", null, true, true, true,
                    HotstringKind.DateTime, false, false, "ttt", null, null),
                TimeProvider.System));
            seed.Hotstrings.Add(Hotstring.Create(owner, new HotstringDefinition("txt", "aaa", null, true, true, true), TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(
            new ListHotstringsQuery(SortField: "replacement", SortDescending: false), default);

        result.Value.Items.Select(h => h.Trigger).Should().Equal("txt", "dt");
    }

    [Fact]
    public async Task ExecuteAsync_ContextedHotstring_ProjectsContextFields()
    {
        var owner = Guid.NewGuid();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(Hotstring.Create(
                owner,
                new HotstringDefinition(
                    "ctx", "x", null, true, true, true,
                    ContextMatchType: WindowMatchType.Executable, ContextValue: "notepad.exe"),
                TimeProvider.System));
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        HotstringDto dto = result.Value.Items.Should().ContainSingle().Which;
        dto.ContextMatchType.Should().Be(WindowMatchType.Executable);
        dto.ContextValue.Should().Be("notepad.exe");
    }

    [Fact]
    public async Task ExecuteAsync_LongTextReplacement_ReturnsBoundedPreviewAndFullDetail()
    {
        var owner = Guid.NewGuid();
        string replacement = new('x', 100_000);
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition(
                "long", replacement, null, true, true, true,
                Delivery: HotstringDelivery.ClipboardPaste),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler listHandler = new(
            db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);
        GetHotstringQueryHandler getHandler = new(db, CurrentUserHelper.For(owner));

        Result<PagedList<HotstringDto>> list = await listHandler.ExecuteAsync(
            new ListHotstringsQuery(), default);
        Result<HotstringDto> detail = await getHandler.ExecuteAsync(
            new GetHotstringQuery(entity.Id), default);

        HotstringDto summary = list.Value.Items.Should().ContainSingle().Which;
        summary.Replacement.Should().HaveLength(ListHotstringsQueryHandler.ListReplacementPreviewLength);
        summary.ReplacementIsTruncated.Should().BeTrue();
        summary.Delivery.Should().Be(HotstringDelivery.ClipboardPaste);
        detail.Value.Replacement.Should().Be(replacement);
        detail.Value.ReplacementIsTruncated.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_PreviewBoundarySplitsSurrogatePair_DropsLoneSurrogate()
    {
        // The 200th UTF-16 code unit is the high surrogate of an emoji, so SQL SUBSTRING(1, 200)
        // bisects the pair. The preview must not end on a lone surrogate (a broken glyph).
        var owner = Guid.NewGuid();
        string replacement = new string('x', 199) + "😀" + new string('y', 50);
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition(
                "emoji", replacement, null, true, true, true,
                Delivery: HotstringDelivery.Auto),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(
            db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        HotstringDto summary = result.Value.Items.Should().ContainSingle().Which;
        summary.ReplacementIsTruncated.Should().BeTrue();
        summary.Replacement.Should().Be(new string('x', 199));
    }

    [Theory]
    [InlineData(200, HotstringDelivery.Auto, HotstringDelivery.ClipboardPaste)] // Auto at threshold resolves to clipboard.
    [InlineData(199, HotstringDelivery.Auto, HotstringDelivery.Type)] // Auto just under threshold resolves to typed.
    [InlineData(10, HotstringDelivery.ClipboardPaste, HotstringDelivery.ClipboardPaste)] // Explicit clipboard resolves regardless of length.
    public async Task ExecuteAsync_TextHotstring_ProjectsEffectiveDelivery(
        int replacementLength, HotstringDelivery delivery, HotstringDelivery expected)
    {
        var owner = Guid.NewGuid();
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition(
                "trg", new string('x', replacementLength), null, true, true, true,
                Delivery: delivery),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.Value.Items.Should().ContainSingle().Which.EffectiveDelivery.Should().Be(expected);
    }

    [Fact]
    public async Task ExecuteAsync_AutoDeliveryReplacementWithTrailingSpaces_ProjectsClipboardParityWithEmitter()
    {
        // 199 non-space chars + 1 trailing space = 200 chars by .NET Length (what HotstringEmitter
        // uses), but SQL Server's LEN() strips trailing spaces and would see only 199 — this
        // regression-tests that the SQL projection uses DATALENGTH instead, so list/emit agree.
        var owner = Guid.NewGuid();
        string replacement = new string('x', 199) + " ";
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition(
                "trailing", replacement, null, true, true, true,
                Delivery: HotstringDelivery.Auto),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.Value.Items.Should().ContainSingle().Which.EffectiveDelivery.Should().Be(HotstringDelivery.ClipboardPaste);
    }

    [Fact]
    public async Task ExecuteAsync_ReplacementLongOnlyByTrailingSpaces_TruncationFlagAgreesWithEffectiveDelivery()
    {
        // 150 visible chars + 100 trailing spaces = 250 chars by .NET Length, but SQL Server's
        // LEN() reports 150. When the truncation predicate used LEN() and EffectiveDelivery used
        // DATALENGTH, the two disagreed on this row. Both must now see the same 250.
        var owner = Guid.NewGuid();
        string replacement = new string('x', 150) + new string(' ', 100);
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition(
                "pad", replacement, null, true, true, true,
                Delivery: HotstringDelivery.Auto),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(
            db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        HotstringDto summary = result.Value.Items.Should().ContainSingle().Which;
        summary.EffectiveDelivery.Should().Be(HotstringDelivery.ClipboardPaste);
        summary.ReplacementIsTruncated.Should().BeTrue();
        summary.Replacement.Should().HaveLength(ListHotstringsQueryHandler.ListReplacementPreviewLength);
    }

    [Fact]
    public async Task ExecuteAsync_MacroHotstring_ProjectsEffectiveDeliveryAsType()
    {
        var owner = Guid.NewGuid();
        var entity = Hotstring.Create(
            owner,
            new HotstringDefinition("mac", "hello{Enter}", null, true, true, true, Kind: HotstringKind.Macro),
            TimeProvider.System);

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.Value.Items.Should().ContainSingle().Which.EffectiveDelivery.Should().Be(HotstringDelivery.Type);
    }

    private const int Threshold = HotstringDeliveryDefaults.AutoClipboardThresholdChars;

    // One character outside the Basic Multilingual Plane: two UTF-16 code units.
    private const string Supplementary = "\U0001F600";

    // The list projects EffectiveDelivery with a SQL copy of HotstringEmitter.ResolveEffectiveDelivery,
    // because the resolver cannot translate to SQL. The resolver is the oracle here: on every row the
    // SQL copy must agree with it. The rows sit on both sides of the Auto threshold and come from the
    // threshold constant, so a change to the constant moves them too. Both copies count UTF-16 code
    // units. The supplementary rows fail when one copy starts to count characters instead.
    [Theory]
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold - 1, 0, 0)]
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold, 0, 0)]
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold + 1, 0, 0)]
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold - 1, 0, 1)] // reaches the threshold only through a trailing space
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold % 2, Threshold / 2, 0)] // the threshold in code units, half of it in characters
    [InlineData(HotstringKind.Text, HotstringDelivery.Auto, Threshold % 2 + 1, Threshold / 2 - 1, 0)] // one code unit under the threshold
    [InlineData(HotstringKind.Text, HotstringDelivery.Type, Threshold, 0, 0)]
    [InlineData(HotstringKind.Text, HotstringDelivery.Type, Threshold + 1, 0, 0)]
    [InlineData(HotstringKind.Text, HotstringDelivery.ClipboardPaste, 1, 0, 0)]
    [InlineData(HotstringKind.Macro, HotstringDelivery.Auto, Threshold, 0, 0)]
    [InlineData(HotstringKind.Macro, HotstringDelivery.ClipboardPaste, 1, 0, 0)]
    public async Task ExecuteAsync_DeliveryAroundAutoThreshold_MatchesEmitterResolver(
        HotstringKind kind, HotstringDelivery delivery, int asciiChars, int supplementaryChars, int trailingSpaces)
    {
        var owner = Guid.NewGuid();
        string replacement = new string('x', asciiChars)
            + string.Concat(Enumerable.Repeat(Supplementary, supplementaryChars))
            + new string(' ', trailingSpaces);
        Hotstring entity = new HotstringBuilder()
            .WithOwner(owner)
            .WithKind(kind)
            .WithDelivery(delivery)
            .WithReplacement(replacement)
            .Build();

        await using (AppDbContext seed = fx.CreateContext())
        {
            seed.Hotstrings.Add(entity);
            await seed.SaveChangesAsync();
        }

        await using AppDbContext db = fx.CreateContext();
        ListHotstringsQueryHandler handler = new(db, CurrentUserHelper.For(owner), new AppEnvironment(false), TimeProvider.System);

        Result<PagedList<HotstringDto>> result = await handler.ExecuteAsync(new ListHotstringsQuery(), default);

        result.Value.Items.Should().ContainSingle().Which.EffectiveDelivery
            .Should().Be(HotstringEmitter.ResolveEffectiveDelivery(entity));
    }
}
