# 233 - Upgrade Playwright and unpin the E2E runners

## Metadata

- **Epic**: CI/CD
- **Type**: Chore
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

Three workflow jobs run the E2E tests on `ubuntu-24.04`, because Playwright 1.59.0 cannot install Chromium on Ubuntu 26.04, which `ubuntu-latest` now is. Upgrade `Microsoft.Playwright` to 1.61.0 or later, then move those jobs back to `ubuntu-latest`.

## Evidence

- Backlog 232 pinned two jobs to `ubuntu-24.04`: `build-test-publish` in `deploy-api.yml` and `test` in `release-cli.yml`. Commit 8f666842 had already pinned `build-test` in `ci.yml`.
- The v1.61.0 release note of Playwright reads "Playwright now supports Ubuntu 26.04." Command: `gh api repos/microsoft/playwright/releases/tags/v1.61.0`.
- After backlog 232 merges, `tests/CiBuildTestSteps.Tests.ps1` holds no runner label. It compares every job that runs `dotnet test` with the `runs-on:` of `build-test` in `ci.yml`. So change `ci.yml` first, and the suite fails until the other two jobs match.
- The suite's synthetic `smoke` case uses `runs-on: ubuntu-latest` to prove the runner check can go red. Once `ci.yml` moves to `ubuntu-latest`, give that case another runner. A comment on the case says so. The Claude reviewer of PR #515 (review 6321507646, finding 3) suggested a label built from the real one, such as `"    runs-on: $ciRunner-other"`. That label always differs from the runner of `build-test`, so the case never needs this change again.

## User story

As the maintainer, I want the E2E jobs to run on `ubuntu-latest` again so that CI does not stay on an older runner image after GitHub retires it.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] `Directory.Packages.props` pins `Microsoft.Playwright` at 1.61.0 or later. It pins 1.66.1.
- [x] The `build-test` job of `ci.yml`, the `build-test-publish` job of `deploy-api.yml` and the `test` job of `release-cli.yml` run on `ubuntu-latest`.
- [x] A CI run of the pull request logs `Image: ubuntu-26.04` for `build-test` and passes the E2E project. Commit 83a97432, run 50405983544, job 155520200708: `Total tests: 98`, `Test Run Successful.`

## Out of scope

- Changes to the E2E tests themselves, unless the upgrade needs them.

## Notes / dependencies

- Filed from backlog 232, on 2026-12-13. Start it after backlog 232 merges, with `-BaseRef` on its branch if 232 is still open.
- Proved by run 50405983544: Playwright 1.66.1 installs and starts Chromium on the Ubuntu 26.04 runner without extra system packages. All 98 E2E tests passed there.
- A tag made before this item, up to `v0.1.4`, cannot be packaged again with a manual run of `release-cli.yml`. That run checks out the tag's code, which pins Playwright 1.59.0, but takes `runs-on: ubuntu-latest` from `main`. Its E2E step then fails on Ubuntu 26.04. Every such tag already has its release. Found by the Claude reviewer of PR #517 (review 6422033256, finding 1).
- Spec: none — not designed yet
- Plan: `docs/superpowers/plans/2026-12-18-upgrade-playwright-unpin-e2e-runners-plan-233.md`
