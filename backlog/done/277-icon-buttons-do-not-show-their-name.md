# 277 - Icon buttons do not show their name

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 9-ship

## Summary

Most buttons with only an icon show no name on the screen, not with the mouse and not with the keyboard. After this item,
one small label for the whole app shows the name of the icon button that has the mouse or the keyboard focus.

## User story

As a user who does not know every icon, I want to see the name of a button before I press it, so that I do not have to
guess what it does. I want this with the mouse and with the keyboard.

## Acceptance criteria

- [x] Every icon button that is not disabled shows its short name when the mouse rests on it, on every page, in every dialog
      and in the app bar. The three round buttons count too: "Add hotkey", "Add hotstring" and "Import hotstrings". The only
      exceptions are the two kinds of buttons under "Out of scope" that show another text.
- [x] The same button shows the same name when it gets the focus from the keyboard. The back button of three Hotstrings dialogs
      is the exception under "Out of scope". After a mouse click, the label goes away
      when the mouse leaves the button, although the button keeps the focus. A dialog that closes after a mouse click and gives
      the focus back does not show the label.
- [x] The shared label replaces the four `MudTooltip` elements that show a name today: three on Known shortcuts, and the one
      around the "Log in" button.
- [x] While Known shortcuts saves a change, its row buttons are disabled. The mouse on such a button still shows its name.
      The button stays disabled and takes no keyboard focus.
- [x] Escape hides the label, and it stops a label that is about to show. The label never moves the focus, and it never keeps
      Escape from the rest of the page. What closes with one press of Escape today still closes with one press.
- [x] The label goes away when its button leaves the page. When the name of the button changes while the label shows, the label
      shows the new name. An example is the menu button after a press of Enter.
- [x] The label shows after 400 ms, with the mouse and with the keyboard. It stands above the button, or below it when there
      is no room above. It looks the same as the other tooltips in the app.
- [x] The label is never cut off by a table cell, a dialog or the edge of the window. It stays 8px inside the window.
      It stays at its button when the page or the table scrolls, and when the window gets another size.
- [x] The page holds one label for names, and not one for each button. A list of 100 rows has the same number of these labels
      as a list of 10 rows. Tooltips that show something else do not count.
- [x] No icon button shows two labels at the same time. A button with the shared label has no `title` and no `MudTooltip`.
- [x] A screen reader still gets the full name, such as "Delete Launch Notepad". The label shows the short name, such as
      "Delete".
- [x] The two round buttons on Hotstrings have the `aria-label` "Add hotstring" and "Import hotstrings". The round button on
      Hotkeys keeps "Add hotkey".
- [x] A test fails when an icon button in the app has no short name, apart from the two exceptions. It also covers the round
      buttons, and buttons that show only in one state, such as Save and Cancel of a row in edit. When a name changes with the
      state, such as the name of the menu button, the test checks both names.
- [x] A browser test moves the focus with the Tab key and reads the label of a row button.
- [x] `src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md` says how a new icon button gets its label.
- [x] `CHANGELOG.md` has a line about the change, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- Two kinds of buttons with a `MudTooltip` that shows no name. They keep that tooltip, and they do not get the shared label:
  - `BlockedIconButton` shows why its action cannot run now.
  - The help button in the Kind column header on Hotstrings shows what the signs in that column mean.
- The keyboard on the back button of the hotstring editor, the hotstring history and the import. Tab never reaches these three
  buttons, because they stand outside the focus trap of their dialog. App item A6 repairs that
  (`src/Frontend/AHKFlowApp.UI.Blazor/CLAUDE.md:28`, "The hotstring dialogs still have that fault until app item A6."). The mouse <!-- citation-check:ignore: backlog 280 changed this sentence; the citation records the tree at ship -->
  does show their name.
- The name of any other button while it is disabled.
- The Account button and the links of the folded menu. The first shows letters, and the others are links. Both already show
  their name in a `MudTooltip`.
- A label on touch. A tap runs the action at once, also on a round button.
- Buttons that MudBlazor makes itself, such as the page buttons under a table.
- The look of the icon buttons.

## Notes / dependencies

