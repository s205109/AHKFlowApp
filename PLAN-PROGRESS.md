# Progress: 262 design system toasts and login messages

- Task 1: done at 680b90b8. Tests: none, only pictures and docs. Deferrals: none.
- Task 2: done at b4a49bcf. Tests: 1334 component tests and 5 browser tests passed. The new tests failed first. Deferrals: none.
- Task 3: done at fd0479b6. Tests: 13 sign-in and shell browser tests and `SetupEntraApp.Tests.ps1` in both PowerShells passed. The new tests failed first. Deferrals: none.
  Timing for `baselineSeconds` (0.68, 0.63 and 0.58 s), checks before and after:
  - `Done: on mains power (battery status 2); CPU 7 % average over 7 samples in 10.5 s, limit 20 %; top process names by CPU during the sample, of those still running: com.docker.backend 1.6 %, MsMpEng 1.2 %, pwsh 0.5 %, svchost 0.4 %, System 0.3 %; commit charge 29 of 35.9 GB; free memory 11 GB; 11 claude processes; power scheme Balanced. Start time: 2026-12-29T16:43:04.0451365+00:00`
  - `Done: no power source change since 2026-12-29T16:43:04.0451365+00:00; on mains power (battery status 2); CPU 11.6 % average over 7 samples in 10.4 s, limit 20 %; top process names by CPU during the sample, of those still running: MsMpEng 1.6 %, Memory Compression 0.9 %, System 0.5 %, pwsh 0.4 %, claude 0.4 %; commit charge 29.2 of 35.9 GB; free memory 11 GB; 11 claude processes; power scheme Balanced.`
- Task 4: done at dd301fec, with the fix 0b84d6a5 (Close button as in the kit). Tests: the toast and profile delete browser tests passed. The new height assertion failed first. Deferrals: none. Pictures of kit and app: `.superpowers/toasts-and-login-262/`, with `differences.md`.
- Task 5: done at 763aab66. Tests: none. The owner did the real login, the logout and the Narrator check on 2026-12-30 and reported "all as expected". `AHKFlowApp-dev` now has both logout addresses and still has both login addresses. Deferrals: none.
- Closing step 1 (simplify): done inline, without subagents, as the owner asked. One correction: a missing space in `tests/powershell-suites.json`.
- Closing step 2 (verify): all 127 browser tests pass at 0a4340a4, 0 failed, with `main` merged in (backlog 260). The owner did the real login, the logout and the screen reader check.
- Closing step 3 (document): the frontend `CLAUDE.md`, `CHANGELOG.md`, `docs/design/README.md` and `docs/deployment/entra-setup.md` changed in Tasks 1, 3 and 4. All 15 boxes are true. Nothing more to document.
- Gate green at bf8f595a: build 0 warnings, format, 78 PowerShell suites with 0 reused, coverage (line 94.9%, branch 81.9%) with all 127 browser tests in it, `git diff --check origin/main...HEAD`. 19 suites were slower than their time budget, which only warns.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review round 1 of 84825ebd, finding 1 (required, correctness): when /authentication/login-callback opens while no login is running, 'Signing you in…' stays and covers the whole window. Seen in the browser with the login script of the package: after 12 s the page is still there, 'Log in' in the bar is covered, and the layer has no button.
```

**Recovery task:** R1: 'Signing you in…' gets a 'Back to home' button after 10 seconds, with a component test for the time and a check in the browser. R2 (finding 2, optional, same pass): the focus ring of the Close button is inside the button on a touch screen, because the toast cuts off what is outside it.

- R1: done at c30dc9ab. Tests: `SigningInTests` failed first and passes now. In the browser, with the login script of the package, the button shows after 10 seconds and goes to Home.
- R2: done at 09853bad. Tests: none new, it is only visual. A picture with touch shows the whole ring at 44 x 44px in a 46px toast. Without touch nothing changed.
- Closing step 1 (simplify): done inline, nothing to simplify.
- Closing step 2 (verify): both fixes seen in the running app, as R1 and R2 say. The Gate runs all browser tests.
- Closing step 3 (document): a row in `docs/design/README.md` and a sentence in the item. All 15 boxes are true.
- Gate green at a624852f: build 0 warnings, format, 78 PowerShell suites (77 run, 1 reused), coverage (line 94.9%, branch 81.9%) with the browser tests in it, `git diff --check origin/main...HEAD`.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Outside review of 4361219f. Finding 1 (required, data loss): with a stand-in for az that answers nothing, null or text that is not JSON with exit code 0, setup-entra-app.ps1 replaces the list, and a custom address is gone without an error. Finding 2 (required, correctness): while 'Signing you in...' covers the app, Tab reaches 15 hidden controls before 'Back to home', and Enter on the hidden Settings link opens that page.
```

**Recovery task:** R3: setup-entra-app.ps1 updates the addresses only after it read a JSON list, with the unreadable answers in SetupEntraApp.Tests.ps1. R4: the app behind 'Signing you in...' is hidden, so the keyboard and a screen reader do not reach it, with a check in the browser test of the waiting login.

- R3: done at 3bc25324. Tests: `SetupEntraApp.Tests.ps1` has five unreadable answers. It failed first, and passes in both PowerShells. The real answer of `AHKFlowApp-dev` is accepted.
- R4: done at e412f9d6. Tests: `LogIn_AgainAfterAFailedLogin_GoesHome` presses Shift+Tab while the login waits. It failed first. All 5 login tests pass.
- Closing step 1 (simplify): done inline, nothing to simplify.
- Closing step 2 (verify): the tests of R3 and R4. Before the fix, the browser showed 15 hidden Tab stops.
- Closing step 3 (document): nothing to document. The behaviour that the item describes did not change. All 15 boxes are true.
- Gate at 964b4114: build 0 warnings, format, PowerShell suites and `git diff --check origin/main...HEAD` green. The first coverage run failed on 1 of 127 browser tests, `WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns`. The second run on the same commit is green (line 94.9%, branch 81.9%).
  Cause of the failure: an older bug on `main`. `HotkeysContent.razor` waits for the preferences before it starts to load the profiles, and Add already works then, so the dialog can open without profiles. Proven with both requests held back. This branch changes no hotkeys file, so the bug is not fixed here.
