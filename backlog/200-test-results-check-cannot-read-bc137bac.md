# 200 - Test Results check cannot read a large trx file

## Metadata

- **Epic**: Testing infrastructure
- **Type**: Bug
- **Interfaces**: none (CI)
- **Difficulty**: moderate
- **Stage**: 1-pickup

## Summary

On some pull requests the `Test Results` check reports failure while every test passes. The
reporter cannot read the E2E `.trx` file, because one text node in it is longer than 10 MB.
The E2E hosts write a log line for every HTTP request, and that output grows with every E2E
test that starts the app. This item turns down that request logging in the E2E hosts.

## User story

As a reviewer reading a pull request, I want the `Test Results` check to be green when every
test passes, so that a red check always means a failing test.

## Acceptance criteria

- [ ] The `Test Results` check reads every `.trx` file that CI writes, with no parse error.
- [ ] The root cause, meaning which test writes the long text node, is written into this item.
- [ ] The largest StdOut node in a local E2E `.trx` file is well under 10 MB.
- [ ] The E2E hosts still write `Warning` and higher log lines, so a failing test still shows
  real problems.

## Out of scope

- Changing which checks branch protection requires.
- Changing the reporter, or passing it a larger parse limit.

## Root cause

Issue #455 measured it. A local run of the whole E2E project on 2026-10-18 gave one StdOut
node of 11 081 060 characters and 86 177 lines. It sat on the test
`HotkeysCrudFlowTests.RawBodyInjectingAnotherHotkey_BlocksPreviewGeneration`, because xUnit
put the whole run's console output there.

Most of those lines are `Microsoft.AspNetCore.Hosting.Diagnostics[1]`, `[2]` and
`StaticFileMiddleware[2]`. That `category[event id]` form is the default console logger. The
SPA host builds with `WebApplication.CreateBuilder()` and sets no log filter
(`tests/AHKFlowApp.E2E.Tests/Fixtures/SpaHost.cs:20`, "WebApplicationBuilder builder =
WebApplication.CreateBuilder();"). Each app boot asks for about 1 000 `_framework` files, so
each new E2E test that boots the app adds to the total. PR #453 added one, and that crossed
10 MB.

The check was green again on PRs #484 to #500, with about 4 070 tests. No change to the
logging explains that, so the margin under 10 MB is unknown. The Plan stage measures it again.

## Notes / dependencies

- GitHub issue: #455 (same failure, holds the measurement above).
- Seen on PR #460, at commits `2041cf4b` and `2c082284`. The check title read
  "1 parse errors, 3 799 pass". The annotation said: "Resource limit exceeded: Text node too long,
  try XML_PARSE_HUGE".
- PR #453 at `d1e7c5f7` shows the same error, so the cause is older than PR #460. The push run on
  `main` at `81016936` showed no error.
- The reporter is `EnricoMi/publish-unit-test-result-action/linux@v2` in
  `.github/workflows/ci.yml`. It reads `TestResults/**/*.trx`.
- The required checks are `build-test`, `powershell-suites`, `bicep-lint`,
  `codex-skills-hash-parity`, `repo-invariants` and `shipping-pr-closes-item`. `Test Results` is
  not one of them.
- Taken out of the icebox on 2026-12-03, at the human's request. The fix is small, and it stops
  the error coming back as E2E tests are added.
- Spec: none — moderate, no spec.
- Plan: none — written at the Plan stage.
