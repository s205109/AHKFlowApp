# Plan 277: progress

- Task 1: done in `c0c42773`. Tests: six new tests, one guard test and five browser tests, and they failed before the
  code. All 1487 component tests and all 173 browser tests passed. The trial with faults in the script ended with
  `Done: 21 faults found`. Different from the plan: the changed old tests of Steps 7 and 8 went in before the code, so
  they were also seen to fail. Left for later: nothing.
- Task 2: done in `b810d2e2`, but not complete. Tests: no new test. The changelog data check passed, and the citation
  check on the item passed. The line in `src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md` is still open, because auto mode
  refused the edit. Its acceptance box is not ticked. Left for later: that line, and then the box.
- Simplify: done in `cb27349e`. One handler now serves `pointerdown` and `focusout`. The trial ran again with that one
  fault adjusted, and it ended with `Done: 21 faults found`.
- Verify: browser tests, as `AGENTS.md` asks for a UI flow. All 173 passed at `cb27349e`. Not tried: Firefox and a
  screen reader.
- Document: `CHANGELOG.md`, `changelog.json` and `docs/design/README.md` updated, 15 boxes ticked. The frontend
  `CLAUDE.md` is still open.
- Gate green at `cb27349e`.
- Task 2, the open line: the user allowed the edit on 2027-01-02, and the frontend `CLAUDE.md` now says how an icon
  button gets its name. The last box is ticked, and nothing is left from Task 2.
- Gate green at `94513d92`. Only Markdown changed since `cb27349e`, so all 78 PowerShell suites and the diff check ran
  again, and both passed.

## Failure edge to 4-execute (2027-01-02)

**Red evidence:**

```
Review round 1 at 8431433e, Claude thread 1 and Outside review finding 1, both required and CONFIRMED.
src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/js/iconTooltip.js:63 asks only about the center point of the button, so a
button that is partly under the app bar or partly outside the window shows no name.
Acceptance criteria 1 and 2 of the item ask for the name.
```

**Recovery task:** Fix 1: show the name while a part of the button is in view, with a browser test that fails first. The plan rule in Task 1 Step 5 that looks at the center only is replaced. Fix 2 (optional, Claude thread 2, CONFIRMED): check the names Save, Cancel and Edit of a Hotkeys row in HotkeysPageTests.

