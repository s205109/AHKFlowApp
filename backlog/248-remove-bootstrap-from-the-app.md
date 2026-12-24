# 248 - Remove Bootstrap from the app

## Metadata

- **Epic**: Design system adoption
- **Type**: Refactor
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

The app loads the whole Bootstrap stylesheet and uses one class from it. This item removes Bootstrap,
and gives plain HTML elements the few rules they still need, so the design system's theme has one
base to build on.

## User story

As an owner, I want the app to load one component library's styles, so that pages look the same as
before and the new theme does not have to work against a second one.

## Acceptance criteria

- [ ] The app does not contain Bootstrap: no link in `wwwroot/index.html`, no
      `wwwroot/lib/bootstrap/` folder, and no Bootstrap rules in `wwwroot/css/app.css` or
      `Layout/MainLayout.razor.css`.
- [ ] Text that Bootstrap centered is still centered in the three mobile lists.
- [ ] The lists, paragraphs, code and tables on the startup error screen, the boot error screen,
      Health, Profiles, Changelog and the mobile lists are still easy to read.
- [ ] The loading circle, the Blazor error bar and the skip link still work.

## Out of scope

- New colors, fonts and text sizes. Backlog 247 covers them.
- Outlined icons. Backlog 249 covers them.

## Notes / dependencies

- First of three stacked items: this one, then 247, then 249. 247 and 249 wait for it.
- `text-center` is the only Bootstrap class in use. It is in `HotkeyMobileList.razor`,
  `HotstringMobileList.razor` and `KnownShortcutMobileList.razor`.
- MudBlazor sets every margin and padding to 0, so lists lose their indent and paragraphs lose their
  space when Bootstrap goes.
- Spec: `docs/superpowers/specs/2026-12-24-design-system-foundation-design-247.md`, section "Bootstrap out"
- Plan: `docs/superpowers/plans/2026-12-24-remove-bootstrap-from-the-app-plan-248.md`
