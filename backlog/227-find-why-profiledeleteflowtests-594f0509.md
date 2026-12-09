# 227 - Find why ProfileDeleteFlowTests failed once in CI

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

In CI run 48201007967 (attempt 1, head 82a40388), the E2E test `ProfileDeleteFlowTests.DeleteProfile_NamesTheCost_ThenMarksTheItemAfterAReload` failed in the `build-test` job. Playwright waited 5000 ms for the locator `tbody tr:has-text("orphan") .no-profile-chip` to have text, and got "null". The branch changed no .NET code, and later runs of the same branch passed. The cause is not known. It could be a slow reload, a missing wait, or a real bug in the delete flow. First step: reproduce it under load, and read the page state at the failure.

## User story

As a developer, I want to know why this E2E test failed once so that I can tell a test timing problem from a bug in the profile delete flow.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [ ] The cause is named in this item, with evidence. The evidence is a reproduction under load, or the page state read at the failure.
- [ ] This item records a decision: a fix, or a decision not to fix with the reason.
- [ ] If the decision is a fix, a test or a changed wait covers the cause. The pull request says why the existing tests missed it.

## Out of scope

- Changing other E2E tests that did not fail.

## Notes / dependencies

- Failing run: CI run 48201007967, attempt 1, head 82a40388, job `build-test`.
- Spec: none — an investigation
- Plan: none — an investigation
