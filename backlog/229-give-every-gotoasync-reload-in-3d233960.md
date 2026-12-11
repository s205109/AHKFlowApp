# 229 - Give every GotoAsync reload in E2E tests a First page load

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

Some E2E tests reload with `page.GotoAsync` and then wait with the Playwright default of 5 s. Backlog 227 fixed this pattern in `ProfileDeleteFlowTests`. A `GotoAsync` to a URL loads a new document, so the app starts again inside that 5 s.

One such reload is (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync("). The ADR 0017 check looks only for `NewPageAsync` (`tests/AHKFlowApp.E2E.Tests/FirstPageLoadAdoptionTests.cs:20`, "private const string BannedCall ="). So it cannot see such a reload.

Decide which reloads to change, and whether the check should catch them.

## Cause

The cause is the one backlog 227 proved for `ProfileDeleteFlowTests`.

- The reload at (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync(") loads a new document. So the whole Blazor WebAssembly app starts again.
- The first assertion after it, at (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("), gives the app start and the data together 5 s.
- Backlog 227 measured that pattern under load. With 4 CPU cores, the old reload missed the 5 s budget 1 time in 60. With 2 cores, it missed 32 times in 60.
- The CI log for this test shows only the timeout. So for this test the cause is the same pattern, not a measured one.

Difficulty is `complex`. The item must judge each reload, and some reloads may rely on browser state that a fresh browser context would lose. It must also decide whether the ADR 0017 rule grows to cover `GotoAsync`.

## Evidence

- This reload has failed once in CI. In run 48313602802 (job `build-test`, head 6d27a25a, branch of pull request #510), `VersionHistoryFlowTests.RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload` failed at the first assertion after the reload: (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("). The message was "Locator expected to be visible", with `Expect "ToBeVisibleAsync" with timeout 5000ms`.
- Pull request #510 does not change that test. The same test code passed in CI run 48313429528, at head 17b1b7db.
- The log shows the timeout only. It does not show whether the app start used up the 5 s.
- On 2026-12-10 the same test also failed on a laptop, in the coverage step of the Gate. It failed twice at b8283a0b, the head of pull request #512. It failed once more at 047bfab2, with the older packages and `NuGetAudit=false`.
- Each local failure stopped at the same assertion, (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:319`, "await Assertions.Expect(page.Locator("). The call log reads `Expect "ToBeVisibleAsync" with timeout 5000ms`, waiting for `.desktop-branch .mud-chip` with the text "Autocorrect". Both saved logs show 97 of 98 E2E tests passed.
- A coverage run at b9860e6f passed this test. That commit has the same test code and the same packages as b8283a0b. So the test fails some of the time, not every time.
- Pull request #512 shipped with this one test named as a Gate exception, tracked by this item.

## User story

As a developer, I want every reload in an E2E test to get the First page load budget so that a slow app start on a loaded runner does not fail a test.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [ ] This item lists every `GotoAsync` call in `tests/AHKFlowApp.E2E.Tests`, with a decision for each: changed to a First page load, or kept with the reason.
- [ ] Every `GotoAsync` the item decides to change opens through `FirstPageLoad.OpenAsync` in a fresh browser context.
- [ ] This item records whether the ADR 0017 check also catches a `GotoAsync` reload, and why.
- [ ] `FirstPageLoadAdoptionTests` fails a test file that calls `.GotoAsync(` or `.ReloadAsync(` and carries no `OpensPagesWithoutDiagnosis` attribute.

## Out of scope

- `ProfileDeleteFlowTests`. Backlog 227 changed it.
- Changing `FirstPageLoad.TimeoutMs` or the default Playwright assertion timeout.

## Notes / dependencies

- Found in backlog 227, pull request #510.
- Spec: `docs/superpowers/specs/2026-12-10-give-every-reload-a-first-page-load-design-229.md`
- Plan: `docs/superpowers/plans/2026-12-10-give-every-reload-a-first-page-load-plan-229.md`
