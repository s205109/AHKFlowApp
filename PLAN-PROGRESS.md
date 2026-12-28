# Plan progress: backlog 257

Plan: `docs/superpowers/plans/2026-12-27-design-system-shared-patterns-plan-257.md`

- Task 1 (the new `DESIGN.md` and the pictures of the kit): done at 569681c7. Tests: `git hash-object --no-filters docs/design/DESIGN.md` equals the blob of the design commit; no file outside `docs/design/references/shell/` names 228a7fe; 15 pictures, each in the folder's `README.md`. Deferrals: none.
- Task 2 (the API returns both numbers): done at e7aba073. Tests: the two new query tests failed before the change (no `UnfilteredTotalCount`) and the longer API test failed (no `unfilteredTotalCount`); all pass after it. `test-fast.ps1 -Mode Integration` passes (401, 31, 258 and 25 tests), and all 228 CLI tests pass with no edit. Deferrals: none.
- Task 3 (one way to log in, and the gate): done at 8ef1fbe4. Tests: `SignInGateTests` did not build before the change (no `SignInGate`); they and `LoginDisplayTests` (13 tests) pass after it, with no change in what `LoginDisplayTests` asserts. Deferrals: none.
- Task 4 (the seven pages move behind the gate): done at f4cede12. Tests: the 7 rows of `SignedOutPagesTests` failed before the move; all 1281 UI tests and all 119 browser tests pass after it. In the page tests only the setup changed, and the old signed-out test of Known shortcuts is gone, because `SignedOutPagesTests` covers it. A test line of Task 3 changed, because `SnapshotEventGuardTests` refused a click on a `FindAll` element. Deferrals: none.
- Task 5 (the header, the counts and Home): done at 64a0fb21. Tests: `PageCountTests` did not build before the change (no `PageCount`); all 1291 UI tests and all 120 browser tests pass after it. `PageHeader_OnHotstrings_ShowsTheCountOfTheListOnTheScreen` was written after the code. It was proved by giving the mobile list the number of the table: the test failed, and the code was put back. Deferrals: none.
- Task 6 (the look beside the kit, and the records): done at 8b65ad3d. Tests: the changelog check passes; pictures of the app and the kit are in `.superpowers/shared-patterns-257/`; all seven gates show signed out, Home, Settings, Health and Changelog show none, and "Log in" shows the blue ring from the keyboard. One change: the gate text is balanced over its lines. Two differences from the kit stay: the gate is 320px high (the spec) and the kit's is 400px, and the app's 14px text has the letter spacing of `DESIGN.md`. Deferrals: none.
- Simplify: done at ad3bdfb3. `ListCount.All` replaces four repeated pairs, four content components lost a `@using` of their own namespace, and nine `Disabled` values lost extra parentheses. The four reviews ran inline, not as four agents, because the plan allows no subagents. One finding is left: `Shared/RedirectToLogin.razor` does not use `LogIn`, and the item puts that file out of scope.
- Verify: no exemption. The artifacts are `SignInGateFlowTests`, `ShellFlowTests.PageHeader_OnHotstrings_ShowsTheCountOfTheListOnTheScreen`, the query and API integration tests, `SignedOutPagesTests` and the pictures in `.superpowers/shared-patterns-257/`. No package has a known weakness. Roslyn reports errors only for types that Razor generates, and the build has none. "Log in" is proven with the sign-in stand-in only: a real login is checked by hand in the third item.
- Document: the frontend `CLAUDE.md`, `CHANGELOG.md`, `changelog.json`, the design `README.md`, `CONTEXT.md` (**Sign-in gate**) and the `dck-blazor-mudblazor` skill are updated. All 12 acceptance boxes are true and ticked.
- Gate: green at 919fc985. All five steps passed; line coverage 94.9%, branch coverage 81.9%, and the browser tests passed inside the coverage step. The first run failed in `CitationFreshness.Tests.ps1`: 16 citations in closed items pointed at page code that this item moved. Fixed in 919fc985, and in the plans repository for this item's spec.

## Failure edge to 4-execute (2026-12-28)

**Red evidence:**

```
Review round 1 at b6dfb530. Required and confirmed: (1) the router shows Authorizing... instead of the title and empty panel while the login state is unknown (App.razor); (2) the categories API gives unfilteredTotalCount equal to the matches under a search (ListCategoriesQuery); (3) Log in from a failed login returns to the earlier page, because RemoteAuthenticatorViewCore keeps its first request (Authentication.razor); (4) a timed-out API call throws out of ApiClientBase, so no failed load is reported; (5) the header count stays after the login state changes to signed out (Claude review).
```

**Recovery task:** R1 gated pages render while the login state is unknown; R2 categories query counts without the search; R3 a retry after a failed login takes its own return page; R4 ApiClientBase turns a timeout into a failed result; R5 the count hides when signed out and resets for a new load; R6 optional in the same pass: two redundant cache clears in Hotkeys, search value checked in the filtered-count tests, both counts checked in the Hotkeys endpoint test.

- Review round 1, R1 to R6: done at ff5a858d. Tests: before the change, the two new browser tests, the longer categories query test, the two timeout tests, the signed-out `PageCountTests` case and `SignInChangePagesTests` failed. The longer count tests failed when the mobile list was made to drop the search, and the line was put back. All 1301 UI tests and all 122 browser tests pass. Deferrals: the race between list loads is issue #544.
- Simplify: done, no change. The diff was read inline, because the plan allows no subagents.
- Verify: no exemption. The artifacts are `SignInGateFlowTests`, `SignInChangePagesTests`, `ApiTimeoutTests`, `ListCategoriesQueryHandlerTests` and `HotkeysEndpointsTests`. A real login is still checked by hand in the third item.
- Document: the frontend `CLAUDE.md`, `CHANGELOG.md` and `changelog.json` are updated. All 12 acceptance boxes are still true and ticked.
- Gate: green at a29bdba8. All five steps passed; line coverage 94.9%, branch coverage 81.9%, and the browser tests passed inside the coverage step.
- Review, round 2 at 450290c6: the Claude reviewer and the Outside review have no findings. CI was red in one browser test, which read two positions while the menu moved the page. Fixed in 6c66a2bc, a test change only.
- Gate: green at 6c66a2bc. All five steps passed; line coverage 94.9%, branch coverage 81.9%, and the browser tests passed inside the coverage step.

## Failure edge to 4-execute (2026-12-28)

**Red evidence:**

```
Outside review of 34dfb5d1. Required and confirmed: the mobile Hotkeys list sets its rows, waits for the shortcut list, and only then reports the count (HotkeysContent.razor LoadMobileAsync). A newer search can finish during that wait, and the older load then reports its count beside the newer rows.
```

**Recovery task:** R7 the mobile Hotkeys count is reported with its rows, before the wait for the shortcut list; a test finishes the older lookup last

- R7: done at 223291ce. `Header_WhenAnOlderMobileLoadEndsLast_KeepsTheCountOfTheRows` showed "200 total" instead of "0 of 9" before the change. All 1302 UI tests pass. The desktop table is not affected, because the grid cancels its older load. The Hotstrings mobile list has no wait between its rows and its count.
- The review's second finding, the Recycle Bin count that stops at 500 per item type, is declined: the header counts the rows that the page lists.
- Simplify: done, no change. One statement moved.
- Verify: no exemption. The artifact is the new test.
- Document: no change. The defect was never released, so `CHANGELOG.md` needs no line. All 12 acceptance boxes are still true and ticked.
- Gate: green at e4f29887. All five steps passed; line coverage 94.9%, branch coverage 81.9%, and the browser tests passed inside the coverage step.
