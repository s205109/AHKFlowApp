# Cycle time record (backlog 188)

This file records how fast the development cycle is, before and after backlog 188. It holds five
measures. Each measure is taken the same way before and after the work.

- `## Before` holds the baseline, taken on 2026-10-18 and 2026-10-19.
- `## Targets` holds the target the user approves for each measure.
- `## Audit` holds the test audit results.
- `## After` holds the numbers after the work.

The session folders under `TestResults/` are not tracked, so every number below is copied in.

## Before

### Machine and revision

- Revision: `8e617610f68d56e8a2d1c025906ae94ba7504fe4` on `feature/wt-speed-up-the-development-cycle`.
  Its merge base with `main` is `a00de1e4`, the merge of PR #451, so the two quick fixes from that
  pull request are part of the baseline.
- Machine: the developer's Windows 11 laptop. PowerShell 7.6.6, .NET SDK 10.0.400.
- Load: no other heavy work ran during the three cases. A first attempt on 2026-10-18 was stopped
  and thrown away, because a Windows VM on the same laptop was busy during it.
- The output never printed `Sharing the test Lane pool with:`, so no other run shared the test
  Lane pool.

### 1. Gate time

Method: `scripts/measure-test-modes.ps1` in Gate Mode runs the five Gate steps (build, format,
PowerShell Suites, coverage slice, diff check) as one timed run. Each case gets 1 warm-up and 3
counted runs. The warm-up is discarded, and the median of the counted runs is reported.

Case 1, full Gate with evidence reuse switched off:

```powershell
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -NoEvidenceReuse
```

- Preparation: none beyond the warm-up. The working tree was clean.
- Warm-up: 354.79 s (discarded).
- Counted runs: 350.84 s, 347.73 s, 359.72 s.
- **Median: 350.84 s.** Spread: 3.4 percent of the median.
- Step medians: build 6.54 s, format 45.29 s, PowerShell 295.21 s, coverage 0.14 s, diff check
  0.03 s.
- The coverage slice skipped itself in every run, because no file had changed.

Case 3, second Gate with no input changed (evidence reuse on, which today changes nothing):

```powershell
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD
```

- Preparation: none beyond the warm-up. The working tree was clean.
- Warm-up: 334.98 s (discarded).
- Counted runs: 335.92 s, 336.01 s, 354.04 s.
- **Median: 336.01 s.** Spread: 5.4 percent of the median.
- Step medians: build 4.76 s, format 40.61 s, PowerShell 291.39 s, coverage 0.12 s, diff check
  0.02 s.
- Case 3 is 4.2 percent faster than case 1. That is inside the 15 to 20 percent hourly drift this
  machine shows, so today the two cases are equal within noise.

### 2. Affected-test time

Method: case 2 of the same script. It runs one preparation Gate, then three fixed changes one after
another. Each change gets 1 warm-up and 3 counted runs. Before each run the script puts the Gate
evidence back to the state it had after the preparation run, and applies the change again.

```powershell
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Docs,Script,Code
```

- Preparation run: 346.08 s (build 6.13 s, format 45.03 s, PowerShell 294.71 s, coverage 0.17 s,
  diff check 0.03 s).

| Change | File changed | Warm-up | Counted runs | Median | Spread |
|---|---|---|---|---|---|
| Docs | `docs/development/testing-workflow.md` | 345.19 s | 341.26 s, 342.80 s, 343.70 s | **342.80 s** | 0.7 % |
| Script | `scripts/watch-task.ps1` | 341.82 s | 347.21 s, 343.88 s, 346.29 s | **346.29 s** | 1.0 % |
| Code | `src/Backend/AHKFlowApp.Domain/Entities/Category.cs` | 513.18 s | 510.32 s, 522.27 s, 513.63 s | **513.63 s** | 2.3 % |

Step medians per change:

| Change | build | format | PowerShell | coverage | diff check |
|---|---|---|---|---|---|
| Docs | 5.52 s | 44.93 s | 290.43 s | 0.16 s | 0.03 s |
| Script | 5.57 s | 44.98 s | 293.46 s | 0.16 s | 0.03 s |
| Code | 5.42 s | 46.55 s | 281.44 s | 180.80 s | 0.02 s |

- The change is one comment line at the end of the file. The script removes it after the case.
- The coverage slice skipped itself for Docs and Script, and ran for Code.
- Every change still runs all 77 PowerShell Suites, because the Gate cannot reuse a result yet.

### 3. CI critical path

Method: the last 10 runs of `ci.yml` with event `pull_request`, conclusion `success` and attempt 1.
A run's critical path is the latest `completedAt` among its required CI jobs, minus the run's
`startedAt`. The required jobs come from branch protection. On 2026-10-18 they were `build-test`,
`powershell-suites`, `bicep-lint`, `codex-skills-hash-parity` and `repo-invariants`.
`shipping-pr-closes-item` is also required, but it runs in another workflow.

```powershell
gh api repos/s205109/AHKFlowApp/branches/main/protection/required_status_checks --jq .contexts
gh run list --repo s205109/AHKFlowApp --workflow ci.yml --event pull_request --status success --limit 40 --json databaseId,attempt,startedAt
gh run view <id> --repo s205109/AHKFlowApp --json jobs --jq '.jobs[] | {name, completedAt}'
```

| Run | Critical path |
|---|---|
| 39143056466 | 763 s |
| 39142983069 | 780 s |
| 39142844349 | 781 s |
| 39142835600 | 800 s |
| 39136673805 | 725 s |
| 39136477682 | 785 s |
| 39136430795 | 769 s |
| 39136272688 | 773 s |
| 39135497378 | 757 s |
| 39135420630 | 540 s |

**Median: 771 s.**

### 4. Gate-required stage exits per item

Method: the last 10 items moved into `backlog/done/` on `origin/main`. In each item's git history,
read the pairs of removed and added `- **Stage**:` lines. Count a change from `6-verify` to any
higher stage, and a change from `8-review` to any higher stage. A move back to `4-execute` is a
failure edge and does not count.

```powershell
git log origin/main --no-renames --diff-filter=A --name-only --format= -- backlog/done/
git log origin/main --follow -p --format=%H -- backlog/done/<file>
```

The follow-up item repeats these commands with `4-execute` in place of `6-verify`, once the process
item merges.

| Item | Exits from 6-verify | Exits from 8-review | Total |
|---|---|---|---|
| 186 | 1 | 1 | 2 |
| 185 | 1 | 1 | 2 |
| 168 | 1 | 1 | 2 |
| 183 | 1 | 1 | 2 |
| 184 | 1 | 1 | 2 |
| 174 | 1 | 1 | 2 |
| 176 | 1 | 1 | 2 |
| 171 | 1 | 1 | 2 |
| 172 | 1 | 1 | 2 |
| 181 | 1 | 1 | 2 |

**Median: 2 per item.** This is a proxy. It does not see failed Gate attempts or repeated Gates
inside one stage.

### 5. Flaky failures

Method: every run of `ci.yml` and `shipping-pr-closes-item.yml` created from 2026-09-18 to
2026-10-18. A failure is any failed attempt; earlier attempts of a rerun come from
`gh api repos/s205109/AHKFlowApp/actions/runs/<id>/attempts/<n>`. A failure is flaky when a later
attempt of the same run, or a later run of the same workflow on the same `headSha`, succeeded.

```powershell
gh run list --repo s205109/AHKFlowApp --workflow ci.yml --created ">=2026-09-18" --limit 500 --json databaseId,attempt,conclusion,headSha,createdAt
gh run list --repo s205109/AHKFlowApp --workflow shipping-pr-closes-item.yml --created ">=2026-09-18" --limit 500 --json databaseId,attempt,conclusion,headSha,createdAt
```

- `ci.yml`: 300 runs, 304 attempts, 57 failures, 4 flaky.
- `shipping-pr-closes-item.yml`: 330 runs, 330 attempts, 14 failures, 0 flaky.

All four flaky failures were in job `powershell-suites`, step `Run PowerShell suites`:

| Run | Date | Suite | Failing case |
|---|---|---|---|
| 38236860070 | 2026-10-12 | `CoverageRunnerProgress.Tests.ps1` | Cancellation releases Lane and checkout ownership in a surviving host |
| 38779466003 | 2026-10-15 | `CiPowerShellSuiteRunner.Tests.ps1` | Lane one runner admits exactly two of four Workers; off admits all four |
| 38789497998 | 2026-10-15 | `CiPowerShellSuiteRunner.Tests.ps1` | the same case |
| 39002212507 | 2026-10-17 | `LanePool.Tests.ps1` | process crash, exit code -532462766 |

**Count: 4 per 30 days.**

### Suites ranked by time

Each Suite's median over the 3 counted runs of case 1. Together they hold 1,760.2 s of Suite time.
The runner spreads it over its Workers, so the PowerShell step took about 295 s of wall clock.
`baselineSeconds` in `tests/powershell-suites.json` now holds these medians, rounded to one
decimal, with 0.1 s as the lowest value. `CodexSkillsHashParity.Tests.ps1` does not run on Windows,
so it keeps its old value.

Excluded from the audit:

- `WorktreeRemoveHook.Tests.ps1`: backlog 068 is still open (in `backlog/blocked/`), and the audit
  leaves its Suite alone.
- `FrictionRecallSample.Tests.ps1`, `CleanupEventLabels.Tests.ps1`, `CleanupEventScripts.Tests.ps1`,
  `HarnessOverheadReport.Tests.ps1` and `IntervalUnion.Tests.ps1`: Task 4 retires them.

| Rank | Suite | Median | Note |
|---|---|---|---|
| 1 | `CiPowerShellSuiteRunner.Tests.ps1` | 177.4 s | |
| 2 | `StageTransition.Tests.ps1` | 169.9 s | |
| 3 | `AgentWorktreeGuard.Tests.ps1` | 111.5 s | |
| 4 | `WorktreeMergedCleanupEligibility.Tests.ps1` | 102.1 s | |
| 5 | `WatchTask.Tests.ps1` | 85.2 s | |
| 6 | `MeasureTestModes.Tests.ps1` | 84.7 s | |
| 7 | `WorktreeMergedCleanupSweep.Tests.ps1` | 78.8 s | |
| 8 | `WorktreeRemoveHook.Tests.ps1` | 72.6 s | excluded, backlog 068 |
| 9 | `WorktreeMergedCleanup.Tests.ps1` | 71.9 s | |
| 10 | `WorktreeSweepRemoteBase.Tests.ps1` | 65.3 s | |
| 11 | `BacklogStaleOpen.Tests.ps1` | 57.2 s | |
| 12 | `CoverageRunnerProgress.Tests.ps1` | 56.9 s | |
| 13 | `WorktreeLocalDevSetup.Tests.ps1` | 48.3 s | |
| 14 | `CitationFreshness.Tests.ps1` | 48.1 s | |
| 15 | `TestSqlContainerLifecycle.Tests.ps1` | 40.4 s | |
| 16 | `AgentPreCommitHook.Tests.ps1` | 29.9 s | |
| 17 | `TestFastDotnetProgress.Tests.ps1` | 29.0 s | |
| 18 | `LanePool.Tests.ps1` | 27.7 s | |
| 19 | `TestFastPowerShellMode.Tests.ps1` | 27.3 s | |
| 20 | `WorktreeLockHonored.Tests.ps1` | 27.1 s | |
| 21 | `CoverageSliceSkip.Tests.ps1` | 26.3 s | |
| 22 | `ProcessParity.Tests.ps1` | 23.0 s | |
| 23 | `WorktreeCreateHookStdin.Tests.ps1` | 20.2 s | |
| 24 | `ShippedPlanTicked.Tests.ps1` | 20.1 s | |
| 25 | `WorktreeHolderProbe.Tests.ps1` | 18.8 s | |
| 26 | `PrePushHook.Tests.ps1` | 18.7 s | |
| 27 | `WorktreeLeftoverBranch.Tests.ps1` | 17.9 s | |
| 28 | `GateWording.Tests.ps1` | 15.5 s | |
| 29 | `ShippingPrClosesItem.Tests.ps1` | 14.5 s | |
| 30 | `SuiteRunnerLinux.Tests.ps1` | 14.3 s | |
| 31 | `PlanWorkflowParity.Tests.ps1` | 14.0 s | |
| 32 | `BacklogNumbering.Tests.ps1` | 13.8 s | |
| 33 | `StopNextStepHook.Tests.ps1` | 12.0 s | |
| 34 | `WorkflowPdfGenerator.Tests.ps1` | 11.3 s | |
| 35 | `PrePushQuickChecks.Tests.ps1` | 11.1 s | |
| 36 | `ProcessAnchors.Tests.ps1` | 10.1 s | |
| 37 | `PlanSplitRecord.Tests.ps1` | 8.8 s | |
| 38 | `FrictionRecallSample.Tests.ps1` | 8.7 s | excluded, retired in Task 4 |
| 39 | `LaneFileLockPrimitive.Tests.ps1` | 7.0 s | |
| 40 | `WorktreePlanGuard.Tests.ps1` | 5.2 s | |
| 41 | `PreCommitAntiPatternHook.Tests.ps1` | 4.3 s | |
| 42 | `BacklogPlanPointer.Tests.ps1` | 3.8 s | |
| 43 | `CleanupEventScripts.Tests.ps1` | 3.4 s | excluded, retired in Task 4 |
| 44 | `WorktreeWatcherWindow.Tests.ps1` | 2.9 s | |
| 45 | `BlockUpstreamMpForksHook.Tests.ps1` | 2.8 s | |
| 46 | `Progress.Tests.ps1` | 2.8 s | |
| 47 | `WorktreeRemovalLog.Tests.ps1` | 2.6 s | |
| 48 | `RunIndependentSqlTests.Tests.ps1` | 2.4 s | |
| 49 | `ProcessFriction.Tests.ps1` | 2.3 s | |
| 50 | `WorktreePlansSymlink.Tests.ps1` | 2.3 s | |
| 51 | `RunFrontend.Tests.ps1` | 2.2 s | |
| 52 | `WorktreeBaseRef.Tests.ps1` | 2.0 s | |
| 53 | `WorktreeSpawnPruneOptOut.Tests.ps1` | 1.9 s | |
| 54 | `SuiteWorkerCount.Tests.ps1` | 1.8 s | |
| 55 | `CoverageInputCompleteness.Tests.ps1` | 1.5 s | |
| 56 | `SkillParity.Tests.ps1` | 1.4 s | |
| 57 | `WorktreeJsonEdit.Tests.ps1` | 1.3 s | |
| 58 | `ArchivedPlanFrozen.Tests.ps1` | 1.1 s | |
| 59 | `CodexParityCiJob.Tests.ps1` | 1.1 s | |
| 60 | `CiBuildTestSteps.Tests.ps1` | 1.0 s | |
| 61 | `ProcessWorkflow.Tests.ps1` | 1.0 s | |
| 62 | `RepoInvariantsCiJob.Tests.ps1` | 1.0 s | |
| 63 | `CoverageRunLock.Tests.ps1` | 0.9 s | |
| 64 | `HarnessOverheadReport.Tests.ps1` | 0.9 s | excluded, retired in Task 4 |
| 65 | `PersonalDefaultsSyncMarker.Tests.ps1` | 0.9 s | |
| 66 | `BacklogFolderParity.Tests.ps1` | 0.8 s | |
| 67 | `PrAgentConfiguration.Tests.ps1` | 0.8 s | |
| 68 | `TrxIntervals.Tests.ps1` | 0.8 s | |
| 69 | `CleanupEventLabels.Tests.ps1` | 0.7 s | excluded, retired in Task 4 |
| 70 | `HandoverRules.Tests.ps1` | 0.7 s | |
| 71 | `ShippingPrClosesItemWorkflow.Tests.ps1` | 0.7 s | |
| 72 | `AcceptanceBoxes.Tests.ps1` | 0.6 s | |
| 73 | `IntervalUnion.Tests.ps1` | 0.6 s | excluded, retired in Task 4 |
| 74 | `ProgressParallel.Tests.ps1` | 0.6 s | |
| 75 | `SkillLayout.Tests.ps1` | 0.6 s | |
| 76 | `WorktreeBranchName.Tests.ps1` | 0.6 s | |
| 77 | `WorktreePowerShellHost.Tests.ps1` | 0.5 s | |

### Proposed .NET verdict

Proposed: **worth an audit item.** The user confirms or changes this at Task 3.

- With no `.cs` change (case 1), the .NET steps are build and format: 51.8 s of 350.8 s, which is
  14.8 percent. The .NET tests do not run, because the coverage slice skips itself. The PowerShell
  step is 295.2 s, which is 84.1 percent.
- With a `.cs` change (the `Code` change in case 2), the .NET tests run in the coverage slice and
  take 180.8 s, which is 35.2 percent of 513.6 s. All .NET steps together take 232.8 s, which is
  45.3 percent. The PowerShell step is 281.4 s, which is 54.8 percent.
- So every code change pays about 171 s more than a docs change (513.6 s against 342.8 s). The
  .NET tests are the second largest cost of the Gate, and evidence reuse does not help the first
  Gate after a code change.
- Format is a fixed cost of about 45 s on every Gate. It is not a test, so a test audit does not
  cover it.

## Targets

Approved by the user on 2026-10-19.

| # | Measure | Baseline | Target |
|---|---|---|---|
| 1 | Gate time, full Gate with evidence reuse switched off | 350.8 s | 210 s or less (40 percent lower) |
| 2 | Affected-test time, Docs change | 342.8 s | 90 s or less |
| 2 | Affected-test time, Script change | 346.3 s | 150 s or less |
| 2 | Affected-test time, Code change | 513.6 s | 300 s or less |
| 3 | CI critical path | 771 s | 450 s or less |
| 4 | Gate-required stage exits per item | 2 | 2 or less |
| 5 | Flaky failures per 30 days | 4 | 1 or less |

- Measures 1 and 2 are judged at 188's closure, in its after record.
- Measures 3, 4 and 5 move to the follow-up item, with their targets, and are judged there.
- Backlog 196 judged measures 3, 4 and 5 in `## After, measures 3 to 5 (backlog 196)`.
- Measure 4 stays at 2 or less. After the process item merges, the counted stages are `4-execute`
  and `8-review`, so two exits per item remain normal.

