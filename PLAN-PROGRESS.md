- Task 1: done at a9444d5. Tests: `dotnet --version` from the worktree root prints 10.0.405. Deferrals: none.
- Task 2: done at ccd8ea0. Tests: host trace on the local publish reads runtime 10.0.16. Deferrals: Step 4 (CI `Installed version is` line) runs after the stage push.
- Task 3: done at deaf412. Tests: human read `dotnet --list-runtimes` on TEST and PROD, both 10.0.16. Deferrals: none.
- Simplify: nothing to simplify. The diff is one version line in `global.json` plus item records.
- Verify: no test covers which runtime ships. Artifacts are the host trace of the local publish (10.0.16) and the SSH read on TEST and PROD (10.0.16). Verdict: pass.
- Document: three boxes ticked. Nothing else to document.

## Failure edge to 4-execute (2026-12-11)

**Red evidence:**

```
Outside review round 1, finding 1 (required): docker run --rm -v <worktree>/global.json:/src/global.json:ro -w /src mcr.microsoft.com/dotnet/sdk:10.0.400 dotnet --version -> 'Install the [10.0.405] .NET SDK or update [/src/global.json] to match an installed SDK.' exit 155. A cached sdk:10.0 image that predates 10.0.405 fails the API Dockerfile publish step; this laptop's cache was stale (docker pull printed 'Downloaded newer image'). Outside review round 1, finding 2 (required): Deploy API run 48785115811 on ubuntu-26.04 failed with 'Playwright browser installation failed (exit 1)'; release-cli.yml:48 runs the same full dotnet test on ubuntu-latest, so a v0.1.4 tag would never reach the package job.
```

**Recovery task:** Task 4: pin the API Dockerfile build stage to mcr.microsoft.com/dotnet/sdk:10.0.405 and copy global.json before restore (Outside finding 1). Task 5: pin the release-cli.yml test job to ubuntu-24.04, as ci.yml already does (Outside finding 2).

- Task 4: done at 64df6c9. Tests: red: sdk:10.0.400 image with the new global.json exits 155; green: docker build --target publish with sdk:10.0.405 exits 0. Deferrals: none.
- Task 5: done at d3b6b335. Tests: the release workflow has not run at this revision, because it needs a tag. PR CI ran the same test projects on ubuntu-24.04, with E2E run alone, green at e686d428 (run 48857435835). Deferrals: none.
- Simplify: nothing to simplify. Two one-line pins, each with a comment.
- Verify: Dockerfile: red sdk:10.0.400 exit 155, green docker build --target publish exit 0. release-cli.yml: workflow config; the release workflow has not run at this revision. PR CI passed on ubuntu-24.04 with E2E run alone. Verdict: pass.
- Document: boxes stay ticked. The Dockerfile comment says to raise its tag with global.json. Nothing else to document.

## Failure edge to 4-execute (2026-12-13)

**Red evidence:**

```
Outside review round 2, finding 1 (required, concurrency): release-cli.yml:66 runs every test project in one 'dotnet test --configuration Release --no-build'. ci.yml:74-77 records the race this causes (backlog 156): Ryuk removes another project's SQL container, the runner's network changes, and an E2E page that is booting fails its downloads. ci.yml runs the E2E project alone for that reason. The package job needs the test job, so the race can stop a v0.1.4 release.
```

**Recovery task:** Task 6: split the release-cli.yml test step into E2E first, then the other projects with E2E filtered out, as ci.yml does (Outside round 2, finding 1).

- Task 6: done at efe49b7. Tests: release-cli.yml parses; the test job now runs E2E alone, then the rest with the same filter ci.yml uses. The release workflow has not run at this revision. Deferrals: none.
- Simplify: nothing to simplify. One step split in two, copied from ci.yml.
- Verify: workflow config only. YAML parse prints the two dotnet test commands; ci.yml runs the same two commands green on ubuntu-24.04. Verdict: pass.
- Document: boxes stay ticked. Task 5 record corrected (Outside round 2, finding 2). Nothing else to document.
