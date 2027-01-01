# Plan 274: progress

- Task 1: done in `e0768a9e`, after the merge of `main` (`ecd46c81`) in `e1cf2203`. Tests: 2 new bUnit theories, 2 new browser
  methods in `HotkeyDialogsFlowTests`. 28 browser tests of the step passed, and no old test changed. UI tests with
  `KeyPicker|AhkCodePreviewPanel|Hotkey`: 350 passed, 1 failed once
  (`MobileList_WhenAnOlderLoadEndsLast_KeepsTheNewerRows(True)`, a list test of the page). It passed when run again alone.
  Different from the plan, by the Execute handoff: `KeyPicker` already had `OpenOnFocus` from backlog 267, so only `AutoFocus`
  is new. Its theory was proven by a fault put in on purpose. The keyboard test opens the editor with Enter, held for 500ms.
  Left for later: nothing.
