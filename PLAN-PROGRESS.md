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
The follow function in wwwroot/js/iconTooltip.js asks only about the center point of the button, so a
button that is partly under the app bar or partly outside the window shows no name.
Acceptance criteria 1 and 2 of the item ask for the name.
```

**Recovery task:** Fix 1: show the name while a part of the button is in view, with a browser test that fails first. The plan rule in Task 1 Step 5 that looks at the center only is replaced. Fix 2 (optional, Claude thread 2, CONFIRMED): check the names Save, Cancel and Edit of a Hotkeys row in HotkeysPageTests.

- Fix 1: done in `7169c6d5`. A button shows its name while any part of it is in view. The new browser test
  `Label_WhileOnlyAPartOfItsButtonIsInView_Shows` failed first. One older scroll step now hides the whole button.
- Fix 2: done in `2ce3b9ed`. `Grid_RowInInlineEdit_ShowsNoMarker` checks the names Edit, Save and Cancel. It failed
  with the name Edit blanked.
- Simplify: done in `4cf16711`. `:hover` replaces the stored mouse point. Left as is: a fixed 300 ms wait, as the
  older ones. Known limit: with the keyboard only, a button clipped on two sides at once can show no name.
- Verify: all 174 browser tests passed. Not tried: Firefox and a screen reader.
- Document: nothing to change. The `CHANGELOG.md` line and the frontend `CLAUDE.md` are still right.
- Gate green at `311786a1`.

## Failure edge to 4-execute (2027-01-02)

**Red evidence:**

```
Review round 2 at 23e298c0, Outside review finding 1, required and CONFIRMED.
The inView function in wwwroot/js/iconTooltip.js checks the center of the button and the middle of each side.
With the keyboard only, a button whose visible part is one corner has all five points covered, so it shows no name.
Acceptance criterion 2 of the item asks for the name.
```

**Recovery task:** Fix 3: for the keyboard focus, show the name while any part of the button is in view, a corner too, with a browser test that fails first.

- Fix 3: done in `5dbbfcac`. A grid of points over the button replaces the five fixed points. The changed browser
  test failed first, on the keyboard focus with only a corner in view.
- Simplify: nothing to simplify. The session checked the 20-line diff itself, without the review agents.
- Verify: all 174 browser tests passed. Not tried: Firefox and a screen reader. Known limit: with the keyboard only,
  a very small visible piece of a round corner can still show no name.
- Document: nothing to change. The `CHANGELOG.md` line and the frontend `CLAUDE.md` are still right.
- Gate green at `b4bb4197`. Build, format, PowerShell suites and coverage ran at `5dbbfcac`. Only a blank line in
  this file changed after them, so the diff check and the browser tests ran at `b4bb4197`.
