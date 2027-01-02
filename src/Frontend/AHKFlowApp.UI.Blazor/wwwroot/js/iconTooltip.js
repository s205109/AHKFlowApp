// One label for the whole app shows the name of the icon button that has the mouse or the keyboard focus (backlog
// 277). The name is in data-tooltip on the button. A title does not show for the keyboard, and a MudTooltip around
// each button puts one popover per button in the page, so 400 in a list of 100 rows.
(() => {
    const DELAY = 400; // ms
    const EDGE = 8; // px, the least space between the label and the edge of the window
    const GAP = 10; // px, between the label and the button, as MudTooltip has
    const STEP = 6; // px, the most space between two points that are checked on a button

    // A screen reader reads the aria-label of the button, so it must not read this text too.
    const label = document.createElement('div');
    label.className = 'mud-tooltip mud-tooltip-default icon-tooltip';
    label.setAttribute('aria-hidden', 'true');
    label.hidden = true;
    document.body.append(label);

    let hovered; // the button under the mouse
    let focused; // the button that has the focus ring, so not after a click with the mouse
    let target; // the one of the two that the label is for
    let mouseAt;
    let timer = 0;
    let frame = 0;

    // A disabled button gets no mouse events. An element around it with data-tooltip-area gets them for it.
    const buttonAt = node => {
        const found = node?.closest?.('[data-tooltip], [data-tooltip-area]');
        return found?.hasAttribute('data-tooltip-area') ? found.querySelector('[data-tooltip]') : found;
    };

    const hide = () => {
        clearTimeout(timer);
        cancelAnimationFrame(frame);
        label.hidden = true;
        label.textContent = '';
    };

    // Takes the first of these buttons that is in the page. Escape hides the label and leaves the target, so the label
    // comes back only for another button.
    const show = (...buttons) => {
        const next = buttons.find(button => button?.isConnected);
        if (next === target)
            return;

        target = next;
        hide();
        if (target)
            timer = setTimeout(follow, DELAY);
    };

    const inside = (place, room) => Math.max(EDGE, Math.min(place, room - EDGE));

    // Places from 1px inside one side to 1px inside the other, at most STEP apart.
    const across = (start, size) => {
        const steps = Math.ceil((size - 2) / STEP);
        return Array.from({ length: steps + 1 }, (_, step) => start + 1 + step * (size - 2) / steps);
    };

    // A button that is partly under the bar, or partly outside the window or a table that scrolls, still has a name.
    // The mouse on any part of it counts. For the keyboard, one point of a grid over the button must be in view, so a
    // corner counts too. The center is first, because it is almost always in view.
    const inView = ({ left, top, width, height }) => {
        const isAt = (x, y) => buttonAt(document.elementFromPoint(x, y)) === target;
        return (target.closest('[data-tooltip-area]') ?? target).matches(':hover')
            || isAt(left + width / 2, top + height / 2)
            || across(left, width).some(x => across(top, height).some(y => isAt(x, y)));
    };

    // Runs in each frame while the label shows. So the label follows a scroll, a new size of the window and a new
    // name, and it goes away with its button.
    const follow = () => {
        if (!target.isConnected) {
            show(hovered, focused);
            return;
        }

        const button = target.getBoundingClientRect();
        const middle = button.left + button.width / 2;

        // Nothing to name while no part of the button is in view.
        label.hidden = !inView(button);
        if (!label.hidden) {
            if (label.textContent !== target.dataset.tooltip)
                label.textContent = target.dataset.tooltip;

            const { width, height } = label.getBoundingClientRect();
            const { clientWidth, clientHeight } = document.documentElement;
            const above = button.top - GAP - height;
            // With no room on either side, the label covers a part of the button.
            const top = above >= EDGE ? above : inside(button.bottom + GAP, clientHeight - height);
            label.style.left = `${inside(middle - width / 2, clientWidth - width)}px`;
            label.style.top = `${top}px`;
        }

        frame = requestAnimationFrame(follow);
    };

    const listen = (type, listener) => document.addEventListener(type, listener, { capture: true, passive: true });
    const placeOf = event => `${event.screenX} ${event.screenY}`;

    // The last thing that the owner did decides: the mouse that moved, or the focus that moved.
    listen('pointerover', event => {
        // A tap runs the action at once, so a label has no use there.
        if (event.pointerType === 'touch')
            return;

        hovered = buttonAt(event.target);
        // A page that scrolls puts another button under a mouse that rests. That is not a move of the mouse.
        if (placeOf(event) === mouseAt)
            show(focused, hovered);
        else
            show(hovered, focused);
    });

    // A move inside one button gives no pointerover.
    listen('pointermove', event => {
        if (event.pointerType === 'touch' || placeOf(event) === mouseAt)
            return;

        mouseAt = placeOf(event);
        show(hovered, focused);
    });

    // Without a related target the mouse left the window.
    listen('pointerout', event => {
        if (event.relatedTarget)
            return;

        hovered = null;
        show(focused);
    });

    // No button has the focus ring any more.
    const dropFocus = () => {
        focused = null;
        show(hovered);
    };

    // A click on the button that has the focus does not move the focus, so it gives no focusin.
    listen('pointerdown', dropFocus);
    listen('focusout', dropFocus);

    listen('focusin', event => {
        focused = event.target.matches(':focus-visible') ? buttonAt(event.target) : null;
        show(focused, hovered);
    });

    listen('keydown', event => {
        if (event.key === 'Escape')
            hide();
    });
})();
