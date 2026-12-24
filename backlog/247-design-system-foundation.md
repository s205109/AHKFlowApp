# 247 - Design system foundation

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

The app uses almost nothing of its design system: three brand colors, one background and the Inter
font. This item gives every page the design system's colors, type and shared styles, in light and dark.
No page layout changes.

## User story

As an owner, I want the app to have the look of its design system on every page, so that text and
buttons are easy to read in light and dark, and later page work starts from one shared base.

## Acceptance criteria

- [x] One hand-written `MudTheme` class holds the light palette, the dark palette, the typography,
      the shadows, the layout properties and the z-index values of `DESIGN.md`. Only the app bar
      height stays at 64px until A2. A comment names the design-system commit it matches. `MainLayout.razor` holds no theme values.
- [x] Code blocks, inline code, keycaps, the focus ring, tabular figures and slashed zeros have the
      look of `DESIGN.md`, in light and dark. The one exception is Home's command block, which stays
      dark in both themes.
- [x] All reading text is Roboto, and `wwwroot/index.html` does not load Inter. Code uses Consolas
      from the user's machine, with monospace fallbacks. The app serves no Consolas file.
- [x] The text of every enabled filled, outlined and text button has a contrast of at least 4.5:1 at
      rest, on hover, on keyboard focus and while pressed, in light and dark.
- [x] Every dialog title is 20px from 600px wide, and 18px below that, also the titles that MudBlazor
      writes itself.
- [x] Every page has one `<h1>`, its title. After a click in the menu, focus goes to that title. On
      the first page load, the first Tab still reaches the skip link.
- [x] Every control that showed a focus ring before still shows one, and the ring has a contrast of
      at least 3:1 against what is around it, the app bar included.
- [x] The app bar has the design system's colors: white in light, and the dark surface color in dark.
- [x] Every Delete button is copper, also the one inside a confirmation. Red is used only for errors
      that the system reports. In a delete confirmation, Cancel has the first focus.
- [x] `docs/design/DESIGN.md` is an unchanged copy of the design system's file.
      `docs/design/README.md` names the commit it came from and says when to refresh it.
- [x] `AGENTS.md` has a rule that an item that changes the UI names the design-system item it builds
      on, or says why it needs none.
- [x] `docs/architecture/claude-design-brief.md` says at the top that `docs/design/DESIGN.md`
      replaces it.

## Out of scope

- Removing Bootstrap. Backlog 248 covers it, and it ships first.
- Outlined icons. Backlog 249 covers them, after this item.
- Page layouts, the app bar's layout, the navigation sections and the page widths. The next app
  item, A2 (the shell), covers them.
- The sign-in gate, the empty-state texts and the toast style. App item A3 covers them.
- A MudBlazor upgrade.
- A script that builds the theme from the design system's token file.

## Notes / dependencies

- Builds on design system backlog 001, which is done. This is app item A1 of the design-system
  adoption design of 2026-12-21, in the design-system repository.
- The theme today is in `src/Frontend/AHKFlowApp.UI.Blazor/Layout/MainLayout.razor`.
- **The focus ring has its own policy**, from backlog 168, in `wwwroot/css/app.css`. The look can
  change. What it covers must stay.
- `KeyboardAccessFlowTests` checks the ring's exact colors, so a new ring look changes that test.
- **The type roles do not line up.** Page titles use `Typo.h4` and dialog titles use `Typo.h6`. In
  `DESIGN.md` those roles are 20px and 14px, so new theme values alone would shrink every title.
  The spec gives each title its role.
- **Split decided at Design on 2026-12-24.** The work ships as three stacked items: 248 removes
  Bootstrap, then this item, then 249 changes the icons.
- Spec: `docs/superpowers/specs/2026-12-24-design-system-foundation-design-247.md`
- Plan: `docs/superpowers/plans/2026-12-24-design-system-foundation-plan-247.md`
