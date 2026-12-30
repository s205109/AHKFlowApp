# Progress: 263 early click on Add opens a dialog without profiles

- Task 1: done at 0f948356. Tests: 1372 component tests passed. The 15 new cases failed first, and each part of the fix taken out makes at least one of them fail. One change to the plan: the promotion test shows 25 rows, because with 10 rows the table takes its answer from the cache and never waits. Deferrals: none.
- Task 2: done at 7a4b1540. Tests: 1374 component tests passed. The new test failed first on both pages, in six runs of six. One change to the plan: the test closes the page from inside the renderer, because `DisposeComponentsAsync()` of bUnit 2.7.2 closes nothing when the renderer is busy. The new wait gives no error when the user leaves: 10 temporary cases passed, and 2 control cases failed as they should. Deferrals: none.
- Task 3: done at 10b5fbf5. Tests: the changelog check and the citation check passed. Deferrals: none.
- Task 4, found while reading the diff: done at bcfac121. A search during the table reload of a promoted row stopped the dialog, and the typed row was lost. This is older than the branch. It is fixed here, because it is the same method and the item promises that the row keeps its text. Tests: 1375 component tests passed. The new test failed first. Deferrals: none.
- Closing step 1 (simplify): done inline, without subagents. The two places that reload the table and survive a newer load now share `ReloadTableAsync`. Nothing else to simplify.
- Closing step 2 (verify): the artifact is the new component tests. The 8 browser tests of `ShortcutWarningFlowTests`, with the one that failed in CI, passed before Task 4. The Gate has no browser tests, so all browser tests ran once more on the final revision: 127 of 127 passed at 84d19ffc.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json` and the item changed. All 8 boxes are true. Nothing more to document.
- Gate green at 84d19ffc: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 81.9 %) and the whitespace check.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review 6554097301 at b0f3cccd, finding 1 (required, data loss): a promoted row leaves its edit state before its dialog opens, so a page change or a search in that wait loses the typed text (HotstringsContent.razor:443, ClearEditingIfMissing).
```

**Recovery task:** Task 5: the promoted row keeps its edit state until its dialog saves. With it: optional findings 2 (no dialog after the user left) and 3 (test for an Edit click from before the promotion).

- Task 5: done at 7340c773. The row stays in its edit state under the dialog, and the promotion does not reload the table any more. This replaces Task 4 and the guard on Add from Task 1. Optional finding 2 is gone with it, because no wait for the table is left. The new test for finding 3 clicks Edit before the promotion. Tests: 1378 component tests passed. Three new cases failed first, and each part taken out by itself makes at least one test fail. Deferrals: none.
- Closing step 1 (simplify): done inline, without subagents. The fix takes out more code than it adds. `ReloadTableAsync` is gone, because it had one caller again. Nothing else to simplify.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json` and the plan changed. All 8 boxes of the item are still true. Nothing more to document.
- Closing step 2 (verify): the artifact is the component tests. All 127 browser tests passed at 331f6b6e.
- Gate green at 331f6b6e: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 82 %) and the whitespace check.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review 6554349559 at 890d0295, finding 1 (required, criterion 6): a table answer that arrives while the dialog of a promoted row is open still drops the row and its typed text (HotstringsContent.razor:437 and :826).
```

**Recovery task:** Task 6: the table keeps the promoted row while its dialog is coming or open. With it: optional findings 2 (Cancel in the row frees the other rows) and 3 (no edit on the old object of a cut-off row).

- Task 6: done at 83de4b32. The table keeps the promoted row while its dialog is coming or open, also when an answer does not have the row or the load fails. Finding 2: only the promoted row blocks another edit. Finding 3: a row is in edit by its object, not by its id. A temporary test showed that Save sent the cut-off text before. Tests: 1383 component tests passed. Seven new cases failed first, and each part taken out by itself makes at least one test fail. Deferrals: none.
- Closing step 1 (simplify): done inline, without subagents. An extra row count for the pager is gone, because no test needed it and the total is what the server said. Nothing else to simplify.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json` and the plan changed. All 8 boxes of the item are true. Nothing more to document.
- Closing step 2 (verify): the artifact is the component tests. All 127 browser tests passed at bdc73f2d.
- Gate green at bdc73f2d: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 81.9 %) and the whitespace check.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Outside review round 4 at 445f016f, finding 1 (required, concurrency and data loss): the full text for an older Edit click arrives after Cancel in the dialog and replaces the row that came back (HotstringsContent.razor:552). A temporary test showed it: the field changed from 'first' to 'other'.
```

