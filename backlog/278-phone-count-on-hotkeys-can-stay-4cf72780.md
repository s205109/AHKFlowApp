# 278 - Phone count on Hotkeys can stay old after a search

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 1-pickup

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
  part of the page that renders (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotkeysPageTests.cs:1062`, "cut.WaitForAssertion(() => Counts().Should().Equal(").
  One search renders many parts, so it causes 675 of these reads. On a busy computer they take longer than the 10 seconds
  of the wait, and the wait ends before the phone list had its turn.
- The evidence:
  - The number of reads is the same in each run. The count of the table is new at read 196, and the count of the phone list
    is new at read 675. The two failures stopped at read 579 and at read 556, so both stopped between the two counts.
  - With 16 copies of the test at the same time, 18 of 200 runs failed with the same message. A second run with trace lines had
    21 failures in 300 runs, and the page was still busy in each of them. No load was lost, no load was refused as old, and
    no error was hidden.
  - The reads take most of the time. Alone, the wait took 0.5 to 1.6 seconds. With 16 at once it took 7 to 13 seconds.
  - A wait on the count component itself needs 4 reads. Alone it took about 0.1 seconds, and with 16 at once at most 1.3 seconds.
  - bUnit 2.7.2 does a check for the page each time a part inside the page renders. See `UpdateParents` in `BunitRenderer.cs` and
    `OnAfterRender` in `WaitForHelper.cs`.
- The app is right. The phone list loads after the table, and its answer has the search text.
- The test of Hotstrings has the same fault
  (`tests/AHKFlowApp.UI.Blazor.Tests/Pages/HotstringsPageTests.cs:1373`, "cut.WaitForAssertion(() => Counts(cut).Should().Equal(").
  It needs 685 reads. With 16 copies at the same time, 40 of 64 runs failed with the same message.
- Three statements in the first version of this item were wrong. The number of checks does not show that time passed, because
  bUnit checks once per render. A slow computer does explain the failure. More time would let the test pass.
- **Open question for the human.** The second acceptance criterion cannot be met as written. It asks for two events in the wrong
  order, and no event is in the wrong order. Proposal: "A test counts the reads of one wait for the counts after a search. It
  fails on the code from before the fix, with 675 reads, and it passes now."
- Backlog 274 is merged, and this branch has it.
- Needs no design-system item. It does not change the look of a page.
- Spec: none — the cause is known, and the fix is one way to wait in two test files.
- Plan: none — the plan stage writes it.
