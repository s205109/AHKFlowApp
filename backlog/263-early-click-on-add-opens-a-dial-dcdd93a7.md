# 263 - Early click on Add opens a dialog without profiles

## Metadata

- **Epic**: Frontend platform
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A click on Add right after Hotkeys or Hotstrings opens can show the dialog before the profiles and the
categories are loaded. The dialog keeps the empty lists it was given, so the user cannot pick a profile or a
category there, and a hotkey gets no warning about a profile template. This item makes the dialog open only
after those lists have loaded.

## User story

As an owner, I want the dialog to have my profiles and categories however fast I click Add, so that I never
have to close it and open it again.

## Acceptance criteria

- [x] On Hotkeys, a click on Add before the preferences have arrived opens a dialog that has the profiles and
      the categories.
- [x] On Hotstrings, a click on Add before the preferences, the profiles or the categories have arrived opens a
      dialog that has the profiles and the categories.
- [x] Every other dialog on the two pages that is given these lists has them too, such as edit, and import on
      Hotstrings.
- [x] When the request for the profiles or the categories fails, the dialog still opens.
- [x] A component test per page holds the preferences back, clicks Add, and fails without the fix.
- [x] On Hotstrings, no other edit can start while a row that is being edited waits for its dialog. Cancel in that
      dialog brings the row back with its typed text.
- [x] Leaving one of the two pages while the preferences load gives no error.
- [x] `CHANGELOG.md` has a line about the fix, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The order of list loads. Backlog 260 covers it.
- The five-second waits in the browser tests.
- A dialog that is already open and gets newer lists.
- Save on Hotkeys. A late answer to Save can end the edit of another row there too. That is older than this item.

## Notes / dependencies

- Found while backlog 260 shipped. In CI run 52568442917 the browser test
  `ShortcutWarningFlowTests.WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns` failed: the dialog was
  open, and the warning never came. This fault explains that failure, but the run does not prove it.
- Proved on 2026-12-29 with a temporary component test. It held the preferences back and clicked Add on Hotkeys.
  The dialog opened at once, with the page file of the 260 branch and with the page file of `main`.
- Cause on Hotkeys: the dialog waited for the task `_referenceData`, but that task counted as finished until the
  page started the request. The page started it only after the preferences had arrived.
- Cause on Hotstrings: there was no wait at all. The page loaded the profiles after the preferences, and the
  dialogs took the lists as they were at the click. The component test
  `Dialog_WhenOpenedBeforeTheListsArrive_WaitsForTheirAnswers` proves it: without the fix it fails on both pages.
- On the desktop, Add on Hotstrings starts a new row in the table and no dialog. That row reads the lists of the
  page, so it gets them when they arrive.
- Builds on backlog 260, which changed the same two files and is merged (pull request 546).
- Design: needs none. This corrects a fault, and the look of the pages and the dialogs stays the same. The one
  exception is a hotstring row that is being saved: its fields and buttons are off, in the normal look of MudBlazor.
- Known limit: after Cancel in the dialog of a row, that row is an ordinary row in edit again. When the user
  moved the table before, and that answer comes late and does not have the row, the edit ends. Every row in edit
  on this page works that way.
- Known limit, also on `main`: after a save the table loads again. When that moves another row in edit to the next
  page, the edit of that row ends and its typed text is lost. A row that waits for its dialog is safe.
- Spec: none — the cause is known.
- Plan: `docs/superpowers/plans/2026-12-30-early-click-on-add-opens-a-dialog-without-profiles-plan-263.md`
