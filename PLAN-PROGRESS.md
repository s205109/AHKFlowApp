# Plan 268 progress

- Task 1: done at 1ce25edd. Tests: 1476 component tests pass, and 18 browser tests with `KnownShortcuts` or `KeyboardAccess` in their name pass. Without the fix, 1 component test and 4 browser tests failed. The code is the same as in the tried patch, so the ten broken variants of Step 5 did not run again. Looked at the panel in both themes at 1440 and 375px. Deferrals: none.
- Task 2: done at 77d98715. Tests: 1478 component tests pass, and 54 browser tests with `Hotkeys`, `Hotstring`, `Categor` or `Profile` in their name pass. Without the fix, all four new checks failed. The code is the same as in the tried patch, so the two broken variants of Step 5 did not run again. Deferrals: none.
- Simplify: two blank lines added at 04acfe14. Reuse, efficiency and depth: nothing to change. Done inline, without subagents, as the plan says.
- Verify: `KeyboardAccessFlowTests` and `HotkeysCrudFlowTests.RawBodySaveError_ShowsInlineOnTheBodyField` are extended and green. The panel was looked at in the running app in both themes at 1440 and 375px. No field in the frontend that can show an error is without an `ErrorId`. The Gate follows.
- Document: `docs/design/README.md`, the README of the pictures, the Blazor `CLAUDE.md` and `CHANGELOG.md` changed. All seven boxes of the item are ticked. The item names one thing without a tie, the error under a group of buttons.
- Gate green at b08fe208. Build, format and coverage ran at be3b7949. After that only two line numbers in two closed backlog items changed, and the PowerShell step and `git diff --check` ran again.

## Failure edge to 4-execute (2027-01-01)

**Red evidence:**

```
Claude review finding 1 on PR 561, KnownShortcutsContent.razor:55. Reproduced in the app: after Save, Tab out of Used by removes its error while the field stays empty.
```

**Recovery task:** Task 3: keep the error at Used by and What it does when the focus leaves the field (finding 1). Also show a message when a failed save leaves no error on screen (finding 2, optional).

- Task 3: done at 14ea7051. Tests: 1479 component tests pass, and 18 browser tests with `KnownShortcuts` or `KeyboardAccess` in their name pass. Without the fix, both new checks failed. Deferrals: none. The reviewer suggested `ValidateAsync()` before Save. The fix gives each text field its error as `Validation` instead, so every check of MudBlazor keeps the error. The edit dialogs use the same means.
- Simplify: nothing to simplify.
- Verify: in the running app, the errors stay after Tab out of "Used by" and "What it does", and "Used by" loses its error after typing. The Gate follows.
- Document: one sentence about `Validation` added to the Blazor `CLAUDE.md`. The seven boxes stay ticked, and they are true again.
- Gate green at f8941472. All five steps ran on that commit.

## Failure edge to 4-execute (2027-01-01)

**Red evidence:**

```
Claude review round 2 finding 1 on PR 561, KnownShortcutsContent.razor:361. A component test shows it: after a blur, the next Save leaves a field with aria-invalid true and no error text.
```

**Recovery task:** Task 4: a new Save clears what the two text fields stored from their own check (round 2 finding 1, required).

- Task 4: done at 67fabd80. Tests: 1479 component tests pass. The extended test failed without the fix. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: in the running app, no field is marked as wrong after a Save without a connection, and both errors come back at the next Save. The Gate follows.
- Document: the sentence about `Validation` in the Blazor `CLAUDE.md` now names `ValidateAsync()`. The seven boxes stay ticked.
- Gate green at 80aac9ef. All five steps ran on that commit.
