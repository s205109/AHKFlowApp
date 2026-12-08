# 223 - Cut the time of the powershell-suites job in CI

## Metadata

- **Epic**: Development process
- **Type**: Tooling
- **Interfaces**: none (CI job `powershell-suites`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

Backlog 196 measured the CI critical path at 752.5 s, against a target of 450 s or less. In all 20
measured runs, before and after backlog 188, the job `powershell-suites` finished last. Its step
`Run PowerShell suites` took a median of 683.5 s over the 10 after runs, so that step alone is above
the target. This item finds where those seconds go and cuts them.

## User story

As a developer, I want the CI critical path to meet its target, so that a pull request shows its
result sooner.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [ ] `docs/development/cycle-time-record.md` names where the time of the `Run PowerShell suites`
      step goes: the slowest Suites, how long each Worker waits, and what the last Worker runs.
- [ ] The record holds a CI critical path, taken with the method of measure 3, that is 450 s or less.
- [ ] Each change to a Suite, a Worker count or the job has its measured saving beside it in the
      record.

## Out of scope

- The flaky failures. Backlog 196 judged them, and each has its own item.
- The local Gate time. Backlog 188 judged it, and backlog 195 carries the remaining Suite speed-ups.
- Changing the target. The target of 450 s was approved on 2026-10-19.

## Notes / dependencies

- Evidence: `docs/development/cycle-time-record.md`, under `## After, measures 3 to 5 (backlog 196)`.
  The step times, for the runs in that table, are 463, 501, 552, 557, 671, 696, 732, 738, 750 and 810 s.
- Backlog 188 and backlog 195 already cut Suite time. The CI result is still 752.5 s, so check how the
  Workers share the Suites in CI before cutting more Suite time. CI has fewer logical processors than
  the local laptop.
- Spec: `docs/superpowers/specs/2026-12-08-cut-the-powershell-suites-ci-time-design-223.md`
- Plan: `docs/superpowers/plans/2026-12-08-cut-the-powershell-suites-ci-time-plan-223.md`
