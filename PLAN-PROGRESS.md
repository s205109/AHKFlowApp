# Plan progress: backlog 241

- Task 1: done at 7efe9aa5. Tests: pass, ShortcutWarningFlowTests and HotkeysCrudFlowTests. Deferrals: none. The plan expected the edit-row rule alone to be enough. It was not, so the task also trims the Hotkey cell padding, hides the alert icon, and adds overflow-wrap.
- Simplify: nothing to simplify. Reviewed the diff inline, without the /simplify agents. The old edit-mode checkbox rule is already deleted.
- Verify: the extended browser test fails on the old stylesheet and passes with the fix. Screenshot of a Run hotkey on Win+E at 1280 px shows the whole warning.
- Document: CHANGELOG.md and changelog.json updated, item root cause updated, boxes ticked.
- Gate green at a770e72b. E2E suite 98 of 98.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Probe at 1280px, hotkey on Ctrl+T: text width=71.9px, font 14px Inter, split=[applications=81.6px]
```

**Recovery task:** Task 2: trim the edit-row alert side padding so no warning word splits at 1280px (review finding 1); wait for fonts and set the 1280px viewport in the test (finding 2)


- Task 2: done at 8a728631. Tests: pass, ShortcutWarningFlowTests and HotkeysCrudFlowTests, 14 of 14. Deferrals: none.
- Simplify: nothing to simplify. Reviewed the diff inline. The two paddings share one rule.
- Verify: the extended test fails on the previous stylesheet with Ctrl+T and passes with the fix. New screenshots for Win+E and Ctrl+T at 1280 px show whole words.
- Document: nothing to document. The CHANGELOG.md line still describes the fix.
- Gate green at cfc3c221. E2E suite 98 of 98.
- Review, Outside review finding 1 (optional): fixed at 4754cc6 on the owner's OK. This is an exception to workflow.md Stage 8 rule 4. The new check fails on a hidden box and on hidden text.
- Gate green at 4754cc6. ShortcutWarningFlowTests 8 of 8.
