# Changelog

All notable changes to AHKFlow are documented in this file.

This changelog starts forward-only. Existing releases before this file was introduced are not backfilled.

## [Unreleased]

### Added

- In-app changelog page generated from this file.
- Hotstring option toggles: case sensitive and omit ending character.
- Type/Options badge column in the hotstrings grid (replaces the two option checkbox columns).
- "Edit details" dialog for hotstrings on desktop.
- `ahkflow hotstring list` shows a Kind column.
- DateTime hotstring kind: curated date/time format presets with optional date offset, emitted as `SendText(FormatTime(...))`. Supported in the edit dialog, grid, mobile list, history, and CLI.
- Macro hotstring kind: replacements can place the cursor and insert key presses (Enter, Tab), emitted as a scripted AutoHotkey sequence. Supported in the edit dialog (insert toolbar, live AutoHotkey preview, and Text-to-Macro suggestion), grid, mobile list, and CLI.
- "Generated AutoHotkey code" preview panel in the hotstring edit dialog: shows the exact script snippet a hotstring will produce, for every kind. Updates live while typing, shows an "Updating preview…" indicator, maps validation errors to the Trigger/Replacement fields, and includes a copy button.
- Macro insert toolbar guards: the Cursor button disables once a cursor token exists, and Enter/Tab insertion behind the cursor is blocked with an inline hint.
- Window context for hotstrings: restrict a hotstring to a specific app, window class, or window title so the same trigger can expand differently (or not at all) elsewhere. Shown in the edit dialog, live preview, grid, mobile list, history, and `ahkflow hotstring list`.
- Script hotstring kind: write a raw AutoHotkey v2 body for power users, emitted verbatim inside a brace block. Guarded by brace-balance and no-directive-line validation, and a persistent warning in the edit dialog, grid, and mobile list — AHKFlow never runs generated scripts, so review them before running: invalid syntax breaks the profile script, and valid code runs with the user's AutoHotkey privileges. Supported in the edit dialog (monospace editor, "Use Script?" suggestion for Text replacements that look like code), grid, mobile list, and `ahkflow hotstring list`.
- Clipboard delivery for Text hotstrings, with Auto, Hotstring, and Clipboard choices in the web UI and `--delivery auto|hotstring|clipboard` (`type` accepted as an alias for `hotstring`) plus UTF-8 `--replacement-file` support in the CLI.
- A warning for a path that only works on this computer, such as `C:\Users\jane\Documents`. It shows while you edit a Run target, a Raw hotstring or hotkey, or a header or footer template. For a Run target, one click replaces the user folder with `%USERPROFILE%`. When the path has no quotes and the folder name can contain a space, the warning asks you to add quotes first.
- A Run target can use `%USERPROFILE%`, `%APPDATA%` and `%LOCALAPPDATA%`.

### Changed

- Generated scripts always emit the `T` (literal text) option for text hotstrings, so replacements are inserted exactly as typed.
- Existing Text hotstrings with replacements of 200 characters or more now paste through the clipboard by default; shorter replacements continue to be typed. Choose Hotstring delivery to retain the previous behavior for a long replacement.
- New hotstrings no longer trigger inside words by default, matching AutoHotkey. Turn on **Trigger inside words** in the web UI, or pass `--inside-word` to `ahkflow hotstring new`, to get the old behavior. Hotstrings you already saved keep their setting.
- The app has new colors, text sizes and fonts in the light and the dark theme. Text and buttons are easier to read. Delete buttons are copper. Red now shows only errors.
- Pressing Enter right after a delete confirmation opens now cancels. It used to delete.
- Icons are outlined. A filled star marks the default profile.
- Outlined and text buttons in green, blue or copper change more clearly when you point at them or reach them with the keyboard.
- The bar shows the logo and has an account menu with your initials. The menu has sections, folds to icons, and opens over the page on a phone.
- Pages have a maximum width, so text and forms are easier to read on a wide screen. Every page starts at the same place.
- Every page has the same header. On six pages it also shows how many items you have, such as "3 of 12" while a filter is on. When you are not signed in, a page with your data says so and has a "Log in" button. After you log in, you are back on the page where you were.
- The tables of hotstrings and hotkeys are easier to read. A row shows one profile and one category, and a button such as "+2" shows the rest. An empty table says why it is empty and what you can do. The filter buttons of the columns also show in a narrow window.
- Short messages show at the bottom right, away from your work. A warning or an error stays for 8 seconds, so you have time to read it. The app also says when you are signed in or signed out, and a logout brings you back to Home.
- When your session expires, the app says so and has a "Log in" button. After you log in, you are back on the same page. A row that you are editing stays on the screen when the list cannot load.
- The Known shortcuts page is easier to read. Rows are lower, long text stays inside its column, and each field has a border. A search that finds nothing says so. When the list does not load, the error takes its place.
- Buttons with text are a little higher, so they are easier to hit.
- The Hotkeys page is easier to read and to use. Rows are lower, each field has a border, and a row that you edit is blue. A warning about a shortcut has the full width. In a narrow window you edit a hotkey in the full editor. On a phone you can open a row with the keyboard. A chosen category is green, also on Hotstrings.
- The editor and the history of a hotkey have the new look. The editor is one column, and it opens with the cursor in Key. You choose an action with the arrow keys. After a Save that fails, the editor goes to the first message. The Tab key reaches every button. The history opens on the newest version, and Escape closes it.
- When you add a known shortcut, each error shows at its own field, and the keyboard focus goes to the first one. Before, all errors stood together above Save.
- A screen reader now reads the error of a field together with the field, on every page.
- A button with only an icon shows its name when you point at it, and when you reach it with the keyboard. On a phone, a screen reader now reads the names of the round buttons on the Hotstrings page.
- The Hotstrings page is easier to read and to use. Rows are lower, a long replacement shows three lines, each field has a border, and a row that you edit is blue. In a narrow window you edit a hotstring in the full editor. On a phone you can open a row with the keyboard, and "Resume edit" brings back a row that you were editing.

