# 251 - CoverageRunnerLanes first signal times out in CI

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suite)
- **Difficulty**: moderate
- **Stage**: 1-pickup

## Summary

The first case of `CoverageRunnerLanes.Tests.ps1` waits 15 seconds for a signal from the coverage runner.
In CI that wait sometimes ends too early, and then the check is red although nothing is wrong. This item
finds out what makes the first signal late, and removes the false failure.

## Seen in CI

Three times in 20 hours, always in the case `Coverage Lane route: direct nested=False`, with the message
`Timed out waiting for completed Lane signal '...\stub\ready-1'.`

| CI run | Date (UTC) | Job |
|---|---|---|
| [51408541951](https://github.com/s205109/AHKFlowApp/actions/runs/51408541951) | 2026-12-23 18:36 | `powershell-suites-3` |
| [51590878361](https://github.com/s205109/AHKFlowApp/actions/runs/51590878361) | 2026-12-24 13:04 | `powershell-suites-3` |
| [51605575547](https://github.com/s205109/AHKFlowApp/actions/runs/51605575547), attempt 1 | 2026-12-24 14:33 | `powershell-suites-3` |

A search covered the 235 CI runs since 2026-12-09, the day the Suite was added. It found no other run with
this message. The same message also came twice in local Gate runs on 2026-12-24, on a busy computer.

On 2026-12-23, backlog 236 and 237 deleted Suites, and the remaining Suites were divided over the three CI
jobs anew. `CoverageRunnerLanes.Tests.ps1` moved from `powershell-suites-1` to `powershell-suites-3`.

## User story

As a developer, I want a red `CoverageRunnerLanes` Suite to mean that something is wrong, so that I do not
have to run the job again to find out.

## Acceptance criteria

- [ ] This item names what makes the first signal late, with step times from hosted runners.
- [ ] The Suite passes when the first signal comes as late as the slowest one measured on a hosted runner.
- [ ] A route whose process ends before its signal still fails at once, with the output of that process.
- [ ] A route that never gives its signal still fails, and the message says how long the Suite waited.
- [ ] No case is skipped or weakened, and no case runs again by itself after a failure.

## Out of scope

- The stall of `LaneFileLockPrimitive.Tests.ps1` (backlog 225).
- How the Suites are divided over the CI jobs.

## Notes / dependencies

- CI run [51458920321](https://github.com/s205109/AHKFlowApp/actions/runs/51458920321) failed in the same
  Suite with another message, `The waiting route must retain the admission lock.` It happened once.
- Spec: none — the item is `moderate`
- Plan: to be written at Plan
