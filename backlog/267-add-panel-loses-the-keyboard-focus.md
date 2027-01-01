# 267 - Add panel loses the keyboard focus

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

On Known shortcuts, no control has the keyboard focus after Add opens the panel, or after Cancel closes it. A keyboard user
then needs three Tabs to reach the first field, and lands in the table after Cancel.

## User story

As an owner who works with the keyboard, I want the focus to go to the Key field when I open the Add panel and back to Add
when I close it, so that I can record a shortcut without looking for my place.

## Acceptance criteria

- [ ] After Add the focus is in the Key field.
- [ ] After Cancel the focus is on the Add button.
- [ ] After a good Save the focus is on the Add button. After a Save with an error the panel stays open, and the focus does
      not go to the page body.
- [ ] The list of suggestions of the Key field does not open by itself.
- [ ] `CHANGELOG.md` has a line about the focus, and `wwwroot/changelog.json` agrees with it.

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
