# 253 - Design system shell

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 2-design

## Summary

The app bar, the menu and the page widths do not look like the design system yet. This item gives the
app the design system's shell: a 56px bar with the logo, an account menu, a menu in sections that folds
to icons, and three page widths.

## User story

As an owner, I want the bar, the menu and the page widths to look and work the same on every page, so
that I find a page quickly and the text has room, also on a phone.

## Acceptance criteria

- [ ] The app bar is 56px high at every window width, over the full window, in the surface color, with
      a 1px line under it. Nothing in the bar is cut off or wraps at 375, 768 and 1440px. Only the name
      in the greeting may end in "…" when it is long.
- [ ] The left corner of the bar shows the logo mark and "AHKFlowApp" as text, above the menu and as
      wide as the menu.
- [ ] A signed-in user has an account menu behind a round button with initials. It shows the name,
      "Settings" and "Log out". A signed-out user has an outlined "Log in" button instead.
- [ ] The account button has the name "Account" and tells a screen reader whether its menu is open. Enter
      and Space open the menu. Escape closes it, and the focus goes back to the button.
- [ ] On a local install the account menu shows "Local install: you are always signed in." and no "Log
      out", also not a disabled one.
- [ ] In a window wider than 900px the bar shows the name of the environment, except when that is
      `Production`.
- [ ] The menu has the sections Editor, Scripts and System, with Home above them. It lists the same
      eleven pages as before.
- [ ] From 600px wide the menu is open at the start, and the menu button folds it to a 72px column of
      icons. Each icon keeps its page name for a screen reader and in a tooltip. A folded menu is still
      folded after the window was below 600px.
- [ ] Below 600px the menu is closed at the start. It opens over the page, under the bar, and closes
      after a click on a link and with Escape. After Escape the focus goes back to the menu button.
- [ ] Below 600px, Tab does not reach the page behind an open menu, and does not reach the links of a
      closed one.
- [ ] On a touch screen every control in the bar, the menu and the account menu reacts in an area of at
      least 44 by 44px, at every window width. The areas do not overlap.
- [ ] The active menu link is green on a green tint, in light and dark, with a contrast of at least
      4.5:1.
- [ ] Data pages, Home, Downloads and Profiles are at most 1600px wide, Health and Changelog 760px, and
      Settings 560px. All start at the same left edge.
- [ ] Every outlined and text button in primary, secondary and tertiary has the tint and the label
      color of `DESIGN.md` on hover, on keyboard focus and while pressed, in light and dark.
- [ ] `docs/design/DESIGN.md` is an unchanged copy of the design system's file at the commit that
      `docs/design/README.md` names. The README's table of differences holds only differences that still
      exist.
- [ ] `docs/design/references/` holds the pictures of the kit that this item was built to, each set with
      its commit, viewport, theme, signed-in state and page state.
- [ ] The skip link is still the first Tab stop. `data-test="app-shell"`, `data-test="app-title"` with
      exactly "AHKFlowApp", and the names of the menu button and the theme button are unchanged.

## Out of scope

- The page-header row, the sign-in gate, the empty-state texts and the toast style. App item A3 covers
  them.
- The content of the pages. App items A4 to A8 cover it.
- The segmented theme control on Settings.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 001 and 010, which are done. This is app item A2 of the
  design-system adoption design of 2026-12-21, in the design-system repository.
- The app's own base for this work is backlog 247, 248, 249 and 252.
- Backlog 168 owns the skip link, the focus ring and the button names. Backlog 170 owns the product
  name. Their acceptance criteria stay true.
- **This item becomes three.** The owner decided that on 2026-12-25. The hover colors with the new copy
  of `DESIGN.md` go first, in an item of their own. The page widths go last, in another one. Their
  criteria leave this item when those two are filed.
- Spec: `docs/superpowers/specs/2026-12-25-design-system-shell-design-253.md`
- Plan: to be written at Plan.
