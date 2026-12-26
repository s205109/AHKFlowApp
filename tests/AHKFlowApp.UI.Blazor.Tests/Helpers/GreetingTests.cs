using AHKFlowApp.UI.Blazor.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Helpers;

public sealed class GreetingTests
{
    [Fact]
    public void Words_AtElevenFiftyNine_IsMorning() =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, 11, 59, 0, TimeSpan.Zero))
            .Should().Be("Good morning");

    [Fact]
    public void Words_AtNoon_IsAfternoon() =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, 12, 0, 0, TimeSpan.Zero))
            .Should().Be("Good afternoon");

    [Fact]
    public void Words_AtSeventeenFiftyNine_IsAfternoon() =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, 17, 59, 0, TimeSpan.Zero))
            .Should().Be("Good afternoon");

    [Fact]
    public void Words_AtEighteen_IsEvening() =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, 18, 0, 0, TimeSpan.Zero))
            .Should().Be("Good evening");

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Words_EarlyMorningHours_AreMorning(int hour) =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, hour, 0, 0, TimeSpan.Zero))
            .Should().Be("Good morning");

    [Theory]
    [InlineData(19)]
    [InlineData(23)]
    public void Words_LateHours_AreEvening(int hour) =>
        Greeting.Words(new DateTimeOffset(2026, 8, 1, hour, 0, 0, TimeSpan.Zero))
            .Should().Be("Good evening");

    [Fact]
    public void Words_WithTimeProvider_ReadsTheClockInLocalTime()
    {
        // 10:00 UTC + 9h local offset = 19:00 local -> evening
        FakeTimeProvider clock = new(new DateTimeOffset(2026, 8, 1, 10, 0, 0, TimeSpan.Zero));
        clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("t", TimeSpan.FromHours(9), "t", "t"));

        Greeting.Words(clock).Should().Be("Good evening");
    }
}
