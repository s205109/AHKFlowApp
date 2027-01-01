// Blazor has no call that finds the first field with an error, or that scrolls to an element without giving it the focus.
window.ahkFlowEditDialog = {
    goToFirstMessage: function (body) {
        const field = body.querySelector('[aria-invalid="true"]');
        if (!field) {
            // Save was off while it worked, and a button that goes off loses the focus. A field that has it keeps it.
            if (window.ahkFlowFocus.isFree())
                body.parentElement.querySelector('.commit-edit').focus({ preventScroll: true });
            body.querySelector('.mud-alert-text-error, .mud-alert-filled-error, .mud-alert-outlined-error')?.scrollIntoView({ block: 'center' });
            return;
        }

        // A select with a value hides its input and shows a box beside it.
        const target = field.checkVisibility() ? field : field.parentElement.querySelector('[tabindex="0"]');
        target.focus({ preventScroll: true });
        field.closest('.mud-input-control').scrollIntoView({ block: 'center' });
    }
};