- Counted on `main` at `39e54f2f`: the app has 47 `MudIconButton` elements. 39 of them show no name, 2 have a `title`, and
  6 are inside a `MudTooltip`. All 47 have a name for a screen reader. The three round buttons are `MudFab` elements, so they
  are not in this count.
- Four of those six tooltips show a name, and the shared label replaces them:
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutUseActions.razor:16`, "Delete this record") <!-- citation-check:ignore: this item removes the tooltip -->
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutUseActions.razor:25`, "Warn about this again") <!-- citation-check:ignore: this item removes the tooltip -->
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Components/KnownShortcuts/KnownShortcutUseActions.razor:34`, "Stop warning about this") <!-- citation-check:ignore: this item removes the tooltip -->
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Shared/LoginDisplay.razor:22`, "Log in") <!-- citation-check:ignore: this item removes the tooltip -->
- The other two show no name, and they stay:
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Common/BlockedIconButton.razor:13`, "blocked-action-text")
  - (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:153`, "= expands immediately")
- A disabled MudBlazor button gets no mouse events. On Known shortcuts the `MudTooltip` around the button gets them today. So
  something around the button must still get them after that `MudTooltip` is gone.
- Two tests check the name on a disabled button of Known shortcuts. Their selectors change. What they check stays:
  - (`tests/AHKFlowApp.E2E.Tests/ShortcutWarningFlowTests.cs:194`, "HoveringADisabledAction_StillShowsItsText")
  - (`tests/AHKFlowApp.UI.Blazor.Tests/Components/KnownShortcuts/KnownShortcutUseActionsTests.cs:85`, "WhileBusy_HoveringTheWrapper") <!-- citation-check:ignore: this item renames the test -->
- `docs/design/DESIGN.md` already asks for this
  (`docs/design/DESIGN.md:609`, "icon-only buttons always carry an `aria-label` (and a tooltip)").
- The round buttons on Hotstrings have no name at all, not even for a screen reader
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:260`, "import-hotstring-fab") and
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringsContent.razor:266`, "add-hotstring-fab").
- Chosen on 2026-12-31, after a prototype with four variants: one shared label. A small script moves it to the button that
  has the mouse or the focus.
- Not chosen:
  - A `title` on each button. The browser does not show it for the keyboard.
  - A label in CSS only. The row buttons on Hotkeys stand in cells with `overflow: hidden`, so the label is cut off
    (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor.css:36`, "overflow: hidden;"). Each page
    then needs its own exception.
  - A `MudTooltip` around each button. A page of 100 rows with four buttons each then holds 400 popovers.
- Known cost of the choice: the label covers a part of what is next to the button for as long as it shows.
- The design is the `Tooltip` component of the design system. It shows on hover and on keyboard focus, and it stands above a
  dialog. It has `position: fixed` and takes no mouse events
  (`docs/design/DESIGN.md:429`, "it stays 8px inside the window"). The prototype has another delay and another side. Follow the
  design system there, and not the prototype.
- Escape also closes the phone menu, the account menu and the box of a "+2" button. A label that keeps Escape for itself would
  make the user press it twice. In the phone menu, Escape moves the focus to the menu button
  (`src/Frontend/AHKFlowApp.UI.Blazor/Layout/MainLayout.razor:167`, "_menuButton!.FocusAsync()"). That stays.
- In most dialogs, Escape only hides the label. Two dialogs close on Escape. The delete question has no icon button
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Common/DeleteConfirmation.cs:19`, "CloseOnEscapeKey = true"). The history of
  a hotkey has one since backlog 274
  (`src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotkeys/HotkeysContent.razor:711`, "CloseOnEscapeKey = true"). There, one
  press hides the label and closes the dialog.
- The plan decides where the short name is stored.
- Builds on backlog 273, which gives the row buttons of Hotkeys their design and a `title`. Start after 273 has merged. The
  best moment is before the Hotstrings page gets the new design.
- Backlog 168 owns the focus ring and the names for a screen reader. Its acceptance criteria stay true.
- Spec: none — this item holds the choice, and `DESIGN.md` says what must happen.
- Plan: `docs/superpowers/plans/2027-01-01-icon-button-names-plan-277.md`
