using Microsoft.Playwright;

namespace AHKFlowApp.E2E.Tests.Fixtures;

/// <summary>Answers of the API that a test gives itself.</summary>
internal static class ApiAnswer
{
    /// <summary>Refuses a request. Chromium needs the header, because the API has another port.</summary>
    internal static readonly RouteFulfillOptions Refused = new()
    {
        Status = 400,
        Body = "{}",
        ContentType = "application/problem+json",
        Headers = new Dictionary<string, string> { ["access-control-allow-origin"] = "*" },
    };
}
