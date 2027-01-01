# 272 - Round buttons cover Next page and the last card on a phone

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

On a phone, the round Add button of Hotstrings and Hotkeys can stand over "Next page" at the end of the list. On
Hotstrings the round Import button also stands over the right end of the last card. After this item, both lists end
above the round buttons.

## User story

As a user on a phone, I want the end of the list to be free of the round buttons, so that I can go to the next page and
open the last card without a tap on Add or Import.

## Acceptance criteria

- [x] At the end of the Hotstrings list and the Hotkeys list, no round button covers any part of "Next page". This holds
      at 360, 375, 390, 412 and 430px wide, with 2 to 6 pages.
- [x] At the end of both lists, no round button covers any part of the last card, with one page and with more pages.
- [x] The page buttons are still in the center under the cards.
- [x] A browser test checks the end of both lists.
- [x] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The place of the page buttons from left to right. Backlog 271 covers it.
- The number of cards on a page.
- Known shortcuts, which has no round button.

## Notes / dependencies

- Cause: the round buttons stay at the bottom right of the window while the list scrolls, and the list has no space at
  its end for them. Add stands 16px above the bottom:
  (`src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/css/app.css:128`, "button.add-hotkey-fab {")
  Import stands 84px above it:
  (`src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/css/app.css:138`, "bottom: 84px;")
  Each is 56px high, so on Hotstrings they reach 140px above the bottom, and on Hotkeys 72px.
- Measured on 2026-12-31 on Hotstrings, on the horizontal line through the middle of "Next page". The last column has
  the space of 16px at both sides that backlog 271 adds:

  | Pages | Width | Covered before 271 | Covered after 271 |
  |---|---|---|---|
  | 4 | 360px | 70% | 60% |
  | 4 | 375px | 30% | 40% |
  | 4 | 390px | 0% | 10% |
  | 5 | 390px | 100% | 80% |
  | 5 | 412px | 50% | 50% |
  | 5 | 430px | 0% | 20% |
  | 6 | 430px | 100% | 90% |

- The plan has more measurements. On Hotkeys, the round Add button covers the last card too, for example 14% of it at 390px
  with one page.
- One change can give both lists the space. It differs in height, because Hotstrings has two round buttons.
- Backlog 273 (Hotkeys) hides the round Add button in select mode, and the space of this item then goes away too. Measured
  on 2027-01-01 with 273 merged, with the list at its end, in five window sizes from 360 by 640px to 430 by 932px:
  - At the start of select mode the cards move down by 72px at most. Nothing covers them.
  - After "Cancel", nothing covers the last card or "Next page".
  - Known limit: after the cross at the top of the list, the page stands up to 72px above its end. The Add button then
    covers up to 15% of the last card, and at 390px 78% of "Next page". When the user scrolls to the end, both are free.
- Backlog 276 (Hotstrings) hides both round buttons in select mode. It checks the same three moments there.
- The browser test of 271 taps "Next page" where 271 makes the overlap larger. This item can replace that test, but it keeps
  one real tap for each list.
- Based on backlog 271, which changes the same page buttons.
- Needs no design-system item. It corrects a broken page.
- Spec: none — the criteria say what must be free.
- Plan: `docs/superpowers/plans/2026-12-31-round-buttons-at-the-end-of-the-list-plan-272.md`