.NET verdict: **worth an audit item**, confirmed by the user on 2026-10-19. Backlog 194 carries
the .NET test audit.

## Audit

### Candidate set

Picked on 2026-10-19: the ten slowest Suites from the ranking under `## Before`, less the
exclusions.

Batch 1:

1. `CiPowerShellSuiteRunner.Tests.ps1` (177.4 s)
2. `StageTransition.Tests.ps1` (169.9 s)
3. `AgentWorktreeGuard.Tests.ps1` (111.5 s)
4. `WorktreeMergedCleanupEligibility.Tests.ps1` (102.1 s)
5. `WatchTask.Tests.ps1` (85.2 s)

Batch 2:

6. `MeasureTestModes.Tests.ps1` (84.7 s)
7. `WorktreeMergedCleanupSweep.Tests.ps1` (78.8 s)
8. `WorktreeMergedCleanup.Tests.ps1` (71.9 s)
9. `WorktreeSweepRemoteBase.Tests.ps1` (65.3 s)
10. `BacklogStaleOpen.Tests.ps1` (57.2 s)

Exclusions:

- `WorktreeRemoveHook.Tests.ps1` (rank 8, 72.6 s): backlog 068 is still open, in
  `backlog/blocked/`.
- The five Suites Task 4 retired. None of them was in the top ten.
- Unmerged branches: no remote branch changes any candidate. The check ran
  `git log origin/main..<branch> -- tests/<Suite>` over the six remote branches other than
  `main`. This branch changes `MeasureTestModes.Tests.ps1` itself (Task 1), which does not exclude
  it.

### The refuter's method

The refuters use the `test-value-evidence` skill from the `dotnet-test` plugin. The installed
copy lacked it until 2026-10-19. `claude plugin update` reported "already at the latest version
(1.0.0)", because the plugin gained the skill without a new version number. An uninstall and a
fresh install of `dotnet-test@dotnet-agent-skills` brought it in, at source commit `10d85e25`.

### Isolation check

Run on 2026-10-19: one workflow agent with `isolation: 'worktree'`, asked only to print its
working directory and `git branch --show-current`.

- Time: 88.9 s for the whole workflow, from 08:59:52. The agent itself did almost nothing.
- What the copy creates: the `WorktreeCreate` hook runs `scripts/new-worktree.ps1`, so each copy
  is a full managed worktree.
  - A worktree at `.claude/worktrees/wf_f47e00c5-410-1`, on a new local branch
    `fix/wt-wf_f47e00c5-410-1`. The branch was not pushed.
  - A port slot: API 5610, UI 5611, SQL 14334, with its own database name and Compose project.
    That was the only free slot below 5612.
  - A merged-cleanup sweep over all eight other worktrees (09:00:05 to 09:00:08 in
    `worktree-removal.log`). It kept all eight.
  - No backlog item, and no change to `backlog/` in the main checkout.
- What it left behind: the worktree, its branch and its port slot. The workflow did not remove
  the copy, although the agent changed nothing in it.
- Inside the copy, `git branch --show-current` was refused. The worktree guard blocks git there,
  the same way it blocks git in an entered session. A refuter in a copy could not run git.

### Refuter mode

Refuters run one at a time, in this worktree. That is the default from the plan. The isolation
check rules out copies: each copy is slow to make, takes a port slot and a branch, runs a
cleanup sweep, stays behind afterwards, and cannot run git.

### Batch 1

The saved workflow is `.claude/workflows/test-audit.js`, with `meta.name` `'test-audit'`. Run
`wf_de859706-6ad` took 164.5 minutes and 1.72 million subagent tokens, for 5 auditors and 5
refuters. Every refuter left the worktree clean.

The auditors gave 473 verdicts: 320 KEEP, 92 SPEED UP, 38 MERGE, 17 REMOVE and 6 REWORK. The
refuters tested all 55 REMOVE and MERGE claims. They upheld 46 and refuted 9.

The user approved the work by group on 2026-10-19, with a limit of about five hours of runs:

- Apply the 46 upheld claims. Drop the 9 refuted ones.
- Apply the 12 largest SPEED UP proposals that change test code only.
- Defer the other 80 SPEED UP proposals and the 6 REWORK proposals to a backlog item. Two of the
  deferred ones need a production refactor: the StageTransition 15-edge loop and the in-process
  GitHub Actions worker count.

Each Suite ran alone, three times per point. The table gives the median in seconds.

| Suite | Before | After remove and merge | After speed-ups |
|---|---|---|---|
| `CiPowerShellSuiteRunner.Tests.ps1` | 117.9 | 111.6 | 104.2 |
| `StageTransition.Tests.ps1` | 111.3 | 95.7 | 94.0 |
| `AgentWorktreeGuard.Tests.ps1` | 67.8 | 57.8 | 50.9 |
| `WorktreeMergedCleanupEligibility.Tests.ps1` | 64.5 | 63.0 | 37.1 |
| `WatchTask.Tests.ps1` | 66.4 | 56.3 | 44.3 |
| Total | 444.4 | 384.4 | 330.7 |

The five Suites lost 113.7 seconds, or 25.6 percent. The time is Suite time, run alone. A Gate
runs Suites in parallel, so its wall-clock saving is smaller.

What changed, per Suite:

- `CiPowerShellSuiteRunner`: 7 driver runs removed and 4 merged into existing cases. Two barrier
  timeouts are shorter, and the Lane "off" iteration is gone.
- `StageTransition`: 6 cases merged into existing fixtures. Fixture seeds are cached per seed
  shape. The cache saved only 1.7 seconds of the 17 the auditor estimated.
- `AgentWorktreeGuard`: 11 duplicate cases removed and 1 merged. A git probe cache runs around the
  three long decision loops, the shim loop shares one stub harness, and the no-regression loop
  keeps one command per tier.
- `WorktreeMergedCleanupEligibility`: 6 cases removed and 3 merged. Two loops lost a repeated
  iteration. This Suite gained most from the speed-ups: 25.9 seconds, against an estimate of 11.
- `WatchTask`: 4 cases removed and 4 merged. The replacement race waits 3 seconds after the
  replacement prints, not 10. The range checks run in the same process.

Two of the new seams were proved with a mutation. Removing the `-Index` range check fails the
range case. Removing `git` from the shim's candidate pattern fails all 12 git commands in the
shim loop. Each commit body names the test that still catches each removed case.

The deferred work is listed in `docs/development/test-audit-deferred.md`.

### Batch 2

Batch 1 used more tokens than planned, so batch 2 ran with lean settings. An auditor returned only
the cases it would change that save 0.5 seconds or more. Refuters ran at medium effort, and
tested every REMOVE and every MERGE that saves 1 second or more. Run `wf_b44c3500-c14` took 36.8
minutes and 0.84 million subagent tokens, for 5 auditors and 4 refuters. `BacklogStaleOpen` had
no claim to refute. Every refuter left the worktree clean.

The auditors proposed 42 changes, about 112 seconds in all: 31 SPEED UP, 10 MERGE and 1 REMOVE.
The refuters tested 9 claims and upheld all 9. Two MERGE claims saved less than 1 second each, so
no refuter tested them.

The user approved two of three groups on 2026-10-19:

- Group A: apply the 9 upheld claims, about 25 seconds.
- Group B: apply the 18 SPEED UP proposals that only change a number, such as a sleep, a timeout
  or a filler-commit count, about 28 seconds.
- Group C: defer the 13 SPEED UP proposals that need new fixture code, and the 2 untested MERGE
  claims, about 59 seconds. Batch 1's seed cache saved only 1.7 of an estimated 17 seconds, so
  fixture rewrites carry more risk for their estimate.

Each Suite ran alone, three times per point, after one warm-up run. The table gives the median in
seconds.

| Suite | Before | After |
|---|---|---|
| `MeasureTestModes.Tests.ps1` | 68.1 | 45.4 |
| `WorktreeMergedCleanupSweep.Tests.ps1` | 46.3 | 30.3 |
| `WorktreeMergedCleanup.Tests.ps1` | 41.4 | 29.0 |
| `WorktreeSweepRemoteBase.Tests.ps1` | 32.6 | 29.8 |
| `BacklogStaleOpen.Tests.ps1` | 30.6 | 22.4 |
| Total | 219.0 | 156.9 |

The five Suites lost 62.1 seconds, or 28.4 percent, against an estimate of about 53.

What changed, per Suite:

- `MeasureTestModes`: 3 cases merged into existing cases. Stub sleeps are zero where a case
  asserts only calls or signals, and smaller where it compares run times. The warm-up ceiling
  case waits for a 3 second settle target, not 5.
- `WorktreeMergedCleanupSweep`: 3 sweeps merged into 2 existing sweeps. The kill timeout is 1
  second, not 3.
- `WorktreeMergedCleanup`: 17 negative eligibility checks removed. Each one repeated a negative
  `Test-BranchOwnWorkWasMerged` check, which runs the same verdict. The three config sections
  share one repository.
- `WorktreeSweepRemoteBase`: the report-mode sweep merged into the end-to-end `-Cleanup` sweep.
  The refuter showed that `WorktreeLeftoverBranch.Tests.ps1` still catches a stale report-mode
  base.
- `BacklogStaleOpen`: the cases use a limit of 3 and fewer filler commits, in place of the
  default limit of 12 and up to 29 commits. Two cases still pin the default limit.

One change made a case stronger. The bulk-edit row now uses 3 filler commits, so it fails when
the bulk edit is read as the stamp. With 9 filler commits it passed on that defect. A mutation
proved it: dropping the `-G` Stage-line filter from the stamp lookup fails only that row.

The deferred rows are under `## Batch 2` in `docs/development/test-audit-deferred.md`. The
workflow reference is `docs/development/test-audit-workflow.md`.

### Gate reuse per Suite

Each candidate Suite carries a `reuse` field in `tests/powershell-suites.json`. Two are eligible:

- `StageTransition.Tests.ps1`: eligible. Its git repositories are fixtures, and its `gh` is a fake.
- `WatchTask.Tests.ps1`: not eligible. Its script lists the directories next to the real
  checkout, which no key covers. The review of pull request 454 found this; it was eligible at
  first.
- `WorktreeMergedCleanup.Tests.ps1`: eligible. Its shared helper now names
  `scripts/cleanup-merged-worktrees.ps1` by a written-out path, so the resolver can follow it.
- `BacklogStaleOpen.Tests.ps1`: not eligible. Its last two checks read the live repository: its
  backlog items and its base branch. The final review found this; it was marked eligible at first.
- `CiPowerShellSuiteRunner.Tests.ps1`: not eligible. It runs `cmd` and reads the machine's core
  count.
- `AgentWorktreeGuard.Tests.ps1`: not eligible. It runs bash, cmd and Windows PowerShell, and
  reads the user profile.
- `WorktreeMergedCleanupEligibility.Tests.ps1`: not eligible. Its sweep child calls the real `gh`.
- `WorktreeMergedCleanupSweep.Tests.ps1`: not eligible. Its sweep child calls the real `gh`.
- `WorktreeSweepRemoteBase.Tests.ps1`: not eligible. It runs Windows PowerShell 5.1, and its sweep
  child calls the real `gh`.
- `MeasureTestModes.Tests.ps1`: not eligible. It dot-sources a runspace parameter, which the
  resolver cannot follow.

Two PowerShell Mode runs on 2026-10-19 proved reuse. Both passed all 73 Suites. The second printed
`REUSED` for the four Suites eligible then and ran the other 69. Then `# probe` was appended to
`scripts/watch-task.ps1` for one more run. `WatchTask` ran again and passed, and the other three
eligible Suites were reused. The file's bytes were restored afterwards.

## After

Measured on 2026-10-20 at revision `e138787f`, the final revision: the last commit that changes
a script or a Suite. The commands and their order are the ones under `## Before`, each with
`-BaseRef HEAD`. No run printed `Sharing the test Lane pool with:`. The coverage step was in the
same state as before in every case: it skipped itself in case 1, case 3, `Docs` and `Script`, and
it ran for `Code`.

One commit came after this measurement. CI failed at Ship on the warm-up ceiling case in
`MeasureTestModes.Tests.ps1`, whose settle target audit batch 2 had cut from 5 to 3 seconds.
Commit `cbd3797a` put the original 300 ms runs and 5 second target back. That adds about 2
seconds to one Suite, which runs beside the others, so the Gate times move by less than that.
Every target is missed by 90 seconds or more, so no verdict can change. On 2026-10-22 the user
chose to keep this measurement rather than run it again.

### 1. Gate time

Case 1, full Gate with evidence reuse switched off:

- Warm-up: 317.39 s (discarded).
- Counted runs: 313.95 s, 315.62 s, 319.10 s.
- **Median: 315.62 s**, against 350.84 s before: 10.0 percent lower. Spread: 1.6 percent.
- Step medians: build 5.75 s, format 47.15 s, PowerShell 262.83 s, coverage 0.18 s, diff check
  0.03 s.

Case 3, second Gate with no input changed, evidence reuse on:

- Warm-up: 267.46 s (discarded).
- Counted runs: 272.97 s, 307.70 s, 309.37 s.
- **Median: 307.70 s**, against 336.01 s before: 8.4 percent lower. Spread: 11.8 percent.
- Step medians: build 5.06 s, format 47.69 s, PowerShell 254.45 s, coverage 0.16 s, diff check
  0.02 s.
- Two Suites were eligible for reuse. Case 1 against case 3 is the saving that reuse alone buys:
  8.4 seconds of PowerShell step.

### 2. Affected-test time

Preparation run: 319.33 s (build 6.21 s, format 46.97 s, PowerShell 265.96 s, coverage 0.16 s,
diff check 0.02 s).

| Change | Warm-up | Counted runs | Median | Before | Change |
|---|---|---|---|---|---|
| Docs | 280.79 s | 278.61 s, 296.83 s, 342.47 s | **296.83 s** | 342.80 s | -13.4 % |
| Script | 302.87 s | 308.77 s, 305.29 s, 297.84 s | **305.29 s** | 346.29 s | -11.8 % |
| Code | 486.48 s | 491.60 s, 492.46 s, 526.03 s | **492.46 s** | 513.63 s | -4.1 % |

Step medians per change:

| Change | build | format | PowerShell | coverage | diff check |
|---|---|---|---|---|---|
| Docs | 5.30 s | 41.80 s | 251.40 s | 0.17 s | 0.03 s |
| Script | 5.63 s | 50.23 s | 251.62 s | 0.15 s | 0.03 s |
| Code | 6.39 s | 49.53 s | 236.81 s | 199.69 s | 0.02 s |

### Verdict

| # | Measure | Before | After | Target | Verdict |
|---|---|---|---|---|---|
| 1 | Gate time, reuse off | 350.8 s | 315.6 s | 210 s or less | **missed** |
| 2 | Affected-test time, Docs | 342.8 s | 296.8 s | 90 s or less | **missed** |
| 2 | Affected-test time, Script | 346.3 s | 305.3 s | 150 s or less | **missed** |
| 2 | Affected-test time, Code | 513.6 s | 492.5 s | 300 s or less | **missed** |

Every number fell, and every target was missed. The build, format and diff check steps take about
50 seconds together, and the PowerShell step still takes 237 to 263 seconds. The audit made the
Suites faster. Reuse adds little, because only 2 of 73 Suites are eligible: the two reviews took
away `BacklogStaleOpen` and `WatchTask`, which read state no key covers.

Stop S6, answered by the user on 2026-10-20: **accept the result.** The answer was given on the
first measurement below; this one, on the final revision, misses the same four targets. The
misses stand as recorded. The remaining speed-ups stay in backlog 195.

### The first measurement, at `8a326f89`

Taken on 2026-10-19 and 2026-10-20, before the two review fixes and the Simplify commit. Plan rule
G9 asked for this task to run again on the final revision, which the section above does.

- Case 1: median 311.31 s. One run stalled for about half an hour, most likely in machine sleep,
  and the median does not use it.
- Case 3: median 241.55 s. Four Suites were eligible then, and reuse saved 57.4 seconds of
  PowerShell step.
- Case 2: `Docs` 287.78 s, `Script` 251.47 s, `Code` 456.28 s.

An attempt at case 1 failed in its second run. `WorktreeMergedCleanupSweep.Tests.ps1` stopped
with "Cannot convert value System.Object[] to type System.Boolean": an `Assert-True` received an
array. The same Suite then passed 12 runs in a row on its own, and it passed in every other Gate
run. The message names no line, so the cause is not found. It is recorded here as one flaky
failure under load.

### Gate executions

From this worktree's `TestResults/gate-log.jsonl`, between 2026-10-19 20:14 and 23:43 UTC, after
Task 10. This is reported on its own, and is not compared with the stage-exits measure.

- 27 PowerShell-step runs over the real Suites. 20 ran with reuse on, and 7 with reuse off.
- 1,928 Suite results executed and 43 reused.
- Elapsed time per run: 194.5 s to 281.6 s, plus the one stalled run of 2,021 s.
- Budget warnings: `TestFastPowerShellMode.Tests.ps1` 7 times, and six other Suites once each.
- The log also holds 6 lines from fake Suites, all written before Task 11 fixed the test that
  leaked them.

### Audit results per batch

| Batch | Removed | Merged | Reworked | Sped up | Deferred |
|---|---|---|---|---|---|
| 1 | 28 cases | 18 cases | 0 | 12 proposals | 80 SPEED UP, 6 REWORK |
| 2 | 17 duplicate checks (1 claim) | 8 cases | 0 | 18 proposals | 13 SPEED UP, 2 MERGE |

Refuted claims: 9 in batch 1, none in batch 2. The deferred rows are in
`docs/development/test-audit-deferred.md`, and backlog 195 carries them.

### Baselines refreshed

`baselineSeconds` in `tests/powershell-suites.json` now holds the case-1 median of each Suite the
audit changed, and of `GateEvidence.Tests.ps1`, from the final-revision run above:

