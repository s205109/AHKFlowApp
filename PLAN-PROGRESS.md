# Progress — backlog 226

Plan: `docs/superpowers/plans/2026-12-09-progress-test-on-a-slow-runner-plan-226.md`. Execution is inline.

- Ruling: this file is the ledger, not the executing-plans skill's `.superpowers/sdd/` workspace — workflow.md Stage 4 names `PLAN-PROGRESS.md` — if wrong, a second ledger was skipped and nothing else.
- Pre-flight: no shared interfaces. Task 2 only records Task 1's outputs.
- Task 1: done at 43945e56. Tests: pass. Deferrals: none.
  - Step 1, before the change, branch at 5 s: `History was not read: [1/1] unit  elapsed 0s  remaining ~7s`, `Failed:` exit 1.
  - Step 3: `pwsh -NoProfile -File tests/Progress.Tests.ps1` printed `Progress tests passed.`, exit 0.
  - Step 4: branch at 5 s, `Done:` exit 0 in 6.5 s; branch at 15 s, `Done:` exit 0 in 16.5 s.
  - Step 5: `main` at 5 s, `History was not read: [1/1] unit  elapsed 0s  remaining ~7s`, `Failed:` exit 1.
  - Step 6: no `unit` history failed with `History was not read ... unknown`; `unit` = 30 and `unit` = 5 each failed with `The estimate must be from 11 s to 12 s`.
  - The full output is in the worktree's ignored `.superpowers/226-evidence.log`.
- Task 2: done at a1adbe0e. PR #509 description holds the change, the three delayed runs, the three history changes and the harness text; read back with gh pr view, it matched the file. All three acceptance boxes ticked.
