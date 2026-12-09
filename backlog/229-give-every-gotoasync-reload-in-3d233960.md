# 229 - Give every GotoAsync reload in E2E tests a First page load

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

Some E2E tests reload with `page.GotoAsync` and then wait with the Playwright default of 5 s. Backlog 227 fixed this pattern in `ProfileDeleteFlowTests`. A `GotoAsync` to a URL loads a new document, so the app starts again inside that 5 s.

One such reload is (`tests/AHKFlowApp.E2E.Tests/VersionHistoryFlowTests.cs:313`, "await page.GotoAsync("). The ADR 0017 check looks only for `NewPageAsync` (`tests/AHKFlowApp.E2E.Tests/FirstPageLoadAdoptionTests.cs:20`, "private const string BannedCall = \"NewPageAsync\";"). So it cannot see such a reload.

Decide which reloads to change, and whether the check should catch them.

## User story

As a developer, I want every reload in an E2E test to get the First page load budget so that a slow app start on a loaded runner does not fail a test.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [ ] This item lists every `GotoAsync` call in `tests/AHKFlowApp.E2E.Tests`, with a decision for each: changed to a First page load, or kept with the reason.
- [ ] Every `GotoAsync` the item decides to change opens through `FirstPageLoad.OpenAsync` in a fresh browser context.
- [ ] This item records whether the ADR 0017 check also catches a `GotoAsync` reload, and why.

## Out of scope

- `ProfileDeleteFlowTests`. Backlog 227 changed it.
- Changing `FirstPageLoad.TimeoutMs` or the default Playwright assertion timeout.

## Notes / dependencies

- Found in backlog 227, pull request #510.
- Spec: none — not designed yet
- Plan: none — not planned yet
