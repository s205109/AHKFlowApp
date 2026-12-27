# 255 - Page widths from the design system

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A page is as wide as the window, except the card on Settings. This item gives each page one of the design
system's three widths, and the same space around it.

## User story

As an owner, I want text and forms to keep a comfortable width on a wide screen, so that I can read a page
without following very long lines.

## Acceptance criteria

- [x] Data pages, Home, Downloads and Profiles are at most 1600px wide, Health and Changelog 760px, and
      the card on Settings 560px.
- [x] All pages start at the same left edge, also in a window of 2560px.
- [ ] The space around a page is the same on every page: 20px above, 28px at the sides and 64px below. On
      a phone it is 16px.
      Not ticked: the layout gives every page this space, but on Categories the pager is wider than the
      page. From 600 to 733px with the menu open, and from 601 to 616px with the menu folded, the window
      scrolls sideways and the space at the right is lost. The plan measured this on 2026-12-27. The
      Categories item fixes it. Tick this box after that pull request merges and `main` is merged in here.
- [x] A new page gets the 1600px limit without extra work, and the frontend `CLAUDE.md` says how a page
      picks another one.
- [x] `CHANGELOG.md` has a line about the page widths, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The app bar and the menu. Backlog 253 covers them.
- The content of the pages. App items A4 to A8 cover it.
- The full-screen dialogs.

## Notes / dependencies

- Builds on design system backlog 001, which is done. It is a part of app item A2 of the design-system
  adoption design of 2026-12-21, in the design-system repository.
- Based on `main`, which holds backlog 253 and 254 since 2026-12-26. The width that a page gets depends
  on the menu of 253.
- Categories scrolls sideways in a narrow window, because its pager is too wide. That gets its own item,
  and its pull request merges before this one. The new page space makes the defect 4px wider.
- The spec is shared with 253 and 254. Its section "Page widths" is about this item.
- Spec: `docs/superpowers/specs/2026-12-25-design-system-shell-design-253.md`
- Plan: `docs/superpowers/plans/2026-12-27-page-widths-from-the-design-system-plan-255.md`
