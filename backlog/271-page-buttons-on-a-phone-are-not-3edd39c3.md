# 271 - Page buttons on a phone are not centered on Hotstrings and Hotkeys

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

On a phone, the page buttons under the cards of Hotstrings and Hotkeys are not in the center. This item puts them in
the center, as on Known shortcuts.

## User story

As a user on a phone, I want the page buttons in the center under the cards, so that the three list pages look the same.

## Acceptance criteria

- [x] At 375px wide, the page buttons under the Hotstrings cards are in the center of the page.
- [x] At 375px wide, the page buttons under the Hotkeys cards are in the center of the page.
- [x] The page buttons under the Known shortcuts cards are still in the center.
- [x] A browser test checks the position of the page buttons on Hotstrings and on Hotkeys.
- [x] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The pager of the desktop tables.
- The space at the left of other lists.

## Notes / dependencies

- Measured on 2026-12-31 at 375px with 3 pages. The page buttons of both pages are 24.5px to the left of the center.
  Centering alone puts them 16px to the right, because each `ul` gets 32px of space at the left:
  (`src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/css/app.css:28`, "padding-left: 2rem;")
- The two classes that item 265 put on Known shortcuts bring a new fault here. With 5 pages at 375px, "Next page" is
  then under the round Add button. An equal space of 16px at both sides centers the buttons and keeps it free.
- The plan has all measurements. It uses one shared rule for the three pages.
- Follow-up: backlog 272. At some widths the round buttons cover "Next page" today, and they still do after this item.
- Design: builds on item 265, which put the page buttons in the center under the cards.
- Spec: none — the item is `moderate`. The plan holds the cause and the decisions.
- Plan: `docs/superpowers/plans/2026-12-31-page-buttons-on-a-phone-plan-271.md`
