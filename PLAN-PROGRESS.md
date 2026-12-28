# Plan progress: backlog 257

Plan: `docs/superpowers/plans/2026-12-27-design-system-shared-patterns-plan-257.md`

- Task 1 (the new `DESIGN.md` and the pictures of the kit): done at 569681c7. Tests: `git hash-object --no-filters docs/design/DESIGN.md` equals the blob of the design commit; no file outside `docs/design/references/shell/` names 228a7fe; 15 pictures, each in the folder's `README.md`. Deferrals: none.
- Task 2 (the API returns both numbers): done at e7aba073. Tests: the two new query tests failed before the change (no `UnfilteredTotalCount`) and the longer API test failed (no `unfilteredTotalCount`); all pass after it. `test-fast.ps1 -Mode Integration` passes (401, 31, 258 and 25 tests), and all 228 CLI tests pass with no edit. Deferrals: none.
- Task 3 (one way to log in, and the gate): done at 8ef1fbe4. Tests: `SignInGateTests` did not build before the change (no `SignInGate`); they and `LoginDisplayTests` (13 tests) pass after it, with no change in what `LoginDisplayTests` asserts. Deferrals: none.
- Task 4 (the seven pages move behind the gate): done at f4cede12. Tests: the 7 rows of `SignedOutPagesTests` failed before the move; all 1281 UI tests and all 119 browser tests pass after it. In the page tests only the setup changed, and the old signed-out test of Known shortcuts is gone, because `SignedOutPagesTests` covers it. A test line of Task 3 changed, because `SnapshotEventGuardTests` refused a click on a `FindAll` element. Deferrals: none.
