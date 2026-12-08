# scripts/

Repository automation. User-facing scripts sit at the top level; internal
tooling lives in `ci/` and `agents/`. Worktree-contract files stay flat here
and must be changed as one set (see below).

## User-facing — deployment

| Script | Purpose |
| --- | --- |
| `deploy.ps1` | Provisions an AHKFlowApp Azure environment and configures CI/CD. |
| `teardown.ps1` | Tears down an AHKFlowApp Azure environment. |
| `update.ps1` | Publishes and package-deploys the current API code to an existing environment. |
| `setup-entra-app.ps1` | Idempotent Entra ID app registration setup for AHKFlowApp. |
| `setup-dev-entra.ps1` | Configures local-dev Entra ID app registration and wires local config. |
| `open-test-in-browser.ps1` | Opens the TEST frontend/API URLs from `.env.test`. |
| `open-prod-in-browser.ps1` | Opens the PROD frontend/API URLs from `.env.prod`. |

## User-facing — local dev & test

| Script | Purpose |
| --- | --- |
| `test-fast.ps1` | Runs explicit local test slices (fast, integration, E2E, PowerShell suites, coverage). |
| `run-coverage.ps1` | Runs tests with coverage, builds the merged report, enforces the CI coverage gate. |
| `pre-push-quick-checks.ps1` | Incremental build + container-free fast test slice; runs automatically via the pre-push hook. |
| `check-shipped-plan-ticked.ps1` | Fails the push when a backlog item this branch ships carries a plan with no ticked step. Judges only items the branch ships, never every item it touches. Run by `pre-push-quick-checks.ps1`; CI cannot run it, because CI cannot see `docs/superpowers`. |
| `check-plan-split-record.ps1` | Fails the push when a backlog item enters Execute on this branch and its plan carries no complete `## Split` record. Judges only items that enter Execute here, so it never reads a plan written before the rule. Run by `pre-push-quick-checks.ps1`; CI cannot run it, because CI cannot see `docs/superpowers`. |
| `run-powershell-suites.ps1` | Runs the suites in `tests/powershell-suites.json`, several at once, each as its own process. Each Suite holds one Lane from the shared per-user pool while it runs. Concurrent runners share that Suite limit. One failing suite fails the run and the rest still run. `-Suite <wildcard>` targets part of the inventory; `-Job <name>` picks which CI job's set to run, and `-MaxParallel` sets the worker count. `-Shard <k> -ShardCount <n>` keeps one Suite shard of the selection; give both or neither. Each entry also records a `platform`, and the run drops any suite that does not list the platform it is running on. Prints a table naming the failures. CI runs the same script on Windows in three Suite shard jobs, `powershell-suites-1` to `powershell-suites-3`, and the job `powershell-suites` collects their results. The `repo-invariants` job runs it on Linux through `ci/check-repo-invariants.ps1`. |
| `measure-tests.ps1` | Measures test project, class, test, and SQL fixture setup timings. |
| `kill-dev-ports.ps1` | Frees the dev-server ports so `dotnet run` doesn't fail with "address already in use". |
| `run-frontend.ps1` | Builds and starts the Blazor frontend, signed in with MSAL or (with `-NoAuth`) the no-auth test user. |
| `publish-cli.ps1` | Publishes the `ahkflow` CLI as a native single-file executable with baked-in API/auth config. |
| `new-worktree.ps1` | Creates a git worktree and applies AHKFlowApp local-dev isolation. `-Title` names the worktree from a backlog item title. |
| `new-backlog-item.ps1` | Scaffolds a new `backlog/` item from the template with the next free number filled in. Run it inside the worktree the item's work will use. |

## CI-internal (`ci/`)

| Script | Purpose |
| --- | --- |
| `ci/check-coverage-thresholds.py` | Enforces per-assembly line/branch thresholds from the merged Cobertura report. |
| `ci/generate-changelog-json.ps1` | Regenerates the in-app changelog asset from `CHANGELOG.md` (requires PowerShell 7). |

## Agent tooling (`agents/`)

| Script | Purpose |
| --- | --- |
| `agents/setup-copilot-symlinks.ps1` | Thin wrapper that runs `setup-cross-agent-skills.ps1`. |
| `agents/setup-cross-agent-skills.ps1` | Builds repo-local cross-agent skill links from `.agents/` (Windows). |
| `agents/setup-cross-agent-skills.sh` | Same, for POSIX shells. |
| `agents/check-symlinks.ps1` | Lists link type/target/attributes under a path, for verifying skill links. |
| `agents/create-github-issues.ps1` | Historical one-time backlog seeding (issues long created); kept for reference. |

## Worktree internals — contract, do not reorganize

These form one contract: change them together or not at all. They stay flat in
`scripts/`.

