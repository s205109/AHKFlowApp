# 271 - Page buttons on a phone are not centered on Hotstrings and Hotkeys

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 0-intake

## Summary

On a phone, the page buttons under the cards of Hotstrings and Hotkeys are not in the center. This item puts them in
the center, as on Known shortcuts.

## User story

As a user on a phone, I want the page buttons in the center under the cards, so that the three list pages look the same.

## Acceptance criteria

- [ ] At 375px wide, the page buttons under the Hotstrings cards are in the center of the page.
- [ ] At 375px wide, the page buttons under the Hotkeys cards are in the center of the page.
- [ ] The page buttons under the Known shortcuts cards are still in the center.
- [ ] A browser test checks the position of the page buttons on Hotstrings and on Hotkeys.
- [ ] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The pager of the desktop tables.
- The space at the left of other lists.

## Notes / dependencies

- Read from the code. Nobody has measured these two pages yet. Measure them first. If the page buttons are already in
  the center, close this item.
- The two pages give their pager no class that centers it:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:257`, "<MudPagination Class=") <!-- citation-check:ignore: this item changes the line -->
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:272`, "<MudPagination Class=") <!-- citation-check:ignore: this item changes the line -->
- A second cause adds to it. `MudPagination` is a `ul`, and each `ul` gets 32px of space at the left:
  (`src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/css/app.css:28`, "padding-left: 2rem;") <!-- citation-check:ignore: this item can change the line -->
  So centering alone leaves the buttons 16px to the right. Item 265 measured this on Known shortcuts.
- Item 265 corrected Known shortcuts with two classes on its pager:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutsContent.razor:149`, "d-flex justify-center pl-0") <!-- citation-check:ignore: this item can change the line -->
- Design decides between the same classes on each pager and one shared rule for all three.
- Design: builds on item 265, which put the page buttons in the center under the cards.
- Spec: none — the Design stage writes it.
- Plan: none — the Plan stage writes it.
