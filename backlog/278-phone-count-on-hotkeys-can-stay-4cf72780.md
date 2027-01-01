# 278 - Phone count on Hotkeys can stay old after a search

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: to-be-determined
- **Stage**: 0-intake

## Summary

A test of the Hotkeys page fails now and then. After a search, the count of the table changes, and the count of the phone list
stays old. After this item, the cause is known, and the fault is gone from the app or from the test.

## User story

As a user on a phone, I want the count and the list of Hotkeys to follow each search, so that I do not read an old result.

## Acceptance criteria

- [ ] This item names the cause with a `file:line`, and says whether the fault is in the app or only in the test.
- [ ] A test brings the two events into the wrong order on purpose. It fails on the code from before the fix, and it passes now.
- [ ] `HotkeysPageTests.Header_WithAFilter_CountsBoth_AndFollowsADelete` passes in 20 Coverage runs in a row.
- [ ] When the fault is in the app: after a search, the count and the rows of the phone list match the search text, and
      Hotstrings is checked for the same fault.

## Out of scope

- A longer wait in the test. The count stayed old for the full 10 seconds, so more time does not repair it.
- Other tests that fail now and then.

## Notes / dependencies

- The test: (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotkeysPageTests.cs:1050`, "Header_WithAFilter_CountsBoth_AndFollowsADelete").
- It failed two times, both in the Coverage step of the Gate, on branches that did not change Hotkeys: on 2026-12-31 (backlog 269)
  and on 2027-01-01 (backlog 276). The next Coverage run passed both times.
- The message was the same both times. The first count is the table, and the second is the phone list:

  ```text
  Expected Counts() to be equal to {"1 of 3", "1 of 3"}, but {"1 of 3", "3 total"} differs at index 1.
  ```

- The cause is not known. What was checked on 2027-01-01:
  - Low memory is unlikely. Windows logged no low-memory event that day, and 13.7 GB was free just after the run. Nobody
    measured during the run. On 2026-12-31 the computer was low on memory.
  - A slow computer alone does not explain it. The test checked the counts 579 times in the 10 seconds.
  - All 77 tests of `HotkeysPageTests` passed in 8 copies at the same time, without Coverage.
- Where to start: a search reloads the table first, and then the phone list
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:928`, "private async Task ReloadListsAsync()").
  The phone list loads only when the wait for the table ends and no newer load has started
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:938`, "await _grid.ReloadServerData();").
  Hotstrings has a method with the same name
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:1000`, "private async Task ReloadListsAsync()").
- Backlog 274 changes the Hotkeys folder. Look at its state at Pickup.
- Needs no design-system item. It does not change the look of a page.
- Spec: none — Design decides after the cause is known.
- Plan: none — the plan stage writes it.
