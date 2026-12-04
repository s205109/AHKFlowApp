using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Yarp.ReverseProxy.Forwarder;

namespace AHKFlowApp.E2E.Tests.Fixtures;

public sealed class SpaHost : IAsyncDisposable
{
    private readonly WebApplication _app;
    public string BaseUrl { get; }

    internal ILoggerFactory LoggerFactory => _app.Services.GetRequiredService<ILoggerFactory>();

    private SpaHost(WebApplication app, string baseUrl) { _app = app; BaseUrl = baseUrl; }

    public static async Task<SpaHost> StartAsync(string publishedWwwroot, HttpMessageInvoker apiInvoker, string apiBaseUrl)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddHttpForwarder();

        // Each request writes Information lines, and VSTest keeps the whole run's console output
        // in one run-level StdOut node of the .trx file. That node must stay under the 10 MB
        // limit of the Test Results reporter (backlog 200). Warning and higher still print.
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.Logging.AddFilter("Yarp", LogLevel.Warning);

        WebApplication app = builder.Build();
        IHttpForwarder forwarder = app.Services.GetRequiredService<IHttpForwarder>();

        // In .NET 10, blazor.boot.json no longer exists — the boot config (including
        // applicationEnvironment) is embedded inside _framework/dotnet.js at build time, via the
        // WasmApplicationEnvironmentName MSBuild property. It cannot be overridden at runtime; the
        // Blazor-Environment header is not read.
        // Blazor WASM loads appsettings.json first, then appsettings.{Environment}.json on top —
        // we don't know which env Blazor will pick, so intercept ALL appsettings*.json requests
        // and inject E2E overrides so Auth:UseTestProvider=true reaches Program.cs regardless.
        app.Use(async (ctx, next) =>
        {
            string? path = ctx.Request.Path.Value;
            bool isAppSettings = path is not null
                && path.StartsWith("/appsettings", StringComparison.OrdinalIgnoreCase)
                && path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);

            if (!isAppSettings) { await next(); return; }

            string basePath = Path.Combine(publishedWwwroot, "appsettings.json");
            JsonNode merged = File.Exists(basePath)
                ? JsonNode.Parse(await File.ReadAllTextAsync(basePath)) ?? new JsonObject()
                : new JsonObject();
            merged["Auth"] = new JsonObject { ["UseTestProvider"] = true };
            merged["ApiHttpClient"] = new JsonObject { ["BaseAddress"] = "/" };

            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsync(merged.ToJsonString());
        });

        app.Map("/api/{**catch-all}", async ctx =>
        {
            await forwarder.SendAsync(ctx, apiBaseUrl, apiInvoker, ForwarderRequestConfig.Empty);
        });

        PhysicalFileProvider fp = new(publishedWwwroot);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = fp });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = fp,
            ServeUnknownFileTypes = true,
            DefaultContentType = "application/octet-stream",
        });
        app.MapFallback(async ctx =>
        {
            ctx.Response.ContentType = "text/html";
            await ctx.Response.SendFileAsync(Path.Combine(publishedWwwroot, "index.html"));
        });

        await app.StartAsync();
        string addr = app.Urls.First();
        return new SpaHost(app, addr);
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();
}
