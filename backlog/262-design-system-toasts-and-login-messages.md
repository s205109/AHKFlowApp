# 262 - Design system toasts and login messages

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

A toast is a colored bar at the top of the window that closes after five seconds, also when it holds a long error.
A logout ends on a page of Microsoft and says nothing in the app. This item gives the toasts the look, the place and
the times of the design system, and it tells the owner when a login or a logout is done.

## User story

As an owner, I want short messages that stay long enough to read and never cover my work, so that I know what
happened, also when I log in or log out.

## Acceptance criteria

- [x] A toast has the surface color, normal ink, a 1px border and 14px text. Only its icon has the color of the
      status.
- [x] From 960px a toast is at the bottom right, 20px from the edges. Below 960px it is 16px from the left, 88px from
      the right and 92px from the bottom, and at most 420px wide. It never covers the round buttons of a page.
- [x] At most 3 toasts show at once. The next one waits until a place is free, and its time starts when it shows. A
      toast that stays counts too.
- [x] A success or an info toast shows for 3 seconds, a warning or an error for 8 seconds. It appears and disappears
      in 120 to 300 milliseconds. One place in the code sets this for every toast.
- [x] Only the warning after a Restore that needs repair stays until the owner closes it. It stays after a navigation
      too.
- [x] A screen reader gets each toast once, and a toast never moves the focus.
- [x] A click next to a toast reaches the page below it.
- [x] The Close button of a toast has the normal blue focus ring. The icon and the ring have a contrast of at least
      3:1 and the text of at least 4.5:1, in light and dark.
- [x] While a login runs, the page shows a progress ring in the middle with "Signing you in…" below it.
      After 10 seconds it also shows a "Back to home" button.
- [x] After a login a success toast says "Signed in as Sam Rivers.", with the name of the user. Without a name it says
      "Signed in.".
- [x] After a logout the owner is on Home and a success toast says "Signed out.". The text after a failed login does
      not change.
- [x] `scripts/setup-entra-app.ps1` registers the login address and the logout address of the app, because Microsoft
      sends a user back only to an address that it knows.
- [x] The owner did one real login and one real logout by hand, and saw both messages.
- [x] `docs/design/README.md` has a row for the time of a warning or error toast and a row for a toast that stays.
      `docs/design/references/` holds the pictures of the kit that this item was built to.
- [x] `CHANGELOG.md` has a line about the toasts and the login messages, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- The message for an expired session. Backlog 258 covers it.
- The words of the existing toasts. Only their look, place and time change.
- The page after a failed login or a failed logout.
- The table patterns. Backlog 259 did them.
- The content of the pages. App items A4 to A8 cover it.
- A MudBlazor upgrade.
- The CLI and the API.

## Known limits

- `scripts/setup-entra-app.ps1` checks that `az` answers with a list, and not what is in the list. When `az` reports
  success and gives a false list, such as `[null]` or `[""]`, the update removes the addresses that are missing from it.
  The Outside review of pull request 548 found this. The owner accepted it on 2026-12-30. Microsoft documents the field as
  a list of texts, and a false list with a wrong address would pass a check of the texts too.

## Notes / dependencies

- Builds on design system backlog 001 and 011, which are done. This is the last of three parts of app item A3 of the
  design-system adoption design of 2026-12-21, in the design-system repository.
- Based on `main`, which holds backlog 257 and backlog 259 since 2026-12-29.
- Backlog 168 owns the focus ring and the button names. Its acceptance criteria stay true. Only the color of the ring
  in a toast changes.
- The three items of A3 share one spec. Its sections "Toasts" and "The three items" are about this item. The owner
  approved it on 2026-12-27, so this item has no design stage of its own.
- On 2026-12-29 the three app registrations (`AHKFlowApp-dev`, `-test`, `-prod`) held no logout address. The script
  makes the list and does not use it. The owner runs the script again for each environment after the merge.
- Spec: `docs/superpowers/specs/2026-12-27-design-system-shared-patterns-design-257.md`
- Plan: `docs/superpowers/plans/2026-12-29-design-system-toasts-and-login-messages-plan-262.md`
