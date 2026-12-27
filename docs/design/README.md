# The design system in this repository

`DESIGN.md` in this folder is a copy. The source is the AHKFlow design system repository,
`2026-06-22 AHKFlow Design System`. The copy is from this commit:

```text
228a7feedf2957eafbf69fc30edb6fd48caff810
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
| Text in a field | 14px in a field of 40px high | 16px, in MudBlazor's own field | The size and the height belong together. They come with the page items. Below 600px both use 16px. |
| Template panel on Profiles | A gray panel | No gray background | The outlined green button in it reads 4.49:1 on `#EEF1EC`. |
| Account menu | "Sign out" | "Log out" | It fits "Log in". The app decides its own words. |
| Width of the open menu | About 240px, measured to its widest item | Fixed 189px | The kit measures 189px for the same content. A fixed width needs no measuring. |
| Focus ring in the app bar | Blue everywhere | The bar's text color | Backlog 168 chose it and 247 kept it. A test checks it. This work does not change it. |
| Blue environment label, dark | The kit uses `#3B8FC2` as text | `#91C7E3` | The kit's color reads 2.67:1. |
| Corners of a menu link, the menu button, the theme button and "Log in" | 4px, and a circle for an icon button | 8px | The kit uses 8px for these (`AppShell.jsx`, `ThemeToggle.jsx`). The spec takes the look of the kit. |
| Section titles in the menu | Label type: weight 600, letter spacing 0.07em | 700 and 0.12em | The kit uses these values (`AppShell.jsx`). |
