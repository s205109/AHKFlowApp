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

## Failure edge to 4-execute (2027-01-02)

**Red evidence:**

```
Review round 1 at 7f08b407. Three required findings, all CONFIRMED in a browser. Each goes against the acceptance box about the focus after the editor closes.
Claude review 1: at 1000px, Add and Save in the full editor leave the focus on Add, not on the pencil of the new hotstring.
Claude review 2: "Close without saving" leaves the focus on the page body, after the round Add button at 375px and after "More options / change kind" at 1440px.
Outside review 1: at 375px in select mode, Resume edit and then Save or "Close without saving" leave the focus on the page body.
```

**Recovery task:** Fix 1: after the editor closes, the focus is on the button that opened it, and after a Save on the pencil of that hotstring, also after Add, "More options" and "Resume edit" in select mode, with browser tests that fail first. The optional findings that are accepted go in the same pass: Claude review 3 and 4, Outside review 2 to 6.

- Fix 1: done in `c5aa3a25`, after a small cleanup in `5dad7ab9`. Tests: five more checks in three browser tests, and one new
  page test. Four of the checks and the page test failed before the code. The phone case of Add was seen in the running
  app first. Left for later: nothing.
- Simplify: I read the diff of the fix myself. Outside review 2, 4 and 6 are in `5dad7ab9`. Outside review 5 is not done,
  because `IconTooltipGuardTests` reads the name on each button. Nothing else to simplify.
- Verify: 442 UI tests and 38 browser tests passed. They cover each finding of the two reviews.
- Document: one rule about the focus after a dialog in the Blazor `CLAUDE.md`, and one note in backlog 279 about Import.
  The box about the focus of the editor is true again, so the 25 boxes stay ticked.
- Gate green at `e565029b`. All five steps passed.

## Failure edge to 4-execute (2027-01-02)

**Red evidence:**

```
Review round 2 at f47c52f8. One required finding of the Claude review, CONFIRMED in the code and by the probe of the reviewer. The Outside review has no findings.
Claude review round 2, finding 1: Add, then "More options / change kind", then Cancel in the row, while the profiles or categories still load. Add is off until the lists arrive, and nothing moves the focus to it after that.
The acceptance box about the row in edit asks for the focus on Add after Cancel of a new row. The fix of round 1 caused this.
```

**Recovery task:** Fix 2: after Cancel of a new row that waits for its editor, the focus goes to Add when Add is on again, with a test that fails first. The two optional findings go in the same pass: a place for the focus when Add is off, and a row in edit that stays after an import.

- Fix 2: done in `58d85f9a`. Tests: one new page test, one more case in another, and more steps in the browser test of the row
  in edit. All three failed before the code. Left for later: nothing.
- Simplify: I read the diff of the fix myself. The save and the import now share one reload that keeps a row in edit.
  Nothing else to simplify.
- Verify: 444 UI tests and 38 browser tests passed. They cover the three findings of round 2.
- Document: nothing to document. The 25 boxes stay true.
- Gate green at `1774530f`. All five steps passed.

## Failure edge to 4-execute (2027-01-02)

**Red evidence:**

```
Review round 3 at 54a10947. One required finding of the Claude review, CONFIRMED in the code and by the probe of the reviewer.
Claude review round 3, finding 1: Edit on a saved row, then "More options / change kind", then Cancel in the row, while the profiles or categories still load. When they arrive before the table has loaded again, Add gets the focus, and the pencil of that row does not.
The acceptance box about the row in edit asks for the focus on the pencil after Cancel of a saved row. The fix of round 2 caused this, because PromoteInlineRowAsync does not look at the kind of row.
```

**Recovery task:** Fix 3: after Cancel of a saved row that waits for its editor, the focus goes to its pencil, with a test that fails first. The optional finding goes in the same pass: a delete keeps the typed text of a row in edit. ReloadAllAsync keeps that row for every caller.

