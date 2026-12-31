- Task 1: done at 64b63ed8. Tests: the 4 component cases with a failed save and the new browser test failed first. Then 1464 component tests and 6 browser tests passed. Deferrals: none.
- Simplify: nothing to simplify. The four review angles ran inline, because the plan says to work without subagents.
- Verify: ExpiredSessionFlowTests.SaveOnSettings_AfterTheSessionExpired_SaysThatTheAccountDoesNotHaveTheSettings failed before the fix and passes now. SettingsPageTests covers the other answers of the account.
- Document: item boxes, plan steps, CHANGELOG, changelog.json and the frontend CLAUDE.md updated. Nothing else to document.
- Gate green at 91f3e541.

## Failure edge to 4-execute (2026-12-31)

**Red evidence:**

```
dotnet test tests/AHKFlowApp.UI.Blazor.Tests --filter FullyQualifiedName~Save_WhileASaveOfAnEarlierVisitWaits
Failed: 2, Passed: 0.
olderAnswersFirst True: expected the error of the newer save, found "Settings saved.".
olderAnswersFirst False: expected no toast, found "Settings saved.".
Review findings of round 1, one by the Claude reviewer and one by the Outside review: Settings shows the answer of a save that is not the newest one.
```

**Recovery task:** Task R1: number the saves of Settings in a place that lives longer than the page, and show only the answer of the newest save.

- Task R1: done at fe389865. Tests: 3 new cases with two saves that overlap failed first. Then 1467 component tests and 6 browser tests passed. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: SettingsPageTests.Save_WhileASaveOfAnEarlierVisitWaits_ShowsOnlyTheAnswerOfTheNewestSave failed before the fix and passes now. The browser tests of ExpiredSessionFlowTests pass with the new registration.
- Document: one acceptance box added to the item and ticked, for the newest save. Nothing else to document.
- Gate green at dbea16e1.
