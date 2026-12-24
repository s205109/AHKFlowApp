# 251 - CoverageRunnerLanes first signal times out in CI

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suite)
- **Difficulty**: moderate
- **Stage**: 4-execute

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

## Cause

The first use of the C# compiler on a CI machine is slow, and it counts against the 15 seconds.

`run-coverage.ps1` puts each group of tests in a Windows job. The code for that is C# text that PowerShell
compiles in every run (`scripts/slice-runner.common.ps1:325`, "Add-Type -TypeDefinition $script:AhkFlowSliceJobSource -Language CSharp").
The case starts its clock before that, and it waits for the first signal
(`tests/DotnetLane.Common.ps1:91`, "stub/ready-$call"). Before this item it waited 15 seconds.

Measured on 2026-12-24 in [run 51611067339](https://github.com/s205109/AHKFlowApp/actions/runs/51611067339),
on 12 fresh `windows-latest` machines. Three real neighbour Suites ran beside the case. On half of the
machines, the compiler was used once before:

| Machines | Round | Compile | First signal |
|---|---|---|---|
| 6, compiler not used before | first | 5.7 to 8.5 s | 9.5 to 11.4 s |
| the same 6 | second to fourth | 0.6 to 1.3 s | 2.7 to 6.7 s |
| 6, compiler used once before | first | 1.0 to 1.5 s | 4.0 to 5.3 s |

So a slow first compile left only 3.6 to 5.5 of the 15 seconds. No probe round passed 15 seconds, and the
three red CI runs carry no step times. That the compile was the slow step in those runs too is a conclusion
from these facts:

- In CI, only the first case failed with this message. Only that case can meet a compiler that nothing used
  before. The two local failures were in other cases, while other test runs kept the computer busy.
- Before 2026-12-23, `CoverageRunnerProgress.Tests.ps1` started about 40 seconds earlier in the same CI job, in
  each of three runs that were read. It runs the same script, so it used the compiler first. In
  `powershell-suites-3`, no earlier Suite does that.
- A compile that takes 20 seconds longer gives exactly the message from CI, on the unchanged code.

## Fix

- The wait for the signal of a route ends after 60 seconds instead of 15. Its only task is to end a route that
  hangs. A route whose process has ended still fails at once, so the higher limit costs no time there.
- The message names the limit: `No completed Lane signal '<path>' after 60 seconds.`

Checked on Windows, with a change in the fixture's own copy of the script, just before the compile:

| Before the compile | Before the fix | After the fix |
|---|---|---|
| a delay of 20 seconds | fails after 15 s with the message from CI | passes |
| the process ends | not affected by the limit | fails after 3 s, with the output of the process |
| it hangs | fails after 15 s | fails after 60 s, and the message says so |

## User story

As a developer, I want a red `CoverageRunnerLanes` Suite to mean that something is wrong, so that I do not
have to run the job again to find out.

## Acceptance criteria

- [x] This item names what makes the first signal late, with step times from hosted runners.
- [x] The case that failed passes when the compile takes 20 seconds longer. It failed with that delay before
      the fix.
- [x] A route whose process ends before its signal still fails at once, with the output of that process.
- [x] A route that never gives its signal still fails, and the message says how long the Suite waited.
- [x] No case is skipped or weakened, and no case runs again by itself after a failure.

## Out of scope

- The stall of `LaneFileLockPrimitive.Tests.ps1` (backlog 225).
- How the Suites are divided over the CI jobs.
- The time that the compile itself takes in a real coverage run. It is about one second after the first use.

## Notes / dependencies

- CI run [51458920321](https://github.com/s205109/AHKFlowApp/actions/runs/51458920321) failed in the same
  Suite with another message, `The waiting route must retain the admission lock.` It happened once.
- Four of the 48 probe rounds ended with `Lane child output did not settle.` The probe kept six extra output
  reads open, so the probe itself may be the reason. No CI run of this Suite shows that message.
- Spec: none — the item is `moderate`
- Plan: `docs/superpowers/plans/2026-12-24-coveragerunnerlanes-first-signal-times-out-in-ci-plan-251.md`.
