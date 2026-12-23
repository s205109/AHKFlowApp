- Task 1, Run target uses the user folder names: done at ff69e5d6. Tests: pass, HotkeyEmitterTests 37 of 37. Deferrals: none.
- Task 2, find the folder and show the notice: done at d319e1fe. Tests: pass, UserFolderPathTests 38 of 38, no new build warning. Deferrals: none.
- Task 3, hotkeys show the Path warning: done at 4db8d48c. Tests: pass, HotkeyEditDialogTests 108 of 108, PathWarningFlowTests 1 of 1. Deferrals: none.
- Task 4, Raw hotstrings and templates show the Path warning: done at 628c51e7. Tests: pass, HotstringEditDialogTests and ProfilesPageTests 147 of 147. Deferrals: none.
- Simplify: one change, RunArgument now handles an empty part in one place (HotkeyEmitterTests 37 of 37). Skipped: a shared E2E PostAsync helper, a split of one theory, a debounce on the template fields and an earlier exit in FirstInCode, because the plan sets those shapes or the gain is under 1 ms.
- Verify: drove the running app with playwright-cli and looked at the inline row (.superpowers/239-inline-row.png). The warning was cut off and hid the Target field. Fixed in the commit before this line: the warning now sits below the field and wraps, and PathWarningFlowTests checks that it fits the cell (red before the fix, green after). UI.Blazor tests 1237 of 1237. The manual AutoHotkey check for the owner is still open.
- Document: all 14 acceptance boxes ticked, with a note on two of them. The syntax guide and the changelog were updated in Tasks 1 and 4. CONTEXT.md already defines both terms. The README needs nothing.
- Gate green at aa5a5611.
- Manual check: the owner pressed Ctrl+Alt+J on the generated line on 2026-12-23 and reported that it worked.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
dotnet test tests/AHKFlowApp.UI.Blazor.Tests --configuration Release --filter "FullyQualifiedName~UserFolderPathTests"
(with six new rows for Claude review 6486829390, not yet committed)

Expected UserFolderPath.FirstInTarget(target) to be <null>, but found "Public&&dir".
Expected UserFolderPath.FirstInCode(code) to be <null>, but found "{}".
Expected UserFolderPath.FirstInCode(code) to be <null>, but found "Public`n".
Expected UserFolderPath.FirstInCode(code) to be "O'Brien" with a length of 7, but "O" has a length of 1.
Failed!  - Failed:     6, Passed:    38, Skipped:     0, Total:    44
```

**Recovery task:** In UserFolderPath: end an unquoted name at & (finding 1); unescape `n, `r and `t before the search (finding 3); do not warn on a Format placeholder such as {} (finding 4); keep an apostrophe inside a name outside a string (finding 5). Finding 2 is declined.

- Recovery, Claude review findings 1, 3, 4 and 5: done at a3fb5775. Tests: pass, UI.Blazor 1243 of 1243. Deferrals: finding 2 declined.
- Simplify: nothing to simplify.
- Verify: only the search helper changed, so unit tests are the check. Six new rows were red before the fix. No screen changed, and the format check passed.
- Document: the boxes stay ticked. The known limit in the item now names `&`.
- Gate green at 83f544fc.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
dotnet test tests/AHKFlowApp.UI.Blazor.Tests --configuration Release --filter "FullyQualifiedName~UserFolderPathTests"
(with new rows for the two findings of the Outside review, not yet committed)

Expected UserFolderPath.FirstInTarget(target) to be <null>, but found "..".
Expected UserFolderPath.FirstInTarget(target) to be <null>, but found ".".
Expected UserFolderPath.FirstInTarget(target) to be "jane" with a length of 4, but ".." has a length of 2.
Expected UserFolderPath.FirstInCode(code) to be "{Jane}", but found <null>.
Failed!  - Failed:     4, Passed:    45, Skipped:     0, Total:    49
```

**Recovery task:** In UserFolderPath: do not count . or .. as a user folder (Outside finding 1); in Raw and templates, skip only a Format placeholder, not every name that starts with { (Outside finding 2).

- Recovery, Outside review findings 1 and 2: done at 70ab1984. Tests: pass, UI.Blazor 1248 of 1248. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: only the search helper changed, so unit tests are the check. Four new rows were red before the fix, and one guards the placeholder case. No screen changed, and the format check passed.
- Document: the boxes stay ticked. Nothing else to document.
- Gate green at f959f51f.
