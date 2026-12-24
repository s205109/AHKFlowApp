# Plan progress: backlog 252

Plan: `docs/superpowers/plans/2026-12-24-selected-kind-icon-is-hard-to-see-plan-252.md`

- Task 1 (icons take the color of their text): done at 9f4670bf. Tests: the new test failed on the three color classes before the fix. All 114 `HotstringEditDialogTests` pass after it. Deferrals: none.
  - Measured in the running app on 2026-12-25, for each of the three selected kinds, with no hover and no focus. The background was blended through transparent parents. Every icon had the color of its text.

    | Icon | Light | Dark |
    |---|---|---|
    | Selected | 5.12:1 on `rgb(76,121,57)` | 4.72:1 on `rgb(70,112,52)` |
    | Not selected | 5.12:1 on `rgb(255,255,255)` | 6.74:1 on `rgb(55,55,63)` |

  - Screenshots, local only: `.superpowers/prototypes/252-app-<light|dark>-<date|macro|raw>.png`.
