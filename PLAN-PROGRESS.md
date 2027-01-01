# Plan progress: backlog 276

Plan: `docs/superpowers/plans/2027-01-01-round-buttons-in-select-mode-plan-276.md`

- Task 1 (round buttons in select mode): done at b145aab5. Tests: the new browser test failed without the change, because Add was visible. Without its visibility and height checks it failed too, because the tap opened the Add dialog. With the change, 10 browser tests and 359 component tests pass. Deferrals: none.
- Simplify: nothing to simplify. Checked inline, without agents.
- Verify: Blazor UI flow. `SelectMode_OnAPhone_HidesTheRoundButtons_AndDeleteTakesATap` covers the change.
- Document: the item boxes are ticked, and the line is in `CHANGELOG.md`. Nothing else to document.
- Gate: green at b145aab5. Build, format check, 78 PowerShell suites, coverage thresholds and `git diff --check`. The first Coverage run had one red test, `HotkeysPageTests.Header_WithAFilter_CountsBoth_AndFollowsADelete`. It is a known flake on a page that this item does not change, and the second run passed.
