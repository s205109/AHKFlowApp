namespace AHKFlowApp.UI.Blazor.Services;

public interface IUserPreferencesService
{
    event Action<UserPreferences>? OnChange;
    ValueTask<UserPreferences> GetAsync(CancellationToken ct = default);

    /// <summary>Applies the preferences in the app and in this browser, then saves them in the account.</summary>
    /// <returns>The answer of the account. Ok for a user who is not logged in, because there is no account to save in.</returns>
    ValueTask<ApiResult> SetAsync(UserPreferences preferences, CancellationToken ct = default);
}
