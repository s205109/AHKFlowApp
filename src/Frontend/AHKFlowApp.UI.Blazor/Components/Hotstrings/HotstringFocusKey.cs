namespace AHKFlowApp.UI.Blazor.Components.Hotstrings;

/// <summary>The names in <c>data-focus</c>, by which the page finds the button of a hotstring that gets the focus back.</summary>
internal static class HotstringFocusKey
{
    /// <summary>The pencil in the table, or the arrow button in the phone list.</summary>
    internal static string Row(Guid? id) => $"row-{id}";

    /// <summary>Edit in an open row of the phone list.</summary>
    internal static string Edit(Guid? id) => $"edit-{id}";
}
