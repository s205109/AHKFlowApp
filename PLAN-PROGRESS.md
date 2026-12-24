# Plan progress: backlog 245

- Task 1: done at 2adaf25a. Tests: pass, HotkeyKindConditionalRulesTests 105 of 105, and the Fast slice. The lone CR row failed before the fix. Deferrals: none.
- Task 2: done at eb087f2c. Tests: pass, the changelog check. Deferrals: none.
- Simplify: nothing to simplify. Reviewed the diff inline: one call and one comment changed.
- Verify: the lone CR row of Raw_HashDirective_ReportsDirectiveMessage_NotInjectedDefinitionMessage fails before the fix and passes after it. Revert and Restore run the same rules, covered by SnapshotRuleCheckTests.
- Document: CHANGELOG.md and changelog.json updated, stored rows described in the item, boxes ticked. ahk-v2-syntax.md already says that a lone CR becomes LF.
- Gate green at 3fccbb42. Fast 3330 of 3330, 77 PowerShell suites, coverage thresholds met.
