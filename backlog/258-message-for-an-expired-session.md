# 258 - Message for an expired session

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

When a session ends while a page is open, the next request says "You are not signed in.", as an error. The page
does not say what happened, and it offers no way to log in there. This item makes the app say that the session
expired, and offers "Log in" at the same place.

## User story

As an owner, I want the app to tell me that my session expired and to let me log in again from there, so that I
know why a page stopped working and what to do.

## Acceptance criteria

- [x] When a request for account data gets no access because the session ended, a toast says "Your session
      expired. Log in again to continue." This includes a request in the background, such as the numbers on Home.
- [x] The message has the severity warning, not error. It stays until the user closes it or presses "Log in".
- [x] The message has a "Log in" button. After the login the user is back on the same page.
- [x] A user who never logged in still sees the sign-in gate, and never this message.
- [x] Several requests that fail for this reason at the same time show the message once. After the user closed it,
      the next one shows it again.
- [x] The place that shows an error today stays empty in this case.
- [x] After a failed load no list says that it is empty, such as "No profiles yet." on Downloads and "No activity yet"
      on Home. The numbers on Home belong to A8.
- [x] An open dialog stays open with its text. "Log in" works above it.
- [x] A row in edit stays on the screen with its text, after a failed save and after a failed load. Only "Reload" on
      Categories still drops it, as today.
- [x] A 401 for a request that had a token keeps the text and the severity of today.
- [x] The owner checked by hand, after a real login, a session that was ended on purpose, and logged in again.
- [x] `docs/design/README.md` has a row for the button in a toast.
- [x] `CHANGELOG.md` has a line about the message, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- Keeping an edit that is not saved over a login. A login loads the app again.
- The sign-in gate. Backlog 257 made it.
- A longer session, or a new way to renew it.
- The CLI, which has its own login.
- The numbers on Home without data. App item A8 covers them.

## Notes / dependencies

- Filed together with 259. Backlog 257 left it out, and the owner decided on 2026-12-27 that it
  becomes its own item (question 9 in the spec of 257).
- Builds on the design system: "Signed-out states" in `docs/design/DESIGN.md` has the text and the severity.
- What the code does today, from reading:
  - When Blazor gives no token, the request goes out without one. The API then answers 401:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Auth/ApiAuthorizationMessageHandler.cs:24`, "if (tokenResult.TryGetToken(out AccessToken? token))") <!-- citation-check:ignore: backlog 258 changed this line -->
  - Each page turns that answer into the same text as for a user who never logged in:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Services/ApiErrorMessageFactory.cs:19`, "ApiResultStatus.Unauthorized =>")
- The owner decided four questions on 2026-12-30: the message is a toast, an open dialog stays open, only a 401
  without a token counts, and a request in the background shows the message too. The spec has the details.
- Builds on the toasts of backlog 262, which is done.
- Known limits: when three warnings that stay are open, the message waits until the user closes one. In the 200 ms in
  which a closed message fades out, a failed request does not bring it back. The next one does.
- A worktree has no real login. So the owner checks one session by hand, which ends on purpose after a real login.
- Spec: `docs/superpowers/specs/2026-12-30-message-for-an-expired-session-design-258.md`
- Plan: `docs/superpowers/plans/2026-12-30-message-for-an-expired-session-plan-258.md`
