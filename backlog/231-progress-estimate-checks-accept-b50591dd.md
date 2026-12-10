# 231 - Progress estimate checks accept any estimate format

## Metadata

- **Epic**: Test reliability
- **Type**: Fix
- **Interfaces**: none (`tests/Progress.Tests.ps1`)
- **Difficulty**: trivial
- **Stage**: 0-intake

## Summary

Backlog 228 (PR #511) replaced four exact estimate checks with `Assert-Estimate`. That helper reads the printed estimate back as a number of seconds, so it accepts any form that reads as the right number. The old full-history check asked for `remaining ~1m00s`. The new one also accepts `remaining ~60s` and `remaining ~1m0s`. So a change to the format of the estimate no longer fails any check. The Outside review of PR #511, round 1, raised this as an optional finding.

## User story

As a developer, I want the Progress Suite to fail when the estimate is printed in the wrong form so that a format change cannot reach the progress line unnoticed.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [ ] `Assert-Estimate` in `tests/Progress.Tests.ps1` fails a line that prints a whole number of seconds of 60 or more without minutes, such as `remaining ~60s`.
- [ ] `Assert-Estimate` fails a line whose minute form does not have exactly two digits of seconds from `00` to `59`, such as `remaining ~1m0s` or `remaining ~1m60s`.
- [ ] The Progress Suite still passes a run whose print is delayed, as the delay harness in the description of PR #511 shows.

## Out of scope

- The width of the range that `Assert-Estimate` accepts. Backlog 228 chose `floor(total - took)` to `total` on purpose.
- How `scripts/progress.common.ps1` formats or computes the estimate.

## Notes / dependencies

- Depends on backlog 228 (PR #511), which adds `Assert-Estimate`. Start this item after 228 merges.
- Spec: none — a small test fix.
- Plan: none — not yet picked up.
