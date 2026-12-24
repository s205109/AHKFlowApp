using AHKFlowApp.UI.Blazor.Components.Common;
using MudBlazor;
using NSubstitute;

namespace AHKFlowApp.UI.Blazor.Tests.Components.Common;

/// <summary>
/// Answers the delete confirmation for a page test. Without an answer the confirmation never
/// resolves in bUnit, and the delete handler stays suspended.
/// </summary>
internal static class DeleteConfirmationStub
{
    internal static IDialogService Answering(bool confirmed)
    {
        IDialogReference reference = Substitute.For<IDialogReference>();
        reference.Result.Returns(Task.FromResult<DialogResult?>(
            confirmed ? DialogResult.Ok(true) : DialogResult.Cancel()));

        IDialogService dialogs = Substitute.For<IDialogService>();
        dialogs.ShowAsync<ConfirmDeleteDialog>(
            Arg.Any<string?>(), Arg.Any<DialogParameters>(), Arg.Any<DialogOptions?>())
            .Returns(Task.FromResult(reference));
        return dialogs;
    }

    /// <summary>A null argument means that the test does not check it.</summary>
    internal static void ReceivedDeleteConfirmation(
        this IDialogService dialogs, string? title = null, string? message = null) =>
        _ = dialogs.Received(1).ShowAsync<ConfirmDeleteDialog>(
            Arg.Is<string?>(actual => title == null || actual == title),
            Arg.Is<DialogParameters>(actual =>
                message == null || actual.Get<string>(nameof(ConfirmDeleteDialog.Message)) == message),
            Arg.Any<DialogOptions?>());

    internal static void DidNotReceiveDeleteConfirmation(this IDialogService dialogs) =>
        _ = dialogs.DidNotReceive().ShowAsync<ConfirmDeleteDialog>(
            Arg.Any<string?>(), Arg.Any<DialogParameters>(), Arg.Any<DialogOptions?>());
}
