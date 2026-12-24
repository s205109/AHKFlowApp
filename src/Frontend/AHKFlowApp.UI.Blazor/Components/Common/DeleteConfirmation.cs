using MudBlazor;

namespace AHKFlowApp.UI.Blazor.Components.Common;

/// <summary>Asks the owner before a delete. Every delete in the app goes through here.</summary>
internal static class DeleteConfirmation
{
    /// <returns><c>true</c> only when the owner chose to delete.</returns>
    internal static async Task<bool> ConfirmDeleteAsync(
        this IDialogService dialogs, string title, string message, string confirmLabel = "Delete")
    {
        var parameters = new DialogParameters<ConfirmDeleteDialog>
        {
            { dialog => dialog.Message, message },
            { dialog => dialog.ConfirmLabel, confirmLabel },
        };

        IDialogReference reference = await dialogs.ShowAsync<ConfirmDeleteDialog>(
            title, parameters, new DialogOptions { CloseOnEscapeKey = true });

        return await reference.Result is { Canceled: false };
    }
}
