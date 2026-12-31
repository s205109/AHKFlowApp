# 269 - Settings says saved when the account save failed

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A user who is logged in presses "Save" on Settings, and the save in the account fails. The page still says
"Settings saved." in green. This item makes the page say what really happened.

## User story

As a user who is logged in, I want to know when my settings did not reach my account, so that I can save them again.

## Acceptance criteria

- [x] When the save in the account fails, Settings does not say "Settings saved." It says "Your settings are not saved in
      your account." and then the reason, as an error.
- [x] The exception: when no answer comes, or a server error such as 500 or 504, nobody knows whether the save worked.
      Settings then says "Your settings may not be saved in your account." and then the reason, as an error.
- [x] When the save in the account works, Settings says "Settings saved."
- [x] When a user who is not logged in saves, Settings says "Settings saved.", as today.
- [x] With an expired session, this text and the message of backlog 258 do not contradict each other. Both show, and this
      text gives no reason.
- [x] The exception to the five points above: when a newer save starts before an older one has its answer, Settings
      shows only the answer of the newer save. This also counts after the user left Settings and came back.

## Out of scope

- A new try by itself, or a list of saves that wait.
- A message after a change of the theme in the bar. That button shows no message today.

## Notes / dependencies

- Found in the review of the plan of backlog 258. The fault was there before 258, and it happens after every failed save
  in the account, also when the server cannot be reached.
- The cause: the service gets the answer of the API and drops it. `SetAsync` returns nothing, so the page cannot know:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Services/HybridUserPreferencesService.cs:63`, "await _preferencesApi.UpdateAsync(") <!-- citation-check:ignore: the code before the fix -->
  (`src/Frontend/AHKFlowApp.UI.Blazor/Pages/Settings.razor:57`, "Settings saved.") <!-- citation-check:ignore: the code before the fix -->
- The reviewer proposed "Settings saved in this browser only." That is true only for a short time. On the next load that
  reaches the account, the settings of the account replace the ones in the browser, when the account has any:
  (`src/Frontend/AHKFlowApp.UI.Blazor/Services/HybridUserPreferencesService.cs:39`, "await _localStorage.SetAsync(serverPrefs, ct);")
  So the text must not promise that the browser keeps them.
- The design has only the text for a save that works: "Settings saved.", under the toasts in `docs/design/DESIGN.md`.
- Builds on the toasts of backlog 262 and on the message of backlog 258. Both are done.
- Spec: none — the item is `moderate`, so the plan has the text and the severity. The owner confirmed both on 2026-12-31.
- Plan: `docs/superpowers/plans/2026-12-31-settings-says-saved-when-the-account-save-failed-plan-269.md`
