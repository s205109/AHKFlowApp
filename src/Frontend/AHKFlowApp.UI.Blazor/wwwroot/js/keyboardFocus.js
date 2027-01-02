// Rules for the keyboard focus, for a page that moves it.
window.ahkFlowFocus = {
    // True when no control has the focus. A click on an empty place gives the focus to the page container, and a
    // click on the page title to the title. Neither is a control. A button that was turned off a moment ago can still
    // be the active element, because the browser takes its focus away later. The answer is always true or false:
    // Blazor fails on an undefined, and most elements have no "disabled".
    isFree: () => {
        const active = document.activeElement;
        return !active || active === document.body || active.disabled === true || active.matches('#main-content, h1');
    },

    // Gives the focus to the first of these selectors that has an element that shows and is on. A control that stands
    // in the page twice, one for a wide and one for a narrow window, shows once.
    goToFirstShown: selectors => {
        if (!window.ahkFlowFocus.isFree())
            return;

        for (const selector of selectors) {
            const shown = [...document.querySelectorAll(selector)]
                .find(element => element.checkVisibility() && !element.matches(':disabled'));
            if (shown) {
                shown.focus();
                return;
            }
        }
    }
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
