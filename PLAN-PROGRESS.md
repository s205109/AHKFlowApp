# Plan progress, backlog 196

Plan: docs/superpowers/plans/2026-12-08-measure-the-three-slow-cycle-measures-plan-196.md

Task 1: d5077761; proof: helper gave all 10 before values and Median 771 s; after median 752.5 s; deferrals: none. Start check first failed (CPU 22.6 %, the pre-push hook of the stage transition was running), then passed after it ended: start time 2026-12-08T12:41:05Z.

Task 2: 720b3070; proof: before items gave 1 and 1 each, Median 2; after median 2 (items 222 200 221 220 219 218 217 216 068 215, none renumbered, no retired pair); deferrals: none. Note: item 068 counts 2 exits from 4-execute (34cc8140 on 2026-10-18, before the window, reverted by 0f6fd014; 1ea67bb1 on 2026-11-23). The plan said "straight to 9-ship" and did not know of the first. The median is 2 either way. The method is unchanged and the record says so.

Task 3: 6827d8d9; proof: before window gave ci.yml 300 runs 304 attempts 57 failures 4 flaky (same four runs and Suites), shipping 330/330/14/0, no difference; after window cutoff 2026-12-08T12:51:34Z: ci.yml 415 runs 5 flaky, shipping 452 runs 0 flaky, 5 flaky in 47.1570 days = 3.18 per 30 days; end check passed; deferrals: none. Note: run 42232877462 is a .NET E2E test (build-test), not a Suite; cause unknown, raise it in the final report.

Task 4: c65b98cc; check: 19 run ids exist, medians 752.5 s and 2 recompute, rate 3.18 recomputes, verdicts follow (3 missed, 4 met, 5 missed); deferrals: none.

Closing steps:
- Simplify: nothing to simplify. The branch changes one record file, the item file and this file; no code.
- Verify: exemption 1, docs only. Targeted text checks stand in for a test: the three proof runs of Tasks 1 to 3, and the text check of Task 4 (19 run ids exist, both medians and the rate recompute, verdicts follow their rows). Diff review of the branch against main: 3 files.
- Document: the three boxes of the item are ticked (debc9ce9). Nothing else to document.
