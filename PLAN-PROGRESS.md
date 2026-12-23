# Plan progress: backlog 243

- Task 1: done at 1626261c. Tests: pass, ActionsCellTests and both RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine tests. Deferrals: none. The new test failed with the old helper: the row buttons share one line, but 12931 differed by 1846.
- Simplify: nothing to simplify. Reviewed the diff inline, without the /simplify agents.
- Verify: the new test fails without the fix and passes with it. Both row buttons tests fail when the columns are too narrow, and when the buttons wrap. Both temporary changes are reverted.
- Document: cause filled in in docs/development/cycle-time-record.md, item boxes ticked. No CHANGELOG.md line, because the app did not change.