| Suite | Before | After |
|---|---|---|
| `CiPowerShellSuiteRunner.Tests.ps1` | 177.4 | 150.6 |
| `StageTransition.Tests.ps1` | null | 136.6 |
| `AgentWorktreeGuard.Tests.ps1` | 111.5 | 86.7 |
| `WorktreeMergedCleanupEligibility.Tests.ps1` | 102.1 | 65.0 |
| `WatchTask.Tests.ps1` | 85.2 | 70.2 |
| `MeasureTestModes.Tests.ps1` | 84.7 | 68.9 |
| `WorktreeMergedCleanupSweep.Tests.ps1` | 78.8 | 52.0 |
| `WorktreeMergedCleanup.Tests.ps1` | 71.9 | 55.9 |
| `WorktreeSweepRemoteBase.Tests.ps1` | 65.3 | 55.6 |
| `BacklogStaleOpen.Tests.ps1` | 57.2 | 41.0 |
| `GateEvidence.Tests.ps1` | null | 33.8 |

`TestFastPowerShellMode.Tests.ps1` warned in 7 runs but was not audited, so its baseline is
unchanged.

## Backlog 195

Backlog 195 applied or rejected the deferred rows of four Suites. Each Suite ran alone with
`scripts/run-powershell-suites.ps1 -Suite <file>`: one warm-up run, then three counted runs. The
numbers below are the medians of the counted runs, in seconds. A run that printed "Sharing the
test Lane pool with:" would not count. No run printed it.

### Final Suite time, run alone

These after measurements cover the final code, at `2b527da5`. That includes the second review
round: the installed-jq shim runs and the reused-fixture checks. Each Suite had one warm-up and
three counted runs. No run shared the Lane pool.

| Suite | Historical before (s) | Final counted runs (s) | Final median (s) |
|---|---|---|---|
| `WatchTask.Tests.ps1` | 42.0 | 27.9, 29.0, 27.5 | 27.9 |
| `CiPowerShellSuiteRunner.Tests.ps1` | 113.4 | 82.0, 82.2, 87.3 | 82.2 |
| `StageTransition.Tests.ps1` | 92.8 | 75.4, 72.7, 69.6 | 72.7 |
| `AgentWorktreeGuard.Tests.ps1` | 42.6 | 47.4, 46.4, 45.9 | 46.4 |

The before sets come from the original task measurements, on earlier machine load.
They provide historical context, not a controlled measurement of this recovery's saving.
These medians replace two earlier sets from earlier code: 31.2, 82.0, 65.5 and 38.6 s, then
28.3, 78.2, 68.4 and 44.9 s at `4989055f`. AgentWorktreeGuard is higher than both, because
it gained the shim coverage repairs and the installed-jq runs.
The original samples and discarded drifted sets remain in commit a539e7db.
The samples are saved locally in `.superpowers/review4-medians.json` and matching logs.

### Changes timed on their own

A change timed on its own had a stopwatch around the code it touched. The Suite printed the
stopwatch at its end, and the stopwatch was never committed. The three runs after one change are
the before set of the next change. A change stays only when its median fell by 1 s or more.

| Suite | Change | Rows | Before | After | Verdict |
|---|---|---|---|---|---|
| `WatchTask` | W-A: run the script in this process | 71, 72, 75, 76, 87 to 90 | 9.06 | 1.91 | kept |
| `WatchTask` | W-B: `Start-ThreadJob` in all 15 job cases | 73, 77 to 86 | 26.32 | 21.90 | kept |
| `WatchTask` | W-C: cap the stubbed 500 ms sleeps at 50 ms | 70, 74 | 4.54 | 1.41 | kept |
| `CiPowerShellSuiteRunner` | C-B: runs that fail before any Suite run in this process | 37, 42, 43, 44, 48 to 52 | 6.96 | 0.82 | kept |
| `CiPowerShellSuiteRunner` | C-A: `Resolve-SuiteWorkerCount`, its cases, and two runner runs kept | 31, 32, 34, 35 | 11.19 | 3.47 | kept |
| `StageTransition` | S-A: the loop skips four edges that named cases prove | 53 | 23.69 | 19.83 | superseded; rejected after recovery |
| `StageTransition` | S-B: four driver refusals run on `$fx` | 54, 56, 60, 69 | 2.86 | 0.52 | kept |
| `StageTransition` | S-C: six round cases run on `$rd` | 61, 62, 63, 65, 66, 67 | 6.69 | 2.22 | kept |
| `AgentWorktreeGuard` | G-A: seven decision loops run inside the probe memo | 20, 21, 23 to 27 | 4.02 | 1.62 | kept |

The W-B stopwatch read 24.29 s in the first before set, and 26.32 s after W-A. Its cases did not
change in between, so the difference is machine drift. Both numbers are more than 1 s above its
after median. The C-A stopwatch read 12.66 s in the first before set, and 11.19 s after C-B, for
the same reason. The S-B stopwatch read 2.40 s in the first before set and 2.86 s after S-A. The
S-C stopwatch read 7.25 s, then 6.93 s, then 6.69 s. Each is more than 1 s above its after
median either way.

The G-A row comes from the back-to-back pair at the end. Its first pair read 13.01 s before and
2.36 s after, but the machine sped up between the two sets, so that pair overstates the gain.
Even at the slow speed, the first after run read 3.39 s.

The review replaced the entry-point helpers with fresh runspaces. The original helper timings
above are historical. A new comparison ran the actual affected cases in focused Suite slices.
Only the invocation helper was timed. Fixtures and assertions were identical for both variants.
Each variant had one warm-up and three counted runs, back to back.

| Calls | Child-process samples (s) | Runspace samples (s) | Child median | Runspace median | Verdict |
|---|---|---|---|---|---|
| WatchTask entry points | 10.255, 9.904, 9.878 | 1.759, 1.790, 1.778 | 9.904 | 1.778 | kept; saving exceeds 1 s |
| Runner pre-suite refusals | 5.266, 5.300, 5.425 | 0.959, 0.933, 0.924 | 5.300 | 0.933 | kept; saving exceeds 1 s |

The runner comparison includes the retained bad-environment-value entry point and the C-B cases.
Its first child warm-up was discarded: the scratch wrapper returned zero for a binding error.
After fixing that wrapper, the complete runner comparison restarted before any samples counted.
The WatchTask child cases did not hit that wrapper defect.
No timing instrumentation is present in tracked code.

### Mutations

Each mutation changed one line of a script and was undone with `git checkout`.

- `WatchTask`: the no-files path in `scripts/watch-task.ps1` returns 0. Only "No files: exit code
  must be 1, got 0" failed. So a run in this process still passes its exit code to the case.
- `WatchTask`: the unfinished-tail branch of `Show-Tail` never runs. Both "No final newline"
  assertions failed.
- `WatchTask`: the UTF-8 switch before `git worktree list` is gone. Only "Accented worktree"
  failed, which now sits in the checkout-preference case.
- `WatchTask`: the follow loop asks for the task state only after a pass read new text. The
  reworked same-size case failed with "the watcher must still stop, but it was running after
  25s". The old version of the case passed under the same mutation.
- `WatchTask`: the state check that ends the follow loop never runs. The old and the new same-size
  case both failed. The whole Suite cannot run under this mutation, because the read-retry case
  starts a child with no timeout, and that child never ends. Both cases ran alone instead.
- `CiPowerShellSuiteRunner`: the runner uses 1 in place of the count from
  `Resolve-SuiteWorkerCount`. Eight cases failed, among them "An explicit -MaxParallel is named
  on the Workers line".
- `CiPowerShellSuiteRunner`: the runner passes `-MaxParallel ''` and no `-MaxParallelGiven`. Five
  cases failed, among them the Workers-line case and "A -MaxParallel that is not a whole number of
  at least one fails the run".
- `CiPowerShellSuiteRunner`: the runner passes `-EnvMaxParallel $null`. Two cases failed: "A bad
  AHKFLOW_SUITE_MAX_PARALLEL fails the run and names the variable" and "Only the adaptive default
  asks the machine about its hardware".
- `CiPowerShellSuiteRunner`: the runner leaves out `-InActions`. Two cases failed: "A run inside
  GitHub Actions uses every logical processor" and the hardware-probe case.
- `CiPowerShellSuiteRunner`: the runner's whole `Error` branch is gone, so a refused value carries
  on with a count of 0. Exactly two cases failed: the bad-variable case and the `-MaxParallel`
  value loop. Both runs still ended with exit code 1, from a later error. Only the missing message
  told them apart, so the cases must keep asserting the message.

Four small changes narrow a check, so each also ran on a scratch slice of the Suite that held only
the changed case:

- Row 36: when either Lane catch path returns no result, the merged case fails with "got 1". The
  runner still prints `FAILED:` for both Suites through its missing-result fallback, so the case
  counts the catch-path message once per Suite.
- Row 39: with de-duplication removed from `Select-SuiteEntry`, the in-process case fails with
  "Got: Alpha.Tests.ps1,Alpha.Tests.ps1".
- Row 40: with group markers printed outside GitHub Actions too, the Workers-line case fails.
- Row 41: with a timings save after each Suite, the watcher fails with "The timings file existed
  while a suite was still running", at the then-current 500 ms grace. Review restored 1500 ms for scheduling tolerance.

Two more mutations changed `Resolve-TransitionTarget` in `scripts/stage-transition.common.ps1`:

- `StageTransition`: four edges return `5-simplify`: 2-design success, 6-verify failure, 8-review
  success and 9-ship failure. The whole Suite cannot run under this mutation. The old Ship case
  reads a gh log that the mutated Ship never writes, and that `Get-Content` error stops the Suite
  before three of the four named cases run. So the four named cases ran alone, as a slice. Each
  one failed: "Design success must write 3-plan into the item", "Verify failure must target
  4-execute", "A Ship with no PLAN-PROGRESS.md must write 9-ship" and "A Ship failure must set
  6-verify".
- `StageTransition`: only 9-ship failure returns `5-simplify`. Under the first mutation, the
  9-ship failure case's own setup Ship is mutated too. Alone, exactly one assertion failed: "A
  Ship failure must set 6-verify".

After review, rows 62 and 67 also assert their exact refusal text. Two mutations of
`Invoke-RoundTransition` in `scripts/take-stage-transition.ps1` proved it, each on a slice. One
refused every round before the evidence check, and the other refused it after the pull request
check. Under each, only the new text assertion of its own case failed. The old exit-code and body
assertions passed under both.

The `AgentWorktreeGuard` mutations changed `scripts/agents/invoke-agent-worktree-guard.ps1` or
`.claude/hooks/pre-bash-guard.sh`. Each was undone by writing back the file's saved bytes.

- Row 22: the Claude run left "Allow paths emit no JSON on any adapter", and the Claude Bash
  Allow exit printed `{}` before `exit 0`, on the same line. Only "Unknown decision action fails
  closed, verified structurally on every adapter branch" failed. That case only looks for the
  text of the Allow line, and this mutation changed that text. A second mutation kept the line
  and printed `{}` on the line before it. The whole Suite passed, so row 22 was rejected.
- Row 28: the raw prefilter got the same leading boundary as `CANDIDATE_PATTERN`. With the old
  payload, which held a literal `&&`, the case passed. With `\u0026\u0026`, "Bash shim forwards a
  payload whose metacharacters are unicode-escaped" failed. Both ran on a slice of the Suite.
- Rows 102 to 104: one pattern at a time was set to `.`, which matches every input. With both
  candidate patterns changed, all three reworked cases failed. With `WORKTREE_SESSION_PATTERN`
  changed, only "Shim: a main-session redirect still exits in Bash" failed. With
  `WRITE_CANDIDATE_PATTERN` changed, only "Shim: a worktree-session read still exits in Bash"
  failed. These ran on a slice of the Suite.
- Rows 102 to 104, after review: two more mutations made the shim print at both of its early
  exits. With `{}` on stdout, the main-session redirect case and the worktree-session read case
  failed. With a line on stderr, the noncandidate case failed. Before the review fix, all three
  cases passed under both mutations.

### Earlier recovery evidence

The earlier Gate tables are superseded. Their complete results remain in commit a539e7db.
Those Gates passed, but shared the Lane pool with other worktrees.
They do not supply the current quiet-Gate baselines.

The first recovery controlled jq availability and restored the existing-progress Ship-failure case.
The latter starts without closure history and must preserve the existing progress prefix.
Focused mutations caught a wrong Copilot adapter, read forwarding, and removal of the existing-progress guard.
Production files were restored byte-for-byte after each probe.

### Final S-A verdict after recovery

At 4b9244eb, the current loop ran alone against the same loop with the skip disabled.
Both versions retained the new existing-progress assertions. Each had one warm-up and three counted runs.
A scratch Stopwatch covered the loop; no tracked source contained timing instrumentation.

| Variant | Warm-up | Counted runs (s) | Median (s) |
|---|---|---|---|
| All legal edges | 23.819 | 24.307, 23.813, 23.423 | 23.813 |
| Three skipped edges | 19.956 | 19.414, 22.814, 24.483 | 22.814 |

Saving: 0.999 s. D2 requires at least 1 s, so row 53 is rejected.
The after set drifted upward; it is not evidence for rounding the saving up or keeping the change.
The skip table and skip condition are removed. Every legal edge runs again.
Existing-progress success and preservation assertions remain.
Earlier S-A and isolated Suite timings are historical measurements of earlier revisions.

### Current review recovery

Final isolated medians are recorded above.

The full Gate ran at `2b527da5` with `AHKFLOW_GATE_REUSE=off`. All five steps passed: all 73
Suites, and 94.8% line and 83.2% branch coverage. Another worktree shared the Lane pool during
its PowerShell step, so its Suite durations are not used. The PowerShell step then ran again on
its own, at the same revision and with reuse off. The first retry also shared the pool and was
discarded. The second retry shared nothing, and all 73 Suites passed.

`baselineSeconds` in `tests/powershell-suites.json` now holds that quiet run's durations:

| Suite | Before 195 | After 195 |
|---|---|---|
| `AgentWorktreeGuard.Tests.ps1` | 86.7 | 89.7 |
| `CiPowerShellSuiteRunner.Tests.ps1` | 150.6 | 130.4 |
| `StageTransition.Tests.ps1` | 136.6 | 127.6 |
| `WatchTask.Tests.ps1` | 70.2 | 49.0 |

A Gate duration is one run among six parallel workers, so it is higher than a median taken alone.
The logs are saved locally in `.superpowers/review4-gate.log` and
`.superpowers/review4-quiet-powershell-2.log`.
The production worker-count contract is unchanged. Row 41 is now rejected: the 1500 ms watcher grace is restored.

Fresh recovery proofs:

- Output-discard and caller-variable-inheritance mutations fail the durable runspace regression case.
- Redirecting the fixture back to the real summary fails the environment-isolation case.
- Omitting the second exclusive or parallel entry produces only three acquisition errors; the case requires four.
- Saving immediately after the first completed Suite fails the watcher's runtime ordering assertion at 1500 ms.
- An injected NoFollow throw records failures in both cases; execution reaches the end of the slice.
- The validation error ID is stable under en-US, nl-NL, and de-DE.
- Bypassing either parsed shim condition fails the corrected cases.
- Making jq's empty extraction succeed fails the Auto-forwarding case.

The new common helper loads in Windows PowerShell 5.1. All four final Suites passed their timing runs.
The worker-count API and production scripts are unchanged by this recovery.

## Backlog 201

Backlog 201 applies or rejects the 22 deferred rows of the six git-fixture Suites. The plan is
`docs/superpowers/plans/2026-10-29-apply-the-deferred-git-fixture-test-speed-ups-plan-201.md`.
Each time below is a median of three counted runs after one warm-up run, with the Suite run
alone through `scripts/run-powershell-suites.ps1 -Suite <file>`. No timed run shared the Lane
pool. A D2 time comes from a temporary stopwatch that was never committed.

### Suite time, run alone

| Suite | Before (s) | After (s) |
|---|---|---|
| `WorktreeMergedCleanup.Tests.ps1` | 34.6 | 25.3 |
| `WorktreeMergedCleanupSweep.Tests.ps1` | 31.1 | 25.6 |
| `WorktreeMergedCleanupEligibility.Tests.ps1` | 34.4 | 30.7 |
| `WorktreeSweepRemoteBase.Tests.ps1` | 34.6 | 27.2 |
| `BacklogStaleOpen.Tests.ps1` | 23.8 | 17.1 |
| `MeasureTestModes.Tests.ps1` | 48.5 | 47.7 |

### Changes timed on their own

- **T-A**, rows 119 and 122: one seed repository per Suite run, copied for every
  `New-TempGitRepo` and `New-WorktreeToolingRepo` call. Commit `9fc18691`. The stopwatch spans
  both builders and the final seed check and removal.

  | Suite | T-A before (s) | T-A after (s) |
  |---|---|---|
  | `WorktreeMergedCleanup.Tests.ps1` | 6.49 | 1.29 |
  | `WorktreeMergedCleanupSweep.Tests.ps1` | 4.49 | 2.24 |
  | `WorktreeMergedCleanupEligibility.Tests.ps1` | 5.78 | 3.29 |
  | Sum | 16.76 | 6.82 |

  Kept: the sum fell by 9.94 s. The Suite medians in the same runs were 25.3 s, 31.9 s and
  37.4 s. Only `WorktreeMergedCleanup` fell as a whole Suite. The other two did not: their counted
  runs spread over 28.5 to 32.0 s and 34.3 to 38.6 s, wider than the 2 to 3 s that T-A saves there.

- **M-A**, row 120, and **M-B**, row 121: one shared repo for the eleven reset-rule sections, and
  for the four positive own-work sections. Both were bounded first (plan P5), from the T-A after
  runs. The `M-A parts` stopwatch timed the eleven `New-TempGitRepo` calls and their
  `Remove-TempTree` calls: median 0.528 s. The `M-B parts` stopwatch timed the four: median
  0.217 s. A shared repo still pays one build and one removal, so the bound is 10/11 and 3/4 of
  those medians: 0.48 s and 0.16 s. Both are below 1 s, so both rows are rejected and neither
  change was built. A bound stands in for the two medians on these rows.
  `WorktreeMergedCleanup.Tests.ps1` did not change after T-A, so its after median is the T-A
  after median, 25.3 s.

- **S-A**, rows 123 and 124: a fixed committer date in the future, `2030-01-01T00:00:00+00:00`,
  around the branch creation in place of two `Start-Sleep -Seconds 2`. Commit `63e3d388`. The
  stopwatch spans both cases. Before 5.89 s, from the T-A after runs; after 1.78 s. Kept: it fell
  by 4.1 s. The Suite median in the same runs was 25.6 s. At Verify, the final review found that
  the literal date stops being in the future on 2030-01-01. Recovery task R2 replaced it with a date
  one day after the current time, computed when the Suite starts. With one day back instead, the
  first case fails with "The base position must be where main stood before the branch was created,
  not after."

