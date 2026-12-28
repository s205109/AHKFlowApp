namespace AHKFlowApp.UI.Blazor.Components.Common;

/// <summary>
/// The numbers beside the title of a page, both as the API counts them: the rows that match the filters,
/// and all rows of the user.
/// </summary>
public sealed record ListCount(int Matches, int Total)
{
    /// <summary>The numbers of a list that has no filter.</summary>
    public static ListCount All(int total) => new(total, total);
}
