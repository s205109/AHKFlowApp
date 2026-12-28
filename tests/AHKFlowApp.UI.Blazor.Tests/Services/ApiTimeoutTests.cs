using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Services;
using FluentAssertions;
using Polly.Timeout;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Services;

/// <summary>A call that gets no answer in time is a failed load, so the page must hear about it.</summary>
public sealed class ApiTimeoutTests
{
    // HttpClient.Timeout cancels the request. The resilience handler throws an exception of its own.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Call_ThatTimesOut_ReturnsANetworkError(bool fromResilienceHandler)
    {
        HttpClient http = ClientThatThrows(
            fromResilienceHandler ? new TimeoutRejectedException() : new TaskCanceledException());
        var profiles = new ProfilesApiClient(http);

        ApiResult<IReadOnlyList<ProfileDto>> list = await profiles.ListAsync();
        ApiResult delete = await profiles.DeleteAsync(Guid.NewGuid());
        ApiResult<FileDownload> file = await new DownloadsApiClient(http).GetAllProfileScriptsZipAsync();

        new[] { list.Status, delete.Status, file.Status }.Should().AllBeEquivalentTo(ApiResultStatus.NetworkError);
    }

    [Fact]
    public async Task Call_ThatTheCallerCancels_StillThrows()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var profiles = new ProfilesApiClient(ClientThatThrows(new TaskCanceledException()));

        Func<Task<ApiResult<IReadOnlyList<ProfileDto>>>> act = () => profiles.ListAsync(cancelled.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static HttpClient ClientThatThrows(Exception exception) =>
        new(new ThrowingHandler(exception)) { BaseAddress = new Uri("http://localhost/") };

    private sealed class ThrowingHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(exception);
    }
}