- Rows 94 to 98, 106 and 107 in `WorktreeMergedCleanupEligibility.Tests.ps1` are small or REWORK
  rows, so D2 did not time them one by one (plan P4). Row 94 drops a child run. Rows 95 to 98
  move a check into a fixture of the same shape. Rows 106 and 107 share one reworked fixture. The
  Suite median after all seven, and after T-A, is 30.7 s.

- **R-A**, row 125: one seed per `-WithScripts` value in `WorktreeSweepRemoteBase.Tests.ps1`,
  copied for every `New-RemoteFixture` call. Commit `5ee392cb`. The stopwatch spans the builder
  and the final seed check and removal. Before 15.62 s, after 10.98 s. Kept: it fell by 4.6 s.
  The Suite median went from 34.6 s to 29.1 s in the same runs.
- **R-B**, rows 126 to 130: four cases move into kept fixtures of the same shape, and their four
  fixtures go. Commit `6c1b99e2`. Bounded first (plan P5), from the R-A after runs: the
  `R-B parts` stopwatch timed the four fixture builds and removals at 2.38 s, which is 1 s or
  more, so the change was built. R-B touches 8 of the 13 fixtures, so D2 timed the whole Suite:
  29.1 s before, 27.2 s after. Kept: it fell by 1.9 s.
- **B-A**, row 118: `Add-FixtureFiller` in `BacklogStaleOpen.Tests.ps1` writes all its filler
  commits through one `git fast-import --done` stream on `main`, in place of an add and a commit
  per commit. Commit `0b77939e`. The stopwatch spans the helper. Before 7.66 s, after 1.47 s.
  Kept: it fell by 6.2 s. The Suite median went from 23.8 s to 17.1 s in the same runs.
- **Rows 134 and 135**, `MeasureTestModes.Tests.ps1`: two merges, each under 1 s, so neither
  was timed on its own. Commit `d9741b0c` moves the lock assertions into "Soak mode prepares one
  container for the whole soak and leaves it running". Commit `0e5c6cba` removes "A failing soak
  run is counted and named, and the soak still finishes". "A soak run that fails with a
  half-written TRX is counted, not thrown" makes the same four assertions.

### Mutations

- T-A seed check: a stray file written into the plain seed just before the final
  `Remove-TempGitRepoSeeds` call. `WorktreeMergedCleanup` failed with "A case wrote into the
  shared seed repository '...\wtclean-seed-42c32906\repo'." No `wtclean-seed-*` folder was left.
- T-A trap: the Suite's first `Assert-Equal` made to fail. The run failed with "No config value
  must read as unset. (expected 'MUTATED', got 'unset')". The count of `wtclean-seed-*` folders
  in the temp folder was 0 before the run and 0 after it.
- S-A, row 123: the date set to `2000-01-01T00:00:00+00:00` in that case's block alone. The case
  failed with "The base position must be where main stood before the branch was created, not
  after."
- S-A, row 124: the same past date in that case's block alone. The case failed with "Sanity
  check: signal 5 must have a base position to judge against, or this test proves nothing."
- Row 94, hint branch always true (`} elseif ($true) {` in
  `scripts/cleanup-merged-worktrees.ps1`): `WorktreeMergedCleanupEligibility` failed with "Expected
  non-interactive report-only output on stderr."
- Row 94, the resolver shows the hint for a config-false hook (`ShowHint = $IsHook`):
  `WorktreeMergedCleanup` failed on the resolver row with "ShowHint mismatch for [C=False H=True
  Cfg=false Env=none I=False]. (expected 'False', got 'True')".
- Rows 106 and 107, the branch compare never matches (`$false -and` in front of it): the first
  call failed its log check. The log held "repo  Kept: no merge of this branch reached the base."
- Rows 106 and 107, the short-name resolution never runs (`$false -and` in front of it): the
  first call passed, and the fully-qualified call failed its log check with the same line.
- R-A seed check: a stray file written into the `'False'` seed's `repo` just before the final
  `Remove-RemoteFixtureSeeds` call. `WorktreeSweepRemoteBase` failed with "A case wrote into the
  shared seed repository '...\wtremote-seed-0ea124a6\repo'." No `wtremote-seed-*` folder was left.
  The file then parsed in Windows PowerShell 5.1 with 0 errors, after R-A and again after R-B.
- R-B, row 130: in `scripts/remove-worktree-local-dev.ps1`, the merge-gate base message written
  only when the reason is not `remote-stale`, and the "could not be refreshed, so it may be behind
  the remote" line deleted. The hook case failed with "The hook must say why it refused to
  decide." The diagnostics log it read held only the hook's own lines.
- B-A, one commit fewer: the loop bound changed from `-le $Count` to `-lt $Count`.
  `BacklogStaleOpen` failed with "Backlog stale-open tests failed with 3 problem(s)."
- B-A, write nothing: the early return taken for every call. `BacklogStaleOpen` failed with
  "Backlog stale-open tests failed with 5 problem(s)."
- Row 134: `Exit-AhkFlowTestRunLock -Handle $lock; $lock = $null` added right after the soak
  container's connection string is set, in `scripts/measure-test-modes.ps1`. The merged case
  failed with "Soak mode calls dotnet test directly, so it holds the lock throughout."
- Row 135, `break` after `$failed += $run`: the half-written-TRX case failed with "The soak must
  finish all 3 runs after run 2 dies mid-write."
- Row 135, the exit-code check changed to `if ($false) {`: the half-written-TRX case failed.

### Linux runs

- `WorktreeMergedCleanup.Tests.ps1` at `9fc1869108df0a6d79ea191fa24363ad0c0cb5b8`. Log
  `.superpowers/201-linux/linux-9fc18691-20261029-181729.log`. Image
  `mcr.microsoft.com/dotnet/sdk@sha256:2fa828c68761b1b8c23d7662dc134421b9d3b59fe1425fdbc80804e390cdb24d`,
  kernel `Linux 6.18.54.1-microsoft-standard-WSL2`, PowerShell 7.6.6, git 2.43.0. The runner
  printed "Platform: linux". The Suite passed, and `LINUX_EXIT=0`.
- `BacklogStaleOpen.Tests.ps1` at `0b77939e19b45dfabe21402e5c96170f8713a398`. Log
  `.superpowers/201-linux/linux-0b77939e-20261029-190009.log`. Image
  `mcr.microsoft.com/dotnet/sdk@sha256:2fa828c68761b1b8c23d7662dc134421b9d3b59fe1425fdbc80804e390cdb24d`,
  kernel `Linux 6.18.54.1-microsoft-standard-WSL2`, PowerShell 7.6.6, git 2.43.0. The runner
  printed "Platform: linux". The Suite passed, and `LINUX_EXIT=0`.
- Before list for Task 8: `MeasureTestModes.Tests.ps1` at
  `316389e758dc766f06c1c2cfc99dfd06befb3779`, before any change of Task 7. Log
  `.superpowers/201-linux/linux-316389e7-20261029-190558.log`; the case list is in
  `.superpowers/201-linux/before-cases.txt`. Same image, kernel, PowerShell and git as above. The
  runner printed "Platform: linux". 34 cases passed. `A slow head is discarded and the median is
  the flat tail` failed with the known error, "Get-AhkFlowRelativeSpread needs a median above
  zero." A second case, `The discarded runs are printed, with how many there were`, failed with
  the same error. Its cause is the one in issue #468: on Linux the stub's runs round to 0.00 s, so
  the median is 0. No file under `scripts/`, and not this Suite, differs from `main`, so the cause
  lies outside this item. It stays in the before list as a `FAIL` line, as a baseline exception.
- The three Linux-capable Suites at the Gate revision,
  `c68c321be6e9876fa302ff1730fa1162b1689895`. Log
  `.superpowers/201-linux/linux-c68c321b-20261029-205611.log`. Same image, kernel, PowerShell and
  git as above. The runner printed "Platform: linux". `BacklogStaleOpen` passed in 5.3 s, and
  `WorktreeMergedCleanup` passed in 6.3 s. `MeasureTestModes` failed only on the known case, with
  the known error, so `LINUX_EXIT=1`. Compared with the before list, the case list shows three
  lines:
  - `<=` `PASS Soak mode holds the lock for every repetition`, removed by row 134.
  - `<=` `PASS A failing soak run is counted and named, and the soak still finishes`, removed by
    row 135.
  - `The discarded runs are printed, with how many there were` went from `FAIL` to `PASS`. This is
    the issue #468 case, whose result depends on timing. The baseline exception of Task 7 covers
    it, so it is not a failure of this item.

### Gate at Verify

The Gate passed at `c68c321be6e9876fa302ff1730fa1162b1689895`, with `AHKFLOW_GATE_REUSE=off`.
It printed "Gate evidence: off (AHKFLOW_GATE_REUSE=off)" and no `REUSED` line, with
`Workers: 6`. All 73 Suites passed, and so did build, format, Coverage and `git diff --check`.

Two earlier Gate runs failed on `CitationFreshness`, and each took the failure edge back to
Execute:

- At `3d113d68`: R-B moved lines that `backlog/done/137` cites. Recovery task R1 re-pointed them.
  The final review's date finding went into the same round as R2.
- At `db2d938c`: the first failure record quoted those old citations word for word. Recovery task
  R3 marked the two quoted lines with `citation-check:ignore`.

The seconds of each changed Suite at `c68c321b`:

| Suite | Seconds |
|---|---|
| `BacklogStaleOpen.Tests.ps1` | 27.8 |
| `MeasureTestModes.Tests.ps1` | 64.5 |
| `WorktreeMergedCleanup.Tests.ps1` | 44.6 |
| `WorktreeMergedCleanupEligibility.Tests.ps1` | 49.9 |
| `WorktreeMergedCleanupSweep.Tests.ps1` | 41.8 |
| `WorktreeSweepRemoteBase.Tests.ps1` | 42.6 |

### Baselines refreshed

`baselineSeconds` in `tests/powershell-suites.json`, from the Gate above. Commit `12e8422f`.

| Suite | Old | New |
|---|---|---|
| `BacklogStaleOpen.Tests.ps1` | 41.0 | 27.8 |
| `MeasureTestModes.Tests.ps1` | 68.9 | 64.5 |
| `WorktreeMergedCleanup.Tests.ps1` | 55.9 | 44.6 |
| `WorktreeMergedCleanupEligibility.Tests.ps1` | 65.0 | 49.9 |
| `WorktreeMergedCleanupSweep.Tests.ps1` | 52.0 | 41.8 |
| `WorktreeSweepRemoteBase.Tests.ps1` | 55.6 | 42.6 |

## .NET test audit (backlog 194)

Backlog 194 audits the E2E tests. The plan is
`docs/superpowers/plans/2026-11-01-net-test-audit-plan-194.md`.

### Gate before

The command was `pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Code`, on
2026-11-05, on a quiet machine. No run printed "Sharing the test Lane pool with:".

- Revision: `059441548002c174eff3120ff1b26335b9c39082`.
- Session folder: `TestResults\measure-test-modes\Gate\session-20261105-065912`.
- Preparation run: 310.72 s (build 27.92, format 42.60, powershell 239.98, coverage 0.19,
  diff-check 0.02).
- Warm-up, discarded: 456.83 s (build 6.18, format 48.13, powershell 185.42, coverage 217.09,
  diff-check 0.02).

| Run | Gate | Build | Format | PowerShell | Coverage | Diff check |
|---|---|---|---|---|---|---|
| 1 | 415.93 s | 5.59 s | 38.33 s | 189.62 s | 182.36 s | 0.02 s |
| 2 | 415.51 s | 5.30 s | 41.42 s | 188.58 s | 180.19 s | 0.02 s |
| 3 | 413.77 s | 5.54 s | 40.07 s | 188.44 s | 179.70 s | 0.02 s |
| Median | 415.51 s | 5.54 s | 40.07 s | 188.58 s | 180.19 s | 0.02 s |

The spread of the three Gate runs is 0.5 % of the median. The .NET test time, the median of the
coverage step, is 180.19 s.

### Ranking

The before session ran `pwsh .\scripts\measure-test-modes.ps1 -Mode E2E` with its defaults, on
2026-11-05. It ran six warm-up runs until the build was ten minutes old, then five counted runs.
Every counted run passed all 108 tests.

- Session folder: `TestResults\measure-test-modes\E2E\session-20261105-073432`.
- Revision B: `d98dea6ffb17ccf15590b5c523df97d2d0ad8d93`.
- Counted runs: 104.18 / 106.49 / 102.97 / 102.57 / 102.74 s, median 102.97 s.
- Slice wall median, from the first test start to the last test end: 97.5 s.

Collection busy time is the sum of the test durations of one Collection in one run. Each figure is
the median of the five runs.

| Collection | Busy median | Span median |
|---|---|---|
| E2E-A | 76.6 s | 77.5 s |
| E2E-B | 90.4 s | 91.4 s |
| E2E-C | 75.2 s | 76.2 s |
| E2E-D | 71.0 s | 72.0 s |
| E2E-Exclusive | 2.6 s | 2.6 s |

The exclusive collection took 2.6 s, not the 15.5 s that the triage measured.

The 15 slowest tests:

| # | Test | Median |
|---:|---|---:|
| 1 | `ShortcutWarningFlowTests.IgnoringTheWindowsUse_SilencesTheWarning_AndRestoringBringsItBack` | 12.46 s |
| 2 | `VersionHistoryFlowTests.HotstringHistoryRecycleRestoreAndPurge_DrivesBrowserFlow` | 11.92 s |
| 3 | `BootFailureFlowTests.SlowBoot_WithUnrelatedUncaughtError_StillRendersApp` | 10.31 s |
| 4 | `RawHotstringFlowTests.CreateRawViaDialog_WarningAlertMonospaceParsedSummaryMobileBadgeAndByteMatch` | 8.61 s |
| 5 | `RawHotstringFlowTests.CreateRawContinuationSection_SavesAndDownloadsSectionByteIdentical` | 8.27 s |
| 6 | `VersionHistoryFlowTests.HotkeyHistoryAndRecycleRestore_PreservesModifiersAndAction` | 7.92 s |
| 7 | `ShortcutWarningFlowTests.AnOwnerRecord_WarnsOnItsOwnCombination` | 7.78 s |
| 8 | `ShortcutWarningFlowTests.AHotkeyOnAKeyTheProfileHeaderUses_IsWarnedAbout` | 6.33 s |
| 9 | `ShortcutWarningFlowTests.WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns` | 6.19 s |
| 10 | `ShortcutWarningFlowTests.AHotkeyOnAKeyTheHeaderSpellsDifferently_IsWarnedAbout` | 5.65 s |
| 11 | `HotkeysCrudFlowTests.RawBodySaveError_ShowsInlineOnTheBodyField` | 5.55 s |
| 12 | `WindowSnapFlowTests.CreateSnapLeftHotkey_PreviewKeepsBlockBodyLines_ThenGridShowsWindowAction` | 5.35 s |
| 13 | `ShortcutWarningFlowTests.RemappingCapsLockToCtrl_WarnsAboutTheDestination` | 5.07 s |
| 14 | `WindowSnapFlowTests.SendKeysWinPlusArrow_ShowsAdvisoryUntilWinCleared_AndStillSaves` | 5.07 s |
| 15 | `HotkeysCrudFlowTests.RawBodyInjectingAnotherHotkey_BlocksPreviewGeneration` | 5.07 s |

Every class of the 15 slowest tests is already in one of the five Candidate groups of the spec
(D12), so no class moves between groups. The tablet overflow tests bring `HotkeysMobileFlowTests`
and `KnownShortcutsMobileFlowTests` into the hotstring editing group.

These classes are not audited. None holds a triage candidate or one of the 15 slowest tests:

- `ChangelogFlowTests`: 1.84 s.
- `DashboardFirstViewFlowTests`: 1.57 s.
- `DownloadsSaveFailureFlowTests`: 4.12 s.
- `PublishFreshnessTests`: 0.01 s.
- `FirstPageLoadAdoptionTests`: 0.05 s.

### Run 1

This session had no workflow runtime. So a gitignored driver ran
`.claude/workflows/test-audit.js` with stub functions. The driver wrote the script's own prompts
and applied its own claim filter. Agents ran each prompt: five auditors in parallel, then five
refuters one at a time, at medium effort.

- Run: 2026-11-05, on revision B, `d98dea6f`, with the five Candidate groups of the ranking.
- Minutes: about 2.5 for the audit phase, and 60 for the refute phase.
- Subagent tokens: 549,605 for the auditors and 556,789 for the refuters, 1,106,394 in all.
- Verdicts: 7 REMOVE, 18 MERGE, 11 SPEED UP, 1 REWORK.
- Refuters: 25 claims. The audited test failed on the planted bug in all 25. 12 claims are upheld,
  because another existing test failed on the same bug. 13 are refuted, because no other existing
  test failed. In 12 of those 13, the receiving test of a merge did not hold the moved assertions
  yet. Every refuter left the tree clean, checked with `git status --porcelain` and a diff
  against B.

The approval table had three sections. Section A holds the upheld claims, and section B the
SPEED UP changes. Section C holds the refuted merges and the REWORK.

- Approved: rows 1 to 12 (section A) and rows 13 to 23 (section B).
- Approved on a condition: rows 26 to 29 of section C. Each merged test is written first, and must
  then fail on the refuter's planted bug.
- Rejected: rows 24, 25 and 30 to 37. They are in `docs/development/test-audit-deferred.md`, under
  `## Backlog 194, E2E`.

