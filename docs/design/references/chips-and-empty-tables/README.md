# Pictures of the chips and the empty tables in the design kit

These pictures show the chips in a table cell, the box behind "+N", and the text of a table without
rows in the design kit (backlog 259). Compare the app with them.

All pictures come from the design-system repository at commit `859574a`. The page is
`ui_kits/web_app/index.html`. The kit's user is "Sam Rivers" with the address `sam@example.com`.

The kit's own sample data has no row with two profiles or two categories. So the first four rows of
Hotstrings and of Hotkeys got other values for these pictures. Nothing else of the kit changed.

| File | Window | Theme | Page state |
|---|---|---|---|
| `hotstrings-light-375.png` | 375 x 812 | Light | Hotstrings, the first row opened |
| `hotstrings-light-768.png` | 768 x 1024 | Light | Hotstrings, no row opened |
| `hotstrings-light-1440.png` | 1440 x 900 | Light | Hotstrings, with chips and "+N" |
| `hotstrings-dark-375.png` | 375 x 812 | Dark | Hotstrings, the first row opened |
| `hotstrings-dark-768.png` | 768 x 1024 | Dark | Hotstrings, no row opened |
| `hotstrings-dark-1440.png` | 1440 x 900 | Dark | Hotstrings, with chips and "+N" |
| `hotstrings-box-light-1440.png` | 1440 x 900 | Light | Hotstrings, the mouse on "+1" of the first row |
| `hotstrings-box-dark-1440.png` | 1440 x 900 | Dark | Hotstrings, the mouse on "+1" of the first row |
| `hotkeys-light-1440.png` | 1440 x 900 | Light | Hotkeys, with chips and "+N" |
| `hotkeys-dark-1440.png` | 1440 x 900 | Dark | Hotkeys, with chips and "+N" |
| `hotstrings-search-light-375.png` | 375 x 812 | Light | Hotstrings, a search that matches nothing |
| `hotstrings-search-light-1440.png` | 1440 x 900 | Light | Hotstrings, a search that matches nothing |
| `hotstrings-search-dark-375.png` | 375 x 812 | Dark | Hotstrings, a search that matches nothing |
| `hotstrings-search-dark-1440.png` | 1440 x 900 | Dark | Hotstrings, a search that matches nothing |
| `hotstrings-filter-light-1440.png` | 1440 x 900 | Light | Hotstrings, a category filter that matches nothing |

Two things in these pictures are not the rule. On Hotkeys the "+N" of the first two rows stands under
its chip, but `DESIGN.md` says that a row stays one line high. The opened row at 375px has a "+N", but
`DESIGN.md` says that it shows every chip. The app follows `DESIGN.md`.

The app differs from these pictures on purpose in some places. They are listed in
[`docs/design/README.md`](../../README.md#where-the-app-differs-on-purpose).
