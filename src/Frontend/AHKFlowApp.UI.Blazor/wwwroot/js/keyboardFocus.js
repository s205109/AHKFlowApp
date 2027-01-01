// Two rules for the keyboard focus, for a page that moves it.
window.ahkFlowFocus = {
    // True when no control has the focus. A button that was turned off a moment ago can still be the active
    // element, because the browser takes its focus away later.
    isFree: () => document.activeElement === document.body || document.activeElement.disabled
};

// Enter presses a button when the key goes down. When the page then moves the focus to a key field, the same Enter
// goes up in that field. MudAutocomplete opens its list on that. A KeyPicker with OpenOnFocus="false" must not open
// by itself, so it does not get that Enter.
(() => {
    let enterWentDownOn = null;

    document.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.repeat)
            enterWentDownOn = event.target;
    }, true);

    document.addEventListener('keyup', event => {
        if (event.key !== 'Enter')
            return;

        if (event.target !== enterWentDownOn && event.target.matches('[data-open-on-focus="false"]'))
            event.stopPropagation();
        enterWentDownOn = null;
    }, true);
})();
