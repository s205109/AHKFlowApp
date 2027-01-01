# 276 - Round buttons cover Delete while you select rows

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

On a phone, the Hotstrings list has a select mode with a "Delete 1" button at the bottom. The round Add button stands over
the right part of that button. After this item, the round Add and Import buttons are hidden in select mode.

## User story

As a user on a phone, I want the whole Delete button to be free while I select hotstrings, so that a tap on it never opens
the Add dialog.

## Acceptance criteria

- [x] In select mode on the Hotstrings list, the round Add and Import buttons are not on the screen. This holds from the
      first moment, also with no row selected.
- [x] Both buttons are back after each way out of select mode: Cancel, the "Exit select mode" button, and a delete.
- [x] After a delete that failed, the list and the round buttons agree on whether select mode is still on.
- [x] A browser test at 375px wide taps the right part of "Delete 1" and gets the delete question.
- [x] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The round Add button on Hotkeys. Backlog 273 hides it in select mode.
- The round buttons over the end of the list outside select mode. Backlog 272 covers them.
- The look of the checkboxes and of the select bar.

## Notes / dependencies

- Cause: the page always showed both round buttons
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:263`, "add-hotstring-fab").
  Only the list knew that select mode was on, and it did not tell the page
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringMobileList.razor:167`, "private bool _selectMode;").
- The round buttons stand above the select bar: they have a `z-index` of 100, and the bar has 10.
- Seen on 2026-12-31 at 375px wide, in the measurements of backlog 266. Add covers about the right third of "Delete 1". The
  plan review of 266 asked for a separate item.
- `docs/design/DESIGN.md` already asks for this: "The floating buttons (Add, and on Hotstrings also Import) hide in select
  mode, because they would cover that bar."
- Backlog 273 lets the Hotkeys list tell the page when select mode starts and ends. Do the same here, after 273 has merged.
- The end of the list around select mode, measured on 2027-01-01 in five window sizes from 360 by 640px to 430 by 932px, with
  10 and 45 hotstrings and the list at its end. The round buttons are hidden and stay in the page, so the space of 140px that
  backlog 272 keeps under the list stays too. The cards do not move, and nothing covers the last card or "Next page" after
  "Cancel" or after the "Exit select mode" button. With the buttons removed from the page, as on Hotkeys, they would cover up to
  78% of "Next page".
- Known limit, from the Claude review: the browser test measures the height of the page and does not first wait until the
  loading bar is gone. When the bar goes away at that moment, the test can fail without a fault in the app. It was not seen to
  fail. The fix is one line: wait until `.mobile-branch .mud-progress-linear` is gone.
- Needs no design-system item of its own. It corrects a broken page.
- Spec: none — `DESIGN.md` says what must happen.
- Plan: `docs/superpowers/plans/2027-01-01-round-buttons-in-select-mode-plan-276.md`
