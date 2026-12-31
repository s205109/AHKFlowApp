---
version: alpha
name: AHKFlowApp
description: >-
  Design system for AHKFlowApp — an open-source AutoHotkey V2 hotstring manager &
  CLI for Windows (Blazor WebAssembly + ahkflow CLI on a shared API). A dense,
  spreadsheet-first productivity tool built as a tweaked MudBlazor 9.x theme.
  Tokens below are the LIGHT theme (canonical); dark-theme counterparts carry a
  `-dark` suffix and are documented in prose.
colors:
  # Brand anchors (nature-derived: spring-river green / blue / copper)
  primary: "#6AA84F"
  primary-surface: "#EEF7E9"
  on-primary-surface: "#2D5720"
  # AA-safe pair for filled buttons (white text) and outlined/text buttons
  # (brand text on a light surface). Dark-theme counterparts are darker/
  # lighter respectively, because dark theme lifts the whole brand ramp.
  primary-action-bg: "#4C7939"
  primary-action-bg-dark: "#467034"
  primary-outline-text: "#4C7939"
  primary-outline-text-dark: "#74B85C"
  secondary: "#3B8FC2"
  secondary-action-bg: "#2A678C"
  secondary-action-bg-dark: "#235674"
  secondary-outline-text: "#2A678C"
  secondary-outline-text-dark: "#56A6D6"
  tertiary: "#8C3A3A"
  tertiary-darken: "#652A2A"
  # Copper's base is already AA-safe as text-on-white / white-on-fill in light
  # theme; dark theme still needs its own darker/lighter pair (see -dark).
  tertiary-action-bg: "#8C3A3A"
  tertiary-action-bg-dark: "#834040"
  tertiary-outline-text: "#8C3A3A"
  tertiary-outline-text-dark: "#D58A8A"
  # Hover. A filled button gets a darker fill and keeps its label. An outlined or text button gets
  # a tint, and a label with 30% ink.
  primary-action-hover: "#3C5F2E"
  primary-action-hover-dark: "#3E632E"
  secondary-action-hover: "#255B7B"
  secondary-action-hover-dark: "#1F4C66"
  tertiary-action-hover: "#652A2A"
  tertiary-action-hover-dark: "#733838"
  error-action-hover: "#782621"
  error-action-hover-dark: "#8B2D27"
  primary-text-hover: "#3A5B2D"
  primary-text-hover-dark: "#B5D8A8"
  secondary-text-hover: "#224E67"
  secondary-text-hover-dark: "#ABD1E3"
  tertiary-text-hover: "#672F2D"
  tertiary-text-hover-dark: "#DFC4C1"
  # The text of a field, a button and an icon button in dark theme (see Colors).
  primary-text-dark: "#A0D18E"
  secondary-text-dark: "#91C7E3"
  tertiary-text-dark: "#DDB5B2"
  slate: "#5B6470"
  # On-fill inks. Action fills are deep in BOTH themes, so on-accent is white
  # in light and the off-white ink in dark (never #15201A on a deep fill).
  # Status-hue fills (info/warning/slate chips) LIFT in dark, so their text
  # flips to near-black via the separate on-status slot.
  on-accent: "#FFFFFF"
  on-status: "#FFFFFF"
  # Status hues as AA-safe small text: -darken stop in light, lifted base in dark.
  success-text: "#235C18"
  warning-text: "#8F6007"
  error-text: "#C1423A"
  # Semantic status (own slots — error is a dedicated bright red, distinct from tertiary copper)
  info: "#2B6CB0"
  success: "#3D8B2E"
  warning: "#C98B0D"
  error: "#C1423A"
  error-action-bg: "#882B25"
  error-action-bg-dark: "#9E332C"
  # Surfaces & inks (light)
  canvas: "#F6F8F5"
  surface: "#FFFFFF"
  surface-2: "#EEF1EC"
  surface-sunken: "#E9EFE7"
  code-surface: "#EEF1EC"
  on-surface: "#0F1410"
  on-surface-muted: "#4D544A"
  on-surface-faint: "#676F64"
  on-surface-disabled: "rgba(15, 20, 16, 0.38)"
  # Borders & lines (light)
  divider: "#EEF1EC"
  border: "#DDE4D9"
  border-strong: "#C6CEC2"
  border-green: "#DEEAD6"
  # Interaction tints
  hover-tint: "color-mix(in srgb, #6AA84F 10%, transparent)"
  table-hover: "color-mix(in srgb, #6AA84F 7%, transparent)"
  row-draft: "color-mix(in srgb, #6AA84F 10%, transparent)"
  row-edit: "color-mix(in srgb, #3B8FC2 9%, transparent)"
  focus-ring: "#3B8FC2"
  overlay: "rgba(33, 33, 33, 0.498)"
  # Dark theme counterparts (apply when [data-theme="dark"])
  canvas-dark: "#32333D"
  surface-dark: "#37373F"
  surface-2-dark: "#2B2C34"
  on-surface-dark: "#E6E9E4"
  on-surface-muted-dark: "#C0C3BE"
  border-dark: "#474B44"
  primary-dark: "#74B85C"
  secondary-dark: "#56A6D6"
  tertiary-dark: "#C26B6B"
  error-dark: "#D9706A"
  on-primary-surface-dark: "#8FCB78"
  on-accent-dark: "#E6E9E4"
  on-status-dark: "#15201A"
  hover-tint-dark: "color-mix(in srgb, #74B85C 14%, transparent)"
  table-hover-dark: "color-mix(in srgb, #74B85C 10%, transparent)"
  success-text-dark: "#5FB84A"
  warning-text-dark: "#DDA02E"
  error-text-dark: "#E59B96"
typography:
  display:
    fontFamily: Roboto
    fontSize: 39px
    fontWeight: 300
    lineHeight: 1.15
    letterSpacing: -0.02em
  page-title:
    fontFamily: Roboto
    fontSize: 31px
    fontWeight: 400
    lineHeight: 1.2
    letterSpacing: -0.015em
  section-title:
    fontFamily: Roboto
    fontSize: 25px
    fontWeight: 500
    lineHeight: 1.25
    letterSpacing: -0.005em
  panel-title:
    fontFamily: Roboto
    fontSize: 20px
    fontWeight: 500
    lineHeight: 1.3
  group-label:
    fontFamily: Roboto
    fontSize: 16px
    fontWeight: 600
    lineHeight: 1.4
    letterSpacing: 0.01em
  micro-heading:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 600
    lineHeight: 1.45
    letterSpacing: 0.02em
  lead:
    fontFamily: Roboto
    fontSize: 18px
    fontWeight: 400
    lineHeight: 1.55
  body:
    fontFamily: Roboto
    fontSize: 16px
    fontWeight: 400
    lineHeight: 1.6
  body-small:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 400
    lineHeight: 1.4286
    letterSpacing: 0.01em
    fontFeature: "'tnum' 1"
  body-small-medium:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 500
    lineHeight: 1.5
    letterSpacing: 0.01em
    fontFeature: "'tnum' 1"
  caption:
    fontFamily: Roboto
    fontSize: 12px
    fontWeight: 400
    lineHeight: 1.45
    letterSpacing: 0.02em
    fontFeature: "'tnum' 1"
  label:
    fontFamily: Roboto
    fontSize: 12px
    fontWeight: 600
    lineHeight: 1.4
    letterSpacing: 0.07em
  # A type role for a real value: a count, a total or a status from the API.
  # Real counts, sparklines and recent activity may use it. Never for an
  # invented value. See Do's and Don'ts.
  metric:
    fontFamily: Roboto
    fontSize: 48px
    fontWeight: 300
    lineHeight: 1
    letterSpacing: -0.02em
    fontFeature: "'tnum' 1"
  button:
    fontFamily: Roboto
    fontSize: 14px
    fontWeight: 500
    lineHeight: 1
    letterSpacing: 0.01em
  code-inline:
    fontFamily: "Consolas, SF Mono, Menlo, monospace"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 1.4
    fontFeature: "'zero' 1"
  code-block:
    fontFamily: "Consolas, SF Mono, Menlo, monospace"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 1.7
    fontFeature: "'zero' 1"
