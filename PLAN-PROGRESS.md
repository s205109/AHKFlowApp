# Plan progress: backlog 267

Plan: `docs/superpowers/plans/2026-12-31-add-panel-keyboard-focus-plan-267.md`

- Task 1 (focus of the Add panel): done at 501038c4. Tests: the three new browser tests, 2 failed and 1 passed without the fix, 3 passed with it; 1475 component tests and 17 browser tests pass. The nine broken variants of Step 6 were not run again: the code is the same as in the patch, on which they failed as the plan lists. Deferrals: none.
- Simplify: one change, at 3edb11fe. The two new `TaskCompletionSource` objects now run their continuations asynchronously, like the other browser tests. Nothing else to simplify. Checked inline, without agents, as the plan says.
- Verify: Blazor UI flow. Three new tests in `KeyboardAccessFlowTests.cs` pass. They were also run once at 375px, with a temporary change that was not committed: 3 passed.
- Document: the item boxes are ticked, with the exception of question 1. The rule is in `src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md`, and the line is in `CHANGELOG.md`. Nothing else to document.
- Gate: green at cfca236a67191be5b18692b5275b644e1c2f0a4a. Build, format check, 78 PowerShell suites, coverage thresholds and `git diff --check`.

## Failure edge to 4-execute (2027-01-01)

**Red evidence:**

```
Claude review of 33a8ed77, finding 1. New test AddPanelOfKnownShortcuts_AfterAClickBesideTheControls_KeepsTheFocus: click Save, click an empty place before the answer comes. Expected .mud-alert-text-error to be visible. The page showed 'An unexpected error occurred while loading the app.'
```

**Recovery task:** Review recovery 1: isFree in keyboardFocus.js always returns a boolean, and counts #main-content and h1 as free.

- Review recovery 1: done at b8e68429. Tests: the new test failed on the old script with the error page; the 18 browser tests of this page and of keyboard access pass now. Deferrals: none.
- Simplify: nothing to simplify. Checked inline, without agents.
- Verify: Blazor UI flow. `AddPanelOfKnownShortcuts_AfterAClickBesideTheControls_KeepsTheFocus` covers the finding.
- Document: the item boxes are still true. The rule in the Blazor `CLAUDE.md` and the line in `CHANGELOG.md` still fit. Nothing else to document.
- Gate after recovery 1: green at f2fe9117812382d2383790bdd36ce88d66944cbf. Build, format check, PowerShell suites, coverage thresholds and `git diff --check`.
