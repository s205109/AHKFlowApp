# Plan progress: backlog 234

Plan: `docs/superpowers/plans/2026-12-18-ci-test-step-suite-fails-on-unread-calls-plan-234.md`

- Task 1 (reads .yaml workflows): done at ba566796. Tests: `CiBuildTestSteps.Tests.ps1` failed first with `Get-WorkflowFile` not recognized, then passed. Deferrals: none.
- Task 2 (fails on unread dotnet test calls): done at 13e65161. Tests: `CiBuildTestSteps.Tests.ps1` failed first with `Get-UnreadTestCallProblem` not recognized; then `$keyComment`, `$mixed` and `$echoed` failed as planned; then only `$echoed` after the job boundary fix; then passed after the test-step rule. Deferrals: none.
- Simplify: done at ca7d602e. `Get-JobRunner` now ends a job with the same rule as `Get-JobStep`, `'^\s{0,2}\S'`. Skipped: merging `Test-UnreadCase` into `Test-MutationCase` (needs a scriptblock parameter), and parsing each workflow once per job (nine small files, suite runs in about 1 s).
- Verify: the artifact is `tests/CiBuildTestSteps.Tests.ps1`. Each new case failed first for its named reason, then passed after its own fix; the real-file check stays green on all nine workflows. Regressions prevented: a job in a layout the suite cannot read, and a step that names `dotnet test` without running it. CI runs the suite on Windows and Linux.
- Document: the three acceptance boxes are ticked. The suite header and `docs/development/testing-workflow.md` were rewritten in Task 2. Nothing else to document: `CHANGELOG.md` lists user-facing changes only.

## Failure edge to 4-execute (2026-12-19)

**Red evidence:**

```
Get-ChildItem -LiteralPath <folder> -File, folder holds a.yml, .d.yaml, e.yml (Hidden attribute), on Windows: without -Force: .d.yaml,a.yml   with -Force: .d.yaml,a.yml,e.yml
```

**Recovery task:** R1: Get-WorkflowFile lists hidden workflow files. Add a hidden workflow to the .yaml listing case (red), then add -Force to Get-ChildItem in Get-WorkflowFile (green).

- R1 (hidden workflow files): done at f8953721. Tests: `CiBuildTestSteps.Tests.ps1` failed first with "Got: a.yml, b.yaml" (the hidden `.d.yaml` missing), then passed after `-Force`. Deferrals: none.
- Closing steps for R1. Simplify: nothing to simplify, one switch and one test file. Verify: the suite is the artifact; it prevents a hidden workflow from skipping every check. Document: the suite header and the testing guide already say "every workflow" that ends in `.yml` or `.yaml`, which is now true; no change.
