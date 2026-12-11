# 229 - Give every GotoAsync reload in E2E tests a First page load

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 8-review

## Summary

Some E2E tests reload with `page.GotoAsync` and then wait with the Playwright default of 5 s. Backlog 227 fixed this pattern in `ProfileDeleteFlowTests`. A `GotoAsync` to a URL loads a new document, so the app starts again inside that 5 s.

One such reload is (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync("). The ADR 0017 check looks only for `NewPageAsync` (`tests/AHKFlowApp.E2E.Tests/FirstPageLoadAdoptionTests.cs:20`, "private const string BannedCall ="). So it cannot see such a reload. <!-- citation-check:ignore: quotes the tree before backlog 229 -->

Decide which reloads to change, and whether the check should catch them.

## Cause

The cause is the one backlog 227 proved for `ProfileDeleteFlowTests`.

- The reload at (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync(") loads a new document. So the whole Blazor WebAssembly app starts again. <!-- citation-check:ignore: quotes the tree before backlog 229 -->
- The first assertion after it, at (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("), gives the app start and the data together 5 s. <!-- citation-check:ignore: quotes the tree before backlog 229 -->
- Backlog 227 measured that pattern under load. With 4 CPU cores, the old reload missed the 5 s budget 1 time in 60. With 2 cores, it missed 32 times in 60.
- The CI log for this test shows only the timeout. So for this test the cause is the same pattern, not a measured one.

Difficulty is `complex`. The item must judge each reload, and some reloads may rely on browser state that a fresh browser context would lose. It must also decide whether the ADR 0017 rule grows to cover `GotoAsync`.

## Evidence

- This reload has failed once in CI. In run 48313602802 (job `build-test`, head 6d27a25a, branch of pull request #510), `VersionHistoryFlowTests.RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload` failed at the first assertion after the reload: (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("). The message was "Locator expected to be visible", with `Expect "ToBeVisibleAsync" with timeout 5000ms`. <!-- citation-check:ignore: quotes the tree before backlog 229 -->
- Pull request #510 does not change that test. The same test code passed in CI run 48313429528, at head 17b1b7db.
- The log shows the timeout only. It does not show whether the app start used up the 5 s.
- On 2026-12-10 the same test also failed on a laptop, in the coverage step of the Gate. It failed twice at b8283a0b, the head of pull request #512. It failed once more at 047bfab2, with the older packages and `NuGetAudit=false`.
- Each local failure stopped at the same assertion, (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("). The call log reads `Expect "ToBeVisibleAsync" with timeout 5000ms`, waiting for `.desktop-branch .mud-chip` with the text "Autocorrect". Both saved logs show 97 of 98 E2E tests passed. <!-- citation-check:ignore: quotes the tree before backlog 229 -->
- A coverage run at b9860e6f passed this test. That commit has the same test code and the same packages as b8283a0b. So the test fails some of the time, not every time.
- Pull request #512 shipped with this one test named as a Gate exception, tracked by this item.

### Load probe on the reload that failed (2026-12-11)

The probe repeated the restore and the reload of `RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload` in all four E2E collections at the same time, 15 times each, with coverage collected as in CI. Each iteration ran the old path, a `GotoAsync` on the restoring page, and the new path, a reopen in a fresh context exactly as the committed test does it. The pass rule was fixed before any run: at each CPU setting, 60 completed new-path attempts, 0 helper failures, and 0 misses of the 5 s chip budget.

| | 4 cores (mask `F`) | 2 cores (mask `3`) |
|---|---|---|
| New path: completed / helper failures / 5 s misses | 60 / 0 / 0 | 60 / 0 / 0 |
| New path: chip after `OpenAsync` returned, median / worst | 220 ms / 1255 ms | 226 ms / 598 ms |
| New path: `OpenAsync` time, median / worst | 5890 ms / 9118 ms | 9522 ms / 15473 ms |
| Old path: 5 s misses | 9 of 60 | 41 of 60 |
| Old path: chip never came | 0 | 0 |

So the old reload misses the 5 s budget under load, as backlog 227 found for its test. Zero new-path misses means none were seen under these conditions, and nothing more.

Both runs ran between one pair of condition checks:

- Before: `Done: on mains power (battery status 2); CPU 11.4 % average over 7 samples in 10.4 s, limit 20 %; top process names by CPU during the sample, of those still running: sysdata_7f2c1a.bin 0.7 %, pwsh 0.5 %, audiodg 0.4 %, VBCSCompiler 0.3 %, claude 0.2 %; commit charge 19.5 of 40.2 GB; free memory 11.6 GB; 6 claude processes; power scheme Balanced. Start time: 2026-12-11T07:48:50.2748522+00:00`
- After: `Done: no power source change since 2026-12-11T07:48:50.2748522+00:00; on mains power (battery status 2); CPU 9 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: pwsh 0.4 %, claude 0.3 %, WindowsTerminal 0.2 %, logioptionsplus_agent 0.1 %, explorer 0.1 %; commit charge 20.8 of 40.2 GB; free memory 10.6 GB; 13 claude processes; power scheme Balanced.`

The E2E slice took 89.02 s before the change and 92.18 s after it, one run each between condition checks. The after run took 3.16 s longer. One run each does not show what caused the difference.

## Decision

Every `GotoAsync` call in `tests/AHKFlowApp.E2E.Tests`, as it stood before this change. There were 18 call sites. The 10 reload call sites became 11 reopens, because the helper at `ShortcutWarningFlowTests.cs:341` had two callers. One call went with its unused overload. Seven calls stay. <!-- citation-check:ignore: quotes the tree before backlog 229 -->

| Call | Decision |
|---|---|
| `Fixtures/FirstPageLoad.cs:122` | Keep. It is the helper itself. |
| `NoProfileNoticeFlowTests.cs:56` | Reopen with `DesktopViewport`. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `ProfileScriptDownloadFlowTests.cs:29` | Reopen. The download is read inside the new context. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `RawHotstringFlowTests.cs:126` | Reopen with `PhoneViewport`. The download is read inside the new context. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `ShortcutWarningFlowTests.cs:250` | Reopen. The route moves to the new context. No API path is awaited, because the route holds the profiles response until after the click. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `ShortcutWarningFlowTests.cs:315` | Remove. Its overload had no caller. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `ShortcutWarningFlowTests.cs:341` | Reopen, for both callers. The ignore test now waits for the known-shortcuts response through `OpenAsync`. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `VersionHistoryFlowTests.cs:55`, `:62`, `:68` | Reopen. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `VersionHistoryFlowTests.cs:120` | Reopen. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `VersionHistoryFlowTests.cs:313` | Reopen, and wait for the hotstrings and categories responses. This is the reload that failed in CI. | <!-- citation-check:ignore: quotes the tree before backlog 229 -->
| `BootFailureFlowTests.cs`, lines 33, 54, 80, 136, 165 and 220 | Keep. The class breaks the boot on purpose and carries the exemption. |

The ADR 0017 check now bans `.GotoAsync(` and `.ReloadAsync(` in their call form, next to `.NewPageAsync(`: (`tests/AHKFlowApp.E2E.Tests/FirstPageLoadAdoptionTests.cs:23`, "private static readonly string[] BannedCalls ="). A reload is a First page load that skipped the diagnosis, so the same rule covers it.

## User story

As a developer, I want every reload in an E2E test to get the First page load budget so that a slow app start on a loaded runner does not fail a test.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] This item lists every `GotoAsync` call in `tests/AHKFlowApp.E2E.Tests`, with a decision for each: changed to a First page load, or kept with the reason.
- [x] Every `GotoAsync` the item decides to change opens through `FirstPageLoad.OpenAsync` in a fresh browser context.
- [x] This item records whether the ADR 0017 check also catches a `GotoAsync` reload, and why.
- [x] `FirstPageLoadAdoptionTests` fails a test file that calls `.GotoAsync(` or `.ReloadAsync(` and carries no `OpensPagesWithoutDiagnosis` attribute.

## Out of scope

- `ProfileDeleteFlowTests`. Backlog 227 changed it.
- Changing `FirstPageLoad.TimeoutMs` or the default Playwright assertion timeout.

## Notes / dependencies

- Found in backlog 227, pull request #510.
- Spec: `docs/superpowers/specs/2026-12-10-give-every-reload-a-first-page-load-design-229.md`
- Plan: `docs/superpowers/plans/2026-12-10-give-every-reload-a-first-page-load-plan-229.md`
