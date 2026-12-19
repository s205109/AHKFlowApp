# 235 - Confirm Deploy API on main after backlog 232

## Metadata

- **Epic**: CI/CD
- **Type**: Chore
- **Interfaces**: API
- **Difficulty**: trivial
- **Stage**: 9-ship

## Summary

Backlog 232 fixed the Deploy API test step, but only a run on `main` can prove that a push deploys the API to TEST again. This item holds the two checks that 232 could not observe before its merge.

## Evidence

- These two criteria came from backlog 232 on 2026-12-18. `scripts/take-stage-transition.ps1` refuses Ship while any acceptance box is unticked, and neither box can be true before the merge.
- The merge of PR #515 changes `.github/workflows/deploy-api.yml`, which is one of that workflow's trigger paths. So the merge commit starts a Deploy API run on `main` by itself.
- Read that run with: `gh run list --repo s205109/AHKFlowApp --workflow deploy-api.yml --event push --limit 1`.
- The `Health check` step of the `deploy` job calls the API's `/health` URL. A green `deploy` job therefore proves that `/health` answered.
- Before the merge, Deploy API run 49143819914 from the 232 branch passed `build-test-publish` on `ubuntu-24.04`. Its `migrate-db` failed at `azure/login`, as expected for a branch run.

## User story

As the maintainer, I want proof that a push to `main` deploys the API to TEST again so that I can trust TEST and deploy PROD when I choose.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] The newest Deploy API run on a push to `main` passes all three jobs: `build-test-publish`, `migrate-db` and `deploy`.
- [x] The API's `/health` on TEST answers after that deploy.

## Verification (2026-12-18)

- PR #515 merged at `edd0a7a0`. Deploy API run 50362181203 on that push passed all three jobs.
- `build-test-publish` ran on `ubuntu-24.04`. `E2E tests` passed 98 of 98, and `Other tests` passed with 0 failed.
- The `Health check` step of the `deploy` job passed, so the TEST `/health` URL answered.
- On 2026-12-19 the newest push run on `main` is 50456058231 at `51ac9919`. It passed all three jobs too.

## Out of scope

- Any code change. When the run is red, file a new item with the run id and the failing step.

## Notes / dependencies

- Waits for backlog 232 (PR #515) to merge. Record the run id here when you tick the boxes.
- Spec: none — a records-only check
- Plan: none — a records-only check
