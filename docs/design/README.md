# The design system in this repository

`DESIGN.md` in this folder is a copy. The source is the AHKFlow design system repository,
`2026-06-22 AHKFlow Design System`. The copy is from this commit:

```text
3c7d2e18e1b0893f30647a6c375b412cf84a047a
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
| App bar height | 56px | 64px | A new height moves the layout. It comes with the new app bar, app item A2. |
| Dark app bar and drawer | "The dark chrome", and `#27272F` in `tokens.css` | `#37373F` | The design's own files disagree. The kit draws `#37373F`. |
| Command block on Home | On the code surface | Dark in both themes: `#0F1410` with `#E6E9E4` | The kit draws it dark. The owner chose this on 2026-12-24. |
| Hover on an outlined or text primary button, light | 10% tint | 6% tint of `#6AA84F` | With 10% the text reads 4.39:1 on the page background. With this tint it reads 4.55:1. A 6% tint of `#4C7939` reads 4.45:1, so that fails too. |
| Hover on a filled button | The kit also darkens the label | The label keeps its color | With the darker label, dark primary reads 4.32:1. |
| Small info text, dark | No text value | `#79A8DC` | The base info color reads 3.32:1 on a card. |
| Small success text, dark | `#5FB84A` | `#7FCB6B` | Health shows this text on striped rows. The design's value reads 4.33:1 there, and this lighter step 5.46:1. |
| Text in a field | 14px in a field of 40px high | 16px, in MudBlazor's own field | The size and the height belong together. They come with the page items. Below 600px both use 16px. |
| Template panel on Profiles | A gray panel | No gray background | The outlined green button in it reads 4.49:1 on `#EEF1EC`. |
