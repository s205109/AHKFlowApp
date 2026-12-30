# 258 - Message for an expired session

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 2-design

## Summary

When a session ends while a page is open, the next request says "You are not signed in.", as an error. The page
does not say what happened, and it offers no way to log in there. This item makes the app say that the session
expired, and offers "Log in" at the same place.

## User story

As an owner, I want the app to tell me that my session expired and to let me log in again from there, so that I
know why a page stopped working and what to do.

## Acceptance criteria

- [ ] When a request for account data gets no access because the session ended, a toast says "Your session
      expired. Log in again to continue." This includes a request in the background, such as the numbers on Home.
- [ ] The message has the severity warning, not error. It stays until the user closes it or presses "Log in".
- [ ] The message has a "Log in" button. After the login the user is back on the same page.
- [ ] A user who never logged in still sees the sign-in gate, and never this message.
- [ ] Several requests that fail for this reason at the same time show the message once. After the user closed it,
      the next one shows it again.
- [ ] The place that shows an error today stays empty in this case. It never says that there is no data, such as
      "No profiles yet."
- [ ] An open dialog and a row in edit stay open with their text. "Log in" works above an open dialog.
- [ ] A 401 for a request with a valid token keeps the text and the severity of today.
- [ ] The owner checked one real expired session by hand.
- [ ] `docs/design/README.md` has a row for the button in a toast.
- [ ] `CHANGELOG.md` has a line about the message, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- Keeping an edit that is not saved over a login. A login loads the app again.
- The sign-in gate. Backlog 257 made it.
- A longer session, or a new way to renew it.
- The CLI, which has its own login.

## Notes / dependencies

- Filed together with 259. Backlog 257 left it out, and the owner decided on 2026-12-27 that it
  becomes its own item (question 9 in the spec of 257).
- Builds on the design system: "Signed-out states" in `docs/design/DESIGN.md` has the text and the severity.
- What the code does today, from reading:
  - Without a valid token the request goes out without one. The API then answers 401:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Auth/ApiAuthorizationMessageHandler.cs:24`, "if (tokenResult.TryGetToken(out AccessToken? token))")
  - Each page turns that answer into the same text as for a user who never logged in:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Services/ApiErrorMessageFactory.cs:19`, "ApiResultStatus.Unauthorized =>")
- The owner decided four questions on 2026-12-30: the message is a toast, an open dialog stays open, only a 401
  without a token counts, and a request in the background shows the message too. The spec has the details.
- Builds on the toasts of backlog 262, which is done.
- A worktree has no real login. So the owner checks one real expired session by hand.
- Spec: `docs/superpowers/specs/2026-12-30-message-for-an-expired-session-design-258.md`
- Plan: none — the Plan stage writes it.
