using MudBlazor;

namespace AHKFlowApp.UI.Blazor.Components.Common;

/// <summary>
/// Radio buttons that look like tiles, for a choice that always has a value. The look is the class
/// <c>radio-tiles</c> in design-system.css.
/// </summary>
/// <remarks>MudRadio clears its group on Backspace. Then no tile looks chosen while the form keeps its value.</remarks>
public sealed class TileRadioGroup<T> : MudRadioGroup<T>
{
    public TileRadioGroup() => InputClass = "radio-tiles";

    protected override Task ResetValueAsync() => Task.CompletedTask;
}
