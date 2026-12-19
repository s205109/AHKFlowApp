# Local testing workflow

Use the fastest test slice that still covers the code you changed. The pre-push hook runs an incremental build plus the fast slice automatically, and skips both when the branch changed no path outside `.github/code-paths-filter.yml`; run the full coverage gate yourself before you mark a PR **ready** (CI enforces it on every PR with at least one changed path that `.github/code-paths-filter.yml` does not exclude).

This file is the single source for which tests to run and when. Other docs link here rather than restating commands.

## Housekeeping worktree

For small, unrelated doc or config tweaks — backlog notes, minor rule edits, one-off cleanups — that don't warrant their own branch, keep one long-lived worktree open, e.g. `chore/wt-backlog-housekeeping`. Commit each change to it immediately, as its own commit, so it shows up in git history right away — don't leave it staged or uncommitted. Don't open a PR after every commit. Once the branch holds a few of these, open the PR and start a fresh housekeeping worktree for the next round. If one change **grows in importance**, it does not close the round: it leaves the round and becomes tracked work of its own. See [`workflow.md`](workflow.md#stage-4-execute) for that route — publishing non-trivial work inside the housekeeping PR skips its whole tracked workflow.

<a id="canonical-pre-pr-gate"></a>

## The Gate — run it before you mark a PR ready

Five steps, in order. Nothing else counts as the gate.

