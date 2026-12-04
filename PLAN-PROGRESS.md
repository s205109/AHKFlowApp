# Plan progress - backlog 221

Plan: docs/superpowers/plans/2026-12-03-free-the-test-sql-memory-plan-221.md (frozen in plans 6d8c4e8).

- Task 1: done at 934ec03f. Tests: pass. The new limits case failed first (10 problems), then the lifecycle suite passed with 42 cases and the coverage suite passed. Deferrals: none.
- Task 2: done at 5406f8b2. Tests: pass. The new stop case failed first (16 problems, the command did not exist), then the lifecycle suite passed with 43 cases and the measure-test-modes suite passed. No Stop-AhkFlowTestSqlContainer left in the tree. Deferrals: none.
- Task 3: done at 88baaa2d. Tests: pass. The soak case, the failing-Slice case and the new four-row case failed first; then measure-test-modes and coverage suites passed. A mutation that frees the Lane before the stop failed only the Lane row (held at stop: 1), and the suite passed again once restored. Deferrals: none.
- Task 4: done at b0ae8e49. Tests: pass. The build failed first with CS0117 and the parity case failed first; then the Testcontainers test passed (1), the lifecycle suite passed with 44 cases, and dotnet format found nothing. Mutations: Memory = 0 failed the Testcontainers test (found 0L), and 2561 failed the parity case naming 2560 and 2561. Deferrals: none.
- Task 5: done at 04b81c68. Tests: pass. Release build 0 errors; both measured Integration runs exited 0 with both limits on the container; plain dotnet test of Infrastructure.Tests passed 25 of 25. Record written. Also a29611ed: restart time wording is now 5 to 8 s. Deferrals: none.
