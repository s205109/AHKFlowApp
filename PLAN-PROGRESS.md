# Plan progress: backlog 259

Plan: `docs/superpowers/plans/2026-12-28-design-system-table-patterns-plan-259.md`

- Task 1 (pictures of the kit): done at 3d796d28. Tests: none, docs only; each of the 15 pictures has a row in the list. Deferrals: none. The kit's sample data has no row with two values, so four rows got other values in a temporary copy.
- Task 2 (one chip and a "+2" button): done at 2987bf67. Tests: 1306 component tests and 125 browser tests, 0 failed. The four proof runs failed at the assertion for their own change. Deferrals: none. Ruling: the padding of 8px and 4px for Description and Action on Hotkeys, which the plan has in Task 4, Step 5, came in this task. Without it the narrower Action column left 74.6px for the run target, and `PathWarningFlowTests` needs more than 80px.
- Task 3 (texts of an empty table): done at 2dacac72. Tests: 1312 component tests, 0 failed. The two page tests failed first with one shared error. Deferrals: none. Ruling: `EmptyState_DoesNotRenderTable` in both mobile list tests also passes a reason now. The plan does not name it, but a list without a reason shows no text.
- Task 4 (capitals): done at 9d15f380. Tests: 126 browser tests, 0 failed. The new test failed first on `text-transform: none`. Deferrals: none.
- Task 5 (the look beside the kit, and the records): done at 9ef3f4f4. Tests: the 4 table browser tests, 0 failed; changelog check exit 0. Pictures: `.superpowers/table-patterns-259/`. Deferrals: none. Ruling: the selector `.mud-simple-table thead th` of the plan loses to MudBlazor's own rule, so Health got a stronger one and a check in the browser test. Ruling: the header with the checkbox stays a flex box, or the checkbox stands 9px too high. Ruling: in the opened row of a mobile list the category chip mixes with the color of that row, or it has almost no fill. Its text has a contrast of 6.10 in light and 6.64 in dark.
- Closing step 1 (simplify): done at 976e2e90, inline. The two chip columns had two copies of one rule in both tables. Nothing else to simplify.
- Closing step 2 (verify): `TablePatternsFlowTests` in `tests/AHKFlowApp.E2E.Tests`, 4 passed before the simplify commit. The Gate and a full browser run repeat them on the final revision.
- Closing step 3 (document): the frontend `CLAUDE.md`, `CHANGELOG.md` and the item changed in Task 5, and all 14 acceptance boxes are true. Nothing more to document.
- Gate green at 09da6169: build 0 warnings, format, PowerShell suites, coverage (line 94.8%, branch 81.9%), `git diff --check main...HEAD`. Also 126 browser tests, 0 failed. Not yet taken: the transition to 8-review.

## Failure edge to 4-execute (2026-12-29)

**Red evidence:**

```
Review round 1, finding 1 (https://github.com/s205109/AHKFlowApp/pull/545#discussion_r5084987245): with a +2 box open, Tab to 'Show history' and Enter opens the dialog, but the box stays open. Escape then moves the focus to the +2 button behind the dialog. moreChips.js:31 closes only for another +2 button.
```

**Recovery task:** Review 1: Enter or Space on any control outside the box closes it, with a browser test that fails first.

- Review 1 (a key on another control closes the box): done at 525761eb. Tests: `MoreChips_WithMouseAndKeyboard_OpensStaysAndCloses` got a step with the history dialog. It failed first because the box stayed open, and the 4 table browser tests pass now. Deferrals: none.
- Review 1, finding 2 (optional, "All profiles" is cut off without a hover text): not changed. The third acceptance criterion says that the hover text of this chip does not change, so the owner decides.
- Closing step 1 (simplify): the two listeners share one function now. Nothing else to simplify.
- Closing step 2 (verify): `TablePatternsFlowTests`, 4 passed on the fixed code.
- Closing step 3 (document): the acceptance criterion "A click elsewhere" now holds for the keyboard too. Nothing more to document.
- Gate green at 4506469c: build 0 warnings, format, PowerShell suites, coverage (line 94.8%, branch 81.9%), `git diff --check main...HEAD`. Also 126 browser tests, 0 failed.

## Failure edge to 4-execute (2026-12-29)

**Red evidence:**

```
Outside review, round 2. Finding 1: delete the only item on page 2 of a mobile list, and it says 'No hotstrings yet.' while 10 are left (HotstringsContent.razor:678, HotkeysContent.razor:692). Finding 2: an older mobile request that ends last replaces the rows, the error and the text of a newer one (HotstringsContent.razor:647-680, HotkeysContent.razor LoadMobileAsync).
```

**Recovery task:** Review 2: an empty mobile page with a positive total loads the last page that exists, and only the newest mobile request changes the list. Same pass, optional: prove the ellipsis and the hover text of a long name beside +2, prove the cleanup with the Back button, and give 'All profiles' its hover text (owner approved, criterion 3 changes).

- Review 2, finding 1 (a page that no longer exists): done at bf0477cc. Tests: `MobileList_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft` and `Table_WhenItsPageNoLongerExists_ShowsTheRowsThatAreLeft` on both pages, all failed first. Ruling: the review names only the mobile list, but the table had the same fault, so both are fixed. The table goes to its first page, as MudDataGrid does in the other cases, and the mobile list goes to its last page.
- Review 2, finding 2 (an older mobile load that ends last): done at bf0477cc. Tests: `MobileList_WhenAnOlderLoadEndsLast_KeepsTheNewerRows` on both pages, for a good and a failed answer, all failed first. The notices of Hotkeys follow the same rule, without a test of their own.
- Review 2, findings 3 and 4 (optional, tests): done at bf0477cc. The long name is tested for the ellipsis and the hover text, beside "+2". The Back and Forward buttons prove the cleanup of an open box. Both tests failed when the ellipsis and the cleanup were taken out on purpose.
- Review 1, finding 2 ("All profiles" without a hover text): done at bf0477cc. The owner approved it, and the third acceptance criterion says it now.
- Closing step 1 (simplify): nothing to simplify. Hotstrings and Hotkeys have the same rules twice, as in the rest of these two files.
- Closing step 2 (verify): 1320 component tests and `TablePatternsFlowTests` (4), 0 failed.
- Closing step 3 (document): the third acceptance criterion changed. All 14 boxes are true. Nothing more to document.
- Gate green at 6c9e3d29: build 0 warnings, format, PowerShell suites, coverage (line 94.8%, branch 81.9%), `git diff --check main...HEAD`. Also 126 browser tests, 0 failed. The first coverage run failed on two tests of `HotstringEditDialogTests`, which ran out of their waiting time while the laptop ran on battery. The second run on the same commit passed.
