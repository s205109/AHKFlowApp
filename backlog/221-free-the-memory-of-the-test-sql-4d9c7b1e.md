# 221 - Free the memory of the test SQL container

## Metadata

- **Epic**: Development process
- **Type**: Tooling
- **Interfaces**: none (`scripts/test-sql-container.common.ps1`, `scripts/test-fast.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

After a test run, the checkout's shared SQL Server test container keeps running and holds about
2.1 GB in WSL. By design, every checkout and worktree that ran its tests has its own. The
container also has no memory limit of its own. This item makes an idle test container hold less
memory, or none, and keeps the next run fast.

## User story

As the developer who runs several agents in worktrees on one laptop, I want idle test SQL
containers to give their memory back, so that a test VM or a second test suite can start without
running out of memory.

## Acceptance criteria

- [ ] A record in this item names the chosen approach. It states the memory that an idle test
      SQL container holds in WSL before and after the change, measured as in the Notes.
- [ ] A checkout's test SQL container that no run uses gives its memory back within a time that
      the record names.
- [ ] The record says whether the test SQL containers get a memory limit, and why. This covers
      the shared container of `scripts/test-fast.ps1` and the container of `Testcontainers.MsSql`.
      When a container gets a limit, `docker inspect` shows that limit on it, and an Integration
      run passes with it.
- [ ] The record states the start time of the SQL Server in a second Integration run, before and
      after the change.

## Out of scope

- The WSL memory limit of the two laptops that `windows-provisioning` sets up, the M16HE and the
  M16VY. Backlog 138 of `windows-provisioning` sets it: 10 GB on the M16HE and 12 GB on the M16VY.
- The `dotnet` build servers. The watch in the Notes shows that they stop by themselves.
- The SQL Server of `docker-compose.yml`.
- The throwaway container that `-Ephemeral` builds. Its caller removes it after the run
  (`scripts/test-sql-container.common.ps1:537`, "It removes the throwaway container it built with").
- The memory that the container of `Testcontainers.MsSql` holds after a plain `dotnet test`. The
  fixture disposes of that container at the end of the run
  (`tests/AHKFlowApp.TestUtilities/Fixtures/SqlContainerFixture.cs:50`, "await _container.DisposeAsync();").
  Its memory limit during a run is part of the third criterion, because `dotnet test` is the way
  to run all tests
  (`AGENTS.md:23`, "dotnet test --configuration Release --no-build --verbosity normal").

## Notes / dependencies

- Filed from a session about memory on Bart's laptop BARTM16, on 26 November 2026. BARTM16 is the
  build PC in `windows-provisioning`. There, Windows Terminal or Claude sometimes runs out of
  memory when a VM or a test suite starts.
- Measured on BARTM16 at commit `734149c3` of `main`, during one run of
  `scripts/test-fast.ps1 -Mode Integration` (713 tests, 1.1 minutes):
  - WSL (`vmmemWSL`) grew from 0.8 GB to 3.7 GB.
  - The container `ahkflowapp_d54210af-testsql` reached 1.76 GB during the run.
  - The `dotnet` processes reached 1.56 GB.
  - The commit charge of Windows grew from 23.8 GB to 29.4 GB.
- Limits of that measurement: it is one run of one checkout. Commit `734149c3` was 27 commits
  behind `origin/main` at the time, and those commits could change the test container. Other
  Claude sessions ran on BARTM16 at the same time, and their memory is in the numbers. The script
  took a sample about every 3.5 seconds, so it can miss a short peak.
- No start time of a second run is measured yet. The measured run built a new container, and its
  log says: Shared SQL test container started in 9276.889 ms. The word "started" means a new
  container, and "reused" means one that was already there
  (`scripts/test-fast.ps1:519`, "$sharedSqlVerb = if ($sharedSqlContainer.Reused) { 'reused' } else { 'started' }").
  A stopped container that a run starts again also counts as reused
  (`scripts/test-sql-container.common.ps1:442`, "$reused = $true").
  So the start of a stopped container is not measured either. Measure the start time with the
  current code, before you change it.
- Watched for 20 minutes after that run, with a sample every 30 seconds:
  - The watch started at 14:43:31, about 8.5 minutes after the run ended. No sample covers the
    7.5 minutes before it.
  - `VBCSCompiler` (0.24 GB) stopped by itself about 10 minutes after the run.
  - The 15 MSBuild worker nodes (0.82 GB) stopped by themselves about 15 minutes after the run.
  - The idle container held 2245 MB at the start of the watch, more than its 1.76 GB during the
    run. So 1.76 GB is not its peak. It kept 2.1 to 2.2 GB for the first 10 minutes of the watch,
    until `docker stop`.
  - WSL held 3.47 GB at the start of the watch. About 2 minutes later, WSL was at about 2.9 GB,
    and its Linux cache had fallen from 817 MB to about 230 MB. By the end of the idle phase, the
    cache was about 170 MB. BARTM16 runs WSL with `autoMemoryReclaim=gradual`.
  - After `docker stop`, WSL fell from 3.1 GB to 0.9 GB within one minute. The commit charge fell
    by about 2 GB.
- The container keeps running on purpose. The comment on `-FreshSql` says that a second run then
  starts in about a second instead of sixteen
  (`scripts/test-fast.ps1:23`, "one left, which is what makes a second run start in about a second instead of sixteen.").
  A run starts a stopped container again
  (`scripts/test-sql-container.common.ps1:247`, "$output = & docker start $ContainerName 2>&1").
- SQL Server on Linux takes up to 80% of the memory that it sees, unless `memory.memorylimitmb`
  or `MSSQL_MEMORY_LIMIT_MB` says otherwise. It needs at least 2 GB to start. Microsoft
  recommends a Docker memory limit with headroom, and `MSSQL_MEMORY_LIMIT_MB` below it:
  <https://learn.microsoft.com/sql/linux/configure/performance-best-practices-sql-server-memory>
  and <https://learn.microsoft.com/sql/linux/install-upgrade/setup>.
- Approaches to weigh: a Docker memory limit with `MSSQL_MEMORY_LIMIT_MB`; a stop at the end of
  each run; a stop after a time without runs. A stop frees the memory of an idle container, but it
  sets no limit while a run uses it. The ownership check refuses to share one container between
  checkouts
  (`scripts/test-sql-container.common.ps1:180`, "if ($State.Project -ne $ComposeProject) {").
- Spec: `docs/superpowers/specs/2026-12-03-free-the-test-sql-memory-design-221.md`
- Plan: `docs/superpowers/plans/2026-12-03-free-the-test-sql-memory-plan-221.md`

## Record

Measured on BARTM16 on 3 December 2026, from 23:14 to 23:25, at commit `d77c8f2c` of this branch,
after the change. Docker Desktop 28.5.1. Other Claude sessions ran at the same time: the commit
charge of Windows was about 25.5 GB before the runs, against 18.1 GB in the spec's measurement.

### The approach

The spec `docs/superpowers/specs/2026-12-03-free-the-test-sql-memory-design-221.md` chose it.

- D1. A run stops its checkout's Reused test server before it releases the test-run lock.
  `scripts/test-fast.ps1`, `scripts/run-coverage.ps1` and the soak of
  `scripts/measure-test-modes.ps1` call `Stop-AhkFlowReusedTestServer` in their `finally` blocks.
  It runs the ownership check, stops the container by its ID, and only warns when it cannot. The
  container stays, with its warm schema, and the next run starts it again.
- D2 and D3. Every test SQL container gets two memory limits: a Docker limit of 2560 MiB, and
  `MSSQL_MEMORY_LIMIT_MB=2048` for SQL Server.

### Idle memory, before and after

- Before, from the spec: an idle container held 1.40 to 1.77 GiB, and WSL held 2.6 to 4.3 GB.
- After: an idle container is stopped and holds no memory. The sampler read `container=stopped`
  in every sample of the 180 s after each run. WSL held 1070 to 1158 MB at the end of each idle
  period.

### How long the memory takes to come back

The sampler `.superpowers/221-measure/sample-memory.ps1` wrote 103 samples, one every 5 to 7 s.
None read `vmmemWSL=unavailable`, so every sample counts.

- The base level is 890 MB: the median `vmmemWSL` of the 11 samples from 23:15:15 to 23:16:10,
  in the 60 s before the `run 1` mark at 23:16:14. A level of 1090 MB or less counts as
  recovered.
- Run 1 builds the container. It exited 0 at 23:18:09.
  - The container: the first sample after the exit, at 23:18:13, read `container=stopped`. That
    is 4 s after the exit.
  - WSL: 3645 MB at the exit, and 1158 MB at the last idle sample, 23:21:07. It fell by 2487 MB.
    The first sample at 1090 MB or less was 1087 MB at 23:20:55, 166 s after the exit.
- Run 2 starts the stopped server again. It exited 0 at 23:22:29.
  - The container: the sample at 23:22:30 read `container=stopped`. That is 1 s after the exit.
  - WSL: 3518 MB at the exit, and 1070 MB at the last idle sample, 23:25:28. It fell by 2448 MB.
    The first sample at 1090 MB or less was 1025 MB at 23:25:17, 168 s after the exit.

So the container gives its memory back within 5 s after a run ends. WSL gives it back to Windows
within 170 s. It first stays near 2.8 GB for about 100 s, and then falls in steps. BARTM16 runs
WSL with `autoMemoryReclaim=gradual`. In the spec's measurement, WSL fell within 40 s after a
`docker stop` on a machine with less other load. This record does not explain the difference.

### The memory limits

Both kinds of test SQL container get both limits.

- Why: SQL Server on Linux takes up to 80 percent of the memory it sees. SQL Server 2022 CU14 on
  cgroup v2 does not size itself to the Docker limit, so it needs `MSSQL_MEMORY_LIMIT_MB` as well
  (D2). 2048 MB is the minimum that Microsoft supports, and the Docker limit of 2560 MiB leaves
  about 20 percent above it (D3).
- The shared container of `scripts/test-fast.ps1`: after each run, `docker inspect` printed
  `inspect: false memory=2684354560 MSSQL_MEMORY_LIMIT_MB=2048`. 2684354560 bytes is 2560 MiB.
  During the runs the container used at most 1.545 GiB of its 2.5 GiB.
- The container of `Testcontainers.MsSql`: `SqlContainerFixture.CreateContainer` gives it the same
  two limits. `SqlContainerFixtureTests.CreateContainer_WhenStarted_CarriesBothMemoryLimits`
  starts it and reads both limits back from `docker inspect`, and it passed.
- With the limits, both Integration runs passed, and a plain
  `dotnet test tests/AHKFlowApp.Infrastructure.Tests --configuration Release --no-build`, with
  `AHKFLOW_TEST_SQL_CONNECTION_STRING` empty, passed 25 of 25 tests.

### The SQL Server start time of a second Integration run

- Before, from the spec: 440.566 ms, with the server still running.
- After: 7680.293 ms, from a stopped server. Run 2 printed
  `Shared SQL test container reused in 7680.293 ms`.
- For comparison: the spec measured 5344.712 ms to start a stopped container without the limits.
  Run 1 built a new container in 15704.955 ms, and the spec's run 1 took 10258.742 ms.

Run 1 also printed a warning that it could not save its progress timings, because a file could
not be replaced. The run still exited 0. The warning comes from the progress module, which this
item did not change.