**When it runs.** A draft pull request opens at Pickup, before any of this work exists, so
this is not a gate on *creating* a pull request. It gates the pull request going **ready**:
it runs at the end of [Execute](workflow.md#stage-4-execute) and must be green before
[Ship](workflow.md#stage-9-ship) flips the PR out of draft. The anchor above keeps the old
`#canonical-pre-pr-gate` link working; the name changed, the target did not.

```bash
dotnet build AHKFlowApp.slnx --configuration Release
dotnet format AHKFlowApp.slnx --verify-no-changes
pwsh .\scripts\test-fast.ps1 -Mode PowerShell
pwsh .\scripts\test-fast.ps1 -Mode Coverage
git diff --check main...HEAD
```

Pass the `<base>...HEAD` range to `git diff --check`. The bare form inspects only uncommitted work, so on a clean branch it passes without ever looking at the commits you are about to propose. Run the bare form as well if you have changes still in flight.

`<base>` is `main` for ordinary work, but **not for a stacked PR**. Stacked work branches from another open branch via `-BaseRef`, and `main...HEAD` would then include the prerequisite branch's commits — failing your PR on someone else's whitespace. Read the real base and use it:

```bash
gh pr view --json baseRefName -q .baseRefName
git diff --check "$(gh pr view --json baseRefName -q .baseRefName)...HEAD"
```

**Gate evidence at Review.** Review does not run the Gate again by default. It checks that the
Gate that ended Execute still holds for the final revision:

1. Read the revision that Execute's transition note names, as in `Gate green at <sha>`. For a
   housekeeping round, read the `Gate green at <sha>` line in its pull request body instead.
2. List the paths changed since then: `git diff --no-renames --name-only <revision>..HEAD`.
   Keep `--no-renames`. Without it, git prints only the new path of a renamed file, so moving
   `src/Foo.cs` to `docs/Foo.md` would hide the lost `.cs` file.
3. Then take the first tier that fits:
   - Only `PLAN-PROGRESS.md` and the item file changed: nothing runs again.
   - A changed path is on the `coverage-tooling` list in `.github/code-paths-filter.yml`, or
     no pattern in that file excludes it: run the whole Gate.
   - Every other case, where each changed path is excluded: run
     `pwsh .\scripts\test-fast.ps1 -Mode PowerShell`, which reuses each unchanged Suite, and
     `git diff --check <base>...HEAD`.

**The coverage slice skips itself when it cannot measure anything.** Run the same command either
way. `-Mode Coverage` compares your branch against its base and skips when **every** changed file
matches one of the patterns in [`.github/code-paths-filter.yml`](../../.github/code-paths-filter.yml):
lowercase `.md` anywhere, anything under `docs/`, `.claude/`, `.githooks/`, `.agents/`,
`.github/skills/`, `plugins/` or `.codex/`, any `.ps1` under `scripts/`, any `.ps1` or `.json`
directly in `tests/`, and any `.toml` file. One file outside that list and the slice runs in full.

The list is a deny-list, so read it that way round: the slice runs for any path nobody excluded,
not only for a path the build compiles. A `.cs` file and a `.csproj` run it, and so do
`.github/workflows/ci.yml`, `.github/code-paths-filter.yml`, `Directory.Packages.props`, and
`scripts/ci/check-coverage-thresholds.py`. None of those last four compile. A pattern nobody
wrote costs a few minutes; it never costs coverage.

Renames count as two paths. Moving `src/Foo.cs` to `docs/Foo.md` still runs the slice, because the
build lost a file. Matching is case-sensitive: `scripts/Thing.PS1` is not `scripts/Thing.ps1`, and
`README.MD` is not `README.md`. Only lowercase `.md` is excluded.

The same file lists fifteen scripts under `coverage-tooling`. Changing one of those runs the slice
even though the patterns above exclude it, because the coverage step is the only local check that
runs `run-coverage.ps1` and what it loads.

A skip prints the base ref, every changed file, and the pattern that excluded it, so a green Gate
never looks like it checked more than it did. Pass `-Force` to run the slice anyway. When the
check itself cannot decide, it says so and runs the slice.

`ci.yml` reads the `code` patterns from that same file, so the two cannot drift apart. CI ignores
`coverage-tooling`, and that is correct rather than a gap: CI never runs `run-coverage.ps1`. Its
coverage steps are plain `dotnet test` calls. So on those fifteen paths this Gate is stricter than
CI, and never looser.

Then verify the change actually works — see **Verification After Implementation** in [`AGENTS.md`](../../AGENTS.md). A green gate proves nothing regressed; it does not prove the new behavior happened.

CI enforces the same build, format, and coverage-threshold steps, and it decides whether to run
them from the same file the local slice reads, `.github/code-paths-filter.yml`. On a pull request
whose changed files all match those patterns, the `build-test` job still starts, but every one of
its .NET steps is skipped — build, test, coverage, thresholds, and the format check are all
guarded by the `dorny/paths-filter` step in `ci.yml`. Nothing in those steps can fail on a diff
the filter excluded in full.

Two things still run on such a pull request. The changelog check
(`scripts/ci/generate-changelog-json.ps1 -Check`) sits above that filter in `build-test`, so it
runs on every pull request. And the Suite shard jobs, `powershell-suites`,
`codex-skills-hash-parity` and `bicep-lint` carry no filter at all, so they run on every pull
request too. Nothing checks the .NET side of such a branch, which makes this local gate matter more there, not less. The
pre-push hook is a faster subset (incremental build + fast slice,
`scripts/pre-push-quick-checks.ps1`), not this gate.

On a branch with no Code change the hook skips both and prints the same report the coverage slice
prints. The record checks always run.

The hook reads the same decision the coverage slice reads, so the `coverage-tooling` exception
applies to it too. A branch that changed only one of those fifteen scripts still builds and runs
the fast slice locally, while CI skips its .NET steps. That is the intended direction: the hook is
stricter than CI on those paths, and never looser.

### Gate reuse

The Gate's PowerShell step can skip a Suite that already passed on exactly the same inputs.
Backlog 188 added this. Only PowerShell Suites are reused, and only the ones whose manifest entry
in `tests/powershell-suites.json` says `"reuse": { "eligible": true }`. The build, the format
check and the coverage slice always run.

A Suite's result is reused only when nothing it depends on has changed. The runner lists every
file the Suite reads, plus its `extraInputs`, and every file the runner itself reads. It hashes
them together with the job, the platform, the Lane role, and the pwsh, dotnet and git versions.
When it finds evidence of a pass under that key, it prints `REUSED <name>` and does not run the
Suite. The results table shows the Suite as `reused`. When the runner cannot follow a file the
Suite loads, the Suite runs.

Evidence lives in `TestResults/gate-evidence/`, one folder per Suite. Git ignores `TestResults/`,
so evidence never leaves your worktree. Delete the folder to clear it. Set
`AHKFLOW_GATE_EVIDENCE_ROOT` to keep it somewhere else.

Every `pwsh .\scripts\test-fast.ps1 -Mode PowerShell` run counts as a Gate run, whether or not it
is part of a full Gate. It reuses evidence, checks the Suite time budgets, and appends one line to
`TestResults/gate-log.jsonl`. The line names the Suites that ran and the Suites that were reused,
and how long the step took. A direct `pwsh .\scripts\run-powershell-suites.ps1` run does none of
that.

To run every Suite anyway, switch reuse off for the session:

```powershell
$env:AHKFLOW_GATE_REUSE = 'off'
```

CI never reuses. Inside GitHub Actions the runner prints `Gate evidence: off (GitHub Actions)` and
runs every Suite.

### Suite time budget

Each Suite's `baselineSeconds` in `tests/powershell-suites.json` is its time budget. In a Gate
run, a Suite that takes more than 1.3 times its budget prints a line like this:

```text
BUDGET WatchTask.Tests.ps1: 61.2 s against a budget of 44.3 s (+38 %)
```

A budget under 5 seconds, or a null one, never warns. A reused Suite took no time, so it never
warns. CI checks no budget. A warning never fails the run. The Gate log line names the Suites that
warned, under `budgetWarnings`.

When the same Suite warns in two runs in a row that executed it, the runner suggests an audit:

```text
These Suites ran over budget in two runs in a row: WatchTask.Tests.ps1. To audit them, type in Claude Code: Run /test-audit on WatchTask.Tests.ps1
```

The audit never starts by itself. `docs/development/test-audit-workflow.md` describes it. The
runner keeps the count in `TestResults/progress/budget-streak.json`. A run that executes the Suite
without a warning sets its count back to 0.

When a Suite is slower for a good reason, accept the new time: change its `baselineSeconds` in a
commit whose message says why.

## Fast inner loop

```bash
pwsh .\scripts\test-fast.ps1 -Mode Fast
```

That builds the solution once, then runs all five Fast assemblies in one call.

When you have just built, skip the build:

```bash
pwsh .\scripts\test-fast.ps1 -Mode Fast -NoBuild
```

This is the path the pre-push hook already takes, in `scripts/pre-push-quick-checks.ps1`. It
saves about 10 seconds a run.

Fast mode runs:

- `AHKFlowApp.Domain.Tests`
- `AHKFlowApp.TestUtilities.Tests`
- `AHKFlowApp.UI.Blazor.Tests`
- `AHKFlowApp.Application.Tests`
- `AHKFlowApp.CLI.Tests`

All five take the same filter, `Category!=Integration`. One call applies one filter to every
assembly, and that filter keeps a test carrying no `Category` trait, so the three projects that
never needed a filter lose nothing.

Use this for domain logic, validators, pure handlers, CLI parser/unit behavior, and Blazor component changes that do not require SQL Server, WebApplicationFactory, or browser automation.

To count the cases of an xUnit theory, run `dotnet vstest <dll> --ListTests`. It prints one
name per case. `--ListFullyQualifiedTests` prints one name per method and never expands data
rows.

## SQL and API-backed tests

```bash
pwsh .\scripts\test-fast.ps1 -Mode Integration
```

Integration mode runs:

- `AHKFlowApp.Application.Tests` filtered to `Category=Integration`
- `AHKFlowApp.CLI.Tests` filtered to `Category=Integration`
- `AHKFlowApp.API.Tests`
- `AHKFlowApp.Infrastructure.Tests`

The Mode builds the solution once, before any test runs, unless you pass `-NoBuild`. Each of the
four runs is then a Slice, and every Slice runs with `--no-build`. `-SlicesAtOnce` works as it does
in the coverage step: a whole number of at least 1, or `Budget`, and never more than the Lanes the
run holds. The default is `Budget`. Backlog 204 measured it: it halved the Mode's time, and it
passed a Soak of 20 runs. Every Slice runs to the end, even after another one fails. The run then names every
failing Slice. Each Slice writes `<project>.log` and `<project>.trx` into its own folder under
`TestResults\test-fast\Integration`.

Use this for EF Core, migrations, use case handlers that touch `AppDbContext`, API behavior, CLI integration flows, SQL query behavior, and anything that changes persistence wiring.

The script prepares one SQL Server container for the selected SQL-backed projects and passes the
server connection to the test processes. One checkout has at most one, named after its Compose
project, and two checkouts never share one.

The run stops the container when it ends, whether it passed or failed. It stops it before it
releases its test-run lock. A stopped container uses no memory. The container itself stays, with
its warm schema. The next run starts it again in about 5 seconds, which is cheaper than building a
new one. A failed stop only prints a warning, and the run keeps its own result (backlog 221).

Every container carries two memory limits: a Docker limit of 2560 MiB and
`MSSQL_MEMORY_LIMIT_MB=2048` for SQL Server. Direct `dotnet test` still falls back to the
per-project Testcontainers fixture path, and `SqlContainerFixture` gives that container the same
two limits.

Three things remove the container. `-FreshSql` on `test-fast.ps1` replaces it. A verification the
script cannot repair replaces it. Before a run trusts a container, it checks the image, both memory
limits, that it is running, that it publishes a port, and that it answers a trivial query. It
starts a stopped container rather than rebuilding it, but a container without the memory limits is
replaced. Removing the worktree removes it, and `scripts/prune-worktree-docker.ps1` reclaims one
whose checkout is gone.

### Every SQL-backed test must be run-independent

A reused server outlives the run that filled it, so a test cannot assume the database it names is
empty. `CONTEXT.md` defines **Run-independent test**: the test still starts from the state it needs,
and it still exercises its own subject, whatever an earlier run left behind.

Passing is not enough on its own. A test that passes because a warm database let it skip its own
subject is broken quietly, not run-independent.

Two rules cover almost every case.

- A test that needs an empty database drops it **first**, through
  `RunIndependentDatabase.DropAsync`. Dropping when the test finishes would make correctness depend
  on the previous run's cleanup having run, and a killed run would leave the next one failing for a
  reason nobody caused.
- A test that reads a row asks for a row it can prove it created. Filter by the test's own owner id,
  never by a trigger or a name alone.

A test that reaches a migration before the newest one goes through
`RunIndependentDatabase.DropThenMigrateToAsync`. `tests/RunIndependentSqlTests.Tests.ps1` fails a
test file that reaches one by any other route. Migrating to the newest migration stays allowed: it
is a no-op on a database that is already there.

CI still runs every pull request against a container that never existed, which is the cold-start
proof local runs give up.

Only mixed projects use `Category=Integration` in v1. Whole-project SQL/API suites are selected by project instead of traits.

## Browser tests

```bash
pwsh .\scripts\test-fast.ps1 -Mode E2E
```

E2E mode runs `AHKFlowApp.E2E.Tests`. Use it for browser flows, Playwright-covered UI behavior, mobile viewport behavior, and changes to the E2E fixture or published Blazor output. The script prepares the same shared SQL Server container Integration mode uses, and stops it when the run ends. `-FreshSql` replaces it here too. The suite runs in four groups at once, and each group names its own database on that one server.

E2E mode does not test published service-worker caching. The E2E fixture serves the published
app on `127.0.0.1`. `wwwroot/js/registerServiceWorker.js` turns off service-worker registration
on four host names: `localhost`, `127.0.0.1`, `::1`, and `[::1]`. On those hosts it unregisters
existing workers instead. To test published caching through the app's own registration, serve a
published build from another host name.

A local run can reach the cleanup path instead. After the script unregisters the workers, it
checks whether a worker still controls the page. If one does, the script reloads the page,
unless its guard is already set. The guard is the `sessionStorage` key
`ahkflowapp-local-sw-cleanup-reload`. The script sets the guard just before the reload. It
clears the guard when no worker controls the page. No E2E test covers the cleanup path today.

A normal E2E run builds the project and its references. Every E2E run clears the Blazor publish folder, then publishes the app again before Playwright starts. That publish compiles and links the current source, so the browser always loads the code in your working tree. `-NoBuild` skips the solution build, but the Blazor publish still runs, so the app under test stays current. The flow classes in one group share that group's API, SPA host and browser, and each test resets mutable database rows before it starts.

Every workflow job that runs `dotnet test` follows two rules. Today those jobs are `build-test` in
`ci.yml`, `build-test-publish` in `deploy-api.yml`, and `test` in `release-cli.yml`.

- The E2E project runs in a step of its own, before every other test project. The other test
  projects run in the next step, with a filter that keeps the E2E tests out. Do not merge the two
  steps. A test project that uses Testcontainers leaves its containers for Ryuk, which removes them
  10 seconds after the project exits. On the Linux runner, that removal changed the network while
  an E2E page was booting, and the page failed with `net::ERR_NETWORK_CHANGED`. Backlog 156 has
  the evidence.
- The job runs on the same runner as the `build-test` job in `ci.yml`. Each such job runs the E2E
  tests, so it needs a runner that Playwright supports. Backlog 232 pinned the three jobs to
  `ubuntu-24.04`, because Playwright 1.59.0 could not install Chromium on Ubuntu 26.04. Backlog
  233 upgraded Playwright and moved them back to `ubuntu-latest`.

`tests/CiBuildTestSteps.Tests.ps1` reads every workflow in `.github/workflows` that ends in `.yml`
or `.yaml`. It reads a job written the way the three jobs above are written: the job key alone on
its line, at the two-space indent, and each step at the six-space indent. A test step is a step of
such a job whose `run:` command starts with `dotnet test`. The suite checks both rules on every job
that has a test step.

The suite also counts the words `dotnet test`, case-sensitive, in each workflow outside whole-line
comments. It fails, and names the workflow, when that count is higher than the number of test
steps it found. So a job in another layout that runs `dotnet test` fails the suite. So does a step
name, an `echo`, or a comment after a command, when it names `dotnet test`. A test run that the
workflow text does not name, such as one inside a script the workflow calls, is not counted.

### Adding a test class to the E2E suite

The E2E suite runs in four groups, `E2E-A` to `E2E-D`. Each group owns a database, an API host, a SPA host and a browser. The whole run takes as long as the slowest group.

**Put a new test class in the smallest group.** The measured seconds for every group are in a comment at the top of `tests/AHKFlowApp.E2E.Tests/E2ETestCollection.cs`. Nothing checks the balance. A class put in the largest group makes every E2E run slower, and no test reports it.

Give the class the group's collection attribute and the group's fixture type in its constructor. The two must agree:

```csharp
[Collection(E2ECollectionC.Name)]
public sealed class HotstringsCrudFlowTests(StackFixtureC fixture) : IAsyncLifetime
```

xUnit matches a fixture to a constructor parameter by exact type, so a parameter typed as the shared `StackFixture` base class does not resolve. The class still compiles; it fails during test execution, with "The following constructor parameters did not have matching fixture data". A private helper method may still take the base type.

A test that changes process-wide state, such as an environment variable, belongs in `ExclusiveTestCollection` instead. xUnit runs every parallel collection to completion before it starts that one, so it runs last and on its own.

A test that starts its own API hosts, and touches no process-wide state, belongs in `HostLifecycleTestCollection` (`E2E-HostLifecycle`). It has no fixture, and it runs beside the four groups. `HostLifecycleTests` and `StackIsolationTests` live there.

The parallelism is capped at four in `tests/AHKFlowApp.E2E.Tests/xunit.runner.json`. Four is chosen for the CI runner, which has four cores, not for a development machine. To make the suite serial again, add `"parallelizeTestCollections": false` to that file.

### Writing a flow test

A UI change is verified by adding or extending a `*FlowTests.cs`. The shape — copy it from a neighbour such as `HotkeysCrudFlowTests.cs`:

```csharp
[Collection(E2ETestCollection.Name)]
public sealed class MyFeatureFlowTests(StackFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task DoingTheThing_ProducesTheVisibleResult()
    {
        await using IBrowserContext ctx = await fixture.Browser.NewContextAsync();

        IPage page = await FirstPageLoad.OpenAsync(ctx, $"{fixture.Spa.BaseUrl}/hotkeys");
        await page.WaitForSelectorAsync("button.add-hotkey");

        await page.ClickAsync("[data-test=\"some-control\"]");

        await Assertions.Expect(page.Locator("[data-test=\"result\"]"))
            .ToContainTextAsync("expected");
    }
}
```

Five rules that are easy to get wrong:

- **Open the first page with `FirstPageLoad.OpenAsync`, never with `NewPageAsync`.** It carries
  the repository's one wait budget for a first page load, 30 seconds, and it is measured: a
  healthy boot reaches the app in under two seconds. Do not raise it to cure a flaky run.
  - It waits for the app shell only. It returns once the app has started, not once your page's
    data has arrived. So wait for your own element on the next line, as the template does.
  - When the app does not start, `OpenAsync` names the screen showing, the document count, the
    browser's own errors, and the last requests the page made.
  - Its extra arguments are API paths, not selectors. Pass one when the test must not act before
    that response arrives, for example `"/api/v1/profiles"`. The helper starts waiting before it
    navigates, which is the only point early enough.
  - `FirstPageLoadAdoptionTests` fails a test class that calls `NewPageAsync`, `GotoAsync` or
    `ReloadAsync`. A reload starts the app again. So a test that must see a page again closes its
    browser context and opens the page through `FirstPageLoad.OpenAsync` in a new one.
  - A class that must open a page itself, such as one that breaks the boot on purpose, carries
    `[OpensPagesWithoutDiagnosis("...")]` with the reason. See
    [ADR 0017](../adr/0017-an-e2e-page-is-opened-only-through-the-diagnosed-helper.md).
- **Select on `data-test`**, not MudBlazor's generated classes — they change between MudBlazor versions.
- **Scope grid assertions to `.desktop-branch` or the mobile branch.** Both render into the DOM; the mobile one is hidden by CSS only, so an unscoped selector can match twice.
- **`MudAutocomplete` with `CoerceValue` needs a blur to commit.** `FillAsync` sets the text but not the bound value — follow it with `PressAsync("Tab")`.
- **Debounced fields only refresh a preview while the panel is already open.** Expand first, then fill, or the preview stays stale.

Assert on something a user would see — rendered text, a grid cell, a snackbar — not on internal component state.

## PowerShell script suites

```bash
pwsh .\scripts\test-fast.ps1 -Mode PowerShell
```

This mode runs every suite in the `suites` job through `scripts/run-powershell-suites.ps1`. Use it
when you change a git hook, a worktree script, the backlog numbering rules, or the skill layout.

`tests/powershell-suites.json` lists every suite. Each entry names the CI jobs that run the suite,
whether the suite may share the machine with another, and how long it took when somebody last
measured it. The runner fails before it starts anything when that file and the `tests/` folder
disagree.

Each suite runs as its own process, and several run at once, so one failing suite does not stop the
rest. Each suite's output prints as one block after that suite ends, so two suites never write over
each other. The run prints a table naming every suite, its result, and how long it took. The whole
run takes about three minutes, where running the same suites one after another takes about ten.

`-MaxParallel` sets how many suites run at once. With no value your own machine uses about 75% of
its physical cores, never more than eight, never more than the processors the run may actually use,
and never fewer than one. A machine whose physical core count cannot be read falls back to its
logical processor count, capped at eight. A run inside GitHub Actions uses every processor it has
instead. `AHKFLOW_SUITE_MAX_PARALLEL` overrides all of that, and an explicit `-MaxParallel`
overrides the variable. Both take a whole number of at least
one; anything else fails the run rather than being rounded. The run never starts more workers than
it has suites to share out, so a number far above the suite count is capped rather than refused. A
selection where every suite runs alone shares nothing, and the run reports one worker. The line the
run prints reports the count it used.

The 75% comes from a measurement on 2026-09-07. Six workers ran 56 suites in the same wall clock as
eight on an eight-core laptop, and the machine stayed usable at six. GitHub Actions is exempt
because nobody is using a hosted runner while it works, and because a hosted runner has two
physical cores, where 75% would leave it one worker.

The processor cap matters inside a container, or when something has set processor affinity.
`Win32_Processor` and `/proc/cpuinfo` both count hardware that exists; neither knows that this
process may use only two of it. `[Environment]::ProcessorCount` does know, so the rule is bounded
by that as well.

The line the run prints names the reason for its number, and names a bound only when a bound
decided the answer:

```
Workers: 6 (default: 75% of 8 physical cores)
Workers: 8 (default: 75% of 16 physical cores is 12, capped at the ceiling of eight)
Workers: 2 (default: 75% of 8 physical cores is 6, capped at 2 available processors)
Workers: 8 (default: physical cores unreadable, 16 logical processors capped at the ceiling of eight)
Workers: 4 (GitHub Actions: all 4 logical processors)
```

`scripts/run-powershell-suites.ps1` needs PowerShell 7, so start it with `pwsh`. `test-fast.ps1`
still runs under Windows PowerShell 5.1: in `-Mode PowerShell` it starts the runner as its own
`pwsh` child process, and it fails with a clear message when `pwsh` is not installed.

For the inner development loop, target the runner instead of running everything:

```powershell
pwsh .\scripts\run-powershell-suites.ps1 -Suite 'Worktree*'
```

A `-Suite` value that matches no suite fails the run, so a typo cannot look green. A blank value
fails too, and so does `-Suite` with no value at all. Leave the argument out to run everything.

`CodexSkillsHashParity.Tests.ps1` runs only in its own Linux job. Its manifest entry says so, in
place of the exclusion list the runner used to carry.

CI splits the `suites` job over three Suite shard jobs, `powershell-suites-1` to
`powershell-suites-3`. Each one runs this script with `-Shard` and `-ShardCount` on a machine of its
own. The job `powershell-suites` collects their results, and branch protection requires that job.
None of these jobs has a docs-only filter, so they run on every PR.

A suite that reads a log while another process may still write to it loads
`tests/LogText.Common.ps1` and reads the log with `Read-LogText`. Never use `Get-Content -Raw` for
that. While a writer appends, `Get-Content -Raw` can return an array, and `-match` on an array
returns the matching items, not `$true` or `$false`. A `[string]` parameter does not make the read
safe either. It joins the array with spaces, so the text no longer matches the file. Add this
line near the top of the suite:

```powershell
. (Join-Path $PSScriptRoot 'LogText.Common.ps1')
```

### Which platform a suite runs on

`tests/powershell-suites.json` is the record. Every entry carries a `platform` array, and the only
allowed values are `windows` and `linux`. A suite that a run has passed on both carries both. The
runner obeys the field: it drops any suite whose `platform` does not include the platform it is
running on, and it prints the job and the platform in its header. The field is a rule, not a note
for a reader.

Every value is backed by a run somebody recorded, never by a guess. The evidence is written into
the backlog item that added the field, `backlog/done/127-decide-the-platform-for-the-fiv-108d64e7.md`.

Three sets of suites run in CI, and each one runs on the platform it needs:

- `repo-invariants` runs on Linux, and it runs the manifest's `invariants` set. It was put on Linux
  for speed: process startup there is faster, and the job finishes in about 75 seconds.
  `codex-skills-hash-parity` and `bicep-lint` wait on it.
- The three Suite shard jobs run on Windows, and together they run the manifest's `suites` set.
  Windows is where this repository's own product lives. The git hooks, the worktree scripts, and
  the `.ahk` emitters are all Windows-first, so a suite that reads paths, git refs, or file bytes
  has to be proved there.
- `codex-skills-hash-parity` runs on Linux, and it runs the manifest's `codex-parity` set. That
  set holds one suite, which compares a bash implementation against a PowerShell one. The bash
  setup script refuses under Windows Git Bash, so Linux is the only platform it can run on.

The five invariant suites run in both of the first two jobs, and that overlap is deliberate. The
second run costs about nothing: a parallel run ends when its slowest suite ends, so removing work
from a pool that is not the bottleneck saves no time. Removing the Windows run saves 0 seconds at
six or more workers, and about 28 seconds at four. What the two runs buy is different: the Linux
job was chosen for speed and never for platform coverage, and three of the five touch a path
separator, letter case in a path, or a file's bytes. Neither run proves the other.

`SuiteRunnerLinux.Tests.ps1` is in the `invariants` set for the platform rather than for a
repository invariant. It proves the runner starts, reads a manifest, and selects suites on
whichever platform runs it, so the `repo-invariants` job proves that on Linux on every pull
request.

## Full coverage gate

```bash
pwsh .\scripts\test-fast.ps1 -Mode Coverage
```

Coverage mode delegates to `scripts/run-coverage.ps1`. Run it before you mark a PR ready; CI enforces the same coverage + threshold gate on every pull request with at least one changed path that `.github/code-paths-filter.yml` does not exclude. The pre-push hook itself only runs quick checks (an incremental build + the fast slice, and only when the branch changed a path `.github/code-paths-filter.yml` does not exclude, or one of the fifteen scripts under its `coverage-tooling` key — see `scripts/pre-push-quick-checks.ps1`), not this full coverage path. The local coverage script prepares the same shared SQL container Integration mode uses, for the SQL-backed suites, and stops it when the run ends. `-FreshSql` is not available in Coverage mode. Coverage mode skips itself when the branch changed no compiled file — see the Gate section above for the condition and the `-Force` switch. `run-coverage.ps1` makes no such check: calling it directly always runs the full slice.

Each test project runs as its own Slice, through `scripts/slice-runner.common.ps1` (backlog 204).
`-SlicesAtOnce` sets how many Slices run at the same time. It takes a whole number of at least 1,
or `Budget`, which means every Lane the run holds. The value never goes above that budget. The
default is `Budget`. Backlog 204 measured it in `docs/development/cycle-time-record.md`: it saved
about a third of the coverage step's time, and it passed a Soak of 20 runs. Pass
`-SlicesAtOnce 1` to run the projects in sequence. `test-fast.ps1 -Mode Coverage` passes the value
on to `run-coverage.ps1`.

Each Slice writes `<project>.log` and `<project>.trx` into its own folder under
`TestResults\coverage`. The run also writes `TestResults\coverage\slices.json`, with each Slice's
exit code and seconds. Every Slice runs to the end, even after another one fails. A failing test
still gets the missing-input check, and the report when every project wrote its coverage file.
The run then prints the logs of the failing Slices and fails. A Slice that exits 0 with no TRX
file, or with zero tests, fails the run too.

### One test run at a time

The .NET modes of `test-fast.ps1` (Fast, Integration, and E2E) and `run-coverage.ps1` share one
exclusive lock file, `.test-run.lock`, at the repository root. `test-fast.ps1 -Mode Coverage`
delegates to `run-coverage.ps1`, so it uses that same lock. The second run to start fails
immediately and names the first run's mode and process id. This includes the pre-push hook, when
it runs the Fast slice. The hook skips that slice, and takes no lock, on a branch with no Code
change.

The lock only covers those two scripts. A `dotnet test` or `dotnet build` you type yourself,
and a build started from an IDE, take no lock and can still collide with a run in progress.
The completeness check below is what catches that case.

The lock exists because two runs in one repository destroy each other's coverage data.
coverlet instruments every assembly in a test project's output folder at test-session start.
When another run holds one of those files open, instrumentation fails and coverlet writes **no**
coverage file for that project — while `dotnet test` still exits 0.

The old result was a coverage-threshold failure with no real cause, several hundred lines below
the file-lock error that produced it. Two checks now stop that. `run-coverage.ps1` compares the
coverage files each test project produced against the projects the solution names, and refuses
to report when any are missing. The threshold gate reports a missing assembly under
`Coverage input incomplete`, not as a threshold failure.

Different worktrees still do not collide in checkout-local files. Each has its own repository
root, `bin` folders, results folder, and `.test-run.lock`. That lock protects only one checkout.
It does not reserve machine capacity, and it does not prevent a run from another checkout.

### Shared per-user test Lane pool

The supported local runners also reserve test Lanes from one pool for the current user. The
normal pool is under `%LOCALAPPDATA%\AHKFlowApp\test-lanes`. It is shared by that user's
checkouts, so it limits the registered runners together even when their checkout-local locks are
different. The pool is a reservation budget. It is separate from the checkout lock above.

`test-fast.ps1` uses a Half reservation for Fast, Integration, and E2E. `run-coverage.ps1` also
uses Half. The PowerShell suite runner reserves one Lane for each Suite while that Suite runs.
The three share types mean the following, where `C` is the pool capacity.

| Share | Lanes held | Even example: `C = 6` | Odd example: `C = 5` |
|---|---:|---:|---:|
| One | 1 | 1 | 1 |
| Half | `ceil(C / 2)` | 3 | 3 |
| Whole | `C` | 6 | 5 |

Half rounds up. Two Half reservations can therefore run together at capacity six, but capacity
five gives each reservation three Lanes. The second Half reservation waits until enough Lanes are
free. A Whole reservation waits until it can hold every Lane.

The PowerShell runner prints this owner status exactly once when it owns the pool:

```
Lanes: shared pool; one per Suite
```

An owner sets `AHKFLOW_TEST_LANES_HOLDER` to its process id before it starts children. Nested
commands inherit that marker and do not reserve more Lanes. On every exit, the owner restores the
exact earlier marker value, or removes the marker when it was absent. The `test-fast.ps1 -Mode
PowerShell` and Coverage wrappers only pass this environment through to their owning runner. They
do not read, set, or restore the marker themselves. A nested PowerShell runner reports
`Lanes: nested; holder <PID>`; an opted-out runner reports `Lanes: off; AHKFLOW_TEST_LANES=off`.

Each owner registers an advisory run record with its mode, process id, and checkout. When another
registered owner is present, a runner can print one line such as:

```
Sharing the test Lane pool with: Fast run 18244 in C:\checkout
```

The line prints at most once. It can name several peers, separated by semicolons. A named peer may
be waiting for Lanes, so the line does not mean that every named run currently owns a Lane.

The runner waits only after confirmed file-lock contention, or while Lanes are held and the pool
has no valid recorded capacity. It retries through one 200 ms wait path. A missing, malformed, or
unreadable capacity record while Lanes are held is a reason to wait: choosing a new capacity then
would change the budget under active owners. Other storage failures, such as an unavailable pool
folder or an I/O error that is not confirmed contention, fail the run and preserve their error.

Set `AHKFLOW_TEST_LANES=off` to opt out of the shared reservation. Unset, empty, or whitespace
means Lanes stay enabled. The runner trims the setting and compares `off` without case sensitivity.
Any other nonblank value fails before work starts. Opting out does not remove the checkout-local
`.test-run.lock`. `AHKFLOW_TEST_LANES_ROOT` selects a temporary Lane-pool root for test fixtures
only. Do not use it for ordinary local runs, because it bypasses the shared per-user budget.

Lanes limit reservations by participating runners. They do not limit a .NET process's internal
threads, MSBuild nodes, or memory use. Direct `dotnet test`, IDE builds, unmanaged commands, work
under another account, opted-out work, and children that survive after a killed owner are outside
this budget. Do not infer that two arbitrary .NET runs use the resources of one run.

If a run is killed, Windows releases the lock automatically. Never delete `.test-run.lock` to
recover. Only a live run blocks you, and the file stays on disk between runs by design. A
leftover `.test-run.lock.owner` file alone never blocks a run either.

## Measuring a Mode's speed

```bash
pwsh .\scripts\measure-test-modes.ps1 -Mode Fast -Runs 5
```

**A speed number is the median of five counted runs.** One run is not evidence. Record every run,
the median and the maximum, not only the median.

**Warm-up runs come first and are thrown away.** The script takes two of them by default and prints
them, marked as discarded. The runs taken soon after a build are much slower for reasons that have
nothing to do with the tests, so counting them makes a tree look slow.

**The counted runs do not start until the tree has been built for ten minutes.** Warm-up runs fill
that wait, so the time buys something. `-SettleSeconds 0` turns the wait off and `-WarmUpRuns 0`
turns the discard off. Use either one only when you are timing the script itself.

**`-MaxWarmUpRuns` caps the runs, never the wait.** A Mode whose runs are short cannot fill ten
minutes with runs alone. The Fast Mode measured 13.5 to 16.1 s a run on 2026-09-12, so filling the
target would take more than forty runs. When the cap is reached and the tree is still too new, the
script waits out the rest and says so.

**Why the wait exists as well as the discard.** Backlog 150 measured one tree three times in an hour
with no code change. Five runs started right after a Release build read 91.21 / 85.46 / 96.13 /
87.87 / 88.40 s. Ten runs an hour later read a median of 55.05 s. The first window never decayed. It
was slow from end to end, so no number of discarded runs would have saved it. Only waiting did.

**The spread line says how much the median is worth. It does not say whether the tree was cold.**
The spread is the slowest run minus the fastest, as a share of the median. In the record above the
cold window spread 12.1 percent and the settled window spread 31.9 percent, so the coldest
measurement of the three looked like the tightest. Read the `built` line for coldness, and the
`spread` line for how far to trust the median.

**A soak takes no warm-up runs.** It counts passes and failures, not seconds:

```bash
pwsh .\scripts\measure-test-modes.ps1 -Soak tests/AHKFlowApp.Infrastructure.Tests -Runs 30
```

### Measuring Slices side by side

`-Mode Coverage` and `-Mode Integration` time one or more settings of the Slice runner (backlog 204).
A setting is a whole number of at least 1, or `Budget`. Pass the settings to `-Setting` as one
comma list. The default is `1`, the projects in sequence. The two Modes themselves run at `Budget`
by default, so pass `-Setting 1,Budget` to compare the sequence with what they run.

The settings take turns. Each round runs every setting once, in the order you gave. So a slow
minute of the machine falls on every setting, not on whichever one ran then. Warm-up rounds come
first, with the same count, settle clock and ceiling as the other Modes. Each counted round then
runs every setting that still has fewer than `-Runs` passed runs.

A failed counted run is kept and marked, and it does not count. The setting runs again in the next
round. The third failed counted run of a session stops the session, because a run that fails that
often cannot be timed. A failed warm-up is kept, and the session goes on.

Every run copies its own evidence before the next run clears it. One session looks like this:

```text
session-<utc>\
  record.json            Revision, Mode, Kind ('timing' or 'soak'), Settings, and one entry per run
  at-<setting>\          for example at-1, at-budget
    warmup-<n>\ | run-<n>\ | soak-<n>\
      run.json           Label, Setting, ElapsedSeconds, Failed, Message, EvidenceOwned
      results\           slices.json, and each Slice folder with its .trx and .log files
                         Coverage also: coverage-files.txt, where each coverage file was
      report\            Coverage only: Summary.json
      no-evidence.txt    only when the run left no results of its own
```

The script saves `record.json` again after every run. A session that stops part way still keeps
the runs it finished, and `scripts/measure-verdict.ps1` can read them.

A run owns the results only when `attempt.txt` in the shared results folder holds the value this
run set. A run that failed before it cleared that folder gets `no-evidence.txt` instead. The copy
leaves out the `coverage.cobertura.xml` files, because `Summary.json` holds the class figures.

`-SoakMode` runs one setting `-Runs` times, 20 when you do not give `-Runs`. It takes no warm-up
runs and no settle clock, and it goes on after a failure. It prints `passed: <n> of <runs>`, and it
fails at the end when any run failed.

The two timing sessions of backlog 204 used these commands. Its coverage session also timed
`Budget+E2ELast`, which ran the E2E project alone at the end. Backlog 204 removed that setting,
because `Budget` alone was faster.

```bash
pwsh .\scripts\measure-test-modes.ps1 -Mode Coverage -Setting 1,Budget
pwsh .\scripts\measure-test-modes.ps1 -Mode Integration -Setting 1,Budget
```

### Measuring the Gate

`-Mode Gate` times the five steps of the [Gate](#canonical-pre-pr-gate) instead of one test Mode.
One run is the build, the format check, the PowerShell Mode, the Coverage Mode, and
`git diff --check`. Each run writes the time of every step into its `run.json`. Each session writes
a `record.json` with the revision and the median of each step.

There are three cases. Run them in this order:

```bash
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -NoEvidenceReuse
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD -Change Docs,Script,Code
pwsh .\scripts\measure-test-modes.ps1 -Mode Gate -BaseRef HEAD
```

1. **A full Gate.** `-NoEvidenceReuse` sets `AHKFLOW_GATE_REUSE=off` around each run, so every
   Suite runs.
2. **The first Gate after a change.** One preparation run on the unchanged tree saves the evidence.
   Then, for each change, every run puts that evidence back, appends one line to one file, runs the
   Gate, and writes the file's original bytes back. `Docs` changes a docs file, `Script` changes a
   script a Suite loads, and `Code` changes a `.cs` file, so the build and the coverage step run.
3. **A second Gate with nothing changed.** Each run follows the one before it.

**Pass `-BaseRef HEAD` every time.** The coverage step and `git diff --check` compare the tree
against this base. With `HEAD`, they see only the fixed change. Against the branch's real base, the
branch's own diff decides whether coverage runs, so a before and an after measurement would not
measure the same work.

**The run budget is 1 warm-up and 3 counted runs per case.** Gate Mode uses those numbers when you
pass no `-WarmUpRuns` or `-Runs`. Case 2 adds the one preparation run. Gate Mode has no settle
clock, because every run builds, so the tree never ages. It refuses `-SettleSeconds` above 0,
`-NoBuild`, `-KeepBuildInRun`, and `-Soak`.

## Trait contract

`Application.Tests` classes using these collections must have `[Trait("Category", "Integration")]`:

- `HotstringDb`
- `HotkeyDb`
- `ProfileDb`
- `CategoryDb`
- `DashboardDb`
- `DevDb`
- `PreferenceDb`
- `ScriptGeneratorDb`
- `HistoryDb`

`CLI.Tests` classes using `CliWebApi` must also have `[Trait("Category", "Integration")]`.

Guard tests run in Fast mode and fail if a DB/API-backed class is missing the trait, preventing integration tests from leaking into the fast local slice.
