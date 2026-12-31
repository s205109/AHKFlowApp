namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>
/// Numbers the saves of Settings for as long as the app runs. A page does not live that long, so a save of an
/// earlier visit can still answer after a newer one started.
/// </summary>
internal sealed class SettingsSaveOrder
{
    private readonly LoadSequence _saves = new();

    /// <summary>Starts a save, which makes every earlier save an old one.</summary>
    public int Start() => _saves.Start();

    public bool IsNewest(int save) => _saves.IsNewest(save);
}
