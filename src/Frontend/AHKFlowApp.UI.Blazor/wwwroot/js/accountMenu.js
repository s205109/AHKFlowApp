// MudBlazor's menu button does not say whether its menu is open. A screen reader needs that.
window.ahkFlowAccountMenu = {
    setExpanded: function (element, open) {
        element?.querySelector('button')?.setAttribute('aria-expanded', open ? 'true' : 'false');
    }
};
