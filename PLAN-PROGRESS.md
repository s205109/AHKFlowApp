# Plan progress: backlog 255

Plan: `docs/superpowers/plans/2026-12-27-page-widths-from-the-design-system-plan-255.md`

- Task 1 (the three widths and the space): done at 0e73f951. Tests: both new tests failed before the change ("found 213.0" and "found 229.0") and pass after it; all 114 browser tests pass, with no edit to another test; `dotnet format --verify-no-changes` is clean for the changed C# and Razor files. Deferrals: none.
- Task 2 (the look beside the kit, and the records): done at ebee343f. Tests: `generate-changelog-json.ps1 -Check` exits 0; app and kit compared at 375, 599, 601, 768, 899, 901 and 1440px in light and dark, the fold at 1440px, and the app at 2560px. Deferrals: plan Step 5 stays unticked, because the Categories item is not filed and has no number; acceptance box 3 stays unticked until that item's pull request merges.
- Simplify: nothing to simplify. The session checked the branch diff for reuse, simplification, efficiency and altitude itself, without the four agents of `/simplify`.
- Verify: the artifact is the two new browser tests in `tests/AHKFlowApp.E2E.Tests/ShellFlowTests.cs`. They failed before the change and passed after it, and all 114 browser tests passed. No exemption is used.
- Document: four of five acceptance boxes are ticked, and box 3 has its reason in the item. The frontend `CLAUDE.md` and `CHANGELOG.md` are updated, and the plan steps are ticked. No new domain term, so `CONTEXT.md` does not change.
- Task 2, Step 5 (later the same day): backlog 256 is the Categories item. Its number is now in item 255, so the step is complete and ticked.
- Gate: green at 77959748. Build and format clean, 77 PowerShell suites passed, coverage 94.9% line and 81.9% branch, `git diff --check` clean.

## Failure edge to 4-execute (2026-12-27)

**Red evidence:**

```
Claude review round 1 of pull request 541 at 106a6b2a, finding 2: Pages/NotFound.razor:4 keeps Class=mb-4 on the last element of the page, so the space below it is 80px (32px on a phone). Acceptance box 3 requires 64px (16px on a phone) on every page.
```

**Recovery task:** Remove mb-4 from Pages/NotFound.razor, with a browser test for the space below first. In the same pass, make AssertWidthAsync in ShellFlowTests.cs retry, so it cannot measure a card that Blazor removes (finding 1, optional).

- Recovery task: done at dc793108. Tests: `NotFoundPage_AtTheEndOfThePage_HasTheSameSpaceAsEveryPage` failed before the change ("but 80.0 differed by 16.0") and passes after it; all 7 `ShellFlowTests` pass; `dotnet format --verify-no-changes` is clean. The retry in `AssertWidthAsync` is test code only, so it has no test of its own. Deferrals: none.
- Simplify: nothing to simplify. The session checked the two changed files itself. The Health check and the new test now share `SpaceBelowAsync`.
- Verify: the artifact is the new browser test. No exemption is used.
- Document: no change. The changelog line and the frontend `CLAUDE.md` still agree with the app, and the acceptance boxes stay as they were.
- Gate: green at 6250d388. Build and format clean, 77 PowerShell suites passed, coverage 94.9% line and 81.9% branch, `git diff --check` clean.
- Review: closed. The Claude reviewer had two rounds and the Outside review had one. No required finding is open.
- Main merged in after backlog 256 (26b75d55), with no conflicts. Acceptance box 3 is ticked.
- Gate: green at 26b75d55. Build and format clean, 77 PowerShell suites passed, all test projects passed with the browser tests, coverage 94.9% line and 81.9% branch, `git diff --check` clean.