| Row | Test | Change | Estimate |
|---:|---|---|---:|
| 1 | `ShortcutWarningFlowTests.IgnoringTheWindowsUse_SilencesTheWarning_AndRestoringBringsItBack` | REMOVE the restore half | 5.5 s |
| 2 | `ShortcutWarningFlowTests.AHotkeyOnAKeyTheProfileHeaderUses_IsWarnedAbout` | MERGE into `WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns` | 6.0 s |
| 3 | `ShortcutWarningFlowTests.ClearingTheModifier_RemovesTheWarning` | REMOVE | 4.07 s |
| 4 | `ShortcutWarningFlowTests.RemappingCapsLockToCtrl_WarnsAboutTheDestination` | REMOVE | 5.07 s |
| 5 | `ShortcutWarningFlowTests.AHotkeyOnAKnownShortcut_IsMarkedOnTheList` | MERGE into `WinE_ShowsTheWarningAndStillSaves` | 3.9 s |
| 6 | `LocalAuthModeFlowTests.LocalInstallMode_SignsInSyntheticUserAndAllowsCrud` | REMOVE | 3.23 s |
| 7 | `FirstPageLoadDiagnosticsTests.HealthyBoot_Open_ReturnsAPageShowingTheApp` | REMOVE | 2.61 s |
| 8 | `RawHotstringFlowTests.CreateRawContinuationSection_SavesAndDownloadsSectionByteIdentical` | MERGE into `CreateRawViaDialog_WarningAlertMonospaceParsedSummaryMobileBadgeAndByteMatch` | 6.2 s |
| 9 | `HotstringsMobileFlowTests.AddFab_OnPhoneViewport_OpensHotstringDialog` | MERGE into `MacroHotstringFlowTests.CreateMacroViaDialog_CaretInsertion_PreviewAndSave` | 2.8 s |
| 10 | `HotstringImportPasteFlowTests.PasteAboveTheServerLimit_KeepsTheTextAndShowsTooLargeMessage` | MERGE into `PasteAtTheServerLimit_KeepsTheWholeScriptAndPreviewsIt` | 2.0 s |
| 11 | `ProfileScriptDownloadFlowTests.LongName_SingleDownloadAndZip_UseOneStem` | REMOVE | 4.37 s |
| 12 | `ClipboardDeliveryFlowTests.AutoLongText_DownloadedScriptContainsOneHelperAndPasteCall` | REMOVE | 4.87 s |
| 13 | `ShortcutWarningFlowTests.AnOwnerRecord_WarnsOnItsOwnCombination` | SPEED UP: seed the owner record | 4.0 s |
| 14 | `HotkeysCrudFlowTests.RawBodySaveError_ShowsInlineOnTheBodyField` | SPEED UP: wait 500 ms, not 1500 ms | 1.0 s |
| 15 | `BootFailureFlowTests.SlowBoot_WithUnrelatedUncaughtError_StillRendersApp` | SPEED UP: the settable boot grace period | 6.5 s |
| 16 | `HostStartGateTests` two cases, `StackIsolationTests` | SPEED UP: out of the exclusive collection | 0.66 s |
| 17 | `RawHotstringFlowTests.CreateRawViaDialog_WarningAlertMonospaceParsedSummaryMobileBadgeAndByteMatch` | SPEED UP: seed the profile | 2.0 s |
| 18 | `VersionHistoryFlowTests.HotstringHistoryRecycleRestoreAndPurge_DrivesBrowserFlow` | SPEED UP: create and edit through the API | 2.5 s |
| 19 | `VersionHistoryFlowTests.HotkeyHistoryAndRecycleRestore_PreservesModifiersAndAction` | SPEED UP: the first edit through the API | 1.0 s |
| 20 | `KeyboardAccessFlowTests.RowButtons_NameTheirHotstring` | Move into `InlineEditFields_NameWhatTheyHold` | 2.5 s |
| 21 | `KeyboardAccessFlowTests.AppBarButtons_NameWhatPressingThemDoes` | Move into `SkipLink_FirstTabStop_MovesFocusIntoThePage` | 2.6 s |
| 22 | `ProductAndPageNamesFlowTests.HomePage_SpellsTheProductOneWay` | Move into `HealthPage_UsesOneName` | 1.9 s |
| 23 | `ProductAndPageNamesFlowTests.StaticFiles_SpellTheProductOneWay` | SPEED UP: fetch with `HttpClient` | 2.0 s |
| 26 | `HotkeysCrudFlowTests.CreateRunHotkey_ShowsPreviewThenAppearsInGridWithActionChip` | MERGE into `CreateHotkeyLimitedToOneProgram_PreviewWrapsSnippetInHotIf`, with proof | 4.1 s |
| 27 | `HotkeysCrudFlowTests.RawBodyPreviewError_ShowsInlineOnTheBodyField` | MERGE into `RawBodyInjectingAnotherHotkey_BlocksPreviewGeneration`, with proof | 3.6 s |
| 28 | `HotkeysCrudFlowTests.SelectAll_OnDesktopViewport_SelectsEveryRowOnThePage` | MERGE into `BulkDelete_OnDesktopViewport_SelectsRowsWithTheirCheckboxes`, with proof | 2.4 s |
| 29 | `HotstringsCrudFlowTests.SelectAll_OnDesktopViewport_SelectsEveryRowOnThePage` | MERGE into `BulkDelete_OnDesktopViewport_SelectsRowsWithTheirCheckboxes`, with proof | 2.3 s |

### After session

- Session: `E2E\session-20261105-114155`, at commit `677ee83a`.
- Runs: 76.20 / 73.15 / 76.50 / 76.07 / 74.72 s. Median 76.07 s, before 102.97 s. Spread 4.4 %.
- Every counted run passed 90 of 90 tests. The before session ran 108.
- Slice wall median 70.6 s, before 97.5 s.
- Busy time per Collection: A 48.4, B 64.5, C 63.8, D 54.8, HostLifecycle 3.7, Exclusive 1.5 s.

### Changes

Each time is the median over the five counted runs, summed over the row's tests. A row's tests include the tests it removed. Row 16 reads the span of `E2E-Exclusive`, because its saving is wall time only. Rows 8 and 17 change the same test, so they are measured as one row. Every row saved at least 0.5 s, so every row is kept and none went to the deferred list.

| Row | Commit | Tests | Before | After | Saved | Verdict |
|---|---|---|---|---|---|---|
| 1 | `ce7bcc5d` | `ShortcutWarningFlowTests.IgnoringTheWindowsUse_SilencesTheWarning` | 12.46 s | 6.38 s | 6.08 s | kept |
| 2 | `e92ffb6a` | `ShortcutWarningFlowTests.WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns` | 12.44 s | 6.28 s | 6.16 s | kept |
| 3 | `fcecd810` | `ShortcutWarningFlowTests.ClearingTheModifier_RemovesTheWarning` | 4.07 s | 0.00 s | 4.07 s | kept |
| 4 | `3b436198` | `ShortcutWarningFlowTests.RemappingCapsLockToCtrl_WarnsAboutTheDestination` | 5.07 s | 0.00 s | 5.07 s | kept |
| 5 | `f5e9f9ab` | `ShortcutWarningFlowTests.WinE_ShowsTheWarningAndStillSaves` | 8.37 s | 4.22 s | 4.15 s | kept |
| 6 | `ef98a709` | `LocalAuthModeFlowTests` | 3.23 s | 0.00 s | 3.23 s | kept |
| 7 | `b37d9eb6` | `FirstPageLoadDiagnosticsTests.HealthyBoot_Open_ReturnsAPageShowingTheApp` | 2.61 s | 0.00 s | 2.61 s | kept |
| 8 + 17 | `0d6a45e7` | `RawHotstringFlowTests.CreateRawViaDialog_WarningAlertMonospaceParsedSummaryMobileBadgeAndByteMatch` | 16.80 s | 13.34 s | 3.46 s | kept |
| 9 | `59c1a974` | `MacroHotstringFlowTests.CreateMacroViaDialog_CaretInsertion_PreviewAndSave` | 6.66 s | 3.85 s | 2.81 s | kept |
| 10 | `be1aecf0` | `HotstringImportPasteFlowTests.PasteAtTheServerLimit_...` | 7.05 s | 4.44 s | 2.61 s | kept |
| 11 | `7f53c012` | `ProfileScriptDownloadFlowTests.LongName_SingleDownloadAndZip_UseOneStem` | 4.37 s | 0.00 s | 4.37 s | kept |
| 12 | `7191c850` | `ClipboardDeliveryFlowTests` | 4.87 s | 0.00 s | 4.87 s | kept |
| 13 | `aa3ad975` | `ShortcutWarningFlowTests.AnOwnerRecord_WarnsOnItsOwnCombination` | 7.78 s | 3.82 s | 3.96 s | kept |
| 14 | `c32e7a7a` | `HotkeysCrudFlowTests.RawBodySaveError_ShowsInlineOnTheBodyField` | 5.54 s | 4.39 s | 1.15 s | kept |
| 15 | `8ebc0724` | `BootFailureFlowTests`, `FirstPageLoadDiagnosticsTests` | 23.38 s | 17.23 s | 6.15 s | kept |
| 16 | `1ab3234f` | span of `E2E-Exclusive` | 2.35 s | 1.54 s | 0.81 s | kept |
| 18 | `a57f5e12` | `VersionHistoryFlowTests.HotstringHistoryRecycleRestoreAndPurge_DrivesBrowserFlow` | 11.91 s | 9.75 s | 2.16 s | kept |
| 19 | `108237ee` | `VersionHistoryFlowTests.HotkeyHistoryAndRecycleRestore_PreservesModifiersAndAction` | 7.92 s | 7.19 s | 0.72 s | kept |
| 20 | `0fbf99bc` | `KeyboardAccessFlowTests.InlineEditFields_NameWhatTheyHold` | 5.62 s | 3.15 s | 2.48 s | kept |
| 21 | `a47534ca` | `KeyboardAccessFlowTests.SkipLink_FirstTabStop_MovesFocusIntoThePage` | 5.35 s | 2.87 s | 2.47 s | kept |
| 22 | `b68c946a` | `ProductAndPageNamesFlowTests.HomeAndHealthPages_UseOneName` | 4.18 s | 2.29 s | 1.89 s | kept |
| 23 | `b6061ac5` | `ProductAndPageNamesFlowTests.StaticFiles_SpellTheProductOneWay` | 2.35 s | 0.14 s | 2.21 s | kept |
| 26 | `8cce31b3` | `HotkeysCrudFlowTests.CreateHotkeyLimitedToOneProgram_PreviewWrapsSnippetInHotIf` | 8.71 s | 4.99 s | 3.72 s | kept |
| 27 | `3889ba4c` | `HotkeysCrudFlowTests.RawBodyInjectingAnotherHotkey_BlocksPreviewGeneration` | 9.77 s | 5.81 s | 3.96 s | kept |
| 28 | `21c6f62e` | `HotkeysCrudFlowTests.BulkDelete_OnDesktopViewport_SelectsRowsWithTheirCheckboxes` | 5.64 s | 3.48 s | 2.16 s | kept |
| 29 | `255fbb3f` | `HotstringsCrudFlowTests.BulkDelete_OnDesktopViewport_SelectsRowsWithTheirCheckboxes` | 5.87 s | 3.13 s | 2.74 s | kept |

After the review, two merge targets were renamed for the coverage they took in. `WinE_ShowsTheWarningAndStillSaves` is now `WinE_ShowsTheWarningSaves_AndIsMarkedOnTheList`. `CreateHotkeyLimitedToOneProgram_PreviewWrapsSnippetInHotIf` is now `CreateRunHotkeyLimitedToOneProgram_PreviewWrapsInHotIf_AndGridShowsRunChip`. The times above use the old names.

The rows save 86.1 s of test time in total. The slice wall time fell by 26.9 s, because the four Collections run side by side.

### Rebalance

- Commit `ae1c1f76`. The classes were placed longest first, each into the Collection with the smallest sum so far, from the after-session class medians. 17 classes moved.
- Session: `E2E\session-20261105-120447`. Runs 70.32 / 70.07 / 69.52 / 70.37 / 71.99 s, median 70.32 s, spread 3.5 %. Every counted run passed 90 of 90 tests.

| Collection | Busy before | Busy after |
|---|---|---|
| E2E-A | 48.4 s | 57.4 s |
| E2E-B | 64.5 s | 59.1 s |
| E2E-C | 63.8 s | 57.4 s |
| E2E-D | 54.8 s | 58.9 s |

- The slowest Collection fell from 64.5 s (B) to 59.1 s (B), a drop of 5.4 s. The rule needs 0.5 s, so the rebalance is kept.
- Slice wall median: 70.6 s before, 65.1 s after.

### Gate after

The command was `pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Code`, on
2026-11-05, on a quiet machine and a clean tree. No run printed "Sharing the test Lane pool with:".

- Revision: `7e71d9f0f703b8440c6afceec95d91cbd55b0ff8`.
- Session folder: `TestResults\measure-test-modes\Gate\session-20261105-124934`.
- Preparation run: 272.91 s (build 23.23, format 39.20, powershell 210.31, coverage 0.13,
  diff-check 0.02).
- Warm-up, discarded: 406.76 s (build 5.67, format 38.24, powershell 193.75, coverage 169.07,
  diff-check 0.03).

| Run | Gate | Build | Format | PowerShell | Coverage | Diff check |
|---|---|---|---|---|---|---|
| 1 | 402.19 s | 6.05 s | 40.83 s | 193.08 s | 162.21 s | 0.02 s |
| 2 | 416.17 s | 5.88 s | 39.26 s | 211.49 s | 159.51 s | 0.02 s |
| 3 | 399.62 s | 5.44 s | 40.21 s | 198.96 s | 155.00 s | 0.02 s |
| Median | 402.19 s | 5.88 s | 40.21 s | 198.96 s | 159.51 s | 0.02 s |

The spread of the three Gate runs is 4.1 % of the median. The .NET test time, the median of the
coverage step, is 159.51 s.

### Result

| Measure | Before | After | Change |
|---|---|---|---|
| Gate median | 415.51 s | 402.19 s | -13.32 s |
| .NET test time (coverage step median) | 180.19 s | 159.51 s | -20.68 s |
| E2E session median | 102.97 s | 70.32 s | -32.65 s |

- The triage estimated an E2E saving of 30 to 46 s. The E2E session median fell by 32.65 s.
- The kept rows save 86.1 s of test time in total, summed over their tests. The four
  Collections run side by side, so the wall time falls by less than that sum.
- The Gate fell by less than the .NET test time. The PowerShell step was 10.38 s slower in its
  median than in the Gate before, and this audit did not change it.
- No target is judged (D11).

## .NET test audit, non-E2E (backlog 203)

Backlog 203 audits the tests of UI.Blazor, CLI, Infrastructure, API and Application. The plan is
`docs/superpowers/plans/2026-11-15-non-e2e-net-test-audit-plan-203.md`.

### Gate before

The first try failed on 2026-11-15, in `WorkflowPdfGenerator.Tests.ps1`. Edge 157 now returns
from its first process after about 50 ms and writes the PDF from a child process.
`scripts/update-workflow-pdf.ps1` checked for the PDF before the child wrote it. Pull request #485
fixed that, and only that.

The Gate before then ran on 2026-11-15, on a quiet machine, in a separate worktree. Its tree is
revision B (`bd683fc5`) plus #485 and nothing else. The branch's own HEAD already held the audit's
changes, so a run there would have measured the after state. The command was
`pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Code`. No run printed
"Sharing the test Lane pool with:".

- Revision: `0cb0ec553cb8904f41c82fec8b596907f487ff42`.
- Session folder: `TestResults\measure-test-modes\Gate\session-20261115-151822`, in the worktree
  `.claude\worktrees\gate-before-net-audit`.
- Preparation run: 363.27 s (build 20.91, format 46.42, powershell 295.72, coverage 0.17,
  diff-check 0.04).
- Warm-up, discarded: 554.00 s (build 7.06, format 46.00, powershell 266.73, coverage 234.17,
  diff-check 0.04).

| Run | Gate | Build | Format | PowerShell | Coverage | Diff check |
|---|---|---|---|---|---|---|
| 1 | 537.93 s | 7.29 s | 44.46 s | 276.57 s | 209.57 s | 0.04 s |
| 2 | 511.09 s | 7.17 s | 47.36 s | 272.01 s | 184.52 s | 0.03 s |
| 3 | 493.37 s | 7.16 s | 44.33 s | 261.67 s | 180.16 s | 0.04 s |
| Median | 511.09 s | 7.17 s | 44.46 s | 272.01 s | 184.52 s | 0.04 s |

The spread of the three Gate runs is 8.7 % of the median. The .NET test time, the median of the
coverage step, is 184.52 s.

The Gate after of 194 had a median of 402.19 s, and its .NET test time was 159.51 s. Between 194's
after revision `7e71d9f0` and revision B lie 61 commits to `src` and `tests`. #485 adds one more.
This audit's changes are not in the before tree, so the rise from 159.51 s to 184.52 s does not
come from them.

### Ranking

Both before sessions ran on 2026-11-15, on a quiet machine, with their defaults. No run printed
"Sharing the test Lane pool with:". Every warm-up run and every counted run passed.

- Revision B: `bd683fc534f2b42a4ec8df87418b7e8e81a08623`.
- Fast session: `TestResults\measure-test-modes\Fast\session-20261115-124639`. Four warm-up runs
  were discarded. Counted runs: 16.10 / 15.78 / 16.07 / 16.02 / 16.16 s, median 16.07 s, spread
  2.4 %.
- Integration session: `TestResults\measure-test-modes\Integration\session-20261115-124928`. Two
  warm-up runs were discarded. Counted runs: 43.62 / 45.55 / 53.26 / 46.03 / 45.67 s, median
  45.67 s. Run 3 was slow, so the spread is 21.1 %. The medians below are robust to one slow run.

Each figure is the median over the five counted runs. "Summed" is the sum of the test durations
of one Slice in one run. "Span" runs from the first test start to the last test end of that
Slice.

| Mode | Slice | Results | Summed | Span |
|---|---|---:|---:|---:|
| Fast | UI.Blazor | 1189 | 47.62 s | 8.76 s |
| Fast | CLI | 197 | 3.70 s | 2.21 s |
| Fast | Application | 1817 | 3.18 s | 0.46 s |
| Fast | Domain | 44 | 0.12 s | 0.05 s |
| Fast | TestUtilities | 14 | 0.12 s | 0.11 s |
| Integration | Infrastructure | 27 | 36.44 s | 11.40 s |
| Integration | API | 258 | 12.94 s | 12.94 s |
| Integration | Application | 399 | 21.91 s | 6.11 s |
| Integration | CLI | 31 | 6.91 s | 6.95 s |

