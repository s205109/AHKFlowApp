# Plan progress: backlog 261

Plan: `docs/superpowers/plans/2026-12-29-path-warning-unquoted-path-with-a-space-plan-261.md`

- Task 1 (no button when the folder name is unclear): done at 5b53f4f4. Tests: the 7 new cases failed first, then all 1329 tests of `AHKFlowApp.UI.Blazor.Tests` passed. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: `UserFolderPathTests` and `HotkeyEditDialogTests` cover the rule and the message. Looked at once in the browser at 1280 x 800, in the inline row: the message is readable and stays inside its cell, there is no button, and with quotes one click gives `explorer.exe "%USERPROFILE%\x"`.
- Document: boxes ticked, known limits written into the item, changelog extended.
- Gate green at b3976ed4: build, format, 77 PowerShell suites, coverage (line 94.8%, branch 81.9%) and `git diff --check`.
