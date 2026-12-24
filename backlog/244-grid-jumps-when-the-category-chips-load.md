# 244 - Grid jumps when the category chips load

## Metadata

- **Epic**: Frontend platform
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

The grid on the Hotstrings page and on the Hotkeys page stays where it is when the categories
arrive after the rows. Today the category chips above the grid appear late and push the whole grid
down, so a click can land on the wrong row or button.

## User story

As an owner, I want the grid to stay still while the page loads, so that my click lands on the row
I aimed at.

## Root cause

1. The grid loads its rows with its own request
   (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor:70`, "<MudDataGrid @ref=") and <!-- citation-check:ignore: the line before this item's fix -->
   (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotkeys.razor:68`, "<MudDataGrid @ref="). <!-- citation-check:ignore: the line before this item's fix -->
2. The chips above it render nothing until there is a category
   (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Common/CategoryFilterChips.razor:3`, "@if (Categories.Count > 0)"). <!-- citation-check:ignore: the line before this item's fix -->
3. No space is kept for them. When they appear, the grid moves down by the height of the chips plus
   a margin of 8 px.

This is not rare. On normal loads with nothing held back, the Hotstrings page showed the chips after
the rows in 10 of 10 loads, 147 to 279 ms later. The Hotkeys page did so in 3 of 10 loads. The
Hotstrings page asks for the profiles first and for the categories after them
(`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor:351`, "await CategoriesApi.ListAsync("). <!-- citation-check:ignore: the line before this item's fix -->
The Hotkeys page asks for both at the same time.

## Evidence

A temporary browser test, not committed, held back only the response of `/api/v1/categories`. It
read the Y position of the row, let the response through, waited for the chips, and read the
position again. Both pages gave the same numbers, on 2026-12-24:

| Window width | Categories | Lines of chips | Row before | Row after | Jump |
|---|---|---|---|---|---|
| 960 px | 1 | 1 | 300.375 | 348.375 | 48 px |
| 960 px | 8, the default set | 2 | 300.375 | 388.375 | 88 px |
| 960 px | 20 | 4 | 300.375 | 468.375 | 168 px |
| 1280 px | 8, the default set | 1 | 260.375 | 308.375 | 48 px |
| 1280 px | 20 | 3 | 260.375 | 388.375 | 128 px |
| 1920 px | 20 | 2 | 260.375 | 348.375 | 88 px |

- Every owner starts with the 8 default categories. The API creates them on the first list call
  (`src/Backend/AHKFlowApp.Application/Queries/Categories/ListCategoriesQuery.cs:38`, "await EnsureSeededOnceAsync(ownerOid, ct);").
- Below 960 px the page shows the mobile list. Its rows stayed hidden for as long as the categories
  were held back, so the first load does not jump there.

## Decision

The chips sit in a strip with one fixed height of 48 px. The strip is always there. Chips that do
not fit on one line scroll sideways inside it. `CategoryFilterChips` owns the strip, so both pages
and both layouts follow the same rule.

- **More chips than one line holds.** Space for one line is not enough, because the default set
  already needs two lines at 960 px. The page cannot know the number of lines before the categories
  arrive. So the strip never grows. The mobile layout already showed its chips this way
  (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor.css:14`, ".chip-strip {"). <!-- citation-check:ignore: the line before this item's fix -->
  The price: on a desktop window, an owner with many categories scrolls to reach the last chips.
  Before, all chips were in view on several lines.
- **No categories.** The strip stays, as 48 px of empty space. That is acceptable, because to remove
  the strip after the load would move the grid up by 48 px under the pointer. That is the same
  fault. Three groups see the empty strip: an owner who deleted all 8 default categories, an owner
  whose categories request failed, and a visitor who is not signed in.

Rejected:

- **Hold the rows back until the categories arrive.** The rows would wait for a request they do not
  need. When only the categories request fails, its retries would hide the rows for many seconds.
- **Keep the last category list in the browser.** It needs storage for each owner, and the grid
  would still jump when the list changed on another device.

## Result

With the fix, on 2026-12-24, the same measurement gave no jump in any of 32 cases: both pages, at
375, 960, 1280 and 1920 px, with 0, 1, 8 and 20 categories. The strip was 48 px high in all of them.
At 375 px, a search during the load made the rows appear before the categories did.

With 20 categories, at 960 px and with visible scrollbars, the Tab key and a click both reached the
last chip on both pages. The scrollbar took 10 px, and the chips ended 2 px above it.

That click came from Playwright, which scrolls by script. So it did not prove that an owner can
scroll the strip with a mouse. The browser test
`CategoryChips_WhenTheyDoNotFit_ScrollSidewaysWithTheWheel` proves it: it turns the wheel sideways
over the strip. It fails when the strip has `overflow-x: hidden`.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] On both pages, the row has the same Y position before and after the categories arrive, at a
      window width where the default categories do not fit on one line.
- [x] A browser test in `tests/AHKFlowApp.E2E.Tests` holds back the categories and checks that
      position on both pages. It fails without the fix.
- [x] The strip has the same height while the categories load, with no categories, and with 20.
- [x] Every chip in the strip can be reached with the mouse and with the keyboard, and the scrollbar
      does not cover a chip.

## Out of scope

- The order of the requests on the two pages. The chips still arrive after the rows.
- The error message above the grid. It also pushes the grid down, but only when a load fails.

## Notes / dependencies

- Backlog 243 fixed the browser test that this jump broke now and then. It lists the jump itself as
  out of scope.
- Spec: none — moderate fix with a proven root cause.
- Plan: `docs/superpowers/plans/2026-12-24-grid-jumps-when-the-category-chips-load-plan-244.md`
