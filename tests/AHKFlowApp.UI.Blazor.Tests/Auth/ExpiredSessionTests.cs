using System.Net;
using AHKFlowApp.UI.Blazor.Auth;
using AHKFlowApp.UI.Blazor.DTOs;
using AHKFlowApp.UI.Blazor.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace AHKFlowApp.UI.Blazor.Tests.Auth;

/// <summary>Backlog 258. The rule for an expired session, through the same handlers that Program.cs puts in a row.</summary>
public sealed class ExpiredSessionTests
{
    [Theory]
    [InlineData(true, false, HttpStatusCode.Unauthorized, ApiResultStatus.SessionExpired)]
    [InlineData(true, true, HttpStatusCode.Unauthorized, ApiResultStatus.Unauthorized)]
    [InlineData(false, false, HttpStatusCode.Unauthorized, ApiResultStatus.Unauthorized)]
    [InlineData(true, false, HttpStatusCode.NotFound, ApiResultStatus.NotFound)]
    public async Task Request_ThatFails_IsAnExpiredSessionOnlyForAKnownUserWithoutAToken(
        bool userIsKnown, bool hasToken, HttpStatusCode answer, ApiResultStatus expected)
    {
        await using ServiceProvider services = Services(userIsKnown, hasToken, answer);
        int reports = 0;
        services.GetRequiredService<ExpiredSession>().Reported += () => reports++;

        ApiResult<CategoryDto> json = await services.GetRequiredService<ICategoriesApiClient>().GetAsync(Guid.NewGuid());
        ApiResult empty = await services.GetRequiredService<ICategoriesApiClient>().DeleteAsync(Guid.NewGuid());
        ApiResult<FileDownload> file = await services.GetRequiredService<IDownloadsApiClient>().GetAllProfileScriptsZipAsync();

        new[] { json.Status, empty.Status, file.Status }.Should().AllBeEquivalentTo(expected);
        reports.Should().Be(expected == ApiResultStatus.SessionExpired ? 3 : 0);
    }

    private static ServiceProvider Services(bool userIsKnown, bool hasToken, HttpStatusCode answer)
    {
        IAccessTokenProvider tokens = Substitute.For<IAccessTokenProvider>();
        tokens.RequestAccessToken(Arg.Any<AccessTokenRequestOptions>()).Returns(hasToken
            ? new AccessTokenResult(AccessTokenResultStatus.Success, new AccessToken { Value = "x" }, null, null)
            : new AccessTokenResult(AccessTokenResultStatus.RequiresRedirect, new AccessToken(), "authentication/login", null));
        AuthenticationStateProvider signIn = Substitute.For<AuthenticationStateProvider>();
        signIn.GetAuthenticationStateAsync().Returns(userIsKnown ? PageSignIn.SignedIn : PageSignIn.SignedOut);

        ServiceCollection services = new();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AzureAd:Instance"] = "https://login.invalid/",
            ["AzureAd:TenantId"] = "11111111-1111-1111-1111-111111111111",
            ["AzureAd:ClientId"] = "22222222-2222-2222-2222-222222222222",
        }).Build());
        services.AddScoped(_ => tokens);
        services.AddScoped(_ => signIn);
        services.AddSingleton<ExpiredSession>();
        services.AddTransient<ApiAuthorizationMessageHandler>();
        Add<ICategoriesApiClient, CategoriesApiClient>();
        Add<IDownloadsApiClient, DownloadsApiClient>();
        return services.BuildServiceProvider();

        void Add<TInterface, TClient>() where TInterface : class where TClient : class, TInterface
        {
            IHttpClientBuilder client = services
                .AddHttpClient<TInterface, TClient>(http => http.BaseAddress = new Uri("http://localhost/"))
                .AddHttpMessageHandler<ApiAuthorizationMessageHandler>()
                .ConfigurePrimaryHttpMessageHandler(() => new Answering(answer));
            client.AddStandardResilienceHandler();
        }
    }

    private sealed class Answering(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { RequestMessage = request });
    }
}
