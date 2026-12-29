# 260 - Older list load can overwrite a newer one

## Metadata

- **Epic**: Frontend platform
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

Five lists in the web app can start a second load before the first one ends. Nothing checks which answer
is newer. When the older answer comes last, it replaces the newer rows and the count in the page header.
After this item, only the newest load of a list may change what the list shows.

## User story

As an owner, I want a list to show the answer to my last action, so that I never read or change rows that
belong to an earlier search, page or reload.

## Evidence

Reported in GitHub issue 544, and read in the source on `main` at `142461ae`.

- **Mobile list of Hotstrings and of Hotkeys.** A load uses the token of the whole component, so a new load
  does not stop the old one. After the wait it writes the rows without a check. Two quick clicks on the page
  buttons are enough.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:673`, "_mobileItems = [.. result.Value!.Items.Select(HotstringEditModel.FromDto)];") <!-- citation-check:ignore: backlog 259 and this item change this method -->
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:684`, "_mobileItems = [.. result.Value!.Items.Select(HotkeyEditModel.FromDto)];") <!-- citation-check:ignore: backlog 259 and this item change this method -->
- **The wait before a mobile load.** A search, a filter and a change first wait for the table. During that wait an
  older mobile answer is still shown, and a page that the user picks is replaced by page 1. When a click on a sort
  header stops the reload of the table, the mobile list never loads again.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:506`, "if (_grid is not null) await _grid.ReloadServerData();") <!-- citation-check:ignore: backlog 259 and this item change this method -->
- **One loading flag for two loads.** On both pages the table and the mobile list share `_loading`. The first one
  to end clears it. The Reload button is then on, and the loading bar is gone, while the other still loads.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:377`, "_loading = false;") <!-- citation-check:ignore: backlog 259 and this item change this method -->
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:421`, "_loading = false;") <!-- citation-check:ignore: backlog 259 and this item change this method -->
- **Shortcut notices of the mobile list of Hotkeys.** They are written after a second wait. So an older load
  can put its notices beside the rows of a newer one.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:693`, "_mobileNotices = await KnownShortcutNotices.BuildAsync(") <!-- citation-check:ignore: backlog 259 and this item change this method -->
- **Request cache of both pages.** `ClearListCache()` empties the cache after a change. A request that started
  before it still writes its old answer into the cache when it ends.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:896`, "_cachedListPage = result.Value;") <!-- citation-check:ignore: backlog 259 and this item change this file -->
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:814`, "_cachedListPage = result.Value;") <!-- citation-check:ignore: backlog 259 and this item change this file -->
- **Recycle Bin.** The busy check is for one row. Two Restores of different rows run two loads.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/RecycleBin/RecycleBinContent.razor:156`, "if (!_busy.Add(key))") <!-- citation-check:ignore: this item changes this file -->
- **Profiles.** Add, Cancel, Save and Delete each reload the list, and none of them waits for a reload that
  already runs.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Profiles/ProfilesContent.razor:221`, "_profiles = [.. result.Value!];") <!-- citation-check:ignore: backlog 259 and this item change this file -->
- **Known shortcuts.** The issue does not name this one. Reload stops while a change runs. But a change does
  not stop while Reload runs, because its buttons read only `_busy`. The comment there says that two answers
  can never arrive out of order, and that is not true.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutsContent.razor:187`, "reason: one read and one write at a time means two answers can never arrive out of order.") <!-- citation-check:ignore: this item changes this comment -->
  Also, a change can run while a new record is being saved. The save then shows the list of its own
  answer, which can be older than that change.
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutsContent.razor:287`, "Flatten(result.Value!);") <!-- citation-check:ignore: this item changes this line -->

## Acceptance criteria

- [x] On Hotstrings and Hotkeys, the mobile list shows the rows, the page buttons, the error and the header
      count of its newest load, also when an older load answers last. The loading bar stays until the newest
      load ends.
- [x] On Hotstrings and Hotkeys, a page that the user picks in the mobile list while a search still loads stays the
      page that the list shows.
- [x] On Hotstrings and Hotkeys, the mobile list shows no answer from before a change once that change is confirmed.
      It loads again after the change, also when a click on a sort header stops the reload of the table.
- [x] On Hotstrings and Hotkeys, the Reload button stays off until the table and the mobile list have both ended
      their newest load, whichever ends last. It does not come on between the two. Then it is on.
      The first load of the page counts too, and on Hotkeys the wait for the shortcut notices is part of a load.
- [x] On Hotkeys, the shortcut notices in the mobile list belong to the rows that it shows.
- [x] On Hotstrings and Hotkeys, an answer to a request that started before a change is never read from the
      request cache after that change.
- [x] After two quick Restores in the Recycle Bin, neither row comes back into the list, whichever load
      answers last.
- [x] Profiles shows the answer of its newest load, whichever load answers last.
- [x] A Reload on Known shortcuts that started before a change does not bring back the state from before that
      change. This also holds for a new record.
- [x] A warning on Known shortcuts that is silenced while a new record is being saved stays silenced on the
      screen after the save.
- [x] Each of the five lists has a component test that gives two answers in reverse order. Each test fails
      without the fix.

## Out of scope

- The desktop tables of Hotstrings and Hotkeys, and the table of Categories. MudBlazor 9.3.0 cancels the token
  of the old load there.
- Downloads. Only its Reload button starts a second load, and that button is off while a load runs.
- Fewer requests to the API. An old request still runs to its end.

## Notes / dependencies

- GitHub issue 544. The pull request closes it.
- Backlog 259 changes the same load methods on Hotstrings, Hotkeys and Profiles. The code of this item starts
  after the pull request of 259 is merged.
- Backlog 259 already guards the rows, the error, the count and the notices of the two mobile lists, in commit
  `bf0477cc`. This item keeps that behaviour and solves what is left there. The plan lists it.
- Design: none. The item changes no text. It changes the look in one place: the mobile list of Hotkeys now shows
  the same loading bar as Hotstrings, because the first criterion names both pages.
- Known limit: on Hotkeys the new rows of the mobile list wait for their shortcut notices, as the table there
  already does. So when the list of known shortcuts loads slowly or fails, the old rows stay longer. The loading
  bar shows during that time. The app keeps that list after its first good load, so this is rare.
- Known limit: opening Hotstrings or Hotkeys as the first page, and leaving it before the user preferences are in,
  can still show the error page of the app. The first load then reads the token of the closed page. This was so
  before this item, and it can happen only until the preferences are loaded once. A check after
  `Preferences.GetAsync()` on both pages would solve it.
- Spec: none — moderate, and the cause is known
- Plan: `docs/superpowers/plans/2026-12-29-older-list-load-can-overwrite-a-newer-one-plan-260.md`
