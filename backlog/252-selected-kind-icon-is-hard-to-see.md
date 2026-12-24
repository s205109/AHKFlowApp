# 252 - Selected kind icon is hard to see

## Metadata

- **Epic**: Design system adoption
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

In the hotstring dialog, the icon of the selected kind is easy to see on its green fill. Today the
clock, the bolt and the triangle keep their own color when their kind is selected, and that color is
close to the green.

## User story

As an owner, I want to see the icon of the kind I selected, so that the selected choice reads as
clearly as the other ones.

## Acceptance criteria

- [ ] In light and in dark, the icon of the selected kind has a contrast of at least 3:1 against the
      fill behind it. This holds for Date & time, Macro and Raw.
- [ ] The icon of the selected kind has the same color as the text beside it.
- [ ] In light and in dark, the icon of a kind that is not selected has a contrast of at least 3:1
      against the background. It has the same color as the text beside it.

## Out of scope

- The form and the size of the icons. Backlog 249 covers the form.
- The fill and the text of the selected kind. The text already has a contrast of at least 4.5:1.
- The kind row in the hotkey dialog. Its icons have no color of their own, so they already take the
  color of the text.

## Notes / dependencies

- **Cause.** In `src/Frontend/AHKFlowApp.UI.Blazor/Components/Hotstrings/HotstringEditDialog.razor`,
  the three icons under `kind-selector` have a fixed color: `Color.Info`, `Color.Success` and
  `Color.Warning`. The color stays the same when the kind is selected.
- **Contrast of the selected kind**, calculated on 2026-12-24 from the icon colors in
  `AhkFlowTheme.cs`. The light fill is in the same file, and the dark fill is in `design-system.css`:

  | Icon | Light, on `#4C7939` | Dark, on `#467034` |
  |---|---|---|
  | Clock, Date & time | 1.06:1 | 1.63:1 |
  | Bolt, Macro | 1.20:1 | 2.33:1 |
  | Triangle, Raw | 1.75:1 | 2.52:1 |

- **The triangle of Raw is also just too weak when Raw is not selected.** In light it has 2.92:1 on
  white. The other icons that are not selected have at least 3.32:1.
- **Decision at Pickup, 2026-12-24: the three icons get no color of their own.** The owner chose this
  from a prototype. Each icon then takes the color of its text, selected or not, so this item also
  covers the triangle of Raw. Icons that are not selected become green, like their text. The
  alternative was to change only the selected icon. It kept the weak triangle and needed a condition
  on each icon.
- Builds on design system backlog 001, as 247 does. `docs/design/DESIGN.md` asks for a selected choice
  that is filled, with text in the color for that fill. It also asks for at least 3:1 for parts of the
  UI, in both themes. No newer design change is needed.
- Pull request #534 of backlog 249 changed the same three lines. It is merged, and this branch has it.
- Found in the Claude review of #534, as finding 2:
  <https://github.com/s205109/AHKFlowApp/pull/534#discussion_r5049618443>
- Spec: none — the item is `moderate`
- Plan: `docs/superpowers/plans/2026-12-24-selected-kind-icon-is-hard-to-see-plan-252.md`
