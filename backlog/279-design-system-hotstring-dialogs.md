# 279 - Design system hotstring dialogs

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 0-intake

## Summary

The hotstring editor, the hotstring history and the import still have the look of MudBlazor. The Tab key also cannot reach
the buttons in their title rows. This item gives the three dialogs the look of the design kit, and repairs that fault in the
history and the import. Backlog 280 repairs it in the editor, and gives the page, its phone list and its row in edit their look.

## User story

As an owner, I want the hotstring editor, the history and the import to look and work like the hotkey dialogs, so that I can
add, change and restore a hotstring without learning a second kind of field, button or message, also with the keyboard alone.

## Acceptance criteria

The design stage can still change a criterion.

- [ ] History and import: the Tab key reaches every button of the title row, and it never leaves the dialog.
- [ ] Import: the form is one centered column of at most 760px, on the color of the page. The title row stands in
      the same column, with the title next to the arrow and a line under the row.
- [ ] Editor and import: every field has a border, also the fields with more lines and a field with an error.
- [ ] Editor: the four kinds are one group of radio buttons: one Tab stop, and the arrow keys choose. A change that would lose
      something still asks first, and "Cancel" keeps the old kind.
- [ ] Editor: the generated code stands in a panel with a border.
- [ ] Editor: the path warning under the Raw code has the look of the design.
- [ ] History: the newest version is chosen when the dialog opens. Each version shows an icon and a color for Edit, Delete or
      Restore, and the chosen version is visible as chosen.
- [ ] Escape closes the history. In the editor it does nothing, so it cannot throw away typed text.
- [ ] Import: each row of the preview shows its status as a chip, and the text of each chip has a contrast of at least 4.5:1.
- [ ] No other page changes its look, except where this item adds a shared class for a later item to use.
- [ ] `docs/design/references/hotstring-dialogs/` holds the pictures of the kit that this item was built to.
      `docs/design/README.md` has a row for each place where the dialogs differ from the design on purpose.
- [ ] `CHANGELOG.md` has a line about the dialogs, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The Hotstrings page, its phone list, its row in edit and its kind chip. Backlog 280 covers them.
- The Hotkeys page and its dialogs. Backlog 273 and 274 did them.
- The API, the rules for a hotstring, the rules of the import, and the generated script.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 003, 009 and 014, which are done. This is the second half of app item A6 of the
  design-system adoption. The owner split A6 in two on 2027-01-02, in the same way as A5 (backlog 273 and 274).
- Comes after backlog 280. Pickup makes a worktree of its own, from `main` after 280 has merged. This item was only filed in
  the worktree of 280.
- Uses what backlog 274 made: `EditDialogFrame`, `title-in-content`, `TileRadioGroup`, the `Bordered` setting of
  `AhkCodePreviewPanel`, and the shared styles of the history.
- The fault with Tab: MudBlazor 9.3.0 draws `TitleContent` outside its focus trap, and the three hotstring dialogs have their
  buttons there. Backlog 274 found the cause and repaired the hotkey dialogs.
  A test in the running app on 2027-01-02 confirmed it: after 40 presses of Tab, no title button had the focus in any of the
  three. In a history without versions, Tab goes to the page behind the dialog.
- After "Import" closes, the focus is probably lost. Both Import buttons are off while the dialog is open, and the review of
  backlog 280 found that fault at the Add button. Nobody has tried it for Import yet.
- Backlog 280 took the title row, the column and the focus of the editor on 2027-01-02, with `EditDialogFrame`. The form inside it
  is still for this item.
- `docs/design/README.md` has a row about the header of the generated code. It says that app item A6 can change it, because
  the hotkey editor and the hotstring editor share that panel.
- The path warning came from backlog 280 on 2027-01-02, because it only exists in the editor, under the Raw code.
- Spec: none yet — the design stage writes it.
- Plan: none yet — the plan stage writes it.
