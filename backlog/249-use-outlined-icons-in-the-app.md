# 249 - Use outlined icons in the app

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

The design system uses outlined Material icons, and the app uses filled ones. This item changes every
icon to its outlined form, except two that carry a meaning through their fill.

## User story

As an owner, I want the icons to match the design system, so that a filled icon always means
something, such as the default profile.

## Acceptance criteria

- [x] Every Material icon in the app is the outlined form, except the two below.
- [x] The star of the default profile is filled on Profiles and Downloads, and the star of every other
      profile is an outline.
- [x] The dot in Recent activity on Home is filled.

## Out of scope

- Other icons, new icons and icon sizes.
- Colors and text sizes. Backlog 247 covers them.
- Icons that MudBlazor draws itself, such as the checkbox and the column filter in the grids. Their
  fill shows a state.

## Notes / dependencies

- Builds on design system backlog 001, as 247 does. The icons are in `docs/design/DESIGN.md`, under
  "Iconography is **Material Symbols (Outlined)**". No newer design change is needed.
- Last of three stacked items: 248, then 247, then this one. It is based on the branch of 247, because
  both change many of the same Razor files.
- All 51 filled icon names in the app and its tests have an outlined form in MudBlazor 9.3.0. That was
  checked against the package on 2026-12-24.
- **Two outlined forms still look solid.** `Outlined.Warning` is a solid triangle, so the app uses
  `Outlined.WarningAmber`, the open one. `Outlined.Bolt` is a thin solid shape and stays, because
  the closest other icons are solid too. Decided on 2026-12-24.
- One new test fails on a filled icon name that is not on its short list. Decided on 2026-12-24.
- Three bUnit lines name a filled icon: one in `BlockedIconButtonTests.cs` and two in
  `KnownShortcutsPageTests.cs`.
- Spec: `docs/superpowers/specs/2026-12-24-design-system-foundation-design-247.md`, section "Icons"
- Plan: `docs/superpowers/plans/2026-12-24-use-outlined-icons-in-the-app-plan-249.md`
