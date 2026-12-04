# Plan progress - backlog 221

Plan: docs/superpowers/plans/2026-12-03-free-the-test-sql-memory-plan-221.md (frozen in plans 6d8c4e8).

- Task 1: done at 934ec03f. Tests: pass. The new limits case failed first (10 problems), then the lifecycle suite passed with 42 cases and the coverage suite passed. Deferrals: none.
- Task 2: done at 5406f8b2. Tests: pass. The new stop case failed first (16 problems, the command did not exist), then the lifecycle suite passed with 43 cases and the measure-test-modes suite passed. No Stop-AhkFlowTestSqlContainer left in the tree. Deferrals: none.
- Task 3: done at 88baaa2d. Tests: pass. The soak case, the failing-Slice case and the new four-row case failed first; then measure-test-modes and coverage suites passed. A mutation that frees the Lane before the stop failed only the Lane row (held at stop: 1), and the suite passed again once restored. Deferrals: none.
- Task 4: done at b0ae8e49. Tests: pass. The build failed first with CS0117 and the parity case failed first; then the Testcontainers test passed (1), the lifecycle suite passed with 44 cases, and dotnet format found nothing. Mutations: Memory = 0 failed the Testcontainers test (found 0L), and 2561 failed the parity case naming 2560 and 2561. Deferrals: none.
- Task 5: done at 04b81c68. Tests: pass. Release build 0 errors; both measured Integration runs exited 0 with both limits on the container; plain dotnet test of Infrastructure.Tests passed 25 of 25. Record written. Also a29611ed: restart time wording is now 5 to 8 s, reverted in 4902ac85. Deferrals: none.
- Closing: the Task 5 measurement ran again on mains power, because the first one ran on battery. The record now uses it (e6540806): restart 5432 ms, new container 9992 ms, container stopped within 2 s, WSL back within 165 s.
- Closing: final review by a fresh reviewer, verdict ready to merge, 0 Critical, 0 Important, 7 Minor. Stale comments fixed in fe947625. The rest is deferred in the PR.
- Closing: Simplify ran 4 cleanup reviews. Three fixes in 4101a869; the lifecycle suite (44 cases) and the coverage suite passed after them.
- Closing: Verify. The artifacts are the lifecycle, coverage and measure-test-modes suites, the Testcontainers test, and the record in the item.
- Closing: Document. All four acceptance boxes ticked against the record (57054ad4).
- Gate green at f4d4f4b3: Release build 0 errors, dotnet format clean, 75 of 75 PowerShell suites, Coverage passed with every threshold met, git diff --check clean. The first PowerShell run failed only CitationFreshness (one ambiguous moved citation in done/212), fixed in f4d4f4b3.

## Failure edge to 4-execute (2026-12-04)

**Red evidence:**

```
Outside review round 1 of 1c362a8e, two required correctness findings, both CONFIRMED. (1) Get-AhkFlowTestSqlContainerState returns null for any non-zero docker inspect exit, and Stop-AhkFlowReusedTestServer then returns silently, so a daemon error skips the stop with no warning; docker prints 'Error: No such object: <name>' only for a missing container. (2) the state reader's MSSQL_MEMORY_LIMIT_MB match is case-insensitive: 'mssql_memory_limit_mb=2048' -like 'MSSQL_MEMORY_LIMIT_MB=*' returns True (introduced in 4101a869; the old StartsWith returned False).
```

**Recovery task:** R1: the stop warns when docker inspect fails for any reason other than a missing container (switch on Get-AhkFlowTestSqlContainerState, used only by Stop-AhkFlowReusedTestServer), with a daemon-error row in TestSqlContainerLifecycle.Tests.ps1. R2: the SQL Server limit is read case-sensitively (-clike, -creplace), with a lowercase-only entry in the limit case.


- R1 and R2: done at cc77219f. Tests: pass. The new daemon-error row and the lowercase-limit row failed first (7 problems), then the lifecycle suite passed with 44 cases. The stop warning now says "may still hold its memory". Deferrals: none.
- Closing: Simplify. Nothing to simplify: the fix adds one switch and two comparison operators.
- Closing: Verify. The artifact is tests/TestSqlContainerLifecycle.Tests.ps1 (daemon-error row, lowercase-limit shape).
- Closing: Document. All four acceptance boxes stay true. Nothing to document: testing-workflow.md already says a failed stop only warns.
- Gate green at 174cde51: Release build 0 errors, dotnet format clean, 75 of 75 PowerShell suites, Coverage passed with every threshold met, git diff --check clean.

## Failure edge to 4-execute (2026-12-04)

**Red evidence:**

```
Outside review round 2 of a863ba11, one required correctness finding, CONFIRMED. Get-AhkFlowTestSqlContainerState -ThrowOnDockerError treats any inspect failure whose text contains 'No such object' as a missing container. With DOCKER_CONTEXT set to a context named 'No such object', docker exits 1 with 'context "No such object": context not found', and Stop-AhkFlowReusedTestServer prints no warning.
```

**Recovery task:** R3: a failed inspect counts as a missing container only when one output line is exactly 'Error: No such object: <container name>'; the stub's missing shape prints the name, and a new row with the phrase in an unrelated error expects a warning and no docker stop.


- R3: done at 7ed1157f. Tests: pass. The new phrase-elsewhere row failed first (no warning), then the lifecycle suite passed with 44 cases. A real missing container still reads as missing under pwsh and Windows PowerShell 5.1. Deferrals: none.
- Closing: Simplify. Nothing to simplify: one exact-line match replaces one regex.
- Closing: Verify. The artifact is tests/TestSqlContainerLifecycle.Tests.ps1 (phrase-elsewhere row; the missing shape now prints the name as docker does).
- Closing: Document. All four acceptance boxes stay true. Nothing to document.
- Gate green at 9f6090d3: Release build 0 errors, dotnet format clean, 75 of 75 PowerShell suites, Coverage passed with every threshold met, git diff --check clean.
