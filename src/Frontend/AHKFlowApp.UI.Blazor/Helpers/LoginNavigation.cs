using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace AHKFlowApp.UI.Blazor.Helpers;

/// <summary>The one way to log in, for the bar and for the sign-in gate.</summary>
internal static class LoginNavigation
{
    private const string LoginPath = "authentication/login";

    /// <summary>Starts the login. The user comes back to the page they are on.</summary>
    public static void LogIn(this NavigationManager navigation)
    {
        // A return to a page under authentication/ would show an old error, so the user goes to Home from there.
        if (!navigation.ToBaseRelativePath(navigation.Uri).StartsWith("authentication/", StringComparison.OrdinalIgnoreCase))
        {
            navigation.NavigateToLogin(LoginPath);
            return;
        }

        navigation.NavigateToLogin(LoginPath, new InteractiveRequestOptions
        {
            Interaction = InteractionType.SignIn,
            ReturnUrl = navigation.BaseUri,
        });
    }
}
