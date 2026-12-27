# 257 - Design system shared patterns

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 2-design

## Summary

Some patterns return on almost every page, and they do not look like the design system yet. This item
gives the app the design system's page header, sign-in gate, chips in a table cell, texts of an empty
table, toasts, and capitals in column headers and field labels.

## User story

As an owner, I want each page to open, fill, stay empty and report back in the same way, so that I
understand a page I have not used before at once.

## Acceptance criteria

The Design stage makes these exact. The section "Open in the Design stage" names what is not decided yet.

- [ ] Every page in the menu opens with the page header of `DESIGN.md`: the title, and on the pages with
      a list also a live count on the same baseline. The title is the only `h1` and is there from the
      first moment.
- [ ] A signed-out user sees the sign-in gate in place of the page body on Hotstrings, Hotkeys, Known
      shortcuts, Downloads, Profiles, Categories and Recycle Bin. Those pages then show no toolbar, no
      table and no error, and send no request for data.
- [ ] A signed-in user never sees the gate, also not for a moment while a page starts.
- [ ] Settings, Home, Health and Changelog show no gate and work signed out.
- [ ] A row in the desktop tables of Hotstrings and Hotkeys shows at most one profile chip and one
      category chip, and a "+N" control for the rest. The control works with a mouse, a finger and the
      keyboard, has a name for a screen reader, and closes with Escape.
- [ ] An empty table says something else than a table that a search or a filter made empty.
- [ ] A toast has the surface color, a 1px border and an icon in the status color. It never covers a
      floating button.
- [ ] A toast that names something to repair stays until the user closes it.
- [ ] Column headers and field labels show in capitals, and their text in the page keeps its normal case.
- [ ] `docs/design/DESIGN.md` is an unchanged copy of the design system's file at the commit that
      `docs/design/README.md` names. The README's table of differences holds only differences that still
      exist.
- [ ] `docs/design/references/` holds the pictures of the kit that this item was built to, each set with
      its commit, viewport, theme, signed-in state and page state.
- [ ] `CHANGELOG.md` has a line about what a user notices, and `wwwroot/changelog.json` agrees with it.

## Open in the Design stage

- Whether this work is one item or more. App items A1 and A2 each became more than one.
- Whose words an empty table uses, and what the count shows while a filter is on.
- How long an error toast stays.
- On which page a user comes back after "Log in".
- Which part of the header of Home belongs here.

## Out of scope

- The numbers on Home for a signed-out user, and the info alert there. App item A8 covers them.
- `Shared/RedirectToLogin.razor`, which never runs today, unless it gets in the way.
- The content of the pages. App items A4 to A8 cover it.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 001 and 011, which are done. This is app item A3 of the
  design-system adoption design of 2026-12-21, in the design-system repository.
- The app's own base for this work is backlog 247, 248, 249 and 252 (A1), and 253, 254 and 255 (A2).
- Backlog 168 owns the skip link, the focus ring and the button names. Its acceptance criteria stay
  true.
