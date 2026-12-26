# Plan progress: backlog 253

Plan: `docs/superpowers/plans/2026-12-26-design-system-shell-plan-253.md`

- Task 1 (two menu forms, bar of 56px): done at 53c07092. Tests: `ShellFlowTests` 3 and `KeyboardAccessFlowTests` 5 pass; three mutations each failed a named test. Deferrals: none.
- Task 2 (menu in sections): done at 2effb1c0. Tests: `NavMenuTests` 1, `ShellFlowTests` 3, `ActiveMenuLink` 1 and `KeyboardAccessFlowTests` 5 pass. Deferrals: none.
- Task 3 (the bar): done at 3def4bbe. Tests: all 1267 UI unit tests and 17 related browser tests pass; the published offline list names both logo files. Deferrals: the bar's fit checks come with Task 4.
- Task 4 (the account menu): done at bab5831c. Tests: all 1272 UI unit tests pass; `ShellFlowTests` 4 and `KeyboardAccessFlowTests` 5 pass; a smaller touch area failed the bar test. Deferrals: a look at the right arrow on the Settings page comes with Task 5.
- Task 5 (other tests, pictures, records): done at ee72b823. Tests: all browser tests ran, 111 of 112 passed; the chips test got two more categories and its class passes (9387e84f). The app was compared with the kit; two differences were fixed at 32454b32. Deferrals: on the Settings page the right arrow on "Settings" leaves the menu open.
- Simplify: done at b9e5fccf. Duplicate code and styles were removed, with no change in behaviour.
- Final review: two defects found and fixed at 600b071a. The account menu stayed open after browser Back. The arrow keys scrolled the page after the app closed the menu. Each had a check that failed first.
- Verify: browser flow tests and UI unit tests, the artifacts AGENTS.md names. Verdict: passed. All 1272 UI unit tests and 112 browser tests pass.
- Document: every acceptance box is ticked. The documents, the changelog and the kit pictures are in ee72b823. The review fixes need no document change.
- Gate: green at 600b071a.

## Failure edge to 4-execute (2026-12-26)

**Red evidence:**

```
Claude review round 1 of bf74a491 (pullrequestreview-6515278554).
1. Account menu computed max-width: none. Width 576px at 1366px and 618px at 768px, limit 320px.
2. docs/design/README.md has no row for the 8px corners or for the section title type.
3. design-system.css uses (pointer: coarse), so a laptop with a touch screen and a touchpad gets no 44px areas.
```

**Recovery task:** Review round 1: keep the open account menu at most 320px wide, add the two rows to the table of differences, and give a touch laptop the 44px areas. Each behaviour change gets a browser check that fails first.

- Simplify: nothing to simplify. The review fixes are two style rules, two table rows and two browser checks.
- Review round 1 fixes: done at 00d368ca. The account menu stays 320px wide at most. A touch laptop gets the 44px areas. The table of differences names the corners and the section titles. Each behaviour change had a browser check that failed first.
- Verify: browser flow tests and UI unit tests. Verdict: passed. All 1272 UI unit tests and 112 browser tests pass.
- Document: `docs/design/README.md` has the two new rows. The ticked boxes now also hold on a touch laptop.
- Gate: green at 00d368ca. The whitespace check ran again after this file lost its last blank line.

## Failure edge to 4-execute (2026-12-26)

**Red evidence:**

```
Outside review of 1eee3c98, checked with a temporary browser probe.
The account menu has no height limit and overflow: hidden (design-system.css).
320x256, 80-character name: Log out cannot be reached. 568x320 and 683x300, 250-character name: Log out cannot be reached. 320x256, 250-character name: Settings and Log out cannot be reached.
```

**Recovery task:** Outside review: limit the account menu to the height of the window and let it scroll, with a browser check at 320x256 that fails first.

- Simplify: nothing to simplify. The fix is three style lines and one more step in a browser check.
- Outside review fix: done at 15b0a308. The account menu is no higher than the window, and scrolls. The browser check at 320x256 failed first.
- Verify: browser flow tests and UI unit tests. Verdict: passed. All 1272 UI unit tests and 112 browser tests pass.
- Document: nothing to document.
- Gate: green at 15b0a308. The whitespace check ran again after this file lost its last blank line.
