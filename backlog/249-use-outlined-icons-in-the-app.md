# 249 - Use outlined icons in the app

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 3-plan

## Summary

The design system uses outlined Material icons, and the app uses filled ones. This item changes every
icon to its outlined form, except two that carry a meaning through their fill.

## User story

As an owner, I want the icons to match the design system, so that a filled icon always means
something, such as the default profile.

## Acceptance criteria

- [ ] Every Material icon in the app is the outlined form, except the two below.
- [ ] The star of the default profile is filled on Profiles and Downloads, and the star of every other
      profile is an outline.
- [ ] The dot in Recent activity on Home is filled.

## Out of scope

- Other icons, new icons and icon sizes.
- Colors and text sizes. Backlog 247 covers them.

## Notes / dependencies

- Last of three stacked items: 248, then 247, then this one. It is based on the branch of 247, because
  both change many of the same Razor files.
- All 51 filled icon names in the app and its tests have an outlined form in MudBlazor 9.3.0. That was
  checked against the package on 2026-12-24.
- Three bUnit lines name a filled icon: one in `BlockedIconButtonTests.cs` and two in
  `KnownShortcutsPageTests.cs`.
- Spec: `docs/superpowers/specs/2026-12-24-design-system-foundation-design-247.md`, section "Icons"
- Plan: `docs/superpowers/plans/2026-12-24-use-outlined-icons-in-the-app-plan-249.md`