rounded:
  sm: 3px
  md: 4px
  lg: 8px
  full: 9999px
spacing:
  unit: 4px
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
  xl: 32px
  panel-padding: 16px
  cell-pad-x: 16px
  cell-pad-y: 6px
  row-dense: 36px
  row: 44px
  # Grid density tiers (Tweaks options only; the app uses Comfortable; see Layout)
  row-comfortable: 44px
  row-cozy: 38px
  row-compact: 32px
  appbar-height: 56px
  drawer-width: 189px
  content-max-width: 1600px
  reading-max-width: 760px
  form-max-width: 560px
  toolbar-search-max: 360px
components:
  button-primary:
    backgroundColor: "{colors.primary-action-bg}"
    textColor: "{colors.on-accent}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 6px 16px
    height: 36px
  button-primary-hover:
    backgroundColor: "{colors.primary-action-hover}"
  button-outlined:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.primary-outline-text}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 6px 16px
    height: 36px
  button-outlined-hover:
    backgroundColor: "{colors.hover-tint}"
    textColor: "{colors.primary-text-hover}"
  button-destructive:
    backgroundColor: "{colors.tertiary-action-bg}"
    textColor: "{colors.on-accent}"
    typography: "{typography.button}"
    rounded: "{rounded.md}"
    padding: 6px 16px
    height: 36px
  button-destructive-hover:
    backgroundColor: "{colors.tertiary-action-hover}"
  icon-button:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface-muted}"
    rounded: "{rounded.full}"
    size: 36px
  input-field:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface}"
    typography: "{typography.body-small}"
    rounded: "{rounded.md}"
    padding: 8px 12px
    height: 40px
  chip-soft:
    backgroundColor: "{colors.primary-surface}"
    textColor: "{colors.on-primary-surface}"
    typography: "{typography.caption}"
    rounded: "{rounded.full}"
    padding: 2px 10px
    height: 24px
  chip-selected:
    backgroundColor: "{colors.primary-action-bg}"
    textColor: "{colors.on-accent}"
  card:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface}"
    rounded: "{rounded.md}"
    padding: "{spacing.panel-padding}"
  dialog:
    backgroundColor: "{colors.surface}"
    rounded: "{rounded.lg}"
    padding: "{spacing.lg}"
  table-header:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface-faint}"
    typography: "{typography.label}"
    height: 40px
  table-row:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface}"
    typography: "{typography.body-small}"
    height: "{spacing.row-dense}"
  table-row-hover:
    backgroundColor: "{colors.table-hover}"
  app-bar:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface}"
    height: "{spacing.appbar-height}"
  nav-item-active:
    backgroundColor: "{colors.primary-surface}"
    textColor: "{colors.on-primary-surface}"
    typography: "{typography.body-small-medium}"
    rounded: "{rounded.md}"
  code-block:
    backgroundColor: "{colors.code-surface}"
    textColor: "{colors.on-surface}"
    typography: "{typography.code-block}"
    rounded: "{rounded.md}"
    padding: 16px 18px
  keycap:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.on-surface}"
    typography: "{typography.code-inline}"
    rounded: "{rounded.md}"
    padding: 1px 7px
---

# AHKFlowApp Design System

## Overview

AHKFlowApp is an open-source **AutoHotkey V2 hotstring manager & CLI** for Windows: users define hotstrings and hotkeys once, organize them by profile and category, and download valid `.ahk` scripts through a Blazor WebAssembly web app or the `ahkflow` CLI.

It is a **dense, spreadsheet-first productivity tool** — not a marketing site. Users are Windows automation enthusiasts working in long daily sessions on large datasets. Design priorities, in order: **(1)** efficient reading and inline management of many rows, **(2)** readability and accessibility (high contrast), **(3)** aesthetics. Desktop-primary, mobile-friendly.

The visual language is nature-inspired — green, blue, and copper retinted from a spring-river photo. **"Flow"** evokes a calm typing flow-state and river-like rhythm, expressed subtly through spacing, hairline dividers, and quiet motion — never literal illustration. Target feel: *"Airtable meets Notion tables meets Anthropic minimalism, with enterprise productivity density."*

The system is a **tweaked MudBlazor 9.x theme**: every token compiles back into a `MudTheme` (`PaletteLight`/`PaletteDark`, `Typography`, `Shadows`, `LayoutProperties`, `ZIndex`) plus a thin CSS layer for the code role MudBlazor has no slot for. The MudBlazor Default Baseline (v9.4) is authoritative for every foundation value AHKFlowApp does not override.

**In the Blazor app.** The theme is a hand-written `MudTheme` class in the app, not generated from these tokens. The outlined icons map to MudBlazor's `Icons.Material.Outlined`; at its baseline the app still uses `Icons.Material.Filled` in most places. The app does not serve `consolas.ttf`: code uses the code stack (see Typography).

Voice is **calm, utilitarian, concise**: sentence case everywhere (buttons included — "Add", "Reload", "Delete 3 selected"), UPPERCASE only for column headers, field labels, and eyebrows. No hype, no emoji in product chrome.

## Colors

The palette is nature-derived, low-saturation, and calm. Light theme is canonical; the tokens above carry `-dark` suffixed counterparts for the dark theme (applied via `[data-theme="dark"]`).

