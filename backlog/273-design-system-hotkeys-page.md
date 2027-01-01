# 273 - Design system hotkeys page

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 8-review

## Summary

The Hotkeys page has the header, the chips and the messages of the design system. Its fields, row buttons and row in edit
still have the look of MudBlazor. This item gives the page the look of the design kit. It also makes the list on a phone work
with the keyboard. Backlog 274 does the same for the editor and the history.

## User story

As an owner, I want the Hotkeys page to look and work like the rest of the design system, so that I can read and change a
hotkey without learning a second kind of field, button or message.

## Acceptance criteria

- [x] Page: the search field and the Action filter have a border on all sides and are 40px high. From 960px, the search
      field is at most 360px wide. Below 960px, both take the full width.
- [x] Page: a button in a row is 36px with an icon of 20px, and it has a tooltip. On a touch screen it reacts in an area
      of 44 by 44px. Known shortcuts uses the same shared class.
- [x] Page: a combination shows in code font without a box, in the table and in the list.
- [x] Page: a description, a combination or an action that is cut off shows its full text on hover.
- [x] Page: a screen reader says the text of the window sign, "Only in …".
- [x] Page: the text of each action chip has a contrast of at least 4.5:1 in light and dark, also on a row under the mouse
      and on a selected row.
- [x] Page: a chosen category chip is solid green, and a screen reader says that it is chosen. Hotstrings has the same.
- [x] Page: a progress line shows at the top of the table while it loads.
- [x] Page: after a failed load without a row in edit, the error takes the place of the table and its pager. With a row in
      edit, the error stands above the table, and the row and the text that the owner typed stay.
- [x] Page: from 960px to 1279px the table does not scroll sideways, the pencil is hidden, and "Open the full editor" is in
      view on every row.
- [x] List: a row opens and closes with the keyboard. Its button has `aria-expanded` and an arrow icon.
- [x] List: in select mode the checkboxes have the look of the design, a screen reader says how many hotkeys are selected,
      and the round Add button is hidden.
- [x] Row in edit: the row has the blue tint of the design. Its fields have a border, also the field with more lines, and an
      error at a field is copper.
- [x] Row in edit: the shortcut warning has its icon and is wide enough to read. The path warning has its icon and stays
      under its field.
- [x] Row in edit: after "Use %USERPROFILE%" the keyboard focus is in the target field.
- [x] No other page changes its look, except the chosen category chip on Hotstrings, and except where this item adds a shared
      class for a later item to use.
- [x] `docs/design/DESIGN.md` is the copy of design-system commit `b943a3efdb157a908dffae0ef67b67489a276cad`, and
      `docs/design/README.md` and the comment in `AhkFlowTheme.cs` name that commit.
- [x] `docs/design/references/hotkeys/` holds the pictures of the kit that this item was built to. `docs/design/README.md`
      has a row for each place where the page differs from the design on purpose.
- [x] `CHANGELOG.md` has a line about the page, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The editor and the history of a hotkey. Backlog 274 covers them.
- The lost line breaks of a Send text in the row. Backlog 275 covers them.
- The Hotstrings page and its dialogs, also its kind chip, but not its chosen category chip. App item A6 covers them.
- The path warning on Hotstrings and Profiles. App items A6 and A7 cover it.
- The height of normal buttons. Backlog 266 covers it.
- The round Add button over the end of the list on a phone. Backlog 272 covers it.
- The API, the rules for a hotkey, and the generated script.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 003, 009 and 014, which are done. This is the first half of app item A5 of the design-system
  adoption design of 2026-12-21, in the design-system repository. The owner split A5 in two on 2026-12-31.
- Based on `main` at `4b19acf9`, which holds backlog 265 (A4), 270 and 271.
- The owner decided on 2026-12-30 that backlog 266 comes before this item. Merge 266 before Execute starts, or each picture
  shows the old height of the buttons.
- The owner decided on 2026-12-31 that backlog 275 also comes before this item. It changes the same field in the row.
- The handover of 2026-12-31 1123 in the design-system repository lists each difference with its place in the code, the
  traps, and the browser tests that hold the look of today.
- The owner answered the open questions of the design stage on 2026-12-31. The spec has the decisions.
- Backlog 258 keeps the row in edit after a failed load. Its acceptance criteria stay true.
- Later, not in this item: a button with only an icon shows its name on hover, and not on keyboard focus. Backlog 277
  solves that for the whole app, with one shared label. It then replaces the `title` that this item adds.
- Known limit of the tests: in the table, no test reads the hover text of a description or of a row button. Both were
  checked once in a browser on 2026-12-31. Backlog 277 replaces the hover text of the row buttons, so its own test covers
  them. A test of the phone list reads all three hover texts there.
- Known limit, older than this item: in an open row of the phone list, a long path or web address without spaces does not
  wrap, and runs past the right edge. `overflow-wrap: break-word` on `.mobile-row-expanded` in `HotkeyMobileList.razor.css`
  is the likely fix. The next item that changes this list can take it along.
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true.
- Spec: `docs/superpowers/specs/2026-12-31-design-system-hotkeys-page-design-273.md`
- Plan: `docs/superpowers/plans/2026-12-31-design-system-hotkeys-page-plan-273.md`