The pickup run measured a UI.Blazor span of 14.5 s right after a build. Warm, it is 8.76 s. The
four large bUnit classes still set it: `HotstringsPageTests` 8.07 s, `HotkeyEditDialogTests`
7.93 s, `HotstringEditDialogTests` 7.75 s and `HotkeysPageTests` 7.17 s. The next class,
`KnownShortcutsPageTests`, takes 2.90 s.

The 15 slowest tests of each project and Mode are in the timings file that the auditors read,
`.superpowers\203\ranking.md`, which is gitignored. The slowest of each:

| Mode | Slice | Slowest test | Median |
|---|---|---|---:|
| Fast | UI.Blazor | `HotkeysPageTests.Page_BulkDeleteOfOneRow_ReadsAsSingular` | 1.27 s |
| Fast | CLI | `CliHttpClientBuilderExtensionsTests.AddCliApiResilience_WithNoDelayArgument_KeepsTheTwoSecondDefault` | 2.01 s |
| Fast | Application | `KnownShortcutCatalogTests.All_DoesPhrasesUsePlainEnglish` | 0.18 s |
| Integration | Infrastructure | `HotkeyTypedActionsMigrationTests.Migration_BackfillsTypedColumns_MatchingConverter` | 9.68 s |
| Integration | API | `TestAuthProviderToggleTests.WhoAmI_WithToggleOn_Returns200_WithSyntheticUser` | 1.35 s |
| Integration | Application | `UpdateHotkeyWithCategoriesTests.Handle_WhenReplacingProfiles_ReturnsDtoWithExactProfileIds` | 0.64 s |
| Integration | CLI | `HotstringCliIntegrationTests.List_ItemWithNoProfile_ShowsNoProfileInProfilesColumn` | 2.18 s |

The five Candidate groups (P1). Each holds the classes with a triage lead, a structural lead, or
one of the 15 slowest tests of its project:

- UI.Blazor, 9 classes: `HotstringsPageTests`, `HotkeyEditDialogTests`,
  `HotstringEditDialogTests`, `HotkeysPageTests`, `KnownShortcutsPageTests`, `KeyPickerTests`,
  `SettingsPageTests`, `DownloadsPageTests`, `WindowOpTests`.
- CLI, 14 classes: `CliHttpClientBuilderExtensionsTests`, `HotstringCliIntegrationTests`,
  `DownloadCliIntegrationTests`, `ListHotstringCommandTests`, `AhkDownloadCommandTests`,
  `MsalDeviceCodeTokenProviderTests`, `ZipDownloadCommandTests`, `LoginCommandTests`,
  `NewHotstringCommandTests`, `BearerTokenHandlerTests`, `LogoutCommandTests`,
  `LauncherPlanTests`, `HotstringJsonFormatterTests`, `DownloadDestinationTests`.
- Infrastructure, 9 classes: `HotkeyTypedActionsMigrationTests`,
  `BackfillEmptyProfileHeadersTests`, `MigrationTests`, `SchemaPolishBackfillTests`,
  `RawHotstringKindMigrationTests`, `HotstringDeliveryMigrationTests`, `AppDbContextTests`,
  `HotkeyPersistenceTests`, `HotstringPersistenceTests`.
- API, 10 classes: `TestAuthProviderToggleTests`, `CategoriesEndpointsTests`,
  `DevSeedEndpointTests`, `HotstringsEndpointsTests`, `HotstringHistoryEndpointsTests`,
  `AuthenticationTests`, `DashboardEndpointsTests`, `HotkeysEndpointsTests`,
  `DevSeederEndpointTests`, `HealthControllerTests`.
- Application, 27 classes: the classes of its two lists of 15, one per Mode. No lead saves 0.5 s
  or more.

### Run 2

Run 2 of the .NET mode audited the five Candidate groups on 2026-11-15, from 13:00 to 13:10 UTC,
on revision B. This session had no workflow runtime, so the gitignored driver
`.superpowers\203\run-audit.mjs` ran the text of `.claude/workflows/test-audit.js` (P4). Five
auditors ran side by side, then one refuter at medium effort. The subagents used 629,096 tokens:
520,478 for the auditors and 108,618 for the refuter.

- Verdicts: 1 REMOVE, 1 MERGE and 8 SPEED UP. The SPEED UP rows are the three structural leads:
  four for the class split, two for the shared CLI host, and one for the retry test.
- API and Application returned no change. Each of their leads saves less than 0.5 s.
- Refuter: one, for Infrastructure. It upheld both claims, and the audited test failed on each
  planted defect. It reported `worktreeClean: true`, and `git status` printed nothing.

The approval table has five rows. The class split and the shared CLI host are one row each,
because each is one change. All five rows were approved, and none was rejected.

| Row | Verdict | Kind | Tests | Refuter |
|---:|---|---|---|---|
| 1 | REMOVE | test-time | `AppDbContextTests.EnsureCreated_AppliesSchemaWithoutError` | Upheld. A bogus column type in `HotkeyConfiguration` failed it, `MigrationTests.Migrate_AppliesPendingMigrationsWithoutError` and all four `HotkeyPersistenceTests`. |
| 2 | MERGE | test-time | `MigrationTests.Migrate_IsIdempotent_RunsTwiceWithoutError` into `MigrationTests.Migrate_AppliesPendingMigrationsWithoutError` | Upheld. A history repository that records no migration failed the absorbed test, and the merged test on the same edit. |
| 3 | SPEED UP (P5a) | test-time | `CliHttpClientBuilderExtensionsTests.AddCliApiResilience_WithNoDelayArgument_KeepsTheTwoSecondDefault` | Not refuted: a SPEED UP keeps every assertion. |
| 4 | SPEED UP (P5b) | span | `HotstringCliIntegrationTests`, `DownloadCliIntegrationTests` | Not refuted. |
| 5 | SPEED UP (P5c) | span | `HotstringsPageTests`, `HotkeyEditDialogTests`, `HotstringEditDialogTests`, `HotkeysPageTests` | Not refuted. |

### Changes

The middle sessions ran on 2026-11-15, with their defaults, on revision `fbf90f71c9586a4f3d62022cb06b2df6a0711a30`. That tree
holds rows 1 to 3 and no span row. No run printed "Sharing the test Lane pool with:". Every
warm-up run and every counted run passed.

- Fast session: `TestResults\measure-test-modes\Fast\session-20261115-134428`. Counted runs:
  14.02 / 14.44 / 16.47 / 15.83 / 14.80 s, median 14.80 s.
- Integration session: `TestResults\measure-test-modes\Integration\session-20261115-135610`.
  Counted runs: 42.90 / 42.24 / 42.68 / 44.19 / 42.52 s, median 42.68 s.

Each row is timed by D9: the median, over the five counted runs, of the summed duration of its
tests. "Before" is read in the before session, and "middle" in the middle session.

| Row | Commit | Tests | Before | Middle | Saved | Result |
|---:|---|---|---:|---:|---:|---|
| 1 | `940c6a48` | `AppDbContextTests.EnsureCreated_AppliesSchemaWithoutError`, removed | 2.10 s | 0 s | 2.10 s | kept |
| 2 | `d8516796` | `MigrationTests.Migrate_IsIdempotent_RunsTwiceWithoutError` and `Migrate_AppliesPendingMigrationsWithoutError`, now `Migrate_AppliesPendingMigrations_ThenRunsAgainWithoutError` | 5.17 s | 2.64 s | 2.53 s | kept |
| 3 | `45c337c6` | `CliHttpClientBuilderExtensionsTests.AddCliApiResilience_WithNoDelayArgument_KeepsTheTwoSecondDefault` | 2.01 s | 0.00 s | 2.01 s | kept |

The kept test-time rows save 6.64 s of summed test time. Every row saves 0.5 s or more, so no row
was reverted. No revert touched UI.Blazor or the CLI integration tests. So the middle Fast
session is the span baseline of row 5, and the middle Integration session is the span baseline of
row 4.

### Span rows

A span row is timed by D9: the median, over the five counted runs, of the time from the first test
start to the last test end of its Slice. "Baseline" is read in the middle session of its Mode, and
"after" in the after session.

- Fast after session: `TestResults\measure-test-modes\Fast\session-20261115-142145`, median
  14.68 s. Its tree held the split of row 5.
- Integration after session: `TestResults\measure-test-modes\Integration\session-20261115-143354`,
  median 41.65 s. Its tree held row 4. The session `session-20261115-143317` was stopped before
  its first run, and no figure comes from it.

| Row | Commits | Slice | Baseline | After | Saved | Result |
|---:|---|---|---:|---:|---:|---|
| 4 | `4a65e1eb` | `AHKFlowApp.CLI.Tests`, Integration | 6.66 s | 3.80 s | 2.86 s | kept |
| 5 | `b3d8e245`, `b83c1a98`, `19cb3899`, `a4db283b` | `AHKFlowApp.UI.Blazor.Tests`, Fast | 9.23 s | 9.27 s | -0.04 s | reverted |

Row 4 shares one API host per collection and sends the identity with each request. Without the
`X-Test-Oid` header, 15 of its 21 changed tests failed, so each test still signs in as its own
user.

Row 5 split four bUnit classes into three classes each. The span did not fall, and the summed time
of the Slice rose from 50.99 s to 102.43 s. So the extra classes ran side by side, but the
processor was already busy, and each test ran slower. The reverts are `c36abc3c`, `bf27a9f5`,
`d4110296` and `61714a49`. After them, the UI.Blazor tests equal the span baseline's tree, so no new
session was needed.

The kept span row saves 2.86 s of wall time in the Integration Mode. Keep it apart from the 6.64 s
of the test-time rows: that figure is summed test time, and the two do not add up.

### Slices

Each cell is the summed median, then the span median, in seconds. "Before" is the before session,
"baseline" the middle session, and "after" the after session of the same Mode.

| Mode | Slice | Before | Baseline | After |
|---|---|---:|---:|---:|
| Fast | `AHKFlowApp.UI.Blazor.Tests` | 47.62 / 8.76 | 50.99 / 9.23 | 102.43 / 9.27 |
| Fast | `AHKFlowApp.CLI.Tests` | 3.70 / 2.21 | 1.79 / 0.21 | 1.66 / 0.20 |
| Fast | `AHKFlowApp.Application.Tests` | 3.18 / 0.46 | 3.35 / 0.47 | 3.19 / 0.45 |
| Integration | `AHKFlowApp.API.Tests` | 12.94 / 12.94 | 12.15 / 12.16 | 13.13 / 13.12 |
| Integration | `AHKFlowApp.Application.Tests` | 21.91 / 6.11 | 20.84 / 5.81 | 20.98 / 5.84 |
| Integration | `AHKFlowApp.CLI.Tests` | 6.91 / 6.95 | 6.62 / 6.66 | 3.77 / 3.80 |
| Integration | `AHKFlowApp.Infrastructure.Tests` | 36.44 / 11.40 | 30.58 / 10.53 | 31.16 / 10.68 |

The Fast "after" column holds the split of row 5, which is now reverted. The CLI Fast Slice fell
between before and baseline because of row 3, and the Infrastructure Slice because of rows 1
and 2.

### Gate after

The command was `pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Code`, on
2026-11-15, on a quiet machine, on this branch with main merged in. No run printed "Sharing the
test Lane pool with:".

The first try failed in its warm-up, in the coverage step. One E2E test,
`VersionHistoryFlowTests.RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload`,
waited 5 s for a tooltip that never opened. This branch changes nothing in `src` or in
`tests/AHKFlowApp.E2E.Tests` against the before tree, and the test passed in every run of the Gate
before. The second try passed, and its figures follow.

- Revision: `7a20eee5731902754923097c2d1499cae54671d2`.
- Session folder: `TestResults\measure-test-modes\Gate\session-20261115-161840`.
- Preparation run: 316.37 s (build 6.73, format 44.08, powershell 265.35, coverage 0.17,
  diff-check 0.03).
- Warm-up, discarded: 510.63 s (build 5.62, format 47.03, powershell 271.36, coverage 186.59,
  diff-check 0.04).

| Run | Gate | Build | Format | PowerShell | Coverage | Diff check |
|---|---|---|---|---|---|---|
| 1 | 509.45 s | 6.48 s | 49.32 s | 270.52 s | 183.09 s | 0.05 s |
| 2 | 510.16 s | 6.17 s | 45.50 s | 271.90 s | 186.55 s | 0.04 s |
| 3 | 503.69 s | 6.16 s | 48.95 s | 266.92 s | 181.61 s | 0.04 s |
| Median | 509.45 s | 6.17 s | 48.95 s | 270.52 s | 183.09 s | 0.04 s |

The spread of the three Gate runs is 1.3 % of the median. The .NET test time, the median of the
coverage step, is 183.09 s.

Commit `a87d06e8` came after this Gate. It moves the writing of the `X-Test-*` headers into
`TestUserBuilder.ApplyTo`, which sends the same headers as before. It adds no test and removes
none, so it is not timed again.

### Result

| Measure | Before | After | Change |
|---|---:|---:|---:|
| Gate median | 511.09 s | 509.45 s | -1.64 s |
| .NET test time (coverage step median) | 184.52 s | 183.09 s | -1.43 s |

The triage estimated 12 to 16 s for these five projects. The measured change of the .NET test time
is 1.43 s. The spread of the Gate before was 8.7 % of its median, about 44 s. So the Gate cannot
tell this change apart from machine noise.

The two totals of this audit, kept apart:

- The kept test-time rows, 1 to 3, save 6.64 s of summed test time. Tests run side by side, so
  this is not wall time.
- The kept span row, row 4, saves 2.86 s of wall time in the Integration Mode.

No target is judged (D11).

## Run the .NET test projects side by side (backlog 204)

Backlog 204 runs each .NET test project as its own Slice, and runs several Slices at once. The plan
is `docs/superpowers/plans/2026-11-16-run-the-net-test-projects-side-by-side-plan-204.md`.

### Timing sessions

Both sessions ran on 2026-11-16, in the worktree `wt-run-the-net-test-projects-side-by-side`, with
the laptop on mains power. A check every minute found it on mains power for the whole time. Docker
ran, no API or UI of the worktree ran, and no run printed "Sharing the test Lane pool with:". Every
run at Budget printed `Slices at once: 3 (asked for Budget, budget 3)`.

- Revision: `1ec6a4c34c4d8b62b3a7c8eb881bcac55303d6f3`. It differs from the code under test at
  `c02f751e` only in this record and the progress file.
- Coverage session: `TestResults\measure-test-modes\Coverage\session-20261116-174045`.
- Integration session: `TestResults\measure-test-modes\Integration\session-20261116-183641`.
- The verdict tables come from `pwsh .\scripts\measure-verdict.ps1 -Timing <session folder>`.

#### Sessions on battery, discarded

Two earlier sessions at `c02f751e` ran while the laptop was on battery for part of the time:
`Coverage\session-20261116-153924` and `Integration\session-20261116-164415`. Their run times grew
during each session, up to 437 s for one coverage run, and their spreads were 26 to 96 %. Six of
the 21 coverage runs failed in the E2E Slice, at every setting, the sequence included. The coverage
session stopped early with "Stopped after 3 failed counted runs". Neither session counts here.

On mains power, one of 22 coverage runs failed. The E2E tests wait 5 s for a locator, and a slow
CPU on battery can miss that limit. This record does not prove that cause.

### Coverage step

The command was
`pwsh .\scripts\measure-test-modes.ps1 -Mode Coverage -Setting 1,Budget,Budget+E2ELast`.

| Setting | Run | Seconds | Result |
|---|---|---|---|
| 1 | warm-up 1 | 197.43 | passed |
| 1 | warm-up 2 | 206.56 | passed |
| 1 | run 1 | 178.92 | passed |
| 1 | run 2 | 182.33 | passed |
| 1 | run 3 | 179.11 | passed |
| 1 | run 4 | 180.73 | passed |
| 1 | run 5 | 177.19 | passed |
| Budget | warm-up 1 | 133.79 | passed |
| Budget | warm-up 2 | 128.19 | passed |
| Budget | run 1 | 123.13 | passed |
| Budget | run 2 | 121.88 | passed |
| Budget | run 3 | 119.08 | passed |
| Budget | run 4 | 123.73 | passed |
| Budget | run 5 | 120.48 | passed |
| Budget+E2ELast | warm-up 1 | 159.03 | passed |
| Budget+E2ELast | warm-up 2 | 151.46 | passed |
| Budget+E2ELast | run 1 | 144.71 | passed |
| Budget+E2ELast | run 2 | 145.41 | passed |
| Budget+E2ELast | run 3 | 141.37 | passed |
| Budget+E2ELast | run 4 | 139.09 | passed |
| Budget+E2ELast | run 5 | 139.04 | failed |
| Budget+E2ELast | run 6 | 138.13 | passed |

Run 6 of Budget+E2ELast replaces its failed run 5, so each setting has five passed counted runs.

| Setting | Median | Spread | Saves time (D10) |
|---|---|---|---|
| 1 | 179.11 s | 2.9 % | (the sequence) |
| Budget | 121.88 s | 3.8 % | yes |
| Budget+E2ELast | 141.37 s | 5.1 % | yes |

Budget saves time: its slowest run, 123.73 s, is faster than the fastest sequence run, 177.19 s.
Its median is 57.23 s, or 32 %, below the sequence. Budget+E2ELast saves time too: its slowest
passed run, 145.41 s, is faster than 177.19 s. Its median is 19.49 s above Budget.

One counted run failed, in the E2E Slice. A test failure does not block a setting. The Soak judges
it (D11).

| Setting | Run | Test | Cause |
|---|---|---|---|
| Budget+E2ELast | run 5 | `VersionHistoryFlowTests.RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload` | `Locator expected to contain text` |

### Coverage figures (D12)

Completeness found 0 differences in 22 runs, so every run reported the same assemblies, classes,
coverable lines and branches. Outcome found 0 differences in 11 counted runs of Budget and
Budget+E2ELast. No setting is blocked.

The reference is the five counted runs of setting 1. Covered lines and covered branches were the
same in all five.

