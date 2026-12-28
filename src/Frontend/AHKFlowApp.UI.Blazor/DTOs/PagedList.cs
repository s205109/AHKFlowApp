namespace AHKFlowApp.UI.Blazor.DTOs;

public sealed record PagedList<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage)
{
    // The items without any filter. An answer without this field leaves it equal to TotalCount.
    public int UnfilteredTotalCount { get; init; } = TotalCount;
}
