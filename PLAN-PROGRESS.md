# Plan progress: backlog 243

- Task 1: done at 1626261c. Tests: pass, ActionsCellTests and both RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine tests. Deferrals: none. The new test failed with the old helper: the row buttons share one line, but 12931 differed by 1846.
- Simplify: nothing to simplify. Reviewed the diff inline, without the /simplify agents.
- Verify: the new test fails without the fix and passes with it. Both row buttons tests fail when the columns are too narrow, and when the buttons wrap. Both temporary changes are reverted.
- Document: cause filled in in docs/development/cycle-time-record.md, item boxes ticked. No CHANGELOG.md line, because the app did not change.
- Gate green at 7073913f. The first coverage run was red: `HotkeysPageTests.Page_BulkDeleteOfOneRow_ReadsAsSingular` timed out with `Check count: 0` after 41 s, while other sessions kept the CPU at 100%. This branch does not touch that project. The full coverage step ran again at 11% CPU and passed, with all E2E tests.
- Review round 1, both reviews, no required finding. Claude review finding 1, optional: the item's text on the hotkeys page is corrected at 6a029b9c. Outside review finding 1, optional: fixed at 679ee723. The owner allowed that fix in Review on 2026-12-24.
- The new check fails when the helper reads the cell and the buttons in two calls: the button's bottom was at 8669, 3311 px below the bottom of the cell. All older checks in that test passed with the same fault.
- Gate green at 679ee723. All five steps passed: 77 PowerShell suites, 1 of them reused, and all 99 E2E tests.
