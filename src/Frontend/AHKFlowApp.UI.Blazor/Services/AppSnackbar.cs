using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using MudBlazor;

namespace AHKFlowApp.UI.Blazor.Services;

/// <summary>
/// Every toast of the app. This is the one place for how a toast looks, where it is and how long it stays.
/// The rest of the look is in <c>design-system.css</c>, under "Toasts".
/// </summary>
/// <remarks>
/// MudBlazor has one time for all toasts, so this class gives a warning and an error their own. The app adds only
/// text. A toast that is added in another form keeps the time of a success.
/// </remarks>
internal sealed class AppSnackbar(NavigationManager navigation, TimeProvider time)
    : SnackbarService(navigation, time, Options.Create(Settings())), ISnackbar
{
    private const int LongMilliseconds = 8000;

    Snackbar? ISnackbar.Add(string message, Severity severity, Action<SnackbarOptions>? configure, string? key) =>
        Add(message, severity, options =>
        {
            // A warning or an error can hold several messages from the API, and no other place shows them.
            if (severity is Severity.Warning or Severity.Error)
                options.VisibleStateDuration = LongMilliseconds;

            configure?.Invoke(options);
        }, key);

    private static SnackbarConfiguration Settings() => new()
    {
        PositionClass = Defaults.Classes.Position.BottomRight,
        MaxDisplayedSnackbars = 3,
        VisibleStateDuration = 3000,
        ShowTransitionDuration = 200,
        HideTransitionDuration = 200,
        MaximumOpacity = 100,
        SnackbarVariant = Variant.Text,
        IconSize = Size.Small,
    };
}
