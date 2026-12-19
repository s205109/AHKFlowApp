# 232 - Deploy API fails at its test step since November

## Metadata

- **Epic**: CI/CD
- **Type**: Fix
- **Interfaces**: API
- **Difficulty**: moderate
- **Stage**: 9-ship

## Summary

Every Deploy API run on a push to `main` has failed since 2026-11-12. The `dotnet test` step fails in `AHKFlowApp.E2E.Tests`, so the migrate and deploy jobs never run. TEST has had no API deploy since 2026-11-06. A PROD deploy through `workflow_dispatch` runs the same job and would fail the same way.

## Evidence

- The test step runs every test project, the E2E project included: (`.github/workflows/deploy-api.yml:40`, "run: dotnet test --configuration Release --no-build"). <!-- citation-check:ignore old code, Task 2 replaced it -->
- Run 48785115811 (2026-12-11, `main` at `792c67a5`): the E2E tests fail with `System.InvalidOperationException : Playwright browser installation failed (exit 1).` The other test projects pass, for example `Passed! - Failed: 0, Passed: 44` for `AHKFlowApp.Domain.Tests.dll`.
- Last successful run: 42252335138 on 2026-11-06, at `b1bf271c`. First failing run: 43321503749 on 2026-11-12, at `ba020699`. Every push run after it failed. Command: `gh run list --repo s205109/AHKFlowApp --workflow deploy-api.yml --limit 40`.
- `ci.yml` runs the E2E project on its own, before the other test projects. The root cause is under **Root cause** below.
- Found while planning backlog 230.

## Root cause

No commit in this repository broke the step. GitHub changed the runner image behind `ubuntu-latest`.

- The job runs on `ubuntu-latest`: (`.github/workflows/deploy-api.yml:32`, "runs-on: ubuntu-latest"). <!-- citation-check:ignore old code, Task 1 replaced it -->
- Last good run 42252335138 (2026-11-06) logs `Image: ubuntu-24.04`. Its E2E line is `Passed!  - Failed:     0, Passed:    95, Skipped:     0, Total:    95`.
- First failing run 43321503749 (2026-11-12) logs `Image: ubuntu-26.04`, from image release `ubuntu26/20261101.186`. Newest failing run 48785115811 also logs `Image: ubuntu-26.04`, with `Failed!  - Failed:    82, Passed:    16`.
- On Ubuntu 26.04 the E2E fixture cannot install Chromium. The throw comes from (`tests/AHKFlowApp.E2E.Tests/Fixtures/BrowserInstall.cs:29`, "Playwright browser installation failed (exit {exitCode}).").
- Commit 8f666842 fixed the same failure in CI only. Its message reads "ubuntu-latest is 26.04; Playwright has no chromium there, so every E2E test failed." It pinned (`.github/workflows/ci.yml:32`, "runs-on: ubuntu-24.04"), and left `deploy-api.yml` on `ubuntu-latest`. That commit is inside `ba020699`, the first failing push. <!-- citation-check:ignore old code, backlog 233 moved build-test back to ubuntu-latest -->
- Control: CI run 48874878989 (2026-12-11) logs `Image: ubuntu-24.04` for `build-test` and passes the E2E project.
- The same gap is in (`.github/workflows/release-cli.yml:48`, "runs-on: ubuntu-latest"). Its `test` job runs every test project, so the next `v*` tag fails the same way. The last CLI release ran on 2026-05-19, before the image change. <!-- citation-check:ignore old code, Task 1 replaced it -->
- Playwright supports Ubuntu 26.04 only from 1.61.0. This repository pins 1.59.0 (`Directory.Packages.props:68`, "Microsoft.Playwright"). The v1.61.0 release note reads "Playwright now supports Ubuntu 26.04." None of the twelve release notes before it names 26.04. The fixture installs Chromium through (`tests/AHKFlowApp.E2E.Tests/Fixtures/BrowserInstall.cs:26`, "Microsoft.Playwright.Program.Main(").
- A runner pin alone is not enough. From 2026-09-15 to 2026-11-06, still on Ubuntu 24.04, Deploy API ran 46 times on a push, and seven runs failed. Four failed at the test step with one E2E failure each, and the backlog 156 message "The browser reported net::ERR_NETWORK_CHANGED": runs 35267501308, 38429807002, 38650715708 and 39785541859. Each logs `Image: ubuntu-24.04`. The other three failed in `migrate-db`. Backlog 156 fixed that failure in `ci.yml` only, by running the E2E project alone, first.

