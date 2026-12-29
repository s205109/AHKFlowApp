namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>
/// Numbers the loads of one list. A load that is no longer the newest one must not change what the
/// list shows, because its answer is older than the rows on the screen.
/// </summary>
internal sealed class LoadSequence
{
    private int _newest;

    /// <summary>Starts a load, which makes every earlier load an old one.</summary>
    public int Start() => ++_newest;

    public bool IsNewest(int load) => load == _newest;
}
