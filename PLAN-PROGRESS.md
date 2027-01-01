# Plan 274: progress

- Task 1: done in `e0768a9e`, after the merge of `main` (`ecd46c81`) in `e1cf2203`. Tests: 2 new bUnit theories, 2 new browser
  methods in `HotkeyDialogsFlowTests`. 28 browser tests of the step passed, and no old test changed. UI tests with
  `KeyPicker|AhkCodePreviewPanel|Hotkey`: 350 passed, 1 failed once
  (`MobileList_WhenAnOlderLoadEndsLast_KeepsTheNewerRows(True)`, a list test of the page). It passed when run again alone.
  Different from the plan, by the Execute handoff: `KeyPicker` already had `OpenOnFocus` from backlog 267, so only `AutoFocus`
  is new. Its theory was proven by a fault put in on purpose. The keyboard test opens the editor with Enter, held for 500ms.
  Left for later: nothing.
- Task 2: done in the commit "feat: 274 focus on the first message after a failed save". Tests: 1 new browser method. 12
  browser tests and 109 `HotkeyEditDialog` UI tests passed. Different from the plan, by the Execute handoff: Save gets the
  focus only when `ahkFlowFocus.isFree()` says that no other control has it, and `editDialog.js` comes after
  `keyboardFocus.js` in `index.html`. One more step in the test than the plan lists: an error on "Target kind" with a value,
  because nothing covered the select branch of the script. It failed with that branch taken out. Left for later: nothing.
- Task 3: done in the commit "feat: 274 history of a hotkey opens on its newest version". Tests: 2 new bUnit methods, 1
  bUnit test changed, 1 new browser method. The 9 history UI tests and 27 browser tests of the step passed. Left for later:
  nothing.
- Task 4: done in the commit "docs: 274 kit pictures, differences, changelog". No new test. The look beside the kit ran with
  the API and the frontend in Release: every action in light and dark at 375, 768 and 1440px, the errors, the open code, the
  history at 1440 and 480px, and the two hotstring dialogs, which look as before. All 13 acceptance boxes are ticked, and the
  citation check passed on the spec and the plan. Left for later: the closing steps and the Gate.

Closing steps:

- Simplify: done. The skill asks for four review agents. The session had no request to start agents, so the four angles were
  checked inline. Applied: the indentation of the new form wrappers, one comment, and one alert selector in place of three.
  Skipped: a derived value in place of `_versionLoading`, because the plan names the field.
- Verify: done. The artifact is `HotkeyDialogsFlowTests` (5 tests passed after the simplify change), with the `Hotkey` UI tests
  (333 passed) and the look by eye of Task 4. No exemption.
- Document: done. The 13 boxes are ticked, and Task 4 changed the design documents, the frontend rules and the changelog.
  Nothing more to document: no word of `CONTEXT.md` and no skill changes.
- Gate, red runs: one run found two old line numbers in done backlog items, now fixed. One run was stopped for low memory.
  One run found a browser test of backlog 265 that still expected the old hotkey editor. That editor now keeps every label in
  the border, as the plan says. The test now reads the label inside an empty field in the hotstring editor, and its 4 tests
  passed. The plan did not name this test.
- Gate green at `5720b6f9`. All five steps passed, and the branch is pushed.

## Failure edge to 4-execute (2027-01-01)

**Red evidence:**

```
dotnet test tests/AHKFlowApp.E2E.Tests --filter FullyQualifiedName~History_OpensOnTheNewestVersion
With a refused Revert, Escape did not close the history. Expected: 0, Received: 1.
Claude review round 1, finding 1. The button goes off while it works, so it loses the focus:
(`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeyHistoryDialog.razor:137`, "_busy = true;")
```

**Recovery task:** Give the focus back to Revert after a refused Revert, so Escape closes the history (finding 1). In the same pass, clear the old version error when another version is chosen (finding 3), and give the back arrow a 44px touch area (finding 2).

- Review round 1: the three findings of the Claude review are fixed in `b53206a4`. Each new check was red before its fix.
- Simplify: nothing to simplify. The fix adds one focus step, one reset line and one touch rule.
- Verify: done. `HotkeyDialogsFlowTests` (5 passed) and the `Hotkey` UI tests (333 passed). No exemption.
- Document: nothing to document. The 13 boxes stay true, and the changelog line already covers the history and Escape.
- Gate green at `c16aef02`. All five steps passed.
- Review: the Outside review found nothing at `e17a6aaa`. `main` (268, 276) then conflicted and was merged in `b0f04eba`.
- Gate green at `b0f04eba`. All five steps passed on the merged code.
