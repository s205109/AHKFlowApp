# The design system in this repository

`DESIGN.md` in this folder is a copy. The source is the AHKFlow design system repository,
`2026-06-22 AHKFlow Design System`. The copy is from this commit:

```text
b943a3efdb157a908dffae0ef67b67489a276cad
```

## Rules

- **Nobody edits the copy here.** Change the source, then copy the file again.
- **Refresh the copy when an item builds on a newer design-system change.** Put the new commit in this
  file and in the comment of `src/Frontend/AHKFlowApp.UI.Blazor/Layout/AhkFlowTheme.cs`. Do both in the
  same pull request.
- **An item that changes the UI names the design-system item it builds on.** When it needs none, the
  backlog item says why. A correction of a broken page is an example.

## Where the values are in the app

| Value | File |
|---|---|
| Colors, type, shadows, layout and z-index that MudBlazor has a slot for | `src/Frontend/AHKFlowApp.UI.Blazor/Layout/AhkFlowTheme.cs` |
| Everything else, such as code, the focus ring and the fills of dark buttons | `src/Frontend/AHKFlowApp.UI.Blazor/wwwroot/css/design-system.css` |

## Where the app differs on purpose

Do not put the design's value back without the reason in the last column. The contrast minimum is
4.5:1 for text.

| Place | In the design | In the app | Reason |
|---|---|---|---|
| Small info text, dark | No text value | `#79A8DC` | The base info color reads 3.32:1 on a card. |
| Small success text, dark | `#5FB84A` | `#7FCB6B` | Health shows this text on striped rows. The design's value reads 4.33:1 there, and this lighter step 5.46:1. |
| Text in a field, on every page but Known shortcuts and Hotkeys | 14px in a field of 40px high | 16px, in MudBlazor's own field | Backlog 265 made the class `bordered-field`. Each other page gets it with its own item. Below 600px both use 16px. |
| Template panel on Profiles | A gray panel | No gray background | The outlined green button in it reads 4.49:1 on `#EEF1EC`. |
| Focus ring in the app bar | Blue everywhere | The bar's text color | Backlog 168 chose it and 247 kept it. A test checks it. This work does not change it. |
| Corners of a menu link, the menu button, the theme button and "Log in" | 4px, and a circle for an icon button | 8px | The kit uses 8px for these (`AppShell.jsx`, `ThemeToggle.jsx`). The spec takes the look of the kit. |
| Section titles in the menu | Label type: weight 600, letter spacing 0.07em | 700 and 0.12em | The kit uses these values (`AppShell.jsx`). |
| First chip in a cell | The value that was assigned first | The first name in the alphabet | The app does not store the order of assigning. |
| Chip of a profile, a category or a source | 10px of padding at the sides, and a see-through fill | 8px, and a fill mixed with the surface color | The cells are narrow. On a selected row the text of a see-through chip reads as low as 3.7:1. In dark, a see-through "Yours" chip reads 4.2:1 on a row under the mouse. |
| Focus ring in a selected row that is green | Blue everywhere | Ink | The blue reads 2.8:1 on the green of a selected row. The minimum is 3:1. |
| Time of a warning or error toast | About 3 seconds | 8 seconds | It can hold several messages from the API, and no other place shows them. |
| A toast that stays | Does not count toward the 3 | Counts | MudBlazor counts every toast. |
| A toast that appears | It fades and moves 6px | It fades | MudBlazor has no such move. |
| A button in a toast | Only an alert has one | "Log in" in the toast for an expired session | The message must also show above an open dialog. |
| A login that takes long | Only the ring and "Signing you in…" | After 10 seconds also a "Back to home" button | The ring covers the whole app, and it stays when Microsoft sends a user back while no login is running. |
| Label of a field | The kit has it above the box, in normal case | In the border, in capitals | `DESIGN.md` asks for capitals. The border is MudBlazor's own place for it. |
| Height of a small button | 30px | At least 30px | A label that wraps onto two lines makes the button taller, so the full text stays visible. |
| Space above and below in a cell | 6px | 4px | With a button of 36px, 6px makes a row 49px high. |
| Widths of the columns on Known shortcuts, below 1280px | One set for every window | A second, tighter set | With the kit's widths a usual row is 69px high at 960px. |
| Errors of the Add panel on Known shortcuts | At each field | Together in one alert | It changes what the page does. An item of its own covers it. |
| Hotkeys in a window of 960 to 1279px | The table scrolls sideways, and a row can be edited in place | No sideways scrolling. The pencil is hidden, and the full editor does the work | With sideways scrolling the row buttons are out of view. Without it the fields have no room. |
| Failed load on Hotkeys with a row in edit | The error takes the place of the table | The error stands above the table, and the row stays | The text that the owner typed must not disappear. |
| Widths of the columns on Hotkeys | 22, 14, 28, 14 and 12%, in a table of at least 960px | From 1280px 21, 17, 26, 14 and 12%. Below that 20, 26, 28, 14 and 12%, with 132px for the row buttons | At 1280px, 14% has no room for Ctrl+Alt+Right. Below that, Hotkey needs more room for it, and Action needs it for a chip with the window sign. |
| Tooltip of a button in a row on Hotkeys | A tooltip of the design | The browser's own hover text. It does not show on keyboard focus | A page of 100 rows would have 400 tooltips in it. |
| Escape in the hotkey editor | It closes the dialog | It does nothing | One key press would throw away typed text without a question. |
| Title of the history | 18px, weight 600 | 20px, weight 500 | Every dialog title in the app has this size. |
| Checkbox and switch | The kit's own shape and size | Those of MudBlazor | They are the same on every page of the app. |
| Header of the generated code | A button with `aria-expanded` | MudBlazor's own header. It takes the focus, but it does not say if it is open | The panel is shared with the hotstring editor. App item A6 can change both. |
