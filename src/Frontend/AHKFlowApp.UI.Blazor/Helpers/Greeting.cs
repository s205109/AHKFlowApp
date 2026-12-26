namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>
/// The time-of-day words of the greeting in the app bar, e.g. "Good morning". The bar adds the name,
/// in bold.
/// </summary>
public static class Greeting
{
    public static string Words(TimeProvider clock) => Words(clock.GetLocalNow());

    public static string Words(DateTimeOffset localNow) => localNow.Hour switch
    {
        < 12 => "Good morning",
        < 18 => "Good afternoon",
        _ => "Good evening",
    };
}
