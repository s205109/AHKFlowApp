# Plan progress: backlog 249

Plan: `docs/superpowers/plans/2026-12-24-use-outlined-icons-in-the-app-plan-249.md`

- Task 1 (outlined icons): done at 02abac0b. Tests: `FilledIconGuardTests` failed first, with 117 extra uses. The bell test passed with the bells swapped before its repair, and failed after it, on the filled and on the outlined bells. All 1257 tests in `AHKFlowApp.UI.Blazor.Tests` pass. Deferrals: none.
  - Ruling: the item names the design it builds on. 247 brought that rule to `AGENTS.md` after the plan was written. Cost if wrong: two lines in the item.
  - Ruling: `docs/design/DESIGN.md` still says that the app uses filled icons in most places. It is a copy that nobody edits here, so it stays until the next copy. Cost if wrong: one old sentence.
  - Ruling: no separate review at the end of Execute, which `superpowers:executing-plans` asks for. Stage 8 reviews the whole branch twice. Cost if wrong: a finding arrives one stage later.
- Closing steps: Simplify: nothing to simplify, the change is icon names plus one small test. Verify: 74 screenshots of the running app in `.superpowers/249/`, light and dark, at 1440px and 375px. Every icon is outlined, the default star and the activity dots are solid, and the five warning triangles are open. Document: the frontend `CLAUDE.md`, the changelog and the acceptance boxes are done.
- Gate green at 6cc4f888: build, format, all 77 PowerShell Suites, coverage 95% of lines, whitespace against main.
- Review round 1, both reviews, no required finding. Claude review finding 1, optional: declined with a reply. Claude review finding 2, optional: deferred to backlog 252. Outside review finding 1, optional: fixed at d87474df. The owner allowed that fix in Review on 2026-12-24.
- The icon test now fails when `Outlined.Star` is in `Profiles.razor` and `Downloads.razor`. All 1257 UI tests passed with that fault and the old pattern. Both pages are back to `Outlined.StarBorder`.
- Gate green at d87474df. All five steps passed: 77 PowerShell suites, 1 of them reused, and coverage 95% of lines.
