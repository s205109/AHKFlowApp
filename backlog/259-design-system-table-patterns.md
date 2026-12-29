# 259 - Design system table patterns

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A row with many profiles or categories grows over several lines, and an empty table does not say what to do next.
This item gives the tables the design system's chips with a "+2" button, its texts for an empty table, and its
capitals in column headers and field labels.

## User story

As an owner, I want each row to stay one line high and an empty table to tell me what to do next, so that I can
read a long list quickly and never wonder why it is empty.

## Acceptance criteria

- [x] In the desktop tables of Hotstrings and Hotkeys, the Profiles and the Categories cell show one chip, and a
      "+2" button for the rest. The chips do not wrap, so they never make a row higher than one line.
- [x] The chips are sorted by name, without a difference between capitals and small letters. The opened row of the
      two mobile lists shows all of them.
- [x] A profile is an outlined gray chip and a category a soft gray chip, on both pages and in both mobile lists.
      "All profiles" is a soft blue chip and "No profile" a soft amber one. Their words do not change,
      and neither does the hover text of "No profile". Hover on "All profiles" shows those words, because a narrow
      cell cuts them off.
- [x] The "No profile" chip takes the keyboard focus. It then shows the text that it shows on hover.
- [x] A category cell without a value shows "—", also in the mobile lists. A name that is too long ends in "…", and
      hover shows all of it.
- [x] The "+2" button is called "2 more categories" or "1 more profile". It opens a box with the other chips on
      hover, and a click, a tap, Enter or Space keeps the box open. A click elsewhere, a second click or Escape
      closes it. After Escape the focus is on the button, unless only hover opened the box. Then it stays where it is.
- [x] The box is never cut off by the table, and stays 8px inside the window, also for the last row. A list that is
      too long for it scrolls, also with the arrow keys, and the box says so.
- [x] Hotstrings, Hotkeys, Categories and Profiles say "No hotstrings yet. Add one to get started." when they are
      empty, each with its own word.
- [x] Hotstrings and Hotkeys say "No hotstrings match your search." when only a search is on, and "No hotstrings
      match the active filters." when another filter is on. "Clear filters" is under both. The table and the mobile
      list say the same.
- [x] After a failed load no page shows one of these texts.
- [x] Column headers and field labels show in capitals, with weight 600 and a letter spacing of 0.07em. They are 12px.
      Only a label inside an empty field is 16px, until it moves above the field. The text in the page does not
      change. The label of a checkbox, a switch or a radio button keeps its normal case.
- [x] Every new color has a contrast of at least 4.5:1 for text and 3:1 for the focus ring, in light and dark. The
      ring has it in a selected row too.
- [x] `docs/design/README.md` has a row for the order of the chips, and `docs/design/references/` holds the pictures
      of the kit that this item was built to.
- [x] `CHANGELOG.md` has a line about the tables, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The toasts and the login messages. The third item of the spec covers them.
- The message for an expired session. Backlog 258 covers it.
- The texts "No profiles yet." on Downloads, "No known shortcuts.", "No deleted items." and "No history yet.".
- A database change that stores the order of assigning.
- The height and the text size of a field, and the other content of the pages. App items A4 to A8 cover them.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 001 and 011, which are done. This is the second of three parts of app item A3 of
  the design-system adoption design of 2026-12-21, in the design-system repository.
- Based on `main`, which holds backlog 257 since 2026-12-28.
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true.
- The three items of A3 share one spec. Its sections "Table patterns" and "The three items" are about this item. The
  owner approved it on 2026-12-27, so this item has no design stage of its own.
- Spec: `docs/superpowers/specs/2026-12-27-design-system-shared-patterns-design-257.md`
- Plan: `docs/superpowers/plans/2026-12-28-design-system-table-patterns-plan-259.md`