| Assembly | Classes | Coverable lines | Branches | Covered lines | Covered branches |
|---|---|---|---|---|---|
| ahkflow | 34 | 726 | 182 | 716 | 160 |
| AHKFlowApp.API | 27 | 371 | 65 | 310 | 39 |
| AHKFlowApp.Application | 182 | 3139 | 1106 | 3084 | 988 |
| AHKFlowApp.Domain | 15 | 263 | 6 | 263 | 6 |
| AHKFlowApp.Infrastructure | 16 | 241 | 20 | 241 | 12 |
| AHKFlowApp.Launcher | 4 | 85 | 30 | 61 | 22 |
| AHKFlowApp.TestUtilities | 27 | 565 | 82 | 508 | 62 |
| AHKFlowApp.UI.Blazor | 146 | 2683 | 1417 | 2471 | 1098 |

### Integration Mode

The command was `pwsh .\scripts\measure-test-modes.ps1 -Mode Integration -Setting 1,Budget`.
Every run passed.

| Setting | Run | Seconds |
|---|---|---|
| 1 | warm-up 1 | 53.41 |
| 1 | warm-up 2 | 51.59 |
| 1 | run 1 | 50.49 |
| 1 | run 2 | 51.96 |
| 1 | run 3 | 47.54 |
| 1 | run 4 | 44.17 |
| 1 | run 5 | 44.34 |
| Budget | warm-up 1 | 24.69 |
| Budget | warm-up 2 | 24.79 |
| Budget | run 1 | 24.15 |
| Budget | run 2 | 24.32 |
| Budget | run 3 | 23.49 |
| Budget | run 4 | 22.68 |
| Budget | run 5 | 22.64 |

| Setting | Median | Spread | Saves time (D10) |
|---|---|---|---|
| 1 | 47.54 s | 16.4 % | (the sequence) |
| Budget | 23.49 s | 7.2 % | yes |

Budget saves time: its slowest run, 24.32 s, is faster than the fastest sequence run, 44.17 s. Its
median is 24.05 s, or 51 %, below the sequence.

### Soaks

Each Soak ran 20 runs at one setting, on mains power, at revision `1ec6a4c3`. No run printed
"Sharing the test Lane pool with:". The verdicts come from
`pwsh .\scripts\measure-verdict.ps1 -Timing <timing session> -Soak <soak session>`.

A candidate passes its Soak when no run fails and no completeness difference shows. Both first
candidates passed. So no sequence Soak ran, the coverage candidate Budget+E2ELast had no Soak, and
no fallback applied (D11).

#### Coverage at Budget

Session: `TestResults\measure-test-modes\Coverage\session-20261116-170109`. Passed 20 of 20 runs,
from 112.20 s to 131.87 s each. Completeness against the five counted runs of setting 1 found 0
differences in 20 runs.

| Slice | Passed | Failed |
|---|---|---|
| AHKFlowApp.E2E.Tests | 20 | 0 |
| AHKFlowApp.API.Tests | 20 | 0 |
| AHKFlowApp.UI.Blazor.Tests | 20 | 0 |
| AHKFlowApp.Application.Tests | 20 | 0 |
| AHKFlowApp.Infrastructure.Tests | 20 | 0 |
| AHKFlowApp.CLI.Tests | 20 | 0 |
| AHKFlowApp.TestUtilities.Tests | 20 | 0 |
| AHKFlowApp.Domain.Tests | 20 | 0 |

No failure, so no failure has a kind, a cause or a verdict.

#### Integration at Budget

Session: `TestResults\measure-test-modes\Integration\session-20261116-184532`. Passed 20 of 20 runs.

| Slice | Passed | Failed |
|---|---|---|
| AHKFlowApp.API.Tests | 20 | 0 |
| AHKFlowApp.Infrastructure.Tests | 20 | 0 |
| AHKFlowApp.Application.Tests[Category=Integration] | 20 | 0 |
| AHKFlowApp.CLI.Tests[Category=Integration] | 20 | 0 |

No failure, so no failure has a kind, a cause or a verdict.

### Decisions

- Coverage step: Budget. It saves 57.23 s per run, or 32 % of the median. It passed its Soak and
  changed no coverage figure.
- Integration Mode: Budget. It saves 24.05 s per run, or 51 % of the median. It passed its Soak.
- D13: no coverage Soak shows a UI.Blazor failure that was not cleared. UI.Blazor passed all 20 runs.

### Follow-ups

- GitHub issue #488: `run-coverage.ps1` fails in Windows PowerShell 5.1. Two of its `Join-Path`
  calls pass three path arguments, which 5.1 refuses. Backlog 204 left them unchanged.
- GitHub issue #489: run the Fast Mode test assemblies side by side. D13 asked for it, because the
  coverage Soak showed no UI.Blazor failure.
- No Soak failure was left uncleared, so no other item was filed.

## Run the Fast Mode test assemblies side by side (backlog 219)

Backlog 219 tried to let the Fast Mode run its five test assemblies side by side, inside its one
`dotnet test` call. The trial call ended with `-- RunConfiguration.MaxCpuCount=<n>`. With `<n>`
set to 1, the call is the same as the old call. The section Decision below says why the change
was dropped. The plan is
`docs/superpowers/plans/2026-11-24-run-the-fast-mode-test-assemblies-side-by-side-plan-219.md`.

### Timing session

The session ran on 2026-11-25, in the worktree `wt-run-the-fast-mode-test-assembli-cdaae3e7`.
No API or UI of the worktree ran, and no other heavy work ran. No run printed "Sharing the test
Lane pool with:". Every run at Budget printed `Slices at once: 3 (asked for Budget, budget 3)`.

- Revision: `7ce48ea5d9fbaf4d01d8200293d075a6787d322c`.
- Session: `TestResults\measure-test-modes\Fast\session-20261125-045217`.
- The command was `pwsh .\scripts\measure-test-modes.ps1 -Mode Fast -Setting 1,2,Budget`.
- Before the session, `Win32_Battery` read 2, which means mains power (D11). The power check
  after it printed
  `Done: no power source change since 2026-11-25T04:52:17.0000000Z, and on mains power now.`
- The session took the warm-up ceiling of 12 rounds. The build was 601 s old at the first
  counted run.
- The verdict tables come from `pwsh .\scripts\measure-verdict.ps1 -Timing <session folder>`.

Every run passed. Each round ran the settings in the order 1, 2, Budget. The seconds:

| Round | 1 | 2 | Budget |
|---|---|---|---|
| warm-up 1 | 17.23 | 13.10 | 13.08 |
| warm-up 2 | 15.32 | 16.39 | 12.96 |
| warm-up 3 | 15.14 | 13.03 | 16.07 |
| warm-up 4 | 18.41 | 13.15 | 16.91 |
| warm-up 5 | 15.73 | 16.05 | 12.51 |
| warm-up 6 | 15.26 | 16.53 | 16.08 |
| warm-up 7 | 15.09 | 13.03 | 17.00 |
| warm-up 8 | 15.68 | 12.91 | 12.61 |
| warm-up 9 | 18.60 | 12.88 | 15.41 |
| warm-up 10 | 18.97 | 13.07 | 12.98 |
| warm-up 11 | 14.98 | 13.17 | 15.59 |
| warm-up 12 | 18.70 | 17.86 | 20.36 |
| run 1 | 23.52 | 17.95 | 19.82 |
| run 2 | 21.50 | 21.90 | 17.57 |
| run 3 | 23.42 | 19.85 | 14.70 |
| run 4 | 19.34 | 16.33 | 16.00 |
| run 5 | 17.48 | 15.56 | 14.34 |

| Setting | Median | Spread | Saves time (D7) |
|---|---|---|---|
| 1 | 21.50 s | 28.1 % | (the sequence) |
| 2 | 17.95 s | 35.3 % | no |
| Budget | 16.00 s | 34.2 % | no |

The verdict printed `2 saves time: no` and `Budget saves time: no`. It printed `No run failed.`,
and no `blocked:` line.

#### Candidates

No setting is a candidate (D7). A setting saves time only when its slowest counted run is faster
than the fastest counted run at 1. That run took 17.48 s.

- 2 is not a candidate. Its slowest counted run took 21.90 s.
- Budget is not a candidate. Its slowest counted run took 19.82 s.

With no candidate, the evidence step was not timed, so this record has no figures for D12. No
session was discarded.

#### What the times show

This part describes the times. It does not change the verdict.

- At 1 and 2, the first three counted runs were slower than every warm-up. At Budget, warm-up 12
  and runs 1 and 2 were the slowest. By run 5 the times were back in the range of the warm-ups,
  at every setting. This record does not prove what slowed the machine.
- In each of the five counted rounds, Budget was faster than 1. Setting 2 was faster than 1 in
  four of them.
- The median of Budget is 5.50 s, or 26 %, below the median of 1.
- Every round ran the settings in the same order: 1, then 2, then Budget. So these times cannot
  separate the effect of a setting from the effect of its place in the round.

### Soaks

No setting is a candidate, as the section Candidates above says, so no Soak ran. A sequence Soak
runs only after a candidate's Soak fails. So no sequence Soak ran either, and no fallback applied
(D7).

### Decision

The change is dropped (D8). No setting passed a Soak, because no setting was a candidate. So the
Fast Mode keeps its old call, with one assembly at a time. The revert leaves the pre-push check
unchanged, and no D12 saving was measured.

The three deliverable commits are reverted, newest first, each in its own commit:

- `c542524d`, "measure-test-modes times Fast settings", reverted in `28f0e1f0`.
- `3cbe2b97`, "Fast Mode passes its Slice count to VSTest", reverted in `6c29e633`.
- `ddfc810f`, "report a Fast test host crash as a run failure", reverted in `c2d4a699`.

After the reverts, every case of the four suites that the commits changed passed:
`TestFastDotnetProgress` (14), `CoverageRunnerProgress` (29), `MeasureTestModes` (45) and
`MeasureEvidence` (15).

### Follow-ups

- No Soak failure was left uncleared, so no item was filed.
- Backlog 220, "Show a test host crash next to a failing test in a Slice", on the branch
  `fix/wt-show-a-test-host-crash-next-to-b556987e`. In the Integration and Coverage Modes, a
  failing test hides a test host crash in the same Slice (D9). This item did not change that.

## Free the memory of the test SQL container (backlog 221)

From this change on, every SQL-backed test run stops its SQL Server container when it ends. So
every SQL-backed figure measured after it includes the restart of a stopped server, about 5 s on
BARTM16. Figures measured before it started from a running server. Nothing compares older figures
with newer ones automatically, so compare them by hand only with this difference in mind.

## After, measures 3 to 5 (backlog 196)

Measured on 2026-12-08. This section repeats the methods of measures 3, 4 and 5 from `## Before`,
and judges each one against its target in `## Targets`.

- The CI critical path and the flaky failures use the window that starts at pull request #454,
  merge commit `1e65ea1a`, at 2026-10-22 09:05:28 UTC.
- The stage exits use the window that starts at pull request #470, merge commit `aba473c2`, at
  2026-10-31 09:13:11 UTC.
- One helper script took all three measures: `.superpowers/196-measure/Measure-CycleHistory.ps1`
  in the work branch's worktree. Git does not track it, and it is not kept after that worktree is
  removed. The commands under each measure repeat the measure without it. The rules under each
  measure describe what the helper did.
- Each method was proved first. The helper ran on the before data, and it gave back the numbers
  in `## Before`. Only then did it measure the after window.

### 3. CI critical path

The method is the one under `## Before`. These are the rules this measure adds:

- The runs come from the first 40 rows that the list command returns. Of those, the first 10
  with `attempt` 1 count. The list is sorted with the newest run first.
- Each of the 10 runs was created after the window start. The helper stops when one is not.
- A run's critical path is in whole seconds. The record also names the job that finished last,
  because that job set the path.

Branch protection listed `build-test`, `powershell-suites`, `bicep-lint`,
`codex-skills-hash-parity`, `repo-invariants` and `shipping-pr-closes-item` on 2026-12-08. The
last one runs in another workflow. The other five are the jobs of `ci.yml`, and each has no
`name:` key, so its name is its job id.

```powershell
gh api repos/s205109/AHKFlowApp/branches/main/protection/required_status_checks --jq .contexts
gh run list --repo s205109/AHKFlowApp --workflow ci.yml --event pull_request --status success --limit 40 --created "<=2026-12-08T12:00:00Z" --json databaseId,attempt,startedAt,createdAt
gh run view <id> --repo s205109/AHKFlowApp --json jobs,startedAt
```

Proof on the before data: the helper measured the 10 runs from `## Before`, 39143056466 to
39135420630. Every value was the same as in `## Before`, and the median was 771 s. In all 10
runs the last job was `powershell-suites`.

| Run | Critical path | Last job |
|---|---|---|
| 48051820345 | 807 s | `powershell-suites` |
| 48051790317 | 734 s | `powershell-suites` |
| 48028391109 | 616 s | `powershell-suites` |
| 48026415770 | 771 s | `powershell-suites` |
| 48026300964 | 814 s | `powershell-suites` |
| 48023855425 | 568 s | `powershell-suites` |
| 47855482550 | 633 s | `powershell-suites` |
| 47855319762 | 880 s | `powershell-suites` |
| 47848575187 | 814 s | `powershell-suites` |
| 47837050006 | 526 s | `powershell-suites` |

**Median: 752.5 s.** The sorted values are 526, 568, 616, 633, 734, 771, 807, 814, 814 and 880.
The 5th and the 6th are 734 and 771, and their mean is 752.5.

### 4. Gate-required stage exits per item

The method is the one under `## Before`, with `4-execute` in place of `6-verify`. These are the
rules this measure adds:

- The first command lists a file name again when an item left `backlog/done/` and came back. The
  helper keeps the first time each name appears, and takes the first 10 names. The helper adds the
  commit hash to the first command, so it can check that each file was added after `aba473c2`.
  The names are the same.
- A file that came from another file under `backlog/done/` was renumbered, not shipped, and does
  not count. No file in this sample was renumbered.
- The helper pairs the removed and the added `- **Stage**:` line of each commit. It compares the
  numbers before the dash. A pair counts when its old stage is `4-execute` or `8-review` and its
  new number is higher.
- A pair that holds a retired stage (5, 6 or 7) comes from before backlog 191, so the after sample
  does not count it. No pair in this sample held one.
- The history of an item is its whole history, as in the before measure. It is not cut at the
  window start.

Origin/main was at `10043dcf` when the helper ran. The method's commands use `origin/main`. The
commands below use that commit, so a reader can repeat the sample after `origin/main` has moved.

```powershell
git log 10043dcf --no-renames --diff-filter=A --name-only --format= -- backlog/done/
git log 10043dcf --follow -p --format=%H -- backlog/done/<file>
```

Proof on the before data: the helper ran with `6-verify` and `8-review`, without the retired-stage
rule, on the 10 before items: 186, 185, 168, 183, 184, 174, 176, 171, 172 and 181. Every item
gave 1 and 1, and the median was 2, as in `## Before`.

| Item | Exits from 4-execute | Exits from 8-review | Total |
|---|---|---|---|
| 222 | 3 | 1 | 4 |
| 200 | 1 | 1 | 2 |
| 221 | 3 | 1 | 4 |
| 220 | 2 | 1 | 3 |
| 219 | 1 | 1 | 2 |
| 218 | 1 | 1 | 2 |
| 217 | 1 | 1 | 2 |
| 216 | 1 | 1 | 2 |
| 068 | 2 | 0 | 2 |
| 215 | 1 | 1 | 2 |

**Median: 2 per item.** The totals in order are 2, 2, 2, 2, 2, 2, 2, 3, 4 and 4. The 5th and the
6th are both 2.

- Item 068 shipped in the same merge as 216. It went from `4-execute` straight to `9-ship`, so
  it has no exit from `8-review`. It has two exits from `4-execute`. The first is the commit
  `34cc8140` on 2026-10-18, before the window start. The commit `0f6fd014` on the same day moved
  the item back to `4-execute`. The second is the commit `1ea67bb1` on 2026-11-23. The whole
  history counts, so both are in the row. The first exit happened under the old stages, when the
  Gate guarded `6-verify`, so it was not a Gate-required exit. It holds no retired stage, so the
  rule above does not skip it. Without it, item 068 totals 1, and the median is still 2.
- Items 222, 221 and 220 have more than one exit from `4-execute`. Each of them went back from
  `8-review` to `4-execute` by a failure edge, after a review round, and then left `4-execute`
  again. The move back does not count, and each new exit from `4-execute` does.

This is a proxy. It does not see failed Gate attempts or repeated Gates inside one stage.

### 5. Flaky failures

The method is the one under `## Before`. These are the rules this measure adds:

- A failure is an attempt whose conclusion is `failure`, `timed_out` or `startup_failure`. An
  attempt whose conclusion is `cancelled` or `skipped` is not a failure. `## Before` does not say
  how it treated these values.
- `gh run list` shows only the latest attempt of a run. For a run with `attempt` above 1, the
  helper reads each earlier attempt with `gh api repos/s205109/AHKFlowApp/actions/runs/<id>/attempts/<n>`.
- The window ends at one cutoff, the same for both workflows. The helper takes the cutoff before
  its first list call. The lists hold the runs created from the window start to the cutoff.
- An attempt counts when it was complete by the cutoff. Its completion time is its `updated_at`.
  An attempt that was not complete by the cutoff is left out. Only a success that was complete by
  the cutoff makes a failure flaky.
- A list that reaches 1000 runs would be split in two date ranges and joined. No list did. Each
  list below holds fewer than 1000 runs.
- The helper compares the number of runs it parsed with a separate count from `--jq length`. The
  two numbers were the same in every list.
- The count stays literal, as the method says. Each flaky failure gets a cause. When the log names
  the failing step and not the cause, the cause is `unknown`.
- Per 30 days means: the flaky count, times 30, divided by the window length in days.
- The verdict judges the unrounded rate, not the rate to two decimals. The record shows both.

Window: from 2026-10-22 09:05:28 UTC to the cutoff, 2026-12-08 12:51:34 UTC. That is 47.1570 days.

```powershell
gh run list --repo s205109/AHKFlowApp --workflow ci.yml --created "2026-10-22T09:05:28Z..2026-12-08T12:51:34Z" --limit 1000 --json databaseId,attempt,conclusion,headSha,createdAt,status,updatedAt
gh run list --repo s205109/AHKFlowApp --workflow shipping-pr-closes-item.yml --created "2026-10-22T09:05:28Z..2026-12-08T12:51:34Z" --limit 1000 --json databaseId,attempt,conclusion,headSha,createdAt,status,updatedAt
gh api repos/s205109/AHKFlowApp/actions/runs/<id>/attempts/<n>
gh run view <id> --repo s205109/AHKFlowApp --attempt <n> --json jobs
gh run view <id> --repo s205109/AHKFlowApp --attempt <n> --log-failed
```

