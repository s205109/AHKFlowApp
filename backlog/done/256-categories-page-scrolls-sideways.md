# 256 - Categories page scrolls sideways

## Metadata

- **Epic**: Design system adoption
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 9-ship

## Summary

In a narrow window, Categories is wider than the window, so the whole page scrolls sideways. Two buttons
of the table pager stick out: "next page" and "last page". After this item the page fits, and every
button of the pager can be used.

## User story

As an owner, I want the Categories page to fit in a narrow window, so that I can go to the next page of
the table without scrolling sideways.

## Evidence

When this item was filed, the pager was a `MudTablePager` with its default settings
(`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Categories.razor:90`, "<MudTablePager />"). <!-- citation-check:ignore: this item changed the line -->

Measured on 2026-12-27 at each window width from 600 to 768px, in a throwaway copy. The page scrolls
sideways at these widths:

| Menu | With the page space of today | With the page space of backlog 255 |
|---|---|---|
| Open | 600 to 729px | 600 to 733px |
| Folded | 601 to 612px | 601 to 616px |

Most of the defect is on `main` today. The open menu of backlog 253 stands beside the page from 600px,
and leaves less room for the table.

The table is for 8 categories. A longer list makes the pager wider: with 1,000 categories the page
scrolls in every window from 600 to 768px beside the open menu, and from 601 to 682px beside the folded
menu. A phone has the same defect, from 417 to 429px with 8 categories and to 498px with 1,000.

**Cause, seen in the browser on 2026-12-27.** The style sheet of MudBlazor 9.3.0 keeps the bar of the
pager on one line (`flex-wrap: nowrap`). It also stops the parts of the bar from becoming narrower
(`flex-shrink: 0`). The bar only wraps in a window of 416px or less. The box around the bar has
`overflow: auto`, but it is an inline box, so that does nothing and the whole page scrolls. When the bar
may wrap, no window from 320 to 768px scrolls sideways.

## Acceptance criteria

- [x] No window from 600 to 768px scrolls sideways on Categories, with the menu open and with the menu
      folded.
- [x] Each button of the pager is visible and works at those widths.
- [x] No window from 320 to 599px scrolls sideways on Categories either. "First page" and "last page" stay
      hidden there, as today.
- [x] The space around the page stays as the design system says. The fix takes no room from it.
- [x] A browser test in `tests/AHKFlowApp.E2E.Tests` covers the affected widths, with the menu open and
      with the menu folded. It fails without the fix.

How the boxes were checked: `CategoriesPagerFlowTests` measures chosen widths from 320 to 768px on this
branch. Each width from 320 to 768px was measured while planning, in a copy of `main` at `a7bc936f` with
the same class and styles.

## Out of scope

- The page widths and the space around a page. Backlog 255 covers them.
- The app bar and the menu. Backlog 253 made them.
- The pagers of the other pages.
- A card list for Categories in a narrow window, as Hotstrings, Hotkeys and Known shortcuts have.

## Notes / dependencies

- **This item merges before backlog 255** (draft pull request 541, branch
  `feature/wt-page-widths-from-the-design-system`). Then the four extra widths for each form of the menu
  are never deployed.
- **Leave some room in the fix.** Backlog 255 moves the page 4px to the right. The acceptance criteria of
  this item must still be true after that. Backlog 255 merges `main` into its branch and runs the browser
  test of this item again.
- **Known shortcuts is not the same case.** It does not scroll sideways, and it also has a
  `MudTablePager`. But it hides that table and its pager below 960px, and shows a card list instead
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutsContent.razor.css:9`, "@media (max-width: 959.95px) {").
  So it does not show how to make the pager fit from 600 to 768px.
- **MudBlazor hides two buttons at 600px.** In a window of 600px or less, it hides the "first page" and
  "last page" buttons of a table with the default `Breakpoint`. The second criterion asks for each button,
  also at 600px. The plan must say how the fix handles that one width.
- Needs no design-system item. This is a correction of a broken page, and `docs/design/DESIGN.md` says
  nothing about a pager.
- Found while planning backlog 255. A review of that plan on 2026-12-27 advised a separate item with its
  own pull request.
- Spec: none — moderate fix, and the measurements above show the defect.
- Plan: `docs/superpowers/plans/2026-12-27-categories-page-scrolls-sideways-plan-256.md`
