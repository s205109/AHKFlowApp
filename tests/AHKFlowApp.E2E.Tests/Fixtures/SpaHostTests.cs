using FluentAssertions;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>
/// Pins the log filters of <see cref="SpaHost"/>. Without them, the host writes two console lines
/// for every HTTP request, and the run-level StdOut in the E2E <c>.trx</c> file grows past the
/// 10 MB limit of the <c>Test Results</c> reporter (backlog 200).
/// </summary>
/// <remarks>
/// The test starts no API host, no browser and no container, and sends no request, so it needs
/// no collection.
/// </remarks>
public sealed class SpaHostTests
{
    [Fact]
    public async Task StartAsync_Always_WritesAspNetCoreAndYarpAtWarningAndAbove()
    {
        // Arrange
        string wwwroot = Path.Combine(Path.GetTempPath(), $"spahost-{Guid.NewGuid():N}");
        Directory.CreateDirectory(wwwroot);
        try
        {
            using HttpMessageInvoker invoker = new(new HttpClientHandler());
            const string apiBaseUrl = "http://127.0.0.1:1/";

            // Act
            await using SpaHost spa = await SpaHost.StartAsync(wwwroot, invoker, apiBaseUrl);
            ILoggerFactory factory = spa.LoggerFactory;

            // Assert
            factory.CreateLogger("Microsoft.AspNetCore.Hosting.Diagnostics").IsEnabled(LogLevel.Information)
                .Should().BeFalse("the host writes one request line pair per HTTP request at Information");
            factory.CreateLogger("Microsoft.AspNetCore.StaticFiles.StaticFileMiddleware").IsEnabled(LogLevel.Information)
                .Should().BeFalse("the host writes one line per static file it serves at Information");
            factory.CreateLogger("Yarp.ReverseProxy.Forwarder.HttpForwarder").IsEnabled(LogLevel.Information)
                .Should().BeFalse("the host writes two lines per forwarded API request at Information");
            factory.CreateLogger("Microsoft.AspNetCore.Hosting.Diagnostics").IsEnabled(LogLevel.Warning)
                .Should().BeTrue("a failing E2E test must still show server-side warnings from the host");
            factory.CreateLogger("Yarp.ReverseProxy.Forwarder.HttpForwarder").IsEnabled(LogLevel.Warning)
                .Should().BeTrue("a failing E2E test must still show proxy warnings from the host");
        }
        finally
        {
            Directory.Delete(wwwroot, recursive: true);
        }
    }
}
