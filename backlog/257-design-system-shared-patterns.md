# 257 - Design system shared patterns

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI | API
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

The pages do not open in the same way yet, and a signed-out user sees dead buttons and an empty table. This
item gives each page the design system's header with a live count, and seven pages a sign-in gate. It also
brings the newer `DESIGN.md` into the repository.

## User story

As an owner, I want each page to say at the top what it is and how much it holds, and to say plainly when I
am signed out, so that I never take a page that knows nothing for an empty one.

## Acceptance criteria

- [x] Hotstrings, Hotkeys, Known shortcuts, Downloads, Profiles, Categories, Recycle Bin, Health, Settings and
      Changelog open with the same header: the title at 31px, or 26px below 600px, with 14px of space under it.
      The title is the only `h1` and is there from the first moment.
- [x] Hotstrings, Hotkeys, Categories, Profiles, Downloads and Recycle Bin show "{n} total" beside the title. No
      count shows while the first load runs, after a failed load, or signed out. A row that is not saved yet does
      not count.
- [x] On Hotstrings and Hotkeys the count is "{matches} of {total}" when a search or a filter hides something. The
      total is still right after an add, an import or a delete while a filter is on.
- [x] The API returns both numbers with a list of hotstrings or hotkeys, and counts only what the user owns. The
      output of the CLI does not change.
- [x] Home shows "Welcome to AHKFlowApp" in one style, with "AutoHotkey hotstring manager & CLI" under it.
- [x] A signed-out user sees the sign-in gate, with the text of the spec, in place of the page body on
      Hotstrings, Hotkeys, Known shortcuts, Downloads, Profiles, Categories and Recycle Bin. Those pages then show
      no toolbar, no table and no error, and send no request for data.
- [x] A signed-in user never sees the gate, also not for a moment while a page starts. Until the login state is
      known, the page shows its title and an empty panel, and sends no request for account data.
- [x] Settings, Home, Health and Changelog show no gate and work signed out.
- [x] "Log in" in the gate and in the bar returns the user to the page they were on. From a page under
      `authentication/` it returns to Home.
- [x] `docs/design/DESIGN.md` is an unchanged copy of the design system's file at the commit that
      `docs/design/README.md` names. The README's table of differences holds only differences that still exist.
- [x] `docs/design/references/` holds the pictures of the kit that this item was built to, each set with its
      commit, viewport, theme, signed-in state and page state.
- [x] `CHANGELOG.md` has a line about the header and the gate, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The chips in a table cell, the texts of an empty table, and capitals in column headers and field labels. The
  second item of the spec covers them.
- The toasts and the login messages. The third item of the spec covers them.
- The message for an expired session. It becomes its own item.
- The numbers on Home for a signed-out user, and the info alert there. App item A8 covers them.
- `Shared/RedirectToLogin.razor`, which never runs today.
- The content of the pages. App items A4 to A8 cover it.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 001 and 011, which are done. This is a part of app item A3 of the
  design-system adoption design of 2026-12-21, in the design-system repository.
- The app's own base for this work is backlog 247, 248, 249 and 252 (A1), and 253, 254 and 255 (A2).
- Backlog 168 owns the skip link, the focus ring and the button names. Its acceptance criteria stay true.
- **App item A3 is three items.** The owner decided that on 2026-12-27. This one ships first. The other two are
  filed when their work starts, and are based on this one. The three share one spec.
- Spec: `docs/superpowers/specs/2026-12-27-design-system-shared-patterns-design-257.md`
- Plan: `docs/superpowers/plans/2026-12-27-design-system-shared-patterns-plan-257.md`
