# Plan progress: backlog 246

- Task 1: done at 3343603e. Tests: pass, Application.Tests 1831 of 1831. The two hotkey rows and the hotstring test failed before the fix. Deferrals: a directive after a leading `{` or `}`, noted in the item.
- Task 2: done at e7cb456d. Tests: pass, the changelog check. Deferrals: none.
- Simplify: nothing to simplify. Reviewed the diff inline: one shared line test replaces three copies of the same check.
- Verify: the closer rows of Raw_HashDirective_ReportsDirectiveMessage_NotInjectedDefinitionMessage and RawKind_DirectiveAfterCommentCloser_Fails fail before the fix and pass after it. Revert and Restore run the same rules, covered by SnapshotRuleCheckTests.
- Document: CHANGELOG.md and changelog.json updated, comment decision and stored rows described in the item, boxes ticked.
- Gate green at b685b7d8. Build, format and whitespace clean, 8 .NET test projects including E2E, coverage thresholds met, 77 PowerShell suites.
- Claude review round 1: 1 required and 3 optional findings, all confirmed. Wording fixed in cb423731, finding 4 deferred to the item's notes. The literal-text box is open and waits for the owner.
- Gate green at cb423731. Build, format and whitespace clean, 8 .NET test projects including E2E, coverage thresholds met, 77 PowerShell suites.
