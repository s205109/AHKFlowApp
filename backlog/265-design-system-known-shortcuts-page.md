# 265 - Design system known shortcuts page

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

The Known shortcuts page has the header, the gate and the toasts of the design system, but its fields, chips, row
buttons and table still have the look of MudBlazor. This item gives the page the look of the design kit. What the page
does stays the same.

## User story

As an owner, I want the Known shortcuts page to look like the rest of the design system, so that I can read a long
list quickly and use the same kinds of fields and buttons on every page.

## Acceptance criteria

- [x] The text under the title has muted ink and is at most 760px wide.
- [x] From 960px the search field is at the right of the toolbar and at most 360px wide. Below 960px it has the full
      width.
- [x] The search field and the four fields of the Add panel have a border on all sides and are 40px high. The text is
      14px, and 16px below 600px. With the focus a field has a blue border and the blue ring.
- [x] The label of a field stands in capitals in the border, also when the field is empty. The ring does not run through
      it. On focus the label is blue.
- [x] The title of the Add panel is 20px with weight 500. The four checkboxes go on to a next line when there is no
      room.
- [x] "Yours" is a soft green chip with green text. "Built in" and "Silenced" are soft neutral chips with muted ink.
- [x] A button in a row is 36px with an icon of 20px. On a touch screen it reacts in an area of 44 by 44px.
- [x] A row of the table with one line of text is 45px high, including its line. The header row is 40px high
      when its names take one line.
- [x] A combination shows in code font without a box, in the table and on the cards.
- [x] The columns of the table have fixed widths. A text of 60 or 200 characters without a space breaks inside its
      cell, and the table does not get wider than its panel, also at 960px with the menu open.
- [x] After a failed load the error shows once, in place of the table, the cards and their page buttons. Reload stays, and
      it keeps the text of the search.
- [x] A search that finds nothing says "No known shortcuts match your search.", in the table and in the cards. This text
      does not show while a load runs, after a failed load, or when the search holds only spaces.
- [x] The page buttons under the cards are centered, and the current page is solid green.
- [x] Every new color has a contrast of at least 4.5:1 for text and 3:1 for the focus ring, in light and dark, also on
      a row under the mouse. That includes the label on focus and the placeholder.
- [x] No other page changes its look, and neither does the key picker on the Hotkeys page and in its dialog.
- [x] `docs/design/references/` holds the pictures of the kit that this item was built to. `docs/design/README.md` has a
      row for each place where the page differs from the design on purpose.
- [x] `CHANGELOG.md` has a line about the page, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- What the page does: the API, the list of built-in shortcuts, and the rules for a new record.
- The warnings about known shortcuts on the Hotkeys page and in its dialog. App item A5 covers them.
- The path warning. App items A5, A6 and A7 cover it.
- The message for an expired session. Backlog 258 covers it.
- The height of normal buttons, the keyboard focus around the Add panel, and errors at each field of that panel. Each is an
  item of its own.
- The fields and the rows of the other pages. App items A5 to A8 add the shared classes there.
- A new copy of `DESIGN.md`. The changes since the copy are not about this page. App item A5 takes the new copy.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 002, which is done. This is app item A4 of the design-system adoption design of
  2026-12-21, in the design-system repository.
- Based on `main` at `7a6725ce`, which holds backlog 257, 259 and 262 (A3).
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true.
- Backlog 259 made the soft neutral chip and the capitals of a field label. This item uses them.
- The owner answered the questions of the design stage on 2026-12-30.
- Spec: `docs/superpowers/specs/2026-12-30-design-system-known-shortcuts-page-design-265.md`
- Plan: `docs/superpowers/plans/2026-12-30-design-system-known-shortcuts-page-plan-265.md`
