# 227 - Find why ProfileDeleteFlowTests failed once in CI

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 9-ship

## Summary

In CI run 48201007967 (attempt 1, head 82a40388), the E2E test `ProfileDeleteFlowTests.DeleteProfile_NamesTheCost_ThenMarksTheItemAfterAReload` failed in the `build-test` job. Playwright waited 5000 ms for the locator `tbody tr:has-text("orphan") .no-profile-chip` to have text, and got "null". The branch changed no .NET code, and later runs of the same branch passed. A probe under load reproduced the failure: the reload restarts the app, and under load that start outlasts the assertion's 5 s budget. The delete flow works. **Cause** and **Evidence** below hold the details.

## Cause

The test waits too short a time after its reload. The delete flow works.

- The test reloads with `page.GotoAsync` at (`tests/AHKFlowApp.E2E.Tests/ProfileDeleteFlowTests.cs:46`, "await page.GotoAsync("). That loads a new document, so the whole Blazor WebAssembly app starts again. <!-- citation-check:ignore: backlog 227 replaced this reload; the citation records the tree before the fix. -->
- The next line, (`tests/AHKFlowApp.E2E.Tests/ProfileDeleteFlowTests.cs:47`, "await Assertions.Expect(page.Locator("), gives the app start and the data together only 5 s. That is the default timeout of a Playwright `Expect` assertion. <!-- citation-check:ignore: backlog 227 replaced this reload; the citation records the tree before the fix. -->
- Under load the app start and the hotstrings request can take longer than 5 s. The grid is then still loading when the wait ends. The locator finds no element, which is the message in CI.
- Every first page load in the E2E tests goes through `FirstPageLoad.OpenAsync`, which allows 30 s for the app start. A reload with `GotoAsync` gets none of that budget. The ADR 0017 guard, `FirstPageLoadAdoptionTests`, looks only for `NewPageAsync`, so it does not see a reload.

## Evidence

A reproduction under load, on 2026-12-09. A temporary probe test, not committed, repeated this test's flow 15 times in each of the four E2E collections at the same time. The run used 4 CPU cores, like the CI runner, and collected coverage, like the CI step. After the reload, the probe used the same assertion with the same 5 s budget. When that failed, it saved the page state and a screenshot, then waited up to 25 s more.

- 60 runs. 2 missed the 5 s budget. No run lost the "No profile" chip.
- Time from the end of the reload to the chip: median 3577 ms, 90th percentile 3924 ms, longest 7785 ms.
- In both missed runs, at the end of the budget, the app shell showed and the hotstrings grid was still loading, with 0 rows and 0 chips. The chip was there 6628 ms and 7785 ms after the reload. These two times include saving the screenshot, so the chip came earlier.
- In those two runs the hotstrings response arrived 5206 ms and 6240 ms after the reload started. In one of them the app made its first API call only after 4185 ms.
- An earlier run of the same probe missed the budget 4 times in 60, and also never lost the chip. Its closing conditions check could not take a CPU reading, so its numbers are not counted.

The measurement conditions, before and after the counted run:

- `Done: on mains power (battery status 2); CPU 6.9 % average over 7 samples in 10.5 s, limit 20 %; ... Start time: 2026-12-09T11:26:07.9251579+00:00`
- `Done: no power source change since 2026-12-09T11:26:07.9251579+00:00; on mains power (battery status 2); CPU 10.4 % average over 7 samples in 10.4 s, limit 20 %; ...`

After the fix, on 2026-12-09, the probe ran both paths in each iteration: the old `GotoAsync` reload and the fixed reload through `FirstPageLoad.OpenAsync`. Each path ran after its own reset, seed and delete. The pass rule was set before the runs: at each CPU setting, 60 completed new-path attempts, 0 helper failures and 0 misses of the 5 s chip budget.

- 4 cores: the new path completed 60 of 60, with 0 helper failures and 0 misses. The chip came at most 2109 ms after `OpenAsync` returned. The old path missed the budget 1 time in 60.
- 2 cores: the new path completed 60 of 60, with 0 helper failures and 0 misses. The chip came at most 1010 ms after `OpenAsync` returned. The old path missed the budget 32 times in 60.
- The fix makes the test slower. Both paths restart the app, so the cost is the difference in time from the start of the reload to the chip. The median went from 3944 ms to 5009 ms on 4 cores, and from 5640 ms to 8233 ms on 2 cores. On 2 cores the old figure includes saving a screenshot on each of its 32 misses, so the real difference there is larger.
- Before: `Done: on mains power (battery status 2); CPU 6.3 % average over 7 samples in 10.5 s, limit 20 %; ... Start time: 2026-12-09T12:48:48.4588745+00:00`
- After: `Done: no power source change since 2026-12-09T12:48:48.4588745+00:00; on mains power (battery status 2); CPU 6.1 % average over 7 samples in 10.4 s, limit 20 %; ...`

An earlier attempt at the 4-core run does not count. During it, a process outside the session deleted the build output, including the published app, so every later page load got HTTP 500.

The probe proves the timing failure. The CI log is consistent with it. The delete returned 204 at 01:03:06.90, and the snackbar showed. Then the same locator failed after the same 5 s, at 01:03:12.17. The CI log holds the requests of four tests that ran in parallel, so it cannot show which page made each hotstrings request.

## Decision

Fix the wait. Close the browser context that deleted the profile. Then open the reload in a fresh browser context, with `FirstPageLoad.OpenAsync(reloadCtx, "<base>/hotstrings", "/api/v1/hotstrings")`. That is a real First page load, so the grid reads only stored state. The app start gets the 30 s budget and its diagnosis, and the helper waits for the hotstrings HTTP 200. The 5 s chip assertion then starts after the helper sees that response. The assertion keeps its locator, its text and its 5 s, so a missing or wrong chip still fails. A test already uses the helper with an API path: (`tests/AHKFlowApp.E2E.Tests/DashboardFirstViewFlowTests.cs:21`, "IPage page = await FirstPageLoad.OpenAsync(ctx,").

`VersionHistoryFlowTests` reloads the same way at (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync("). It then asserts with a 5 s budget. It did not fail in CI run 48201007967, so it stays out of scope here. It did fail once later, in CI run 48313602802 on this branch, at the first assertion after that reload: (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("). This branch does not change that test, and the same code passed in CI run 48313429528. Backlog 229 records the failure. <!-- citation-check:ignore: quotes the tree before backlog 229 -->

## User story

As a developer, I want to know why this E2E test failed once so that I can tell a test timing problem from a bug in the profile delete flow.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [x] The cause is named in this item, with evidence. The evidence is a reproduction under load, or the page state read at the failure.
- [x] This item records a decision: a fix, or a decision not to fix with the reason.
- [x] If the decision is a fix, a test or a changed wait covers the cause. The pull request says why the existing tests missed it.

## Out of scope

- Changing other E2E tests that did not fail.

## Notes / dependencies

- Failing run: CI run 48201007967, attempt 1, head 82a40388, job `build-test`.
- Follow-up: backlog 229 covers the other `GotoAsync` reloads and the ADR 0017 check.
- Spec: none — an investigation
- Plan: `docs/superpowers/plans/2026-12-09-profile-delete-reload-wait-plan-227.md`
