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

- [ ] On Hotkeys, a click on Add before the preferences have arrived opens a dialog that has the profiles and
      the categories.
- [ ] On Hotstrings, a click on Add before the preferences, the profiles or the categories have arrived opens a
      dialog that has the profiles and the categories.
- [ ] Every other dialog on the two pages that is given these lists has them too, such as edit, and import on
      Hotstrings.
- [ ] When the request for the profiles or the categories fails, the dialog still opens.
- [ ] A component test per page holds the preferences back, clicks Add, and fails without the fix.
- [ ] On Hotstrings, no other edit can start while a row that is being edited waits for its dialog. Cancel in that
      dialog brings the row back with its typed text.
- [ ] Leaving one of the two pages while the preferences load gives no error.
- [ ] `CHANGELOG.md` has a line about the fix, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The order of list loads. Backlog 260 covers it.
- The five-second waits in the browser tests.
- A dialog that is already open and gets newer lists.

## Notes / dependencies

- Found while backlog 260 shipped. In CI run 52568442917 the browser test
  `ShortcutWarningFlowTests.WhileTheProfileListIsStillLoading_TheCreateDialogStillWarns` failed: the dialog was
  open, and the warning never came. This fault explains that failure, but the run does not prove it.
- Proved on 2026-12-29 with a temporary component test. It held the preferences back and clicked Add on Hotkeys.
  The dialog opened at once, with the page file of the 260 branch and with the page file of `main`.
- Cause on Hotkeys: the dialog waits for a task, but that task counts as finished until the page starts the
  request:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:357`, "private Task _referenceData = Task.CompletedTask;")
  The page starts it only after the preferences have arrived:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:365`, "UserPreferences prefs = await Preferences.GetAsync();")
- Cause on Hotstrings, from reading and not yet tested: there is no wait at all. The page loads the profiles
  after the preferences, and the dialogs take the lists as they are at the click:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:339`, "ApiResult<IReadOnlyList<ProfileDto>> profilesResult = await ProfilesApi.ListAsync(_cts.Token);")
- Builds on backlog 260, which changed the same two files and is merged (pull request 546).
- Design: needs none. This corrects a fault, and the look of the pages and the dialogs stays the same.
- Spec: none — the cause is known.
- Plan: `docs/superpowers/plans/2026-12-30-early-click-on-add-opens-a-dialog-without-profiles-plan-263.md`
