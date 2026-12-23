# 241 - Hotkeys inline row cuts off the shortcut warning

## Metadata

- **Epic**: Hotkeys UI
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

The owner can read the whole `ShortcutWarning` box while editing a hotkey in the grid row.
Today the Hotkeys grid cuts the text off, so a 1280 px window shows only "Windo".

## User story

As an owner who edits a hotkey in the grid row, I want to read the whole warning so that I
know what already uses these keys.

## Root cause

`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotkeys.razor.css` gives every grid cell
`white-space: nowrap` and `overflow: hidden`. The row in edit mode inherits both, so the alert
text cannot wrap. The Hotstrings grid already releases both rules on its edit row, and the
Hotkeys grid does not.

There is a second cause, found by measuring the page. The Hotkey cell is about 104 px wide at
1280 px. The cell padding, the alert padding and the alert icon leave about 4 px for text. So
wrapping alone is not enough.

## Acceptance criteria

- [x] In the Hotkeys inline edit row at 1280 px, the whole `ShortcutWarning` text is readable.
- [x] A browser test in `tests/AHKFlowApp.E2E.Tests` checks that the warning fits its table
      cell. It fails without the fix.
- [x] Hotkeys rows that are not in edit mode still keep their text on one line.

## Out of scope

- Column widths of the Hotkeys grid.
- The warning in the edit dialog and in the mobile list.
- The `PathWarning` box from backlog 239.

## Notes / dependencies

- Found while verifying backlog 239. Pull request 522 also edits `Hotkeys.razor.css`, so the
  second of the two to merge may need a small conflict fix.
- Spec: none — moderate bug fix with a known root cause.
- Plan: `docs/superpowers/plans/2026-12-23-hotkeys-inline-warning-cut-off-plan-241.md`