### Fixed

- When you edit a hotstring in the table, you can no longer start to edit a second one. The text that you typed in the first one used to look saved when it was not.
- The Tab key reaches Save and the back arrow in the hotstring editor.
- On the Known shortcuts page, Add puts the keyboard focus in the Key field, and Cancel and Save put it back on Add. Before, the focus was lost.
- A Send text hotkey keeps its line breaks when you change the text in its row. Before, the app removed all of them.
- Settings tells you when your settings are not saved in your account. It used to say "Settings saved." after every save.
- Add on the Hotstrings page works on every page of the table. Before, it did nothing on page 2 and later.
- A new hotstring row keeps its text when you go to another page of the table.
- A list always shows the answer to your last action. After two quick actions, such as two page changes or two restores, the older answer could come last and replace the newer one.
- The Hotkeys list on a small screen shows a loading bar while it loads, as the Hotstrings list does.
- On a phone, the page buttons under the Hotstrings list and the Hotkeys list are in the center.
- On a phone, the round buttons no longer cover the end of the Hotstrings list and the Hotkeys list.
- On a phone, the round buttons no longer cover the Delete button while you select hotstrings.
- A logout always ends on Home, and a login brings you back to the page you were on.
- Leaving the Hotstrings page or the Hotkeys page while it loads no longer causes an error.
- A quick click on Add, Edit or Import right after the Hotkeys page or the Hotstrings page opens no longer shows a dialog without your profiles and categories.
- The full editor of a hotstring row no longer waits for the table to load. Before, a search in that moment could stop the editor from opening, and what you typed was lost.
- A quick Save right after you click Edit on a hotstring with a long replacement no longer stores a text that is cut off.
- A hotstring with a long replacement that loads slowly after you click Edit no longer takes the place of a row that you started to edit after that click.
- A hotstring row is locked while the app saves it, so a slow save no longer throws away text that you type after you click Save.
- A slow save of a hotstring row no longer closes another row that you started to edit in the meantime, as long as that row stays on the same page of the table.
- The icon of the selected kind is easy to see when you edit a hotstring. The icons in that row now have the color of their text.
- The list on the Hotstrings page and the Hotkeys page stays in place while the page loads. The category filters above it used to appear late and push the list down, so a click could land on the wrong row. The filters now stay on one line. Scroll sideways to reach the ones that do not fit.
- A Raw hotkey or Raw hotstring with a `#` directive after the end of a block comment, such as `*/ #SingleInstance Force`, is refused. It used to be saved, and the directive then changed the whole script.
- A Raw hotkey with a `#` directive line is refused, whichever line break comes before that line. A body sent through the API with a lone carriage return before the line used to be saved, and the directive then changed the whole script.
- The Hotkeys page shows the whole shortcut warning while you edit a hotkey in the grid row. The column used to cut the warning off, so only the first few letters showed.
- Ticking Default on a profile makes it the default and clears the old default. It used to fail with a message that said a profile with that name already existed.
- The changelog page shows commands and names as code, and bold text as bold. It no longer shows the backtick and asterisk characters around them.
- The CLI quickstart card shows `ahkflow hotstring new` and `ahkflow hotstring list`. It used to show `ahkflow new` and `ahkflow list`, which the CLI does not have. It also says to replace `work` with an existing profile name.
- The Recycle Bin shows a deleted hotstring the same way the Hotstrings grid does. A Macro shows its cursor and key chips, not the raw `{{cursor}}` text. A Date & time shows its format, not an empty cell. A Raw definition shows only its first line, cut short when it is long. A Text replacement keeps its line breaks.
- A hotstring or hotkey that a Restore left applying to no profile still says why after a reload. Its No profile chip names the rules it breaks, and its edit dialog marks them when it opens. Before, only the Restore message named them.
- The Categories page fits in a narrow window. The buttons under the table used to stick out, so the whole page scrolled sideways.
- A page shows an error message when the server takes too long to answer.
