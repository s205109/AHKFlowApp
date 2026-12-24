# 248 - Remove Bootstrap from the app

## Metadata

- **Epic**: Design system adoption
- **Type**: Refactor
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

The app loads the whole Bootstrap stylesheet and uses one class from it. This item removes Bootstrap,
and gives plain HTML elements the few rules they still need, so the design system's theme has one
base to build on.

## User story

As an owner, I want the app to load one component library's styles, so that pages look the same as
before and the new theme does not have to work against a second one.

## Acceptance criteria

- [x] The app does not contain Bootstrap: no link in `wwwroot/index.html`, no
      `wwwroot/lib/bootstrap/` folder, and no Bootstrap rules in `wwwroot/css/app.css` or
      `Layout/MainLayout.razor.css`.
- [x] Text that Bootstrap centered is still centered in the three mobile lists.
- [x] The lists, paragraphs, code and tables on the startup error screen, the boot error screen,
      Health, Profiles, Changelog and the mobile lists are still easy to read.
- [x] The loading circle, the Blazor error bar and the skip link still work.

## Out of scope

- New colors, fonts and text sizes. Backlog 247 covers them.
- Outlined icons. Backlog 249 covers them.

## Notes / dependencies

- First of three stacked items: this one, then 247, then 249. 247 and 249 wait for it.
- The app itself uses one Bootstrap class, `text-center`. It is in `HotkeyMobileList.razor`,
  `HotstringMobileList.razor` and `KnownShortcutMobileList.razor`.
- MudBlazor also writes class names that Bootstrap styles. `MudStack` writes `gap-3` and `gap-4`, and
  Bootstrap made these distances larger. `Spacing` now has the value that keeps the same distance:
  4 in place of 3 or no value, and 6 in place of 4.
- The font list for code came from Bootstrap too. It is now in `wwwroot/css/app.css`.
- MudBlazor sets every margin and padding to 0, so lists lose their indent and paragraphs lose their
  space when Bootstrap goes.
- The design is in the section "Bootstrap out" of the spec of backlog 247,
  `docs/superpowers/specs/2026-12-24-design-system-foundation-design-247.md`. That spec stays open for 247 and 249.
- Plan: `docs/superpowers/plans/2026-12-24-remove-bootstrap-from-the-app-plan-248.md`
