# Plan progress: backlog 257

Plan: `docs/superpowers/plans/2026-12-27-design-system-shared-patterns-plan-257.md`

- Task 1 (the new `DESIGN.md` and the pictures of the kit): done at 569681c7. Tests: `git hash-object --no-filters docs/design/DESIGN.md` equals the blob of the design commit; no file outside `docs/design/references/shell/` names 228a7fe; 15 pictures, each in the folder's `README.md`. Deferrals: none.
- Task 2 (the API returns both numbers): done at e7aba073. Tests: the two new query tests failed before the change (no `UnfilteredTotalCount`) and the longer API test failed (no `unfilteredTotalCount`); all pass after it. `test-fast.ps1 -Mode Integration` passes (401, 31, 258 and 25 tests), and all 228 CLI tests pass with no edit. Deferrals: none.
