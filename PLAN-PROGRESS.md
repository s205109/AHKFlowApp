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
- Simplify: nothing to simplify. The four angles (reuse, simplification, efficiency, altitude) were reviewed inline, not with four agents: the code diff is one 12-line test block. The new lines run inside the 5.1 child process, which loads only the progress module, so no shared test helper can be used there. Skipped: `[Math]::Max(0, ...)` is not needed for the range check, but it keeps the message from saying "from -3 s"; the literal 12 appears four times in a ten-line block, and the plan and the PR quote it. Altitude: a clock seam in the module would remove the time dependency at its root, but the item puts the module out of scope.
- Verify: no table row in AGENTS.md fits a test-only change. The changed test is its own artifact: Task 1 steps 3 to 6 ran on the committed change (43945e56) in this session, so the evidence is fresh. Verdict: verified.
- Document: all three acceptance boxes ticked (a1adbe0e); plan steps ticked (plans c17de09). Nothing else to document: no doc, README, CONTEXT.md or skill names this check.
- Document, corrected: a grep found the check named in the backlog 223 CI record (`docs/development/cycle-time-record.md:2196`, "Backlog 226 has since changed that check"). `scripts/check-citation-freshness.ps1` had failed with 3 problems. That row cited the test's old line 403, whose text Task 1 removed. This item's Summary held two citations in the wrong form, written at filing. Fixed in a799deb9: both lines now name the test file without a line number, and keep the module citation (`scripts/progress.common.ps1:235`, "$Tracker.History[$unitName] - $Tracker.CurrentWatch.Elapsed.TotalSeconds"). Rerun: `RESULT: no citation problem, 49 warning(s)`; the warnings point at other items and are older than this branch.
- Ruling: the record row and the Summary were reworded instead of marked `citation-check:ignore` — the marker skips the whole line, so it would also hide the module citation that still holds — if wrong, two history lines read slightly differently from when they were written.
- Gate at d16943b2: red. Build, format, the coverage slice (skipped: every changed path is excluded) and git diff --check passed. CitationFreshness.Tests.ps1 failed on the Document line above, which named two lines in the wrong form. That line now uses the canonical form.
- Gate green at 47b04f62. Build 0, format 0, PowerShell: All 80 suite(s) passed, coverage slice skipped (every changed path excluded), git diff --check main...HEAD clean.
