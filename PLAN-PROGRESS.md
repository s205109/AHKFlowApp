# Plan progress: backlog 241

- Task 1: done at 7efe9aa5. Tests: pass, ShortcutWarningFlowTests and HotkeysCrudFlowTests. Deferrals: none. The plan expected the edit-row rule alone to be enough. It was not, so the task also trims the Hotkey cell padding, hides the alert icon, and adds overflow-wrap.
- Simplify: nothing to simplify. Reviewed the diff inline, without the /simplify agents. The old edit-mode checkbox rule is already deleted.
- Verify: the extended browser test fails on the old stylesheet and passes with the fix. Screenshot of a Run hotkey on Win+E at 1280 px shows the whole warning.
- Document: CHANGELOG.md and changelog.json updated, item root cause updated, boxes ticked.
- Gate green at a770e72b. E2E suite 98 of 98.
