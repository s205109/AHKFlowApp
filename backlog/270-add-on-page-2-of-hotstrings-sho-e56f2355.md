# 270 - Add on page 2 of Hotstrings shows no new row

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

On Hotstrings, a user goes to page 2 of the table or later and presses "Add". No new row shows, so the button seems to do
nothing. This item makes "Add" work on every page of the table.

## User story

As a user with more hotstrings than fit on one page, I want "Add" to work on the page where I am, so that I do not have
to go back to page 1 first.

## Acceptance criteria

- [x] "Add" on page 2 or later of the Hotstrings table shows one new row in edit, at the top of that page.
- [x] "Add" on page 1 shows the new row at the top, as today.
- [x] A saved new row is in the list, and a cancelled new row is gone, also when "Add" was pressed on page 2.
- [x] The rule of backlog 258 still holds: a new row stays with its text after a failed load.
- [x] A new row stays with its text when the table shows another page, for example after a search.

## Out of scope

- Hotkeys. Its "Add" opens a dialog.
- Categories. Its new row shows on every page.

## Notes / dependencies

- Found in the review of backlog 258, with a temporary test on that branch: page 2, a good load, then "Add". No row in
  edit showed. The same code is on `main`.
- The cause is in the load of the table. It adds the new row only on the first page:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:439`, "if (state.Page == 0 && _pendingCreate is not null)") <!-- citation-check:ignore: backlog 258 and this item change this file -->
  On another page the new row is not in the list, so the same load ends the edit at once:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:445`, "ClearEditingIfMissing(items);") <!-- citation-check:ignore: backlog 258 and this item change this file -->
- Categories is the example: it adds its new row on every page.
- On 2026-12-31 the owner chose the page where the user is, and not page 1. The owner also took the new row that goes
  along to another page into this item. It was out of scope before, but the fix changes it too.
- Start after backlog 258 is merged. It changes the same load.
- Known limits, found in the review. Both were there before this item, and it does not fix them:
  - The new row has a check box, but it cannot be deleted. With only that row selected, "Delete 1 selected" does
    nothing. A `DisabledFunc` on the `SelectColumn` would turn that check box off.
  - The user saves a new row, and edits the last row of a full page before the answer comes. The saved row then moves
    that last row to the next page, and its edit ends. `CHANGELOG.md` names this limit already.
- Design: none needed. This item corrects a broken button and adds nothing new to look at.
- Spec: none — the cause is known, and the plan holds the choice of the page.
- Plan: `docs/superpowers/plans/2026-12-31-add-on-page-2-of-hotstrings-plan-270.md`
