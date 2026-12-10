# 231 - Progress estimate checks accept any estimate format

## Metadata

- **Epic**: Test reliability
- **Type**: Fix
- **Interfaces**: none (`tests/Progress.Tests.ps1`)
- **Difficulty**: trivial
- **Stage**: 9-ship

## Summary

Backlog 228 (PR #511) replaced four exact estimate checks with `Assert-Estimate`. That helper reads the printed estimate back as a number of seconds, so it accepts any form that reads as the right number. The old full-history check asked for `remaining ~1m00s`. The new one also accepts `remaining ~60s` and `remaining ~1m0s`. So a change to the format of the estimate no longer failed any check. The Outside review of PR #511, round 1, raised this as an optional finding, and the `/ship` review raised it again as important.

PR #511 closes this item. It adds direct `Format-ProgressDuration` cases to the Progress Suite, under the heading "How a duration is printed".

## User story

As a developer, I want the Progress Suite to fail when a duration is printed in the wrong form so that a format change cannot reach the progress line unnoticed.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] The Progress Suite fails when `Format-ProgressDuration` prints 60 seconds as anything but `1m00s`, such as `60s` or `1m0s`.
- [x] The Progress Suite fails when a minute form does not have two digits of seconds. A module changed to `'{0}m{1}s'` fails two cases, with `got: '1m0s'` and `got: '525600m0s'`.
- [x] The Progress Suite still passes a run whose print is delayed by 2 s, through the delay harness in the description of PR #511.

## Out of scope

- The width of the range that `Assert-Estimate` accepts. Backlog 228 chose `floor(total - took)` to `total` on purpose.
- How `scripts/progress.common.ps1` formats or computes the estimate.

## Notes / dependencies

- When filed, the criteria asked for `Assert-Estimate` itself to check the form. The fix instead pins the formatter's text directly, which a slow runner cannot change. So the criteria were rewritten to the outcome before closing. The item was never picked up on its own.
- Spec: none — a small test fix.
- Plan: none — closed by backlog 228's PR, with no plan of its own.
