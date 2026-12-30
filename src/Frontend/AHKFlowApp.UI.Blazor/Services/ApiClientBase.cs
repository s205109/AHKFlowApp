using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AHKFlowApp.UI.Blazor.Auth;
using AHKFlowApp.UI.Blazor.DTOs;
using Polly;

namespace AHKFlowApp.UI.Blazor.Services;

public abstract class ApiClientBase(HttpClient httpClient)
{
    protected HttpClient HttpClient { get; } = httpClient;

    protected async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, HttpContent? content, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(method, path) { Content = content };
            using HttpResponseMessage resp = await HttpClient.SendAsync(req, ct);
            if (resp.IsSuccessStatusCode)
            {
                T? value = await resp.Content.ReadFromJsonAsync<T>(ct);
                return value is null ? ApiResult<T>.Failure(ApiResultStatus.ServerError, null) : ApiResult<T>.Ok(value);
            }
            ApiProblemDetails? problem = await TryReadProblem(resp, ct);
            return ApiResult<T>.Failure(MapStatus(req, resp), problem);
        }
        catch (Exception ex) when (IsNoAnswer(ex, ct)) { return ApiResult<T>.Failure(ApiResultStatus.NetworkError, null); }
    }

    protected Task<ApiResult> SendNoContentAsync(HttpMethod method, string path, CancellationToken ct) =>
        SendNoContentAsync(method, path, content: null, ct);

    protected async Task<ApiResult> SendNoContentAsync(
        HttpMethod method, string path, HttpContent? content, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(method, path) { Content = content };
            using HttpResponseMessage resp = await HttpClient.SendAsync(req, ct);
            if (resp.StatusCode == HttpStatusCode.NoContent) return ApiResult.Ok();
            ApiProblemDetails? problem = await TryReadProblem(resp, ct);
            return ApiResult.Failure(MapStatus(req, resp), problem);
        }
        catch (Exception ex) when (IsNoAnswer(ex, ct)) { return ApiResult.Failure(ApiResultStatus.NetworkError, null); }
    }

    // True when no answer arrived: the network failed, or a time limit passed. HttpClient cancels a call
    // that takes too long, and the resilience handler throws an ExecutionRejectedException. A caller that
    // cancels its own call still gets the exception.
    protected static bool IsNoAnswer(Exception ex, CancellationToken ct) => ex switch
    {
        HttpRequestException or ExecutionRejectedException => true,
        OperationCanceledException => !ct.IsCancellationRequested,
        _ => false,
    };

    protected static async Task<ApiProblemDetails?> TryReadProblem(HttpResponseMessage resp, CancellationToken ct)
    {
        try { return await resp.Content.ReadFromJsonAsync<ApiProblemDetails>(ct); }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or IOException) { return null; }
    }

    protected static ApiResultStatus MapStatus(HttpRequestMessage request, HttpResponseMessage response) => response.StatusCode switch
    {
        HttpStatusCode.Unauthorized when ExpiredSession.WasReportedFor(request) => ApiResultStatus.SessionExpired,
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => ApiResultStatus.Validation,
        HttpStatusCode.NotFound => ApiResultStatus.NotFound,
        HttpStatusCode.Conflict => ApiResultStatus.Conflict,
        HttpStatusCode.Unauthorized => ApiResultStatus.Unauthorized,
        HttpStatusCode.Forbidden => ApiResultStatus.Forbidden,
        _ => ApiResultStatus.ServerError,
    };
}
