# Progress — backlog 222

Plan: `docs/superpowers/plans/2026-12-07-show-in-progress-backlog-items-plan-222.md`. Execution is inline.

- Task 1: done at 6cde5157 (parser move at 911a68f3). Tests: pass. Deferrals: none.
  - UTF-8 mutation, first try: with the `[Console]::OutputEncoding` line removed, the suite stayed green. The suite ran the script in a child `pwsh` after it set its own console to UTF-8, and the child inherited that code page. So the script's switch was never needed.
  - Fix: the suite now runs the script in its own process, with the console at code page 437. The script's lines arrive as strings, so only the decoding of gh's output depends on the script.
  - UTF-8 mutation, second try: line removed, one failure, the em dash assertion on #504. Line restored: `Show in-progress tests passed.`
