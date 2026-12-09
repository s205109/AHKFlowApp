# Plan progress, backlog 223

Plan: docs/superpowers/plans/2026-12-08-cut-the-powershell-suites-ci-time-plan-223.md

Task 1 in progress, steps 1 to 5: 880fdb63; proof: one run of the Suite gave 30 PASS, 0 FAIL, exit 0, in 197.7 s. Before median 210.4 s (216.5, 210.4, 204.9 s), 30 PASS in each run. A first set of before runs (median 214.1 s) is not used: the check after it failed on CPU 34.5 %.

Task 1 in progress, steps 6 and 7: 90d94aca; proof: four Suites passed three times, 30 PASS, 0 FAIL, the same case names as before the split; a failing probe case exits 1 through Complete-CoverageRunnerSuite; the citation check passes. Four Suites, not three: the Lane group had a median of 77.3 s, above the 75 s limit.
Open: steps 8 to 11. The timings of the four Suites are not usable: the check after them failed (CPU 24.6 %), and the next start check failed (CPU 71.4 %). Indicative only: Lanes 37.2 s, Lifecycle 40.6 s, Progress 57.6 s, Slices 60.2 s.

Task 1: 90d94aca, then the baselines commit before this line; proof: four Suites, medians of three runs Progress 62.3 s, Slices 66.1 s, Lanes 39.2 s, Lifecycle 43.5 s, all at most 75 s; before median 210.4 s for the one Suite; deferrals: none.
Check at the start of the before runs: "Done: on mains power (battery status 2); CPU 14.4 % average over 7 samples in 10.5 s, limit 20 %". After them: "Done: no power source change since 2026-12-08T22:29:32.8155362+00:00; on mains power (battery status 2); CPU 11.3 % average over 7 samples in 10.4 s, limit 20 %".
Check at the start of the after runs: "Done: on mains power (battery status 2); CPU 5.3 % average over 7 samples in 10.4 s, limit 20 %". After them: "Done: no power source change since 2026-12-08T23:17:51.3109132+00:00; on mains power (battery status 2); CPU 7.4 % average over 7 samples in 10.5 s, limit 20 %".

Task 2: 81ed2fc7; proof: SuiteShard and CiPowerShellSuiteRunner passed; the six shard cases failed before the functions existed, and two mutations of the split rule each failed one case; baseline 0.9 s between two passing checks; deferrals: none. Note: the plan gave shards A,D and B,C for the no-baseline case; its own tie rule gives A,C and B,D, and the test asserts that.

Task 3: d804e812; proof: six Suites that read ci.yml passed; the two wiring cases failed before the change; the collector script run with bash -e gave exit 0 only for three successes, and 1 for a failure, a cancel and a skip; the citation check passes; deferrals: the first real CI run is Task 4.

Task 4: trial d78e1c62, revert bf7da461; proof: 5 CI runs with 2 Workers per shard all passed: 48189859661, 48191037347, 48192049214, 48193115424, 48194224367; median slowest shard step 345 s, median critical path 399 s; the helper first gave the known 807 s for run 48051820345; deferrals: the shards are not even in CI (run 48189859661: shard 2 summed 723 s, shards 1 and 3 summed 391 s and 376 s), because a Suite with no baseline counts as the largest one.
Check at the start of the CI runs: "Done: on mains power (battery status 2); CPU 14.7 % average over 7 samples in 10.4 s, limit 20 %", start time 2026-12-08T23:42:27Z. The check after them follows in Task 5.

Task 5: 28737e0d; proof: 10 counted CI runs at 82a40388, median critical path 357 s against 450 s; 4 Workers stay (230 s against 345 s); machine checks passed before and after; two more runs failed on tests this branch does not change and are named in the record; deferrals: StageTransition.Tests.ps1 sets the end of shard 1, and 8 Suites with no baseline skew the split.

## Closing steps

Simplify: 595c8a30 removes one unused helper. The four review angles ran in this session, without subagents. Skipped: the three repeated shard jobs (the design wants them), a shared ci.yml parser, and the rule for a Suite with no baseline.
Verify: the surface is CI and the Suite runner. Runtime proof: 10 passing CI runs at 82a40388, and run 48199244679, where shard 1 failed and the job powershell-suites failed with it. Build, format and tests come from the Gate below.
Document: the three acceptance boxes are true and ticked (28737e0d); testing-workflow.md, scripts/README.md, CONTEXT.md and three code comments are current (ccb2c159); the plan steps are ticked in the plans repository.

## Failure edge to 4-execute (2026-12-09)

**Red evidence:**

```
Claude review, round 1, at e9973d1d (review 6253128830), finding 1, required: stated requirements.
docs/development/cycle-time-record.md names the split of the coverage Suite, but not the change of
880fdb63 that makes 12 cases use one project. Acceptance criterion 3 wants the measured saving of
each change. The only timing of 880fdb63, 197.7 s, is one run with no machine check.
```

**Recovery task:** R1: measure the Suite at 880fdb63 three times between two machine checks, and give the one-project change its own row in the record. Optional findings 3 and 4 of the same review are fixed in this pass too.


Recovery R1: done. The record gives the one-project change its own row (median 201.0 s over 3 runs between two passing machine checks, against 210.4 s). Review findings 3 and 4 are fixed too; the new assertion failed on a deliberate break of the collector step. Finding 2 is declined for this item.
Simplify (after R1): nothing to simplify; the pass adds two assertions, four comment fixes and record text.
Verify (after R1): exemption for the record and comments; SuiteShard passed after failing on the break.
Document (after R1): the three acceptance boxes stay true.
