# 258 - Message for an expired session

## Metadata

- **Epic**: Design system adoption
- **Type**: Feature
- **Interfaces**: UI
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

When a session ends while a page is open, the next request says "You are not signed in.", as an error. The page
does not say what happened, and it offers no way to log in there. This item makes the app say that the session
expired, and offers "Log in" at the same place.

## User story

As an owner, I want the app to tell me that my session expired and to let me log in again from there, so that I
know why a page stopped working and what to do.

## Acceptance criteria

- [ ] When a request for account data gets no access because the session ended, the page says "Your session
      expired. Log in again to continue."
- [ ] The message has the severity warning, not error.
- [ ] The message has a "Log in" button. After the login the user is back on the same page.
- [ ] A user who never logged in still sees the sign-in gate, and never this message.
- [ ] Several requests that fail for this reason at the same time show the message once.
- [ ] `CHANGELOG.md` has a line about the message, and `wwwroot/changelog.json` agrees with it.

## Out of scope

- Keeping an edit that is not saved over a login. A login loads the app again.
- The sign-in gate. Backlog 257 made it.
- A longer session, or a new way to renew it.
- The CLI, which has its own login.

## Notes / dependencies

- Filed together with 259, and not started. Backlog 257 left it out, and the owner decided on 2026-12-27 that it
  becomes its own item (question 9 in the spec of 257).
- Builds on the design system: "Signed-out states" in `docs/design/DESIGN.md` has the text and the severity.
- What the code does today, from reading:
  - Without a valid token the request goes out without one. The API then answers 401:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Auth/ApiAuthorizationMessageHandler.cs:24`, "if (tokenResult.TryGetToken(out AccessToken? token))")
  - Each page turns that answer into the same text as for a user who never logged in:
    (`src/Frontend/AHKFlowApp.UI.Blazor/Services/ApiErrorMessageFactory.cs:19`, "ApiResultStatus.Unauthorized =>")
- Design must decide where the message shows, on the page or as a toast, and what happens to a dialog that is open.
  It must also say how the app tells an expired session from another 401.
- The toast settings belong to the third item of the spec of 257. When the message becomes a toast, that item goes
  first.
- A worktree has no real login. So the owner checks one real expired session by hand.
- Spec: none — Design writes it.
- Plan: none — the item is not started.
