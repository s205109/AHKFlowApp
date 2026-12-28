# 243 - Row buttons browser test fails now and then

## Metadata

- **Epic**: Test reliability
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 9-ship

## Summary

The browser test `HotstringsCrudFlowTests.RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine`
stops failing when nothing is wrong with the row buttons. Today it fails now and then, because its
helper measures each button at a different moment and the whole row can move in between.

## User story

As a developer, I want this test to fail only when the row buttons really wrap or get cut off, so
that a red Gate or a red CI run means a real layout fault.

## Root cause

`ActionsCell.MeasureAsync` asks the browser for each button's position in a separate call
(`tests/AHKFlowApp.E2E.Tests/Fixtures/ActionsCell.cs:21`, "buttonBoxes.Add(await button.BoundingBoxAsync()"). <!-- citation-check:ignore: the line before this item's fix -->
The page can change between two calls. On this page it does:

1. The grid loads its rows with its own request
   (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor:70`, "<MudDataGrid @ref="). The test <!-- citation-check:ignore: backlog 257 moved this code to Components/; the citation records the tree at shipping. -->
   starts to measure as soon as the row is there.
2. The page loads the profiles first and the categories after them
   (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor:351`, "await CategoriesApi.ListAsync("). <!-- citation-check:ignore: backlog 257 moved this code to Components/; the citation records the tree at shipping. -->
   So the categories can arrive after the row.
3. The category chips sit above the grid
   (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotstrings.razor:65`, "<CategoryFilterChips Categories="). <!-- citation-check:ignore: backlog 257 moved this code to Components/; the citation records the tree at shipping. -->
   They render nothing until there is a category
   (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Common/CategoryFilterChips.razor:3`, "@if (Categories.Count > 0)").
4. When they appear, they push the whole grid down by 48 px. That is 40 px for the chips and 8 px
   for the margin below them.
5. If that happens after the first button was measured, buttons two and three look 48 px lower than
   button one. The buttons themselves never left their line.

The hotkeys page has the same chips above its grid
(`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotkeys.razor:63`, "<CategoryFilterChips Categories="). <!-- citation-check:ignore: backlog 257 moved this code to Components/; the citation records the tree at shipping. -->
It asks for the categories together with three other lists, and shows the chips only after all four
are there (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Hotkeys.razor:389`, "await Task.WhenAll(profilesTask, catTask"). <!-- citation-check:ignore: backlog 257 moved this code to Components/; the citation records the tree at shipping. -->
Its grid also loads the rows with its own request. So the chips can appear after the rows there too.
Its test uses the same helper, so it can fail in the same way.

## Evidence

- CI run 42232877462, attempt 1, 2026-11-06, job `build-test`:
  `Expected button.Y to approximate 266.875F +/- 0.5F because view mode: the row buttons share one line, but 314.875F differed by 48F.`
  The line is there twice, once for button two and once for button three.
- A local Gate run on 2026-12-23, for backlog 240, failed with the same two lines and the same
  numbers. The next Gate run on the same revision passed.
- A temporary proof test, not committed, held back only the response of `/api/v1/categories`. It
  measured button one, let the response through, waited for the chips, and measured again:

  ```text
  chip sets before: 0
  first=266.875 second=314.875 third=314.875 first again=314.875
  chip set: mud-chipset mb-2 height=40 margin-bottom=8px
  ```

  These are the numbers of both recorded failures. Button one is at 314.875 as well when it is
  measured again, so the whole row moved.
- The same proof ran the real `MeasureAsync` 12 times while the categories arrived. In 2 of the 12
  runs the cell was measured before the jump and the buttons after it: cell 260.375 instead of
  308.375, buttons at 314.875. None of the 12 runs split the buttons themselves.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] `ActionsCell.MeasureAsync` reads the cell and all its buttons in one browser call.
- [x] A test measures a row that moves all the time and passes. It fails with the old
      `MeasureAsync`.
- [x] Both `RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine` tests still fail when the
      buttons wrap to a second line, and when the last button is cut off (backlog 185 and 190).
- [x] No retry and no extra wait is part of the fix.

## Out of scope

- The jump itself. The grid moves down by 48 px under the owner's pointer when the category chips
  arrive after the rows. That is a fault in the page, not in the test, and it needs its own item.
- Other browser tests. This helper is the only one in `tests/AHKFlowApp.E2E.Tests` that measured one
  layout in more than one browser call.

## Notes / dependencies

- The failed CI run is in `docs/development/cycle-time-record.md`. This item filled in its cause.
- Proof that the check still goes red, with two temporary changes to both pages, on 2026-12-24:
  - Both Actions columns at 160 px. Both tests failed with `a button must not end past its cell`,
    by 8 px on the hotstrings page and by 8 px and 60 px on the hotkeys page.
  - The same width, and the button row may wrap. Both tests failed with
    `the row buttons share one line`, by 52 px. A real wrap is 52 px, so it is not the 48 px of the
    jump.
- Spec: none — moderate fix with a proven root cause.
- Plan: `docs/superpowers/plans/2026-12-23-row-buttons-test-measures-in-one-call-plan-243.md`
