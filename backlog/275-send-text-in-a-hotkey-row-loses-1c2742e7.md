# 275 - Send text in a hotkey row loses its line breaks

## Metadata

- **Epic**: Hotkeys
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A Send text hotkey can hold more lines. When the owner changes that text in the row of the table, the save removes every
line break. The app says nothing about it, so the owner loses data without knowing it.

## User story

As an owner, I want the line breaks of a Send text to stay when I change the text in the row, so that my hotkey still types
what I wrote.

## Acceptance criteria

- [x] A Send text with line breaks shows its lines in the row in edit, in a field of three lines.
- [x] After a change to that text and a save, every line break that the owner did not remove is still in the stored text.
- [x] A Send text without a line break still shows in a field of one line.
- [x] The field keeps its number of lines and the keyboard focus while the owner types, also when they remove the last line
      break.
- [x] `CHANGELOG.md` has a line about the line breaks, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The look of the fields and of the row in edit. Backlog 273 covers it.
- The editor dialog. Its field has four lines.
- The Hotstrings page. Its field in the row has three lines already.
- The Description field. It has one line in the row and in the editor, so the app itself makes no description with a line
  break.

## Notes / dependencies

- Cause: the row shows the text in a field of one line
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:963`, "<MudTextField T="). <!-- citation-check:ignore: the fix moved this line --> A browser removes
  line breaks from the value of an `input` element. The first typed letter sends the shortened text back to the app.
- Seen in the running app on 2026-12-31. The stored text was `One\nTwo\nThree`. After one typed `!` and a save it was
  `OneTwoThree!`. A save without a change to the text kept the line breaks.
- Hotstrings has the field that this row needs
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:99`, "Lines=").
- Found in the design stage of backlog 273. The owner decided on 2026-12-31 that this fix is an item of its own and comes
  first, because the app loses data today.
- Needs no design-system item. It is a correction, and 273 gives the field its look.
- Backlog 274 is filed on this branch too. It is the second half of 273, and this branch is the first one to merge.
- Spec: none — the criteria say what the row does.
- Plan: `docs/superpowers/plans/2026-12-31-line-breaks-of-a-send-text-plan-275.md`
