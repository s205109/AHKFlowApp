# 267 - Add panel loses the keyboard focus

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

On Known shortcuts, no control has the keyboard focus after Add opens the panel, or after Cancel closes it. A keyboard user
then needs three Tabs to reach the first field, and lands in the table after Cancel.

## User story

As an owner who works with the keyboard, I want the focus to go to the Key field when I open the Add panel and back to Add
when I close it, so that I can record a shortcut without looking for my place.

## Acceptance criteria

- [x] After Add the focus is in the Key field.
- [x] After Cancel the focus is on the Add button. With the exception below.
- [x] After a good Save the focus is on the Add button. After a Save with an error the panel stays open, and the focus does
      not go to the page body. With the exception below.
- [x] The list of suggestions of the Key field does not open by itself.
- [x] `CHANGELOG.md` has a line about the focus, and `wwwroot/changelog.json` agrees with it.

**Exception to the second and the third criterion,** agreed by the owner on 2027-01-01: "After Cancel or a good Save the
focus goes to Add when Add is on, unless the owner has gone to another control that stays on the page." Without it, the
focus can go to a button while the owner types, and the next space presses the button.

The other criteria were checked against the same exception. The focus goes to the Key field in the render right after Add,
so the owner has no time to go to another control. The plan lists one rare case in which the list of keys still opens by
itself, under "Known limits": an Enter goes down in one window and goes up in another, two times in a row.

**Known gap in the tests,** from Review round 2. `AddPanelOfKnownShortcuts_AfterAClickBesideTheControls_KeepsTheFocus`
clicks the page title, but the title does not take the focus there. It takes the focus only after a navigation inside the
app, and the test opens the page with a page load. So no test fails when `h1` is removed from `isFree` in
`keyboardFocus.js`.

**Declined from the Outside review,** optional finding 1. No browser test moves the focus elsewhere while a good Save runs.
The finding is correct. It is declined because a good Save uses the same check as a Save with an error and Cancel,
`ahkFlowFocus.isFree`, and tests cover those two. A new test would only catch a later change that skips the check.

## Out of scope

- The look of the panel. Backlog 265 covers it.
- Errors at each field. Backlog 268 covers them.
- The edit rows of the other pages.

## Notes / dependencies

- Cause: the Add button is turned off while the panel is open
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutsContent.razor:16`, "_adding || _busy"). A
  browser takes the focus away from a button that is turned off. Cancel goes away together with its panel. No code moves the
  focus in either case.
- Seen in the browser on 2026-12-30. After Add the active element is `BODY`, and the next three Tabs go to Reload, Search and
  Key. After Cancel it is `BODY` again, and the next Tab goes to the first bell in the table.
- After Escape in the delete question the focus goes back to the bin. That works already.
- Needs no design-system item. It changes where the focus goes, and not how the page looks.
- Based on backlog 265, which changes the same panel.
- Spec: none — the criteria say where the focus goes.
- Plan: `docs/superpowers/plans/2026-12-31-add-panel-keyboard-focus-plan-267.md`
