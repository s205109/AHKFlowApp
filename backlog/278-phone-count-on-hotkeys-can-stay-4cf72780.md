# 278 - Phone count on Hotkeys can stay old after a search

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A test of the Hotkeys page fails now and then. After a search, the count of the table changes, and the count of the phone list
stays old. After this item, the cause is known, and the fault is gone from the app or from the test.

## User story

As a user on a phone, I want the count and the list of Hotkeys to follow each search, so that I do not read an old result.

## Acceptance criteria

- [x] This item names the cause with a `file:line`, and says whether the fault is in the app or only in the test.
- [x] A test counts the reads of one wait for the counts after a search. It fails on the code from before the fix, with 675 reads,
      and it passes now.
- [x] `HotkeysPageTests.Header_WithAFilter_CountsBoth_AndFollowsADelete` passes in 20 Coverage runs in a row.
- [x] When the fault is in the app: after a search, the count and the rows of the phone list match the search text, and
      Hotstrings is checked for the same fault.

## Out of scope

- A longer wait in the test. It would hide the fault, and the test would still be slow.
- Other tests that fail now and then.

## Notes / dependencies

- The test: (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotkeysPageTests.cs:1050`, "Header_WithAFilter_CountsBoth_AndFollowsADelete").
- It failed two times, both in the Coverage step of the Gate, on branches that did not change Hotkeys: on 2026-12-31 (backlog 269)
  and on 2027-01-01 (backlog 276). The next Coverage run passed both times.
- The message was the same both times. The first count is the table, and the second is the phone list:

  ```text
  Expected Counts() to be equal to {"1 of 3", "1 of 3"}, but {"1 of 3", "3 total"} differs at index 1.
  ```

- **The cause, found on 2027-01-01. The fault is only in the test.** The wait reads the whole page again after each
  part of the page that renders (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotkeysPageTests.cs:1062`, "cut.WaitForAssertion(() => Counts().Should().Equal("). <!-- citation-check:ignore: the text from before the fix -->
  One search renders many parts, so it causes 675 of these reads. On a busy computer they take longer than the 10 seconds
  of the wait, and the wait ends before the phone list had its turn.
- The evidence:
  - The number of reads is the same in each run. The count of the table is new at read 196, and the count of the phone list
    is new at read 675. The two failures stopped at read 579 and at read 556, so both stopped between the two counts.
  - With 16 copies of the test at the same time, 18 of 200 runs failed with the same message. A second run with trace lines had
    21 failures in 300 runs, and the page was still busy in each of them. No load was lost, no load was refused as old, and
    no error was hidden.
  - The reads take most of the time. Alone, the wait took 0.5 to 1.6 seconds. With 16 at once it took 7 to 13 seconds.
  - A wait on the count component itself needs 4 or 5 reads. Alone it took about 0.1 seconds, and with 16 at once at most 1.3 seconds.
  - bUnit 2.7.2 does a check for the page each time a part inside the page renders. See `UpdateParents` in `BunitRenderer.cs` and
    `OnAfterRender` in `WaitForHelper.cs`.
- The app is right. The phone list loads after the table, and its answer has the search text.
- The test of Hotstrings has the same fault
  (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotstringsPageTests.cs:1373`, "cut.WaitForAssertion(() => Counts(cut).Should().Equal("). <!-- citation-check:ignore: the text from before the fix -->
  It needs 686 reads. With 16 copies at the same time, 40 of 64 runs failed with the same message.
- The fix is one new way to wait, `WaitForCounts` in `tests/AHKFlowApp.UI.Blazor.Tests/PageCountWait.cs`. It waits on the last
  count beside the title, and not on the page. It needs 5 reads.
- The proof under load, on 2027-01-01, with commit `531a499f`:
  - With 16 copies at the same time, 0 of 300 runs of the Hotkeys test failed, and 0 of 128 runs of the Hotstrings test.
    The older-load test of Hotkeys waits on its phone count in the same way, and 0 of its 128 runs failed.
    The slowest run took 5.7 seconds.
  - The Hotkeys test passed in 20 Coverage runs in a row, from 18:28 to 20:04. No other test failed in these runs.
- The fourth acceptance criterion starts with "When the fault is in the app". It is not. Hotstrings was checked. Its app is
  right too, and its test has the fix.
- Three statements in the first version of this item were wrong. The number of checks does not show that time passed, because
  bUnit checks once per render. A slow computer does explain the failure. More time would let the test pass.
- The second acceptance criterion is new. The first version asked for a test with two events in the wrong order. No event is in the
  wrong order, so nobody can write that test. The human approved the new text on 2027-01-01.
- Backlog 274 is merged, and this branch has it.
- Needs no design-system item. It does not change the look of a page.
- Spec: none — the cause is known, and the fix is one way to wait in two test files.
- Plan: `docs/superpowers/plans/2027-01-01-wait-for-the-page-counts-plan-278.md`