| File | Purpose |
| --- | --- |
| `setup-worktree-local-dev.ps1` | Assigns deterministic localhost ports and writes worktree-local config, including deterministic no-auth `appsettings.Development.json` for both the frontend (`Auth:UseTestProvider=true` + worktree API base address) and backend (`Auth:UseTestProvider=true`), so worktrees never inherit the main checkout's Azure AD IDs. |
| `remove-worktree-local-dev.ps1` | WorktreeRemove hook: removes the worktree + branch only when the branch is merged into the base AND the tree is clean (detached HEAD is never eligible); otherwise preserves it and logs manual-cleanup guidance. The base is the fetched remote-tracking branch (`origin/main`), because a merge performed on GitHub never advances a local ref; `-MainRef` names a base instead, which is how the sweep hands over the one it already fetched. When it resolves its own base and the fetch fails, it preserves the worktree rather than decide on a cache. `AHKFLOW_WORKTREE_FORCE_REMOVE=1` bypasses the gate. |
| `cleanup-merged-worktrees.ps1` | Detects worktrees merged into the base and removes the clean ones. The base is the fetched remote-tracking branch (`origin/main`); an explicit `-MainRef` is used as given and skips the fetch. A failed fetch is reported and forces report-only for that run: the cached ref can hold a merge the remote has dropped, and removal cannot be undone. Opt-in via `git config --local ahkflow.worktreeCleanup true` (the recommended set-once switch); unset asks once on an interactive create; `AHKFLOW_WORKTREE_CLEANUP` (hook context only) and `-Cleanup` are per-run overrides. Invoked by `new-worktree.ps1` before it creates a worktree. A branch nobody has committed on is never swept, whatever the setting says: a brand-new worktree points at the base's tip, so `--merged` lists it. Removal needs five signals to agree: the ref log holds a subject for an operation that creates a commit; one of those SHAs (or a `rebase (finish)` SHA) is a non-first parent of a merge commit reachable from the base; removing the branch would strand no commit that a `git reset` dropped; the branch tip reaches no work that the merge proof does not reach and no other ref holds; and at least one proof SHA was not reachable from the base when the branch was created. That last signal may only refuse, and it is skipped when the base position cannot be resolved. Reading the whole ref-log history, not just the current tip, keeps a merged worktree sweepable after it catches up with `git merge --ff-only main`. Whatever it cannot establish is kept. It also reports the other half-finished removal — a branch merged into the base whose worktree is already pruned — on a `cleanup: leftover branch` line, decided by the same five signals. That report deletes nothing; it names the `git branch -d` to run. |
| `prune-worktree-databases.ps1` | Drops orphaned per-worktree databases with no live git worktree. |
| `prune-worktree-docker.ps1` | Removes orphaned per-worktree Docker compose projects with no live git worktree. |
| `worktree-{database,docker,git,json,log,powershell}.common.ps1` | Shared helpers dot-sourced by the worktree scripts. |

Config: `.env.worktree` holds the per-worktree port/config template; `.env.local`
(gitignored) holds a developer's local overrides; the repo-root `.worktreeinclude`
lists ignored local files `new-worktree.ps1` copies into a new worktree.

## Shared helpers

| File | Purpose |
| --- | --- |
| `Common.ps1` | Shared output and prerequisite helpers for the deployment scripts. |
| `_open-env.ps1` | `Open-Env` helper that reads a saved `.env.<env>` and opens its URLs. |
| `test-sql-container.common.ps1` | Shared SQL Server Testcontainer settings for the coverage/test scripts. |
| `run-frontend.common.ps1` | Shared build/run logic for `run-frontend.ps1`, dot-sourced so a test can drive it through injected scriptblocks. |
| `backlog.common.ps1` | Shared backlog-numbering helpers for `new-backlog-item.ps1` and `tests/BacklogNumbering.Tests.ps1`. Scans all three item folders — `backlog/`, `backlog/done/`, and `backlog/blocked/` — so a number stays taken wherever its item sits. |
| `backlog-staleness.common.ps1` | The stale-open check for `tests/BacklogStaleOpen.Tests.ps1`. An item in `backlog/` at Stage `4-execute` or later, whose newest `- **Stage**:` change already merged into the base branch and now sits more than twelve first-parent commits behind it, has work that shipped without its records being closed. A second arm fails an item that reads `Stage: 9-ship` while it still sits in `backlog/`, with no counting. It reads the item's own Stage line and the commit graph, never a commit subject or a pull request title. |
| `slug.common.ps1` | The one slug rule, shared by `backlog.common.ps1` and `new-worktree.ps1`. It sits in its own file at the PowerShell 5.1 floor because `new-worktree.ps1` supports 5.1 and `backlog.common.ps1` requires 7.0. |
