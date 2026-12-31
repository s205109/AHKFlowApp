# 277 - Icon buttons do not show their name

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 1-pickup

## Summary

Most buttons with only an icon show no name on the screen, not with the mouse and not with the keyboard. After this item,
one small label for the whole app shows the name of the icon button that has the mouse or the keyboard focus.

## User story

As a user who does not know every icon, I want to see the name of a button before I press it, so that I do not have to
guess what it does. I want this with the mouse and with the keyboard.

## Acceptance criteria

- [ ] Every icon button that is not disabled shows its name when the mouse rests on it, on every page, in every dialog and
      in the app bar.
- [ ] The same button shows the same name when it gets the focus from the keyboard. A mouse click does not leave the label
      on the screen.
- [ ] Escape hides the label, and the focus stays on the button.
- [ ] The label is never cut off by a table cell, a dialog or the edge of the window.
- [ ] The page holds one label, and not one for each button. A list of 100 rows has the same number of labels as a list of
      10 rows.
- [ ] No icon button shows two labels at the same time. A button with the shared label has no `title`.
- [ ] A screen reader still gets the full name, such as "Delete Launch Notepad". The label shows the short name, such as
      "Delete".
- [ ] The round Add and Import buttons on Hotstrings have an `aria-label`.
- [ ] A test fails when an icon button in the app has no name for the label.
- [ ] A browser test moves the focus with the Tab key and reads the label of a row button.
- [ ] `src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md` says how a new icon button gets its label.
- [ ] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The reason why a button is off. `BlockedIconButton` and the `MudTooltip` around some buttons keep showing it.
- A label on touch. A tap runs the action at once.
- Buttons that MudBlazor makes itself, such as the page buttons under a table.
- The look of the icon buttons.

## Notes / dependencies

- Counted on `main` at `39e54f2f`: the app has 47 `MudIconButton` elements. 39 of them show no name, 2 have a `title`, and
  6 are inside a `MudTooltip`. All 47 have a name for a screen reader.
- `docs/design/DESIGN.md` already asks for this
  (`docs/design/DESIGN.md:607`, "icon-only buttons always carry an `aria-label` (and a tooltip)").
- The round buttons on Hotstrings have no name at all, not even for a screen reader
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:255`, "import-hotstring-fab") and
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:260`, "add-hotstring-fab").
- Chosen on 2026-12-31, after a prototype with four variants: one shared label. A small script moves it to the button that
  has the mouse or the focus.
- Not chosen:
  - A `title` on each button. The browser does not show it for the keyboard.
  - A label in CSS only. The row buttons on Hotkeys stand in cells with `overflow: hidden`, so the label is cut off
    (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor.css:36`, "overflow: hidden;"). Each page
    then needs its own exception.
  - A `MudTooltip` around each button. A page of 100 rows with four buttons each then holds 400 popovers.
- Known cost of the choice: the label covers a part of what is next to the button for as long as it shows.
- The plan decides these points: where the short name is stored, the delay before the label shows, the side of the button it
  stands on, and what Escape does inside a dialog, where it also closes the dialog.
- Builds on backlog 273, which gives the row buttons of Hotkeys their design and a `title`. Start after 273 has merged. The
  best moment is before the Hotstrings page gets the new design.
- The design is the `Tooltip` component of the design system. It shows on hover and on keyboard focus, and it stands above a
  dialog.
- Backlog 168 owns the focus ring and the names for a screen reader. Its acceptance criteria stay true.
- Spec: none — this item holds the choice, and `DESIGN.md` says what must happen.
- Plan: none — the plan stage writes it.
