# 234 - CI test-step suite skips jobs it cannot read

## Metadata

- **Epic**: CI/CD
- **Type**: Fix
- **Interfaces**: none (`tests/CiBuildTestSteps.Tests.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

`tests/CiBuildTestSteps.Tests.ps1` checks every workflow job that runs `dotnet test`. It finds those jobs only in one file extension and one text layout. A job outside them is never checked, and the suite still passes. Make the suite fail when a workflow runs `dotnet test` and the suite finds no job in it.

## Evidence

The Claude reviewer raised both gaps on PR #515 (backlog 232), round 1, review 6321507646. Both were optional, so they were deferred here.

- The suite reads only `.yml` files: (`tests/CiBuildTestSteps.Tests.ps1:329`, "-Filter '*.yml'"). GitHub Actions also runs workflows that end in `.yaml`. Today all nine workflows in `.github/workflows` end in `.yml`. <!-- citation-check:ignore Task 1 replaced this line; checked true at 8cbac38c -->
- A job key must stand alone on its line, at the two-space indent: (`tests/CiBuildTestSteps.Tests.ps1:67`, "(?<name>[A-Za-z0-9_-]+)"). The suite drops only whole-line comments, so a key with a comment after it, as in `  build: # deploy`, is not a job.
- A step must start with `- ` at the six-space indent: (`tests/CiBuildTestSteps.Tests.ps1:89`, "if ($line -match '^      - ') {"). YAML also allows the steps at the same indent as `steps:`. A job written that way has no steps for the suite, so it is not a test job.
- The reviewer ran the suite's own functions on both layouts. Each returned no job, so the suite passed.
- Two texts claim more than the suite does. The suite's header says (`tests/CiBuildTestSteps.Tests.ps1:9`, "suite now finds every job that runs dotnet test"). The testing guide says (`docs/development/testing-workflow.md:312`, "finds every such job in"). Both are true for the three jobs that exist today. <!-- citation-check:ignore Task 2 replaced both cited lines; checked true at 8cbac38c -->

## User story

As the maintainer, I want the CI test-step suite to fail when it cannot read a job that runs `dotnet test`, so that a new workflow cannot skip the E2E rules without anyone noticing.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] The suite reads every workflow in `.github/workflows` that ends in `.yml` or `.yaml`.
- [x] The suite fails for a workflow whose text, without comment lines, calls `dotnet test`, when it finds no test job in that workflow. A case in the suite proves this with each of the two layouts above.
- [x] The suite's header and `docs/development/testing-workflow.md` describe what the suite finds, and nothing more.

## Out of scope

- A full YAML parser. The suite reads text on purpose, because PowerShell ships no YAML parser.
- The runner of the synthetic `smoke` case. Backlog 233 owns it.

## Notes / dependencies

- Filed from backlog 232 at Stage 8, on 2026-12-13. The worktree first stacked on the branch of backlog 232. Backlog 232 merged in PR #515, so on 2026-12-18 the branch moved onto `main` at `edd0a7a0`.
- Spec: none — not designed yet
- Plan: `docs/superpowers/plans/2026-12-18-ci-test-step-suite-fails-on-unread-calls-plan-234.md`