Proof on the before data: the helper ran from 2026-09-18 to 2026-10-19, the day after the before
listing. It gave the numbers of `## Before` for both workflows, and the four flaky runs with their
Suites and dates. Nothing differed.

- `ci.yml`: 300 runs, 304 attempts, 57 failures, 4 flaky.
- `shipping-pr-closes-item.yml`: 330 runs, 330 attempts, 14 failures, 0 flaky.

Result for the after window:

- `ci.yml`: 415 runs, 420 attempts, 67 failures, 5 flaky. Two attempts were left out: runs
  48062094888 and 48062124721 finished at 12:53:31 and 12:52:18 UTC, after the cutoff. Both
  concluded `success`.
- `shipping-pr-closes-item.yml`: 452 runs, 452 attempts, 19 failures, 0 flaky. None was left out.
- Attempts per conclusion, for the 418 counted attempts of `ci.yml`: 351 `success` and 67
  `failure`. For the 452 attempts of `shipping-pr-closes-item.yml`: 431 `success`, 19 `failure` and
  2 `cancelled`. The two `cancelled` attempts are not failures.

| Run | Failed attempt | Date | Later success | Job and step | Suite | Failing case | Cause |
|---|---|---|---|---|---|---|---|
| 40477106001 | 1 | 2026-10-27 | attempt 2 | `powershell-suites`, `Run PowerShell suites` | `WorktreeMergedCleanupSweep.Tests.ps1` | not named in the log | `unknown`. An array reached a boolean parameter: "Cannot convert value System.Object[] to type System.Boolean". The log does not show which call made the array. Backlog 217 fixed a read in this Suite, `Get-Content -Raw`, that can return an array while another process appends to the log. That could explain the error, but backlog 217 does not tie that read to this run. Icebox item 158 records this run. |
| 42232877462 | 1 | 2026-11-06 | attempt 2 | `build-test`, `E2E tests with coverage` | none, a .NET E2E test | `HotstringsCrudFlowTests.RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine` | The test measured each row button in its own browser call. The category chips appeared above the grid between two calls and moved the row down by 48 px. Backlog 243 found this, and fixed the test. |
| 42247854240 | 1 | 2026-11-06 | attempt 2 | `powershell-suites`, `Run PowerShell suites` | `LaneFileLockPrimitive.Tests.ps1` | Windows PowerShell 5.1 repeats native cases | `unknown`. The holder process did not acknowledge the lock, and its stderr was empty. |
| 43973543752 | 1 | 2026-11-16 | attempt 2 | `powershell-suites`, `Run PowerShell suites` | `WorktreeRemoveHook.Tests.ps1` | the `Watcher spawned` check of the locked-helper case, "Expected the hook to reach the spawn" | `Get-Content -Raw` returned an array while the watcher appended to the log. Backlog 216 found this, and fixed the read. |
| 44584436752 | 1 | 2026-11-19 | attempt 2 | `powershell-suites`, `Run PowerShell suites` | `LaneFileLockPrimitive.Tests.ps1` | Windows PowerShell 5.1 repeats native cases | `unknown`. The holder process did not acknowledge the lock, and its stderr was empty. |

**Flaky count: 5 in 47.1570 days. Per 30 days: 3.18** (unrounded 3.1808629857995085).

- One flaky failure is not in a PowerShell Suite: run 42232877462 failed in a .NET E2E test, a
  layout check of a Blazor page. Backlog 243 found the cause later: the test was at fault, because
  it did not measure all buttons at the same moment.
- Backlog 216 found the cause of one failure, run 43973543752, and fixed it. Backlog 217 fixed a
  similar read in the Suite of run 40477106001, but its cause stays `unknown`. The count stays
  literal, so both are in it.

Machine conditions, quoted from `segocom-measure-conditions`. The first start check printed
`Failed: CPU 22.6 % average over 7 samples in 10.5 s, above the limit of 20 %`, because the
pre-push hook of a stage transition was still running. Nothing was recorded then. The second start
check, after that hook ended, and the end check are:

- Start: `Done: on mains power (battery status 2); CPU 5.7 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: com.docker.backend 1.3 %, MsMpEng 1.2 %, explorer 0.7 %, pwsh 0.5 %, System 0.4 %; commit charge 22.5 of 41.7 GB; free memory 14 GB; 7 claude processes; power scheme Balanced. Start time: 2026-12-08T12:41:05.3549399+00:00`
- End: `Done: no power source change since 2026-12-08T12:41:05.3549399+00:00; on mains power (battery status 2); CPU 10.6 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: MsMpEng 2.6 %, svchost 0.6 %, pwsh 0.5 %, System 0.4 %, dwm 0.4 %; commit charge 23.4 of 41.7 GB; free memory 13.6 GB; 7 claude processes; power scheme Balanced.`

These numbers come from GitHub timestamps and from git, so the power and load of this laptop
cannot change them.

### Verdict

| # | Measure | Before | After | Target | Verdict |
|---|---|---|---|---|---|
| 3 | CI critical path | 771 s | 752.5 s | 450 s or less | **missed** |
| 4 | Gate-required stage exits per item | 2 | 2 | 2 or less | met |
| 5 | Flaky failures per 30 days | 4 | 3.18 (5 in 47.1570 days) | 1 or less | **missed** |

Measure 3 fell by 18.5 s, which is 2.4 percent, and still misses its target by 302.5 s. In all 20
runs, before and after, the last job was `powershell-suites`. Measure 4 stayed at 2 exits per item
and meets its target, but three of the 10 items had 3 or 4 exits. Measure 5 fell from 4 to 3.18 per
30 days and misses its target. Four of its five failures were in `powershell-suites`:
`LaneFileLockPrimitive.Tests.ps1` twice, and `WorktreeMergedCleanupSweep.Tests.ps1` and
`WorktreeRemoveHook.Tests.ps1` once each. The fifth was in a .NET E2E test of `build-test`.

## Cut the time of the powershell-suites job in CI (backlog 223)

Backlog 196 left measure 3, the CI critical path, at 752.5 s. The target is 450 s or less. In all
10 runs the job `powershell-suites` finished last. This section records where its time went, what
each change saved, and the new critical path. The new runs started between 2026-12-08 23:46 and
2026-12-09 01:42 UTC.

### Where the time went

These are five of the ten runs under `## After, measures 3 to 5 (backlog 196)`, read from the job
logs on 2026-12-08. A CI duration is the time one Suite took inside a run, while other Suites
shared the runner. Idle Worker-seconds come from samples taken every 5 s.

| Run | Step time | Sum of CI durations | Sum / 4 | Idle Worker-seconds | `CoverageRunnerProgress` |
|---|---|---|---|---|---|
| 47837050006 | 463 s | 1,844 s | 461 s | 20 | 222.8 s |
| 48023855425 | 501 s | 1,949 s | 487 s | 80 | 239.7 s |
| 48051820345 | 732 s | 2,916 s | 729 s | 20 | 357.3 s |
| 48026300964 | 750 s | 2,988 s | 747 s | 20 | 380.6 s |
| 47855319762 | 810 s | 3,227 s | 807 s | 25 | 412.2 s |

- The runner is `windows-latest`, with 2 physical cores and 4 logical processors. It ran 4 Workers.
- The Workers waited very little: 20 to 80 idle Worker-seconds in a whole step. The step time was
  within 15 s of the sum divided by 4. So the order of the Suites was not the problem. The total
  Suite time was.
- The Suites that ended last all took under 1 s. The last Worker did not run one long Suite.
- The slowest Suite in all five runs was `CoverageRunnerProgress.Tests.ps1`. In the slowest run the
  next ones were `StageTransition.Tests.ps1` (237.1 s), `CiPowerShellSuiteRunner.Tests.ps1`
  (169.0 s) and `AgentWorktreeGuard.Tests.ps1` (162.3 s).
- Before the step, `powershell-suites` waited for `repo-invariants`. Its start delay had a median of
  52.5 s over the 10 runs. The setup steps then took about 12 s.

### Each change and its saving

CI values are medians over 10 runs before and 10 runs after. Laptop values are medians of 3 runs.

| Change | Before | After | Saving |
|---|---|---|---|
| The Suite jobs and `build-test` no longer wait for `repo-invariants` | The Suites started 52.5 s after the run, `build-test` 53.5 s | The shard jobs start 3 s after the run, `build-test` 4 s | About 50 s on each |
| 12 coverage cases use one project in place of two | One Suite: 210.4 s on the laptop (204.9 to 216.5) | The same Suite: 201.0 s (200.7 to 208.2) | About 9 s on the laptop |
| `CoverageRunnerProgress.Tests.ps1` became four Suites | One Suite: 201.0 s on the laptop. In CI, before both coverage changes: 351.2 s, 12.5 % of all Suite time | Four Suites: 62.3, 66.1, 39.2 and 43.5 s on the laptop, 211.1 s together. In CI the slowest takes 117.4 s, and the four take 13.9 % | None in total Suite time: together the four take about 10 s more on the laptop. The longest coverage Suite in CI is 233.8 s shorter |
| The `suites` job runs as three Suite shards | Step: 683.5 s | Slowest shard step: 232.5 s | 451 s |
| Tried: 2 Workers in a shard instead of 4 | 4 Workers: 230 s | 2 Workers: 345 s | None. The count stays at 4 |

- The split of the coverage Suite matters because a shard cannot end before its longest Suite. One
  Suite of 351 s would end its shard long after the 232.5 s median.
- The CI values of the coverage Suite hold both coverage changes. No CI run held only one of them.
- The row of the three shards also holds the effect of the coverage changes. These runs cannot
  separate them.
- This item also adds its own checks, which save no time: `SuiteShard.Tests.ps1`, 0.9 s on the
  laptop, and one case in `CiPowerShellSuiteRunner.Tests.ps1`, not measured on its own.
- The Worker trial compares the slowest shard step of 5 runs each. 2 Workers had to be at least
  10 percent faster to win. The 4-Worker side is the first 5 counted runs.

| 2 Workers run | Slowest shard step | 4 Workers run | Slowest shard step |
|---|---|---|---|
| 48189859661 | 364 s | 48196173207 | 252 s |
| 48191037347 | 324 s | 48197237813 | 223 s |
| 48192049214 | 328 s | 48198020673 | 230 s |
| 48193115424 | 345 s | 48200138875 | 196 s |
| 48194224367 | 347 s | 48202057723 | 235 s |

Two things the shards still show:

- `StageTransition.Tests.ps1` set the end of Suite shard 1 in all 10 runs of the final measure. It
  took 119.7 to 228.3 s. Suite shard 1 had the longest step in 2 of those runs. It never set the
  critical path. This item leaves the Suite as it is.
- The split is even by `baselineSeconds`, but the CI times are not. In run 48204185501 the three
  Suite shards summed 673, 1,200 and 989 s of Suite time. A Suite with no baseline counts as the
  largest baseline, 130.4 s, and 8 Suites have none. Measured baselines for those 8 would even
  out the split. This item does not do that, because the numbers here describe this split.

### CI critical path

The method is measure 3, as under `## Before`. These are the rules this measure adds:

- All runs are of one pull request, 506, at commit `82a40388`. The push started the first run.
  Closing and reopening the pull request started each other run, one at a time.
- The pull request changes `ci.yml`, so `build-test` builds and tests in each run. In the 10 runs
  of backlog 196 it skipped that work.
- Only successful first attempts count. Two runs failed and do not count. Two more runs replaced
  them.
- Branch protection still requires `powershell-suites`. That job waits for the three shard jobs, so
  its end covers them.

```powershell
gh api repos/s205109/AHKFlowApp/branches/main/protection/required_status_checks --jq .contexts
gh pr close 506 --repo s205109/AHKFlowApp
gh pr reopen 506 --repo s205109/AHKFlowApp
gh run list --repo s205109/AHKFlowApp --workflow ci.yml --event pull_request --commit 82a403885f7c50708585e9a342b0ac1a3b83d895 --limit 100 --json databaseId,status,conclusion
gh run view <id> --repo s205109/AHKFlowApp --json jobs,startedAt,attempt,conclusion,headSha
gh run view <id> --repo s205109/AHKFlowApp --job <job id> --log
```

Proof on the before data: the helper measured the 10 runs of backlog 196. It gave the same median
of 752.5 s, and a median step of 683.5 s.

| Run | Critical path | Last job |
|---|---|---|
| 48196173207 | 405 s | `build-test` |
| 48197237813 | 306 s | `build-test` |
| 48198020673 | 479 s | `build-test` |
| 48200138875 | 350 s | `build-test` |
| 48202057723 | 353 s | `build-test` |
| 48202934696 | 491 s | `build-test` |
| 48204185501 | 363 s | `powershell-suites` |
| 48205093454 | 345 s | `build-test` |
| 48206176150 | 358 s | `build-test` |
| 48207079489 | 356 s | `build-test` |

**Median: 357 s.** The sorted values are 306, 345, 350, 353, 356, 358, 363, 405, 479 and 491. The
5th and the 6th are 356 and 358, and their mean is 357.

Verdict: **met**. The median is 93 s below the target of 450 s, and 395.5 s below the 752.5 s
before.

- `build-test` finished last in 9 of the 10 runs. It now sets the critical path.
- Two runs took more than 450 s, with 479 s and 491 s. `build-test` finished last in both.

The two runs that do not count:

| Run | Job | What failed | Cause |
|---|---|---|---|
| 48199244679 | `powershell-suites-1` | `Progress.Tests.ps1`, the Windows PowerShell 5.1 case | A timing check. The case expected exactly `~12s` in `tests/Progress.Tests.ps1`. Backlog 226 has since changed that check. The estimate subtracts the time already run (`scripts/progress.common.ps1:235`, "$Tracker.History[$unitName] - $Tracker.CurrentWatch.Elapsed.TotalSeconds"). The log shows `~11s`. This item changes neither file. |
| 48201007967 | `build-test` | E2E test `ProfileDeleteFlowTests.DeleteProfile_NamesTheCost_ThenMarksTheItemAfterAReload` | `unknown`. The page did not show `No profile`. This item changes no .NET code. |

Machine conditions, quoted from `segocom-measure-conditions`. The CI numbers come from GitHub
timestamps and job logs, so the load of this laptop cannot change them. The checks around the CI
runs are:

- Start: `Done: on mains power (battery status 2); CPU 14.7 % average over 7 samples in 10.4 s, limit 20 %; top process names by CPU during the sample, of those still running: sysdata_7f2c1a.bin 3.2 %, MsMpEng 1.8 %, vmmemWSL 0.9 %, svchost 0.6 %, pwsh 0.6 %; commit charge 23.2 of 41.7 GB; free memory 14.4 GB; 7 claude processes; power scheme Balanced. Start time: 2026-12-08T23:42:27.0680839+00:00`
- End: `Done: no power source change since 2026-12-08T23:42:27.0680839+00:00; on mains power (battery status 2); CPU 10 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: logioptionsplus_agent 6.3 %, MsMpEng 2.5 %, svchost 0.8 %, pwsh 0.6 %, System 0.3 %; commit charge 22.1 of 41.7 GB; free memory 15.4 GB; 7 claude processes; power scheme Balanced.`

The laptop times of the one coverage Suite, before the split:

- Start: `Done: on mains power (battery status 2); CPU 14.4 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: SrTasks 5.5 %, System 2.6 %, MsMpEng 1.6 %, sysdata_7f2c1a.bin 0.8 %, vmmemWSL 0.7 %; commit charge 27.5 of 41.7 GB; free memory 10.8 GB; 8 claude processes; power scheme Balanced. Start time: 2026-12-08T22:29:32.8155362+00:00`
- End: `Done: no power source change since 2026-12-08T22:29:32.8155362+00:00; on mains power (battery status 2); CPU 11.3 % average over 7 samples in 10.4 s, limit 20 %; top process names by CPU during the sample, of those still running: sysdata_7f2c1a.bin 1.4 %, MsMpEng 1.3 %, vmmemWSL 0.8 %, svchost 0.6 %, pwsh 0.5 %; commit charge 27.4 of 41.7 GB; free memory 12 GB; 8 claude processes; power scheme Balanced.`

The laptop times of the one Suite with one project in 12 cases, at commit `880fdb63`:

- Start: `Done: on mains power (battery status 2); CPU 8.3 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: logioptionsplus_agent 6.3 %, MsMpEng 1.8 %, VBCSCompiler 0.9 %, svchost 0.8 %, pwsh 0.6 %; commit charge 25.3 of 41.7 GB; free memory 12.7 GB; 7 claude processes; power scheme Balanced. Start time: 2026-12-09T02:31:50.2860012+00:00`
- End: `Done: no power source change since 2026-12-09T02:31:50.2860012+00:00; on mains power (battery status 2); CPU 8 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: logioptionsplus_agent 6.4 %, MsMpEng 2.3 %, svchost 0.6 %, pwsh 0.5 %, WmiPrvSE 0.3 %; commit charge 24.6 of 41.7 GB; free memory 13.3 GB; 7 claude processes; power scheme Balanced.`

The laptop times of the four Suites, after the split:

- Start: `Done: on mains power (battery status 2); CPU 5.3 % average over 7 samples in 10.4 s, limit 20 %; top process names by CPU during the sample, of those still running: MsMpEng 1 %, svchost 0.6 %, pwsh 0.5 %, claude 0.4 %, System 0.4 %; commit charge 23.3 of 41.7 GB; free memory 14.2 GB; 7 claude processes; power scheme Balanced. Start time: 2026-12-08T23:17:51.3109132+00:00`
- End: `Done: no power source change since 2026-12-08T23:17:51.3109132+00:00; on mains power (battery status 2); CPU 7.4 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: MsMpEng 1.2 %, svchost 0.6 %, pwsh 0.5 %, System 0.3 %, claude 0.3 %; commit charge 23 of 41.7 GB; free memory 14.6 GB; 7 claude processes; power scheme Balanced.`
