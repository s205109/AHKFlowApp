# Plan progress: backlog 260

Plan: `docs/superpowers/plans/2026-12-29-older-list-load-can-overwrite-a-newer-one-plan-260.md`

- Start: `origin/main` at 58485b60 is merged in, with pull request 545. `src` and `tests` were then equal to 6c9e3d29, the commit on which the plan was tried. So the load methods did not change after that.
- Task 1 (Hotstrings and Hotkeys): done at e0a35e73. Tests: 14 of the 18 new component tests failed first, exactly the ones that Step 13 names. After the fix, 1338 component tests and the 5 browser tests of `HotstringsMobileFlowTests` pass, 0 failed. Deferrals: none.
- Task 2 (Recycle Bin, Profiles, Known shortcuts): done at de5cd9c9. Tests: the five new cases and the changed test failed first, and no other test. After the fix, 1345 component tests pass, 0 failed. Step 13: each change was taken out, and a test failed each time on each page that has the change, with two notes. Note 1: on Hotkeys the guard of the rows is caught by the test of backlog 259 for an older failed answer (`MobileList_WhenAnOlderLoadEndsLast_KeepsTheNewerRows`), not by a new test. Note 2: no test failed without the render at the start of a mobile load, although the plan says that one did. Ruling: the rule of Step 13 stays, so `MobileList_WhenItLoadsAgainAfterAFailedLoad_HidesTheOldError` was added on both pages, and it fails without that render. If this is wrong, the cost is two tests too many. The pull request now adds 25 tests, and the plan says 23. Deferrals: none.
- Task 3 (the records): done at 317eff34. Tests: none, docs only; changelog check exit 0. All 11 acceptance boxes are true. Deferrals: none.
- Closing step 1 (simplify): done inline, nothing to simplify. Hotstrings and Hotkeys have the same rules twice, as the plan decided.
- Closing step 2 (verify): the component tests control the order of the answers, and `QuickPageChanges_WhenTheOlderAnswerComesLast_KeepTheRowsOfTheLastPage` proves it in the browser. All 127 browser tests and 1345 component tests pass, 0 failed.
- Closing step 3 (document): the frontend `CLAUDE.md`, `CHANGELOG.md` and the item changed in Task 3. All 11 boxes are true. Nothing more to document.
- Gate at 7080482d: red in the PowerShell step, `CitationFreshness.Tests.ps1`. The two new `using` lines moved a line of `HotstringsPageTests.cs` from 88 to 90, and `backlog/done/114` cites it twice. Both citations now say 90. Build, format and `git diff --check main...HEAD` were green.
- Gate green at d6c0e2fa: build 0 warnings, format, 77 PowerShell suites, coverage (line 94.9%, branch 81.9%), `git diff --check main...HEAD`. Also 127 browser tests at 23764eca, 0 failed; no code changed after that.

## Failure edge to 4-execute (2026-12-29)

**Red evidence:**

```
Review round 1, Outside finding 1 and Claude finding 1 (https://github.com/s205109/AHKFlowApp/pull/546#pullrequestreview-6547522855): the mobile list of Hotkeys has no loading bar (HotkeysContent.razor:255-260), but acceptance criterion 1 names both pages and was ticked.
```

**Recovery task:** Review 1: the Hotkeys mobile list shows the loading bar of Hotstrings while the table, the list or the shortcut notices load, with component tests that fail first. Same pass, optional (Claude finding 3): leaving the page during a table reload no longer throws ObjectDisposedException, on both pages.

- Review 1, Outside finding 1 and Claude finding 1 (no loading bar on Hotkeys): done at e89caf7e. Tests: `LoadingBar_WhileLoadsOverlapAndTheNoticesLoad_StaysOn` in `HotkeysPageTests`, failed first because there was no bar. The owner agreed to the bar and to the changed line on the look in the item.
- Review 1, Claude finding 3 (optional, leaving the page during a table reload): done at e89caf7e. Tests: `LeavingThePage_WhileTheTableReloads_EndsWithoutAnError` on both pages, failed first with `ObjectDisposedException`. The fault was already on `main`.
- Review 1, Outside finding 2 (optional, the fixed second in the browser test): not changed. When the app works, the older answer changes nothing on the screen, so there is no signal to wait for. The component tests control the order exactly.
- Review 1, Claude finding 2 (optional, the rows wait for the notices): not changed. The plan chose it, and the item now names it as a known limit.
- Closing step 1 (simplify): nothing to simplify.
- Closing step 2 (verify): 1348 component tests and 127 browser tests, 0 failed.
- Closing step 3 (document): `CHANGELOG.md` and the item changed. All 11 boxes are true now, also the first one for Hotkeys. Nothing more to document.
- Gate green at 5c8bdf20: build 0 warnings, format, 77 PowerShell suites, coverage (line 94.9%, branch 81.9%), `git diff --check main...HEAD`. Also 127 browser tests at e89caf7e, 0 failed; no code changed after that.
- Review round 2, Claude review of 2ba53b05: no required finding, fix B is correct. One optional finding, already on `main` (leaving the page before the preferences are in): not changed, because it is rare. The item now names it as a known limit.
