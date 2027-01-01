# 274 - Design system hotkey dialogs

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

The hotkey editor and the hotkey history still have the look of MudBlazor. This item gives both dialogs the look of the
design kit. Backlog 273 does the same for the Hotkeys page, its phone list and its row in edit.

## User story

As an owner, I want the hotkey editor and the history to look and work like the rest of the design system, so that I can
change and restore a hotkey without learning a second kind of field, button or message.

## Acceptance criteria

The design stage can still change a criterion.

- [x] Editor: the form is one centered column of at most 760px, on the color of the page. The title row stands in the same
      column, with the title next to the arrow and a line under the row.
- [x] Editor: every field has a border, also the fields with more lines and a field with an error. The Ctrl, Alt, Shift and
      Win checkboxes go on to a next line when there is no room, and each group has a name for a screen reader.
- [x] Editor: the seven actions take one line at 1440px and wrap at 375px. The chosen one is solid green, and a screen
      reader says which one is chosen. They are one group of radio buttons: one Tab stop, and the arrow keys choose.
- [x] Editor: the generated code stands in a panel with a border.
- [x] Editor: after "Use %USERPROFILE%" the keyboard focus is in the Target field.
- [x] Editor: it opens with the focus in Key, and the list of keys stays closed until a click or typing.
- [x] Editor: after a Save that fails, the first message is in view. When it belongs to a field, that field has the focus.
- [x] Both dialogs: the Tab key reaches every button of the title row.
- [x] Escape closes the history. In the editor it does nothing, so it cannot throw away typed text.
- [x] History: the newest version is chosen when the dialog opens. Each version shows an icon and a color for Edit, Delete
      or Restore, and the chosen version is visible as chosen.
- [x] No other page changes its look, except where this item adds a shared class for a later item to use.
- [x] `docs/design/references/hotkey-dialogs/` holds the pictures of the kit that this item was built to.
      `docs/design/README.md` has a row for each place where the dialogs differ from the design on purpose.
- [x] `CHANGELOG.md` has a line about the dialogs, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The Hotkeys page, its phone list and its row in edit. Backlog 273 covers them.
- The Hotstrings page and its dialogs. App item A6 covers them.
- The API, the rules for a hotkey, and the generated script.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 003, 009 and 014, which are done. This is the second half of app item A5 of the
  design-system adoption. The owner split A5 in two on 2026-12-31, in the design stage of backlog 273.
- Comes after backlog 273, which makes the shared look of a field: the error color, a field with more lines, and a border for
  `EntityMultiSelect`.
- Make the frame of the editor so that the hotstring editor of A6 can use it too.
- Facts from the design stage of 273, from the running app on 2026-12-31:
  - MudBlazor 9.3.0 gives each action button the role `checkbox`. The kit uses radio buttons, where one Tab reaches the group
    and the arrow keys choose. The design stage decides which of the two the app gets.
  - The shared field class gives a label the color of a panel. The dialog has the color of the page, so the label needs that
    color there.
  - `BrokenRuleCheck` stays. `MudSelect` clears an error from outside when it checks itself.
  - The editor opens in the full window. The history dialog was 528px wide, and the kit has 660px.
- Spec: `docs/superpowers/specs/2027-01-01-design-system-hotkey-dialogs-design-274.md`
- Plan: `docs/superpowers/plans/2027-01-01-design-system-hotkey-dialogs-plan-274.md`