## Fix

- The `build-test-publish` job of `deploy-api.yml` and the `test` job of `release-cli.yml` run on `ubuntu-24.04`, like `build-test` in `ci.yml`.
- Both jobs run the E2E project alone, in a step of its own, before every other test project, as `ci.yml` does.
- `tests/CiBuildTestSteps.Tests.ps1` now finds every job, in every workflow, that runs `dotnet test`. It checks the runner and the step split of each one. It used to read only `build-test` in `ci.yml`, which is why both fixes reached that job only.
- No run tests the `test` job of `release-cli.yml` before the next `v*` tag. A manual run takes a tag and tests that tag's code, not this branch. Until the next tag, the suite is the only check of that job.
- Backlog 230 (PR #514, merged 2026-12-13) also pinned the release `test` job to `ubuntu-24.04` and split its E2E step. Its E2E step had no `id:`, and its other test step had no `if:`, so a red E2E step skipped the other tests. This branch merged `main` at `8569f056` and kept its own `release-cli.yml`, which the suite requires. Release CLI run 49127227875 for tag `v0.1.4` ran 230's version on `ubuntu-24.04` and passed. So the release gap described under **Root cause** was already closed on `main` before this item merged.

## Verification (2026-12-13)

- Deploy API run 49143819914, started by hand from this branch at `2656b32c`, environment `test`. `build-test-publish` passed on `Image: ubuntu-24.04`. `E2E tests` passed with `Passed: 98, Failed: 0`, and `Other tests` passed. `migrate-db` failed at `azure/login@v2` with `AADSTS700213`, because no federated credential matches a branch run. `deploy` was skipped, so TEST was not touched.
- CI run 49145044201 on the pull request, at the merge commit `a785d954`. Every job passed. `build-test` logs `Image: ubuntu-24.04`, and `Test with coverage` ran and passed. That proves the new `if:` of `ci.yml` with the path filter set to true.
- The Gate ran again on `a785d954` after the merge, and it is green.

## Verification after merge (2026-12-18)

- PR #515 merged at `edd0a7a0`. That push started Deploy API run 50362181203 on `main`.
- All three jobs passed: `build-test-publish`, `migrate-db` and `deploy`.
- `build-test-publish` logs `Image: ubuntu-24.04`. `E2E tests` passed with `Passed: 98, Failed: 0`, and `Other tests` passed with 0 failed.
- The `Health check` step of the `deploy` job passed. It calls the API's `/health` URL on TEST, so `/health` answered after the deploy.

## User story

As the maintainer, I want a push to `main` to deploy the API to TEST again so that TEST runs the code on `main`, and PROD can be deployed when I choose.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] This item names the change that made the test step fail, with the run or commit that shows it.
- [x] The newest Deploy API run on a push to `main` passes all three jobs: `build-test-publish`, `migrate-db` and `deploy`. See "Verification after merge (2026-12-18)".
- [x] The API's `/health` on TEST answers after that deploy. See "Verification after merge (2026-12-18)".

A housekeeping round ticked the last two boxes after the merge, because they could be observed only then.

## Out of scope

- The .NET runtime version on App Service. Backlog 230 owns it.
- Changes to the E2E tests themselves, unless the root cause is in them.

## Notes / dependencies

- Found in the planning of backlog 230, on 2026-12-11.
- Follow-up: backlog 233 upgrades `Microsoft.Playwright` to 1.61.0 or later, then moves the three pinned jobs back to `ubuntu-latest`. It is filed on the branch `fix/wt-upgrade-playwright-and-unpin-th-73e0902d`.
- Spec: none — not designed yet
- Plan: `docs/superpowers/plans/2026-12-13-run-e2e-jobs-on-ubuntu-24-04-plan-232.md`
