namespace AHKFlowApp.UI.Blazor.Auth;

/// <summary>
/// Tells the app that a request failed because the session expired. <c>CONTEXT.md</c> says what that is.
/// </summary>
/// <remarks>
/// One instance for the whole app. <c>IHttpClientFactory</c> makes its handlers in a scope of their own, so a handler
/// cannot reach the toasts of the page.
/// </remarks>
internal sealed class ExpiredSession
{
    private static readonly HttpRequestOptionsKey<bool> ExpiredKey = new("AHKFlowApp.ExpiredSession");

    public event Action? Reported;

    /// <summary>Marks the request, so the caller shows no error of its own, and tells the app.</summary>
    public void Report(HttpRequestMessage request)
    {
        request.Options.Set(ExpiredKey, true);
        Reported?.Invoke();
    }

    public static bool WasReportedFor(HttpRequestMessage request) =>
        request.Options.TryGetValue(ExpiredKey, out bool expired) && expired;
}
