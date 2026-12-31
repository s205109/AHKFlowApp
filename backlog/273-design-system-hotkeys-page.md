# 273 - Design system hotkeys page

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 2-design

## Summary

The Hotkeys page has the header, the chips and the messages of the design system. Its fields, row buttons, row in edit,
editor and history still have the look of MudBlazor. This item gives the page and its two dialogs the look of the design
kit. It also makes the list on a phone work with the keyboard.

## User story

As an owner, I want the Hotkeys page and its dialogs to look and work like the rest of the design system, so that I can
read, change and restore a hotkey without learning a second kind of field, button or message.

## Acceptance criteria

The design stage can still change a criterion. Its open questions are in the notes.

- [ ] Page: the search field and the Action filter have a border on all sides and are 40px high. The search field is at
      most 360px wide.
- [ ] Page: a button in a row is 36px with an icon of 20px, and it has a tooltip. On a touch screen it reacts in an area
      of 44 by 44px. Known shortcuts uses the same shared class.
- [ ] Page: a combination shows in code font without a box, in the table and in the list.
- [ ] Page: a description, a combination or an action that is cut off shows its full text on hover.
- [ ] Page: a screen reader says the text of the window sign, "Only in …".
- [ ] Page: the text of each action chip has a contrast of at least 4.5:1 in light and dark, also on a row under the mouse
      and on a selected row.
- [ ] Page: a progress line shows above the table while it loads.
- [ ] Page: after a failed load the error takes the place of the table and its pager, and text that the owner typed in a
      row in edit is not lost.
- [ ] List: a row opens and closes with the keyboard. Its button has `aria-expanded` and an arrow icon.
- [ ] List: in select mode the checkboxes have the look of the design, a screen reader says how many hotkeys are selected,
      and the round Add button is hidden.
- [ ] Row in edit: the row has the blue tint of the design, and its fields have a border.
- [ ] Row in edit: the shortcut warning has its icon and is wide enough to read. The path warning has its icon and stays
      under its field.
- [ ] Row in edit: a save of a Send text hotkey with more lines keeps its line breaks.
- [ ] Editor: the form is one centered column of at most 760px, on the color of the page. The title row stands in the same
      column, with the title next to the arrow and a line under the row.
- [ ] Editor: every field has a border, also the fields with more lines and a field with an error. The Ctrl, Alt, Shift and
      Win checkboxes go on to a next line when there is no room, and each group has a name for a screen reader.
- [ ] Editor: the seven actions take one line at 1440px and wrap at 375px. The chosen one is solid green, and a screen
      reader says which one is chosen.
- [ ] Editor: the generated code stands in a panel with a border.
- [ ] History: the newest version is chosen when the dialog opens. Each version shows an icon and a color for Edit, Delete
      or Restore, and the chosen version is visible as chosen.
- [ ] No other page changes its look, except where this item adds a shared class for a later item to use.
- [ ] `docs/design/DESIGN.md` is the copy of design-system commit `b943a3efdb157a908dffae0ef67b67489a276cad`, and
      `docs/design/README.md` and the comment in `AhkFlowTheme.cs` name that commit.
- [ ] `docs/design/references/hotkeys/` holds the pictures of the kit that this item was built to. `docs/design/README.md`
      has a row for each place where the page differs from the design on purpose.
- [ ] `CHANGELOG.md` has a line about the page, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The Hotstrings page and its dialogs, also its kind chip. App item A6 covers them.
- The path warning on Hotstrings and Profiles. App items A6 and A7 cover it.
- The height of normal buttons. Backlog 266 covers it.
- The round Add button over the end of the list on a phone. Backlog 272 covers it.
- The API, the rules for a hotkey, and the generated script.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 003, 009 and 014, which are done. This is app item A5 of the design-system adoption
  design of 2026-12-21, in the design-system repository.
- Based on `main` at `4b19acf9`, which holds backlog 265 (A4), 270 and 271.
- The owner decided on 2026-12-30 that backlog 266 comes before this item. The design stage does not need it. Merge 266
  before Execute starts, or each picture shows the old height of the buttons.
- The handover of 2026-12-31 1123 in the design-system repository lists each difference with its place in the code, the
  traps, and the browser tests that hold the look of today. It was written from the code. Nobody has looked at the running
  page yet, so the design stage starts with that.
- Open questions for the design stage:
  1. One item or two? The suggestion is two: the page with the row in edit, then the two dialogs.
  2. Where does the shortcut warning go in `MudDataGrid`, a row of its own or the Hotkey column?
  3. What does a failed load hide while a row is in edit?
  4. How does the row edit a Send text hotkey with more lines?
  5. What color has an error at a field?
  6. How does a field with more lines look?
  7. How high is a field in the row in edit?
  8. Does the table scroll sideways in a narrow window?
  9. Does Hotstrings get the same keyboard button for its list later, and so a shared one?
- Backlog 258 keeps the row in edit after a failed load. Its acceptance criteria stay true.
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true.
- Spec: none — the design stage writes it.
- Plan: none — the plan stage writes it.
