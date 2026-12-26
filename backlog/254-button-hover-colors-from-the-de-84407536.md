# 254 - Button hover colors from the design system

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

Outlined and text buttons do not have the design system's hover colors yet. This item gives them the
stronger tint and the darker label of the newer `DESIGN.md`, and brings that newer copy into the
repository.

## User story

As an owner, I want a button to change clearly when I point at it or reach it with the keyboard, so that
I see which button I am about to use and can still read its text.

## Acceptance criteria

- [x] Every outlined and text button in primary, secondary and tertiary has the tint and the label
      color of `DESIGN.md` on hover, on keyboard focus and while pressed, in light and dark. The label at
      rest keeps its color.
- [x] The label in those states has a contrast of at least 4.5:1 on the page, a card, a gray panel and a
      colored table row (a new row, a row in edit or a row under the mouse), in light and dark.
- [x] `docs/design/DESIGN.md` is an unchanged copy of the design system's file at the commit that
      `docs/design/README.md` names. The README's table of differences holds only differences that still
      exist.
- [x] `CHANGELOG.md` has a line about the hover colors, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The app bar and the menu. Backlog 253 covers them.
- The page widths. Backlog 255 covers them.
- Filled buttons, and the error color.

## Notes / dependencies

- Builds on design system backlog 010, which is done. It is a part of app item A2 of the design-system
  adoption design of 2026-12-21, in the design-system repository.
- The app's own base for this work is backlog 247, which brought the theme and
  `wwwroot/css/design-system.css`.
- This item goes first. Backlog 253 builds on the newer `DESIGN.md`.
- The contrast box does not cover the selected row on Hotstrings. That row has a tint of 18% of the
  primary color. In dark, the new labels would read 4.20:1 to 4.36:1 on it. No outlined or text button
  stands in that row today.
- The spec is shared with 253 and 255. Its section "Button hover colors" is about this item.
- Spec: `docs/superpowers/specs/2026-12-25-design-system-shell-design-253.md`
- Plan: `docs/superpowers/plans/2026-12-25-button-hover-colors-from-the-design-system-plan-254.md`
