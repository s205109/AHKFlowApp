# Plan 280: progress

- Task 1: done in `a3722d00`. Tests: one new theory and one new browser test, and both failed before the code. The 162
  page and guard tests and the 3 browser tests of this task passed. Left for later: nothing.
- Task 2: done in `62f2589b`. Tests: one new browser theory of four widths and one new browser test, and all five failed
  before the code. The 162 page and guard tests and the 16 browser tests of this task passed. Left for later: nothing.
- Task 3: done in `f176313a`. Tests: one new UI theory, one new browser test and more steps in the browser theory of
  Task 2; two old theories changed, and `Edit_OnANewRowAfterAnotherEditWasCancelled_OpensItAgain` is gone. The new steps
  failed before the code. Each of the three faults of Step 10 made a test fail. The 195 UI tests and the 25 browser tests
  of this task passed. Left for later: nothing.
- Task 4: done in `17b55e65`. Tests: one new UI theory and two new browser tests, and all failed before the code. Four old
  tests changed, and `NarrowPhoneViewport_MobileList_GivesEachColumnTheWidthTheCssAsksFor` is gone. Each of the two
  faults of Step 9 made a test fail. The 441 UI tests and the 31 browser tests of this task passed. Left for later: nothing.
- Task 5: done in `0e0e8526`. Tests: one new browser test and one new browser theory of three cases, and all four failed
  before the code. Each of the two faults of Step 7 made a test fail. The 406 UI tests and the 32 browser tests of this
  task passed. Left for later: nothing.
- Task 6: done in `8732092c`, with one fix before it in `af717e08`: the phone list now shows the whole word "Replacement".
  Tests: one new check in `PhoneList_…`, and it failed before the fix. The pictures of the page were compared with the
  kit in both themes at five widths. Left for later: nothing.
- Simplify: done in `f474d75d`. Shared: the rules for the row in edit, for the fields of the toolbar and for the ink of
  the chips, and two pieces of test code. Gone: the second field for a new row, and a class that nothing used. Not
  changed: one shared style sheet for both phone lists, and the focus flag in `EditDialogFrame`, which fits backlog 279.
- Verify: the browser tests and the page tests cover each new flow. After the cleanup, 770 UI tests and 52 browser tests
  passed. Hotkeys and Hotstrings show the same pixels before and after the cleanup, in 32 pictures. One test of the phone
  list changed: each row now has a button, so "No profile" is more than twenty Tab presses from the top of the page. The
  test now opens the row with that button.
- Document: done in `8732092c`. The 25 boxes are ticked. Changed: `docs/design/README.md`, the kit pictures, the Blazor
  `CLAUDE.md` and `CHANGELOG.md`.
- Gate green at `57187946`. All five steps passed.