**Recovery task:** Task 7: Edit, Add and More options each take a number, and a late full text starts an edit only when its number is the newest. With it: optional findings 1 to 3 of Claude round 3 (second click on Edit, deleted row in edit, Cancel then Edit on the same row).

- Task 7: done at 04edf26e. Edit, Add and "More options" each take a number, and a late full text starts an edit only when its number is the newest. Claude round 3: a second click on Edit is ignored, "Delete selected" ends the edit of a deleted row, and Cancel in the row ends its promotion. Tests: 1389 component tests passed. Seven new cases failed first, one of them on a mistake in this fix. Each part taken out by itself makes at least one test fail. Deferrals: none.
- Closing step 1 (simplify): done inline, without subagents. The check after the wait is one check now, not two. The two other delete methods stay as they are, because the table does not offer them for a row in edit. Nothing else to simplify.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json` and the plan changed. All 8 boxes of the item are true. Nothing more to document.
- Closing step 2 (verify): the artifact is the component tests. All 127 browser tests passed at 4421d7f1.
- Gate green at 4421d7f1: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 81.9 %) and the whitespace check.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review 6558436204 at a904dcfc, finding 1 (required, criterion 6, data loss, regression of this pull request): a late answer to Save on one row ends the edit of another row, also while that row is under its dialog (HotstringsContent.razor:602, :603 and :617).
```

**Recovery task:** Task 8: one method ends an edit, and it ends only the edit of the row it is given. With it: optional finding 2 (a deleted row can no longer become the promoted row). Before the next review, a temporary test tries many random orders of clicks and answers.

- Task 8: done at 4a2131c7. One method, `EndEdit`, ends an edit, and only the edit of the row it is given. Tests: 1396 component tests passed. Of the seven new cases, five failed before the fix. The two others were added after it, and fail when their part is taken out. A temporary test with random orders of clicks and answers found 35 faults in 132 runs at 7340c773 and 8 in 128 runs at 83de4b32. At the fixed code it found none in 793 runs. Five reports there were rows that the user had deleted. Deferrals: optional finding 3 of round 5 is declined, because the user gets an error message and loses nothing.
- Closing step 1 (simplify): done inline, without subagents. Six ways to end an edit became one method. Nothing else to simplify.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json`, the plan and the item changed. The item has two known limits now. All 8 boxes of the item are true. Nothing more to document.
- Closing step 2 (verify): the artifact is the component tests. All 127 browser tests passed at a584dd8f.
- Gate green at a584dd8f: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 82 %) and the whitespace check.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review 6558995502 at 113689d6, finding 1 (required, criterion 6, data loss, regression of this pull request): after Save on a row, the user can still type in it and open its dialog. The late answer to that Save ends the edit under the dialog, so Cancel in the dialog does not bring the typed text back (HotstringsContent.razor, CommitEditAsync). The reviewer proved it with a component test for a new row and for an existing row. Both pass on main.
```

**Recovery task:** Task 9: a row that is being saved is locked until the table has the saved row. Its fields, Save, Cancel, More options and Edit are off. A failed save turns them on again. This also fixes optional finding 3. Optional finding 2 is older and stays, as a known limit with an exact changelog line. The temporary random test runs again, now also with checks on a row that is being saved.

- Task 9: done at e657c1b0. A row that is being saved is locked until the table has the saved row. A failed save turns its fields and buttons on again. Tests: 1401 component tests passed. The six new cases failed before the fix. Each part of the lock was taken out by itself, and each time at least one test failed. The temporary random test now also checks rows that are being saved. It found 77 faults in 198 runs at 113689d6. With the lock it made two reports in 1677 runs, and both came from the test itself: it called the table past a pager button that was off, and it did not click Reload after a failed load. Deferrals: finding 2 of round 6 is older and is a known limit in the item. Hotkeys has the same old Save fault, and the item names it as out of scope.
- Closing step 1 (simplify): done inline, without subagents. The lock is one list and one question, `IsSaving`. Nothing else to simplify.
- Closing step 3 (document): `CHANGELOG.md`, `changelog.json`, the plan and the item changed. All 8 boxes of the item are true. Nothing more to document.
- Closing step 2 (verify): the artifact is the component tests. All 127 browser tests passed at 1d6a3be2.
- Gate green at 1d6a3be2: build, format, PowerShell suites, Coverage (lines 94.9 %, branches 82 %) and the whitespace check. After it, only this file and one line of text in the item changed.
