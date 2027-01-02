# 280 - Design system hotstrings page

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: complex
- **Stage**: 4-execute

## Summary

The Hotstrings page has the header, the chips and the messages of the design system. Its fields, row buttons, row in edit
and kind chip still have the look of MudBlazor. This item gives the page the look of the design kit, as backlog 273 did for
Hotkeys. It also makes the list on a phone and the full editor work with the keyboard. Backlog 279 gives the form of the editor,
the history and the import their look.

## User story

As an owner, I want the Hotstrings page to look and work like the Hotkeys page, so that I can read and change a hotstring
without learning a second kind of field, button or message.

## Acceptance criteria

- [ ] Page: the search field and the Kind filter have a border on all sides and are 40px high. From 960px, the search
      field is at most 360px wide. Below 960px, both take the full width.
- [ ] Page: a button in a row is 36px with an icon of 20px. On a touch screen it reacts in an area of 44 by 44px.
- [ ] Page: a trigger shows in code font without a box, in the table and in the list.
- [ ] Page: text that is cut off shows on hover. For a Text of more than 200 characters that is the part that the list holds.
- [ ] Page: a Text chip is grey. The text of each kind chip has a contrast of at least 4.5:1 in light and dark, also on a row
      under the mouse.
- [ ] Page: a selected row has no color of its own.
- [ ] Page: the signs beside a kind chip are never cut off.
- [ ] Page: the keyboard and a screen reader reach the meaning of the signs in the Kind column.
- [ ] Page: after a failed load without a row in edit, the error takes the place of the table and its pager. With a row in
      edit, the error stands above the table, and the row and the text that the owner typed stay. Add opens the full editor
      when the table is hidden. The same holds for an expired session, which has no error text on the page.
- [ ] Page: a failed load ends the selection, and "Delete N selected" goes. A good load after it shows the same page again, or
      the first page when that page does not exist any more.
- [ ] Page: from 960px to 1279px the table does not scroll sideways, and every row button is in view.
- [ ] Page: a replacement shows at most three lines. A usual row is 45px high.
- [ ] Page: from 960px to 1279px, Edit and Add open the full editor.
- [ ] List: a row opens and closes with the keyboard. Its button has `aria-expanded` and an arrow icon.
- [ ] List: in select mode the checkboxes have the look of the design, and a screen reader says how many hotstrings are
      selected.
- [ ] Row in edit: the row has the blue tint of the design, and a new row has the green tint. The fields have a border, also
      the field with more lines, and an error at a field is copper.
- [ ] Row in edit: Edit and Add put the focus in Trigger. After Cancel or Save it goes back to the pencil of that row, or to Add.
- [ ] Row in edit: the pencil of another row that opens in place is off, and says why. So typed text never looks saved.
- [ ] Row in edit: when the window gets narrower than 960px, "Resume edit" opens the full editor with the typed text. Edit on the
      same hotstring in the list does the same. Both are off while that row is being saved.
- [ ] Editor: the Tab key reaches every button of the title row, and it never leaves the editor.
- [ ] Editor: it opens with the focus in Trigger, or in "Raw definition" for a Raw. After "Close without saving" the focus is on the
      button that opened it. After Save it is on the pencil of that row. On a phone it is on Edit when the row is open, or on the
      arrow button when the row is closed. When the row is not on the page any more, it is on Add. "Close without saving" after
      "Resume edit" follows the rule of Save.
- [ ] Editor: after a Save that fails, the first message is in view. When it belongs to a field, that field has the focus.
- [ ] No other page changes its look, except where this item adds a shared class for a later item to use.
- [ ] `docs/design/references/hotstrings/` holds the pictures of the kit that this item was built to.
      `docs/design/README.md` has a row for each place where the page differs from the design on purpose.
- [ ] `CHANGELOG.md` has a line about the page, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The form of the editor, the history, the import, and the path warning in the editor. Backlog 279 covers them.
- The Hotkeys page and its dialogs. Backlog 273 and 274 did them.
- The path warning on Profiles. App item A7 covers it.
- The API, the rules for a hotstring, and the generated script.
- A MudBlazor upgrade.

## Notes / dependencies

- Builds on design system backlog 003, 009 and 014, which are done. This is the first half of app item A6 of the
  design-system adoption. The owner split A6 in two on 2027-01-02, in the same way as A5 (backlog 273 and 274).
- Comes before backlog 279. The numbers are the other way round, because the item that is filed last gives the worktree its
  number.
- Based on `main` at `2e8da86c`, which holds backlog 273, 274, 276, 277 and 278.
- Uses what backlog 273 and 277 made: `bordered-field`, `row-button`, `row-in-edit`, `roomy-table` and `data-tooltip`. It does not
  need `ChildRowRenderer`, because no message in this row needs more room than its cell.
- `DESIGN.md` did not change since design-system commit `b943a3efdb157a908dffae0ef67b67489a276cad`, so it needs no new copy.
- The path warning went to backlog 279 on 2027-01-02. The page itself has none: it stands under the Raw code in the editor.
- This item also repairs a fault that is on `main`. With a row in edit, a click on the pencil of another row leaves the typed text
  in the first row, as if it was saved.
- The keyboard repair of the editor came from backlog 279 on 2027-01-02, after a review of the spec. This item makes the editor the
  usual way to edit in a window of 960 to 1279px. It uses `EditDialogFrame`, which backlog 274 made.
- Backlog 258 keeps the row in edit after a failed load. Its acceptance criteria stay true.
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true.
- Spec: `docs/superpowers/specs/2027-01-02-design-system-hotstrings-page-design-280.md`
- Plan: `docs/superpowers/plans/2027-01-02-design-system-hotstrings-page-plan-280.md`