- **Primary — brand green (#6AA84F):** main CTAs, links, success accents, the "AHK" wordmark. Under text it is always the darker action tone #4C7939, which darkens to #3C5F2E on hover. A pale green wash (`primary-surface`, #EEF7E9) is the brand tint of the active nav pill.
- **Secondary — flow blue (#3B8FC2):** secondary actions, the "flow" wordmark, row-edit tint, and the **focus ring** color.
- **Tertiary — copper red (#8C3A3A):** destructive *component* actions the user chooses — Delete buttons, delete icon buttons, error-state chips, validation borders. Warm and intentional, not alarming.
- **Error — bright red (#C1423A):** reserved for real *error messages* the system reports — error alerts, error toasts, RFC 9457 ProblemDetails banners. Never used for user-chosen destructive buttons.
- **Semantic status:** info #2B6CB0, success #3D8B2E, warning #C98B0D — each its own slot, never remapped from brand hues.
- **Filled-button-safe tones:** the raw brand anchors (#6AA84F, #3B8FC2) don't clear WCAG AA against white text at button sizes, and dark theme's lifted ramp makes it worse. Filled buttons and outlined/text-button labels use dedicated darker "action" tones instead (#4C7939 primary / #2A678C secondary in light; #467034 / #235674 for filled backgrounds in dark). The same rule covers every green-filled element — count badges, checkmark fills, FABs, power toggles — never raw #6AA84F under light text.
- **On-fill inks:** text on filled *action* fills is `on-accent` — white in light, off-white ink #E6E9E4 in dark (the dark action fills stay deep, so light text is what clears AA). Filled *status-hue* chips (info/warning/slate) lift to mid tones in dark and flip to near-black `on-status` #15201A instead. Status hues used as small text on surfaces take the dedicated text-safe colors: `success-text`/`warning-text` are the -darken stop in light and the lifted base in dark; `error-text` is the base in light and the -lighten stop in dark.
- **Text on a tinted row:** the text of a field, a button and an icon button uses `primary-text`, `secondary-text`, `tertiary-text` and `label-text`. In light these are the `*-outline-text` colors and the faint ink. In dark they are the -lighten stop mixed with ink (80% for green and blue, 55% for copper) and the muted ink, because a new row and a row in edit have a tint, on which the outline colors read only 3.3 to 4.0:1. The three mixes come out at `primary-text-dark` #A0D18E, `secondary-text-dark` #91C7E3 and `tertiary-text-dark` #DDB5B2. They are in `tokens/colors.css`, because `tokens.json` holds no mix; `label-text` and `error-text` are in `tokens.json`.
- **Neutrals:** a green-grey neutral ramp underpins everything. Light canvas is river-pale #F6F8F5 with pure-white surfaces; ink is near-black #0F1410 (≈17.3:1 on canvas). Dark theme uses MudBlazor's neutral dark grays (#32333D canvas / #37373F surface) with **off-white ink #E6E9E4 — never pure white** (it haloes). Brand accents lift slightly in dark (green → #74B85C, blue → #56A6D6, copper → #C26B6B).
- **Slate (#5B6470):** the sixth hue of the chip palette, beside green, blue, copper, info-blue and warning-amber. No page uses it now: a category has no color.

**Copper vs. red rule of thumb:** if the *user chooses* the action (delete, remove, clear) → copper. If the *system reports* a failure → red.

## Typography

Two families: **Roboto** for all reading text and headings, and the code stack `--ahk-font-code` for code, CLI blocks and keycaps. The code stack is Consolas when the device has it, then SF Mono, Menlo and the browser's monospace font. The design system does not distribute Consolas.

- **Scale:** Major Third (1.25) above body; hand-tuned 16/14/12 core below. Headings read as clear level changes without stealing viewport from data rows.
- **body-small (14px) is the workhorse** — grid cells, tables, and most of the app are set there, not 16px. Body prose never drops below 16px; 12px caption is the content floor.
- **Numerals:** tabular figures (`tnum`) in grids, counts, and timestamps so columns align; proportional in running prose. **Slashed zero** (`zero`) in all code so `0` never reads as `O`.
- **Labels/overlines** (12px, 600, +0.07em) are strictly UPPERCASE — column headers, field labels, eyebrows.
- **Buttons** are 14px medium with `text-transform: none` (sentence case).
- Headings step down below 600px viewports (display 39→30, page-title 31→26, section-title 25→21); body sizes hold. Editable inputs lift to 16px on mobile to prevent iOS zoom.

## Layout

Desktop-first app shell: a **56px app bar** (z-index 1300) with the brand corner, and a **collapsible drawer** (z 1100; 189px expanded, the width of its widest item; 72px collapsed; 200px overlay drawer on mobile) holding sectioned nav (**Editor / Scripts / System**). Content scrolls under the sticky shell, max width 1600px.

The brand corner shows the logo mark (`assets/brand/logo-light.svg` / `logo-dark.svg`) with "AHKFlowApp" set as text. A collapsed rail shows the mark alone.

The app bar and the drawer have the surface color: white in light theme, and `surface-dark` #37373F in dark theme. The mist, sage, fern and green plates are options of the kit's Tweaks panel only.

- **Rhythm:** a strict **4px base unit** governs padding, gaps, and row heights.
- **Density:** grids use **Comfortable 44px** rows. **Cozy 38px** and **Compact 32px** are Tweaks options only; the app has no density setting. Header text never drops below the 12px floor at any tier. Minimum mobile hit target is 44px; sub-44px icon controls expand their touch area to 44px on coarse pointers without changing visual size. Cell padding is 16px horizontal, 6px vertical at the default tier. (The generic Table primitive keeps a single 36px `dense` mode.)
- **Canonical page:** a single 16px-padded paper wrapping toolbar + grid. Toolbar pattern: primary action (Add) + secondary (Reload) on the left, spacer, search on the right (max 360px). Profiles and Downloads have no search.
- **Page header:** every page opens with one baseline row — the page title plus its live count or status chips — then a 14px gap to the content. Home uses the same row with "AutoHotkey hotstring manager & CLI" (18px, brand action tone) as its subtitle. No page invents its own header.
- **Width tiers:** every page uses exactly one of three left-anchored widths — `content-max` 1600px (data grids, Home, Downloads, Profiles), `reading-max` 760px (Health, Changelog), `form-max` 560px (Settings). All tiers share the same left origin; narrow pages are never centered.
- **Z-index ladder** (MudBlazor): drawer 1100 · popover 1200 · appbar 1300 · dialog 1400 · snackbar 1500 · tooltip 1600.

## Elevation & Depth

Backgrounds are **flat**: tinted canvas + flat white surfaces. No gradients, no photographic backgrounds, no textures, no glassmorphism.

Surface depth maps to the **MudBlazor elevation ramp (0/1/2/4/8)** — never arbitrary box-shadows. Shadows are soft, neutral, low-contrast in light; deeper in dark:

- Elevation 1: `0 1px 2px rgba(15,20,16,0.10), 0 1px 3px rgba(15,20,16,0.06)`
- Elevation 2: `0 2px 4px rgba(15,20,16,0.10), 0 3px 6px rgba(15,20,16,0.07)`
- Elevation 4: `0 4px 10px rgba(15,20,16,0.11), 0 8px 18px rgba(15,20,16,0.08)`
- Elevation 8: `0 8px 22px rgba(15,20,16,0.14), 0 16px 38px rgba(15,20,16,0.10)`

Flat/outlined cards use a 1px green-grey border (#DDE4D9) instead of a shadow. Two border tiers share one hue: `divider` for faint in-card hairlines, `border` for structural edges. Dialog overlays use a ~50% dark scrim; that and low-alpha hover tints are the only transparency.

## Shapes

MudBlazor default **4px radius** everywhere: buttons, inputs, paper, chips, code blocks. **3px** for inline code, **8px** for dialogs and popovers, **pill (9999px)** for filter chips and badges. Never mix arbitrary radii; icon buttons are circular.

Iconography is **Material Symbols (Outlined)** — `FILL 0, wght 400`, tracking the Roboto body weight. No custom icon font. Canonical names: Home `home`, Hotstrings `abc`, Hotkeys `keyboard`, Known shortcuts `keyboard_alt`, Downloads `download`, Profiles `group`, Categories `label`, Health `monitor_heart`, Recycle Bin `restore_from_trash`, Settings `settings`, Changelog `history`; actions Add `add`, Reload `refresh`, Edit `edit`, Delete `delete`, Bulk delete `delete_sweep`, Restore `restore_from_trash`, Delete forever `delete_forever`, Commit `check`, Cancel `close`, Save `save`, Search `search`, History `history`, Open the full editor `open_in_full`, Copy `content_copy`, Close without saving `arrow_back`, Import `upload_file`, More options `tune`, Preview `visibility`, Legend `help_outline`, Clipboard `content_paste`, Expand `expand_more` and `expand_less`, Download all `archive`; Window context `desktop_windows`, Known shortcut `warning`, Default profile `star` (filled: the one use of `FILL 1`), other profiles `star_border`.

## Components

### Buttons

Filled primary (green, white text, darkens on hover/press), outlined (neutral border via `currentColor`, green-dark text, brand-soft hover tint), and text variants. Filled and outlined labels use the AA-safe action tone (#4C7939), not the raw brand swatch (#6AA84F) — see Colors. Four color slots: primary, secondary, **tertiary (copper) — the destructive color for user-chosen actions** (Delete, Remove), and error (bright red, reserved for system-reported failures — never a plain delete button). Sizes: small 30px, medium 36px (default), large 42px. Sentence case, 14px medium.

**Hover.** A filled button keeps its label and gets a darker fill (`*-action-hover`). An outlined or text button gets a tint of its color (10%; in dark theme 14%, and 16% for copper and error) and a label with 30% ink (`*-text-hover`), because on the tint the label at rest reads as low as 4.2:1. A filled label in each of the four colors, and an outlined or text label in green, blue and copper, reads at least 4.5:1, at rest and on hover, also in a new row, in a row in edit and in a notice. An outlined or text button in the error color does not reach that on a tint, and no page uses one. Green text in a notice, such as the label of a button, is `on-primary-surface` #2D5720, and `on-primary-surface-dark` #8FCB78 in dark theme.

**Blocked icon button (`BlockedIconButton`).** An icon action that cannot run right now, such as a download of a profile that is being edited, shows this button in place of its `IconButton` for as long as it is blocked. It looks disabled: the icon at 40%, the default cursor, no hover tint. It is not disabled: it has `aria-disabled`, takes focus and keeps its focus ring. Its reason is one short sentence that says what to do first ("Save your changes first"). Hover and focus show the reason in a tooltip, a click or a key press shows it in an info toast, and a screen reader reads it as the button's description.

### Chips & tags

System-wide convention: **deselected = soft tone, selected = filled solid with on-fill text** — the selected fill uses the hue's AA-safe action tone (green fills with #4C7939, never the raw #6AA84F swatch, whose white-text contrast is only 2.9:1), and the text is `on-accent` for the brand hues and `on-status` for the status hues (which flip to near-black in dark — see Colors). Chips accept semantic aliases and six raw swatch hues (green/blue/copper/info/warning/slate). Text on a soft tint or an outline is the hue's `-darken` stop in light theme; in dark theme it lifts to the `-lighten` stop mixed 60/40 with ink, set per theme scope (`--ahk-chip-lift`), so every hue clears 4.5:1. Outlined chips are quiet bordered tags. A profile is always a neutral outlined chip (`default`), and a category a neutral soft one, because neither has a color. Filter chips may carry a trailing match-count badge and a clear (×). Category filter chips render solid when selected.

**Table chip overflow (`ChipOverflow`).** In grid cells that carry a *set* of chips (Profiles, Categories), a row must stay **one line tall and scannable** no matter how many values it holds. `ChipOverflow` renders the first value (`max` defaults to 1) as a normal chip and collapses the remainder into a dashed neutral **"+N" pill**; hovering the pill (or tapping, on touch — the tap pins it open until an outside click) reveals the hidden chips in a small popover above the cell. That popover, like every `Tooltip`, is placed with `position: fixed`: a cell that clips its content never cuts it, it moves to the other side when there is no room, and it stays 8px inside the window. The visible chip is the row's **first-assigned** value, not alphabetical, so it doesn't jump around while editing. Zero values render a muted em-dash (`—`), never an empty cell; the Profiles column of the Hotstrings and Hotkeys pages uses `ProfileChips`, below. The full uncapped set still shows inside the editor and mobile detail. Never wrap chips to a second line inside a data row.

**Profiles cell (`ProfileChips`).** The Profiles cell of the Hotstrings and Hotkeys pages follows the app (`EntityChips`): an item that applies to all profiles shows one **All profiles** info chip; an item in no profile shows one **No profile** warning chip, because no script contains it. That chip takes keyboard focus, and its tooltip, on hover and on focus, wraps at 320px (`Tooltip` `maxWidth`): "No script contains this item. Open it and choose its profiles.", or, when the item breaks rules, names them before "Open it, fix those values, and choose its profiles." Otherwise each profile is a neutral outlined chip, through `ChipOverflow`.

**Multi-select trigger label.** The shared `CategorySelect` dropdown summarises its selection in the closed trigger as: **none →** the muted placeholder (`No category`, or the caller's own `emptyLabel`, such as `Select profiles`), **exactly one →** that value's name, **more than one → "N selected"**. This is structural — the label can never truncate to `App Lau…` in a narrow column. Selecting an option keeps the dropdown **open** (it's a multi-select); it closes only on an outside click or the trigger. Where no visible label sits beside the trigger, as in an inline grid row, `ariaLabel` names it.

### Hotstring kinds & Kind chip

Every hotstring has a **kind** (repo enum `HotstringKind`) — one of four, shown in the grid's **Kind** column via `HotstringKindChip`:

- **Text** — a literal replacement (the default). The dominant kind, so it renders **quiet**: a neutral surface-2 / ink-muted chip with no hue, keeping the grid calm so only the special kinds draw the eye.
- **Date & time** — inserts the current date/time from a chosen format, optionally offset. Teal tint.
- **Macro** — a scripted sequence with `{{cursor}}` / `{{key:Enter}}` / `{{key:Tab}}` tokens. Magenta tint.
- **Raw** — a verbatim AutoHotkey V2 definition, parsed for its trigger and options. Amber tint, **always with a warning glyph** and the accessible warning *"Verbatim AutoHotkey definition — review before running."* — a syntax error in a Raw definition can break the whole profile script.

The special-kind hues are a deliberate data wheel kept **clear of the brand triad**: teal (oklch H 200), magenta (H 350), amber (H 70) for Date & time, Macro, and Raw (Text carries no hue). Each renders as a soft tint (`color-mix(in oklch, surface 84%, hue)` background, `mix 35% ink` text) so light/dark track without a dark-mode selector. The text lightness rides on `--ahk-action-chip-ink-l`, as on the Action chip (see Hotkey actions): in dark theme it lifts to 0.78 (Raw 0.76), so every chip clears 4.5:1. These are *data* chips — never selectable, never filled solid like the category filter chips. **Text always renders quiet** (neutral, no hue); Date & time, Macro, and Raw carry their soft tint. Raw always keeps its warning glyph. The hotkey Action chip (see Hotkey actions) uses the same soft-tint formula for five more hues: Send text H 300, Send keys H 240, Run H 140, Window H 200 and Remap H 260.

**Option-glyph legend.** Trigger options ride as faint monospace glyphs after the Kind chip, decoded in the Kind column header's help tooltip: `* = expands immediately · ? = triggers inside words · C = case sensitive · O = omits ending character · window icon = only in a specific app · clipboard icon = pasted via clipboard`.

**Kind filter.** A `Kind` select (All / Text / Date & time / Macro / Raw) sits in the toolbar beside the category filter chips, narrowing the grid by kind independently of the category chips.

### Hotkey actions

Every hotkey does one of seven things (repo enum `HotkeyActionKind`), shown in the grid's **Action** column via `HotkeyActionChip`:

- **Send text** `text_fields`, violet (H 300) — types text as written.
- **Send keys** `keyboard`, blue (H 240) — presses one key, with modifiers.
- **Run** `play_arrow`, green (H 140) — starts a program, opens a URL or a folder. In the script, `%USERPROFILE%`, `%APPDATA%` and `%LOCALAPPDATA%` in the target become `EnvGet` calls.
- **Window** `window`, teal (H 200) — minimizes, maximizes, restores, closes, pins or snaps the active window.
- **Remap** `swap_horiz`, indigo (H 260) — makes the key act as another key.
- **Disable** `block`, neutral — the key does nothing.
- **Raw** `warning`, amber (H 70) — unchecked AutoHotkey, with the accessible warning *"Raw is unchecked AutoHotkey. A mistake here can stop the whole profile script from loading."* in its `aria-label`, because its colour and icon reach no screen reader.

The five hues use the hotstring chips' soft tint: `color-mix(in oklch, surface 84%, oklch(0.62 C H))` background, `mix 35% ink` into `oklch(0.52 C H)` text. Disable mixes the surface with the disabled ink and uses muted text. Raw is the only chip allowed to stand out: surface 80% and ink 30%. In dark theme the text stop lifts from L 0.52 to 0.78 (Raw from 0.50 to 0.76), set per theme scope (`--ahk-action-chip-ink-l`), so every chip clears 4.5:1; the app keeps 0.52, which would read 2.4 to 3.3:1 here. Like the Kind chip, the Action chip is *data*: never selectable, never filled solid, never a control.

### Version history

Every hotstring and every hotkey keeps a **version history**. The grid row's **History** action (a `history` icon; hotstring rows order their actions Edit, History, Delete, and hotkey rows History, Delete, Edit, Open the full editor) opens the **history dialog**: a left column of version buttons — `v3 Edit`, `v2 Restore`, `v1 Delete` — each tagged with its **change type** (`Edit` / `Delete` / `Restore`, the repo `HistoryChangeType` enum, colored blue / copper / green with a matching glyph), and a right pane previewing the selected version's snapshot (for a hotstring Trigger, Replacement or Format, and Description; for a hotkey Description, Key and Action; then profile + category counts) with a **Revert** button. Reverting replaces the current record with that snapshot and toasts confirmation. Newest version first; the newest is selected on open. An item without versions reads "No history yet.". On a narrow screen the columns stack. A hotkey version from before the typed actions reads "Legacy" with its old action.

### The hotstring editor

A new hotstring, and any hotstring that inline edit does not cover, opens in a **full-screen dialog** (`HotstringEditDialog`), built on the same frame as the hotkey editor: one centered column of at most 760px, with a back arrow ("Close without saving"), "New hotstring" or "Edit hotstring", and **Save**. Inline edit covers only **Text** rows without a window context; while such a row is edited, "More options / change kind" opens it here. The fields come in this order:

1. The broken-rules notice, when the stored hotstring breaks rules.
2. The **kind toggle**: Text, Date & time, Macro and Raw as one radio group, the chosen one filled in the primary action tone. A change that would lose something asks first, with **Switch** and **Cancel**.
3. **Trigger**, focused on open. Raw has none: its definition names the trigger.
4. The panel of the chosen kind. Text: a Delivery select (Auto, Typed, Clipboard) with its explanation, then the replacement; under it an offer to switch to Macro when the text holds tokens, or to Raw when it looks like AutoHotkey code, each dismissible. Macro: "Insert:" with Cursor, Enter and Tab, then the replacement. Date & time: a Format select that shows each preset as it reads now, "Custom…" for your own format, "Adjust date" with an amount and a unit, and a live preview line; no replacement. Raw: the definition in the code font, the path warning, "Examples" (closed at first, each with a copy button), what the text says (Trigger, Options, Body, and the comment that moves to Description), and its warning.
5. **Generated AutoHotkey code**, closed at first. For Text a small chip above the code says **Typed** or **Clipboard**. A wrong value shows on its field, or in the panel when it has no field.
6. Description; "Apply to all profiles" with the profile picker; Trigger options (Case sensitive, Expand immediately, Trigger inside words, Omit ending character, which is disabled under Expand immediately; not for Raw); Window context; Categories.

A message for Trigger, Replacement or the window Value sits on its field. Any other message goes in one error alert at the end, scrolled into view.

### The hotkey editor

A new hotkey, and any hotkey that inline edit does not cover, opens in a **full-screen dialog** (`HotkeyEditDialog`) on the canvas, in one centered column of at most 760px. Inline edit covers only **Send text** and **Run** rows whose key is valid. The title row stays in place while the form scrolls: a back arrow ("Close without saving"), "New hotkey" or "Edit hotkey", and **Save**. The fields come in this order:

1. The broken-rules notice, when the stored hotkey breaks rules.
2. **Key** (the key picker), the Ctrl, Alt, Shift and Win checkboxes, and the shortcut warning.
3. The **action toggle**: the seven kinds as one radio group in a tinted tray, icon and label, the chosen one filled in the primary action tone. It fits one row on a wide screen and wraps on a phone. Changing the kind keeps every typed value.
4. The panel of the chosen kind. Send text: a text of four lines. Send keys: four checkboxes and "Key to press". Run: "Target kind" and "Target", with the path warning under it. Window: "Do what". Remap: "Behaves as". Raw: its warning, then a body of six lines in the code font, with the path warning under it. Disable has none.
5. **Generated AutoHotkey code**, closed at first. While it is open it follows the form; when a value is wrong, that field shows why and the panel reads "Fix the highlighted fields to see the generated code.".
6. Description, "Apply to all profiles" with the profile picker, Window context, and Categories.

Each message sits on its own field. Only a message without a field, such as an API failure, goes in one error alert at the end, scrolled into view.

### Importing hotstrings

**Import** on the Hotstrings page opens a full-screen dialog (`HotstringImportDialog`) on the editors' frame: a back arrow ("Cancel import"), "Import hotstrings", and **Import {n}**, where n counts the ready and warning rows. In order: "Paste your .ahk script" in the code font; "Upload .ahk / .txt" (outlined, at most 1 MB); "Apply to all profiles" with the profile picker; **Preview**; then the summary "{ready} ready, {warnings} with warnings, {duplicates} duplicates skipped, {invalid} invalid" and a table of Line, Trigger, Replacement and Status. Status is a chip: Ready green, Warning amber with the dropped flags, Duplicate neutral, Invalid copper with the reason. Any change to the script drops the preview, so **Import {n}** never counts text that is no longer there. A script over the size limit shows its length and the limit in an error alert, never a silent cut.

### Profiles and downloads

**Profiles** is a table of Default, Name, Created, Updated and Actions, with the default profile on top. A filled amber star marks the default and an outlined one marks the others; each star has a name for screen readers. A row is edited in place: the Default checkbox and the name in the row, and under it, on the same tint, the header template (20 lines) and the footer template (10 lines) in the code font. Each template has its own path warning under it. Several rows can be in edit at once. A save or a delete of another row, or a Reload, keeps what is typed. **Insert preset** (outlined, above the header) opens `HeaderPresetPickerDialog`, which adds a ready-made block to the end of the header.

An expanded row shows the stored templates in code blocks, and under them the **Script preview** panel: a header button that opens and closes it (`aria-expanded`), Refresh (filled green), Copy (outlined blue, off without a script) and the number of hotstrings and hotkeys. The panel asks for a Refresh first, and again after its profile is saved, so it never shows an old script as the current one.

The **download** button of a row has three states, checked in this order: a small spinner while this row downloads; a `BlockedIconButton` while the row is in edit, because the file comes from the saved profile; off while another row downloads. **Delete** asks first, and its question names how many items apply only to this profile. The toast after it is a warning when items are left in no profile.

**Downloads** is a plain table of Default, Name and an outlined green Download button per profile, with **Download all (zip)** in the toolbar. The button of a row is off only while its own file is made. The page shows no script; the preview is on Profiles.

### Home

Under the page header come a short text, three cards, and the CLI quickstart beside the recent activity. Each card (Hotstrings, Hotkeys, Profiles) has an icon and a label in muted ink, the total as a `metric`, "+{n} this week", and a bar for each of the last 14 days (UTC). The bars are at most 40px high, in the outlined-button green, on a hairline. Each card is scaled to its own highest day, and the group of bars has the label "{n} created in the last 14 days". Recent activity lists the five newest changes: a dot (green for a new hotstring, amber for a hotkey, blue for a profile, gray for an update), the text, and the time.

**Unknown is not zero.** A total shows a number only when the data arrived.

| State | Totals | "+{n} this week" and bars | Recent activity | Alert |
| --- | --- | --- | --- | --- |
| Loaded, also when empty | the number, 0 included | shown | the newest changes | none |
| Signed out | "—" | none | "—" | info: "You are not signed in. Log in to see your dashboard." with Log in |
| Loading | "—" | a gray block | a gray block | none |
| Failed | "—" | none | "—" | warning: "We couldn't load your dashboard data. Please try again later." |

### Recycle Bin

Deleting a hotstring or hotkey moves it to the **Recycle Bin** (a System-section nav page), not oblivion. The bin lists **both kinds together** in one table, the newest delete first: **Item** (a green Hotstring or blue Hotkey chip), **Name** (the trigger in the code font, or the description of a hotkey), **Details** (what the Replacement column of the Hotstrings page shows, or the keys of a hotkey), and **Deleted** (date and time). Each row has two actions: **Restore** (green) and **Delete forever** (copper, because the user chooses it). Delete forever asks first: title "Delete forever?", body `Delete "{name}" forever? This cannot be undone.` While one row is busy, only its own two buttons are off. A single **Reload** sits in the toolbar; the empty state reads "No deleted items."

A restore can be **refused**, for example because another item now uses the same trigger or keys: the item stays in the bin and an error toast gives the reason. A hotstring or hotkey that breaks a rule comes back in no profile, and a warning toast names the rules. That toast stays until the user closes it. Backed by the repo `DeletedHotstringDto` / `DeletedHotkeyDto`.

### Known shortcuts

The **Known shortcuts** page (an Editor-section nav page, `keyboard_alt`) lists the shortcuts AHKFlowApp warns about when a hotkey picks the same keys. It has **one row per use, never per combination**: a browser combination holds a Chrome use and an Edge use, and each is silenced on its own. Columns: **Combination** (code font), **Used by**, **What it does**, **Where it applies** ("Anywhere" or "Only in front"), **Source**, and **Actions**. The Source chip reads "Silenced" when the use is silenced, otherwise "Yours" (primary) for the owner's own record or "Built in". The one row action is an icon button that **shows the row's state, while its tooltip names the action**: a ringing bell (`notifications_active`, "Stop warning about this") on a use that still warns, a crossed-out bell (`notifications_off`, "Warn about this again") on a silenced one, and a copper `delete` ("Delete this record", confirmed) on the owner's own record. Its `aria-label` names the use in full. Add opens an outlined panel above the table to record a shortcut, with the key picker. Backed by the repo `ManagedKnownShortcutDto`.

In a window narrower than 960px the table becomes flat cards, without expanding: the combination, the source chip and the action on one row, then "Used by: What it does", then the scope. Long text wraps anywhere. The cards come in pages of 20, with a **numbered page control** (previous, page numbers, next; the current page filled in the primary action tone) under the list when there is more than one page. A search or a shorter list moves back to page 1.

### Inputs

White surface, 1px #C6CEC2 rest border, 4px radius, 40px height, 14px text. Focus swaps the border to flow blue plus a blue focus ring (`0 0 0 2px canvas, 0 0 0 4px #3B8FC2`). The ring sits on the field, once, also around a field with an error. Validation errors use copper borders/labels inline after a commit attempt. Labels and messages at 12px use the same text tones as an outlined button (see Colors), never the raw blue or copper. A multi-line field looks the same, and code in it uses the code font. A placeholder uses the faint ink, so it clears 4.5:1. Escape closes an open list before it closes the dialog around it.

**Key picker (`KeyPicker`).** Every key-shaped field is one input with suggestions: type freely, or pick a suggestion. An empty field lists every key; otherwise the keys whose name contains the text, case ignored. Suggestions keep the catalog order, group first, then name with case ignored, and the picker never re-sorts them, so groups stay together. Each suggestion shows its group as a small caption on the right, in the tertiary color. A typed `vk`/`sc` code that is not in the list is offered as the first suggestion, with no group. Text that matches nothing stays in the field as typed: the server judges it, never the picker.

### Data grids & tables

The heart of the product. 40px UPPERCASE label header row, 44px (Comfortable) body rows, hairline row lines (`rgba(15,20,16,0.09)`), a 7% green hover tint (10% in dark theme), near-invisible stripe. Row states: draft rows tint green 10%, rows being edited tint blue 9%. Tabular figures throughout. In a narrow column the filter button moves under the label, and only then is the label cut with an ellipsis. On Hotstrings the Description column can be hidden with "Hide" in its filter box, and a "Columns" switch in a filter box shows it again.

A name too long for its cell ends in an ellipsis, also inside a chip; a cell never cuts text hard at its edge. A sortable header names its column in a button, and a column filter opens from a `filter_list` button beside it as a small box with one "Contains" field. Escape closes the box. A message about an edited row that needs more room than its cell gets a **full-width row of its own under the edited row**, on the same blue tint. A message that fits its cell stays there, under its field, such as the path warning of a Run target.

In a window narrower than 960px the Hotstrings and Hotkeys grids become lists in pages of 10: a tap opens a row in place. **Select mode** adds a checkbox to each row and a bar with Cancel and "Delete {n}" under the list. The floating buttons (Add, and on Hotstrings also Import) hide in select mode, because they would cover that bar.

Profiles and Downloads change by the width of **their own panel**, not of the window, because the open drawer takes a large part of a small window. Under 760px each profile is a card with the same row buttons, and its edit fields and templates stack in the card. Under 480px each download is one line: the star, the name and the button. Both keep their buttons in the toolbar, without a floating button. Categories and the Recycle Bin do the same: they become cards when their panel is less than 640px and 700px wide.

### Feedback

Toasts are short past-tense confirmations ("Hotstring created.") queued in a stack of up to 3. A toast closes by itself after about 3 seconds, but one that names something to repair stays until the user closes it, and does not count toward the 3. In a window narrower than 960px the stack is at most 420px wide and sits to the left of the floating buttons, so it never covers one. Only a toast itself takes clicks, never the space beside it; toasts and snackbars use a plain 1px border with the severity icon — never a colored side-stripe. Alerts render RFC 9457 `title` + `detail` cleanly, and can carry an inline remedy at the right edge (`action` — e.g. a Log in button beside "You are not signed in."). Empty states distinguish truly-empty from filtered-empty: "No hotstrings yet. Add one to get started." when the dataset is empty, "No hotstrings match your search." when a search hides everything, "No hotstrings match the active filters." when facet filters do.

**Advisory warnings.** A hotkey's keys carry a `ShortcutWarning` under them, in the edit dialog and in the inline row: one dense warning alert that never blocks Save. It holds the known-shortcut notice, then the profile-template notice, and, for a Remap, the destination notice. When the destination notice joins another, the subtitles "Key and modifiers" and "Remap destination" split them; alone, a notice has no subtitle. The edit dialog's `BrokenRulesNotice` is also one dense warning alert: each broken rule shows on its own field, and the notice lists only the rules whose field is not on screen.

**Path warning (`PathWarning`).** A path such as `C:\Users\jane\Documents` works only where the user folder has that name. One dense warning alert under the field names the folder, and it never blocks Save. It shows under a Run target, in the edit dialog and in the inline row; under the Raw code of a hotkey and of a hotstring; and under the header and the footer template of a profile. For a Run target it reads `This target uses the user folder "jane". On another computer that folder can have a different name, and then this hotkey does not work.`, with a small outlined button "Use %USERPROFILE%". The button replaces each detected user folder with `%USERPROFILE%`. In a path without quotes, a space can be part of the folder name or the start of the next argument, as in `explorer.exe C:\Users\Jane Doe\Documents`. A correction could then break the target, so there is no button, and the warning reads `This target uses a user folder. On another computer that folder can have a different name, and then this hotkey does not work. The app cannot see where the folder name ends. Put quotes around the path, for example: explorer.exe "C:\Users\Jane Doe\Documents"`. With the quotes, the button is there. For code it reads `This code uses the user folder "jane". On another computer that folder can have a different name, and then the code may not work. Use EnvGet("USERPROFILE") for that folder, for example: Run(EnvGet("USERPROFILE") "\Documents")`, without a button, because the user changes code by hand. The folders `Public`, `Default`, `Default User` and `All Users` have the same name on every computer, so they give no warning. Neither does a line of code that starts with `;`, or the text of a Send text hotkey or of a Text or Macro hotstring.

### Signed-out states

Being signed out is a **fact, not a failure** — it is always **info** severity. Warning is reserved for session expiry ("Your session expired. Log in again to continue."), error for a failed sign-in attempt only. The canonical string is "You are not signed in." — sentence case, period, never "Please log in".

- **Chrome stays.** The nav rail, app bar, and page titles always render; a signed-out user can explore the full product layout.
- **Data pages gate.** Hotstrings, Hotkeys, Known shortcuts, Downloads, Profiles, Categories, and Recycle Bin replace their page body with the **SignInGate**: icon ring + "You are not signed in." + one sentence of what signing in unlocks + a filled Log in button. Never render disabled toolbars or fake-empty grids — "No hotstrings yet." is a lie when the truth is "we don't know". Match the gate's `minHeight` roughly to the body it replaces to limit layout shift on login.
- **Settings, Home, Health and Changelog never gate.** Settings works signed out: it keeps preferences in local storage, and once signed in it uses the preferences saved to the account.
- **Home never gates.** The hero and CLI quickstart are the product pitch; signed-out adds an info alert with an inline Log in action, and stat values render the "—" data placeholder — never a false 0.
- **App bar auth chrome:** the theme toggle is one button with the icon of the theme it switches to: a moon in light theme, a sun in dark theme. The segmented light/dark control is on Settings. Signed out shows an outlined Log in button; signed in shows the greeting plus an initials avatar opening the account menu (name/email header, Settings, Log out).
- **Feedback moments:** signing in shows a full-canvas centered indeterminate progress with "Signing you in…"; sign-in and sign-out each confirm with a success toast ("Signed in as …." / "Signed out.").

### Code & keycaps

Inline code and CLI blocks use the code stack on the code surface with a load-bearing 1px border (the fill can match a panel background, so the border provides the contrast — never fake it by swapping the background). The one exception is the CLI quickstart on Home: it is dark in both themes, #0F1410 with #E6E9E4 text, and has no border. Key combos render as bordered keycaps with a 1px drop edge.

The edit dialogs' **Generated AutoHotkey code** panel (`AhkCodePreviewPanel`) is an outlined panel whose full-width header button opens and closes it (`aria-expanded`). The code sits on surface-2 with the same 1px border, and a `content_copy` icon button at its top right copies it ("Generated code copied."). While a preview runs, a small spinner and "Updating preview…" show, the old code dims to half, and copy is disabled. A panel error, or the reason the panel is empty, replaces the code.

### Motion

Calm and river-like: 120–300ms, `cubic-bezier(0.4,0,0.2,1)`, fades and gentle slides. Hover = subtle tint or darker fill; press = darker fill; disabled = reduced opacity, no pointer events. **No bounce, no infinite decorative loops.** Animate `transform`/`opacity`, not layout properties. `prefers-reduced-motion: reduce` collapses every duration to effectively instant (a global guard in the tokens covers components that set literal durations).

## Voice & tone

Calm, utilitarian, concise — a tool for experienced daily users, never marketing.

- **Voice:** plain, direct, operational. No hype, no exclamation, no hand-holding for obvious controls — e.g. "Define them once, organize them by profile, and download a valid `.ahk` script."
- **Person:** addresses the user as **"you"** ("Manage your AutoHotkey hotstrings…"); the product calls itself **AHKFlowApp**, one spelling in the app bar, the home heading and the tab title.
- **Casing:** sentence case for body, labels, and buttons (`text-transform: none` — "Add", "Reload", "Delete 3 selected"). Column headers, field labels, and eyebrows are UPPERCASE — the label/overline role, see Typography.
- **Microcopy patterns (verbatim from the app):**
  - Toasts: short past-tense confirmations — "Hotstring created." · "Hotstring updated." · "Settings saved." · `Downloaded {file name}`
  - Search placeholder: "Search For Hotstrings" · "Search Hotkeys".
  - Destructive confirm: title "Delete hotstring?", body `Delete "{trigger}"? You can restore it from the Recycle Bin.`, confirm button "Delete". For a hotkey: title "Delete hotkey?", body `Delete "{description}"? You can restore it from the Recycle Bin.` For a profile, which has no Recycle Bin: title "Delete profile?", body `Delete "{name}"? 1 hotstring and 1 hotkey apply only to this profile. After the delete they apply to no profile, so no script contains them until you choose their profiles again. This cannot be undone.` For a category: title "Delete category?", body `Delete "{name}"? 3 hotstrings and 1 hotkey use this category. They are not deleted, but they lose this category. This cannot be undone.`
  - Empty states, truly empty: "No hotstrings yet. Add one to get started." · "No categories yet. Add one to get started." · "No profiles yet. Add one to get started."
  - Empty states, filtered: "No hotstrings match your search." · "No hotstrings match the active filters."
  - Bulk delete: button "Delete {n} selected"; confirm body "Delete {n} hotstrings? You can restore them from the Recycle Bin." · "Delete {n} hotkeys? You can restore them from the Recycle Bin." (properly pluralized, never "(s)").
  - Counts: correct plurals, "1 hotstring" · "2 hotstrings". Never "(s)".
  - Blocked action: say what to do first: "Save your changes first". Info severity, raised on activation (see Do's and Don'ts).
  - Validation: "Trigger is required" · "Replacement is required" · "Name is required".
  - Not-signed-in: "You are not signed in."
- **Punctuation:** no em dashes in UI copy — use commas, colons, semicolons, or periods. The "—" glyph may appear only as a placeholder for data that is empty or unknown. Home is the exception: its text is the app's own, dashes included.
- **Slogan (final):** **"AutoHotkey V2 hotstring manager & CLI."** The app itself writes it on Home without "V2".
- **Errors:** backend returns RFC 9457 ProblemDetails → render `title` + `detail` cleanly. Field-level validation is inline on the input after a commit attempt; request-level errors go to a Snackbar or an inline alert.
- **Destructive color:** follows the same user-chose vs. system-reported split as Colors — copper for buttons the user picks, bright red only for errors the system reports. See the copper-vs-red rule above.
- **Emoji:** not used in product chrome. Unicode glyphs appear only as content (e.g. the `→` in a hotstring replacement, the `>`/`_` prompt in the logo).
- **Sample data:** mockups use neutral, clearly-fake placeholders ("Sam Rivers", `sam@example.com`) — never real user data.

## Accessibility contract

WCAG 2.2 AA is the committed floor (PRODUCT.md). The React design-system kit is a **visual specification**: it demonstrates look, layout, and copy, while full keyboard and assistive-technology support ships in the MudBlazor Blazor app before release — MudBlazor components provide native keyboard operability, roles, and focus management out of the box. This section is the contract the app implementation must satisfy (and the kit follows where cheap):

- **Contrast:** ≥4.5:1 body/small text, ≥3:1 large text and UI components, in **both** themes. Use the action tones and on-fill inks from Colors; never raw brand hues under light text.
- **Focus:** every interactive element shows the flow-blue focus ring on `:focus-visible` (`0 0 0 2px canvas, 0 0 0 4px #3B8FC2`; that hex is light theme — the ring uses the theme blue token, so it lifts to `#56A6D6` in dark). Never suppress `outline` without applying the ring. One shared rule in the tokens applies it globally.
- **Names:** icon-only buttons always carry an `aria-label` (and a tooltip); a decorative tooltip never substitutes for an accessible name.
- **Controls:** interactive elements are native `<button>`/`<input>`/`<select>` or carry the full ARIA pattern (role, state, `tabindex`, keyboard handlers). Checkboxes, switches, radios, selects, sortable headers (`aria-sort`), and facet rows must be keyboard-operable.
- **Overlays:** dialogs trap focus, close on Escape, and return focus to the trigger; popovers and menus close on Escape; triggers expose `aria-expanded`.
- **Structure:** real headings (`<h1>`–`<h3>`) behind the title roles; nav landmarks with `aria-label` and `aria-current`; toast live-region mounted persistently so announcements aren't missed; progress elements carry `progressbar` semantics.
- **Motion:** `prefers-reduced-motion` collapses all durations (implemented in tokens).
- **Touch:** ≥44px hit targets on coarse pointers (the `.ahk-hit` helper expands smaller icon controls).
- **Text:** never below the 12px floor; editable inputs ≥16px on mobile (iOS zoom).

## Do's and Don'ts

- Do use copper for user-chosen destructive actions and bright red only for system-reported errors — never swap them.
- Do set grids, counts, and timestamps in tabular figures, and all code with slashed zeros.
- Do keep body-small (14px) as the data workhorse; never drop content below 12px, and never set prose below 16px.
- Do use the elevation ramp (0/1/2/4/8) or a 1px border for depth — never arbitrary box-shadows.
- Do use the darker "action" tone (not the raw brand swatch) for filled-button text/backgrounds — the raw swatch fails WCAG AA at button sizes.
- Do use the brand asset files for the logo mark and the wordmark — never re-typeset them from a font. The app bar uses the logo mark with "AHKFlowApp" as text; the wordmark files stay for the README, documentation, export covers and the `Wordmark` component.
- Do write sentence case everywhere, UPPERCASE only for the label/overline role.
- Do give every interactive element the flow-blue `:focus-visible` ring — never suppress outline without it.
- Don't invent a number, a timestamp or an activity. Real counts, sparklines and recent activity from the API are allowed, and a stat card shows "—" when no data arrived.
- Don't disable a control whose only explanation is a tooltip. `disabled` carries `pointer-events: none` (see Motion), so the tooltip never reaches a pointer user — screen readers still read the `aria-label`, leaving the sighted mouse user the one stranded. An action that a rule refuses stays enabled and explains itself on activation, with a toast that gives the reason. Model: Restore in the Recycle Bin. An action that cannot run right now, such as a download during an edit, uses `BlockedIconButton`.
- Don't use pure white text on dark surfaces — ink is off-white #E6E9E4 (this includes text on filled buttons: dark `on-accent` is #E6E9E4).
- Don't use gradients, photographic backgrounds, textures, glassmorphism, or backdrop blur.
- Don't use emoji in product chrome; Unicode glyphs appear only as user content.
- Don't add bounce or infinite decorative animation; motion stays 120–300ms and eased.
- Don't invent new green tints — layer `primary-surface`, `on-primary-surface`, and `border-green` instead.
- Don't let the primary green appear as more than one filled CTA per toolbar; secondary actions are outlined or text.
