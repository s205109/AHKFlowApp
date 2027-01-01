# 268 - Add panel shows errors at each field

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

The Add panel of Known shortcuts puts all errors together in one red alert above Save. The design system wants each error at
its own field.

The other forms of the app show each error at its field already. But a screen reader does not read it with the field.

## User story

As an owner, I want each error next to the field that it is about, so that I see at once what to change.

## Acceptance criteria

- [x] After Save, an error about Key, Used by or What it does shows under its own field, and the field has the error look of
      the design system.
- [x] An error that belongs to no field, such as a duplicate or a lost connection, still shows in the alert above Save.
- [x] The error of a field goes away when the owner changes that field.
- [x] A screen reader gets the error of a field together with the field.
- [x] The same is true for each field with an error in the hotkey dialog, in the hotstring dialog, and in the rows in edit on
      Hotkeys, Hotstrings, Categories and Profiles.
- [x] `docs/design/README.md` no longer lists the errors of this panel as a difference.
- [x] `CHANGELOG.md` has a line about the errors, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The rules for a new record and their words. The API decides them.
- The other forms of the app, except the tie between a field and its error.

## Notes / dependencies

- Builds on design system backlog 002, which is done. `docs/design/DESIGN.md`, "Inputs", has the look of an error. The kit
  still shows one alert here, so its page needs the same change.
- Today one method joins the messages of all fields to one text
  (`src/Frontend/AHKFlowApp.UI.Blazor/Services/ApiErrorMessageFactory.cs:13`, "string.Join("). The answer of the API holds the
  name of the field with each message.
- Based on backlog 265, which gives the fields their new look.
- The owner decided on 2026-12-30, in the design stage of backlog 265, that this is an item of its own.
- The owner asked on 2027-01-01, after the review of the plan, to fix the other forms here too. They miss the same
  `ErrorId`.
- Backlog 274 gives the hotkey dialog a new look. The item that merges second keeps the `ErrorId` of each field.
- Needs backlog 267 first. It adds the code that moves the keyboard focus after a Save with an error, and this item
  extends that code.
- One thing has no tie for a screen reader. It is an error about the action of a hotkey or the kind of a hotstring. The
  dialogs show it as text under a group of buttons. That group is not a field, and MudBlazor has no `ErrorId` there.
- Spec: none — the criteria say what the panel does, and the plan holds the decisions.
- Plan: `docs/superpowers/plans/2027-01-01-add-panel-field-errors-plan-268.md`
