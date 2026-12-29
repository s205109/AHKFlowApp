// The box of a "+2" button closes on Escape and on a click outside it. The focus can be anywhere then,
// and MudBlazor draws the box in another part of the page, so the document listens while it is open.
window.ahkFlowMoreChips = {
    open: new Map(),

    listen: function (boxId, root, component) {
        const listeners = new AbortController();
        const options = { capture: true, signal: listeners.signal };

        const box = document.getElementById(boxId);
        const list = box.querySelector('.more-chips-list');
        const hint = box.querySelector('.more-chips-hint');
        const isTooLong = () => list.scrollHeight > list.clientHeight;

        // It also runs once at the start, and again when the window gets another height. The hint takes room
        // from the list, so measure without it. Otherwise it can stay when all names fit.
        const size = new ResizeObserver(() => {
            hint.hidden = true;
            hint.hidden = !isTooLong();
        });
        size.observe(list);
        listeners.signal.addEventListener('abort', () => size.disconnect());

        // Enter or Space on another control makes a click without a press, so the script listens for both.
        const closeFromOutside = event => {
            if (!root.contains(event.target) && !box.contains(event.target))
                component.invokeMethodAsync('CloseAsync', false);
        };
        document.addEventListener('pointerdown', closeFromOutside, options);
        document.addEventListener('click', closeFromOutside, options);

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape')
                component.invokeMethodAsync('CloseAsync', true);

            // The focus stays on the button, so the arrow keys scroll a long list.
            const step = { ArrowDown: 40, ArrowUp: -40 }[event.key];
            if (step && root.contains(event.target) && isTooLong()) {
                list.scrollBy(0, step);
                event.preventDefault();
            }
        }, options);

        this.open.set(boxId, listeners);
    },

    stop: function (boxId) {
        this.open.get(boxId)?.abort();
        this.open.delete(boxId);
    }
};
