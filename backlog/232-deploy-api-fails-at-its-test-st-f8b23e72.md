# 232 - Deploy API fails at its test step since November

## Metadata

- **Epic**: CI/CD
- **Type**: Fix
- **Interfaces**: API
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

Every Deploy API run on a push to `main` has failed since 2026-11-12. The `dotnet test` step fails in `AHKFlowApp.E2E.Tests`, so the migrate and deploy jobs never run. TEST has had no API deploy since 2026-11-06. A PROD deploy through `workflow_dispatch` runs the same job and would fail the same way.

## Evidence

- The test step runs every test project, the E2E project included: (`.github/workflows/deploy-api.yml:40`, "run: dotnet test --configuration Release --no-build").
- Run 48785115811 (2026-12-11, `main` at `792c67a5`): the E2E tests fail with `System.InvalidOperationException : Playwright browser installation failed (exit 1).` The other test projects pass, for example `Passed! - Failed: 0, Passed: 44` for `AHKFlowApp.Domain.Tests.dll`.
- Last successful run: 42252335138 on 2026-11-06, at `b1bf271c`. First failing run: 43321503749 on 2026-11-12, at `ba020699`. Every push run after it failed. Command: `gh run list --repo s205109/AHKFlowApp --workflow deploy-api.yml --limit 40`.
- `ci.yml` runs the E2E project on its own, before the other test projects. The root cause is not known yet: what changed between `b1bf271c` and `ba020699` has not been checked.
- Found while planning backlog 230.

## User story

As the maintainer, I want a push to `main` to deploy the API to TEST again so that TEST runs the code on `main`, and PROD can be deployed when I choose.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [ ] The newest Deploy API run on a push to `main` passes all three jobs: `build-test-publish`, `migrate-db` and `deploy`.
- [ ] This item names the change that made the test step fail, with the run or commit that shows it.
- [ ] The API's `/health` on TEST answers after that deploy.

## Out of scope

- The .NET runtime version on App Service. Backlog 230 owns it.
- Changes to the E2E tests themselves, unless the root cause is in them.

## Notes / dependencies

- Found in the planning of backlog 230, on 2026-12-11.
- Spec: none — not designed yet
- Plan: none — not planned yet
