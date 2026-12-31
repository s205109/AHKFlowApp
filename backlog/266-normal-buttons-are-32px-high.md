# 266 - Normal buttons are 32px high

## Metadata

- **Epic**: Design system adoption
- **Type**: Bug
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

A normal button with text, such as Add or Reload, is 32px high in the app. The design system says 36px. The difference is
easy to see next to a search field of 40px, which backlog 265 brings to the Known shortcuts page.

## User story

As an owner, I want the buttons to have the size of the design system, so that a toolbar looks even and a button is
easier to hit.

## Acceptance criteria

- [x] A normal button with text is 36px high on every page and in every dialog: filled, outlined and text.
- [x] A small button is 30px high, or `docs/design/README.md` says why it is not.
- [x] The buttons that have a height of their own keep it: the bar, the "+2" button, the row buttons of Known shortcuts and
      the Close button of a toast.
- [x] No toolbar, dialog or row in edit gets a second line or a scrollbar because of the higher buttons, at 375, 768 and
      1440px wide.
- [x] `CHANGELOG.md` has a line about the buttons, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The colors and the hover of the buttons. Backlog 254 did them.
- Icon buttons.

## Notes / dependencies

- Cause: MudBlazor 9.3.0 gives a button 6px of space above and below, and takes the height of its line from the theme. The
  theme sets 1.4 (`src/Frontend/AHKFlowApp.UI.Blazor/Layout/AhkFlowTheme.cs:146`, "Button = Text<ButtonTypography>"). With
  14px text that is 20px plus 12px. Measured in the browser on 2026-12-30: 32px for Add and Reload.
- Builds on design system backlog 001, which is done. `docs/design/DESIGN.md`, "Buttons", has the sizes: 30, 36 and 42px.
- Found in the design stage of backlog 265. The owner decided on 2026-12-30 that it is an item of its own, and that it
  comes before app item A5.
- The page buttons under a list on a phone stay 32px. They are a navigation control with sizes of its own, and not a normal
  button. The plan review of 2026-12-31 approved it.
- Known limit: no test checks that a small button grows when its label has two lines. The measurements show it, and the
  comment at the rule in `design-system.css` says that the height is a minimum. The Outside review found this, as optional.
- Spec: none — `DESIGN.md` gives the sizes.
- Plan: `docs/superpowers/plans/2026-12-31-normal-buttons-36px-high-plan-266.md`
